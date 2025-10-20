using AutoMapper;
using CoreV2.Application.Features.Auth.Extensions;
using CoreV2.Application.Features.Member.Queries;
using CoreV2.Application.Features.Organization.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Invitation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace CoreV2.Application.Features.Invitation.Commands
{
    public class CreateInvitationCommand : BaseFields, IRequest<UserHashCodeModel>
    {
        [Required(ErrorMessage = "Please enter the email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public required string Email { get; set; }

        public required ulong InvitationOrganizationId { get; set; }
        public string? ReturnUrl { get; set; }

        public class CreateInvitationCommandHandler : IRequestHandler<CreateInvitationCommand, UserHashCodeModel>
        {
            private readonly IUserHashCodeRepository _userHashCodeRepository;
            private readonly IHangfireService _hangfireService;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly Config _config;

            public CreateInvitationCommandHandler(IUserHashCodeRepository userHashCodeRepository,
                IHangfireService hangfireService,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IOptions<Config> config)
            {
                _userHashCodeRepository = userHashCodeRepository;
                _hangfireService = hangfireService;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _config = config.Value;
            }

            public async Task<UserHashCodeModel> Handle(CreateInvitationCommand command, CancellationToken cancellationToken)
            {
                var user = await _mediator.Send(new GetDetailMemberQuery { Email = command.Email, Id = 0 }, cancellationToken);

                if (user != null)
                {
                    var existMember = await _mediator.Send(new CheckUserInOrganizationQuery
                    {
                        UserId = user.Id,
                        OrganizationId = command.InvitationOrganizationId,
                    }, cancellationToken);

                    if (existMember == true)
                    {
                        throw new BadHttpRequestException($"Email {user.Email} is already registered");
                    }
                }

                var organization = await _mediator.Send(new GetDetailOrganizationQuery
                {
                    Id = command.OrganizationId,
                }, cancellationToken);

                if (organization == null)
                {
                    throw new BadHttpRequestException($"This organization is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                var beforeEntity = await _userHashCodeRepository.GetOne(filter: a => a.Email.Equals(command.Email.Trim())
                        && a.IsUsed == 0
                        && a.ExpirationDate >= dateNow
                        && a.Type == Convert.ToInt32(AppEnums.HashCodeType.Register),
                    cancellationToken: cancellationToken);

                if (beforeEntity != null && beforeEntity.CreateDate != null &&
                    beforeEntity.CreateDate.Value.AddMinutes(2).AddSeconds(3) >= dateNow)
                {
                    throw new BadHttpRequestException("Please check your email. You can request a new confirmation code 2 minutes after the previous one.");
                }

                if (beforeEntity != null)
                {
                    beforeEntity.IsUsed = 1;
                    beforeEntity.UpdateDate = dateNow;
                    beforeEntity.UpdateUser = command.UserId;

                    _userHashCodeRepository.Update(beforeEntity);
                }

                var entity = new UserHashCode
                {
                    UserId = user?.Id,
                    OrganizationId = command.OrganizationId,
                    Email = command.Email.Trim(),
                    Firstname = user?.Firstname?.Trim(),
                    Lastname = user?.Lastname?.Trim(),
                    HashCode = UtilsHelper.RandomString(50, lowerCase: true),
                    ExpirationDate = dateNow.AddYears(1),
                    IsUsed = 0,
                    Type = Convert.ToInt32(AppEnums.HashCodeType.InviteOrganization),
                    CreateUser = command.UserId,
                    CreateDate = dateNow,
                };

                _userHashCodeRepository.Add(entity);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var userHashCode = _mapper.Map<UserHashCodeModel>(entity);
                var acceptLink = $"{_config.BaseUrl}/api/v1/auth/check-valid-confirm/{userHashCode.HashCode}?";

                if (!string.IsNullOrEmpty(command.ReturnUrl))
                {
                    acceptLink += $"returnUrl={HttpUtility.UrlEncode(command.ReturnUrl)}";
                }

                var invitationEmail = new InvitationEmailModel
                {
                    BrandName = _config.BrandName,
                    BrandEmail = _config.BrandEmail,
                    BrandPhone = _config.BrandPhone,
                    AcceptLink = acceptLink,
                    ReceiverEmail = userHashCode.Email,
                    ReceiverName = string.IsNullOrEmpty(userHashCode.Name) ? userHashCode.Email : userHashCode.Name,
                    OrganizationName = organization.Name,
                    OrganizationUserRole = Constants.OrganizationUserRoleKey[AppEnums.OrganizationUserRole.Member],
                };

                _hangfireService.EnqueueJob<IEmailSender>(a => a.SendAsync(invitationEmail.GenerateEmail(), cancellationToken));

                return userHashCode;
            }
        }
    }
}

