using AutoMapper;
using CoreV2.Application.Features.Organization.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Organization;
using CoreV2.Domain.Validations.Common;
using MediatR;

namespace CoreV2.Application.Features.Organization.Queries
{
    public class CheckUserInOrganizationQuery : IRequest<bool>
    {
        [RequireIdValidation(ErrorMessage = "Please select a user")]
        public required ulong UserId { get; set; }

        [RequireIdValidation(ErrorMessage = "Please select a organization")]
        public required ulong OrganizationId { get; set; }

        public class CheckUserInOrganizationQueryHandler : IRequestHandler<CheckUserInOrganizationQuery, bool>
        {
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IMapper _mapper;

            public CheckUserInOrganizationQueryHandler(IOrganizationUserRepository organizationUserRepository,
                IMapper mapper)
            {
                _organizationUserRepository = organizationUserRepository;
                _mapper = mapper;
            }

            public async Task<bool> Handle(CheckUserInOrganizationQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<OrganizationUserQueryFilter>(query);
                var predicate = OrganizationPredicate.OrganizationUserQueryFilter(filter);
                var news = await _organizationUserRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                return news != null;
            }
        }
    }
}

