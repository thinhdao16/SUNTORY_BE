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
using Microsoft.Extensions.Options;
using CoreV2.Application.Helpers;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class CreateUserVsUserChatCommand : BaseFields, IRequest<CreateUserVsUserChatResponseModel?>
    {
        [Required]
        public ulong OtherUserId { get; set; }
    }

    public class CreateUserVsUserChatResponseModel
    {
        public ulong ChatInfoId { get; set; }
        public string ChatCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public List<ChatParticipantListModel> Participants { get; set; } = new List<ChatParticipantListModel>();
        public bool IsNewChat { get; set; }
    }

    public class CreateUserVsUserChatCommandHandler : BaseFields, IRequestHandler<CreateUserVsUserChatCommand, CreateUserVsUserChatResponseModel?>
    {
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IChatNotificationService _chatNotificationService;
        private readonly IRedisRoomChatService _redisRoomChatService;
        private readonly IChatSyncService _chatSyncService;
        private readonly ILogger<CreateUserVsUserChatCommandHandler> _logger;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public CreateUserVsUserChatCommandHandler(
            IChatInfoRepository chatInfoRepository,
            IChatParticipantRepository chatParticipantRepository,
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IChatNotificationService chatNotificationService,
            IRedisRoomChatService redisRoomChatService,
            IChatSyncService chatSyncService,
            ILogger<CreateUserVsUserChatCommandHandler> logger,
            IOptions<Config> config,
            UrlHelper urlHelper)
        {
            _chatInfoRepository = chatInfoRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _chatNotificationService = chatNotificationService;
            _redisRoomChatService = redisRoomChatService;
            _chatSyncService = chatSyncService;
            _logger = logger;
            _config = config.Value;
            _urlHelper = urlHelper;
        }

        public async Task<CreateUserVsUserChatResponseModel?> Handle(CreateUserVsUserChatCommand request, CancellationToken cancellationToken)
        {
            // Kiểm tra OtherUserId không được trùng với UserId hiện tại
            if (request.OtherUserId == request.UserId)
            {
                throw new Exception("Cannot create chat with yourself");
            }

            // Kiểm tra OtherUserId có tồn tại không
            var otherUser = await _userRepository.GetOne(u => u.Id == request.OtherUserId && u.DeleteDate == null, cancellationToken: cancellationToken);
            if (otherUser == null)
            {
                throw new Exception("Other user does not exist or has been deleted");
            }

            // Kiểm tra xem đã có chat room giữa 2 user này chưa
            var existingChatInfo = await _chatInfoRepository.GetOne(
                ci => ci.Type == (int)ChatInfoType.UserVsUser &&
                      ci.DeleteDate == null &&
                      ci.ChatParticipants.Any(cp => cp.UserId == request.UserId && cp.DeleteDate == null) &&
                      ci.ChatParticipants.Any(cp => cp.UserId == request.OtherUserId && cp.DeleteDate == null),
                includes: ci => ci.Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null)),
                cancellationToken: cancellationToken);

            if (existingChatInfo != null)
            {
                // Nếu đã có chat room, trả về thông tin hiện tại
                var existingParticipants = existingChatInfo.ChatParticipants.ToList();
                
                return new CreateUserVsUserChatResponseModel
                {
                    ChatInfoId = existingChatInfo.Id,
                    ChatCode = existingChatInfo.Code,
                    Title = existingChatInfo.Title,
                    Participants = _mapper.Map<List<ChatParticipantListModel>>(existingParticipants),
                    IsNewChat = false
                };
            }

            // Tạo ChatInfo mới cho UserVsUser chat
            var chatInfo = new ChatInfo
            {
                Code = Guid.NewGuid().ToString(),
                Title = $"",
                Type = (int)ChatInfoType.UserVsUser,
                Status = (int)NormalStatus.Active,
                CreateDate = DateTime.UtcNow,
                CreateUser = request.UserId,
                UpdateDate = DateTime.UtcNow,
                UpdateUser = request.UserId
            };

            // Lưu ChatInfo
            _chatInfoRepository.Add(chatInfo);

            // Tạo ChatParticipant cho user hiện tại
            var currentUserParticipant = new ChatParticipant
            {
                ChatInfo = chatInfo,
                UserId = request.UserId,
                Type = (int)ChatParticipantType.User,
                IsQuiet = 0,
                Role = (int)RoleChat.User,
                IsAdmin = 0,
                Status = (int)NormalStatus.Active,
                CreateDate = DateTime.UtcNow,
                CreateUser = request.UserId,
                UpdateDate = DateTime.UtcNow,
                UpdateUser = request.UserId
            };

            // Tạo ChatParticipant cho user khác
            var otherUserParticipant = new ChatParticipant
            {
                ChatInfo = chatInfo,
                UserId = request.OtherUserId,
                Type = (int)ChatParticipantType.User,
                IsQuiet = 0,
                Role = (int)RoleChat.User,
                IsAdmin = 0,
                Status = (int)NormalStatus.Active,
                CreateDate = DateTime.UtcNow,
                CreateUser = request.UserId,
                UpdateDate = DateTime.UtcNow,
                UpdateUser = request.UserId
            };

            // Lưu ChatParticipant
            _chatParticipantRepository.Add(currentUserParticipant);
            _chatParticipantRepository.Add(otherUserParticipant);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Lấy thông tin user khác để format title và avatar
            var otherUserInfo = await _userRepository.GetById(request.OtherUserId, cancellationToken);
            var chatTitle = $"{otherUserInfo?.Firstname} {otherUserInfo?.Lastname}".Trim();
            var avatarRoomChat = !string.IsNullOrEmpty(otherUserInfo?.Avatar) 
                ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, otherUserInfo.Avatar) 
                : otherUserInfo?.Avatar;

            // Tạo response model
            var participants = new List<ChatParticipant> { currentUserParticipant, otherUserParticipant };
            var response = new CreateUserVsUserChatResponseModel
            {
                ChatInfoId = chatInfo.Id,
                ChatCode = chatInfo.Code,
                Title = chatTitle,
                Participants = _mapper.Map<List<ChatParticipantListModel>>(participants),
                IsNewChat = true
            };

            // Lưu thông tin room chat vào Redis cho cả 2 users với title khác nhau cho từng user
            try
            {
                // Lưu room chat vào Redis với title rỗng (sẽ được xử lý động)
                var baseRoomChatModel = new ChatHistoryModel
                {
                    Id = chatInfo.Id,
                    Code = chatInfo.Code,
                    Title = "", // Title rỗng trong Redis, sẽ được xử lý động
                    AvatarRoomChat = avatarRoomChat,
                    Type = chatInfo.Type,
                    Topic = chatInfo.Topic,
                    Status = chatInfo.Status,
                    CreateDate = chatInfo.CreateDate,
                    UpdateDate = chatInfo.UpdateDate,
                    UnreadCount = 0,
                    Gender = otherUserInfo?.Gender
                };

                // Lưu room chat vào Redis
                await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, baseRoomChatModel, cancellationToken);

                // Lấy thông tin user hiện tại để format title và avatar
                var currentUserInfo = await _userRepository.GetById(request.UserId, cancellationToken);
                var currentUserFullName = $"{currentUserInfo?.Firstname} {currentUserInfo?.Lastname}".Trim();
                var currentUserTitle = !string.IsNullOrEmpty(currentUserFullName) ? currentUserFullName : currentUserInfo?.UserName ?? "Unknown User";
                
                // Format AvatarRoomChat cho user hiện tại
                var currentUserAvatarRoomChat = !string.IsNullOrEmpty(currentUserInfo?.Avatar) 
                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, currentUserInfo.Avatar) 
                    : currentUserInfo?.Avatar;

                // Room chat cho user hiện tại (title = tên user khác)
                var currentUserRoomChat = new ChatHistoryModel
                {
                    Id = chatInfo.Id,
                    Code = chatInfo.Code,
                    Title = chatTitle, // Tên của user khác
                    AvatarRoomChat = avatarRoomChat, // Avatar của user khác
                    Type = chatInfo.Type,
                    Topic = chatInfo.Topic,
                    Status = chatInfo.Status,
                    CreateDate = chatInfo.CreateDate,
                    UpdateDate = chatInfo.UpdateDate,
                    UnreadCount = 0,
                    Gender = otherUserInfo?.Gender
                };

                // Room chat cho user khác (title = tên user hiện tại)
                var otherUserRoomChat = new ChatHistoryModel
                {
                    Id = chatInfo.Id,
                    Code = chatInfo.Code,
                    Title = currentUserTitle, // Tên của user hiện tại
                    AvatarRoomChat = currentUserAvatarRoomChat, // Avatar của user hiện tại
                    Type = chatInfo.Type,
                    Topic = chatInfo.Topic,
                    Status = chatInfo.Status,
                    CreateDate = chatInfo.CreateDate,
                    UpdateDate = chatInfo.UpdateDate,
                    UnreadCount = 0,
                    Gender = currentUserInfo?.Gender
                };

                // Thêm room chat cho user hiện tại
                try
                {
                    await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(request.UserId, cancellationToken);
                    _logger.LogInformation($"Synced user {request.UserId} room chats from database before adding new room");
                }
                catch (Exception syncEx)
                {
                    _logger.LogWarning(syncEx, $"Failed to sync user {request.UserId} room chats from database, continuing with current operation");
                }
                await _redisRoomChatService.AddRoomChatToUserAsync(request.UserId, currentUserRoomChat, cancellationToken);

                // Thêm room chat cho user khác
                try
                {
                    await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(request.OtherUserId, cancellationToken);
                    _logger.LogInformation($"Synced user {request.OtherUserId} room chats from database before adding new room");
                }
                catch (Exception syncEx)
                {
                    _logger.LogWarning(syncEx, $"Failed to sync user {request.OtherUserId} room chats from database, continuing with current operation");
                }
                await _redisRoomChatService.AddRoomChatToUserAsync(request.OtherUserId, otherUserRoomChat, cancellationToken);

                _logger.LogInformation($"Saved user vs user chat {chatInfo.Code} to Redis for 2 participants with different titles");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error saving user vs user chat to Redis: {ex.Message}");
            }

            try
            {
                await _chatNotificationService.NotifyUserVsUserChatCreatedAsync(
                    chatInfo.Id,
                    chatInfo.Code,
                    chatInfo.Title,
                    request.UserId,
                    request.OtherUserId,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending user vs user chat created notification: {ex.Message}");
            }

            return response;
        }
    }
} 