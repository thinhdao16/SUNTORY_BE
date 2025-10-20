using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Member.Queries
{
    public class GetListMemberQuery : BaseFields, IRequest<List<MemberListModel>?>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        public class GetListMemberQueryHandler : IRequestHandler<GetListMemberQuery, List<MemberListModel>?>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IMapper _mapper;

            public GetListMemberQueryHandler(IMemberRepository memberRepository,
                IOrganizationUserRepository organizationUserRepository,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _organizationUserRepository = organizationUserRepository;
                _mapper = mapper;
            }

            public async Task<List<MemberListModel>?> Handle(GetListMemberQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberListFilter>(query);
                var predicate = MemberPredicate.BaseQueryFilter(filter);

                var members = await _memberRepository.Get(filter: predicate,
                        orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Firstname))
                    .ProjectTo<MemberListModel>(_mapper.ConfigurationProvider)
                    .ToListAsync(cancellationToken);

                if (members != null && members.Count > 0)
                {
                    var organizationUsers = await _organizationUserRepository.Get(filter: a =>
                            a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                            a.UserId == query.UserId)
                        .ToListAsync(cancellationToken);

                    foreach (var item in members)
                    {
                        var organizationUser = organizationUsers.FirstOrDefault(a => a.OrganizationId == query.OrganizationId);

                        if (organizationUser != null)
                        {
                            item.Role = UtilsHelper.ParseEnum<AppEnums.OrganizationUserRole>(organizationUser.Role);
                            item.OrganizationUserStatus = UtilsHelper.ParseEnum<AppEnums.NormalStatus>(organizationUser.Status);
                        }
                    }
                }

                return members;
            }
        }
    }
}

