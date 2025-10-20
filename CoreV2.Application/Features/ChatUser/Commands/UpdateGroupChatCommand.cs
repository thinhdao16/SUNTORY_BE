using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using static CoreV2.Domain.Constants.AppEnums;
using MediatR;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using CoreV2.Application.Helpers;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using CoreV2.Application.Features.Account.Queries;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class UpdateGroupChatCommand : BaseFields, IRequest<UpdateGroupChatResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;

        public string? Title { get; set; }

        public string? AvatarRoomChat { get; set; }

        public List<ulong>? UserIds { get; set; }
    }

    public class UpdateGroupChatResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? AvatarRoomChat { get; set; }
        public List<ChatParticipantListModel> Participants { get; set; } = new List<ChatParticipantListModel>();
    }

    public class UpdateGroupChatCommandHandler : BaseFields, IRequestHandler<UpdateGroupChatCommand, UpdateGroupChatResponseModel?>
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly ILogger<UpdateGroupChatCommandHandler> _logger;
        private readonly IMediator _mediator;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public UpdateGroupChatCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IChatFirebaseNotificationService chatFirebaseNotificationService,
            IRedisRoomChatService redisRoomChatService,
            ILogger<UpdateGroupChatCommandHandler> logger,
            IMediator mediator,
            UrlHelper urlHelper,
            IOptions<Config> config)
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
            _urlHelper = urlHelper;
            _config = config.Value;
        }

        public async Task<UpdateGroupChatResponseModel?> Handle(UpdateGroupChatCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Chỉ cho phép update RoomChat với Type là Group
                // Kiểm tra ChatInfo có tồn tại không
                var chatInfo = await _chatInfoRepository.GetOne(c => c.Code == request.ChatCode && c.DeleteDate == null, cancellationToken: cancellationToken);
                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // Kiểm tra ChatInfo có phải là Group type không
                if (chatInfo.Type != Convert.ToInt32(ChatInfoType.Group))
                {
                    throw new Exception("Only Group chat rooms can be updated");
                }

                // Kiểm tra user hiện tại có phải là admin của chat room không
                var currentUserParticipant = _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          cp.UserId == request.UserId &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active))
                    .FirstOrDefault();

                if (currentUserParticipant == null || currentUserParticipant.IsAdmin != 1)
                {
                    throw new Exception("You do not have permission to update this chat room. Only admin can update.");
                }

                // Kiểm tra và validate UserIds nếu có dữ liệu
                if (request.UserIds != null && request.UserIds.Count > 0)
                {
                    // Kiểm tra tất cả user có tồn tại không
                    var existingUsers = _userRepository.Get(u => request.UserIds.Contains(u.Id) && u.DeleteDate == null);
                    if (existingUsers.Count() != request.UserIds.Count)
                    {
                        throw new Exception("Some users do not exist or have been deleted");
                    }
                }

                // Cập nhật thông tin ChatInfo
                // Chỉ update Title nếu có dữ liệu input
                if (!string.IsNullOrEmpty(request.Title))
                {
                    chatInfo.Title = request.Title;
                }
                
                // Chỉ update AvatarRoomChat nếu có dữ liệu input
                if (!string.IsNullOrEmpty(request.AvatarRoomChat))
                {
                    chatInfo.AvatarRoomChat = request.AvatarRoomChat;
                }
                
                chatInfo.UpdateDate = DateTime.UtcNow;
                chatInfo.UpdateUser = request.UserId;

                _chatInfoRepository.Update(chatInfo);

                // Lưu danh sách user bị kick và user mới để gửi thông báo riêng
                var kickedUserIds = new List<ulong>();
                var newUserIds = new List<ulong>();

                // Chỉ xử lý participants khi có UserIds được cung cấp
                if (request.UserIds != null && request.UserIds.Count > 0)
                {
                    // Lấy danh sách participants hiện tại
                    var currentParticipants = _chatParticipantRepository.Get(
                        cp => cp.ChatInfoId == chatInfo.Id &&
                              cp.Status == Convert.ToInt32(NormalStatus.Active))
                        .ToList();

                    var currentTime = DateTime.UtcNow;

                    // Cập nhật status của những user không còn trong danh sách mới (trừ admin)
                    foreach (var participant in currentParticipants)
                    {
                        if (!request.UserIds.Contains(participant.UserId.Value))
                        {
                            // Không kick admin khỏi chat room
                            if (participant.IsAdmin == 1)
                            {
                                // Thêm admin vào danh sách UserIds nếu chưa có
                                if (!request.UserIds.Contains(participant.UserId.Value))
                                {
                                    request.UserIds.Add(participant.UserId.Value);
                                }
                                continue; // Bỏ qua việc kick admin
                            }

                            participant.Status = Convert.ToInt32(NormalStatus.Remove);
                            participant.UpdateDate = currentTime;
                            participant.UpdateUser = request.UserId;
                            _chatParticipantRepository.Update(participant);

                            // Thêm vào danh sách user bị kick
                            kickedUserIds.Add(participant.UserId.Value);
                        }
                    }

                    // Thêm những user mới chưa có trong participants
                    var existingUserIds = currentParticipants.Select(cp => cp.UserId).ToList();
                    foreach (var userId in request.UserIds)
                    {
                        if (!existingUserIds.Contains(userId))
                        {
                            // Kiểm tra xem user này có phải là admin hiện tại không
                            var existingAdmin = currentParticipants.FirstOrDefault(cp => cp.UserId == userId && cp.IsAdmin == 1);

                            var newParticipant = new ChatParticipant
                            {
                                ChatInfoId = chatInfo.Id,
                                UserId = userId,
                                Type = Convert.ToInt32(ChatParticipantType.User),
                                IsQuiet = 0, // Không tắt thông báo
                                Role = Convert.ToInt32(RoleChat.User),
                                IsAdmin = existingAdmin?.IsAdmin ?? 0, // Giữ nguyên quyền admin nếu có
                                Status = Convert.ToInt32(NormalStatus.Active),
                                CreateDate = currentTime,
                                CreateUser = request.UserId,
                                UpdateDate = currentTime,
                                UpdateUser = request.UserId
                            };
                            _chatParticipantRepository.Add(newParticipant);

                            // Thêm vào danh sách user mới
                            newUserIds.Add(userId);
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Lấy danh sách participants sau khi cập nhật
                var updatedParticipants = _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active))
                    .ToList();

                // Tạo response model
                var response = new UpdateGroupChatResponseModel
                {
                    ChatInfoId = chatInfo.Id,
                    ChatCode = chatInfo.Code,
                    Title = chatInfo.Title,
                    AvatarRoomChat = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, chatInfo.AvatarRoomChat),
                    Participants = _mapper.Map<List<ChatParticipantListModel>>(updatedParticipants)
                };

                // Cập nhật Redis cache cho RoomChat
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

                    // Cập nhật danh sách room chat cho tất cả participants
                    var allParticipantUserIds = updatedParticipants.Select(cp => cp.UserId.Value).ToList();
                    foreach (var userId in allParticipantUserIds)
                    {
                        // Thêm room chat vào danh sách của user với fallback từ database
                        await _redisRoomChatService.AddRoomChatToUserWithDatabaseFallbackAsync(userId, chatHistoryModel, cancellationToken);
                    }

                    // Xóa room chat khỏi danh sách của những user bị kick (chỉ khi có UserIds được cung cấp)
                    if (kickedUserIds.Any())
                    {
                        foreach (var userId in kickedUserIds)
                        {
                            await _redisRoomChatService.RemoveRoomChatFromUserAsync(userId, chatInfo.Code, cancellationToken);
                        }
                    }

                    // Lưu thông tin chi tiết của Group room chat vào Redis
                    await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, chatHistoryModel, cancellationToken);

                    _logger.LogInformation($"Updated Redis cache for Group room chat {chatInfo.Code}");
                }
                catch (Exception redisEx)
                {
                    _logger.LogError(redisEx, $"Error updating Redis cache for Group room chat {chatInfo.Code}");
                    // Không throw exception vì đây chỉ là cache, không ảnh hưởng đến logic chính
                }

                try
                {
                    // Gửi thông báo đến tất cả participants trong chat room
                    await _chatNotificationService.NotifyGroupChatUpdatedAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        cancellationToken);

                    // Gửi thông báo riêng cho những user bị kick
                    if (kickedUserIds.Any())
                    {
                        await _chatNotificationService.NotifyUserKickedFromGroupChatAsync(
                            chatInfo.Id,
                            chatInfo.Code,
                            chatInfo.Title,
                            kickedUserIds,
                            cancellationToken);
                    }

                    // Gửi thông báo riêng cho những user mới được thêm vào
                    if (newUserIds.Any())
                    {
                        await _chatNotificationService.NotifyMemberAddedToGroupChatAsync(
                            chatInfo.Id,
                            chatInfo.Code,
                            chatInfo.Title,
                            newUserIds,
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending group chat updated notification: {ex.Message}");
                }

                // Xóa những user bị kick khỏi chat room để họ không còn nhận được thông báo từ room chat này nữa
                if (kickedUserIds.Any())
                {
                    try
                    {
                        foreach (var userId in kickedUserIds)
                        {
                            await _chatNotificationService.RemoveUserFromChatRoomAsync(userId, chatInfo.Code, cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error removing kicked users from chat room");
                    }
                }

                // Gửi Firebase notification
                try
                {
                    // Lấy thông tin user update group để hiển thị tên trong notification
                    var updaterUser = await _userRepository.GetOne(u => u.Id == request.UserId && u.DeleteDate == null, cancellationToken: cancellationToken);

                    var updaterName = $"{updaterUser?.Firstname} {updaterUser?.Lastname}".Trim();

                    var allParticipantUserIds = updatedParticipants.Select(cp => cp.UserId.Value).ToList();

                    await _chatFirebaseNotificationService.SendGroupChatUpdatedNotificationAsync(
                        response,
                        request.UserId,
                        updaterName,
                        allParticipantUserIds,
                        kickedUserIds,
                        cancellationToken);

                    // Gửi Firebase notification riêng cho những user mới được thêm vào
                    if (newUserIds.Any())
                    {
                        await _chatFirebaseNotificationService.SendMemberAddedToGroupNotificationAsync(
                            new AddMemberToGroupResponseModel
                            {
                                ChatInfoId = response.ChatInfoId,
                                ChatCode = response.ChatCode,
                                Title = response.Title,
                                NewParticipants = response.Participants.Where(p => newUserIds.Contains(p.UserId.Value)).ToList(),
                                AddedUserIds = newUserIds
                            },
                            request.UserId,
                            updaterName,
                            newUserIds,
                            allParticipantUserIds,
                            cancellationToken);
                    }

                    // Gửi Firebase notification riêng cho những user bị remove khỏi group
                    if (kickedUserIds.Any())
                    {
                        await _chatFirebaseNotificationService.SendMemberRemovedFromGroupNotificationAsync(
                            new RemoveMemberToGroupResponseModel
                            {
                                ChatInfoId = response.ChatInfoId,
                                ChatCode = response.ChatCode,
                                Title = response.Title,
                                RemovedUserIds = kickedUserIds,
                                Message = $"You have been removed from group '{response.Title}'"
                            },
                            request.UserId,
                            updaterName,
                            allParticipantUserIds,
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase group chat updated notification: {ex.Message}");
                }

                // Gửi tin nhắn thông báo cho các hành động khác nhau
                try
                {
                    // Gửi tin nhắn cho user bị kick - gửi 1 tin nhắn duy nhất với tất cả user ID
                    if (kickedUserIds.Any())
                    {
                        var kickedUserIdsString = string.Join(",", kickedUserIds);
                        var getUserQuery = new GetUsersBasicInfoQuery { UserIds = kickedUserIds };
                        var users = await _mediator.Send(getUserQuery, cancellationToken);

                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_KICKED.ToString(),
                            UserIds = kickedUserIds,
                            ActorId = request.UserId,
                            Users = users,
                            Actor = actor
                        };
                        var kickMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(kickMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent kick message to group {chatInfo.Code} for kicked users: {kickedUserIdsString}");
                    }

                    // Gửi tin nhắn cho user được thêm vào - gửi 1 tin nhắn duy nhất với tất cả user ID
                    if (newUserIds.Any())
                    {
                        var newUserIdsString = string.Join(",", newUserIds);

                        var getUserQuery = new GetUsersBasicInfoQuery { UserIds = newUserIds };
                        var users = await _mediator.Send(getUserQuery, cancellationToken);

                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_ADD_MEMBER.ToString(),
                            UserIds = newUserIds,
                            ActorId = request.UserId,
                            Users = users,
                            Actor = actor
                        };
                        var addMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(addMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent add member message to group {chatInfo.Code} for added users: {newUserIdsString}");
                    }

                    // Gửi tin nhắn cho việc cập nhật thông tin tên group - chỉ khi có thay đổi tên group
                    if (!string.IsNullOrEmpty(request.Title))
                    {
                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_ADMIN_RENAME_GROUP.ToString(),
                            UserIds = new List<ulong>(),
                            ActorId = request.UserId,
                            Users = new List<UserBasicInfoModel>(),
                            Actor = actor
                        };
                        var updateMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(updateMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent update message to group {chatInfo.Code} for group info changes by user {request.UserId}");
                    }

                    // Gửi tin nhắn cho việc cập nhật thông tin avatar group - chỉ khi có thay đổi avatar group
                    if (!string.IsNullOrEmpty(request.AvatarRoomChat))
                    {
                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_ADMIN_CHANGE_AVATAR_GROUP.ToString(),
                            UserIds = new List<ulong>(),
                            ActorId = request.UserId,
                            Users = new List<UserBasicInfoModel>(),
                            Actor = actor
                        };
                        var updateMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(updateMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent update message to group {chatInfo.Code} for group avatar changes by user {request.UserId}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending update messages to group {chatInfo.Code}: {ex.Message}");
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating group chat for user {UserId} in chat {ChatCode}", request.UserId, request.ChatCode);
                throw;
            }
        }
    }
}