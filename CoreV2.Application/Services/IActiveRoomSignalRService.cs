using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IActiveRoomSignalRService
    {
        /// <summary>
        /// Ping user active room thông qua SignalR
        /// </summary>
        Task<bool> PingUserActiveRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Set user inactive trong room thông qua SignalR
        /// </summary>
        Task<bool> SetUserInactiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi thông báo active room status đến tất cả user trong room
        /// </summary>
        Task NotifyActiveRoomStatusAsync(string chatCode, ulong userId, bool isActive, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi thông báo user count thay đổi trong room
        /// </summary>
        Task NotifyUserCountChangedAsync(string chatCode, int activeUserCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi thông báo user list thay đổi trong room
        /// </summary>
        Task NotifyUserListChangedAsync(string chatCode, List<ulong> activeUserIds, CancellationToken cancellationToken = default);
    }
} 