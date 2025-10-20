using CoreV2.Application.Services;
using CoreV2.Application.Extensions;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class RedisChatService : IRedisChatService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<RedisChatService> _logger;
        private readonly IDatabase _database;

        public RedisChatService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<RedisChatService> logger)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
        }

        public async Task<bool> SaveMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                var messageJson = JsonSerializer.Serialize(message);
                
                // Lưu tin nhắn vào sorted set với timestamp
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await _database.SortedSetAddAsync(key, messageJson, score);
                
                // Đặt thời gian hết hạn
                await _database.KeyExpireAsync(key, TimeSpan.FromMinutes(_config.MessageExpirationMinutes));
                
                // Giới hạn số lượng tin nhắn
                await LimitMessageCountAsync(key);
                
                _logger.LogInformation($"Saved message {message.Id} to Redis for chat {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving message to Redis for chat {chatCode}");
                return false;
            }
        }

        public async Task<List<ChatMessageListModel>> GetMessagesAsync(string chatCode, int skip = 0, int take = 50, string? keyword = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                var messages = new List<ChatMessageListModel>();
                
                // Lấy tất cả tin nhắn từ sorted set theo thứ tự thời gian (mới nhất trước)
                var redisValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                
                foreach (var value in redisValues)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (message != null)
                        {
                            // Nếu có keyword, kiểm tra nội dung tin nhắn (hỗ trợ tìm kiếm không dấu)
                            if (!string.IsNullOrEmpty(keyword))
                            {
                                if (!string.IsNullOrEmpty(message.MessageText) && 
                                    message.MessageText.ContainsIgnoreDiacritics(keyword))
                                {
                                    messages.Add(message);
                                }
                            }
                            else
                            {
                                messages.Add(message);
                            }
                        }
                    }
                }
                
                // Áp dụng phân trang sau khi filter
                var paginatedMessages = messages.Skip(skip).Take(take).ToList();
                
                _logger.LogInformation($"Retrieved {paginatedMessages.Count} messages from Redis for chat {chatCode}" + 
                    (!string.IsNullOrEmpty(keyword) ? $" with keyword '{keyword}'" : ""));
                return paginatedMessages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving messages from Redis for chat {chatCode}");
                return new List<ChatMessageListModel>();
            }
        }

        public async Task<ChatMessageListModel?> GetMessageAsync(string chatCode, string messageId, string messageCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                var messages = await _database.SortedSetRangeByScoreAsync(key);
                
                foreach (var value in messages)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (message?.Id.ToString() == messageId || message?.Code == messageCode)
                        {
                            return message;
                        }
                    }
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving message {messageId} from Redis for chat {chatCode}");
                return null;
            }
        }

        public async Task<bool> UpdateMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                var messages = await _database.SortedSetRangeByScoreAsync(key);
                
                // Tìm và xóa tin nhắn cũ
                foreach (var value in messages)
                {
                    if (value.HasValue)
                    {
                        var existingMessage = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (existingMessage?.Id.ToString() == message.Id.ToString() || existingMessage?.Code == message.Code)
                        {
                            await _database.SortedSetRemoveAsync(key, value);
                            break;
                        }
                    }
                }
                
                // Thêm tin nhắn mới
                var messageJson = JsonSerializer.Serialize(message);
                var score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await _database.SortedSetAddAsync(key, messageJson, score);
                
                _logger.LogInformation($"Updated message {message.Id} in Redis for chat {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating message in Redis for chat {chatCode}");
                return false;
            }
        }

        public async Task<bool> DeleteMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                var messages = await _database.SortedSetRangeByScoreAsync(key);
                
                foreach (var value in messages)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (message?.Id.ToString() == messageId)
                        {
                            await _database.SortedSetRemoveAsync(key, value);
                            _logger.LogInformation($"Deleted message {messageId} from Redis for chat {chatCode}");
                            return true;
                        }
                    }
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting message {messageId} from Redis for chat {chatCode}");
                return false;
            }
        }

        public async Task SetTypingStatusAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}typing:{chatCode}";
                if (isTyping)
                {
                    await _database.HashSetAsync(key, userId.ToString(), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    await _database.KeyExpireAsync(key, TimeSpan.FromMinutes(5)); // Tự động xóa sau 5 phút
                }
                else
                {
                    await _database.HashDeleteAsync(key, userId.ToString());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting typing status for user {userId} in chat {chatCode}");
            }
        }

        public async Task<bool> GetTypingStatusAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}typing:{chatCode}";
                var typingTime = await _database.HashGetAsync(key, userId.ToString());
                
                if (typingTime.HasValue)
                {
                    var time = long.Parse(typingTime.ToString());
                    var typingDateTime = DateTimeOffset.FromUnixTimeMilliseconds(time);
                    
                    // Kiểm tra xem typing status có còn hợp lệ không (trong vòng 30 giây)
                    return DateTimeOffset.UtcNow.Subtract(typingDateTime).TotalSeconds < 30;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting typing status for user {userId} in chat {chatCode}");
                return false;
            }
        }

        public async Task SetUserOnlineStatusAsync(ulong userId, bool isOnline, string connectionId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}online:{userId}";
                if (isOnline)
                {
                    var status = new { IsOnline = true, ConnectionId = connectionId, LastSeen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
                    var statusJson = JsonSerializer.Serialize(status);
                    await _database.StringSetAsync(key, statusJson, TimeSpan.FromMinutes(30));
                }
                else
                {
                    await _database.KeyDeleteAsync(key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting online status for user {userId}");
            }
        }

        public async Task<(bool isOnline, string? connectionId)> GetUserOnlineStatusAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}online:{userId}";
                var statusJson = await _database.StringGetAsync(key);
                
                if (statusJson.HasValue)
                {
                    var status = JsonSerializer.Deserialize<dynamic>(statusJson.ToString());
                    return (true, status?.ConnectionId?.ToString());
                }
                
                return (false, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting online status for user {userId}");
                return (false, null);
            }
        }

        public async Task<bool> ClearChatMessagesAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                await _database.KeyDeleteAsync(key);
                _logger.LogInformation($"Cleared all messages for chat {chatCode}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing messages for chat {chatCode}");
                return false;
            }
        }

        public async Task<long> GetMessageCountAsync(string chatCode, string? keyword = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                
                // Nếu không có keyword, trả về tổng số tin nhắn
                if (string.IsNullOrEmpty(keyword))
                {
                    return await _database.SortedSetLengthAsync(key);
                }
                
                // Nếu có keyword, đếm số tin nhắn chứa keyword
                var redisValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                var count = 0;
                
                foreach (var value in redisValues)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (message != null && 
                            !string.IsNullOrEmpty(message.MessageText) && 
                            message.MessageText.ContainsIgnoreDiacritics(keyword))
                        {
                            count++;
                        }
                    }
                }
                
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting message count for chat {chatCode}");
                return 0;
            }
        }

        public async Task<long> GetUserMessageCountAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}messages:{chatCode}";
                
                // Lấy tất cả tin nhắn từ sorted set
                var redisValues = await _database.SortedSetRangeByScoreAsync(key, order: StackExchange.Redis.Order.Descending);
                var count = 0;
                
                foreach (var value in redisValues)
                {
                    if (value.HasValue)
                    {
                        var message = JsonSerializer.Deserialize<ChatMessageListModel>(value!);
                        if (message != null && message.UserId == userId)
                        {
                            count++;
                        }
                    }
                }
                
                _logger.LogInformation($"User {userId} has sent {count} messages in chat {chatCode}");
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting user message count for user {userId} in chat {chatCode}");
                return 0;
            }
        }

        public async Task<bool> SaveTemporaryMessageAsync(string chatCode, string messageId, string content, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}temp:{chatCode}:{messageId}";
                await _database.StringSetAsync(key, content, TimeSpan.FromMinutes(10)); // Tạm thời 10 phút
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving temporary message {messageId} for chat {chatCode}");
                return false;
            }
        }

        public async Task<bool> UpdateTemporaryMessageAsync(string chatCode, string messageId, string content, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}temp:{chatCode}:{messageId}";
                await _database.StringSetAsync(key, content, TimeSpan.FromMinutes(10));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating temporary message {messageId} for chat {chatCode}");
                return false;
            }
        }

        public async Task<string?> GetTemporaryMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}temp:{chatCode}:{messageId}";
                var content = await _database.StringGetAsync(key);
                return content.HasValue ? content.ToString() : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting temporary message {messageId} for chat {chatCode}");
                return null;
            }
        }

        public async Task<bool> DeleteTemporaryMessageAsync(string chatCode, string messageId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}temp:{chatCode}:{messageId}";
                await _database.KeyDeleteAsync(key);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting temporary message {messageId} for chat {chatCode}");
                return false;
            }
        }

        private async Task LimitMessageCountAsync(string key)
        {
            try
            {
                var count = await _database.SortedSetLengthAsync(key);
                if (count > _config.MaxMessageCount)
                {
                    var toRemove = count - _config.MaxMessageCount;
                    await _database.SortedSetRemoveRangeByRankAsync(key, 0, toRemove - 1);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error limiting message count for key {key}");
            }
        }
    }
} 