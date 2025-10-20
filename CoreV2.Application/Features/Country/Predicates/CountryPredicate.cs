using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Country;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Country.Predicates
{
    public static class CountryPredicate
    {
        public static Expression<Func<Domain.Entities.Country, bool>> BaseCommandFilter(CountryCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Country>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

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

        public static Expression<Func<Domain.Entities.Country, bool>> BaseQueryFilter(CountryQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Country>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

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
    }
}

