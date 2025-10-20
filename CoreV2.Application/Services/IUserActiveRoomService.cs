using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IUserActiveRoomService
    {
        /// <summary>
        /// Đánh dấu user đang active trong một room chat
        /// </summary>
        Task<bool> SetUserActiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đánh dấu user không còn active trong một room chat
        /// </summary>
        Task<bool> SetUserInactiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách các room chat mà user đang active
        /// </summary>
        Task<List<string>> GetUserActiveRoomsAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số lượng user đang active trong một room chat
        /// </summary>
        Task<int> GetActiveUserCountInRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách user đang active trong một room chat
        /// </summary>
        Task<List<ulong>> GetActiveUsersInRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra xem user có đang active trong room chat không
        /// </summary>
        Task<bool> IsUserActiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả trạng thái active của user (khi user disconnect)
        /// </summary>
        Task<bool> RemoveUserFromAllRoomsAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa tất cả user khỏi một room chat (khi room bị xóa)
        /// </summary>
        Task<bool> RemoveAllUsersFromRoomAsync(string chatCode, CancellationToken cancellationToken = default);
    }
} 