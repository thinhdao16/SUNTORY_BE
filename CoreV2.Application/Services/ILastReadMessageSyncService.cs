namespace CoreV2.Application.Services
{
    public interface ILastReadMessageSyncService
    {
        /// <summary>
        /// Sync tất cả last read messages từ Redis về Database
        /// </summary>
        Task<bool> SyncLastReadMessagesFromRedisToDatabaseAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Sync last read messages cho một room chat cụ thể
        /// </summary>
        Task<bool> SyncLastReadMessagesForRoomAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sync last read message cho một user trong room chat cụ thể
        /// </summary>
        Task<bool> SyncLastReadMessageForUserInRoomAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default);
    }
} 