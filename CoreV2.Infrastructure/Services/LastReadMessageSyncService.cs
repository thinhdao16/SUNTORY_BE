using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using CoreV2.Domain.Constants;

namespace CoreV2.Infrastructure.Services
{
    public class LastReadMessageSyncService : ILastReadMessageSyncService
    {
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<LastReadMessageSyncService> _logger;

        public LastReadMessageSyncService(
            IRedisRoomChatService redisRoomChatService,
            IChatParticipantRepository chatParticipantRepository,
            IUnitOfWork unitOfWork,
            ILogger<LastReadMessageSyncService> logger)
        {
            _redisRoomChatService = redisRoomChatService;
            _chatParticipantRepository = chatParticipantRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<bool> SyncLastReadMessagesFromRedisToDatabaseAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                //_logger.LogInformation("Starting sync last read messages from Redis to Database");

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
                        var (success, updatedCount) = await SyncLastReadMessagesForRoomWithoutSaveAsync(chatCode, cancellationToken);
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
                        _logger.LogError(ex, $"Error syncing last read messages for room {chatCode}");
                    }
                }

                // Chỉ SaveChanges một lần duy nhất cho tất cả các thay đổi
                if (hasAnyChanges)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    // _logger.LogInformation($"Completed sync last read messages. Synced {totalRoomsProcessed} rooms, updated {totalUpdatedCount} last read messages");
                }
                else
                {
                    //_logger.LogInformation($"Completed sync last read messages. Synced {totalRoomsProcessed} rooms, no changes needed");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing last read messages from Redis to Database");
                return false;
            }
        }

        public async Task<bool> SyncLastReadMessagesForRoomAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                var (success, updatedCount) = await SyncLastReadMessagesForRoomWithoutSaveAsync(chatCode, cancellationToken);
                
                if (success && updatedCount > 0)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation($"Updated {updatedCount} last read messages for room {chatCode}");
                }

                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing last read messages for room {chatCode}");
                return false;
            }
        }

        public async Task<bool> SyncLastReadMessageForUserInRoomAsync(string chatCode, ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy last read message từ Redis
                var redisLastReadMessageId = await _redisRoomChatService.GetLastReadMessageAsync(chatCode, userId, cancellationToken);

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

                // Chỉ cập nhật nếu last read message thay đổi
                if (chatParticipant.LastReadMessageId != redisLastReadMessageId)
                {
                    var oldLastReadMessageId = chatParticipant.LastReadMessageId;
                    chatParticipant.LastReadMessageId = redisLastReadMessageId;
                    chatParticipant.UpdateDate = DateTime.UtcNow;

                    _chatParticipantRepository.Update(chatParticipant);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation($"Updated last read message for user {userId} in room {chatCode} from {oldLastReadMessageId} to {redisLastReadMessageId}");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing last read message for user {userId} in room {chatCode}");
                return false;
            }
        }

        private async Task<(bool success, int updatedCount)> SyncLastReadMessagesForRoomWithoutSaveAsync(string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy tất cả last read messages của room từ Redis
                var lastReadMessages = await _redisRoomChatService.GetAllLastReadMessagesAsync(chatCode, cancellationToken);

                if (!lastReadMessages.Any())
                {
                    return (true, 0);
                }

                // Lấy tất cả ChatParticipant cho room này từ database
                var chatParticipants = await _chatParticipantRepository.Get(
                    filter: cp => cp.ChatInfo.Code == chatCode && cp.DeleteDate == null
                ).ToListAsync(cancellationToken);

                var updatedCount = 0;

                foreach (var kvp in lastReadMessages)
                {
                    var userId = kvp.Key;
                    var redisLastReadMessageId = kvp.Value;

                    // Tìm ChatParticipant tương ứng
                    var chatParticipant = chatParticipants.FirstOrDefault(cp => cp.UserId == userId);
                    
                    if (chatParticipant == null)
                    {
                        // _logger.LogWarning($"ChatParticipant not found for user {userId} in room {chatCode}");
                        continue;
                    }

                    // Chỉ cập nhật nếu last read message thay đổi
                    if (chatParticipant.LastReadMessageId != redisLastReadMessageId)
                    {
                        var oldLastReadMessageId = chatParticipant.LastReadMessageId;
                        chatParticipant.LastReadMessageId = redisLastReadMessageId;
                        chatParticipant.UpdateDate = DateTime.UtcNow;

                        _chatParticipantRepository.Update(chatParticipant);
                        updatedCount++;

                        _logger.LogDebug($"Updated last read message for user {userId} in room {chatCode} from {oldLastReadMessageId} to {redisLastReadMessageId}");
                    }
                }

                return (true, updatedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error syncing last read messages for room {chatCode}");
                return (false, 0);
            }
        }
    }
} 