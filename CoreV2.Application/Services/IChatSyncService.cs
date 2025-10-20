using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IChatSyncService
    {
        /// <summary>
        /// Đồng bộ thông tin room chat khi có tin nhắn mới
        /// </summary>
        Task SyncRoomChatOnNewMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ thông tin room chat khi có tin nhắn được cập nhật
        /// </summary>
        Task SyncRoomChatOnMessageUpdateAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ thông tin room chat khi có tin nhắn bị xóa
        /// </summary>
        Task SyncRoomChatOnMessageDeleteAsync(string chatCode, string messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ thông tin room chat khi user đọc tin nhắn
        /// </summary>
        Task SyncRoomChatOnMessageReadAsync(ulong userId, string chatCode, ulong messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ toàn bộ dữ liệu room chat từ database sang Redis
        /// </summary>
        Task SyncAllRoomChatsFromDatabaseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ room chat cụ thể từ database sang Redis
        /// </summary>
        Task SyncRoomChatFromDatabaseAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ danh sách room chat của user từ database sang Redis
        /// </summary>
        Task SyncUserRoomChatsFromDatabaseAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa cache Redis khi room chat bị xóa
        /// </summary>
        Task ClearRoomChatCacheAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa cache Redis khi user rời khỏi room chat
        /// </summary>
        Task ClearUserRoomChatCacheAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        #region ChatMessage Sync Methods

        /// <summary>
        /// Đồng bộ tất cả tin nhắn chat từ database vào Redis
        /// </summary>
        Task SyncAllChatMessagesFromDatabaseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ tin nhắn của một room chat cụ thể từ database vào Redis
        /// </summary>
        Task SyncChatMessagesByRoomFromDatabaseAsync(string chatCode, int pageSize = 50, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ tin nhắn cụ thể từ database vào Redis
        /// </summary>
        Task SyncChatMessageFromDatabaseAsync(string chatCode, ulong messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ tin nhắn của user từ database (tất cả các room mà user tham gia)
        /// </summary>
        Task SyncUserChatMessagesFromDatabaseAsync(ulong userId, int pageSize = 50, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa cache tin nhắn của một room chat cụ thể
        /// </summary>
        Task ClearChatMessagesCacheAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Làm mới cache tin nhắn của một room chat (xóa và sync lại từ database)
        /// </summary>
        Task RefreshChatMessagesCacheAsync(string chatCode, int pageSize = 50, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đồng bộ tin nhắn mới nhất của room từ database (lấy N tin nhắn cuối)
        /// </summary>
        Task SyncLatestChatMessagesFromDatabaseAsync(string chatCode, int takeCount = 20, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra và đồng bộ tin nhắn bị thiếu trong Redis so với database
        /// </summary>
        Task SyncMissingChatMessagesAsync(string chatCode, CancellationToken cancellationToken = default);

        #endregion
    }
} 