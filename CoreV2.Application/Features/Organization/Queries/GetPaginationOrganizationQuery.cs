using AutoMapper;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.Application.Features.Organization.Queries
{
	public class GetPaginationOrganizationQuery : BasePaginationQuery, IRequest<Paged<List<OrganizationListModel>>>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }
        public List<int>? Statuses { get; set; }
        public string? SortBy { get; set; }
        public string? SortOrder { get; set; }

        public class GetPaginationOrganizationQueryHandler : IRequestHandler<GetPaginationOrganizationQuery, Paged<List<OrganizationListModel>>>
        {
            private readonly IOrganizationRepository _organizationRepository;
            private readonly IMediator _mediator;
            private readonly IMapper _mapper;

            public GetPaginationOrganizationQueryHandler(IOrganizationRepository organizationRepository,
                IMediator mediator,
                IMapper mapper)
            {
                _organizationRepository = organizationRepository;
                _mediator = mediator;
                _mapper = mapper;
            }

            public async Task<Paged<List<OrganizationListModel>>> Handle(GetPaginationOrganizationQuery query, CancellationToken cancellationToken)
            {
                var predicate = OrganizationPredicate.BaseQueryFilter(_mapper.Map<OrganizationQueryFilter>(query));

                Func<IQueryable<Domain.Entities.Organization>, IOrderedQueryable<Domain.Entities.Organization>> orderBy = null;

                if (!string.IsNullOrEmpty(query.SortBy))
                {
                    switch (query.SortBy)
                    {
                        case "status":
                            orderBy = a => query.SortOrder == "ascend"
                                ? a.OrderBy(c => c.Status)
                                : a.OrderByDescending(c => c.Status);
                            break;
                        case "createDate":
                            orderBy = a => query.SortOrder == "ascend"
                                ? a.OrderBy(c => c.CreateDate)
                                : a.OrderByDescending(c => c.CreateDate);
                            break;
                        default:
                            orderBy = a => a.OrderBy(c => c.Status).OrderByDescending(c => c.CreateDate);
                            break;
                    }
                }
                else
                {
                    orderBy = a => a.OrderBy(c => c.Status).OrderByDescending(c => c.CreateDate);
                }

                var paged = await _organizationRepository.GetPagination(
                    filter: predicate,
                    orderBy: orderBy,
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var organizations = paged.ProjectToList<Domain.Entities.Organization, OrganizationListModel>(_mapper.ConfigurationProvider);

                return organizations;
            }
        }
    }
}

