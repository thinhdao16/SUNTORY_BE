namespace CoreV2.Domain.Models.Chat
{
    public class ChatMessageDto
    {
        public string Id { get; set; }
        public string Role { get; set; }
        public object? Content { get; set; } // Hoặc dùng JToken/JArray
    }
}
