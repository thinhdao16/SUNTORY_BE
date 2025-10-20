using CoreV2.Application.Extensions;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.User;
using System.Linq.Expressions;
using System.Linq;

namespace CoreV2.Application.Features.Friendship.Predicates
{
    public static class UserPredicate
    {
        public static Expression<Func<Domain.Entities.User, bool>> BaseQueryFilter(UserQueryFilter filter)
        {
            var predicate = PredicateBuilder.True<Domain.Entities.User>();
            predicate = predicate.And(a => a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

            if (!string.IsNullOrEmpty(filter.Keyword))
            {
                var keywordPredicate = PredicateBuilder.False<Domain.Entities.User>();
                
                // Tìm kiếm với keyword gốc
                keywordPredicate = keywordPredicate.Or(a =>
                    (a.Firstname != null && a.Firstname.Contains(filter.Keyword)) ||
                    (a.Lastname != null && a.Lastname.Contains(filter.Keyword)) ||
                    ((a.Firstname != null && a.Lastname != null) && 
                     (a.Firstname + " " + a.Lastname).Contains(filter.Keyword)) ||
                    ((a.Lastname != null && a.Firstname != null) && 
                     (a.Lastname + " " + a.Firstname).Contains(filter.Keyword))
                );
                
                // Thêm điều kiện tìm kiếm với keyword không dấu nếu có
                if (!string.IsNullOrEmpty(filter.NormalizedKeyword) && filter.NormalizedKeyword != filter.Keyword)
                {
                    keywordPredicate = keywordPredicate.Or(a =>
                        (a.Firstname != null && a.Firstname.Contains(filter.NormalizedKeyword)) ||
                        (a.Lastname != null && a.Lastname.Contains(filter.NormalizedKeyword)) ||
                        ((a.Firstname != null && a.Lastname != null) && 
                         (a.Firstname + " " + a.Lastname).Contains(filter.NormalizedKeyword)) ||
                        ((a.Lastname != null && a.Firstname != null) && 
                         (a.Lastname + " " + a.Firstname).Contains(filter.NormalizedKeyword))
                    );
                }
                
                predicate = predicate.And(keywordPredicate);
            }

            return predicate;
        }

        public static Func<IQueryable<Domain.Entities.User>, IOrderedQueryable<Domain.Entities.User>> GetOrderBy(string? sortBy, string? sortOrder)
        {
            if (!string.IsNullOrEmpty(sortBy))
            {
                switch (sortBy)
                {
                    case "firstname":
                        return a => sortOrder == "ascend"
                            ? a.OrderBy(c => c.Firstname)
                            : a.OrderByDescending(c => c.Firstname);
                    case "lastname":
                        return a => sortOrder == "ascend"
                            ? a.OrderBy(c => c.Lastname)
                            : a.OrderByDescending(c => c.Lastname);
                    case "email":
                        return a => sortOrder == "ascend"
                            ? a.OrderBy(c => c.Email)
                            : a.OrderByDescending(c => c.Email);
                    case "createDate":
                        return a => sortOrder == "ascend"
                            ? a.OrderBy(c => c.CreateDate)
                            : a.OrderByDescending(c => c.CreateDate);
                    default:
                        return a => a.OrderBy(c => c.Firstname).OrderBy(c => c.Lastname);
                }
            }
            else
            {
                return a => a.OrderBy(c => c.Firstname).OrderBy(c => c.Lastname);
            }
        }
    }
} 