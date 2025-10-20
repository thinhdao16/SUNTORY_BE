using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class RedisRoomChatService : IRedisRoomChatService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<RedisRoomChatService> _logger;
        private readonly IDatabase _database;
        private readonly ISignalRHubContext _hubContext;

        public RedisRoomChatService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<RedisRoomChatService> logger,
            ISignalRHubContext hubContext)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
            _hubContext = hubContext;
        }

        public async Task<bool> SaveRoomChatAsync(string chatCode, ChatHistoryModel roomChat, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room:{chatCode}";
                var roomChatJson = JsonSerializer.Serialize(roomChat);
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                
                await _database.SortedSetAddAsync(key, roomChatJson, score);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24)); // TTL 24 giờ
                
                _logger.LogInformation($"Saved room chat {chatCode} to Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving room chat {chatCode} to Redis");
                return false;
            }
        }

        public async Task<ChatHistoryModel?> GetRoomChatAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room:{chatCode}";
                // Lấy phần tử mới nhất (có score cao nhất)
                var roomChatValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending, take: 1);
                
                if (roomChatValues.Length > 0 && roomChatValues[0].HasValue)
                {
                    var roomChat = JsonSerializer.Deserialize<ChatHistoryModel>(roomChatValues[0].ToString());
                    _logger.LogInformation($"Retrieved room chat {chatCode} from Redis");
                    return roomChat;
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving room chat {chatCode} from Redis");
                return null;
            }
        }

        public async Task<bool> UpdateRoomChatAsync(string chatCode, ChatHistoryModel roomChat, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room:{chatCode}";
                var roomChatJson = JsonSerializer.Serialize(roomChat);
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                
                // Xóa tất cả các phiên bản cũ
                await _database.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, double.PositiveInfinity);
                
                // Thêm phiên bản mới
                await _database.SortedSetAddAsync(key, roomChatJson, score);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Updated room chat {chatCode} in Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating room chat {chatCode} in Redis");
                return false;
            }
        }

        public async Task<bool> DeleteRoomChatAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room:{chatCode}";
                await _database.KeyDeleteAsync(key);
                
                _logger.LogInformation($"Deleted room chat {chatCode} from Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting room chat {chatCode} from Redis");
                return false;
            }
        }

        public async Task<bool> SaveUserRoomChatsAsync(ulong userId, List<ChatHistoryModel> roomChats, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                
                // Xóa tất cả room chats cũ
                await _database.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, double.PositiveInfinity);
                
                // Thêm room chats mới với score là timestamp
                var entries = new SortedSetEntry[roomChats.Count];
                for (int i = 0; i < roomChats.Count; i++)
                {
                    var roomChatJson = JsonSerializer.Serialize(roomChats[i]);
                    var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - i; // Đảm bảo thứ tự
                    entries[i] = new SortedSetEntry(roomChatJson, score);
                }
                
                await _database.SortedSetAddAsync(key, entries);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Saved {roomChats.Count} room chats for user {userId} to Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving room chats for user {userId} to Redis");
                return false;
            }
        }

        public async Task<List<ChatHistoryModel>> GetUserRoomChatsAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                // Lấy tất cả room chats theo thứ tự mới nhất trước
                var roomChatValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                
                var roomChats = new List<ChatHistoryModel>();
                foreach (var value in roomChatValues)
                {
                    if (value.HasValue)
                    {
                        var roomChat = JsonSerializer.Deserialize<ChatHistoryModel>(value.ToString());
                        if (roomChat != null)
                        {
                            roomChats.Add(roomChat);
                        }
                    }
                }
                
                _logger.LogInformation($"Retrieved {roomChats.Count} room chats for user {userId} from Redis");
                return roomChats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving room chats for user {userId} from Redis");
                return new List<ChatHistoryModel>();
            }
        }

        public async Task<bool> UpdateUserRoomChatsAsync(ulong userId, List<ChatHistoryModel> roomChats, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                
                // Xóa tất cả room chats cũ
                await _database.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, double.PositiveInfinity);
                
                // Thêm room chats mới với score là timestamp
                var entries = new SortedSetEntry[roomChats.Count];
                for (int i = 0; i < roomChats.Count; i++)
                {
                    var roomChatJson = JsonSerializer.Serialize(roomChats[i]);
                    var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - i; // Đảm bảo thứ tự
                    entries[i] = new SortedSetEntry(roomChatJson, score);
                }
                
                await _database.SortedSetAddAsync(key, entries);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Updated {roomChats.Count} room chats for user {userId} in Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating room chats for user {userId} in Redis");
                return false;
            }
        }

        public async Task<bool> DeleteUserRoomChatsAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                await _database.KeyDeleteAsync(key);
                
                _logger.LogInformation($"Deleted room chats for user {userId} from Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting room chats for user {userId} from Redis");
                return false;
            }
        }

        public async Task<bool> AddRoomChatToUserAsync(ulong userId, ChatHistoryModel roomChat, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                
                // Kiểm tra xem room chat đã tồn tại chưa
                var existingRoomChats = await GetUserRoomChatsAsync(userId, cancellationToken);
                var existingRoom = existingRoomChats.FirstOrDefault(r => r.Id == roomChat.Id);
                
                if (existingRoom != null)
                {
                    // Xóa room chat cũ
                    var existingRoomJson = JsonSerializer.Serialize(existingRoom);
                    await _database.SortedSetRemoveAsync(key, existingRoomJson);
                    _logger.LogInformation($"Removed existing room chat {roomChat.Code} for user {userId}");
                }
                
                // Thêm room chat mới với score cao nhất (mới nhất)
                var roomChatJson = JsonSerializer.Serialize(roomChat);
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await _database.SortedSetAddAsync(key, roomChatJson, score);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Added/Updated room chat {roomChat.Code} to user {userId} at position 0");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error adding room chat to user {userId} in Redis");
                return false;
            }
        }

        public async Task<bool> AddRoomChatToUserWithDatabaseFallbackAsync(ulong userId, ChatHistoryModel roomChat, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                
                // Kiểm tra xem room chat đã tồn tại chưa
                var existingRoomChats = await GetUserRoomChatsAsync(userId, cancellationToken);
                var existingRoom = existingRoomChats.FirstOrDefault(r => r.Id == roomChat.Id);
                
                if (existingRoom != null)
                {
                    // Xóa room chat cũ
                    var existingRoomJson = JsonSerializer.Serialize(existingRoom);
                    await _database.SortedSetRemoveAsync(key, existingRoomJson);
                    _logger.LogInformation($"Updated existing room chat {roomChat.Code} for user {userId}");
                }
                else
                {
                    _logger.LogInformation($"No room chats found in Redis for user {userId}, adding room chat {roomChat.Code} as first item");
                    _logger.LogWarning($"Database sync not available in this method. Consider using ChatSyncService separately if needed.");
                }
                
                // Thêm room chat mới với score cao nhất (mới nhất)
                var roomChatJson = JsonSerializer.Serialize(roomChat);
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await _database.SortedSetAddAsync(key, roomChatJson, score);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Added new room chat {roomChat.Code} to user {userId} at position 0");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error adding room chat to user {userId} in Redis with database fallback");
                return false;
            }
        }

        public async Task<bool> RemoveRoomChatFromUserAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                var existingRoomChats = await GetUserRoomChatsAsync(userId, cancellationToken);
                var roomToRemove = existingRoomChats.FirstOrDefault(r => r.Code == chatCode);
                
                if (roomToRemove != null)
                {
                    var roomToRemoveJson = JsonSerializer.Serialize(roomToRemove);
                    await _database.SortedSetRemoveAsync(key, roomToRemoveJson);
                    _logger.LogInformation($"Removed room chat {chatCode} from user {userId}");
                    return true;
                }
                
                return true; // Room không tồn tại, coi như thành công
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing room chat {chatCode} from user {userId} in Redis");
                return false;
            }
        }

        public async Task<bool> UpdateLastMessageAsync(string chatCode, ChatMessageListModel lastMessage, CancellationToken cancellationToken = default)
        {
            try
            {
                var roomChat = await GetRoomChatAsync(chatCode, cancellationToken);
                if (roomChat != null)
                {
                    roomChat.LastMessageInfo = lastMessage;
                    roomChat.UpdateDate = DateTime.UtcNow;
                    return await UpdateRoomChatAsync(chatCode, roomChat, cancellationToken);
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating last message for room chat {chatCode} in Redis");
                return false;
            }
        }

        public async Task<bool> UpdateUnreadCountForUserAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                await _database.HashSetAsync(key, userId.ToString(), unreadCount.ToString());
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating unread count for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<Dictionary<ulong, int>> UpdateUnreadCountForUserWithNotificationAsync(string chatCode, ulong userId, int unreadCount, CancellationToken cancellationToken = default)
        {
            try
            {
                // Cập nhật unread count vào Redis
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                await _database.HashSetAsync(key, userId.ToString(), unreadCount.ToString());
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));

                await Task.Delay(300, cancellationToken);
                
                // Lấy tất cả unread counts từ Redis
                var allUnreadCounts = await GetAllUnreadCountsForRoomAsync(chatCode, cancellationToken);

                await NotifyUnreadCountChangedAsync(chatCode, userId, allUnreadCounts, cancellationToken);
                
                return allUnreadCounts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating unread count with notification for user {userId} in room {chatCode}");
                return new Dictionary<ulong, int>();
            }
        }

        public async Task<bool> UpdateUnreadCountsForUsersWithNotificationAsync(string chatCode, Dictionary<ulong, int> userUnreadCounts, CancellationToken cancellationToken = default)
        {
            try
            {
                if (!userUnreadCounts.Any())
                {
                    return true;
                }

                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                
                // Cập nhật tất cả unread counts vào Redis
                var hashEntries = new HashEntry[userUnreadCounts.Count];
                var index = 0;
                foreach (var kvp in userUnreadCounts)
                {
                    hashEntries[index] = new HashEntry(kvp.Key.ToString(), kvp.Value.ToString());
                    index++;
                }
                
                await _database.HashSetAsync(key, hashEntries);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                // Gửi SignalR notification về unread counts thay đổi
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountsChanged", new
                {
                    ChatCode = chatCode,
                    UserUnreadCounts = userUnreadCounts,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Updated unread counts for {userUnreadCounts.Count} users in room {chatCode} and sent notification");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating unread counts with notification for room {chatCode}");
                return false;
            }
        }

        public async Task<int> GetUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                var unreadCountJson = await _database.HashGetAsync(key, userId.ToString());
                
                if (unreadCountJson.HasValue && int.TryParse(unreadCountJson.ToString(), out var unreadCount))
                {
                    return unreadCount;
                }
                
                return 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting unread count for user {userId} in room {chatCode}");
                return 0;
            }
        }

        public async Task<Dictionary<ulong, int>> GetAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                var hashEntries = await _database.HashGetAllAsync(key);
                
                var result = new Dictionary<ulong, int>();
                foreach (var entry in hashEntries)
                {
                    if (ulong.TryParse(entry.Name.ToString(), out var userId) && 
                        int.TryParse(entry.Value.ToString(), out var unreadCount))
                    {
                        result[userId] = unreadCount;
                    }
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting all unread counts for room {chatCode}");
                return new Dictionary<ulong, int>();
            }
        }

        public async Task<bool> RemoveUnreadCountForUserAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                await _database.HashDeleteAsync(key, userId.ToString());
                
                _logger.LogInformation($"Removed unread count for user {userId} in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing unread count for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> RemoveAllUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}unread:{chatCode}";
                await _database.KeyDeleteAsync(key);
                
                _logger.LogInformation($"Removed all unread counts for room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing all unread counts for room {chatCode}");
                return false;
            }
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

        public async Task<bool> NotifyUnreadCountChangedAsync(string chatCode, ulong userId, Dictionary<ulong, int> allUnreadCounts, CancellationToken cancellationToken = default)
        {
            try
            {
                // Gửi SignalR notification về unread count thay đổi
                await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "UnreadCountChanged", new
                {
                    ChatCode = chatCode,
                    AllUnreadCounts = allUnreadCounts,
                    Timestamp = DateTime.UtcNow
                }, cancellationToken);
                
                _logger.LogInformation($"Sent unread count change notification for user {userId} in room {chatCode}: {allUnreadCounts.Count}");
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

        public async Task<bool> RoomChatExistsAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room:{chatCode}";
                return await _database.KeyExistsAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if room chat {chatCode} exists in Redis");
                return false;
            }
        }

        public async Task<bool> UserRoomChatsExistAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                return await _database.KeyExistsAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if user {userId} room chats exist in Redis");
                return false;
            }
        }

        public async Task<bool> ClearAllRoomChatsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var server = _redis.GetServer(_redis.GetEndPoints().First());
                var keys = server.Keys(pattern: $"{_config.KeyPrefix}room:*");
                
                foreach (var key in keys)
                {
                    await _database.KeyDeleteAsync(key);
                }
                
                _logger.LogInformation($"Cleared all room chats from Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing all room chats from Redis");
                return false;
            }
        }

        public async Task<bool> EnsureUserRoomChatsSyncedAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var existingRoomChats = await GetUserRoomChatsAsync(userId, cancellationToken);
                
                // Nếu Redis không có dữ liệu
                if (!existingRoomChats.Any())
                {
                    _logger.LogInformation($"No room chats found in Redis for user {userId}");
                    _logger.LogWarning($"Database sync not available in this method. Consider using ChatSyncService separately if needed.");
                    return false;
                }
                
                // Nếu đã có dữ liệu
                _logger.LogInformation($"User {userId} room chats already available in Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error ensuring user {userId} room chats synced");
                return false;
            }
        }

        public async Task<bool> UpdateUnreadCountInUserRoomChatsAsync(ulong userId, string chatCode, int unreadCount, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}user:{userId}:rooms";
                
                // Lấy danh sách room chats hiện tại
                var roomChatValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                
                var updatedRoomChats = new List<ChatHistoryModel>();
                bool foundAndUpdated = false;
                
                foreach (var value in roomChatValues)
                {
                    if (value.HasValue)
                    {
                        var roomChat = JsonSerializer.Deserialize<ChatHistoryModel>(value.ToString());
                        if (roomChat != null)
                        {
                            // Cập nhật unread count cho room chat cụ thể
                            if (roomChat.Code == chatCode)
                            {
                                roomChat.UnreadCount = unreadCount;
                                foundAndUpdated = true;
                            }
                            updatedRoomChats.Add(roomChat);
                        }
                    }
                }
                
                // Nếu tìm thấy và cập nhật thành công
                if (foundAndUpdated)
                {
                    // Xóa tất cả room chats cũ
                    await _database.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, double.PositiveInfinity);
                    
                    // Thêm room chats đã cập nhật với score là timestamp
                    var entries = new SortedSetEntry[updatedRoomChats.Count];
                    for (int i = 0; i < updatedRoomChats.Count; i++)
                    {
                        var roomChatJson = JsonSerializer.Serialize(updatedRoomChats[i]);
                        var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - i; // Đảm bảo thứ tự
                        entries[i] = new SortedSetEntry(roomChatJson, score);
                    }
                    
                    await _database.SortedSetAddAsync(key, entries);
                    await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                    
                    _logger.LogInformation($"Updated unread count for room {chatCode} in user {userId} room chats list. New unread count: {unreadCount}");
                    return true;
                }
                else
                {
                    _logger.LogWarning($"Room chat {chatCode} not found in user {userId} room chats list");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating unread count for room {chatCode} in user {userId} room chats list");
                return false;
            }
        }

        public async Task<bool> SetLastReadMessageAsync(string chatCode, ulong userId, ulong messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room_last_read:{chatCode}";
                await _database.HashSetAsync(key, userId.ToString(), messageId.ToString());
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24));
                
                _logger.LogInformation($"Set last read message {messageId} for user {userId} in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting last read message for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<ulong?> GetLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room_last_read:{chatCode}";
                var messageIdJson = await _database.HashGetAsync(key, userId.ToString());
                
                if (messageIdJson.HasValue && ulong.TryParse(messageIdJson.ToString(), out var messageId))
                {
                    return messageId;
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting last read message for user {userId} in room {chatCode}");
                return null;
            }
        }

        public async Task<Dictionary<ulong, ulong>> GetAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room_last_read:{chatCode}";
                var hashEntries = await _database.HashGetAllAsync(key);
                
                var result = new Dictionary<ulong, ulong>();
                foreach (var entry in hashEntries)
                {
                    if (ulong.TryParse(entry.Name.ToString(), out var userId) && 
                        ulong.TryParse(entry.Value.ToString(), out var messageId))
                    {
                        result[userId] = messageId;
                    }
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting all last read messages for room {chatCode}");
                return new Dictionary<ulong, ulong>();
            }
        }

        public async Task<bool> RemoveLastReadMessageAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room_last_read:{chatCode}";
                await _database.HashDeleteAsync(key, userId.ToString());
                
                _logger.LogInformation($"Removed last read message for user {userId} in room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing last read message for user {userId} in room {chatCode}");
                return false;
            }
        }

        public async Task<bool> RemoveAllLastReadMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}room_last_read:{chatCode}";
                await _database.KeyDeleteAsync(key);
                
                _logger.LogInformation($"Removed all last read messages for room {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing all last read messages for room {chatCode}");
                return false;
            }
        }

        public async Task<ulong?> GetLatestMessageIdAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                
                // Lấy tất cả tin nhắn từ sorted set
                var messageValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                
                if (messageValues.Length == 0)
                {
                    _logger.LogWarning($"No messages found for room {chatCode}");
                    return null;
                }
                
                ulong maxMessageId = 0;
                bool foundAnyMessage = false;
                
                // Duyệt qua tất cả tin nhắn để tìm ID lớn nhất
                foreach (var value in messageValues)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value.ToString());
                        if (message != null)
                        {
                            foundAnyMessage = true;
                            if (message.Id > maxMessageId)
                            {
                                maxMessageId = message.Id;
                            }
                        }
                    }
                }
                
                if (foundAnyMessage)
                {
                    _logger.LogInformation($"Retrieved latest message ID {maxMessageId} for room {chatCode}");
                    return maxMessageId;
                }
                
                _logger.LogWarning($"No valid messages found for room {chatCode}");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting latest message ID for room {chatCode}");
                return null;
            }
        }
    }
} 