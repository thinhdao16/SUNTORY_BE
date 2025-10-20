namespace CoreV2.Domain.Models.Chat
{
    public class ChatHistoryModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? AvatarRoomChat { get; set; }
        public int Type { get; set; }
        public int? Topic { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
        public DateTime? UpdateDate { get; set; }

        // Số tin nhắn chưa đọc
        public long UnreadCount { get; set; }
        
        // Thêm thông tin ChatMessage đầy đủ cho LastMessage
        public ChatMessageListModel? LastMessageInfo { get; set; }
        
        // Thêm thông tin Gender của đối phương (chỉ cho UserVsUser chat)
        public int? Gender { get; set; }
        
        // Thông tin friendship cho UserVsUser chat
        public bool? IsFriend { get; set; }
        public FriendRequestModel? FriendRequest { get; set; }
        
        // Trạng thái IsQuiet của user hiện tại trong room chat này
        public bool IsQuiet { get; set; }
    }
}
