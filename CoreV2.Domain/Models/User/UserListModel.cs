using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Chat;

namespace CoreV2.Domain.Models.User
{
    public class UserListModel : BaseModel
    {
        public ulong? Id { get; set; }
        public string? Code { get; set; }
        public string? UserName { get; set; }
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public string FullName
        {
            get
            {
                return $"{this.Firstname ?? ""} {this.Lastname ?? ""}".Trim();
            }
        }
        public string? Email { get; set; }
        public DateTime? BirthDay { get; set; }
        public string? Phone { get; set; }
        public AppEnums.Gender Gender { get; set; }
        public string? Avatar { get; set; }
        public AppEnums.UserType Type { get; set; }
        public int? Height { get; set; }
        public int? Weight { get; set; }
        public bool IsFriend { get; set; }
        
        // Thông tin về lời mời kết bạn
        public FriendRequestListModel? FriendRequest { get; set; }
        
        // Biết user hiện tại có phải là người gửi friend request hay không
        public bool? IsRequestSender { get; set; }
        
        // Thông tin RoomChat giữa user hiện tại và friend này
        public ChatInfoModel? RoomChat { get; set; }
    }
} 