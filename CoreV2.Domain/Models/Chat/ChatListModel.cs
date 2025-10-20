using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Chat
{
    public class ChatListModel : BaseModel
    {
        public string? Messages { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
    }
}

