using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class LatestMessageService : ILatestMessageService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<LatestMessageService> _logger;
        private readonly IDatabase _database;

        public LatestMessageService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<LatestMessageService> logger)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
        }

        public async Task<bool> SaveLatestMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}latest_message:{chatCode}";
                var messageJson = JsonSerializer.Serialize(message);
                
                await _database.StringSetAsync(key, messageJson);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24)); // TTL 24 giờ
                
                _logger.LogInformation($"Saved latest message {message.Id} for room {chatCode} to Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving latest message for room {chatCode} to Redis");
                return false;
            }
        }

        public async Task<ChatMessageListModel?> GetLatestMessageAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}latest_message:{chatCode}";
                var messageJson = await _database.StringGetAsync(key);
                
                if (messageJson.HasValue)
                {
                    var message = JsonSerializer.Deserialize<ChatMessageListModel>(messageJson.ToString());
                    _logger.LogInformation($"Retrieved latest message for room {chatCode} from Redis");
                    return message;
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving latest message for room {chatCode} from Redis");
                return null;
            }
        }

        public async Task<bool> UpdateLatestMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}latest_message:{chatCode}";
                var messageJson = JsonSerializer.Serialize(message);
                
                await _database.StringSetAsync(key, messageJson);
                await _database.KeyExpireAsync(key, TimeSpan.FromHours(24)); // TTL 24 giờ
                
                _logger.LogInformation($"Updated latest message {message.Id} for room {chatCode} in Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating latest message for room {chatCode} in Redis");
                return false;
            }
        }

        public async Task<bool> DeleteLatestMessageAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}latest_message:{chatCode}";
                await _database.KeyDeleteAsync(key);
                
                _logger.LogInformation($"Deleted latest message for room {chatCode} from Redis");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting latest message for room {chatCode} from Redis");
                return false;
            }
        }

        public async Task<bool> LatestMessageExistsAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_config.KeyPrefix}latest_message:{chatCode}";
                return await _database.KeyExistsAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if latest message exists for room {chatCode}");
                return false;
            }
        }

        public async Task<ulong?> GetLatestMessageIdAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var latestMessage = await GetLatestMessageAsync(chatCode, cancellationToken);
                return latestMessage?.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting latest message ID for room {chatCode}");
                return null;
            }
        }
    }
} 