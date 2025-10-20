using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.Media;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Media.Predicates
{
    public static class MediaPredicate
    {
        public static Expression<Func<Medium, bool>> BaseCommandFilter(MediaCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Medium>();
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

