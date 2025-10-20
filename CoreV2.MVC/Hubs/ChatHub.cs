using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Entities;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using System.Security.Claims;
using CoreV2.Domain.Constants;
using Newtonsoft.Json;
using CoreV2.Domain.Models.Chat;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.MVC.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IFriendRequestRepository _friendRequestRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ChatHub> _logger;
        private readonly IRedisChatService? _redisChatService;
        private readonly IRedisRoomChatService? _redisRoomChatService;
        private readonly IUserActiveRoomService? _userActiveRoomService;
        private readonly ITypingService? _typingService;
        private readonly IActiveRoomSignalRService? _activeRoomSignalRService;

        public ChatHub(
            IDeviceRepository deviceRepository,
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IFriendRequestRepository friendRequestRepository,
            IUnitOfWork unitOfWork,
            ILogger<ChatHub> logger,
            IRedisChatService? redisChatService = null,
            IRedisRoomChatService? redisRoomChatService = null,
            IUserActiveRoomService? userActiveRoomService = null,
            ITypingService? typingService = null,
            IActiveRoomSignalRService? activeRoomSignalRService = null)
        {
            _deviceRepository = deviceRepository;
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _friendRequestRepository = friendRequestRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _redisChatService = redisChatService;
            _redisRoomChatService = redisRoomChatService;
            _userActiveRoomService = userActiveRoomService;
            _typingService = typingService;
            _activeRoomSignalRService = activeRoomSignalRService;
        }

        public override async Task OnConnectedAsync()
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;

            var deviceId = Context.GetHttpContext()?.Request.Query["deviceId"].ToString();

            _logger.LogInformation($"User connected to ChatHub: ConnectionId: {Context.ConnectionId} - UserId: {userIdClaim} - DeviceId: {deviceId}");

            if (ulong.TryParse(userIdClaim, out var userIdLong))
            {
                // Cập nhật SignalR connection ID trong Device table
                var device = await _deviceRepository.GetOne(d => d.UserId == userIdLong
                    && d.DeviceId == deviceId
                    && d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

                if (device != null)
                {
                    device.SignalRconnectionId = Context.ConnectionId;
                    device.IsOnline = 1;
                    device.LastOnlineDate = DateTime.Now;
                    device.UpdateDate = DateTime.Now;

                    _deviceRepository.Update(device);
                    
                    // Cập nhật trạng thái online trong Redis
                    if (_redisChatService != null)
                    {
                        await _redisChatService.SetUserOnlineStatusAsync(userIdLong, true, Context.ConnectionId);
                    }
                }
                else
                {
                    if (!string.IsNullOrEmpty(deviceId))
                    {
                        var newDevice = new Device
                        {
                            UserId = userIdLong,
                            DeviceId = deviceId,
                            SignalRconnectionId = Context.ConnectionId,
                            IsOnline = 1,
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            LastOnlineDate = DateTime.Now,
                            CreateDate = DateTime.Now,
                            CreateUser = userIdLong,
                        };
                        _deviceRepository.Add(newDevice);
                    }
                }
                await _unitOfWork.SaveChangesAsync();
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (ulong.TryParse(userIdClaim, out var userIdLong))
            {
                // Cập nhật trạng thái offline
                var device = await _deviceRepository.GetOne(d =>
                    d.UserId == userIdLong &&
                    d.SignalRconnectionId == Context.ConnectionId);

                if (device != null)
                {
                    device.SignalRconnectionId = null;
                    device.IsOnline = 0;
                    device.UpdateDate = DateTime.Now;

                    _deviceRepository.Update(device);
                    await _unitOfWork.SaveChangesAsync();
                    
                    // Cập nhật trạng thái offline trong Redis
                    if (_redisChatService != null)
                    {
                        await _redisChatService.SetUserOnlineStatusAsync(userIdLong, false, Context.ConnectionId);
                    }
                    
                    // Xóa user khỏi tất cả active rooms
                    if (_userActiveRoomService != null)
                    {
                        await _userActiveRoomService.RemoveUserFromAllRoomsAsync(userIdLong);
                        _logger.LogInformation($"User {userIdLong} disconnected and removed from all active rooms");
                    }
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        // Phương thức để join vào room chat & bot
        public async Task JoinChatRoom(string deviceId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Chat_{deviceId}");
        }

        // Phương thức để leave room chat & bot
        public async Task LeaveChatRoom(string deviceId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Chat_{deviceId}");
        }

        // Phương thức để join vào room chat user với Code của ChatInfo
        public async Task JoinChatUserRoom(string chatCode)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                // User không hợp lệ
                return;
            }

            // Tìm ChatInfo bằng Code
            var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == chatCode && c.DeleteDate == null);
            if (chatInfo == null)
            {
                // ChatInfo không tồn tại
                return;
            }

            // Kiểm tra xem User có trong ChatParticipant không
            var participant = await _chatParticipantRepository.GetOne(cp =>
                cp.ChatInfoId == chatInfo.Id &&
                cp.UserId == userIdLong &&
                cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                cp.DeleteDate == null);

            if (participant != null)
            {
                // User có quyền join vào room
                await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{chatCode}");
            }
        }

        // Phương thức để leave room chat user
        public async Task LeaveChatUserRoom(string chatCode)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                // User không hợp lệ
                return;
            }

            // Tìm ChatInfo bằng Code
            var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == chatCode && c.DeleteDate == null);
            if (chatInfo == null)
            {
                // ChatInfo không tồn tại
                return;
            }

            // Kiểm tra xem User có trong ChatParticipant không
            var participant = await _chatParticipantRepository.GetOne(cp =>
                cp.ChatInfoId == chatInfo.Id &&
                cp.UserId == userIdLong &&
                cp.DeleteDate == null);

            if (participant != null)
            {
                // User có quyền leave room
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ChatRoom_{chatCode}");
                
                // Cập nhật trạng thái inactive trong Redis
                if (_userActiveRoomService != null)
                {
                    await _userActiveRoomService.SetUserInactiveInRoomAsync(userIdLong, chatCode);
                    _logger.LogInformation($"User {userIdLong} left and set inactive in room {chatCode}");
                }
            }
        }

        // Phương thức để join vào room thông báo cá nhân
        public async Task JoinUserNotify()
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (ulong.TryParse(userIdClaim, out var userIdLong))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"UserNotify_{userIdLong}");
            }
        }

        // Phương thức để leave room thông báo cá nhân
        public async Task LeaveUserNotify()
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (ulong.TryParse(userIdClaim, out var userIdLong))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"UserNotify_{userIdLong}");
            }
        }

        /// <summary>
        /// Cập nhật trạng thái typing của user
        /// </summary>
        public async Task Typing(TypingRequestModel request)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                _logger.LogWarning("Invalid user ID for typing request");
                return;
            }

            if (string.IsNullOrEmpty(request.RoomId))
            {
                _logger.LogWarning("RoomId is required for typing request");
                return;
            }

            try
            {
                // Cập nhật trạng thái typing và gửi thông báo SignalR
                if (_typingService != null)
                {
                    var isTyping = request.Status.ToLower() == "on";
                    await _typingService.UpdateTypingStatusWithNotificationAsync(request.RoomId, userIdLong, isTyping);

                    _logger.LogInformation($"User {userIdLong} {(isTyping ? "started" : "stopped")} typing in room {request.RoomId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing typing request for user {userIdLong} in room {request.RoomId}");
            }
        }

        /// <summary>
        /// Lấy danh sách user đang typing trong room
        /// </summary>
        public async Task GetTypingUsers(string roomId)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                _logger.LogWarning("Invalid user ID for getting typing users");
                return;
            }

            if (string.IsNullOrEmpty(roomId))
            {
                _logger.LogWarning("RoomId is required for getting typing users");
                return;
            }

            try
            {
                // Lấy danh sách user đang typing với thông tin đầy đủ
                if (_typingService != null)
                {
                    var typingUsers = await _typingService.GetTypingUsersWithFullInfoAsync(roomId);
                    
                    // Gửi danh sách về cho user yêu cầu
                    await Clients.Caller.SendAsync("TypingUsersReceived", new
                    {
                        RoomId = roomId,
                        TypingUsers = typingUsers
                    });

                    _logger.LogInformation($"Sent typing users for room {roomId} to user {userIdLong}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting typing users for room {roomId}");
            }
        }

        /// <summary>
        /// Ping user active room thông qua SignalR
        /// </summary>
        public async Task PingActiveRoom(string chatCode)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                _logger.LogWarning("Invalid user ID for ping active room");
                return;
            }

            if (string.IsNullOrEmpty(chatCode))
            {
                _logger.LogWarning("ChatCode is required for ping active room");
                return;
            }

            try
            {
                _logger.LogInformation($"PingActiveRoom: {chatCode} - UserId: {userIdClaim}");

                // Ping active room thông qua service
                if (_activeRoomSignalRService != null)
                {
                    var result = await _activeRoomSignalRService.PingUserActiveRoomAsync(userIdLong, chatCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error pinging active room {chatCode} for user {userIdLong}");
            }
        }

        /// <summary>
        /// Set user inactive trong room thông qua SignalR
        /// </summary>
        public async Task SetInactiveInRoom(string chatCode)
        {
            var userIdClaim = Context.User?.FindFirst(Constants.ClaimUId)?.Value;
            if (!ulong.TryParse(userIdClaim, out var userIdLong))
            {
                _logger.LogWarning("Invalid user ID for set inactive in room");
                return;
            }

            if (string.IsNullOrEmpty(chatCode))
            {
                _logger.LogWarning("ChatCode is required for set inactive in room");
                return;
            }

            try
            {
                _logger.LogInformation($"SetInactiveInRoom: {chatCode} - UserId: {userIdClaim}");

                // Set inactive trong room thông qua service
                if (_activeRoomSignalRService != null)
                {
                    var result = await _activeRoomSignalRService.SetUserInactiveInRoomAsync(userIdLong, chatCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting user {userIdLong} inactive in room {chatCode}");
            }
        }
    }
}