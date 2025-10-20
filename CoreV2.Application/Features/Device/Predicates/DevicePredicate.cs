using System.Linq.Expressions;
using CoreV2.Domain.Filters.Device;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.Device.Predicates
{
    public static class DevicePredicate
    {
        public static Expression<Func<Domain.Entities.Device, bool>> BaseQueryFilter(FirebaseTokenQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Device>();

            if (filter.UserId > 0)
            {
                predicate = predicate.And(a => a.UserId == filter.UserId);
            }

            return predicate;
        }
    }
}