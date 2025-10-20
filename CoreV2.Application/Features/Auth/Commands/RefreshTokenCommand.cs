using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class RefreshTokenCommand : IRequest<AuthenticationModel>
    {
        [Required]
        public required string Token { get; set; }

        [Required]
        public required string RefreshToken { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthenticationModel>
        {
            private readonly ITokenService _tokenService;
            private readonly IRefreshTokenRepository _refreshTokenRepository;
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IPublisher _publisher;

            public RefreshTokenCommandHandler(ITokenService tokenService,
                IRefreshTokenRepository refreshTokenRepository,
                IUserRepository userRepository,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IPublisher publisher)
            {
                _tokenService = tokenService;
                _refreshTokenRepository = refreshTokenRepository;
                _userRepository = userRepository;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _publisher = publisher;
            }

            public async Task<AuthenticationModel> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
            {
                var jwtSecurity = _tokenService.ValidateJwtToken(command.Token);

                if (jwtSecurity != null)
                {
                    throw new BadHttpRequestException($"Token is still valid");
                }

                var refreshToken = await _refreshTokenRepository.GetOne(a =>
                        a.Value == command.RefreshToken.Trim() &&
                        a.Token == command.Token.Trim(),
                    cancellationToken: cancellationToken);

                if (refreshToken == null ||
                    refreshToken.Status != Convert.ToInt32(AppEnums.NormalStatus.Active) ||
                    refreshToken.Expiration <= DateTime.UtcNow)
                {
                    throw new BadHttpRequestException($"Refresh token is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                if (refreshToken.IsUsed == 1)
                {
                    var refreshTokens = _refreshTokenRepository.Get(a =>
                        a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                        a.IsUsed == 0 &&
                        a.UserId == refreshToken.UserId);

                    foreach (var item in refreshTokens)
                    {
                        item.IsUsed = 1;
                        item.Status = Convert.ToInt32(AppEnums.NormalStatus.InActive);
                        item.UpdateDate = dateNow;
                        item.UpdateUser = refreshToken.UserId;

                        _refreshTokenRepository.Update(item);
                    }

                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    throw new BadHttpRequestException($"Refresh token is used");
                }

                refreshToken.IsUsed = 1;

                var user = await _userRepository.GetOne(filter: a => a.Id == refreshToken.UserId,
                    includes: a => a.Include(c => c.OrganizationUserUsers).ThenInclude(c => c.Organization),
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    throw new BadHttpRequestException("Username or password did not match.");
                }

                if (user.Status == Convert.ToInt32(AppEnums.UserStatus.ConfirmEmail))
                {
                    throw new BadHttpRequestException($"[Confirm Email] Email is unconfirmed, please confirm it first.");
                }
                else if (user.Status == Convert.ToInt32(AppEnums.UserStatus.OTPEmail))
                {
                    throw new BadHttpRequestException($"[OTP Email] Email is unconfirmed, please confirm it first.");
                }

                var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                {
                    User = user,
                }, cancellationToken);

                await _publisher.Publish(new LoginSuccessEvent
                {
                    Token = authentication.Token,
                    RefreshToken = authentication.RefreshToken,
                    IPAddress = command.IPAddress,
                    UserId = user.Id,
                }, cancellationToken);

                return authentication;
            }
        }
    }
}

