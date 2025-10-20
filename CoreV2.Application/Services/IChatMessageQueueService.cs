using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Organization;

namespace CoreV2.Application.Services
{
    public interface IChatMessageQueueService
    {
        /// <summary>
        /// Thêm tin nhắn vào queue để lưu vào DB
        /// </summary>
        Task<bool> EnqueueMessageAsync(ChatMessageQueueModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tin nhắn từ queue để xử lý
        /// </summary>
        Task<ChatMessageQueueModel?> DequeueMessageAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số lượng tin nhắn trong queue
        /// </summary>
        Task<long> GetQueueLengthAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả tin nhắn trong queue (cho testing)
        /// </summary>
        Task<bool> ClearQueueAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Model cho tin nhắn trong queue
    /// </summary>
    public class ChatMessageQueueModel
    {
        public string ChatCode { get; set; } = "";
        public string MessageText { get; set; } = "";
        public ulong UserId { get; set; }
        public List<MediaCreateChatModel>? Files { get; set; }
        public ulong? ReplyToMessageId { get; set; }
        public string? ReplyToMessageCode { get; set; }
        public string MessageId { get; set; } = "";
        public DateTime EnqueuedAt { get; set; } = DateTime.UtcNow;
        public int RetryCount { get; set; } = 0;
        public string? ErrorMessage { get; set; }
    }
} 