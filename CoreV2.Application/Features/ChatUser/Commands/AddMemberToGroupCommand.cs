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
using Newtonsoft.Json;
using CoreV2.Application.Features.Account.Queries;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class AddMemberToGroupCommand : BaseFields, IRequest<AddMemberToGroupResponseModel?>
    {
        [Required]
        public string ChatCode { get; set; } = null!;

        [Required]
        public List<ulong> UserIds { get; set; } = new List<ulong>();
    }

    public class AddMemberToGroupCommandHandler : BaseFields, IRequestHandler<AddMemberToGroupCommand, AddMemberToGroupResponseModel?>
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IChatSyncService _chatSyncService;
        private readonly ILogger<AddMemberToGroupCommandHandler> _logger;
        private readonly IMediator _mediator;

        public AddMemberToGroupCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IChatFirebaseNotificationService chatFirebaseNotificationService,
            IRedisRoomChatService redisRoomChatService,
            IChatSyncService chatSyncService,
            ILogger<AddMemberToGroupCommandHandler> logger,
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
            _chatSyncService = chatSyncService;
            _logger = logger;
            _mediator = mediator;
        }

        public async Task<AddMemberToGroupResponseModel?> Handle(AddMemberToGroupCommand request, CancellationToken cancellationToken)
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
                var currentUserParticipant = _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          cp.UserId == request.UserId &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active))
                    .FirstOrDefault();

                if (currentUserParticipant == null || currentUserParticipant.IsAdmin != 1)
                {
                    throw new Exception("You do not have permission to add members to this chat room. Only admin can add members.");
                }

                // 3. Kiểm tra danh sách UserIds không được rỗng
                if (request.UserIds == null || request.UserIds.Count == 0)
                {
                    throw new Exception("List userIds is required");
                }

                // 4. Kiểm tra tất cả user có tồn tại không
                var existingUsers = _userRepository.Get(u => request.UserIds.Contains(u.Id) && u.DeleteDate == null);
                if (existingUsers.Count() != request.UserIds.Count)
                {
                    throw new Exception("Some users do not exist or have been deleted");
                }

                // 5. Lấy danh sách participants hiện tại
                var currentParticipants = _chatParticipantRepository.Get(
                    cp => cp.ChatInfoId == chatInfo.Id &&
                          cp.Status == Convert.ToInt32(NormalStatus.Active))
                    .ToList();

                var currentTime = DateTime.UtcNow;
                var newParticipants = new List<ChatParticipant>();
                var addedUserIds = new List<ulong>();

                // 6. Thêm những user mới chưa có trong participants
                var existingUserIds = currentParticipants.Select(cp => cp.UserId).ToList();
                foreach (var userId in request.UserIds)
                {
                    if (!existingUserIds.Contains(userId))
                    {
                        var newParticipant = new ChatParticipant
                        {
                            ChatInfoId = chatInfo.Id,
                            UserId = userId,
                            Type = Convert.ToInt32(ChatParticipantType.User),
                            IsQuiet = 0, // Không tắt thông báo
                            Role = Convert.ToInt32(RoleChat.User),
                            IsAdmin = 0, // Không phải admin
                            Status = Convert.ToInt32(NormalStatus.Active),
                            CreateDate = currentTime,
                            CreateUser = request.UserId,
                            UpdateDate = currentTime,
                            UpdateUser = request.UserId
                        };
                        _chatParticipantRepository.Add(newParticipant);
                        newParticipants.Add(newParticipant);
                        addedUserIds.Add(userId);
                    }
                }

                if (newParticipants.Count == 0)
                {
                    throw new Exception("All users are already members of this chat room");
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // 7. Lưu vào Redis
                try
                {
                    // Tạo model room chat để lưu vào Redis
                    var roomChatModel = new ChatHistoryModel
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
                        UnreadCount = 0
                    };

                    // Cập nhật room chat trong Redis
                    await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, roomChatModel, cancellationToken);

                    // Thêm room chat vào danh sách của những user mới được thêm
                    foreach (var userId in addedUserIds)
                    {
                        // Thử sync từ database trước nếu Redis không có dữ liệu
                        try
                        {
                            await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(userId, cancellationToken);
                            _logger.LogInformation($"Synced user {userId} room chats from database before adding to group");
                        }
                        catch (Exception syncEx)
                        {
                            _logger.LogWarning(syncEx, $"Failed to sync user {userId} room chats from database, continuing with current operation");
                        }

                        // Thêm room chat cho user mới
                        await _redisRoomChatService.AddRoomChatToUserAsync(userId, roomChatModel, cancellationToken);
                    }

                    _logger.LogInformation($"Updated room chat {chatInfo.Code} in Redis for {addedUserIds.Count} new participants");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error updating room chat in Redis: {ex.Message}");
                }

                // 8. Tạo response model
                var response = new AddMemberToGroupResponseModel
                {
                    ChatInfoId = chatInfo.Id,
                    ChatCode = chatInfo.Code,
                    Title = chatInfo.Title,
                    NewParticipants = _mapper.Map<List<ChatParticipantListModel>>(newParticipants),
                    AddedUserIds = addedUserIds
                };

                // 9. Gửi thông báo
                try
                {
                    // Gửi thông báo đến tất cả participants trong chat room
                    await _chatNotificationService.NotifyGroupChatUpdatedAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        cancellationToken);

                    // Gửi thông báo riêng cho những user được thêm vào
                    await _chatNotificationService.NotifyMemberAddedToGroupChatAsync(
                        chatInfo.Id,
                        chatInfo.Code,
                        chatInfo.Title,
                        addedUserIds,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending member added notification: {ex.Message}");
                }

                // 10. Gửi Firebase notification
                try
                {
                    // Lấy thông tin user thêm member để hiển thị tên trong notification
                    var adderUser = await _userRepository.GetOne(u => u.Id == request.UserId && u.DeleteDate == null, cancellationToken: cancellationToken);
                    var adderName = $"{adderUser?.Firstname} {adderUser?.Lastname}".Trim();

                    // Lấy danh sách tất cả participants hiện tại
                    var allCurrentParticipants = _chatParticipantRepository.Get(
                        cp => cp.ChatInfoId == chatInfo.Id &&
                              cp.Status == Convert.ToInt32(NormalStatus.Active) &&
                              cp.UserId.HasValue)
                        .ToList();
                    var allParticipantUserIds = allCurrentParticipants.Select(cp => cp.UserId.Value).ToList();

                    await _chatFirebaseNotificationService.SendMemberAddedToGroupNotificationAsync(
                        response,
                        request.UserId,
                        adderName,
                        addedUserIds,
                        allParticipantUserIds,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase member added notification: {ex.Message}");
                }

                // Gửi tin nhắn thông báo thành viên mới được thêm vào group - gửi 1 tin nhắn duy nhất với tất cả user ID
                try
                {
                    if (addedUserIds.Any())
                    {
                        var userIdsString = string.Join(",", addedUserIds);
                        var getUserQuery = new GetUsersBasicInfoQuery { UserIds = addedUserIds };
                        var users = await _mediator.Send(getUserQuery, cancellationToken);

                        var getActorQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                        var actor = await _mediator.Send(getActorQuery, cancellationToken);

                        var eventChatModel = new EventChatModel
                        {
                            Event = GroupMessageType.NOTIFY_GROUP_CHAT_ADD_MEMBER.ToString(),
                            UserIds = addedUserIds,
                            ActorId = request.UserId,
                            Users = users,
                            Actor = actor
                        };
                        var addMemberMessageCommand = new SendMessageToChatRoomCommand
                        {
                            ChatCode = chatInfo.Code,
                            MessageText = JsonConvert.SerializeObject(eventChatModel),
                            UserId = request.UserId,
                            Files = null,
                            ReplyToMessageCode = null,
                            TempId = null
                        };

                        await _mediator.Send(addMemberMessageCommand, cancellationToken);
                        _logger.LogInformation($"Sent add member message to group {chatInfo.Code} for added users: {userIdsString}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending add member message to group {chatInfo.Code}: {ex.Message}");
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error adding members to group chat: {ex.Message}");
                throw;
            }
        }
    }
} 