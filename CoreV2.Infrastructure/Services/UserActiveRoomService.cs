using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class UserActiveRoomService : IUserActiveRoomService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<UserActiveRoomService> _logger;
        private readonly IDatabase _database;
        private readonly IRedisRoomChatService _redisRoomChatService;

        public UserActiveRoomService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<UserActiveRoomService> logger,
            IRedisRoomChatService redisRoomChatService)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
            _redisRoomChatService = redisRoomChatService;
        }

        public async Task<bool> SetUserActiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Key để lưu danh sách room mà user đang active
                var userActiveRoomsKey = $"user_active_rooms:{userId}";
                
                // Thêm room vào danh sách active rooms của user
                await _database.SetAddAsync(userActiveRoomsKey, chatCode);
                await _database.KeyExpireAsync(userActiveRoomsKey, TimeSpan.FromSeconds(60)); // TTL 60 giây
                
                // Key để lưu danh sách user đang active trong room
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                
                // Thêm user vào danh sách active users của room
                await _database.SetAddAsync(roomActiveUsersKey, userId.ToString());
                await _database.KeyExpireAsync(roomActiveUsersKey, TimeSpan.FromSeconds(60)); // TTL 60 giây

                // Cập nhật số tin nhắn chưa đọc của user trong room về 0
                await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, 0, cancellationToken);
                
                _logger.LogInformation($"User {userId} is now active in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting user {userId} active in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> SetUserInactiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"SetUserInactiveInRoomAsync: {userId} - {chatCode}");

                // Key để lưu danh sách room mà user đang active
                var userActiveRoomsKey = $"user_active_rooms:{userId}";
                
                // Xóa room khỏi danh sách active rooms của user
                await _database.SetRemoveAsync(userActiveRoomsKey, chatCode);
                
                // Key để lưu danh sách user đang active trong room
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                
                // Xóa user khỏi danh sách active users của room
                await _database.SetRemoveAsync(roomActiveUsersKey, userId.ToString());
                
                // Reset số tin nhắn chưa đọc của user trong room về 0
                await _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatCode, userId, 0, cancellationToken);
                
                _logger.LogInformation($"User {userId} is now inactive in room {chatCode} and unread count reset to 0");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting user {userId} inactive in room {chatCode}");
                return false;
            }
        }

        public async Task<List<string>> GetUserActiveRoomsAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var userActiveRoomsKey = $"user_active_rooms:{userId}";
                var roomCodes = await _database.SetMembersAsync(userActiveRoomsKey);
                
                var result = new List<string>();
                foreach (var roomCode in roomCodes)
                {
                    if (roomCode.HasValue)
                    {
                        result.Add(roomCode.ToString());
                    }
                }
                
                _logger.LogInformation($"Retrieved {result.Count} active rooms for user {userId}");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting active rooms for user {userId}");
                return new List<string>();
            }
        }

        public async Task<int> GetActiveUserCountInRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                var count = await _database.SetLengthAsync(roomActiveUsersKey);
                
                _logger.LogInformation($"Room {chatCode} has {count} active users");
                return (int)count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting active user count for room {chatCode}");
                return 0;
            }
        }

        public async Task<List<ulong>> GetActiveUsersInRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                var userIds = await _database.SetMembersAsync(roomActiveUsersKey);
                
                var result = new List<ulong>();
                foreach (var userId in userIds)
                {
                    if (userId.HasValue && ulong.TryParse(userId.ToString(), out var parsedUserId))
                    {
                        result.Add(parsedUserId);
                    }
                }
                
                _logger.LogInformation($"Retrieved {result.Count} active users for room {chatCode}");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting active users for room {chatCode}");
                return new List<ulong>();
            }
        }

        public async Task<bool> IsUserActiveInRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                var isMember = await _database.SetContainsAsync(roomActiveUsersKey, userId.ToString());
                
                return isMember;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if user {userId} is active in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> RemoveUserFromAllRoomsAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var userActiveRoomsKey = $"user_active_rooms:{userId}";
                
                // Lấy danh sách tất cả room mà user đang active
                var activeRooms = await GetUserActiveRoomsAsync(userId, cancellationToken);
                
                // Xóa user khỏi tất cả room
                foreach (var chatCode in activeRooms)
                {
                    await SetUserInactiveInRoomAsync(userId, chatCode, cancellationToken);
                }
                
                // Xóa key user active rooms
                await _database.KeyDeleteAsync(userActiveRoomsKey);
                
                _logger.LogInformation($"Removed user {userId} from all active rooms");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing user {userId} from all rooms");
                return false;
            }
        }

        public async Task<bool> RemoveAllUsersFromRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var roomActiveUsersKey = $"room_active_users:{chatCode}";
                
                // Lấy danh sách tất cả user đang active trong room
                var activeUsers = await GetActiveUsersInRoomAsync(chatCode, cancellationToken);
                
                // Xóa tất cả user khỏi room
                foreach (var userId in activeUsers)
                {
                    await SetUserInactiveInRoomAsync(userId, chatCode, cancellationToken);
                }
                
                // Xóa key room active users
                await _database.KeyDeleteAsync(roomActiveUsersKey);
                
                _logger.LogInformation($"Removed all users from room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing all users from room {chatCode}");
                return false;
            }
        }
    }
} 