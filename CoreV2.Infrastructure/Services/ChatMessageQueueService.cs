using CoreV2.Application.Services;
using CoreV2.Domain.Models.Common;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    public class ChatMessageQueueService : IChatMessageQueueService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _config;
        private readonly ILogger<ChatMessageQueueService> _logger;
        private readonly IDatabase _database;
        private const string QUEUE_KEY = "chat_message_queue";

        public ChatMessageQueueService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<ChatMessageQueueService> logger)
        {
            _redis = redis;
            _config = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
        }

        public async Task<bool> EnqueueMessageAsync(ChatMessageQueueModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                var messageJson = JsonSerializer.Serialize(message);
                await _database.ListRightPushAsync(QUEUE_KEY, messageJson);
                
                _logger.LogInformation($"Enqueued message for chat {message.ChatCode} by user {message.UserId}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing message for chat {message.ChatCode}");
                return false;
            }
        }

        public async Task<ChatMessageQueueModel?> DequeueMessageAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var messageJson = await _database.ListLeftPopAsync(QUEUE_KEY);
                
                if (messageJson.HasValue)
                {
                    var message = JsonSerializer.Deserialize<ChatMessageQueueModel>(messageJson.ToString());
                    _logger.LogInformation($"Dequeued message for chat {message?.ChatCode} by user {message?.UserId}");
                    return message;
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dequeuing message from queue");
                return null;
            }
        }

        public async Task<long> GetQueueLengthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _database.ListLengthAsync(QUEUE_KEY);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting queue length");
                return 0;
            }
        }

        public async Task<bool> ClearQueueAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _database.KeyDeleteAsync(QUEUE_KEY);
                _logger.LogInformation("Cleared chat message queue");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing queue");
                return false;
            }
        }
    }
} 