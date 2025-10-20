namespace CoreV2.Domain.Models.Chat
{
    // Response model for Create Session API
    public class CreateSessionResponseModel
    {
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Data { get; set; } = string.Empty;
    }
} 