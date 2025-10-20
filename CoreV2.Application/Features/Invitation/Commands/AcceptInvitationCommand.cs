using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Invitation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Invitation.Commands
{
    public class AcceptInvitationCommand : IRequest<AuthenticationModel?>
    {
        [Required]
        public required string HashCode { get; set; }

        public InvitationUserModel? User { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }
        public string? ReturnUrl { get; set; }

        public class AcceptInvitationCommandHandler : IRequestHandler<AcceptInvitationCommand, AuthenticationModel?>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;

            public AcceptInvitationCommandHandler(IUserHashCodeRepository userHashCodeRepository,
                IMediator mediator,
                IPublisher publisher,
                IUnitOfWork unitOfWork,
                IOptions<Config> config)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _mediator = mediator;
                _publisher = publisher;
                _unitOfWork = unitOfWork;
                _config = config.Value;
            }

            public async Task<AuthenticationModel?> Handle(AcceptInvitationCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var userhashcode = await _userHashCodeRepository.GetOne(a => a.HashCode.Equals(command.HashCode.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow
                        && a.Type == Convert.ToInt32(AppEnums.HashCodeType.InviteOrganization),
                    includes: a => a.Include(c => c.User)
                        .ThenInclude(c => c.OrganizationUserUsers)
                        .ThenInclude(c => c.Organization),
                    cancellationToken: cancellationToken);

                if (userhashcode == null)
                {
                    throw new BadHttpRequestException("This confirm link is not valid");
                }

                if (!userhashcode.UserId.HasValue && command.User == null)
                {
                    throw new BadHttpRequestException("Please input user information to create user");
                }

                userhashcode.IsUsed = 1;
                userhashcode.UpdateDate = dateNow;
                userhashcode.UpdateUser = userhashcode.UserId;

                if (userhashcode.UserId.HasValue && userhashcode.UserId.Value > 0 && userhashcode.User != null)
                {
                    userhashcode.User.OrganizationUserUsers ??= new List<OrganizationUser>();
                    userhashcode.User.OrganizationUserUsers.Add(new OrganizationUser
                    {
                        UserId = userhashcode.UserId.Value,
                        OrganizationId = userhashcode.OrganizationId,
                        Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Member),
                        Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                        CreateDate = dateNow,
                        CreateUser = userhashcode.CreateUser,
                    });
                }
                else if (command.User != null)
                {
                    userhashcode.User = new User
                    {
                        Code = UtilsHelper.RandomString(30, lowerCase: true, withTimeStamp: true),
                        Firstname = command.User.FirstName.Trim(),
                        Lastname = command.User.LastName.Trim(),
                        Email = command.User.Email.Trim(),
                        Phone = command.User.Phone?.Trim(),
                        PasswordSalt = PasswordHashHelper.GenerateSalt(),
                        Type = Convert.ToInt32(AppEnums.UserType.Member),
                        Avatar = command.User.Image,
                        Status = Convert.ToInt32(AppEnums.UserStatus.Active),
                        CreateDate = dateNow,
                        CreateUser = userhashcode.CreateUser,
                    };

                    userhashcode.User.PasswordHash = PasswordHashHelper.ComputeHash(command.User.Password.Trim(),
                        userhashcode.User.PasswordSalt,
                        _config.Pepper,
                        Constants.HashIteration);

                    userhashcode.User.OrganizationUserUsers = new List<OrganizationUser>
                    {
                        new OrganizationUser
                        {
                            OrganizationId = userhashcode.OrganizationId,
                            Role = Convert.ToInt32(AppEnums.OrganizationUserRole.Member),
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateDate = dateNow,
                            CreateUser = userhashcode.CreateUser,
                        }
                    };

                    userhashcode.User.DefaultOrganizationId = userhashcode.OrganizationId;
                }

                _userHashCodeRepository.Update(userhashcode);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (userhashcode.User != null)
                {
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

                return null;
            }
        }
    }
}

