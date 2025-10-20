using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Firebase;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class NotificationQueueService : INotificationQueueService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<NotificationQueueService> _logger;
        private readonly IDatabase _database;
        private const string QUEUE_KEY = "notification_queue";
        private const string PROCESSING_SET_KEY = "notification_processing_set";

        public NotificationQueueService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<NotificationQueueService> logger)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
        }

        public async Task EnqueueNotificationAsync(NotificationQueueModel notification, CancellationToken cancellationToken = default)
        {
            try
            {
                var notificationJson = JsonSerializer.Serialize(notification);
                
                // Sử dụng sorted set với priority (score) để sắp xếp theo độ ưu tiên và thời gian
                var score = notification.Priority * 1000000000 + notification.CreatedAt.Ticks / 10000; // Priority * 1B + timestamp in milliseconds
                
                await _database.SortedSetAddAsync(QUEUE_KEY, notificationJson, score);
                
                _logger.LogInformation($"Enqueued notification {notification.Id} for {notification.UserIds.Count} users with priority {notification.Priority}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing notification {notification.Id}");
                throw;
            }
        }

        public async Task<List<NotificationQueueModel>> DequeueAllNotificationsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var notifications = new List<NotificationQueueModel>();
                
                // Lấy tất cả notifications từ sorted set (theo thứ tự priority và thời gian)
                var notificationJsons = await _database.SortedSetRangeByScoreAsync(QUEUE_KEY, order: Order.Descending);
                
                if (notificationJsons.Length == 0)
                {
                    return notifications;
                }

                // Chuyển notifications sang processing set để tránh xử lý trùng lặp
                var processingTasks = new List<Task>();
                
                foreach (var notificationJson in notificationJsons)
                {
                    try
                    {
                        var notification = JsonSerializer.Deserialize<NotificationQueueModel>(notificationJson.ToString());
                        if (notification != null)
                        {
                            notifications.Add(notification);
                            
                            // Thêm vào processing set với expiration time (5 phút)
                            processingTasks.Add(_database.SetAddAsync(PROCESSING_SET_KEY, notification.Id));
                        }
                    }
                    catch (JsonException jsonEx)
                    {
                        _logger.LogError(jsonEx, $"Error deserializing notification: {notificationJson}");
                    }
                }

                // Thực hiện tất cả operations đồng thời
                await Task.WhenAll(processingTasks);
                
                // Set expiration cho processing set (5 phút)
                await _database.KeyExpireAsync(PROCESSING_SET_KEY, TimeSpan.FromMinutes(5));
                
                // Xóa tất cả notifications đã lấy khỏi queue
                if (notificationJsons.Length > 0)
                {
                    await _database.SortedSetRemoveAsync(QUEUE_KEY, notificationJsons);
                }
                
                _logger.LogInformation($"Dequeued {notifications.Count} notifications from queue");
                return notifications;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dequeuing notifications from queue");
                return new List<NotificationQueueModel>();
            }
        }

        public async Task RemoveProcessedNotificationsAsync(List<string> notificationIds, CancellationToken cancellationToken = default)
        {
            try
            {
                if (!notificationIds.Any())
                    return;

                // Xóa khỏi processing set
                var removeValues = notificationIds.Select(id => (RedisValue)id).ToArray();
                await _database.SetRemoveAsync(PROCESSING_SET_KEY, removeValues);
                
                _logger.LogInformation($"Removed {notificationIds.Count} processed notifications from processing set");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing processed notifications: {string.Join(", ", notificationIds)}");
            }
        }

        public async Task<long> GetQueueCountAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _database.SortedSetLengthAsync(QUEUE_KEY);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting queue count");
                return 0;
            }
        }

        /// <summary>
        /// Kiểm tra xem notification có đang được xử lý không
        /// </summary>
        public async Task<bool> IsNotificationProcessingAsync(string notificationId, CancellationToken cancellationToken = default)
        {
            try
            {
                return await _database.SetContainsAsync(PROCESSING_SET_KEY, notificationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking notification processing status: {notificationId}");
                return false;
            }
        }

        /// <summary>
        /// Lấy số lượng notifications đang được xử lý
        /// </summary>
        public async Task<long> GetProcessingCountAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _database.SetLengthAsync(PROCESSING_SET_KEY);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting processing count");
                return 0;
            }
        }
    }
} 