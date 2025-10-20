using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Firebase;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace CoreV2.Infrastructure.ScheduledJobs
{
    public class NotificationFirebaseJob : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NotificationFirebaseJob> _logger;
        private readonly TimeSpan _processingInterval = TimeSpan.FromSeconds(1);

        public NotificationFirebaseJob(
            IServiceProvider serviceProvider,
            ILogger<NotificationFirebaseJob> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[JOB NOTIFICATION FIREBASE] Notification Background Service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessNotificationQueueAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing notification queue");
                }

                await Task.Delay(_processingInterval, stoppingToken);
            }

            _logger.LogInformation("[JOB NOTIFICATION FIREBASE] Notification Background Service stopped");
        }

        private async Task ProcessNotificationQueueAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            
            var notificationQueueService = scope.ServiceProvider.GetRequiredService<INotificationQueueService>();
            var firebaseService = scope.ServiceProvider.GetRequiredService<IFirebaseService>();
            var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
            var notificationHistoryRepository = scope.ServiceProvider.GetRequiredService<INotificationHistoryRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            try
            {
                // 1. Lấy tất cả notifications từ queue
                var queuedNotifications = await notificationQueueService.DequeueAllNotificationsAsync(cancellationToken);
                
                if (!queuedNotifications.Any())
                {
                    return; // Không có notifications để xử lý
                }

                _logger.LogInformation($"Processing {queuedNotifications.Count} notifications from queue");

                // 2. Tổng hợp notifications theo user
                var batchedNotifications = await BatchNotificationsByUserAsync(queuedNotifications, deviceRepository, cancellationToken);
                
                if (!batchedNotifications.Any())
                {
                    _logger.LogInformation("No valid firebase tokens found for queued notifications");
                    await notificationQueueService.RemoveProcessedNotificationsAsync(
                        queuedNotifications.Select(n => n.Id).ToList(), cancellationToken);
                    return;
                }

                // 3. Gửi notifications
                var processedNotificationIds = new List<string>();
                
                foreach (var batch in batchedNotifications)
                {
                    var notificationHistory = await SendBatchNotificationAsync(batch, firebaseService, cancellationToken);
                    
                    // 4. Lưu lịch sử notification
                    if (notificationHistory != null)
                    {
                        await SaveNotificationHistoryAsync(notificationHistory, notificationHistoryRepository, unitOfWork, cancellationToken);
                    }
                    
                    processedNotificationIds.AddRange(batch.QueueIds);
                }

                // 5. Xóa notifications đã xử lý khỏi queue
                if (processedNotificationIds.Any())
                {
                    await notificationQueueService.RemoveProcessedNotificationsAsync(processedNotificationIds, cancellationToken);
                    _logger.LogInformation($"Processed and removed {processedNotificationIds.Count} notifications from queue");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessNotificationQueueAsync");
            }
        }

        private async Task<List<NotificationBatchModel>> BatchNotificationsByUserAsync(
            List<NotificationQueueModel> notifications, 
            IDeviceRepository deviceRepository, 
            CancellationToken cancellationToken)
        {
            var batches = new List<NotificationBatchModel>();
            
            // Nhóm notifications theo user
            var userNotifications = new Dictionary<ulong, List<NotificationQueueModel>>();
            
            foreach (var notification in notifications)
            {
                foreach (var userId in notification.UserIds)
                {
                    if (!userNotifications.ContainsKey(userId))
                    {
                        userNotifications[userId] = new List<NotificationQueueModel>();
                    }
                    userNotifications[userId].Add(notification);
                }
            }

            // Tạo batch cho từng user
            foreach (var kvp in userNotifications)
            {
                var userId = kvp.Key;
                var userNotifs = kvp.Value;
                
                // Lấy Firebase tokens của user
                var firebaseTokens = await GetUserFirebaseTokensAsync(userId, deviceRepository, cancellationToken);
                
                if (!firebaseTokens.Any())
                {
                    _logger.LogInformation($"No Firebase tokens found for user {userId}");
                    continue;
                }

                // Tổng hợp notifications - ưu tiên notification mới nhất
                var latestNotification = userNotifs.OrderByDescending(n => n.CreatedAt).First();
                var allQueueIds = userNotifs.Select(n => n.Id).ToList();

                // Tạo title và body tổng hợp
                string title, body;
                if (userNotifs.Count == 1)
                {
                    title = latestNotification.Title;
                    body = latestNotification.Body;
                }
                else
                {
                    // Nếu có nhiều notifications, tạo summary
                    var chatNotifications = userNotifs.Where(n => n.NotificationType == Convert.ToInt32(AppEnums.NotificationType.ChatMassage)).ToList();
                    if (chatNotifications.Count > 1)
                    {
                        title = "WayJet";
                        body = $"You have {chatNotifications.Count} new messages";
                    }
                    else
                    {
                        title = latestNotification.Title;
                        body = latestNotification.Body;
                    }
                }

                var batch = new NotificationBatchModel
                {
                    UserId = userId,
                    FirebaseTokens = firebaseTokens,
                    Title = title,
                    Body = body,
                    UrlImage = latestNotification.UrlImage, // Sử dụng UrlImage của notification mới nhất
                    Data = latestNotification.Data, // Sử dụng data của notification mới nhất
                    NotificationType = latestNotification.NotificationType,
                    QueueIds = allQueueIds
                };

                batches.Add(batch);
            }

            return batches;
        }

        private async Task<List<string>> GetUserFirebaseTokensAsync(ulong userId, IDeviceRepository deviceRepository, CancellationToken cancellationToken)
        {
            try
            {
                var devices = await deviceRepository.Get(d => 
                    d.UserId == userId &&
                    d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    d.DeleteDate == null &&
                    !string.IsNullOrEmpty(d.FirebaseToken) &&
                    d.IsLogout == 0) // Chỉ lấy devices chưa logout
                    .ToListAsync(cancellationToken);

                return devices.Where(d => !string.IsNullOrEmpty(d.FirebaseToken))
                            .Select(d => d.FirebaseToken)
                            .ToList()!;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting Firebase tokens for user {userId}");
                return new List<string>();
            }
        }

        private async Task<NotificationHistory?> SendBatchNotificationAsync(
            NotificationBatchModel batch, 
            IFirebaseService firebaseService, 
            CancellationToken cancellationToken)
        {
            try
            {
                // Tạo notification model
                var notification = new FirebaseNotificationModel
                {
                    Title = batch.Title,
                    Body = batch.Body,
                    ImageUrl = batch.UrlImage, // Truyền UrlImage vào ImageUrl
                    Data = batch.Data
                };

                bool isSuccess = false;
                string? errorCode = null;
                string? errorMessage = null;

                try
                {
                    // Gửi notification
                    if (batch.FirebaseTokens.Count == 1)
                    {
                        await firebaseService.SendToDeviceAsync(batch.FirebaseTokens.First(), notification, cancellationToken);
                    }
                    else
                    {
                        await firebaseService.SendToMultipleDevicesAsync(batch.FirebaseTokens, notification, cancellationToken);
                    }
                    
                    isSuccess = true;
                    _logger.LogInformation($"Successfully sent notification to user {batch.UserId} with {batch.FirebaseTokens.Count} devices");
                }
                catch (Exception ex)
                {
                    errorCode = ex.GetType().Name;
                    errorMessage = ex.Message;
                    _logger.LogError(ex, $"Error sending notification to user {batch.UserId}");
                }

                // Tạo notification history cho device đầu tiên (đại diện)
                var primaryToken = batch.FirebaseTokens.First();
                
                return new NotificationHistory
                {
                    UserId = batch.UserId,
                    DeviceId = "batch_" + batch.UserId, // Device ID đại diện cho batch
                    DeviceToken = primaryToken,
                    NotificationType = batch.NotificationType,
                    Title = batch.Title,
                    Body = batch.Body,
                    Data = JsonConvert.SerializeObject(batch.Data),
                    IsSuccess = (sbyte)(isSuccess ? 1 : 0),
                    AttemptCount = 1,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage,
                    SentDate = DateTime.UtcNow,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = DateTime.UtcNow,
                    CreateUser = null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in SendBatchNotificationAsync for user {batch.UserId}");
                return null;
            }
        }

        private async Task SaveNotificationHistoryAsync(
            NotificationHistory notificationHistory, 
            INotificationHistoryRepository repository, 
            IUnitOfWork unitOfWork,
            CancellationToken cancellationToken)
        {
            try
            {
                repository.Add(notificationHistory);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                
                _logger.LogDebug($"Saved notification history for user {notificationHistory.UserId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving notification history for user {notificationHistory.UserId}");
            }
        }
    }
} 