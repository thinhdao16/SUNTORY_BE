using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Entities;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using CoreV2.Domain.Constants;
using CoreV2.Application.Helpers;

namespace CoreV2.Infrastructure.Services
{
    public class TypingService : ITypingService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly RedisConfig _configRedis;
        private readonly ILogger<TypingService> _logger;
        private readonly IDatabase _database;
        private readonly IUserRepository _userRepository;
        private readonly ISignalRHubContext? _hubContext;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public TypingService(
            IConnectionMultiplexer redis,
            IOptions<RedisConfig> config,
            ILogger<TypingService> logger,
            IUserRepository userRepository,
            IOptions<Config> configApp,
            ISignalRHubContext? hubContext = null,
            UrlHelper urlHelper = null)
        {
            _redis = redis;
            _configRedis = config.Value;
            _logger = logger;
            _database = redis.GetDatabase();
            _userRepository = userRepository;
            _config = configApp.Value;
            _hubContext = hubContext;
            _urlHelper = urlHelper;
        }

        public async Task UpdateTypingStatusAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_configRedis.KeyPrefix}typing:{chatCode}";
                
                if (isTyping)
                {
                    // Kiểm tra xem user đã có typing status chưa
                    var existingTypingJson = await _database.HashGetAsync(key, userId.ToString());
                    
                    if (existingTypingJson.HasValue)
                    {
                        // Nếu đã có, chỉ cập nhật thời gian typing
                        var existingTyping = JsonSerializer.Deserialize<TypingUserModel>(existingTypingJson.ToString());
                        if (existingTyping != null)
                        {
                            existingTyping.TypingStartTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            var updatedTypingJson = JsonSerializer.Serialize(existingTyping);
                            await _database.HashSetAsync(key, userId.ToString(), updatedTypingJson);
                            
                            _logger.LogInformation($"Updated typing time for user {userId} in chat {chatCode}");
                        }
                    }
                    else
                    {
                        // Nếu chưa có, lấy thông tin user từ cache hoặc database và tạo mới
                        var (displayName, avatar) = await GetUserInfoAsync(userId, cancellationToken);
                        if (!string.IsNullOrEmpty(displayName))
                        {
                            var typingData = new TypingUserModel
                            {
                                UserId = userId,
                                DisplayName = displayName,
                                Avatar = avatar,
                                TypingStartTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                            };
                            
                            var typingJson = JsonSerializer.Serialize(typingData);
                            await _database.HashSetAsync(key, userId.ToString(), typingJson);
                            
                            _logger.LogInformation($"User {userId} started typing in chat {chatCode} with name: {typingData.DisplayName}");
                        }
                        else
                        {
                            _logger.LogWarning($"User {userId} not found or has no display name");
                        }
                    }
                    
                    // Cập nhật thời gian hết hạn cho key
                    await _database.KeyExpireAsync(key, TimeSpan.FromMinutes(5));
                }
                else
                {
                    await _database.HashDeleteAsync(key, userId.ToString());
                    _logger.LogInformation($"User {userId} stopped typing in chat {chatCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating typing status for user {userId} in chat {chatCode}");
            }
        }

        public async Task UpdateTypingStatusWithNotificationAsync(string chatCode, ulong userId, bool isTyping, CancellationToken cancellationToken = default)
        {
            try
            {
                // Cập nhật trạng thái typing
                await UpdateTypingStatusAsync(chatCode, userId, isTyping, cancellationToken);

                // Gửi thông báo SignalR nếu có hubContext
                if (_hubContext != null)
                {
                    // Lấy danh sách user đang typing với thông tin đầy đủ
                    var typingUsers = await GetTypingUsersWithFullInfoAsync(chatCode, cancellationToken);
                    
                    // Gửi thông báo đến tất cả user trong room
                    await _hubContext.SendToGroupAsync($"ChatRoom_{chatCode}", "TypingStatusChanged", new
                    {
                        RoomId = chatCode,
                        TypingUsers = typingUsers
                    }, cancellationToken);

                    _logger.LogInformation($"User {userId} {(isTyping ? "started" : "stopped")} typing in chat {chatCode} and sent SignalR notification");
                }
                else
                {
                    _logger.LogWarning("SignalR hub context not available for sending typing notifications");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating typing status with notification for user {userId} in chat {chatCode}");
            }
        }

        public async Task<List<TypingUserModel>> GetTypingUsersAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_configRedis.KeyPrefix}typing:{chatCode}";
                var typingUsers = new List<TypingUserModel>();
                
                // Lấy tất cả user đang typing
                var hashEntries = await _database.HashGetAllAsync(key);
                
                foreach (var entry in hashEntries)
                {
                    if (entry.Value.HasValue)
                    {
                        var typingUser = JsonSerializer.Deserialize<TypingUserModel>(entry.Value.ToString());
                        if (typingUser != null)
                        {
                            // Kiểm tra xem typing status có còn hợp lệ không (trong vòng 30 giây)
                            var typingDateTime = DateTimeOffset.FromUnixTimeMilliseconds(typingUser.TypingStartTime);
                            if (DateTimeOffset.UtcNow.Subtract(typingDateTime).TotalSeconds < 30)
                            {
                                // Kiểm tra xem user có đầy đủ thông tin không
                                if (string.IsNullOrEmpty(typingUser.DisplayName) || string.IsNullOrEmpty(typingUser.Avatar))
                                {
                                    // Nếu thiếu thông tin, lấy từ cache hoặc database
                                    var (displayName, avatar) = await GetUserInfoAsync(typingUser.UserId, cancellationToken);
                                    if (!string.IsNullOrEmpty(displayName))
                                    {
                                        typingUser.DisplayName = displayName;
                                        typingUser.Avatar = avatar;
                                        
                                        // Cập nhật lại vào Redis
                                        var updatedTypingJson = JsonSerializer.Serialize(typingUser);
                                        await _database.HashSetAsync(key, entry.Name.ToString(), updatedTypingJson);
                                    }
                                }
                                
                                typingUsers.Add(typingUser);
                            }
                            else
                            {
                                // Xóa typing status hết hạn
                                await _database.HashDeleteAsync(key, entry.Name.ToString());
                            }
                        }
                    }
                }
                
                _logger.LogInformation($"Retrieved {typingUsers.Count} typing users from chat {chatCode}");
                return typingUsers;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting typing users for chat {chatCode}");
                return new List<TypingUserModel>();
            }
        }

        public async Task RemoveTypingStatusAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_configRedis.KeyPrefix}typing:{chatCode}";
                await _database.HashDeleteAsync(key, userId.ToString());
                _logger.LogInformation($"Removed typing status for user {userId} in chat {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing typing status for user {userId} in chat {chatCode}");
            }
        }

        public async Task ClearTypingStatusAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_configRedis.KeyPrefix}typing:{chatCode}";
                await _database.KeyDeleteAsync(key);
                _logger.LogInformation($"Cleared all typing status for chat {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error clearing typing status for chat {chatCode}");
            }
        }

        public async Task<List<TypingUserModel>> GetTypingUsersWithFullInfoAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var key = $"{_configRedis.KeyPrefix}typing:{chatCode}";
                var typingUsers = new List<TypingUserModel>();
                
                // Lấy tất cả user đang typing
                var hashEntries = await _database.HashGetAllAsync(key);
                
                foreach (var entry in hashEntries)
                {
                    if (entry.Value.HasValue)
                    {
                        var typingUser = JsonSerializer.Deserialize<TypingUserModel>(entry.Value.ToString());
                        if (typingUser != null)
                        {
                            // Kiểm tra xem typing status có còn hợp lệ không (trong vòng 30 giây)
                            var typingDateTime = DateTimeOffset.FromUnixTimeMilliseconds(typingUser.TypingStartTime);
                            if (DateTimeOffset.UtcNow.Subtract(typingDateTime).TotalSeconds < 30)
                            {
                                // Đảm bảo user có đầy đủ thông tin
                                if (string.IsNullOrEmpty(typingUser.DisplayName) || string.IsNullOrEmpty(typingUser.Avatar))
                                {
                                    var (displayName, avatar) = await GetUserInfoAsync(typingUser.UserId, cancellationToken);
                                    if (!string.IsNullOrEmpty(displayName))
                                    {
                                        typingUser.DisplayName = displayName;
                                        typingUser.Avatar = avatar;
                                        
                                        // Cập nhật lại vào Redis
                                        var updatedTypingJson = JsonSerializer.Serialize(typingUser);
                                        await _database.HashSetAsync(key, entry.Name.ToString(), updatedTypingJson);
                                    }
                                }
                                
                                typingUsers.Add(typingUser);
                            }
                            else
                            {
                                // Xóa typing status hết hạn
                                await _database.HashDeleteAsync(key, entry.Name.ToString());
                            }
                        }
                    }
                }
                
                _logger.LogInformation($"Retrieved {typingUsers.Count} typing users with full info from chat {chatCode}");
                return typingUsers;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting typing users with full info for chat {chatCode}");
                return new List<TypingUserModel>();
            }
        }

        /// <summary>
        /// Lấy thông tin user từ cache hoặc database
        /// </summary>
        private async Task<(string? displayName, string? avatar)> GetUserInfoAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Thử lấy từ cache trước
                var userCacheKey = $"{_configRedis.KeyPrefix}user:{userId}";
                var cachedUserJson = await _database.StringGetAsync(userCacheKey);
                
                if (cachedUserJson.HasValue)
                {
                    try
                    {
                        var cachedUser = JsonSerializer.Deserialize<dynamic>(cachedUserJson.ToString());
                        if (cachedUser != null)
                        {
                            return (cachedUser.GetProperty("displayName").GetString(), 
                                   cachedUser.GetProperty("avatar").GetString());
                        }
                    }
                    catch
                    {
                        // Nếu cache bị lỗi, xóa và lấy từ DB
                        await _database.KeyDeleteAsync(userCacheKey);
                    }
                }
                
                // Lấy từ database nếu không có cache
                var user = await _userRepository.GetById(userId, cancellationToken);
                if (user != null)
                {
                    var displayName = user.Firstname + " " + user.Lastname;
                    var avatar = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, user.Avatar);
                    
                    // Cache thông tin user trong 1 giờ
                    var userInfo = new
                    {
                        displayName = displayName,
                        avatar = avatar
                    };
                    var userInfoJson = JsonSerializer.Serialize(userInfo);
                    await _database.StringSetAsync(userCacheKey, userInfoJson, TimeSpan.FromHours(1));
                    
                    return (displayName, avatar);
                }
                
                return (null, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting user info for user {userId}");
                return (null, null);
            }
        }
    }
} 