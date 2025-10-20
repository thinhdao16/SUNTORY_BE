using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Organization
{
    public class OrganizationSelectionModel : BaseSelectionModel
    {
        public string? Name { get; set; }
        public List<string>? Ids { get; set; }
    }
}

