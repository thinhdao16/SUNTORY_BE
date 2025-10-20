using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Device.Commands;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Queries
{
    public class LoginQuery : IRequest<AuthenticationModel>
    {
        [Required]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public string? DeviceId { get; set; }

        public string? FirebaseToken { get; set; }

        public class LoginQueryHandler : IRequestHandler<LoginQuery, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public LoginQueryHandler(IUserRepository userRepository,
                IMediator mediator,
                IPublisher publisher,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _userRepository = userRepository;
                _mediator = mediator;
                _publisher = publisher;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<AuthenticationModel> Handle(LoginQuery query, CancellationToken cancellationToken)
            {
                var user = await _userRepository.GetOne(filter: a => a.Email.Equals(query.Email.Trim()),
                    includes: u => u.Include(a => a.OrganizationUserUsers).ThenInclude(c => c.Organization)
                );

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

                var passwordHash = PasswordHashHelper.ComputeHash(query.Password.Trim(),
                    user.PasswordSalt ?? "",
                    _config.Pepper,
                    Constants.HashIteration);

                if (user.PasswordHash != passwordHash)
                {
                    throw new BadHttpRequestException("Username or password did not match.");
                }

                var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                {
                    User = user,
                }, cancellationToken);

                if (!string.IsNullOrEmpty(authentication.Avatar))
                {
                    authentication.AvatarLink = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, authentication.Avatar);
                }

                if (authentication.HealthDocuments != null && authentication.HealthDocuments.Count > 0)
                {
                    List<string> healthDocumentsWithBaseUrl = new List<string>();
                    foreach (var item in authentication.HealthDocuments)
                    {
                        healthDocumentsWithBaseUrl.Add(_urlHelper.BuildHealthDocumentsStorageUrl(_config.BaseUrl, item));
                    }
                    authentication.HealthDocuments = healthDocumentsWithBaseUrl;
                }

                if (authentication.Organizations != null && authentication.Organizations.Count > 0)
                {
                    foreach (var item in authentication.Organizations)
                    {
                        item.LogoLink = _urlHelper.BuildOrganizationStorageUrl(_config.BaseUrl, item.Logo);
                    }
                }

                // Tạo hoặc cập nhật device nếu có DeviceId
                if (!string.IsNullOrEmpty(query.DeviceId))
                {
                    await _mediator.Send(new CreateDeviceCommand
                    {
                        UserId = user.Id,
                        DeviceId = query.DeviceId,
                        FirebaseToken = query.FirebaseToken
                    }, cancellationToken);
                }

                await _publisher.Publish(new LoginSuccessEvent
                {
                    Token = authentication.Token,
                    RefreshToken = authentication.RefreshToken,
                    IPAddress = query.IPAddress,
                    UserId = user.Id,
                }, cancellationToken);

                return authentication;
            }
        }
    }
}

