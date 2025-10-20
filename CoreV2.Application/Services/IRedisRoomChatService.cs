using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IRedisRoomChatService
    {
        /// <summary>
        /// Lưu thông tin room chat vào Redis
        /// </summary>
        Task<bool> SaveRoomChatAsync(string chatCode, ChatHistoryModel roomChat, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy thông tin room chat từ Redis
        /// </summary>
        Task<ChatHistoryModel?> GetRoomChatAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật thông tin room chat trong Redis
        /// </summary>
        Task<bool> UpdateRoomChatAsync(string chatCode, ChatHistoryModel roomChat, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa thông tin room chat khỏi Redis
        /// </summary>
        Task<bool> DeleteRoomChatAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lưu danh sách room chat của user vào Redis
        /// </summary>
        Task<bool> SaveUserRoomChatsAsync(ulong userId, List<ChatHistoryModel> roomChats, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách room chat của user từ Redis
        /// </summary>
        Task<List<ChatHistoryModel>> GetUserRoomChatsAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật danh sách room chat của user trong Redis
        /// </summary>
        Task<bool> UpdateUserRoomChatsAsync(ulong userId, List<ChatHistoryModel> roomChats, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa danh sách room chat của user khỏi Redis
        /// </summary>
        Task<bool> DeleteUserRoomChatsAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Thêm room chat vào danh sách của user
        /// </summary>
        Task<bool> AddRoomChatToUserAsync(ulong userId, ChatHistoryModel roomChat, CancellationToken cancellationToken = default);

        /// <summary>
        /// Thêm room chat vào danh sách của user với fallback từ database
        /// </summary>
        Task<bool> AddRoomChatToUserWithDatabaseFallbackAsync(ulong userId, ChatHistoryModel roomChat, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa room chat khỏi danh sách của user
        /// </summary>
        Task<bool> RemoveRoomChatFromUserAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật thông tin tin nhắn cuối cùng của room chat
        /// </summary>
        Task<bool> UpdateLastMessageAsync(string chatCode, ChatMessageListModel lastMessage, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật số tin nhắn chưa đọc của user trong room chat (theo room)
        /// </summary>
        Task<bool> UpdateUnreadCountForUserAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật số tin nhắn chưa đọc của user trong room chat và gửi SignalR notification
        /// Trả về tất cả unread counts của room chat
        /// </summary>
        Task<Dictionary<ulong, int>> UpdateUnreadCountForUserWithNotificationAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật unread count cho nhiều user trong room chat và gửi SignalR notification
        /// </summary>
        Task<bool> UpdateUnreadCountsForUsersWithNotificationAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi SignalR notification về unread count thay đổi cho một user
        /// </summary>
        Task<bool> NotifyUnreadCountChangedAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default);
        

        /// <summary>
        /// Gửi SignalR notification về unread counts thay đổi cho nhiều user
        /// </summary>
        Task<bool> NotifyUnreadCountsChangedAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số tin nhắn chưa đọc của user trong room chat (theo room)
        /// </summary>
        Task<int> GetUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tất cả unread count của một room chat
        /// </summary>
        Task<Dictionary<ulong, int>> GetAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa unread count của user trong room chat
        /// </summary>
        Task<bool> RemoveUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả unread count của room chat
        /// </summary>
        Task<bool> RemoveAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra xem room chat có tồn tại trong Redis không
        /// </summary>
        Task<bool> RoomChatExistsAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra xem user có danh sách room chat trong Redis không
        /// </summary>
        Task<bool> UserRoomChatsExistAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả dữ liệu room chat khỏi Redis
        /// </summary>
        Task<bool> ClearAllRoomChatsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra và sync dữ liệu từ database nếu Redis không có
        /// </summary>
        Task<bool> EnsureUserRoomChatsSyncedAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật unread count cho một room chat trong danh sách room chat của user
        /// </summary>
        Task<bool> UpdateUnreadCountInUserRoomChatsAsync(ulong userId, string chatCode, int unreadCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lưu last read message ID của user trong room chat
        /// </summary>
        Task<bool> SetLastReadMessageAsync(string chatCode, ulong userId, ulong messageId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy last read message ID của user trong room chat
        /// </summary>
        Task<ulong?> GetLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tất cả last read message IDs của một room chat
        /// </summary>
        Task<Dictionary<ulong, ulong>> GetAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa last read message của user trong room chat
        /// </summary>
        Task<bool> RemoveLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả last read messages của room chat
        /// </summary>
        Task<bool> RemoveAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy message ID mới nhất của room chat
        /// </summary>
        Task<ulong?> GetLatestMessageIdAsync(string chatCode, CancellationToken cancellationToken = default);
    }
} 