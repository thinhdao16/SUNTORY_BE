using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Member
{
    public class MemberListModel : BaseModel
    {
        public ulong? Id { get; set; }
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public string FullName
        {
            get
            {
                return $"{this.Firstname ?? ""} {this.Lastname ?? ""}".Trim();
            }
        }
        public required string Email { get; set; }
        public DateTime? BirthDay { get; set; }
        public string? Phone { get; set; }
        public AppEnums.Gender Gender { get; set; }
        public ulong? DefaultOrganizationId { get; set; }
        public string? Avatar { get; set; }
        public AppEnums.UserType Type { get; set; }
        public AppEnums.OrganizationUserRole Role { get; set; }
        public AppEnums.NormalStatus OrganizationUserStatus { get; set; }
        public string? MemberOrganizationNames { get; set; }
    }
}

