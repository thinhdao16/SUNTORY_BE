namespace CoreV2.Application.Services
{
    public interface IUnreadCountSyncService
    {
        /// <summary>
        /// Sync unread count từ Redis về Database
        /// </summary>
        Task<bool> SyncUnreadCountsFromRedisToDatabaseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Sync unread count của một room chat cụ thể
        /// </summary>
        Task<bool> SyncUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sync unread count của một user cụ thể trong room
        /// </summary>
        Task<bool> SyncUnreadCountForUserInRoomAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);
    }
} 