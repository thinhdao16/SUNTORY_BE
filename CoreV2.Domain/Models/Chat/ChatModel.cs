namespace CoreV2.Domain.Models.Chat
{
    public class ChatModel
    {
        public ulong Id { get; set; }

        public string Code { get; set; } = null!;
        public string? Name { get; set; } = null!;
        public string SessionId { get; set; }
        public string CollectionName { get; set; }

        public string? Messages { get; set; }
        public List<object>? ChatMessages { get; set; }

        public int Status { get; set; }
    }
}
