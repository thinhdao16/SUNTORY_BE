using CoreV2.Domain.Models.Member;

namespace CoreV2.Domain.Models.Organization
{
    public class OrganizationModel
    {
        public ulong Id { get; set; }

        public string Code { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public string? Email { get; set; }
        public string? Phone { get; set; }
        public ulong? PhoneCountryId { get; set; }
        public ulong? CountryId { get; set; }

        public string? Address { get; set; }

        public string? Logo { get; set; }

        public string? LogoLink { get; set; }

        public int Status { get; set; }
        public List<OrganizationUserModel>? OrganizationUsers { get; set; }
    }
}
