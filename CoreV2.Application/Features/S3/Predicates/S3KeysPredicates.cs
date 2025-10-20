using System.Linq.Expressions;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.S3;

namespace CoreV2.Application.Features.S3.Predicates
{
    public static class S3KeysPredicates
    {
        public static Expression<Func<S3fileInfo, bool>> BaseQueryFilter(S3KeysQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<S3fileInfo>();

            if (filter.ChatMessageIds.Count > 0)
            {
                predicate = predicate.And(a => filter.ChatMessageIds.Contains(a.ChatMessageId.Value));
            }

            predicate = predicate.And(a => a.Status == filter.Status.Value);

            return predicate;
        }
    }
}