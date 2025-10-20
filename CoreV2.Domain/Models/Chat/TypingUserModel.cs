namespace CoreV2.Domain.Models.Chat
{
    public class TypingUserModel
    {
        /// <summary>
        /// ID của user
        /// </summary>
        public ulong UserId { get; set; }

        /// <summary>
        /// Tên hiển thị của user
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Avatar của user
        /// </summary>
        public string? Avatar { get; set; }

        /// <summary>
        /// Thời gian bắt đầu typing (Unix timestamp)
        /// </summary>
        public long TypingStartTime { get; set; }

        /// <summary>
        /// Thời gian typing bắt đầu (DateTime)
        /// </summary>
        public DateTime TypingStartDateTime => DateTimeOffset.FromUnixTimeMilliseconds(TypingStartTime).DateTime;
    }
} 