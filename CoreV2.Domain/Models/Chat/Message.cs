namespace CoreV2.Domain.Models.Chat
{
    public class Message
    {
        public string Id { get; set; }  // ID của tin nhắn
        public string Role { get; set; }  // "user", "assistant", "tool"
        public object? Content { get; set; } // Có thể là string hoặc object (tool-call)
    }
}
