using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Member
{
    public class MemberSelectionModel : BaseModel
    {
        public string? Email { get; set; }

        public string? Firstname { get; set; }

        public string? Lastname { get; set; }
        public string Name
        {
            get
            {
                return $"{this.Firstname ?? ""} {this.Lastname ?? ""}".Trim();
            }
        }
        public List<string>? Ids { get; set; }
    }
}

