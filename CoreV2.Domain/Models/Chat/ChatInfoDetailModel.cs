namespace CoreV2.Domain.Models.Chat
{
    public class ChatInfoDetailModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? AvatarRoomChat { get; set; }
        public int Type { get; set; }
        public int? Topic { get; set; }
        public ulong? LastMessageId { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
        public ulong? CreateUser { get; set; }
        public DateTime? UpdateDate { get; set; }
        public ulong? UpdateUser { get; set; }
        public string? SessionChatId { get; set; }
        
        // Thông tin participants
        public List<ChatParticipantListModel> Participants { get; set; } = new List<ChatParticipantListModel>();
        
        // Thông tin friendship cho UserVsUser chat
        public bool? IsFriend { get; set; }
        public FriendRequestModel? FriendRequest { get; set; }
        
        // Thông tin last message
        public ChatMessageListModel? LastMessage { get; set; }
    }
} 