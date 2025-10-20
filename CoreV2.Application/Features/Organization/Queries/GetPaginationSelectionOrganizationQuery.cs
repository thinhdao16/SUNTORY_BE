using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Organization.Queries
{
    public class GetPaginationSelectionOrganizationQuery : BaseFields, IRequest<List<OrganizationSelectionModel>>
    {
        public string? Name { get; set; }
        public List<ulong>? Ids { get; set; }

        public class GetPaginationSelectionOrganizationQueryHandler : IRequestHandler<GetPaginationSelectionOrganizationQuery, List<OrganizationSelectionModel>>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IMapper _mapper;

            public GetPaginationSelectionOrganizationQueryHandler(IOrganizationRepository organizationRepository,
                IMapper mapper)
            {
                _organizationRepository = organizationRepository;
                _mapper = mapper;
            }

            public async Task<List<OrganizationSelectionModel>> Handle(GetPaginationSelectionOrganizationQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationQueryFilter>(query);
                var predicate = OrganizationPredicate.SelectionOrganizationQueryFilter(filter);

                query.Ids ??= new List<ulong>();

                var userOrganizationsQuery = _organizationRepository.Get(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove))
                    .Where(o => query.Ids.Contains(o.Id))
                    .ProjectTo<OrganizationSelectionModel>(_mapper.ConfigurationProvider);

                var latestOrganizationsQuery = _organizationRepository.Get(filter: predicate)
                    .Where(o => !query.Ids.Contains(o.Id))
                    .Take(50)
                    .ProjectTo<OrganizationSelectionModel>(_mapper.ConfigurationProvider);

                var combinedQuery = userOrganizationsQuery
                    .Concat(latestOrganizationsQuery)
                    .Distinct();

                var result = await combinedQuery.ToListAsync(cancellationToken);

                return result;
            }
        }
    }
}

