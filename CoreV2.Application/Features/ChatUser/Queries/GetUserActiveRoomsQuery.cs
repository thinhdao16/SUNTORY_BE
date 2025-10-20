using MediatR;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetUserActiveRoomsQuery : BaseFields, IRequest<UserActiveRoomResponseModel?>
    {
        public class Handler : IRequestHandler<GetUserActiveRoomsQuery, UserActiveRoomResponseModel?>
        {
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IUserActiveRoomService _userActiveRoomService;
            private readonly ILogger<Handler> _logger;

            public Handler(
                IChatParticipantRepository chatParticipantRepository,
                IUserActiveRoomService userActiveRoomService,
                ILogger<Handler> logger)
            {
                _chatParticipantRepository = chatParticipantRepository;
                _userActiveRoomService = userActiveRoomService;
                _logger = logger;
            }

            public async Task<UserActiveRoomResponseModel?> Handle(GetUserActiveRoomsQuery request, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy danh sách active rooms từ Redis
                    var activeRooms = await _userActiveRoomService.GetUserActiveRoomsAsync(request.UserId, cancellationToken);
                    
                    if (!activeRooms.Any())
                    {
                        _logger.LogInformation($"User {request.UserId} has no active rooms");
                        return new UserActiveRoomResponseModel
                        {
                            UserId = request.UserId,
                            ActiveRooms = new List<string>(),
                            LastActiveTime = DateTime.UtcNow
                        };
                    }

                    // Validate quyền truy cập cho từng room
                    var validatedRooms = new List<string>();
                    
                    foreach (var chatCode in activeRooms)
                    {
                        // Kiểm tra quyền truy cập của user vào room
                        var participant = await _chatParticipantRepository.Get(
                            filter: cp => cp.ChatInfo.Code == chatCode 
                                         && cp.UserId == request.UserId 
                                         && cp.DeleteDate == null)
                            .FirstOrDefaultAsync(cancellationToken);

                        if (participant != null)
                        {
                            validatedRooms.Add(chatCode);
                            _logger.LogDebug($"User {request.UserId} has access to room {chatCode}");
                        }
                        else
                        {
                            _logger.LogWarning($"User {request.UserId} does not have access to room {chatCode}, removing from active rooms");
                            // Xóa room khỏi active rooms nếu user không có quyền
                            await _userActiveRoomService.SetUserInactiveInRoomAsync(request.UserId, chatCode, cancellationToken);
                        }
                    }

                    var response = new UserActiveRoomResponseModel
                    {
                        UserId = request.UserId,
                        ActiveRooms = validatedRooms,
                        LastActiveTime = DateTime.UtcNow
                    };

                    _logger.LogInformation($"Retrieved {validatedRooms.Count} active rooms for user {request.UserId}");
                    return response;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error getting active rooms for user {request.UserId}");
                    return null;
                }
            }
        }
    }
} 