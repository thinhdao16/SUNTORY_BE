using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.User
{
    public class FriendRequestListModel : BaseModel
    {
        public ulong? Id { get; set; }
        public string? Code { get; set; }
        public ulong FromUserId { get; set; }
        public ulong ToUserId { get; set; }
        public AppEnums.InviteStatusType InviteStatus { get; set; }
        public string? InviteMessage { get; set; }
        public AppEnums.InviteType InviteType { get; set; }
        public DateTime? CreateDate { get; set; }
        
        // Thông tin của người gửi request
        public UserListModel? FromUser { get; set; }
        
        // Thông tin của người nhận request  
        public UserListModel? ToUser { get; set; }
    }
} 