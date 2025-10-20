using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;
using MediatR;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class RemoveGroupChatCommand : BaseFields, IRequest<RemoveGroupChatResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;
    }

    public class RemoveGroupChatResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = null!;
    }

    public class RemoveGroupChatCommandHandler : BaseFields, IRequestHandler<RemoveGroupChatCommand, RemoveGroupChatResponseModel?>
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IRedisChatService _redisChatService;
        private readonly ILogger<RemoveGroupChatCommandHandler> _logger;

        public RemoveGroupChatCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IChatFirebaseNotificationService chatFirebaseNotificationService,
            IRedisRoomChatService redisRoomChatService,
            IRedisChatService redisChatService,
            ILogger<RemoveGroupChatCommandHandler> logger)
        {
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _chatNotificationService = chatNotificationService;
            _chatFirebaseNotificationService = chatFirebaseNotificationService;
            _redisRoomChatService = redisRoomChatService;
            _redisChatService = redisChatService;
            _logger = logger;
        }

        public async Task<RemoveGroupChatResponseModel?> Handle(RemoveGroupChatCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Kiểm tra ChatInfo có tồn tại không
                var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode && c.DeleteDate == null, cancellationToken: cancellationToken);
                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 2. Kiểm tra user có tham gia nhóm chat không
                var currentParticipant = await _chatParticipantRepository.GetOne(
                    cp => cp.ChatInfoId == chatInfo.Id 
                          && cp.UserId == request.UserId 
                          && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                          && cp.DeleteDate == null, 
                    cancellationToken: cancellationToken);

                if (currentParticipant == null)
                {
                    throw new Exception("You are not a member of this chat room");
                }

                // 3. Kiểm tra xem user có phải là admin không
                if (currentParticipant.IsAdmin != 1)
                {
                    throw new Exception("Only admin can remove group chat");
                }

                // 4. Set status của ChatInfo thành Remove
                chatInfo.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                chatInfo.UpdateDate = DateTime.Now;
                chatInfo.UpdateUser = request.UserId;

                _chatInfoRepository.Update(chatInfo);

                // 5. Lấy danh sách tất cả participants để gửi thông báo
                var allParticipants = await _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id 
                          && cp.Status == Convert.ToInt32(AppEnums.NormalStatus.Active)
                          && cp.DeleteDate == null)
                    .ToListAsync(cancellationToken);

                var participantUserIds = allParticipants.Select(cp => cp.UserId.Value).ToList();

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 6. Cập nhật thông tin Redis cho tất cả người dùng
                try
                {
                    _logger.LogInformation($"Starting Redis cache update for removed room chat {chatInfo.Code} with {participantUserIds.Count} participants");

                    // Xóa thông tin room chat khỏi Redis
                    await _redisRoomChatService.DeleteRoomChatAsync(chatInfo.Code, cancellationToken);
                    _logger.LogInformation($"Deleted room chat info from Redis: {chatInfo.Code}");

                    // Xóa tất cả tin nhắn của chat room khỏi Redis
                    await _redisChatService.ClearChatMessagesAsync(chatInfo.Code, cancellationToken);
                    _logger.LogInformation($"Cleared chat messages from Redis: {chatInfo.Code}");

                    // Cập nhật thông tin cho tất cả participants
                    var redisUpdateTasks = new List<Task>();

                    foreach (var userId in participantUserIds)
                    {
                        // Xóa room chat khỏi danh sách của user
                        var removeTask = _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatInfo.Code, cancellationToken);
                        redisUpdateTasks.Add(removeTask);

                        // Reset unread count về 0
                        var unreadTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(chatInfo.Code, userId, 0, cancellationToken);
                        redisUpdateTasks.Add(unreadTask);

                        _logger.LogInformation($"Scheduled Redis updates for user {userId} in room {chatInfo.Code}");
                    }

                    // Thực hiện tất cả các task Redis đồng thời
                    await Task.WhenAll(redisUpdateTasks);
                    _logger.LogInformation($"Completed Redis cache updates for {participantUserIds.Count} participants in room {chatInfo.Code}");

                }
                catch (Exception redisEx)
                {
                    _logger.LogError(redisEx, $"Error updating Redis cache for removed room chat {chatInfo.Code}. Error: {redisEx.Message}");
                    // Không throw exception vì đây chỉ là cache, không ảnh hưởng đến logic chính
                    // Nhưng vẫn log để theo dõi
                }

                // 7. Gửi thông báo cho tất cả thành viên
                try
                {
                    await _chatNotificationService.NotifyGroupChatRemovedAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        participantUserIds,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending notification for group chat removed");
                }

                // 8. Xóa tất cả users khỏi chat room để họ không còn nhận được thông báo từ room chat này nữa
                try
                {
                    foreach (var userId in participantUserIds)
                    {
                        await _chatNotificationService.RemoveUserFromChatRoomAsync(userId, chatInfo.Code, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error removing users from chat room");
                }

                // 9. Gửi Firebase notification
                try
                {
                    // Lấy thông tin user xóa group để hiển thị tên trong notification
                    var removerUser = await _userRepository.GetOne(u => u.Id == request.UserId && u.DeleteDate == null, cancellationToken: cancellationToken);

                    var removerName = $"{removerUser?.Firstname} {removerUser?.Lastname}".Trim();
                    if (string.IsNullOrEmpty(removerName))
                    {
                        removerName = "User";
                    }

                    var response = new RemoveGroupChatResponseModel
                    {
                        ChatInfoId = chatInfo.Id,
                        ChatCode = chatInfo.Code,
                        Title = chatInfo.Title,
                        IsSuccess = true,
                        Message = "Group chat removed successfully"
                    };

                    await _chatFirebaseNotificationService.SendGroupChatRemovedNotificationAsync(
                        response,
                        request.UserId,
                        removerName,
                        participantUserIds,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase group chat removed notification: {ex.Message}");
                }

                return new RemoveGroupChatResponseModel
                {
                    ChatInfoId = chatInfo.Id,
                    ChatCode = chatInfo.Code,
                    Title = chatInfo.Title,
                    IsSuccess = true,
                    Message = "Group chat removed successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing group chat for user {UserId} in chat {ChatCode}", request.UserId, request.ChatCode);
                throw; 
            }
        }
    }
} 