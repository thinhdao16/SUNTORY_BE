using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.Language.Predicates
{
    public static class LanguagePredicate
    {
        public static Expression<Func<Domain.Entities.Language, bool>> BaseCommandFilter(ulong Id, BaseFields command)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Language>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (Id > 0)
            {
                predicate = predicate.And(a => a.Id == Id);
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.Language, bool>> BaseQueryFilter(ulong Id, BaseFields query)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.Language>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (Id > 0)
            {
                predicate = predicate.And(a => a.Id == Id);
            }

            return predicate;
        }
    }
}

