using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;
using MediatR;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class CreateGroupChatCommand : BaseFields, IRequest<CreateGroupChatResponseModel?>
    {
        [Required]
        public string Title { get; set; } = null!;
        
        [Required]
        public List<ulong> UserIds { get; set; } = new List<ulong>();
    }

    public class CreateGroupChatResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public List<ChatParticipantListModel> Participants { get; set; } = new List<ChatParticipantListModel>();
    }

    public class CreateGroupChatCommandHandler : BaseFields, IRequestHandler<CreateGroupChatCommand, CreateGroupChatResponseModel?>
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
        private readonly ILogger<CreateGroupChatCommandHandler> _logger;
        private readonly IMediator _mediator;

        public CreateGroupChatCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IChatFirebaseNotificationService chatFirebaseNotificationService,
            IRedisRoomChatService redisRoomChatService,
            IChatSyncService chatSyncService,
            ILogger<CreateGroupChatCommandHandler> logger,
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

        public async Task<CreateGroupChatResponseModel?> Handle(CreateGroupChatCommand request, CancellationToken cancellationToken)
        {
            // Đảm bảo user tạo group luôn có trong danh sách participants
            var allUserIds = new List<ulong>(request.UserIds);
            if (!allUserIds.Contains(request.UserId))
            {
                allUserIds.Add(request.UserId);
            }

            // Kiểm tra danh sách UserIds không được rỗng
            if (allUserIds.Count == 0)
            {
                throw new Exception("List userIds is required");
            }

            // Kiểm tra tất cả user có tồn tại không
            var existingUsers = _userRepository.Get(u => allUserIds.Contains(u.Id) && u.DeleteDate == null);
            if (existingUsers.Count() != allUserIds.Count)
            {
                throw new Exception("Some users do not exist or have been deleted");
            }

            // Tạo ChatInfo mới
            var chatInfo = new ChatInfo
            {
                Code = Guid.NewGuid().ToString(),
                Title = request.Title,
                Type = Convert.ToInt32(ChatInfoType.Group), // Group chat
                Status = Convert.ToInt32(NormalStatus.Active),
                CreateDate = DateTime.UtcNow,
                CreateUser = request.UserId,
                UpdateDate = DateTime.UtcNow,
                UpdateUser = request.UserId
            };

            // Lưu ChatInfo
            _chatInfoRepository.Add(chatInfo);

            // Tạo danh sách ChatParticipant
            var participants = new List<ChatParticipant>();
            var currentTime = DateTime.UtcNow;

            foreach (var userId in allUserIds)
            {
                var participant = new ChatParticipant
                {
                    ChatInfo = chatInfo,
                    UserId = userId,
                    Type = Convert.ToInt32(ChatParticipantType.User),
                    IsQuiet = 0, // Không tắt thông báo
                    Role = Convert.ToInt32(RoleChat.User),
                    IsAdmin = userId == request.UserId ? (sbyte)1 : (sbyte)0, // Người tạo là admin
                    Status = Convert.ToInt32(NormalStatus.Active),
                    CreateDate = currentTime,
                    CreateUser = request.UserId,
                    UpdateDate = currentTime,
                    UpdateUser = request.UserId
                };
                participants.Add(participant);
            }

            // Lưu tất cả ChatParticipant
            foreach (var participant in participants)
            {
                _chatParticipantRepository.Add(participant);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Tạo response model
            var response = new CreateGroupChatResponseModel
            {
                ChatInfoId = chatInfo.Id,
                ChatCode = chatInfo.Code,
                Title = chatInfo.Title,
                Participants = _mapper.Map<List<ChatParticipantListModel>>(participants)
            };

            // Lưu thông tin room chat vào Redis cho tất cả participants
            try
            {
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

                // Lưu room chat vào Redis
                await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, roomChatModel, cancellationToken);

                // Thêm room chat vào danh sách của tất cả participants
                foreach (var userId in allUserIds)
                {
                    // Thử sync từ database trước nếu Redis không có dữ liệu
                    try
                    {
                        await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(userId, cancellationToken);
                        _logger.LogInformation($"Synced user {userId} room chats from database before adding new room");
                    }
                    catch (Exception syncEx)
                    {
                        _logger.LogWarning(syncEx, $"Failed to sync user {userId} room chats from database, continuing with current operation");
                    }

                    // Thêm room chat mới
                    await _redisRoomChatService.AddRoomChatToUserAsync(userId, roomChatModel, cancellationToken);
                }

                _logger.LogInformation($"Saved room chat {chatInfo.Code} to Redis for {allUserIds.Count} participants");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving room chat to Redis: {ex.Message}");
            }

            try
            {
                await _chatNotificationService.NotifyGroupChatCreatedAsync(
                    chatInfo.Id,
                    chatInfo.Code,
                    chatInfo.Title,
                    allUserIds,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending group chat created notification: {ex.Message}");
            }

            // Gửi Firebase notification
            try
            {
                // Lấy thông tin user tạo group để hiển thị tên trong notification
                var creatorUser = await _userRepository.GetOne(u => u.Id == request.UserId && u.DeleteDate == null, cancellationToken: cancellationToken);

                var creatorName = $"{creatorUser?.Firstname} {creatorUser?.Lastname}".Trim();

                await _chatFirebaseNotificationService.SendGroupChatCreatedNotificationAsync(
                    response,
                    request.UserId,
                    creatorName,
                    allUserIds,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending Firebase group chat created notification: {ex.Message}");
            }

            // Gửi tin nhắn đầu tiên đến group với thông báo group được tạo
            try
            {
                // Lấy thông tin đầy đủ của Actor (người tạo group) sử dụng Query
                var getUserQuery = new GetUserBasicInfoQuery { UserId = request.UserId };
                var actorInfo = await _mediator.Send(getUserQuery, cancellationToken);

                var eventChatModel = new EventChatModel
                {
                    Event = GroupMessageType.NOTIFY_GROUP_CHAT_CREATED.ToString(),
                    UserIds = new List<ulong>(), 
                    ActorId = request.UserId,
                    Users = new List<UserBasicInfoModel>(), 
                    Actor = actorInfo 
                };

                var firstMessageCommand = new SendMessageToChatRoomCommand
                {
                    ChatCode = chatInfo.Code,
                    MessageText = JsonConvert.SerializeObject(eventChatModel),
                    UserId = request.UserId,
                    Files = null,
                    ReplyToMessageCode = null,
                    TempId = null
                };

                await _mediator.Send(firstMessageCommand, cancellationToken);
                _logger.LogInformation($"Sent first message to group {chatInfo.Code} with NOTIFY_GROUP_CHAT_CREATED");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending first message to group {chatInfo.Code}: {ex.Message}");
            }

            return response;
        }
    }
} 