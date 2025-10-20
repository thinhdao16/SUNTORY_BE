using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.Organization
{
    public class OrganizationQueryFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public List<ulong>? Ids { get; set; }
        public string? Name { get; set; }
        public List<int>? Statuses { get; set; }
        public string? Keyword { get; set; }
    }
}

