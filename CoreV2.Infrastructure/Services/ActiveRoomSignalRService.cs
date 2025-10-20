using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class ActiveRoomSignalRService : IActiveRoomSignalRService
    {
        private readonly ISignalRHubContext _hubContext;
        private readonly IUserActiveRoomService _userActiveRoomService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly ILogger<ActiveRoomSignalRService> _logger;

        public ActiveRoomSignalRService(
            ISignalRHubContext hubContext,
            IUserActiveRoomService userActiveRoomService,
            IRedisRoomChatService redisRoomChatService,
            ILogger<ActiveRoomSignalRService> logger)
        {
            _hubContext = hubContext;
            _userActiveRoomService = userActiveRoomService;
            _redisRoomChatService = redisRoomChatService;
            _logger = logger;
        }

        public async Task<bool> PingUserActiveRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Cập nhật trạng thái active trong Redis
                var result = await _userActiveRoomService.SetUserActiveInRoomAsync(userId, chatCode, cancellationToken);
                
                if (!result)
                {
                    return false;
                }

                // Set unread count to 0 for this user in this chat room
                await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, 0, cancellationToken);

                // Get latest message ID and set as last read message for this user
                var latestMessageId = await _redisRoomChatService.GetLatestMessageIdAsync(chatCode, cancellationToken);
                if (latestMessageId.HasValue)
                {
                    await _redisRoomChatService.SetLastReadMessageAsync(chatCode, userId, latestMessageId.Value, cancellationToken);
                }

                _logger.LogInformation($"User {userId} pinged active room {chatCode} successfully");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error pinging user {userId} active room {chatCode}");
                return false;
            }
        }

        public async Task<bool> SetUserInactiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Set inactive in room: {userId} - {chatCode}");

                // Cập nhật trạng thái inactive trong Redis
                var result = await _userActiveRoomService.SetUserInactiveInRoomAsync(userId, chatCode, cancellationToken);
                
                if (result)
                {
                    _logger.LogInformation($"User {userId} set inactive in room {chatCode} successfully");
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting user {userId} inactive in room {chatCode}");
                return false;
            }
        }

        public async Task NotifyActiveRoomStatusAsync(string chatCode, ulong userId, bool isActive, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "ActiveRoomStatusChanged", new
                {
                    ChatCode = chatCode,
                    UserId = userId,
                    IsActive = isActive,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Notified active room status change for user {userId} in room {chatCode}: {isActive}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error notifying active room status for user {userId} in room {chatCode}");
            }
        }

        public async Task NotifyUserCountChangedAsync(string chatCode, int activeUserCount, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UserCountChanged", new
                {
                    ChatCode = chatCode,
                    ActiveUserCount = activeUserCount,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Notified user count change for room {chatCode}: {activeUserCount}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error notifying user count change for room {chatCode}");
            }
        }

        public async Task NotifyUserListChangedAsync(string chatCode, List<ulong> activeUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UserListChanged", new
                {
                    ChatCode = chatCode,
                    ActiveUserIds = activeUserIds,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Notified user list change for room {chatCode}: {activeUserIds.Count} users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error notifying user list change for room {chatCode}");
            }
        }
    }
} 