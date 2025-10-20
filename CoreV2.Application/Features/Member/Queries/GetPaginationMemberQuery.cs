using AutoMapper;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Member;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Member.Queries
{
    public class GetPaginationMemberQuery : BasePaginationQuery, IRequest<Paged<List<MemberListModel>>?>
    {
        [FromQuery(Name = "keyword")]
        public string? Keyword { get; set; }

        public class GetPaginationMemberQueryHandler : IRequestHandler<GetPaginationMemberQuery, Paged<List<MemberListModel>>?>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IOrganizationUserRepository _organizationUserRepository;
            private readonly IMapper _mapper;

            public GetPaginationMemberQueryHandler(IMemberRepository memberRepository,
                IOrganizationUserRepository organizationUserRepository,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _organizationUserRepository = organizationUserRepository;
                _mapper = mapper;
            }

            public async Task<Paged<List<MemberListModel>>?> Handle(GetPaginationMemberQuery query, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberListFilter>(query);
                var predicate = MemberPredicate.BaseQueryFilter(filter);

                var paged = await _memberRepository.GetPagination(
                    filter: predicate,
                    //orderBy: a => a.OrderBy(c => c.Status).OrderBy(c => c.Firstname),
                    orderBy: a => a.OrderBy(c => c.Status).OrderByDescending(c => c.CreateDate),
                    pageNumber: query.PageNumber,
                    pageSize: query.PageSize);

                var members = paged.ProjectToList<User, MemberListModel>(_mapper.ConfigurationProvider);

                if (members != null && members.Data != null && members.Data.Count > 0)
                {
                    var organizationUsers = await _organizationUserRepository.Get(filter: a =>
                            a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active))
                        .ToListAsync(cancellationToken);

                    foreach (var item in members.Data)
                    {
                        var organizationUser = organizationUsers.OrderByDescending(c => c.Id).FirstOrDefault(
                            a => a.OrganizationId == query.OrganizationId
                            && a.UserId == item.Id
                        );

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

