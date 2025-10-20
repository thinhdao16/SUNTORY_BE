using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Chat;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using CoreV2.Application.Features.ChatUser.Commands;
using Newtonsoft.Json;
using CoreV2.Application.Features.Account.Queries;

namespace CoreV2.Application.Features.Friendship.Commands
{
    public class AcceptFriendRequestResponseModel
    {
        public string Message { get; set; } = string.Empty;
        public ChatHistoryModel? RoomChat { get; set; }
        public bool IsNewRoomChat { get; set; }
    }

    public class AcceptFriendRequestCommand : BaseFields, IRequest<Response<AcceptFriendRequestResponseModel>>
    {
        [Required]
        public required ulong FriendRequestId { get; set; }

        public class AcceptFriendRequestCommandHandler : IRequestHandler<AcceptFriendRequestCommand, Response<AcceptFriendRequestResponseModel>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IUserRepository _userRepository;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IChatSyncService _chatSyncService;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
            private readonly INotificationCountService _notificationCountService;
            private readonly ILogger<AcceptFriendRequestCommandHandler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;
            private readonly IMediator _mediator;

            public AcceptFriendRequestCommandHandler(
                IFriendRequestRepository friendRequestRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IFriendshipRepository friendshipRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IUserRepository userRepository,
                IRedisRoomChatService redisRoomChatService,
                IChatSyncService chatSyncService,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                IChatFirebaseNotificationService chatFirebaseNotificationService,
                INotificationCountService notificationCountService,
                ILogger<AcceptFriendRequestCommandHandler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper,
                IMediator mediator)
            {
                _friendRequestRepository = friendRequestRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _friendshipRepository = friendshipRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _userRepository = userRepository;
                _redisRoomChatService = redisRoomChatService;
                _chatSyncService = chatSyncService;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _chatFirebaseNotificationService = chatFirebaseNotificationService;
                _notificationCountService = notificationCountService;
                _logger = logger;
                _config = config.Value;
                _urlHelper = urlHelper;
                _mediator = mediator;
            }

            public async Task<Response<AcceptFriendRequestResponseModel>> Handle(AcceptFriendRequestCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm friend request
                var friendRequest = await _friendRequestRepository.GetOne(fr => 
                    fr.Id == command.FriendRequestId &&
                    fr.ToUserId == command.UserId &&
                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                if (friendRequest == null)
                {
                    throw new BadHttpRequestException("Friend request not found or already processed");
                }

                // Kiểm tra xem đã là bạn bè chưa
                var existingFriendship = await _friendshipRepository.GetOne(f => 
                    (f.UserId == friendRequest.FromUserId && f.FriendId == friendRequest.ToUserId) ||
                    (f.UserId == friendRequest.ToUserId && f.FriendId == friendRequest.FromUserId));

                if (existingFriendship != null)
                {
                    if (existingFriendship.Status == (int)AppEnums.NormalStatus.Active)
                    {
                        throw new BadHttpRequestException("You are already friends with this user");
                    }
                    
                    // Nếu friendship có status Remove, chuyển về Active
                    if (existingFriendship.Status == (int)AppEnums.NormalStatus.Remove)
                    {
                        existingFriendship.Status = (int)AppEnums.NormalStatus.Active;
                        existingFriendship.UpdateDate = dateNow;
                        existingFriendship.UpdateUser = command.UserId;
                        _friendshipRepository.Update(existingFriendship);
                    }
                }
                else
                {
                    // Tạo friendship record mới
                    var friendship = new CoreV2.Domain.Entities.Friendship
                    {
                        UserId = friendRequest.FromUserId,
                        FriendId = friendRequest.ToUserId,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId
                    };

                    _friendshipRepository.Add(friendship);
                }

                // Cập nhật friend request
                friendRequest.InviteStatus = (int)AppEnums.InviteStatusType.ACCEPTED;
                friendRequest.Status = (int)AppEnums.NormalStatus.Remove;
                friendRequest.UpdateDate = dateNow;
                friendRequest.UpdateUser = command.UserId;

                _friendRequestRepository.Update(friendRequest);

                // Tạo friendship history cho người accept
                var acceptHistory = new FriendshipHistory
                {
                    UserId = command.UserId,
                    FriendId = friendRequest.FromUserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Accepted,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(acceptHistory);

                // Tạo friendship history cho người gửi request (để tracking đầy đủ)
                var senderHistory = new FriendshipHistory
                {
                    UserId = friendRequest.FromUserId,
                    FriendId = command.UserId,
                    Action = (int)AppEnums.FriendshipHistoryStatus.Accepted,
                    Status = (int)AppEnums.NormalStatus.Active,
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _friendshipHistoryRepository.Add(senderHistory);

                // Lấy thông tin 2 users
                var fromUser = await _userRepository.GetOne(u => u.Id == friendRequest.FromUserId, cancellationToken: cancellationToken);
                var toUser = await _userRepository.GetOne(u => u.Id == friendRequest.ToUserId, cancellationToken: cancellationToken);

                // Kiểm tra và tạo room chat nếu chưa có
                var existingChatInfo = await _chatInfoRepository.GetOne(
                    ci => ci.Type == (int)AppEnums.ChatInfoType.UserVsUser &&
                          ci.DeleteDate == null &&
                          ci.ChatParticipants.Any(cp => cp.UserId == friendRequest.FromUserId && cp.DeleteDate == null) &&
                          ci.ChatParticipants.Any(cp => cp.UserId == friendRequest.ToUserId && cp.DeleteDate == null),
                    includes: ci => ci.Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null)),
                    cancellationToken: cancellationToken);

                ChatInfo? chatInfo = null;
                bool isNewRoomChat = false;
                ChatHistoryModel? roomChatModel = null;

                if (existingChatInfo == null)
                {
                    isNewRoomChat = true;
                    // Tạo ChatInfo mới cho UserVsUser chat
                    var chatCode = Guid.NewGuid().ToString();
                    
                    chatInfo = new ChatInfo
                    {
                        Code = chatCode,
                        Title = $"",
                        Type = (int)AppEnums.ChatInfoType.UserVsUser,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                        UpdateDate = dateNow,
                        UpdateUser = command.UserId
                    };

                    _chatInfoRepository.Add(chatInfo);

                    // Tạo ChatParticipant cho người gửi request
                    var fromUserParticipant = new ChatParticipant
                    {
                        ChatInfo = chatInfo,
                        UserId = friendRequest.FromUserId,
                        Type = (int)AppEnums.ChatParticipantType.User,
                        IsQuiet = 0,
                        Role = (int)AppEnums.RoleChat.User,
                        IsAdmin = 0,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                        UpdateDate = dateNow,
                        UpdateUser = command.UserId
                    };

                    // Tạo ChatParticipant cho người accept request
                    var toUserParticipant = new ChatParticipant
                    {
                        ChatInfo = chatInfo,
                        UserId = friendRequest.ToUserId,
                        Type = (int)AppEnums.ChatParticipantType.User,
                        IsQuiet = 0,
                        Role = (int)AppEnums.RoleChat.User,
                        IsAdmin = 0,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                        UpdateDate = dateNow,
                        UpdateUser = command.UserId
                    };

                    _chatParticipantRepository.Add(fromUserParticipant);
                    _chatParticipantRepository.Add(toUserParticipant);
                }
                else
                {
                    chatInfo = existingChatInfo;
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi tin nhắn thông báo friend request được chấp nhận
                try
                {
                    var getToUserQuery = new GetUsersBasicInfoQuery { UserIds = new List<ulong> { friendRequest.ToUserId } };
                    var toUsers = await _mediator.Send(getToUserQuery, cancellationToken);

                    var getActorQuery = new GetUserBasicInfoQuery { UserId = command.UserId };
                    var actor = await _mediator.Send(getActorQuery, cancellationToken);

                    var eventChatModel = new EventChatModel
                    {
                        Event = AppEnums.GroupMessageType.NOTIFY_FRIENDLY_ACCEPTED.ToString(),
                        UserIds = new List<ulong> { friendRequest.ToUserId },
                        ActorId = command.UserId,
                        Actor = actor,
                        Users = toUsers
                    };
                    var friendlyAcceptedMessageCommand = new SendMessageToChatRoomCommand 
                    {
                        ChatCode = chatInfo.Code,
                        MessageText = JsonConvert.SerializeObject(eventChatModel),
                        UserId = command.UserId,
                        Files = null,
                        ReplyToMessageCode = null,
                        TempId = null
                    };
    
                    await _mediator.Send(friendlyAcceptedMessageCommand, cancellationToken);
                    _logger.LogInformation($"Sent friend accepted message to chat {chatInfo.Code} for user {command.UserId}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending friend accepted message to chat {chatInfo.Code}: {ex.Message}");
                }

                // Gửi Firebase notification cho user gửi friend request
                try
                {
                    var accepterName = $"{toUser?.Firstname} {toUser?.Lastname}".Trim();
                    if (string.IsNullOrEmpty(accepterName))
                    {
                        accepterName = toUser?.UserName ?? "Unknown User";
                    }

                    await _chatFirebaseNotificationService.SendFriendRequestAcceptedNotificationAsync(
                        friendRequest.FromUserId,
                        command.UserId,
                        accepterName,
                        chatInfo.Code,
                        cancellationToken);

                    _logger.LogInformation($"Sent Firebase friend request accepted notification from user {command.UserId} to user {friendRequest.FromUserId}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending Firebase friend request accepted notification from user {command.UserId} to user {friendRequest.FromUserId}");
                }

                // Tạo room chat model cho response với title là tên của user khác
                var otherUserFullName = $"{fromUser?.Firstname} {fromUser?.Lastname}".Trim();
                var chatTitle = !string.IsNullOrEmpty(otherUserFullName) ? otherUserFullName : fromUser?.UserName ?? "Unknown User";
                
                // Format AvatarRoomChat với đường dẫn đầy đủ
                var avatarRoomChat = !string.IsNullOrEmpty(fromUser?.Avatar) 
                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, fromUser.Avatar) 
                    : fromUser?.Avatar;
                
                roomChatModel = new ChatHistoryModel
                {
                    Id = chatInfo.Id,
                    Code = chatInfo.Code,
                    Title = chatTitle, // Sử dụng tên user thay vì title từ database
                    AvatarRoomChat = avatarRoomChat, // Lấy avatar của user khác với đường dẫn đầy đủ
                    Type = chatInfo.Type,
                    Topic = chatInfo.Topic,
                    Status = chatInfo.Status,
                    CreateDate = chatInfo.CreateDate,
                    UpdateDate = chatInfo.UpdateDate,
                    UnreadCount = 0,
                    Gender = fromUser?.Gender // Set Gender của đối phương
                };

                // Lưu room chat vào Redis nếu tạo mới
                if (isNewRoomChat)
                {
                    try
                    {
                        // Lưu room chat vào Redis với title rỗng (sẽ được xử lý động)
                        var baseRoomChatModel = new ChatHistoryModel
                        {
                            Id = chatInfo.Id,
                            Code = chatInfo.Code,
                            Title = "", // Title rỗng trong Redis, sẽ được xử lý động
                            AvatarRoomChat = avatarRoomChat, // Lấy avatar của user khác với đường dẫn đầy đủ
                            Type = chatInfo.Type,
                            Topic = chatInfo.Topic,
                            Status = chatInfo.Status,
                            CreateDate = chatInfo.CreateDate,
                            UpdateDate = chatInfo.UpdateDate,
                            UnreadCount = 0,
                            Gender = fromUser?.Gender // Set Gender của đối phương
                        };

                        await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, baseRoomChatModel, cancellationToken);

                        // Thêm room chat vào danh sách của cả 2 users với title riêng cho từng user
                        
                        // Room chat cho user hiện tại (title = tên user khác)
                        var currentUserRoomChat = new ChatHistoryModel
                        {
                            Id = chatInfo.Id,
                            Code = chatInfo.Code,
                            Title = chatTitle, // Tên của user khác
                            AvatarRoomChat = avatarRoomChat, // Lấy avatar của user khác với đường dẫn đầy đủ
                            Type = chatInfo.Type,
                            Topic = chatInfo.Topic,
                            Status = chatInfo.Status,
                            CreateDate = chatInfo.CreateDate,
                            UpdateDate = chatInfo.UpdateDate,
                            UnreadCount = 0,
                            Gender = fromUser?.Gender // Set Gender của đối phương
                        };

                        // Room chat cho user khác (title = tên user hiện tại)
                        var currentUserFullName = $"{toUser?.Firstname} {toUser?.Lastname}".Trim();
                        var otherUserRoomChatTitle = !string.IsNullOrEmpty(currentUserFullName) ? currentUserFullName : toUser?.UserName ?? "Unknown User";
                        
                        // Format AvatarRoomChat cho user hiện tại
                        var currentUserAvatarRoomChat = !string.IsNullOrEmpty(toUser?.Avatar) 
                            ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, toUser.Avatar) 
                            : toUser?.Avatar;
                        
                        var otherUserRoomChat = new ChatHistoryModel
                        {
                            Id = chatInfo.Id,
                            Code = chatInfo.Code,
                            Title = otherUserRoomChatTitle, // Tên của user hiện tại
                            AvatarRoomChat = currentUserAvatarRoomChat, // Lấy avatar của user hiện tại với đường dẫn đầy đủ
                            Type = chatInfo.Type,
                            Topic = chatInfo.Topic,
                            Status = chatInfo.Status,
                            CreateDate = chatInfo.CreateDate,
                            UpdateDate = chatInfo.UpdateDate,
                            UnreadCount = 0,
                            Gender = toUser?.Gender // Set Gender của user hiện tại
                        };

                        // Thêm room chat cho user hiện tại
                        try
                        {
                            await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(command.UserId, cancellationToken);
                            _logger.LogInformation($"Synced user {command.UserId} room chats from database before adding new room");
                        }
                        catch (Exception syncEx)
                        {
                            _logger.LogWarning(syncEx, $"Failed to sync user {command.UserId} room chats from database, continuing with current operation");
                        }
                        await _redisRoomChatService.AddRoomChatToUserAsync(command.UserId, currentUserRoomChat, cancellationToken);

                        // Thêm room chat cho user khác
                        try
                        {
                            await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(friendRequest.FromUserId, cancellationToken);
                            _logger.LogInformation($"Synced user {friendRequest.FromUserId} room chats from database before adding new room");
                        }
                        catch (Exception syncEx)
                        {
                            _logger.LogWarning(syncEx, $"Failed to sync user {friendRequest.FromUserId} room chats from database, continuing with current operation");
                        }
                        await _redisRoomChatService.AddRoomChatToUserAsync(friendRequest.FromUserId, otherUserRoomChat, cancellationToken);

                        _logger.LogInformation($"Saved user vs user chat {chatInfo.Code} to Redis for 2 participants with different titles");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error saving user vs user chat to Redis: {ex.Message}");
                    }
                }

                // Gửi notification cho cả 2 users
                var friendshipNotification = new
                {
                    Type = "FriendRequestAccepted",
                    Message = "Your friend request has been accepted",
                    ChatCode = chatInfo.Code,
                    ChatTitle = chatTitle,
                    FriendInfo = new
                    {
                        FromUserId = friendRequest.FromUserId,
                        FromUserName = fromUser?.FullName ?? fromUser?.UserName,
                        ToUserId = friendRequest.ToUserId,
                        ToUserName = toUser?.FullName ?? toUser?.UserName
                    },
                    Timestamp = dateNow
                };

                // Gửi notification cho người gửi request (FromUserId)
                try
                {
                    await _chatNotificationService.NotifyFriendRequestAcceptedAsync(
                        friendRequest.FromUserId,
                        friendRequest.ToUserId,
                        toUser?.FullName ?? toUser?.UserName ?? "",
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending friend request accepted notification: {ex.Message}");
                }

                // Gửi notification cho người accept request
                await _chatNotificationService.SendNotificationToUserAsync(
                    friendRequest.ToUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestAccepted",
                        friendshipNotification.Type,
                        Message = $"You have become friends with {fromUser?.FullName ?? fromUser?.UserName}",
                        friendshipNotification.ChatCode,
                        friendshipNotification.ChatTitle,
                        FriendInfo = new
                        {
                            UserId = friendRequest.FromUserId,
                            UserName = fromUser?.FullName ?? fromUser?.UserName
                        },
                        friendshipNotification.Timestamp
                    }, 
                    cancellationToken);

                // Gửi notification cho người accept request
                await _chatNotificationService.SendNotificationToUserAsync(
                    friendRequest.FromUserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestAccepted",
                        Message = $"You have become friends with {toUser?.FullName ?? toUser?.UserName}",
                        ChatCode = chatInfo.Code,
                        ChatTitle = chatTitle,
                        FriendInfo = new
                        {
                            UserId = friendRequest.ToUserId,
                            UserName = toUser?.FullName ?? toUser?.UserName
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification counts cho cả 2 users
                try
                {
                    await _notificationCountService.SendNotificationCountsToUsersAsync(
                        new[] { friendRequest.FromUserId, friendRequest.ToUserId }, 
                        cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to users {friendRequest.FromUserId} and {friendRequest.ToUserId} after accepting friend request");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending notification counts after accepting friend request from {friendRequest.FromUserId} to {friendRequest.ToUserId}");
                }

                var responseModel = new AcceptFriendRequestResponseModel
                {
                    Message = "Friend request accepted successfully",
                    RoomChat = roomChatModel,
                    IsNewRoomChat = isNewRoomChat
                };

                return new Response<AcceptFriendRequestResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Friend request accepted successfully",
                    Data = responseModel
                };
            }
        }
    }
} 