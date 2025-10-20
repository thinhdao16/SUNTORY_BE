using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.TranslationLanguage;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.TranslationLanguage.Predicates
{
    public static class TranslationLanguagePredicate
    {
        public static Expression<Func<Domain.Entities.TranslationLanguage, bool>> BaseQueryFilter(TranslationLanguageQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.TranslationLanguage>();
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