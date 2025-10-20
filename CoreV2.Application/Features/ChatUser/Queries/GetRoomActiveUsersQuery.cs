using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.Application.Features.ChatUser.Queries
{
    public class GetRoomActiveUsersQuery : IRequest<RoomActiveUsersResponseModel?>
    {
        [FromQuery(Name = "chatCode")]
        public string ChatCode { get; set; } = string.Empty;

        public class GetRoomActiveUsersQueryHandler : IRequestHandler<GetRoomActiveUsersQuery, RoomActiveUsersResponseModel?>
        {
            private readonly IUserActiveRoomService _userActiveRoomService;

            public GetRoomActiveUsersQueryHandler(IUserActiveRoomService userActiveRoomService)
            {
                _userActiveRoomService = userActiveRoomService;
            }

            public async Task<RoomActiveUsersResponseModel?> Handle(GetRoomActiveUsersQuery query, CancellationToken cancellationToken)
            {
                if (string.IsNullOrEmpty(query.ChatCode))
                {
                    throw new ArgumentException("ChatCode is required");
                }

                var activeUserCount = await _userActiveRoomService.GetActiveUserCountInRoomAsync(query.ChatCode, cancellationToken);
                var activeUserIds = await _userActiveRoomService.GetActiveUsersInRoomAsync(query.ChatCode, cancellationToken);
                
                var response = new RoomActiveUsersResponseModel
                {
                    ChatCode = query.ChatCode,
                    ActiveUserCount = activeUserCount,
                    ActiveUserIds = activeUserIds,
                    LastUpdatedTime = DateTime.UtcNow
                };

                return response;
            }
        }
    }
} 