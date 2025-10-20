using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Folder;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Folder.Predicates
{
    public static class FolderPredicate
    {
        public static Expression<Func<Domain.Entities.Folder, bool>> BaseCommandFilter(FolderCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Folder>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            if (filter.UserType.IsOrganizationUser())
            {
                if (filter.OrganizationUserRole.IsOrganizationMember())
                {
                    predicate = predicate.And(a => a.CreateUser == filter.UserId);
                }
                else
                {
                    predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);
                }
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.Folder, bool>> BaseQueryFilter(FolderQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Folder>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            if (filter.UserType.IsOrganizationUser())
            {
                if (filter.OrganizationUserRole.IsOrganizationMember())
                {
                    predicate = predicate.And(a => a.CreateUser == filter.UserId);
                }
                else
                {
                    predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);
                }
            }

            return predicate;
        }
    }
}

