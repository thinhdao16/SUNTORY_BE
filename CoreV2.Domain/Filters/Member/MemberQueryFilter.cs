using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Member
{
    public class MemberQueryFilter : BaseFields
    {
        public ulong Id { get; set; }
        public string? Email { get; set; }
        public List<ulong>? Ids { get; set; }
        public string? Name { get; set; }
    }
}
