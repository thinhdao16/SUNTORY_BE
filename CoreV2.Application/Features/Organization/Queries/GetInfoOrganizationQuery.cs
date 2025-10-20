using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Application.Features.Organization.Queries
{
    public class GetInfoOrganizationQuery : BaseFields, IRequest<OrganizationModel>
    {
        [Required]
        [JsonIgnore]
        public required ulong Id { get; set; }

        public class GetInfoOrganizationQueryHandler : IRequestHandler<GetInfoOrganizationQuery, OrganizationModel>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly Config _config;

            public GetInfoOrganizationQueryHandler(IOrganizationRepository organizationRepository,
                IOrganizationUserRepository organizationUserRepository,
                IOptions<Config> config,
                ILogger<GetInfoOrganizationQueryHandler> logger)
            {
                _organizationRepository = organizationRepository;
                _organizationUserRepository = organizationUserRepository;
                _config = config.Value;
            }

            public async Task<OrganizationModel> Handle(GetInfoOrganizationQuery query, CancellationToken cancellationToken)
            {
                var organizationUser = await _organizationUserRepository.GetOne<OrganizationUser>(
                    filter: a => a.UserId == query.UserId
                    && a.OrganizationId == query.OrganizationId
                    //&& a.Role == Convert.ToInt32(AppEnums.OrganizationUserRole.Master)
                    && a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

                if (organizationUser == null)
                {
                    throw new Exception("This user is not in organization");
                }

                var organization = await _organizationRepository.GetOne<OrganizationModel>(filter: a => a.Id == query.Id
                    && a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

                if (!string.IsNullOrEmpty(organization.Logo))
                {
                    string pathLogo = "/ht/data/image/organization/";
                    organization.LogoLink = $"{_config.BaseUrl}{pathLogo}{organization.Logo}";
                }

                return organization;
            }
        }
    }
}

