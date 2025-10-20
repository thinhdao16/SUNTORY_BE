using CoreV2.Application.Services;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class UnreadCountNotificationService : IUnreadCountNotificationService
    {
        private readonly ISignalRHubContext _hubContext;
        private readonly ILogger<UnreadCountNotificationService> _logger;

        public UnreadCountNotificationService(
            ISignalRHubContext hubContext,
            ILogger<UnreadCountNotificationService> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task<bool> NotifyUnreadCountChangedAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default)
        {
            try
            {
                // Gửi SignalR notification về unread count thay đổi
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountChanged", new
                {
                    ChatCode = chatCode,
                    UserId = userId,
                    UnreadCount = unreadCount,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Sent unread count change notification for user {userId} in room {chatCode}: {unreadCount}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending unread count change notification for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> NotifyUnreadCountsChangedAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default)
        {
            try
            {
                if (!userUnreadCounts.Any())
                {
                    return true;
                }

                // Gửi SignalR notification về unread counts thay đổi
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountsChanged", new
                {
                    ChatCode = chatCode,
                    UserUnreadCounts = userUnreadCounts,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Sent unread counts change notification for {userUnreadCounts.Count} users in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending unread counts change notification for room {chatCode}");
                return false;
            }
        }

        public async Task<bool> NotifyUnreadCountResetAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Gửi SignalR notification về unread count được reset
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountReset", new
                {
                    ChatCode = chatCode,
                    UserId = userId,
                    UnreadCount = 0,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Sent unread count reset notification for user {userId} in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending unread count reset notification for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> NotifyUnreadCountIncrementedAsync(string chatCode, ulong userId, int newUnreadCount, CancellationToken cancellationToken = default)
        {
            try
            {
                // Gửi SignalR notification về unread count được tăng lên
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountIncremented", new
                {
                    ChatCode = chatCode,
                    UserId = userId,
                    UnreadCount = newUnreadCount,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Sent unread count incremented notification for user {userId} in room {chatCode}: {newUnreadCount}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending unread count incremented notification for user {userId} in room {chatCode}");
                return false;
            }
        }
    }
} 