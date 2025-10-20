namespace CoreV2.Application.Services
{
    public interface IUnreadCountNotificationService
    {
        /// <summary>
        /// Gửi notification khi unread count của một user thay đổi
        /// </summary>
        Task<bool> NotifyUnreadCountChangedAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi notification khi unread counts của nhiều user thay đổi
        /// </summary>
        Task<bool> NotifyUnreadCountsChangedAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi notification khi unread count được reset về 0 (user đã đọc tin nhắn)
        /// </summary>
        Task<bool> NotifyUnreadCountResetAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi notification khi unread count được tăng lên (có tin nhắn mới)
        /// </summary>
        Task<bool> NotifyUnreadCountIncrementedAsync(string chatCode, ulong userId, int newUnreadCount, CancellationToken cancellationToken = default);
    }
} 