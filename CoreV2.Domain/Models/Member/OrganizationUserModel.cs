using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Member
{
    public class OrganizationUserModel : BaseModel
    {
        public ulong? OrganizationId { get; set; }
        public ulong? UserId { get; set; }
        public int Role { get; set; }
        public int Status { get; set; }
    }
}
