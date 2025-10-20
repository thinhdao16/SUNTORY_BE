using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Organization
{
    public class OrganizationCommandFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public List<ulong>? Ids { get; set; }
    }
}

