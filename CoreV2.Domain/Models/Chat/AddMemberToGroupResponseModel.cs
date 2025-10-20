namespace CoreV2.Domain.Models.Chat
{
    public class AddMemberToGroupResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public List<ChatParticipantListModel> NewParticipants { get; set; } = new List<ChatParticipantListModel>();
        public List<ulong> AddedUserIds { get; set; } = new List<ulong>();
    }
} 