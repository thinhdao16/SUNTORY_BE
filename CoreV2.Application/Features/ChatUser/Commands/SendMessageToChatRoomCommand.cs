using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Constants;
using CoreV2.Application.Helpers;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CoreV2.Domain.Constants;
using static CoreV2.Domain.Constants.AppEnums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreV2.Application.Features.ChatUser.Commands;

namespace CoreV2.Application.Features.ChatUser.Commands
{
    public class SendMessageToChatRoomCommand : BaseFields, IRequest<ChatMessageListModel?>
    {
        public string ChatCode { get; set; } = "";
        
        public string MessageText { get; set; } = "";
        
        public List<MediaCreateChatModel>? Files { get; set; }

        public string? ReplyToMessageCode { get; set; }
        public string? TempId { get; set; }

        public class SendMessageToChatRoomCommandHandler : BaseFields, IRequestHandler<SendMessageToChatRoomCommand, ChatMessageListModel?>
        {
            private readonly IChatMessageRepository _chatMessageRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IChatParticipantRepository _chatParticipantRepository;
            private readonly IChatAttachmentRepository _chatAttachmentRepository;
            private readonly IFriendshipRepository _friendshipRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IChatNotificationService _chatNotificationService;
            private readonly ILogger<SendMessageToChatRoomCommandHandler> _logger;
            private readonly Config _config;
            private readonly IChatMessageQueueService _queueService;
            private readonly IRedisChatService _redisChatService;
            private readonly IRedisRoomChatService _redisRoomChatService;
            private readonly IUserActiveRoomService _userActiveRoomService;
            private readonly IActiveRoomSignalRService _activeRoomSignalRService;
            private readonly IMediator _mediator;
            private readonly IChatFirebaseNotificationService _chatFirebaseNotificationService;
            private readonly UrlHelper _urlHelper;

            public SendMessageToChatRoomCommandHandler(
                IChatMessageRepository chatMessageRepository,
                IChatInfoRepository chatInfoRepository,
                IChatParticipantRepository chatParticipantRepository,
                IChatAttachmentRepository chatAttachmentRepository,
                IFriendshipRepository friendshipRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IChatNotificationService chatNotificationService,
                ILogger<SendMessageToChatRoomCommandHandler> logger,
                IOptions<Config> config,
                IChatMessageQueueService queueService,
                IRedisChatService redisChatService,
                IRedisRoomChatService redisRoomChatService,
                IUserActiveRoomService userActiveRoomService,
                IActiveRoomSignalRService activeRoomSignalRService,
                IMediator mediator,
                IChatFirebaseNotificationService chatFirebaseNotificationService,
                UrlHelper urlHelper)
            {
                _chatMessageRepository = chatMessageRepository;
                _chatInfoRepository = chatInfoRepository;
                _chatParticipantRepository = chatParticipantRepository;
                _chatAttachmentRepository = chatAttachmentRepository;
                _friendshipRepository = friendshipRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _chatNotificationService = chatNotificationService;
                _logger = logger;
                _config = config.Value;
                _queueService = queueService;
                _redisChatService = redisChatService;
                _redisRoomChatService = redisRoomChatService;
                _userActiveRoomService = userActiveRoomService;
                _activeRoomSignalRService = activeRoomSignalRService;
                _mediator = mediator;
                _chatFirebaseNotificationService = chatFirebaseNotificationService;
                _urlHelper = urlHelper;
            }

            public async Task<ChatMessageListModel?> Handle(SendMessageToChatRoomCommand request, CancellationToken cancellationToken)
            {
                // 1. Kiểm tra ChatInfo có tồn tại không
                var chatInfo = await _chatInfoRepository.GetOne(c => 
                    c.Code == request.ChatCode && 
                    c.DeleteDate == null,
                    cancellationToken: cancellationToken);

                if (chatInfo == null)
                {
                    throw new Exception("Chat room not found");
                }

                // 2. Lấy tất cả participants và kiểm tra user có phải là thành viên của group chat không
                var allParticipants = await _chatParticipantRepository.Get(p => 
                    p.ChatInfoId == chatInfo.Id && 
                    p.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    p.DeleteDate == null)
                    .Include(p => p.User)
                    .ToListAsync(cancellationToken);

                var participant = allParticipants.FirstOrDefault(p => p.UserId == request.UserId);
                if (participant == null)
                {
                    throw new Exception("You are not a member of this chat room");
                }

                // 2.1. Kiểm tra logic cho UserVsUser chat room
                if (chatInfo.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                {
                    var otherUser = allParticipants.FirstOrDefault(p => p.UserId != request.UserId);
                    if (otherUser != null)
                    {
                        // Kiểm tra xem 2 user có phải là bạn bè không
                        var friendship = await _friendshipRepository.GetOne(f => 
                            ((f.UserId == request.UserId && f.FriendId == otherUser.UserId) ||
                             (f.UserId == otherUser.UserId && f.FriendId == request.UserId)) &&
                            f.Status == (int)AppEnums.NormalStatus.Active,
                            cancellationToken: cancellationToken);

                        if (friendship == null)
                        {
                            // Nếu không phải bạn bè, kiểm tra số lượng tin nhắn đã gửi (giới hạn 3 tin nhắn)
                            // Ưu tiên lấy từ Redis trước, nếu không có thì truy vấn từ database
                            var userMessageCount = await _redisChatService.GetUserMessageCountAsync(
                                request.ChatCode, request.UserId, cancellationToken);

                            // Nếu Redis không có dữ liệu, count = 0, hoặc có lỗi, truy vấn từ database
                            if (userMessageCount <= 0)
                            {
                                try
                                {
                                    // Truy vấn count từ database
                                    var dbMessageCount = await _chatMessageRepository.Get(
                                        filter: m => m.ChatInfo.Code == request.ChatCode && 
                                                    m.UserId == request.UserId && 
                                                    m.DeleteDate == null)
                                        .CountAsync(cancellationToken);
                                    
                                    userMessageCount = dbMessageCount;
                                    
                                    _logger.LogInformation($"Retrieved message count from database for user {request.UserId} in chat {request.ChatCode}: {userMessageCount}");
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, $"Error retrieving message count from database for user {request.UserId} in chat {request.ChatCode}");
                                    // Nếu không thể truy vấn từ DB, giả sử count = 0 để cho phép gửi tin nhắn
                                    userMessageCount = 0;
                                }
                            }

                            if (userMessageCount >= 3)
                            {
                                throw new Exception("You have reached the maximum number of messages (3) for non-friends. Please add this user as a friend to continue chatting.");
                            }

                            _logger.LogInformation($"User {request.UserId} has sent {userMessageCount} messages in UserVsUser chat {request.ChatCode} with non-friend user {otherUser.UserId}");
                        }
                        else
                        {
                            _logger.LogInformation($"User {request.UserId} and {otherUser.UserId} are friends, no message limit applied");
                        }
                    }
                }

                // 3. Truy vấn ReplyToMessageCode nếu có ReplyToMessageId
                ulong? replyToMessageId = null;
                ChatMessageListModel? replyToMessage = null;
                if (!string.IsNullOrEmpty(request.ReplyToMessageCode))
                {
                    var replyMessage = await _chatMessageRepository.GetOne(m => 
                        m.Code == request.ReplyToMessageCode && 
                        m.ChatInfoId == chatInfo.Id && 
                        m.DeleteDate == null,
                        cancellationToken: cancellationToken);
                    
                    if (replyMessage != null)
                    {
                        replyToMessageId = replyMessage.Id;
                        
                        // Truy vấn Redis để lấy thông tin ReplyToMessage
                        replyToMessage = await _redisChatService.GetMessageAsync(
                            request.ChatCode, 
                            replyMessage.Id.ToString(), 
                            request.ReplyToMessageCode, 
                            cancellationToken);
                        
                        // Nếu không tìm thấy trong Redis, tạo model từ database
                        if (replyToMessage == null)
                        {
                            replyToMessage = new ChatMessageListModel
                            {
                                Id = replyMessage.Id,
                                Code = replyMessage.Code,
                                UserId = replyMessage.UserId,
                                BotInfoId = replyMessage.BotInfoId,
                                MessageText = replyMessage.MessageText,
                                MessageType = replyMessage.MessageType,
                                SenderType = replyMessage.SenderType,
                                HasAttachment = replyMessage.HasAttachment,
                                IsRead = replyMessage.IsRead,
                                IsRevoked = replyMessage.IsRevoked,
                                IsEdited = replyMessage.IsEdited,
                                ReplyToMessageId = replyMessage.ReplyToMessageId,
                                ReplyToMessageCode = replyMessage.ReplyToMessage?.Code,
                                Status = replyMessage.Status,
                                ChatInfoId = replyMessage.ChatInfoId,
                                CreateDate = replyMessage.CreateDate,
                                TempId = null
                            };
                            
                            // Thêm thông tin User nếu có
                            if (replyMessage.User != null)
                            {
                                replyToMessage.UserName = $"{replyMessage.User.Firstname} {replyMessage.User.Lastname}".Trim();
                                replyToMessage.UserAvatar = !string.IsNullOrEmpty(replyMessage.User.Avatar) 
                                    ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, replyMessage.User.Avatar)
                                    : null;
                            }
                            
                            // Thêm ChatAttachments nếu có
                            if (replyMessage.ChatAttachments != null && replyMessage.ChatAttachments.Count > 0)
                            {
                                replyToMessage.ChatAttachments = new List<ChatAttachmentModel>();
                                foreach (var attachment in replyMessage.ChatAttachments.Where(ca => ca.DeleteDate == null))
                                {
                                    var attachmentModel = new ChatAttachmentModel
                                    {
                                        Id = attachment.Id,
                                        ChatMessageId = attachment.ChatMessageId,
                                        FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, attachment.FileName),
                                        FileName = attachment.FileName,
                                        FileType = attachment.FileType,
                                        FileSize = attachment.FileSize,
                                        CreateDate = attachment.CreateDate
                                    };
                                    replyToMessage.ChatAttachments.Add(attachmentModel);
                                }
                            }
                        }
                    }
                    else
                    {
                        throw new Exception($"Reply message {request.ReplyToMessageCode} not found or not in this chat room");
                    }
                }

                // 4. Tạo message model để lưu vào Redis và queue
                var messageId = Guid.NewGuid().ToString();
                var messageModel = new ChatMessageListModel
                {
                    Code = messageId,
                    UserId = request.UserId,
                    MessageText = request.MessageText,
                    MessageType = request.Files != null && request.Files.Count > 0 
                        ? Convert.ToInt32(AppEnums.MessageType.File)
                        : Convert.ToInt32(AppEnums.MessageType.Text),
                    SenderType = Convert.ToInt32(AppEnums.SenderType.User),
                    HasAttachment = (sbyte)(request.Files?.Count > 0 ? 1 : 0),
                    IsRead = 0,
                    ReplyToMessageId = replyToMessageId,
                    ReplyToMessageCode = request.ReplyToMessageCode,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    ChatInfoId = chatInfo.Id,
                    CreateDate = DateTime.Now,
                    TempId = request.TempId,
                    ReplyToMessage = replyToMessage,
                    ChatInfo = _mapper.Map<ChatInfoModel>(chatInfo)
                };

                // Thêm thông tin User nếu có
                if (participant?.User != null)
                {
                    messageModel.UserName = $"{participant.User.Firstname} {participant.User.Lastname}".Trim();
                    messageModel.UserAvatar = !string.IsNullOrEmpty(participant.User.Avatar) 
                        ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, participant.User.Avatar)
                        : null;
                }

                // Thêm ChatAttachments nếu có files
                if (request.Files != null && request.Files.Count > 0)
                {
                    messageModel.ChatAttachments = new List<ChatAttachmentModel>();
                    foreach (var file in request.Files)
                    {
                        var attachmentModel = new ChatAttachmentModel
                        {
                            FileUrl = _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, file.Name),
                            FileName = file.Name,
                            FileType = FileHelper.GetFileTypeFromExtension(file.Name),
                            FileSize = null, // MediaCreateChatModel không có Size property
                            CreateDate = DateTime.Now
                        };
                        messageModel.ChatAttachments.Add(attachmentModel);
                    }
                }

                // 6. Cập nhật trạng thái active của user đang gửi tin nhắn thông qua service
                await _activeRoomSignalRService.PingUserActiveRoomAsync(request.UserId, request.ChatCode, cancellationToken);

                // 7. Thêm thông tin UserHasRead cho messageModel
                await AddUserHasReadInfoAsync(messageModel, request.ChatCode, allParticipants, cancellationToken);

                // 8. Gửi notification cho các thành viên khác trong ChatRoom
                await _chatNotificationService.SendUserMessageToChatRoomAsync(chatInfo.Code, messageModel, cancellationToken);

                // 8.1. Gửi Firebase notification cho các thành viên khác
                // Kiểm tra xem MessageText có chứa GroupMessageType không
                var groupMessageTypes = Enum.GetValues<GroupMessageType>()
                    .Select(gmt => gmt.ToString())
                    .ToList();
                
                bool isGroupNotificationMessage = !string.IsNullOrEmpty(messageModel.MessageText) &&
                    groupMessageTypes.Any(gmt => messageModel.MessageText.Contains(gmt));
                
                if (!isGroupNotificationMessage)
                {
                    await _chatFirebaseNotificationService.SendChatMessageNotificationAsync(chatInfo.Code, messageModel, request.UserId, cancellationToken);
                }

                // 7. Cập nhật UnreadCount cho tất cả thành viên và cập nhật trong danh sách room chat
                var updateUnreadCountTasks = new List<Task<Dictionary<ulong, int>>>();
                var updateUserRoomChatsTasks = new List<Task<bool>>();
                
                foreach (var member in allParticipants)
                {
                    // Chỉ xử lý cho user thật (không phải bot)
                    if (member.UserId.HasValue)
                    {
                        if (member.UserId.Value != request.UserId)
                        {
                            // Kiểm tra xem user có đang active trong room không
                            var isUserActiveInRoom = await _userActiveRoomService.IsUserActiveInRoomAsync(
                                member.UserId.Value, request.ChatCode, cancellationToken);
                            
                            if (isUserActiveInRoom)
                            {
                                // Nếu user đang active trong room: reset unread count về 0
                                var updateUnreadTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
                                    request.ChatCode, member.UserId.Value, 0, cancellationToken);
                                updateUnreadCountTasks.Add(updateUnreadTask);
                                
                                // Cập nhật unread count trong danh sách room chat của user
                                var updateRoomChatTask = _redisRoomChatService.UpdateUnreadCountInUserRoomChatsAsync(
                                    member.UserId.Value, request.ChatCode, 0, cancellationToken);
                                updateUserRoomChatsTasks.Add(updateRoomChatTask);
                            }
                            else
                            {
                                // Nếu user không active trong room: tăng unread count lên 1
                                var currentUnreadCount = await _redisRoomChatService.GetUnreadCountForUserAsync(
                                    request.ChatCode, member.UserId.Value, cancellationToken);
                                
                                var newUnreadCount = currentUnreadCount + 1;
                                
                                // Cập nhật unread count riêng lẻ vào Redis
                                var updateUnreadTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
                                    request.ChatCode, member.UserId.Value, newUnreadCount, cancellationToken);
                                updateUnreadCountTasks.Add(updateUnreadTask);
                                
                                // Cập nhật unread count trong danh sách room chat của user
                                var updateRoomChatTask = _redisRoomChatService.UpdateUnreadCountInUserRoomChatsAsync(
                                    member.UserId.Value, request.ChatCode, newUnreadCount, cancellationToken);
                                updateUserRoomChatsTasks.Add(updateRoomChatTask);
                            }
                        }
                        else
                        {
                            // Đối với người gửi: reset unread count về 0
                            var updateUnreadTask = _redisRoomChatService.UpdateUnreadCountForUserWithNotificationAsync(
                                request.ChatCode, member.UserId.Value, 0, cancellationToken);
                            updateUnreadCountTasks.Add(updateUnreadTask);
                            
                            // Cập nhật unread count trong danh sách room chat của người gửi
                            var updateRoomChatTask = _redisRoomChatService.UpdateUnreadCountInUserRoomChatsAsync(
                                member.UserId.Value, request.ChatCode, 0, cancellationToken);
                            updateUserRoomChatsTasks.Add(updateRoomChatTask);
                        }
                    }
                }

                // 8. Lưu tin nhắn vào Redis để hiển thị ngay lập tức
                await _redisChatService.SaveMessageAsync(request.ChatCode, messageModel, cancellationToken);

                // 9. Thêm tin nhắn vào queue để lưu vào DB
                var queueMessage = new ChatMessageQueueModel
                {
                    ChatCode = request.ChatCode,
                    MessageText = request.MessageText,
                    UserId = request.UserId,
                    Files = request.Files,
                    ReplyToMessageId = replyToMessageId,
                    ReplyToMessageCode = request.ReplyToMessageCode,
                    MessageId = messageId
                };

                await _queueService.EnqueueMessageAsync(queueMessage, cancellationToken);

                // 10. Đợi tất cả task cập nhật UnreadCount hoàn thành
                if (updateUnreadCountTasks.Count > 0)
                {
                    await Task.WhenAll(updateUnreadCountTasks);
                    _logger.LogInformation($"Updated unread count for {updateUnreadCountTasks.Count} members in room {request.ChatCode}");
                }

                // 11. Đợi tất cả task cập nhật danh sách room chat hoàn thành
                if (updateUserRoomChatsTasks.Count > 0)
                {
                    await Task.WhenAll(updateUserRoomChatsTasks);
                    _logger.LogInformation($"Updated unread count in room chats list for {updateUserRoomChatsTasks.Count} members in room {request.ChatCode}");
                }

                return messageModel;
            }

            /// <summary>
            /// Thêm thông tin UserHasRead cho message dựa trên user đang active trong room
            /// </summary>
            private async Task AddUserHasReadInfoAsync(ChatMessageListModel message, string chatCode, List<Domain.Entities.ChatParticipant> participants, CancellationToken cancellationToken)
            {
                try
                {
                    // Lấy danh sách user đang active trong room từ Redis
                    var activeUserIds = await _userActiveRoomService.GetActiveUsersInRoomAsync(chatCode, cancellationToken);
                    
                    if (!activeUserIds.Any())
                    {
                        _logger.LogInformation($"No active users found for chat {chatCode}");
                        return;
                    }

                    // Sử dụng lại ChatParticipant đã query ở trên để lấy thông tin user
                    var userInfoDict = participants
                        .Where(cp => cp.User != null)
                        .ToDictionary(cp => cp.UserId, cp => new
                        {
                            UserName = $"{cp.User.Firstname} {cp.User.Lastname}".Trim(),
                            UserAvatar = !string.IsNullOrEmpty(cp.User.Avatar) 
                                ? _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, cp.User.Avatar)
                                : null
                        });

                    var userHasReadList = new List<UserHasReadModel>();

                    // Thêm tất cả user đang active vào UserHasRead list
                    foreach (var userId in activeUserIds)
                    {
                        var userInfo = userInfoDict.GetValueOrDefault(userId);
                        userHasReadList.Add(new UserHasReadModel
                        {
                            UserId = userId,
                            UserName = userInfo?.UserName,
                            UserAvatar = userInfo?.UserAvatar,
                            ReadTime = DateTime.UtcNow
                        });
                    }

                    message.UserHasRead = userHasReadList;

                    _logger.LogInformation($"Added UserHasRead info for {userHasReadList.Count} active users in chat {chatCode}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error adding UserHasRead info for chat {chatCode}");
                }
            }
        }
    }
} 