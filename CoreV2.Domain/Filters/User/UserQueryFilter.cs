using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.User
{
    public class UserQueryFilter : BasePaginationQuery
    {
        public string? Keyword { get; set; }
        public string? NormalizedKeyword { get; set; }
        public string? SortBy { get; set; }
        public string? SortOrder { get; set; }
    }
} 