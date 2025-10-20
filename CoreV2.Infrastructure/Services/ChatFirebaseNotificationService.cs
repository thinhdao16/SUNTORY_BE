using CoreV2.Application.Repositories;
using CoreV2.Application.Services;
using CoreV2.Application.Features.ChatUser.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Firebase;
using CoreV2.Domain.Models.Common;
using CoreV2.Application.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace CoreV2.Infrastructure.Services
{
    public class ChatFirebaseNotificationService : IChatFirebaseNotificationService
    {
        private readonly IFirebaseService _firebaseService;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IChatParticipantRepository _chatParticipantRepository;
        private readonly IChatInfoRepository _chatInfoRepository;
        private readonly IUserRepository _userRepository;
        private readonly INotificationQueueService _notificationQueueService;
        private readonly ILogger<ChatFirebaseNotificationService> _logger;
        private readonly Config _config;
        private readonly UrlHelper _urlHelper;

        public ChatFirebaseNotificationService(
            IFirebaseService firebaseService,
            IDeviceRepository deviceRepository,
            IChatParticipantRepository chatParticipantRepository,
            IChatInfoRepository chatInfoRepository,
            IUserRepository userRepository,
            INotificationQueueService notificationQueueService,
            ILogger<ChatFirebaseNotificationService> logger,
            IOptions<Config> config,
            UrlHelper urlHelper)
        {
            _firebaseService = firebaseService;
            _deviceRepository = deviceRepository;
            _chatParticipantRepository = chatParticipantRepository;
            _chatInfoRepository = chatInfoRepository;
            _userRepository = userRepository;
            _notificationQueueService = notificationQueueService;
            _logger = logger;
            _config = config.Value;
            _urlHelper = urlHelper;
        }

        public async Task SendChatMessageNotificationAsync(string chatCode, ChatMessageListModel message, ulong senderUserId, CancellationToken cancellationToken = default)
        {
            try
            {
                // 1. Lấy danh sách participants trong chat room (trừ người gửi và những người bật chế độ quiet)
                var participants = await _chatParticipantRepository.Get(p => 
                    p.ChatInfo.Code == chatCode && 
                    p.UserId != senderUserId &&
                    p.UserId.HasValue &&
                    p.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    p.DeleteDate == null &&
                    p.IsQuiet == 0) // Bỏ qua những user có IsQuiet = true (1)
                    .Include(p => p.User)
                    .ToListAsync(cancellationToken);

                if (!participants.Any())
                {
                    _logger.LogInformation($"No participants found to send notification for chat {chatCode}");
                    return;
                }

                var participantUserIds = participants.Select(p => p.UserId.Value).ToList();

                // 2. Tạo nội dung notification
                var senderName = message.UserName ?? "User";
                var notificationTitle = message.ChatInfo?.Type == (int)AppEnums.ChatInfoType.UserVsUser 
                    ? senderName 
                    : $"{senderName} • {message.ChatInfo?.Title ?? "Group chat"}";

                var notificationBody = GetNotificationBody(message);

                // 3. Xác định UrlImage dựa trên loại chat
                string? urlImage = null;
                if (message.ChatInfo?.Type == (int)AppEnums.ChatInfoType.UserVsUser)
                {
                    // Với UserVsUser chat: sử dụng avatar của user gửi tin nhắn
                    if (!string.IsNullOrEmpty(message.UserAvatar))
                    {
                        urlImage = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.UserAvatar);
                    }
                }
                else if (message.ChatInfo?.Type == (int)AppEnums.ChatInfoType.Group)
                {
                    // Với Group chat: sử dụng AvatarRoomChat của ChatInfo
                    if (!string.IsNullOrEmpty(message.ChatInfo.AvatarRoomChat))
                    {
                        urlImage = _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, message.ChatInfo.AvatarRoomChat);
                    }
                }

                // 4. Tạo data bổ sung cho notification
                var notificationData = new Dictionary<string, string>
                {
                    ["type"] = AppEnums.ChatNotificationFirebaseType.CHAT_MESSAGE.ToString(),
                    ["chat_code"] = chatCode,
                    ["message_id"] = message.Code ?? "",
                    ["sender_user_id"] = senderUserId.ToString(),
                    ["chat_type"] = message.ChatInfo?.Type.ToString() ?? "",
                    ["chat_name"] = message.ChatInfo?.Title ?? "",
                    ["image_icon"] = urlImage ?? "",
                    ["full_data"] = JsonConvert.SerializeObject(message)
                };

                // 5. Đẩy notification vào hàng đợi Redis thay vì gửi trực tiếp
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = participantUserIds,
                    Title = notificationTitle,
                    Body = notificationBody,
                    UrlImage = message.ChatAttachments?.FirstOrDefault()?.FileUrl ?? "",
                    Data = notificationData,
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.ChatMassage),
                    Priority = 2 // Trung bình cho chat message
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued chat message notification for chat {chatCode} to {participantUserIds.Count} users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing chat message notification for chat {chatCode}");
            }
        }

        public async Task SendNotificationToUserAsync(ulong userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken cancellationToken = default)
        {
            try
            {
                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = new List<ulong> { userId },
                    Title = title,
                    Body = body,
                    Data = data ?? new Dictionary<string, string>(),
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.ChatMassage), // Mặc định là chat message
                    Priority = 1 // Thấp cho notification thông thường
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued notification for user {userId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing notification to user {userId}");
            }
        }

        public async Task SendNotificationToUsersAsync(List<ulong> userIds, string title, string body, Dictionary<string, string>? data = null, CancellationToken cancellationToken = default)
        {
            try
            {
                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = userIds,
                    Title = title,
                    Body = body,
                    Data = data ?? new Dictionary<string, string>(),
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.ChatMassage), // Mặc định là chat message
                    Priority = 1 // Thấp cho notification thông thường
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued notification for {userIds.Count} users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing notification to users: {string.Join(", ", userIds)}");
            }
        }

        public async Task SendGroupChatCreatedNotificationAsync(CreateGroupChatResponseModel response, ulong creatorUserId, string creatorName, List<ulong> participantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                // Loại bỏ creator khỏi danh sách nhận notification (người tạo không cần nhận thông báo)
                var recipientUserIds = participantUserIds.Where(id => id != creatorUserId).ToList();
                
                // Lọc bỏ những user có IsQuiet = true
                recipientUserIds = await FilterQuietUsersAsync(response.ChatCode, recipientUserIds, cancellationToken);
                
                if (!recipientUserIds.Any())
                {
                    _logger.LogInformation($"No recipients to send group chat created notification for chat {response.ChatCode}");
                    return;
                }

                // Tạo nội dung notification
                var notificationTitle = $"New Group Chat";
                var notificationBody = $"{creatorName} added you to \"{response.Title}\"";

                // Lấy avatar URL của group chat
                var groupAvatarUrl = await GetGroupChatAvatarUrlAsync(response.ChatCode, cancellationToken);

                // Tạo data bổ sung cho notification
                var notificationData = new Dictionary<string, string>
                {
                    ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_CHAT_CREATED.ToString(),
                    ["chat_code"] = response.ChatCode,
                    ["chat_info_id"] = response.ChatInfoId.ToString(),
                    ["creator_user_id"] = creatorUserId.ToString(),
                    ["creator_name"] = creatorName,
                    ["group_title"] = response.Title,
                    ["participant_count"] = participantUserIds.Count.ToString(),
                    ["image_icon"] = groupAvatarUrl ?? "",
                    ["full_data"] = JsonConvert.SerializeObject(response)
                };

                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = recipientUserIds,
                    Title = notificationTitle,
                    Body = notificationBody,
                    Data = notificationData,
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                    Priority = 2 // Trung bình cho group chat notification
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued group chat created notification for chat {response.ChatCode} to {recipientUserIds.Count} users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing group chat created notification for chat {response.ChatCode}");
            }
        }

        public async Task SendGroupChatUpdatedNotificationAsync(UpdateGroupChatResponseModel response, ulong updaterUserId, string updaterName, List<ulong> participantUserIds, List<ulong> kickedUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                // Gửi notification cho participants hiện tại (trừ người update)
                var currentParticipantUserIds = participantUserIds.Where(id => id != updaterUserId).ToList();
                
                // Lọc bỏ những user có IsQuiet = true
                currentParticipantUserIds = await FilterQuietUsersAsync(response.ChatCode, currentParticipantUserIds, cancellationToken);
                
                if (currentParticipantUserIds.Any())
                {
                    // Tạo nội dung notification cho participants hiện tại
                    var notificationTitle = $"Group Chat Updated";
                    var notificationBody = $"{updaterName} updated \"{response.Title}\"";

                    // Tạo data bổ sung cho notification
                    var notificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_CHAT_UPDATED.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["updater_user_id"] = updaterUserId.ToString(),
                        ["updater_name"] = updaterName,
                        ["group_title"] = response.Title,
                        ["participant_count"] = participantUserIds.Count.ToString(),
                        ["image_icon"] = response.AvatarRoomChat ?? "",
                        ["full_data"] = JsonConvert.SerializeObject(response)
                    };

                    // Đẩy notification vào hàng đợi Redis
                    var queueNotification = new NotificationQueueModel
                    {
                        UserIds = currentParticipantUserIds,
                        Title = notificationTitle,
                        Body = notificationBody,
                        Data = notificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 2 // Trung bình cho group chat notification
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                    
                    _logger.LogInformation($"Enqueued group chat updated notification for chat {response.ChatCode} to {currentParticipantUserIds.Count} users");
                }

                // Gửi notification riêng cho những user bị kick
                // Lọc bỏ những user có IsQuiet = true (ngay cả khi bị kick vẫn cần check)
                var filteredKickedUserIds = await FilterQuietUsersAsync(response.ChatCode, kickedUserIds, cancellationToken);
                
                if (filteredKickedUserIds.Any())
                {
                    var kickedNotificationTitle = $"Removed from Group Chat";
                    var kickedNotificationBody = $"You were removed from \"{response.Title}\" by {updaterName}";

                    var kickedNotificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_CHAT_KICKED.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["updater_user_id"] = updaterUserId.ToString(),
                        ["updater_name"] = updaterName,
                        ["group_title"] = response.Title,
                        ["image_icon"] = response.AvatarRoomChat ?? ""
                    };

                    var kickedQueueNotification = new NotificationQueueModel
                    {
                        UserIds = filteredKickedUserIds,
                        Title = kickedNotificationTitle,
                        Body = kickedNotificationBody,
                        Data = kickedNotificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 3 // Cao hơn cho thông báo bị kick
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(kickedQueueNotification, cancellationToken);
                    
                    _logger.LogInformation($"Enqueued group chat kicked notification for chat {response.ChatCode} to {filteredKickedUserIds.Count} users");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing group chat updated notification for chat {response.ChatCode}");
            }
        }

        public async Task SendMemberAddedToGroupNotificationAsync(AddMemberToGroupResponseModel response, ulong adderUserId, string adderName, List<ulong> addedUserIds, List<ulong> allParticipantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy avatar URL của group chat
                var groupAvatarUrl = await GetGroupChatAvatarUrlAsync(response.ChatCode, cancellationToken);

                // Gửi notification cho members được thêm vào
                // Lọc bỏ những user có IsQuiet = true
                var filteredAddedUserIds = await FilterQuietUsersAsync(response.ChatCode, addedUserIds, cancellationToken);
                
                if (filteredAddedUserIds.Any())
                {
                    var addedNotificationTitle = $"Added to Group Chat";
                    var addedNotificationBody = $"{adderName} added you to \"{response.Title}\"";

                    var addedNotificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.MEMBER_ADDED_TO_GROUP.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["adder_user_id"] = adderUserId.ToString(),
                        ["adder_name"] = adderName,
                        ["group_title"] = response.Title,
                        ["added_user_count"] = filteredAddedUserIds.Count.ToString(),
                        ["total_participant_count"] = allParticipantUserIds.Count.ToString(),
                        ["image_icon"] = groupAvatarUrl ?? "",
                        ["full_data"] = JsonConvert.SerializeObject(response)
                    };

                    var addedQueueNotification = new NotificationQueueModel
                    {
                        UserIds = filteredAddedUserIds,
                        Title = addedNotificationTitle,
                        Body = addedNotificationBody,
                        Data = addedNotificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 2 // Trung bình cho group chat notification
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(addedQueueNotification, cancellationToken);
                    _logger.LogInformation($"Enqueued member added notification for chat {response.ChatCode} to {filteredAddedUserIds.Count} newly added users");
                }

                // Gửi notification cho các members hiện tại (thông báo có member mới tham gia) - trừ người thêm và những người mới được thêm
                var existingParticipantUserIds = allParticipantUserIds
                    .Where(id => id != adderUserId && !addedUserIds.Contains(id))
                    .ToList();

                // Lọc bỏ những user có IsQuiet = true
                existingParticipantUserIds = await FilterQuietUsersAsync(response.ChatCode, existingParticipantUserIds, cancellationToken);

                if (existingParticipantUserIds.Any())
                {
                    var existingNotificationTitle = $"New Members Added";
                    var addedMemberCount = addedUserIds.Count;
                    var existingNotificationBody = addedMemberCount == 1 
                        ? $"{adderName} added a new member to \"{response.Title}\""
                        : $"{adderName} added {addedMemberCount} new members to \"{response.Title}\"";

                    var existingNotificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_MEMBERS_ADDED.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["adder_user_id"] = adderUserId.ToString(),
                        ["adder_name"] = adderName,
                        ["group_title"] = response.Title,
                        ["added_user_count"] = addedUserIds.Count.ToString(),
                        ["total_participant_count"] = allParticipantUserIds.Count.ToString(),
                        ["image_icon"] = groupAvatarUrl ?? "",
                        ["full_data"] = JsonConvert.SerializeObject(response)
                    };

                    var existingQueueNotification = new NotificationQueueModel
                    {
                        UserIds = existingParticipantUserIds,
                        Title = existingNotificationTitle,
                        Body = existingNotificationBody,
                        Data = existingNotificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 2 // Trung bình cho group chat notification
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(existingQueueNotification, cancellationToken);
                    _logger.LogInformation($"Enqueued members added notification for chat {response.ChatCode} to {existingParticipantUserIds.Count} existing participants");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing member added to group notification for chat {response.ChatCode}");
            }
        }

        public async Task SendGroupChatRemovedNotificationAsync(RemoveGroupChatResponseModel response, ulong removerUserId, string removerName, List<ulong> participantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                // Loại bỏ người xóa khỏi danh sách nhận notification (người xóa không cần nhận thông báo)
                var recipientUserIds = participantUserIds.Where(id => id != removerUserId).ToList();
                
                // Lọc bỏ những user có IsQuiet = true
                recipientUserIds = await FilterQuietUsersAsync(response.ChatCode, recipientUserIds, cancellationToken);
                
                if (!recipientUserIds.Any())
                {
                    _logger.LogInformation($"No recipients to send group chat removed notification for chat {response.ChatCode}");
                    return;
                }

                // Lấy avatar URL của group chat
                var groupAvatarUrl = await GetGroupChatAvatarUrlAsync(response.ChatCode, cancellationToken);

                // Tạo nội dung notification
                var notificationTitle = $"Group Chat Removed";
                var notificationBody = $"{removerName} removed the group \"{response.Title}\"";

                // Tạo data bổ sung cho notification
                var notificationData = new Dictionary<string, string>
                {
                    ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_CHAT_REMOVED.ToString(),
                    ["chat_code"] = response.ChatCode,
                    ["chat_info_id"] = response.ChatInfoId.ToString(),
                    ["remover_user_id"] = removerUserId.ToString(),
                    ["remover_name"] = removerName,
                    ["group_title"] = response.Title,
                    ["participant_count"] = participantUserIds.Count.ToString(),
                    ["image_icon"] = groupAvatarUrl ?? "",
                    ["full_data"] = JsonConvert.SerializeObject(response)
                };

                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = recipientUserIds,
                    Title = notificationTitle,
                    Body = notificationBody,
                    Data = notificationData,
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                    Priority = 3 // Cao hơn cho thông báo group chat bị xóa
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued group chat removed notification for chat {response.ChatCode} to {recipientUserIds.Count} users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing group chat removed notification for chat {response.ChatCode}");
            }
        }

        public async Task SendMemberRemovedFromGroupNotificationAsync(RemoveMemberToGroupResponseModel response, ulong removerUserId, string removerName, List<ulong> remainingParticipantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy avatar URL của group chat
                var groupAvatarUrl = await GetGroupChatAvatarUrlAsync(response.ChatCode, cancellationToken);

                // Gửi notification cho những user bị remove khỏi group
                if (response.RemovedUserIds.Any())
                {
                    var removedNotificationTitle = $"Removed from Group Chat";
                    var removedNotificationBody = $"You were removed from \"{response.Title}\" by {removerName}";

                    var removedNotificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.MEMBER_REMOVED_FROM_GROUP.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["remover_user_id"] = removerUserId.ToString(),
                        ["remover_name"] = removerName,
                        ["group_title"] = response.Title,
                        ["removed_user_count"] = response.RemovedUserIds.Count.ToString(),
                        ["image_icon"] = groupAvatarUrl ?? "",
                        ["full_data"] = JsonConvert.SerializeObject(response)
                    };

                    var removedQueueNotification = new NotificationQueueModel
                    {
                        UserIds = response.RemovedUserIds,
                        Title = removedNotificationTitle,
                        Body = removedNotificationBody,
                        Data = removedNotificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 3 // Cao hơn cho thông báo bị remove
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(removedQueueNotification, cancellationToken);
                    _logger.LogInformation($"Enqueued member removed notification for chat {response.ChatCode} to {response.RemovedUserIds.Count} removed users");
                }

                // Gửi notification cho các members còn lại trong group (thông báo có member bị remove) - trừ người thực hiện remove
                var notifyParticipantUserIds = remainingParticipantUserIds
                    .Where(id => id != removerUserId)
                    .ToList();

                // Lọc bỏ những user có IsQuiet = true
                notifyParticipantUserIds = await FilterQuietUsersAsync(response.ChatCode, notifyParticipantUserIds, cancellationToken);

                if (notifyParticipantUserIds.Any())
                {
                    var participantNotificationTitle = $"Members Removed";
                    var removedMemberCount = response.RemovedUserIds.Count;
                    var participantNotificationBody = removedMemberCount == 1 
                        ? $"{removerName} removed a member from \"{response.Title}\""
                        : $"{removerName} removed {removedMemberCount} members from \"{response.Title}\"";

                    var participantNotificationData = new Dictionary<string, string>
                    {
                        ["type"] = AppEnums.ChatNotificationFirebaseType.GROUP_MEMBERS_REMOVED.ToString(),
                        ["chat_code"] = response.ChatCode,
                        ["chat_info_id"] = response.ChatInfoId.ToString(),
                        ["remover_user_id"] = removerUserId.ToString(),
                        ["remover_name"] = removerName,
                        ["group_title"] = response.Title,
                        ["removed_user_count"] = response.RemovedUserIds.Count.ToString(),
                        ["remaining_participant_count"] = remainingParticipantUserIds.Count.ToString(),
                        ["image_icon"] = groupAvatarUrl ?? "",
                        ["full_data"] = JsonConvert.SerializeObject(response)
                    };

                    var participantQueueNotification = new NotificationQueueModel
                    {
                        UserIds = notifyParticipantUserIds,
                        Title = participantNotificationTitle,
                        Body = participantNotificationBody,
                        Data = participantNotificationData,
                        NotificationType = Convert.ToInt32(AppEnums.NotificationType.GroupChat),
                        Priority = 2 // Trung bình cho group chat notification
                    };

                    await _notificationQueueService.EnqueueNotificationAsync(participantQueueNotification, cancellationToken);
                    _logger.LogInformation($"Enqueued members removed notification for chat {response.ChatCode} to {notifyParticipantUserIds.Count} remaining participants");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing member removed from group notification for chat {response.ChatCode}");
            }
        }

        public async Task SendFriendRequestNotificationAsync(ulong fromUserId, string fromUserName, ulong toUserId, string? inviteMessage, string friendRequestCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy avatar URL của user gửi yêu cầu kết bạn
                var fromUserAvatarUrl = await GetUserAvatarUrlAsync(fromUserId, cancellationToken);

                // Tạo nội dung notification
                var notificationTitle = $"Friend Request";
                var notificationBody = !string.IsNullOrEmpty(inviteMessage) 
                    ? $"{fromUserName} sent you a friend request: \"{inviteMessage}\""
                    : $"{fromUserName} sent you a friend request";

                // Tạo data bổ sung cho notification
                var notificationData = new Dictionary<string, string>
                {
                    ["type"] = AppEnums.ChatNotificationFirebaseType.FRIEND_REQUEST.ToString(),
                    ["friend_request_code"] = friendRequestCode,
                    ["from_user_id"] = fromUserId.ToString(),
                    ["from_user_name"] = fromUserName,
                    ["invite_message"] = inviteMessage ?? "",
                    ["timestamp"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    ["image_icon"] = fromUserAvatarUrl ?? ""
                };

                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = new List<ulong> { toUserId },
                    Title = notificationTitle,
                    Body = notificationBody,
                    UrlImage = fromUserAvatarUrl, // Avatar của user gửi yêu cầu kết bạn
                    Data = notificationData,
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.FriendRequest),
                    Priority = 2 // Trung bình cho friend request notification
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued friend request notification from user {fromUserId} to user {toUserId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing friend request notification from user {fromUserId} to user {toUserId}");
            }
        }

        public async Task SendFriendRequestAcceptedNotificationAsync(ulong fromUserId, ulong accepterUserId, string accepterName, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                // Lấy avatar URL của user accept lời mời kết bạn
                var accepterAvatarUrl = await GetUserAvatarUrlAsync(accepterUserId, cancellationToken);

                // Tạo nội dung notification
                var notificationTitle = $"Friend Request Accepted";
                var notificationBody = $"{accepterName} accepted your friend request";

                // Tạo data bổ sung cho notification
                var notificationData = new Dictionary<string, string>
                {
                    ["type"] = AppEnums.ChatNotificationFirebaseType.FRIEND_REQUEST_ACCEPTED.ToString(),
                    ["from_user_id"] = fromUserId.ToString(),
                    ["accepter_user_id"] = accepterUserId.ToString(),
                    ["accepter_name"] = accepterName,
                    ["chat_code"] = chatCode,
                    ["timestamp"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    ["image_icon"] = accepterAvatarUrl ?? ""
                };

                // Đẩy notification vào hàng đợi Redis
                var queueNotification = new NotificationQueueModel
                {
                    UserIds = new List<ulong> { fromUserId },
                    Title = notificationTitle,
                    Body = notificationBody,
                    UrlImage = accepterAvatarUrl, // Avatar của user accept lời mời kết bạn
                    Data = notificationData,
                    NotificationType = Convert.ToInt32(AppEnums.NotificationType.FriendRequest),
                    Priority = 2 // Trung bình cho friend request notification
                };

                await _notificationQueueService.EnqueueNotificationAsync(queueNotification, cancellationToken);
                
                _logger.LogInformation($"Enqueued friend request accepted notification from user {accepterUserId} to user {fromUserId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error enqueueing friend request accepted notification from user {accepterUserId} to user {fromUserId}");
            }
        }

        /// <summary>
        /// Lọc bỏ những user có IsQuiet = true khỏi danh sách userIds
        /// </summary>
        private async Task<List<ulong>> FilterQuietUsersAsync(string chatCode, List<ulong> userIds, CancellationToken cancellationToken)
        {
            try
            {
                if (!userIds.Any())
                    return userIds;

                var activeParticipants = await _chatParticipantRepository.Get(p => 
                    p.ChatInfo.Code == chatCode &&
                    userIds.Contains(p.UserId.Value) &&
                    p.UserId.HasValue &&
                    p.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    p.DeleteDate == null &&
                    p.IsQuiet == 0) // Chỉ lấy users không bật chế độ quiet
                    .Select(p => p.UserId.Value)
                    .ToListAsync(cancellationToken);

                return activeParticipants;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error filtering quiet users for chat {chatCode}");
                return userIds; // Trả về danh sách gốc nếu có lỗi
            }
        }

        /// <summary>
        /// Lấy danh sách Firebase tokens của một user
        /// </summary>
        private async Task<List<string>> GetUserFirebaseTokensAsync(ulong userId, CancellationToken cancellationToken)
        {
            try
            {
                var devices = await _deviceRepository.Get(d => 
                    d.UserId == userId &&
                    d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    d.DeleteDate == null &&
                    !string.IsNullOrEmpty(d.FirebaseToken) &&
                    d.IsLogout == 0) // Chỉ lấy devices chưa logout
                    .Select(d => d.FirebaseToken)
                    .ToListAsync(cancellationToken);

                return devices.Where(token => !string.IsNullOrEmpty(token)).ToList()!;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting Firebase tokens for user {userId}");
                return new List<string>();
            }
        }

        /// <summary>
        /// Lấy URL avatar của group chat từ database
        /// </summary>
        private async Task<string?> GetGroupChatAvatarUrlAsync(string chatCode, CancellationToken cancellationToken)
        {
            try
            {
                var chatInfo = await _chatInfoRepository.GetOne(c => 
                    c.Code == chatCode && 
                    c.DeleteDate == null, 
                    cancellationToken: cancellationToken);

                if (chatInfo != null && !string.IsNullOrEmpty(chatInfo.AvatarRoomChat))
                {
                    return _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, chatInfo.AvatarRoomChat);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting avatar URL for group chat {chatCode}");
                return null;
            }
        }

        /// <summary>
        /// Lấy URL avatar của user từ database
        /// </summary>
        private async Task<string?> GetUserAvatarUrlAsync(ulong userId, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _userRepository.GetOne(u => 
                    u.Id == userId && 
                    u.DeleteDate == null, 
                    cancellationToken: cancellationToken);

                if (user != null && !string.IsNullOrEmpty(user.Avatar))
                {
                    return _urlHelper.BuildAvatarStorageUrl(_config.BaseUrl, user.Avatar);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting avatar URL for user {userId}");
                return null;
            }
        }

        /// <summary>
        /// Tạo nội dung notification body dựa trên loại message
        /// </summary>
        private static string GetNotificationBody(ChatMessageListModel message)
        {
            if (message.MessageType == Convert.ToInt32(AppEnums.MessageType.File))
            {
                if (message.ChatAttachments?.Any() == true)
                {
                    var attachmentCount = message.ChatAttachments.Count;
                    return attachmentCount == 1 
                        ? "has sent a file"
                        : $"has sent {attachmentCount} files";
                }
                return "has sent a file";
            }

            if (!string.IsNullOrEmpty(message.MessageText))
            {
                // Giới hạn độ dài nội dung notification
                const int maxLength = 100;
                return message.MessageText.Length > maxLength 
                    ? message.MessageText.Substring(0, maxLength) + "..."
                    : message.MessageText;
            }

            return "has sent a message";
        }
    }
} 