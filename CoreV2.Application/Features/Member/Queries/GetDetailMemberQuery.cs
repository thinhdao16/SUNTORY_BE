using AutoMapper;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using MediatR;

namespace CoreV2.Application.Features.Member.Queries
{
    public class GetDetailMemberQuery : BaseDetailQuery, IRequest<MemberModel>
    {
        public string? Email { get; set; }

        public class GetDetailMemberQueryHandler : IRequestHandler<GetDetailMemberQuery, MemberModel>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IMapper _mapper;

            public GetDetailMemberQueryHandler(IMemberRepository memberRepository,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _mapper = mapper;
            }

            public async Task<MemberModel> Handle(GetDetailMemberQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberQueryFilter>(query);
                var predicate = MemberPredicate.QueryDetailFilter(filter);

                var member = await _memberRepository.GetOne<MemberModel>(filter: predicate, cancellationToken: cancellationToken);

                return member;
            }
        }
    }
}
