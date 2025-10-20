using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IRedisChatService
    {
        /// <summary>
        /// Lưu tin nhắn vào Redis
        /// </summary>
        Task<bool> SaveMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách tin nhắn từ Redis
        /// </summary>
        Task<List<ChatMessageListModel>> GetMessagesAsync(string chatCode, int skip = 0, int take = 50, string? keyword = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tin nhắn cụ thể theo ID
        /// </summary>
        Task<ChatMessageListModel?> GetMessageAsync(string chatCode, string messageId, string messageCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật tin nhắn trong Redis
        /// </summary>
        Task<bool> UpdateMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tin nhắn khỏi Redis
        /// </summary>
        Task<bool> DeleteMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lưu trạng thái typing của user
        /// </summary>
        Task SetTypingStatusAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy trạng thái typing của user
        /// </summary>
        Task<bool> GetTypingStatusAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lưu thông tin online/offline của user
        /// </summary>
        Task SetUserOnlineStatusAsync(ulong userId, bool isOnline, string connectionId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy thông tin online/offline của user
        /// </summary>
        Task<(bool isOnline, string? connectionId)> GetUserOnlineStatusAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả tin nhắn của một chat
        /// </summary>
        Task<bool> ClearChatMessagesAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số lượng tin nhắn trong chat
        /// </summary>
        Task<long> GetMessageCountAsync(string chatCode, string? keyword = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số lượng tin nhắn của một user cụ thể trong chat
        /// </summary>
        Task<long> GetUserMessageCountAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lưu tin nhắn tạm thời (cho streaming)
        /// </summary>
        Task<bool> SaveTemporaryMessageAsync(string chatCode, string messageId, string content, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật tin nhắn tạm thời
        /// </summary>
        Task<bool> UpdateTemporaryMessageAsync(string chatCode, string messageId, string content, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tin nhắn tạm thời
        /// </summary>
        Task<string?> GetTemporaryMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tin nhắn tạm thời
        /// </summary>
        Task<bool> DeleteTemporaryMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default);
    }
} 