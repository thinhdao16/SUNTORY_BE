using AutoMapper;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.Organization.Queries
{
    public class GetDetailOrganizationQuery : BaseDetailQuery, IRequest<OrganizationModel>
    {
        public class GetDetailOrganizationQueryHandler : IRequestHandler<GetDetailOrganizationQuery, OrganizationModel>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IMapper _mapper;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;

            public GetDetailOrganizationQueryHandler(IOrganizationRepository organizationRepository,
                IMapper mapper,
                IOptions<Config> config,
                UrlHelper urlHelper)
            {
                _organizationRepository = organizationRepository;
                _mapper = mapper;
                _config = config.Value;
                _urlHelper = urlHelper;
            }

            public async Task<OrganizationModel> Handle(GetDetailOrganizationQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationQueryFilter>(query);
                var predicate = OrganizationPredicate.BaseQueryFilter(filter);

                var organization = await _organizationRepository.GetOne<OrganizationModel>(
                    filter: predicate,
                    cancellationToken: cancellationToken);

                if (organization != null)
                {
                    if (!string.IsNullOrEmpty(organization.Logo))
                    {
                        organization.LogoLink = _urlHelper.BuildOrganizationStorageUrl(_config.BaseUrl, organization.Logo);
                    }
                }

                return organization;
            }
        }
    }
}

