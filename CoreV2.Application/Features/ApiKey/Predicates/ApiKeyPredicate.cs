using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.ApiKey;
using System.Linq.Expressions;

namespace CoreV2.Application.Features.ApiKey.Predicates
{
    public static class ApiKeyPredicate
    {
        public static Expression<Func<Domain.Entities.ApiKey, bool>> BaseCommandFilter(ApiKeyCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> ApiKeyInActiveCommandFilter(ApiKeyCommandFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
            predicate = predicate.And(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.InActive))
                                  .And(a => a.ApiKeyValue.Trim().Equals(filter.ApiKeyValue.Trim()));
            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> BaseQueryFilter(ApiKeyQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));
            predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }
            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> GetDetailApiKeyQueryFilter(ApiKeyQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();

            if (!filter.UserType.IsAdmin())
            {
                predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));
                predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);
            }

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> AdminPaginationQueryFilter(ApiKeyQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();

            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> DetailUserOrganizationQueryFilter(ApiKeyQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));
            predicate = predicate.And(a => a.OrganizationId == filter.OrganizationId);

            return predicate;
        }

        public static Expression<Func<Domain.Entities.ApiKey, bool>> ListQueryFilter(ApiKeyQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.ApiKey>();
            predicate = predicate.And(a => a.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove));
            predicate = predicate.And(a => a.CreateUser == filter.UserId);

            if (filter.Id > 0)
            {
                predicate = predicate.And(a => a.Id == filter.Id);
            }

            return predicate;
        }
    }
}

