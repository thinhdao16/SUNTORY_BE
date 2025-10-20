using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using CoreV2.Application.Features.ChatUser.Commands;

namespace CoreV2.Application.Features.Friendship.Commands
{
    public class SendFriendRequestByCodeResponseModel
    {
        public string Message { get; set; } = string.Empty;
        public ChatHistoryModel? RoomChat { get; set; }
        public bool IsNewRoomChat { get; set; }
    }

    public class SendFriendRequestByCodeCommand : BaseFields, IRequest<Response<SendFriendRequestByCodeResponseModel>>
    {
        [Required]
        public required string ToUserCode { get; set; }
        
        public string? InviteMessage { get; set; }

        public class SendFriendRequestByCodeCommandHandler : IRequestHandler<SendFriendRequestByCodeCommand, Response<SendFriendRequestByCodeResponseModel>>
        {
            private readonly IFriendRequestRepository _friendRequestRepository;
            private readonly IFriendshipHistoryRepository _friendshipHistoryRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IUserRepository _userRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IChatSyncService _chatSyncService;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
            private readonly INotificationCountService _notificationCountService;
            private readonly ILogger<SendFriendRequestByCodeCommandHandler> _logger;
            private readonly Config _config;
            private readonly UrlHelper _urlHelper;
            private readonly IMediator _mediator;
            public SendFriendRequestByCodeCommandHandler(
                IFriendRequestRepository friendRequestRepository,
                IFriendshipHistoryRepository friendshipHistoryRepository,
                IFriendshipRepository friendshipRepository,
                IUserRepository userRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IRedisRoomChatService redisRoomChatService,
                IChatSyncService chatSyncService,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                IChatFirebaseNotificationService chatFirebaseNotificationService,
                INotificationCountService notificationCountService,
                ILogger<SendFriendRequestByCodeCommandHandler> logger,
                IOptions<Config> config,
                UrlHelper urlHelper,
                IMediator mediator)
            {
                _friendRequestRepository = friendRequestRepository;
                _friendshipHistoryRepository = friendshipHistoryRepository;
                _friendshipRepository = friendshipRepository;
                _userRepository = userRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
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

            public async Task<Response<SendFriendRequestByCodeResponseModel>> Handle(SendFriendRequestByCodeCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Kiểm tra user đích có tồn tại không bằng Code
                var toUser = await _userRepository.GetOne(u => u.Code == command.ToUserCode && u.Status == (int)AppEnums.UserStatus.Active);
                if (toUser == null)
                {
                    throw new BadHttpRequestException("User with this code not found or inactive");
                }

                if (command.UserId == toUser.Id)
                {
                    throw new BadHttpRequestException("Cannot add yourself as friend");
                }

                // Kiểm tra đã là bạn bè chưa
                var existingFriendship = await _friendshipRepository.GetOne(f => 
                    ((f.UserId == command.UserId && f.FriendId == toUser.Id) ||
                     (f.UserId == toUser.Id && f.FriendId == command.UserId)) &&
                    f.Status == (int)AppEnums.NormalStatus.Active);

                if (existingFriendship != null)
                {
                    // Nếu đã là bạn bè, tìm và trả về room chat hiện có
                    var existingFriendshipChatInfo = await _chatInfoRepository.GetOne(
                        ci => ci.Type == (int)AppEnums.ChatInfoType.UserVsUser &&
                              ci.DeleteDate == null &&
                              ci.ChatParticipants.Any(cp => cp.UserId == command.UserId && cp.DeleteDate == null) &&
                              ci.ChatParticipants.Any(cp => cp.UserId == toUser.Id && cp.DeleteDate == null),
                        includes: ci => ci.Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null)),
                        cancellationToken: cancellationToken);

                    if (existingFriendshipChatInfo != null)
                    {
                        // Tạo room chat model cho response với title là tên của user khác
                        var existingOtherUserFullName = $"{toUser.Firstname} {toUser.Lastname}".Trim();
                        var existingChatTitle = !string.IsNullOrEmpty(existingOtherUserFullName) ? existingOtherUserFullName : toUser.UserName ?? "Unknown User";
                        
                        // Format AvatarRoomChat với đường dẫn đầy đủ
                        var existingAvatarRoomChat = !string.IsNullOrEmpty(toUser.Avatar) 
                            ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, toUser.Avatar) 
                            : toUser.Avatar;
                        
                        var existingRoomChatModel = new ChatHistoryModel
                        {
                            Id = existingFriendshipChatInfo.Id,
                            Code = existingFriendshipChatInfo.Code,
                            Title = existingChatTitle,
                            AvatarRoomChat = existingAvatarRoomChat,
                            Type = existingFriendshipChatInfo.Type,
                            Topic = existingFriendshipChatInfo.Topic,
                            Status = existingFriendshipChatInfo.Status,
                            CreateDate = existingFriendshipChatInfo.CreateDate,
                            UpdateDate = existingFriendshipChatInfo.UpdateDate,
                            UnreadCount = 0,
                            Gender = toUser?.Gender // Set Gender của đối phương
                        };

                        var existingResponseModel = new SendFriendRequestByCodeResponseModel
                        {
                            Message = $"You are already friends with user: {command.ToUserCode}",
                            RoomChat = existingRoomChatModel,
                            IsNewRoomChat = false
                        };

                        return new Response<SendFriendRequestByCodeResponseModel>(AppEnums.ResponseResult.SUCCESS)
                        {
                            Message = "Friendship already exists",
                            Data = existingResponseModel
                        };
                    }
                    else
                    {
                        // Nếu không tìm thấy room chat, vẫn trả về lỗi
                        throw new BadHttpRequestException("You are already friends with this user but chat room not found");
                    }
                }

                // Kiểm tra đã có friend request pending chưa (cả 2 chiều)
                var existingFriendRequest = await _friendRequestRepository.GetOne(fr => 
                    ((fr.FromUserId == command.UserId && fr.ToUserId == toUser.Id) ||
                     (fr.FromUserId == toUser.Id && fr.ToUserId == command.UserId)) &&
                    fr.InviteStatus == (int)AppEnums.InviteStatusType.PENDING &&
                    fr.Status == (int)AppEnums.NormalStatus.Active);

                bool hasExistingRequest = existingFriendRequest != null;
                if (hasExistingRequest)
                {
                    _logger.LogInformation($"Existing friend request detected: FromUserId={command.UserId}, ToUserId={toUser.Id}, ExistingRequestId={existingFriendRequest.Id}");
                }

                // Xóa các FriendRequest đã tồn tại giữa 2 users (nếu có) với status khác PENDING
                var existingOldFriendRequests = await _friendRequestRepository.Get(fr =>
                    ((fr.FromUserId == command.UserId && fr.ToUserId == toUser.Id) ||
                     (fr.FromUserId == toUser.Id && fr.ToUserId == command.UserId)) &&
                    fr.Status == (int)AppEnums.NormalStatus.Active &&
                    fr.InviteStatus != (int)AppEnums.InviteStatusType.PENDING).ToListAsync(cancellationToken);

                foreach (var oldFriendRequest in existingOldFriendRequests)
                {
                    oldFriendRequest.Status = (int)AppEnums.NormalStatus.Remove;
                    oldFriendRequest.UpdateDate = dateNow;
                    oldFriendRequest.UpdateUser = command.UserId;
                    _friendRequestRepository.Update(oldFriendRequest);
                }

                // // Tạo friendship trực tiếp (không cần friend request)
                // var friendship = new CoreV2.Domain.Entities.Friendship
                // {
                //     UserId = command.UserId,
                //     FriendId = toUser.Id,
                //     Status = (int)AppEnums.NormalStatus.Active,
                //     CreateDate = dateNow,
                //     CreateUser = command.UserId
                // };

                // _friendshipRepository.Add(friendship);

                // // Tạo friendship history
                // var friendshipHistory = new FriendshipHistory
                // {
                //     UserId = command.UserId,
                //     FriendId = toUser.Id,
                //     Action = (int)AppEnums.FriendshipHistoryStatus.Accepted,
                //     Status = (int)AppEnums.NormalStatus.Active,
                //     CreateDate = dateNow,
                //     CreateUser = command.UserId
                // };

                //_friendshipHistoryRepository.Add(friendshipHistory);

                // Lấy thông tin user hiện tại (người gửi request) - cần thiết cho cả 2 trường hợp
                var fromUser = await _userRepository.GetOne(u => u.Id == command.UserId);

                // Lưu friend request để sử dụng cho Firebase notification
                FriendRequest? createdFriendRequest = null;

                // Chỉ tạo FriendRequest và FriendshipHistory khi không có request nào giữa 2 user
                if (!hasExistingRequest)
                {
                    // Tạo friend request
                    createdFriendRequest = new FriendRequest
                    {
                        Code = Guid.NewGuid().ToString(),
                        FromUserId = command.UserId,
                        ToUserId = toUser.Id,
                        InviteStatus = (int)AppEnums.InviteStatusType.PENDING,
                        InviteMessage = command.InviteMessage,
                        InviteType = (int)AppEnums.InviteType.Normal,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                        FromUser = fromUser,
                        ToUser = toUser
                    };

                    _friendRequestRepository.Add(createdFriendRequest);
                    _logger.LogInformation($"Created new friend request: Id={createdFriendRequest.Id}, Code={createdFriendRequest.Code}, FromUserId={createdFriendRequest.FromUserId}, ToUserId={createdFriendRequest.ToUserId}");

                    // Tạo friendship history
                    var friendshipHistory = new FriendshipHistory
                    {
                        UserId = command.UserId,
                        FriendId = toUser.Id,
                        Action = (int)AppEnums.FriendshipHistoryStatus.SentRequest,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId
                    };

                    _friendshipHistoryRepository.Add(friendshipHistory);
                }
                else
                {
                    _logger.LogInformation($"Skipping FriendRequest and FriendshipHistory creation as request already exists between users {command.UserId} and {toUser.Id}");
                }


                // Kiểm tra và tạo room chat nếu chưa có
                var existingChatInfo = await _chatInfoRepository.GetOne(
                    ci => ci.Type == (int)AppEnums.ChatInfoType.UserVsUser &&
                          ci.DeleteDate == null &&
                          ci.ChatParticipants.Any(cp => cp.UserId == command.UserId && cp.DeleteDate == null) &&
                          ci.ChatParticipants.Any(cp => cp.UserId == toUser.Id && cp.DeleteDate == null),
                    includes: ci => ci.Include(c => c.ChatParticipants.Where(cp => cp.DeleteDate == null)),
                    cancellationToken: cancellationToken);

                ChatInfo? chatInfo = null;
                bool isNewRoomChat = false;
                ChatHistoryModel? roomChatModel = null;

                if (existingChatInfo == null)
                {
                    isNewRoomChat = true;
                    // Tạo ChatInfo mới cho UserVsUser chat
                    chatInfo = new ChatInfo
                    {
                        Code = Guid.NewGuid().ToString(),
                        Title = $"",
                        Type = (int)AppEnums.ChatInfoType.UserVsUser,
                        Status = (int)AppEnums.NormalStatus.Active,
                        CreateDate = dateNow,
                        CreateUser = command.UserId,
                        UpdateDate = dateNow,
                        UpdateUser = command.UserId
                    };

                    _chatInfoRepository.Add(chatInfo);

                    // Tạo ChatParticipant cho user hiện tại
                    var currentUserParticipant = new ChatParticipant
                    {
                        ChatInfo = chatInfo,
                        UserId = command.UserId,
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

                    // Tạo ChatParticipant cho user khác
                    var otherUserParticipant = new ChatParticipant
                    {
                        ChatInfo = chatInfo,
                        UserId = toUser.Id,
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

                    _chatParticipantRepository.Add(currentUserParticipant);
                    _chatParticipantRepository.Add(otherUserParticipant);
                }
                else
                {
                    chatInfo = existingChatInfo;
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Gửi tin nhắn đầu tiên đến group với thông báo group được tạo
                // try
                // {
                //     var firstMessageCommand = new SendMessageToChatRoomCommand 
                //     {
                //         ChatCode = chatInfo.Code,
                //         MessageText = AppEnums.GroupMessageType.NOTIFY_CHAT_ANONYMOUS.ToString(),
                //         UserId = command.UserId,
                //         Files = null,
                //         ReplyToMessageCode = null,
                //         TempId = null
                //     };
    
                //     await _mediator.Send(firstMessageCommand, cancellationToken);
                //     _logger.LogInformation($"Sent first message to group {chatInfo.Code} with NOTIFY_CHAT_ANONYMOUS");
                // }
                // catch (Exception ex)
                // {
                //     _logger.LogError(ex, $"Error sending first message to group {chatInfo.Code}: {ex.Message}");
                // }

                // Gửi Firebase notification cho user nhận friend request (chỉ khi tạo mới request)
                if (!hasExistingRequest && createdFriendRequest != null)
                {
                    try
                    {
                        var fromUserName = $"{fromUser?.Firstname} {fromUser?.Lastname}".Trim();
                        if (string.IsNullOrEmpty(fromUserName))
                        {
                            fromUserName = fromUser?.UserName ?? "Unknown User";
                        }

                        await _chatFirebaseNotificationService.SendFriendRequestNotificationAsync(
                            command.UserId,
                            fromUserName,
                            toUser.Id,
                            command.InviteMessage,
                            createdFriendRequest.Code,
                            cancellationToken);

                        _logger.LogInformation($"Sent Firebase friend request notification from user {command.UserId} to user {toUser.Id}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error sending Firebase friend request notification from user {command.UserId} to user {toUser.Id}");
                    }
                }

                // Tạo room chat model cho response với title là tên của user khác
                var otherUserFullName = $"{toUser.Firstname} {toUser.Lastname}".Trim();
                var chatTitle = !string.IsNullOrEmpty(otherUserFullName) ? otherUserFullName : toUser.UserName ?? "Unknown User";
                
                // Format AvatarRoomChat với đường dẫn đầy đủ
                var avatarRoomChat = !string.IsNullOrEmpty(toUser.Avatar) 
                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, toUser.Avatar) 
                    : toUser.Avatar;
                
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
                    Gender = toUser?.Gender // Set Gender của đối phương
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
                            Gender = toUser?.Gender // Set Gender của đối phương
                        };

                        await _redisRoomChatService.SaveRoomChatAsync(chatInfo.Code, baseRoomChatModel, cancellationToken);

                        // Thêm room chat vào danh sách của cả 2 users với title riêng cho từng user
                        var currentUser = await _userRepository.GetOne(u => u.Id == command.UserId);
                        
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
                            Gender = toUser?.Gender // Set Gender của đối phương
                        };

                        // Room chat cho user khác (title = tên user hiện tại)
                        var currentUserFullName = $"{currentUser?.Firstname} {currentUser?.Lastname}".Trim();
                        var otherUserRoomChatTitle = !string.IsNullOrEmpty(currentUserFullName) ? currentUserFullName : currentUser?.UserName ?? "Unknown User";
                        
                        // Format AvatarRoomChat cho user hiện tại
                        var currentUserAvatarRoomChat = !string.IsNullOrEmpty(currentUser?.Avatar) 
                            ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, currentUser.Avatar) 
                            : currentUser?.Avatar;
                        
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
                            Gender = currentUser?.Gender // Set Gender của user hiện tại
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
                            await _chatSyncService.SyncUserRoomChatsFromDatabaseAsync(toUser.Id, cancellationToken);
                            _logger.LogInformation($"Synced user {toUser.Id} room chats from database before adding new room");
                        }
                        catch (Exception syncEx)
                        {
                            _logger.LogWarning(syncEx, $"Failed to sync user {toUser.Id} room chats from database, continuing with current operation");
                        }
                        await _redisRoomChatService.AddRoomChatToUserAsync(toUser.Id, otherUserRoomChat, cancellationToken);

                        _logger.LogInformation($"Saved user vs user chat {chatInfo.Code} to Redis for 2 participants with different titles");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error saving user vs user chat to Redis: {ex.Message}");
                    }
                }

                // Gửi notification cho người gửi request
                await _chatNotificationService.SendNotificationToUserAsync(
                    command.UserId, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestSentByCode",
                        Message = $"You have sent a friend request to user with code: {command.ToUserCode}",
                        FriendInfo = new
                        {
                            UserId = toUser.Id,
                            UserCode = toUser.Code,
                            UserName = toUser.FullName ?? toUser.UserName
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification cho người nhận request
                await _chatNotificationService.SendNotificationToUserAsync(
                    toUser.Id, 
                    "FriendRequestEvent", 
                    new
                    {
                        Event = "FriendRequestSentByCode",
                        Message = $"You have received a friend request from user with code: {command.ToUserCode}",
                        FriendInfo = new
                        {
                            UserId = command.UserId,
                            UserCode = command.ToUserCode,
                            UserName = fromUser?.FullName ?? fromUser?.UserName
                        },
                        Timestamp = dateNow
                    }, 
                    cancellationToken);

                // Gửi notification counts cho cả 2 users
                try
                {
                    await _notificationCountService.SendNotificationCountsToUsersAsync(
                        new[] { command.UserId, toUser.Id }, 
                        cancellationToken);
                    
                    _logger.LogInformation($"Sent notification counts to users {command.UserId} and {toUser.Id} after friend request by code");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error sending notification counts after friend request by code from {command.UserId} to {toUser.Id}");
                }

                var responseModel = new SendFriendRequestByCodeResponseModel
                {
                    Message = $"Successfully added user with code: {command.ToUserCode} as friend",
                    RoomChat = roomChatModel,
                    IsNewRoomChat = isNewRoomChat
                };

                return new Response<SendFriendRequestByCodeResponseModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Message = "Friend added successfully",
                    Data = responseModel
                };
            }
        }
    }
} 