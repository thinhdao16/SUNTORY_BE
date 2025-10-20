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

namespace CoreV2.Application.Features.Auth.Commands
{
    public class SwitchOrganizationCommand : BaseFields, IRequest<AuthenticationModel>
    {
        [Required]
        public required ulong SwitchOrganizationId { get; set; }

        public string? IPAddress { get; set; }

        public class SwitchOrganizationCommandHandler : IRequestHandler<SwitchOrganizationCommand, AuthenticationModel>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMediator _mediator;
            private readonly IPublisher _publisher;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public SwitchOrganizationCommandHandler(IOrganizationRepository organizationRepository,
                IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMediator mediator,
                IOptions<Config> config,
                IPublisher publisher,
                UrlHelper urlHelper)
            {
                _organizationRepository = organizationRepository;
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mediator = mediator;
                _publisher = publisher;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<AuthenticationModel> Handle(SwitchOrganizationCommand command, CancellationToken cancellationToken)
            {
                var organization = await _organizationRepository.GetOne(o =>
                        o.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                        o.Id == command.SwitchOrganizationId,
                    cancellationToken: cancellationToken);

                if (organization == null)
                {
                    throw new BadHttpRequestException("This organization is not valid");
                }

                var user = await _userRepository.GetOne(u =>
                        u.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                        u.Id == command.UserId,
                    includes: u => u.Include(a => a.OrganizationUserUsers).ThenInclude(c => c.Organization)
                        .Include(a => a.UserHealthConditionUsers.Where(uhc => uhc.DeleteDate == null))
                            .ThenInclude(uhc => uhc.HealthCondition)
                                .ThenInclude(hc => hc.HealthConditionCategory)
                        .Include(a => a.UserLifestyleUsers.Where(ul => ul.DeleteDate == null))
                            .ThenInclude(ul => ul.Lifestyle)
                                .ThenInclude(l => l.LifestyleCategory)
                        .Include(a => a.UserMedicationUsers.Where(um => um.DeleteDate == null))
                            .ThenInclude(um => um.Medication)
                                .ThenInclude(m => m.MedicationCategory)
                        .Include(a => a.AllergyUserUsers.Where(au => au.DeleteDate == null))
                            .ThenInclude(au => au.Allergy)
                                .ThenInclude(a => a.AllergyCategory),
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    throw new BadHttpRequestException("This user is not valid");
                }

                var organizationUser = user.OrganizationUserUsers.Where(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                        a.OrganizationId == command.SwitchOrganizationId)
                    .FirstOrDefault();

                if (organizationUser == null)
                {
                    throw new BadHttpRequestException("User does not belong to this organization");
                }

                var dateNow = UtilsHelper.DateNow();

                user.DefaultOrganizationId = command.SwitchOrganizationId;
                user.UpdateDate = dateNow;
                user.UpdateUser = command.UserId;

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                {
                    User = user,
                }, cancellationToken);

                if (!string.IsNullOrEmpty(authentication.Avatar))
                {
                    authentication.AvatarLink = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, authentication.Avatar);
                }

                if (authentication.Organizations != null && authentication.Organizations.Count > 0)
                {
                    foreach (var item in authentication.Organizations)
                    {
                        item.LogoLink = _urlHelper.BuildOrganizationStorageUrl(_config.BaseUrl, item.Logo);
                    }
                }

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