namespace CoreV2.Application.Services
{
    /// <summary>
    /// Service xử lý việc đếm và gửi notification về số lượng RoomChat chưa đọc và FriendRequest chưa xử lý
    /// </summary>
    public interface INotificationCountService
    {
        /// <summary>
        /// Đếm và gửi notification về số lượng RoomChat chưa đọc và FriendRequest pending cho một user
        /// </summary>
        /// <param name="userId">ID của user cần gửi notification</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendNotificationCountsToUserAsync(ulong userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Đếm và gửi notification về số lượng RoomChat chưa đọc và FriendRequest pending cho nhiều users
        /// </summary>
        /// <param name="userIds">Danh sách ID của users cần gửi notification</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendNotificationCountsToUsersAsync(IEnumerable<ulong> userIds, CancellationToken cancellationToken = default);
    }
} 