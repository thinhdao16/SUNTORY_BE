using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface ITypingService
    {
        /// <summary>
        /// Cập nhật trạng thái typing của user trong room
        /// </summary>
        Task UpdateTypingStatusAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật trạng thái typing của user trong room và gửi SignalR notification
        /// </summary>
        Task UpdateTypingStatusWithNotificationAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách user đang typing trong room
        /// </summary>
        Task<List<TypingUserModel>> GetTypingUsersAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách user đang typing trong room với thông tin đầy đủ (có cache)
        /// </summary>
        Task<List<TypingUserModel>> GetTypingUsersWithFullInfoAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa trạng thái typing của user khỏi room
        /// </summary>
        Task RemoveTypingStatusAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả trạng thái typing trong room (khi room bị xóa)
        /// </summary>
        Task ClearTypingStatusAsync(string chatCode, CancellationToken cancellationToken = default);
    }
} 