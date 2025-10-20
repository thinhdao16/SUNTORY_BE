using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Organization
{
    public class OrganizationListModel : BaseModel
    {
        public ulong Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public string? Email { get; set; }

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? Logo { get; set; }
        public string? LogoLink { get; set; }

        public int Status { get; set; }
    }
}

