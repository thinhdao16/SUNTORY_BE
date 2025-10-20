using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Organization;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Organization.Predicates
{
    public static class OrganizationPredicate
    {
        public static Expression<Func<Domain.Entities.Organization, bool>> BaseCommandFilter(OrganizationCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Organization>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.Id == filter.OrganizationId);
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

        public static Expression<Func<Domain.Entities.Organization, bool>> BaseQueryFilter(OrganizationQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Organization>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.Id == filter.OrganizationId);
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
                predicate = predicate.And(a => a.Name.Contains(filter.Name));
            }

            if (filter.Statuses != null && filter.Statuses.Count > 0)
            {
                predicate = predicate.And(a => filter.Statuses.Contains(a.Status));
            }

            if (!string.IsNullOrEmpty(filter.Keyword))
            {
                predicate = predicate.And(a =>
                    a.Name.Contains(filter.Keyword) ||
                    (!string.IsNullOrEmpty(a.Email) && a.Email.Contains(filter.Keyword)) ||
                    (!string.IsNullOrEmpty(a.Phone) && a.Phone.Contains(filter.Keyword)) ||
                    (!string.IsNullOrEmpty(a.Address) && a.Address.Contains(filter.Keyword))
                );
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.OrganizationUser, bool>> OrganizationUserQueryFilter(OrganizationUserQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.OrganizationUser>();
            predicate = predicate.And(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

            if (filter.UserType.IsAdmin())
            {
                if (filter.UserType.IsOrganizationUser())
                {
                    predicate = predicate.And(a => a.Id == filter.OrganizationId);
                }
            }
            else
            {
                predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);
            }


            if (filter.MemberId > 0)
            {
                predicate = predicate.And(a => a.UserId == filter.MemberId);
            }

            if (filter.MemberIds != null && filter.MemberIds.Count > 0)
            {
                predicate = predicate.And(a => filter.MemberIds.Contains(a.UserId));
            }

            if (filter.FilterOrganizationId > 0)
            {
                predicate = predicate.And(a => a.OrganizationId == filter.FilterOrganizationId);
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.Organization, bool>> SelectionOrganizationQueryFilter(OrganizationQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Organization>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.UserType.IsOrganizationUser())
            {
                predicate = predicate.And(a => a.Id == filter.OrganizationId);
            }

            if (!string.IsNullOrEmpty(filter.Name))
            {
                predicate = predicate.And(a => a.Name.Contains(filter.Name.Trim()));
            }

            return predicate;
        }
    }
}

