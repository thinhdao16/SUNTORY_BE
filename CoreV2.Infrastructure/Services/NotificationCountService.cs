using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CoreV2.Infrastructure.Services
{
    /// <summary>
    /// Service xử lý việc đếm và gửi notification về số lượng RoomChat chưa đọc và FriendRequest chưa xử lý
    /// </summary>
    public class NotificationCountService : INotificationCountService
    {
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IFriendRequestRepository _friendRequestRepository;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly ILogger<NotificationCountService> _logger;

        public NotificationCountService(
            IChatParticipantRepository chatParticipantRepository,
            IFriendRequestRepository friendRequestRepository,
            IRedisRoomChatService redisRoomChatService,
            IChatNotificationService chatNotificationService,
            ILogger<NotificationCountService> logger)
        {
            _chatParticipantRepository = chatParticipantRepository;
            _friendRequestRepository = friendRequestRepository;
            _redisRoomChatService = redisRoomChatService;
            _chatNotificationService = chatNotificationService;
            _logger = logger;
        }

        public async Task SendNotificationCountsToUserAsync(ulong userId, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Getting notification counts for user {userId}");

                var unreadRoomsCount = 0;
                var pendingFriendRequestsCount = 0;

                // 1. Đếm số RoomChat chưa đọc từ Redis
                try
                {
                    // Chỉ lấy ChatInfoId và Code, không cần include toàn bộ entity
                    var userChatCodes = await _chatParticipantRepository.Get(
                        filter: cp => cp.UserId == userId 
                                    && cp.DeleteDate == null 
                                    && cp.ChatInfo.DeleteDate == null,
                        includes: cp => cp.Include(c => c.ChatInfo)
                    ).Select(cp => new { cp.ChatInfo.Code }).ToListAsync(cancellationToken);

                    // Kiểm tra unread count cho từng room
                    foreach (var chatInfo in userChatCodes)
                    {
                        var unreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatInfo.Code, userId);
                        
                        if (unreadCount > 0)
                        {
                            unreadRoomsCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error counting unread rooms for user {userId}");
                }

                // 2. Đếm số lời mời kết bạn đang pending
                try
                {
                    pendingFriendRequestsCount = await _friendRequestRepository.Get(
                        filter: fr => fr.ToUserId == userId 
                                    && fr.Status == (int)AppEnums.NormalStatus.Active
                                    && fr.DeleteDate == null
                                    && fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING
                    ).CountAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error counting pending friend requests for user {userId}");
                }

                _logger.LogInformation($"RoomChatAndFriendRequestReceived: UserId: {userId}, UnreadRoomsCount: {unreadRoomsCount}, PendingFriendRequestsCount: {pendingFriendRequestsCount}");

                // 3. Gửi SignalR notification
                await _chatNotificationService.SendNotificationToUserAsync(
                    userId,
                    "RoomChatAndFriendRequestReceived",
                    new
                    {
                        UserId = userId,
                        UnreadRoomsCount = unreadRoomsCount,
                        PendingFriendRequestsCount = pendingFriendRequestsCount
                    },
                    cancellationToken);

                _logger.LogInformation($"Sent notification counts to user {userId}: UnreadRooms={unreadRoomsCount}, PendingFriendRequests={pendingFriendRequestsCount}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending notification counts for user {userId}");
                
                // Gửi thông báo lỗi về cho client
                try
                {
                    await _chatNotificationService.SendNotificationToUserAsync(
                        userId,
                        "RoomChatAndFriendRequestReceived",
                        new
                        {
                            UserId = userId,
                            Error = "Can't get notification counts"
                        },
                        cancellationToken);
                }
                catch (Exception notifyEx)
                {
                    _logger.LogError(notifyEx, $"Error sending error notification to user {userId}");
                }
            }
        }

        public async Task SendNotificationCountsToUsersAsync(IEnumerable<ulong> userIds, CancellationToken cancellationToken = default)
        {
            await Task.Delay(500);

            // Chạy tuần tự để tránh lỗi DbContext concurrency
            foreach (var userId in userIds)
            {
                await SendNotificationCountsToUserAsync(userId, cancellationToken);
            }
        }
    }
} 