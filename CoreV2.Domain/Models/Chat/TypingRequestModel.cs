namespace CoreV2.Domain.Models.Chat
{
    public class TypingRequestModel
    {
        /// <summary>
        /// ID của room chat
        /// </summary>
        public string RoomId { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái typing: "on" hoặc "off"
        /// </summary>
        public string Status { get; set; } = string.Empty;
    }
} 