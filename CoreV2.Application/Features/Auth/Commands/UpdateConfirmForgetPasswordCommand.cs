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
    public class UpdateConfirmForgetPasswordCommand : IRequest<AuthenticationModel>
    {
        [Required]
        public required string HashCode { get; set; }

        [Required]
        public required string Password { get; set; }

        [Required]
        public required string ConfirmPassword { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class UpdateConfirmForgetPasswordCommandHandler : IRequestHandler<UpdateConfirmForgetPasswordCommand, AuthenticationModel>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly IPublisher _publisher;
            private readonly IMediator _mediator;

            public UpdateConfirmForgetPasswordCommandHandler(IUserHashCodeRepository userHashCodeRepository,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                IPublisher publisher,
                IMediator mediator)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _publisher = publisher;
                _mediator = mediator;
            }

            public async Task<AuthenticationModel> Handle(UpdateConfirmForgetPasswordCommand command, CancellationToken cancellationToken)
            {
                if (command.Password.Trim() != command.ConfirmPassword.Trim())
                {
                    throw new Exception($"The confirm password do not match");
                }

                var dateNow = UtilsHelper.DateNow();

                var userhashcode = await _userHashCodeRepository.GetOne(a => a.HashCode.Equals(command.HashCode.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow,
                    includes: a => a.Include(c => c.User)
                        .ThenInclude(c => c.OrganizationUserUsers)
                        .ThenInclude(c => c.Organization));

                if (userhashcode == null)
                {
                    throw new BadHttpRequestException("This hash code is not valid or expired. Please try again");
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

                _userHashCodeRepository.Update(userhashcode);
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

