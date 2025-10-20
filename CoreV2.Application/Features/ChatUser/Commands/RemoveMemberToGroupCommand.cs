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
using Newtonsoft.Json;
using CoreV2.Application.Features.Account.Queries;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class RemoveMemberToGroupCommand : BaseFields, IRequest<RemoveMemberToGroupResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;

        [Required]
        public List<ulong> UserIds { get; set; } = new List<ulong>();
    }

    public class RemoveMemberToGroupResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public List<ulong> RemovedUserIds { get; set; } = new List<ulong>();
        public string Message { get; set; } = null!;
    }

    public class RemoveMemberToGroupCommandHandler : BaseFields, IRequestHandler<RemoveMemberToGroupCommand, RemoveMemberToGroupResponseModel?>
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly ILogger<RemoveMemberToGroupCommandHandler> _logger;
        private readonly IMediator _mediator;

        public RemoveMemberToGroupCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IChatFirebaseNotificationService chatFirebaseNotificationService,
            IRedisRoomChatService redisRoomChatService,
            ILogger<RemoveMemberToGroupCommandHandler> logger,
            IMediator mediator)
        {
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _chatNotificationService = chatNotificationService;
            _chatFirebaseNotificationService = chatFirebaseNotificationService;
            _redisRoomChatService = redisRoomChatService;
            _logger = logger;
            _mediator = mediator;
        }

        public async Task<RemoveMemberToGroupResponseModel?> Handle(RemoveMemberToGroupCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Kiểm tra ChatInfo có tồn tại không
                var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode && c.DeleteDate == null, cancellationToken: cancellationToken);
                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 2. Kiểm tra user hiện tại có phải là admin của chat room không
                var currentUserParticipant = await _chatParticipantRepository.GetOne(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          cp.UserId == request.UserId &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active) &&
                          cp.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (currentUserParticipant == null || currentUserParticipant.IsAdmin != 1)
                {
                    throw new Exception("You do not have permission to remove members from this chat room. Only admin can remove members.");
                }

                // 3. Kiểm tra danh sách UserIds không được rỗng
                if (request.UserIds == null || request.UserIds.Count == 0)
                {
                    throw new Exception("List userIds is required");
                }

                // 4. Kiểm tra xem có user nào trong danh sách là admin không
                var adminParticipants = await _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          request.UserIds.Contains(cp.UserId.Value) &&
                          cp.IsAdmin == 1 &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active) &&
                          cp.DeleteDate == null)
                    .ToListAsync(cancellationToken);

                if (adminParticipants.Any())
                {
                    var adminUserIds = adminParticipants.Select(cp => cp.UserId.Value).ToList();
                    throw new Exception($"Cannot remove admin users: {string.Join(", ", adminUserIds)}");
                }

                // 5. Lấy danh sách participants cần xóa
                var participantsToRemove = await _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          request.UserIds.Contains(cp.UserId.Value) &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active) &&
                          cp.DeleteDate == null)
                    .ToListAsync(cancellationToken);

                if (participantsToRemove.Count == 0)
                {
                    throw new Exception("No valid members found to remove from this chat room");
                }

                var currentTime = DateTime.UtcNow;
                var removedUserIds = new List<ulong>();

                // 6. Xóa những user khỏi participants
                foreach (var participant in participantsToRemove)
                {
                    participant.Status = Convert.ToInt32(NormalStatus.Remove);
                    participant.UpdateDate = currentTime;
                    participant.UpdateUser = request.UserId;
                    _chatParticipantRepository.Update(participant);
                    removedUserIds.Add(participant.UserId.Value);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 7. Tạo response model
                var response = new RemoveMemberToGroupResponseModel
                {
                    ChatInfoId = chatInfo.Id,
                    ChatCode = chatInfo.Code,
                    Title = chatInfo.Title,
                    RemovedUserIds = removedUserIds,
                    Message = $"Successfully removed {removedUserIds.Count} member(s) from group chat"
                };

                // 8. Cập nhật Redis cache
                try
                {
                    // Tạo ChatHistoryModel để cập nhật Redis
                    var chatHistoryModel = new ChatHistoryModel
                    {
                        Id = chatInfo.Id,
                        Code = chatInfo.Code,
                        Title = chatInfo.Title,
                        AvatarRoomChat = chatInfo.AvatarRoomChat,
                        Type = chatInfo.Type,
                        Topic = chatInfo.Topic,
                        Status = chatInfo.Status,
                        CreateDate = chatInfo.CreateDate,
                        UpdateDate = chatInfo.UpdateDate,
                        UnreadCount = 0, // Sẽ được cập nhật riêng nếu cần
                        LastMessageInfo = null // Sẽ được cập nhật riêng nếu cần
                    };

                    // Cập nhật thông tin room chat trong Redis
                    await _redisRoomChatService.UpdateRoomChatAsync(chatInfo.Code, chatHistoryModel, cancellationToken);

                    // Xóa room chat khỏi danh sách của những user bị loại khỏi nhóm
                    foreach (var userId in removedUserIds)
                    {
                        await _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatInfo.Code, cancellationToken);
                    }

                    // Lưu thông tin chi tiết của Group room chat vào Redis
                    await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, chatHistoryModel, cancellationToken);

                    _logger.LogInformation($"Updated Redis cache for Group room chat {chatInfo.Code} after removing members");
                }
                catch (Exception redisEx)
                {
                    _logger.LogError(redisEx, $"Error updating Redis cache for Group room chat {chatInfo.Code} after removing members");
                    // Không throw exception vì đây chỉ là cache, không ảnh hưởng đến logic chính
                }

                // 9. Gửi thông báo
                try
                {
                    // Gửi thông báo đến tất cả participants trong chat room
                    await _chatNotificationService.NotifyGroupChatUpdatedAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        cancellationToken);

                    // Gửi thông báo riêng cho những user bị loại khỏi nhóm
                    await _chatNotificationService.NotifyUserKickedFromGroupChatAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        removedUserIds,
                        cancellationToken);

                    // Xóa những user bị loại khỏi chat room để họ không còn nhận được thông báo từ room chat này nữa
                    foreach (var userId in removedUserIds)
                    {
                        await _chatNotificationService.RemoveUserFromChatRoomAsync(userId, chatInfo.Code, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending member removed notification: {ex.Message}");
                }

                // 10. Gửi Firebase notification
                try
                {
                    // Lấy thông tin user thực hiện remove để hiển thị tên trong notification
                    var removerUser = await _userRepository.GetOne(u => u.Id == request.UserId && u.DeleteDate == null, cancellationToken: cancellationToken);
                    var removerName = $"{removerUser?.Firstname} {removerUser?.Lastname}".Trim();

                    // Lấy danh sách participants còn lại trong group sau khi remove
                    var remainingParticipants = await _chatParticipantRepository.Get(
                        cp => cp.ChatInfoId == chatInfo.Id &&
                              cp.Status == Convert.ToInt32(NormalStatus.Active) &&
                              cp.DeleteDate == null)
                        .Select(cp => cp.UserId.Value)
                        .ToListAsync(cancellationToken);

                    await _chatFirebaseNotificationService.SendMemberRemovedFromGroupNotificationAsync(
                        response,
                        request.UserId,
                        removerName,
                        remainingParticipants,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase member removed notification: {ex.Message}");
                }

                // Gửi tin nhắn thông báo thành viên bị loại khỏi group - gửi 1 tin nhắn duy nhất với tất cả user ID
                try
                {
                    if (removedUserIds.Any())
                    {
                        var removedUserIdsString = string.Join(",", removedUserIds);

                        var getUserQuery = new GetUsersBasicInfoQuery { UserIds = removedUserIds };
                        var users = await _mediator.Send(getUserQuery, cancellationToken);

                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_KICKED.ToString(),
                            UserIds = removedUserIds,
                            ActorId = request.UserId,
                            Users = users,
                            Actor = actor
                        };
                        var removeMemberMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(removeMemberMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent remove member message to group {chatInfo.Code} for kicked users: {removedUserIdsString}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending remove member message to group {chatInfo.Code}: {ex.Message}");
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing members from group chat: {ex.Message}");
                throw;
            }
        }
    }
} 