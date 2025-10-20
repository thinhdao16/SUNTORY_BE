using System.Linq.Expressions;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Filters.Food;

namespace CoreV2.Application.Features.Food.Predicates
{
    public class ListFoodPredicate
    {
        public static Expression<Func<CoreV2.Domain.Entities.Food, bool>> GetPredicate(ListFoodQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<CoreV2.Domain.Entities.Food>();

            predicate = predicate.And(a => a.HistoryId == filter.HistoryId);

            predicate = predicate.And(a => a.Status == filter.Status);

            return predicate;
        }
    }
}