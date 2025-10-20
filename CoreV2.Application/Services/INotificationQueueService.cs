using CoreV2.Domain.Models.Firebase;

namespace CoreV2.Application.Services
{
    public interface INotificationQueueService
    {
        /// <summary>
        /// Thêm notification vào hàng đợi Redis
        /// </summary>
        Task EnqueueNotificationAsync(NotificationQueueModel notification, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy tất cả notifications từ hàng đợi Redis
        /// </summary>
        Task<List<NotificationQueueModel>> DequeueAllNotificationsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa notifications đã xử lý khỏi hàng đợi
        /// </summary>
        Task RemoveProcessedNotificationsAsync(List<string> notificationIds, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy số lượng notifications trong hàng đợi
        /// </summary>
        Task<long> GetQueueCountAsync(CancellationToken cancellationToken = default);
    }
} 