using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Member
{
    public class MemberModel : BaseModel
    {
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public required string Email { get; set; }
        public DateTime? BirthDay { get; set; }
        public string? Phone { get; set; }
        public AppEnums.Gender? Gender { get; set; }
        public string? Avatar { get; set; }
        public AppEnums.UserType? Type { get; set; }
        public AppEnums.OrganizationUserRole Role { get; set; }
        public AppEnums.NormalStatus OrganizationUserStatus { get; set; }
        public List<OrganizationUserModel>? OrganizationUsers { get; set; }
    }
}
