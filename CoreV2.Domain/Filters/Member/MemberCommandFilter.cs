using CoreV2.Domain.Models.Common;
namespace CoreV2.Domain.Filters.Member
{
    public class MemberCommandFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public ulong? OrganizationId { get; set; }
        public ulong? OrganizationUserId { get; set; }
        public List<ulong>? Ids { get; set; }
    }
}
