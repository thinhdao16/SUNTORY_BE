using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using CoreV2.Domain.Constants;

namespace CoreV2.Infrastructure.Services
{
    public class UnreadCountSyncService : IUnreadCountSyncService
    {
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UnreadCountSyncService> _logger;

        public UnreadCountSyncService(
            IRedisRoomChatService redisRoomChatService,
            IChatParticipantRepository chatParticipantRepository,
            IUnitOfWork unitOfWork,
            ILogger<UnreadCountSyncService> logger)
        {
            _redisRoomChatService = redisRoomChatService;
            _chatParticipantRepository = chatParticipantRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<bool> SyncUnreadCountsFromRedisToDatabaseAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                //_logger.LogInformation("Starting sync unread counts from Redis to Database");

                // Lấy tất cả ChatInfo từ database để sync
                var chatInfos = await _chatParticipantRepository.Get(
                    filter: cp => 
                        (cp.ChatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser || cp.ChatInfo.Type == (int)AppEnums.ChatInfoType.Group) &&
                        cp.DeleteDate == null
                ).Select(cp => cp.ChatInfo.Code).Distinct().ToListAsync(cancellationToken);

                var totalUpdatedCount = 0;
                var totalRoomsProcessed = 0;
                var hasAnyChanges = false;

                foreach (var chatCode in chatInfos)
                {
                    try
                    {
                        var (success, updatedCount) = await SyncUnreadCountsForRoomWithoutSaveAsync(chatCode, cancellationToken);
                        if (success)
                        {
                            totalRoomsProcessed++;
                            totalUpdatedCount += updatedCount;
                            if (updatedCount > 0)
                            {
                                hasAnyChanges = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error syncing unread counts for room {chatCode}");
                    }
                }

                // Chỉ SaveChanges một lần duy nhất cho tất cả các thay đổi
                if (hasAnyChanges)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    // _logger.LogInformation($"Completed sync unread counts. Synced {totalRoomsProcessed} rooms, updated {totalUpdatedCount} unread counts");
                }
                else
                {
                    //_logger.LogInformation($"Completed sync unread counts. Synced {totalRoomsProcessed} rooms, no changes needed");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing unread counts from Redis to Database");
                return false;
            }
        }

        public async Task<bool> SyncUnreadCountsForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var (success, updatedCount) = await SyncUnreadCountsForRoomWithoutSaveAsync(chatCode, cancellationToken);
                
                if (success && updatedCount > 0)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation($"Updated {updatedCount} unread counts for room {chatCode}");
                }

                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing unread counts for room {chatCode}");
                return false;
            }
        }

        public async Task<bool> SyncUnreadCountForUserInRoomAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy unread count từ Redis
                var redisUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatCode, userId, cancellationToken);

                // Tìm ChatParticipant trong database
                var chatParticipant = await _chatParticipantRepository.Get(
                    filter: cp => cp.UserId == userId && 
                                 cp.ChatInfo.Code == chatCode &&
                                 cp.DeleteDate == null
                ).FirstOrDefaultAsync(cancellationToken);

                if (chatParticipant == null)
                {
                    // _logger.LogWarning($"ChatParticipant not found for user {userId} in room {chatCode}");
                    return false;
                }

                // Chỉ cập nhật nếu unread count thay đổi
                if (chatParticipant.UnreadCount != redisUnreadCount)
                {
                    var oldUnreadCount = chatParticipant.UnreadCount ?? 0;
                    chatParticipant.UnreadCount = redisUnreadCount;
                    chatParticipant.UpdateDate = DateTime.UtcNow;

                    _chatParticipantRepository.Update(chatParticipant);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing unread count for user {userId} in room {chatCode}");
                return false;
            }
        }

        private async Task<(bool success, int updatedCount)> SyncUnreadCountsForRoomWithoutSaveAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy tất cả unread counts của room từ Redis
                var unreadCounts = await _redisRoomChatService.GetAllUnreadCountsForRoomAsync(chatCode, cancellationToken);

                if (!unreadCounts.Any())
                {
                    return (true, 0);
                }

                // Lấy tất cả ChatParticipant cho room này từ database
                var chatParticipants = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfo.Code == chatCode && cp.DeleteDate == null
                ).ToListAsync(cancellationToken);

                var updatedCount = 0;

                foreach (var kvp in unreadCounts)
                {
                    var userId = kvp.Key;
                    var redisUnreadCount = kvp.Value;

                    // Tìm ChatParticipant tương ứng
                    var chatParticipant = chatParticipants.FirstOrDefault(cp => cp.UserId == userId);
                    
                    if (chatParticipant == null)
                    {
                        // _logger.LogWarning($"ChatParticipant not found for user {userId} in room {chatCode}");
                        continue;
                    }

                    // Chỉ cập nhật nếu unread count thay đổi
                    if (chatParticipant.UnreadCount != redisUnreadCount)
                    {
                        var oldUnreadCount = chatParticipant.UnreadCount ?? 0;
                        chatParticipant.UnreadCount = redisUnreadCount;
                        chatParticipant.UpdateDate = DateTime.UtcNow;

                        _chatParticipantRepository.Update(chatParticipant);
                        updatedCount++;
                    }
                }

                return (true, updatedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing unread counts for room {chatCode}");
                return (false, 0);
            }
        }
    }
} 