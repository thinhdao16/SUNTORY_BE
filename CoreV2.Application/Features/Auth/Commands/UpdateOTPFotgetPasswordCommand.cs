using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Auth.Commands
{
    public class UpdateOTPFotgetPasswordCommand : IRequest<AuthenticationModel>
    {
        [Required]
        public required string OTP { get; set; }

        [Required]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }

        [Required]
        public required string ConfirmPassword { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class UpdateOTPFotgetPasswordCommandHandler : IRequestHandler<UpdateOTPFotgetPasswordCommand, AuthenticationModel>
        {
            private readonly IUserOTPRepository _userOTPRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly IPublisher _publisher;
            private readonly IMediator _mediator;

            public UpdateOTPFotgetPasswordCommandHandler(IUserOTPRepository userOTPRepository,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                IPublisher publisher,
                IMediator mediator)
            {
                _userOTPRepository = userOTPRepository;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _publisher = publisher;
                _mediator = mediator;
            }

            public async Task<AuthenticationModel> Handle(UpdateOTPFotgetPasswordCommand command, CancellationToken cancellationToken)
            {
                if (command.Password.Trim() != command.ConfirmPassword.Trim())
                {
                    throw new Exception($"The confirm password do not match");
                }

                var dateNow = UtilsHelper.DateNow();

                var userhashcode = await _userOTPRepository.GetOne(a => a.Email.Equals(command.Email.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow
                        && a.Type == Convert.ToInt32(AppEnums.HashCodeType.ForgetPassword),
                    orderBy: o => o.OrderByDescending(x => x.CreateDate),
                    includes: a => a.Include(c => c.User)
                        .ThenInclude(c => c.OrganizationUserUsers)
                        .ThenInclude(c => c.Organization));

                if (userhashcode == null)
                {
                    throw new BadHttpRequestException("This OTP is not valid");
                }

                if (!userhashcode.Otp.Equals(command.OTP.Trim()))
                {
                    throw new BadHttpRequestException("This OTP is not valid");
                }

                userhashcode.IsUsed = 1;
                userhashcode.UpdateDate = dateNow;
                userhashcode.UpdateUser = userhashcode.UserId;

                userhashcode.User.PasswordSalt = PasswordHashHelper.GenerateSalt();
                userhashcode.User.PasswordHash = PasswordHashHelper.ComputeHash(command.Password.Trim(),
                    userhashcode.User.PasswordSalt,
                    _config.Pepper,
                    Constants.HashIteration);

                userhashcode.User.UpdateDate = dateNow;
                userhashcode.User.UpdateUser = userhashcode.UserId;

                _userOTPRepository.Update(userhashcode);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                {
                    User = userhashcode.User,
                }, cancellationToken);

                await _publisher.Publish(new LoginSuccessEvent
                {
                    Token = authentication.Token,
                    RefreshToken = authentication.RefreshToken,
                    IPAddress = command.IPAddress,
                    UserId = userhashcode.User.Id,
                }, cancellationToken);

                return authentication;
            }
        }
    }
}

