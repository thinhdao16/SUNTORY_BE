using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Member.Queries
{
    public class GetPaginationSelectionMemberQuery : BaseFields, IRequest<List<MemberSelectionModel>>
    {
        public string? Name { get; set; }
        public List<ulong>? Ids { get; set; }

        public class GetPaginationSelectionMemberQueryHandler : IRequestHandler<GetPaginationSelectionMemberQuery, List<MemberSelectionModel>>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IMapper _mapper;

            public GetPaginationSelectionMemberQueryHandler(IMemberRepository memberRepository,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _mapper = mapper;
            }

            public async Task<List<MemberSelectionModel>> Handle(GetPaginationSelectionMemberQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberQueryFilter>(query);
                var predicate = MemberPredicate.SelectionQueryFilter(filter);

                query.Ids ??= new List<ulong>();

                var memberOrganizationsQuery = _memberRepository.Get(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove))
                    .Where(o => query.Ids.Contains(o.Id))
                    .ProjectTo<MemberSelectionModel>(_mapper.ConfigurationProvider);

                var latestMembersQuery = _memberRepository.Get(filter: predicate)
                    .Where(o => !query.Ids.Contains(o.Id))
                    .Take(50)
                    .ProjectTo<MemberSelectionModel>(_mapper.ConfigurationProvider);

                var combinedQuery = memberOrganizationsQuery
                    .Concat(latestMembersQuery)
                    .Distinct();

                var result = await combinedQuery.ToListAsync(cancellationToken);

                return result;
            }
        }
    }
}

