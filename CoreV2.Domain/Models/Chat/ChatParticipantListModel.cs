namespace CoreV2.Domain.Models.Chat
{
    public class ChatParticipantListModel
    {
        public ulong Id { get; set; }
        public ulong ChatInfoId { get; set; }
        public ulong? UserId { get; set; }
        public ulong? BotInfoId { get; set; }
        public int Type { get; set; }
        public sbyte IsQuiet { get; set; }
        public sbyte IsAdmin { get; set; }
        public DateTime? CreateDate { get; set; }
        
        // ChatInfo information
        public ChatInfoModel ChatInfo { get; set; } = null!;
        
        // User information
        public UserModel? User { get; set; }
        
        // BotInfo information
        public BotInfoModel? BotInfo { get; set; }
    }
    
    public class ChatInfoModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? AvatarRoomChat { get; set; }
        public int Type { get; set; }
        public int? Topic { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
        
        // Thêm thông tin friendship cho UserVsUser chat
        public bool? IsFriend { get; set; }
        public FriendRequestModel? FriendRequest { get; set; }
    }

    public class UserModel
    {
        public ulong Id { get; set; }
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? Avatar { get; set; }
        public string FullName
        {
            get
            {
                return $"{this.Firstname ?? ""} {this.Lastname ?? ""}".Trim();
            }
        }
    }

    public class FriendRequestModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public ulong FromUserId { get; set; }
        public ulong ToUserId { get; set; }
        public int InviteStatus { get; set; }
        public string? InviteMessage { get; set; }
        public int InviteType { get; set; }
        public DateTime? CreateDate { get; set; }
    }

    public class CreateChatResponseModel
    {
        public ChatMessageListModel? UserChatMessage { get; set; }
    }
} 