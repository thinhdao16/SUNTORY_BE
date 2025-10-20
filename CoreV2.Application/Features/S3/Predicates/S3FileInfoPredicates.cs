using System.Linq.Expressions;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Filters.S3;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.S3.Predicates
{
    public static class S3FileInfoPredicates
    {
        public static Expression<Func<S3fileInfo, bool>> BaseQueryFilter(S3FileInfoQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<S3fileInfo>();

            if (filter.UserId.HasValue)
            {
                predicate = predicate.And(a => a.UserId == filter.UserId);
            }

            if (filter.Id.HasValue)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }
            
            predicate = predicate.And(a => a.Status == filter.Status.Value);
            
            return predicate;
        }
    }
}