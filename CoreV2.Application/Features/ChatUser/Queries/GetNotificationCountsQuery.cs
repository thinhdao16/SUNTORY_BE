using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetNotificationCountsQuery : BaseFields, IRequest<GetNotificationCountsResponseModel>
    {

    }

    public class GetNotificationCountsResponseModel
    {
        public ulong UserId { get; set; }
        public int UnreadRoomsCount { get; set; }
        public int PendingFriendRequestsCount { get; set; }
    }

    public class GetNotificationCountsQueryHandler : IRequestHandler<GetNotificationCountsQuery, GetNotificationCountsResponseModel>
    {
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IFriendRequestRepository _friendRequestRepository;
        private readonly IRedisRoomChatService? _redisRoomChatService;
        private readonly ILogger<GetNotificationCountsQueryHandler> _logger;

        public GetNotificationCountsQueryHandler(
            IChatParticipantRepository chatParticipantRepository,
            IFriendRequestRepository friendRequestRepository,
            IRedisRoomChatService? redisRoomChatService = null,
            ILogger<GetNotificationCountsQueryHandler> logger = null)
        {
            _chatParticipantRepository = chatParticipantRepository;
            _friendRequestRepository = friendRequestRepository;
            _redisRoomChatService = redisRoomChatService;
            _logger = logger;
        }

        public async Task<GetNotificationCountsResponseModel> Handle(GetNotificationCountsQuery request, CancellationToken cancellationToken)
        {
            try
            {
                _logger?.LogInformation($"Getting notification counts for user {request.UserId}");

                var unreadRoomsCount = 0;
                var pendingFriendRequestsCount = 0;

                // 1. Đếm số RoomChat chưa đọc từ Redis
                if (_redisRoomChatService != null)
                {
                    // Lấy danh sách chat codes của user
                    var userChatCodes = await _chatParticipantRepository.Get(
                        filter: cp => cp.UserId == request.UserId 
                                    && cp.DeleteDate == null 
                                    && cp.ChatInfo.DeleteDate == null,
                        includes: cp => cp.Include(c => c.ChatInfo)
                    ).Select(cp => new { cp.ChatInfo.Code }).ToListAsync(cancellationToken);

                    // Kiểm tra unread count cho từng room
                    foreach (var chatInfo in userChatCodes)
                    {
                        var unreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(chatInfo.Code, request.UserId, cancellationToken);
                        
                        if (unreadCount > 0)
                        {
                            unreadRoomsCount++;
                        }
                    }
                }

                // 2. Đếm số lời mời kết bạn đang pending
                pendingFriendRequestsCount = await _friendRequestRepository.Get(
                    filter: fr => fr.ToUserId == request.UserId 
                                && fr.Status == (int)AppEnums.NormalStatus.Active
                                && fr.DeleteDate == null
                                && fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING
                ).CountAsync(cancellationToken);

                var result = new GetNotificationCountsResponseModel
                {
                    UserId = request.UserId,
                    UnreadRoomsCount = unreadRoomsCount,
                    PendingFriendRequestsCount = pendingFriendRequestsCount
                };

                _logger?.LogInformation($"Successfully got notification counts for user {request.UserId}: UnreadRooms={unreadRoomsCount}, PendingFriendRequests={pendingFriendRequestsCount}");

                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Error getting notification counts for user {request.UserId}");
                throw;
            }
        }
    }
} 