using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Member
{
    public class MemberListFilter : BasePaginationQuery
    {
        public string? Keyword { get; set; }
    }
}

