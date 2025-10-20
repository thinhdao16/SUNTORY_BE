using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Member;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Member.Predicates
{
    public static class MemberPredicate
    {
        public static Expression<Func<User, bool>> BaseQueryFilter(MemberListFilter filter)
        {
            var predicate = PredicateBuilder.True<User>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.UserType.IsAdmin())
            {

            }
            else if (filter.OrganizationUserRole.IsOwnerOrMember())
            {
                predicate = predicate.And(a =>
                    a.OrganizationUserUsers.Any(
                        b => filter.OrganizationId == b.OrganizationId
                        && b.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove)
                    )
                );
            }

            if (!string.IsNullOrEmpty(filter.Keyword))
            {
                predicate = predicate.And(a =>
                    (a.Email != null && a.Email.Contains(filter.Keyword)) ||
                    (a.Firstname != null && a.Firstname.Contains(filter.Keyword)) ||
                    (a.Lastname != null && a.Lastname.Contains(filter.Keyword))
                );
            }

            return predicate;
        }

        public static Expression<Func<User, bool>> SelectionQueryFilter(MemberQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<User>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.OrganizationUserUsers.Any(b => filter.OrganizationId == b.OrganizationId));
            }
            else
            {

            }

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            if (filter.Ids != null && filter.Ids.Count > 0)
            {
                predicate = predicate.And(a => filter.Ids.Contains(a.Id));
            }

            if (!string.IsNullOrEmpty(filter.Name))
            {
                predicate = predicate.And(a => a.Email.Contains(filter.Name));
            }

            return predicate;
        }

        public static Expression<Func<User, bool>> QueryDetailFilter(MemberQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<User>();

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.OrganizationUserUsers.Any(b => filter.OrganizationId == b.OrganizationId));
            }

            if (!string.IsNullOrEmpty(filter.Email))
            {
                predicate = predicate.And(a => a.Email.Equals(filter.Email));
            }
            else
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            return predicate;
        }

        public static Expression<Func<User, bool>> BaseCommandFilter(MemberCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<User>();

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.OrganizationUserUsers.Any(b => filter.OrganizationId == b.OrganizationId));
            }

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            if (filter.Ids != null && filter.Ids.Count > 0)
            {
                predicate = predicate.And(a => filter.Ids.Contains(a.Id));
            }

            return predicate;
        }

        public static Expression<Func<OrganizationUser, bool>> BaseCommandDeleteFilter(MemberCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<OrganizationUser>();

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.UserId == filter.Id && a.OrganizationId == filter.OrganizationId);
            }

            if (filter.Ids != null && filter.Ids.Count > 0)
            {
                predicate = predicate.And(a => filter.Ids.Contains(a.Id));
            }

            return predicate;
        }
    }
}
