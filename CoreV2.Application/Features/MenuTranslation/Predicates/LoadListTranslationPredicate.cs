using System.Linq.Expressions;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Menu;

namespace CoreV2.Application.Features.MenuTranslation.Predicates
{
    public class LoadListTranslationPredicate
    {
        public static Expression<Func<MenuTranslationHistory, bool>> GetPredicate(MenuListQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<MenuTranslationHistory>();
            // if (!string.IsNullOrEmpty(name))
            // {
            //     predicate = predicate.And(a => a.MenuTranslation.Name.Contains(name));
            // }

            predicate = predicate.And(a => a.UserId == filter.UserId);

            predicate = predicate.And(a => a.Status == filter.Status);
            
            return predicate;
        }
    }
}