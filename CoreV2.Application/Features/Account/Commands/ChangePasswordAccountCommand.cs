using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Commands
{
    public class ChangePasswordAccountCommand : BaseFields, IRequest<AuthenticationModel>
    {
        [Required]
        public required string CurrentPassword { get; set; }

        [Required]
        public required string Password { get; set; }

        [Required]
        public required string ConfirmPassword { get; set; }

        public class ChangePasswordAccountCommandHandler : IRequestHandler<ChangePasswordAccountCommand, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly Config _config;

            public ChangePasswordAccountCommandHandler(IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMediator mediator,
                IPublisher publisher,
                IOptions<Config> config)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mediator = mediator;
                _publisher = publisher;
                _config = config.Value;
            }

            public async Task<AuthenticationModel> Handle(ChangePasswordAccountCommand command, CancellationToken cancellationToken)
            {
                if (command.Password.Trim() != command.ConfirmPassword.Trim())
                {
                    throw new Exception($"The confirm password do not match");
                }

                var dateNow = UtilsHelper.DateNow();

                var predicate = PredicateBuilder.True<User>();
                predicate = predicate.And(a => a.Id == command.UserId && a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

                var user = await _userRepository.GetOne(filter: predicate,
                    includes: a => a.Include(c => c.OrganizationUserUsers).ThenInclude(c => c.Organization),
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    throw new Exception("This user is not valid");
                }

                var passwordHash = PasswordHashHelper.ComputeHash(command.CurrentPassword.Trim(),
                   user.PasswordSalt ?? "",
                   _config.Pepper,
                   Constants.HashIteration);

                if (user.PasswordHash != passwordHash)
                {
                    throw new BadHttpRequestException("Current password is not correct");
                }

                user.PasswordSalt = PasswordHashHelper.GenerateSalt();
                user.PasswordHash = PasswordHashHelper.ComputeHash(command.Password.Trim(),
                    user.PasswordSalt,
                    _config.Pepper,
                    Constants.HashIteration);

                user.UpdateDate = dateNow;
                user.UpdateUser = command.UserId;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                {
                    User = user,
                }, cancellationToken);

                await _publisher.Publish(new LoginSuccessEvent
                {
                    Token = authentication.Token,
                    RefreshToken = authentication.RefreshToken,
                    UserId = user.Id,
                }, cancellationToken);

                return authentication;
            }
        }
    }
}

