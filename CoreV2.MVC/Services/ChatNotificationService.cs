using CoreV2.Application.Services;
using CoreV2.Domain.Models.Chat;
using CoreV2.MVC.Hubs;
using Microsoft.AspNetCore.SignalR;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CoreV2.Domain.Constants.AppEnums;

namespace CoreV2.MVC.Services
{
    public class ChatNotificationService : IChatNotificationService
    {
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ILogger<ChatNotificationService> _logger;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public ChatNotificationService(
            IHubContext<ChatHub> hubContext, 
            ILogger<ChatNotificationService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            _hubContext = hubContext;
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
        }

        public async Task SendMessageToGroupAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                string connectionId = $"Chat_{chatCode}";
                _logger.LogInformation($"Sending message to: {connectionId}");

                await _hubContext.Clients.Client(connectionId)
                    .SendAsync("ReceiveMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the main operation
                Console.WriteLine($"Error sending SignalR message: {ex.Message}");
            }
        }

        public async Task SendUserMessageToChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"Sending user message to chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("ReceiveUserMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the main operation
                _logger.LogError(ex, $"Error sending SignalR message to chat room: {ex.Message}");
            }
        }

        public async Task SendMessageAsync(string chatCode, object message, CancellationToken cancellationToken = default)
        {
            try
            {
                string connectionId = $"Chat_{chatCode}";
                _logger.LogInformation($"Sending message to: {connectionId}");

                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("ReceiveMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the main operation
                Console.WriteLine($"Error sending SignalR message: {ex.Message}");
            }
        }

        public async Task SendMessageStreamAsync(string chatCode, IAsyncEnumerable<string> messageStream, CancellationToken cancellationToken = default)
        {
            try
            {
                string connectionId = $"Chat_{chatCode}";
                _logger.LogInformation($"Starting message stream to: {connectionId}");

                // Gửi signal bắt đầu stream
                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("StartMessageStream", cancellationToken);

                // Stream từng phần tin nhắn
                await foreach (var messageChunk in messageStream.WithCancellation(cancellationToken))
                {
                    await _hubContext.Clients.Group(connectionId)
                        .SendAsync("ReceiveStreamChunk", messageChunk, cancellationToken);
                    
                    // Thêm delay nhỏ để tạo hiệu ứng typing stream
                    await Task.Delay(100, cancellationToken);
                }

                // Gửi signal kết thúc stream
                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("EndMessageStream", cancellationToken);

                _logger.LogInformation($"Completed message stream to: {connectionId}");
            }
            catch (Exception ex)
            {
                // Log error but don't fail the main operation
                _logger.LogError(ex, $"Error sending message stream: {ex.Message}");
                
                // Gửi signal lỗi nếu có thể
                try
                {
                    await _hubContext.Clients.Group($"Chat_{chatCode}")
                        .SendAsync("StreamError", ex.Message, cancellationToken);
                }
                catch
                {
                    // Ignore error when sending error signal
                }
            }
        }

        public async Task SendStreamChunkAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string chunk, string completeText, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Sending stream chunk to device: {deviceId}, chat: {chatCode}, botMessageId: {botMessageId}, botMessageCode: {botMessageCode}, userMessageId: {userMessageId}, userMessageCode: {userMessageCode}, chunk: {chunk}"); // completeText: {completeText}

                string connectionId = $"Chat_{deviceId}";

                _logger.LogInformation($"Sending message stream to: {connectionId}");

                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("ReceiveStreamChunk", new
                    {
                        ChatCode = chatCode,
                        BotMessageId = botMessageId,
                        BotMessageCode = botMessageCode,
                        UserMessageId = userMessageId,
                        UserMessageCode = userMessageCode,
                        Chunk = chunk,
                        CompleteText = completeText
                    }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending stream chunk: {ex.Message}");
            }
        }

        public async Task SendStreamCompleteAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Sending stream complete to device: {deviceId}, chat: {chatCode}, botMessageId: {botMessageId}, botMessageCode: {botMessageCode}, userMessageId: {userMessageId}, userMessageCode: {userMessageCode}");

                string connectionId = $"Chat_{deviceId}";

                _logger.LogInformation($"Complete stream to: {connectionId}");

                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("StreamComplete", new
                    {
                        ChatCode = chatCode,
                        BotMessageId = botMessageId,
                        BotMessageCode = botMessageCode,
                        UserMessageId = userMessageId,
                        UserMessageCode = userMessageCode
                    }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending stream complete: {ex.Message}");
            }
        }

        public async Task SendStreamErrorAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string errorMessage, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Sending stream error to device: {deviceId}, chat: {chatCode}, botMessageId: {botMessageId}, botMessageCode: {botMessageCode}, userMessageId: {userMessageId}, userMessageCode: {userMessageCode}, errorMessage: {errorMessage}");

                string connectionId = $"Chat_{deviceId}";

                _logger.LogInformation($"Sending stream error to: {connectionId}");

                await _hubContext.Clients.Group(connectionId)
                    .SendAsync("StreamError", new
                    {
                        ChatCode = chatCode,
                        BotMessageId = botMessageId,
                        BotMessageCode = botMessageCode,
                        UserMessageId = userMessageId,
                        UserMessageCode = userMessageCode,
                        ErrorMessage = errorMessage
                    }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending stream error: {ex.Message}");
            }
        }

        public async Task SendNotificationToUserAsync(ulong userId, object notification, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"UserNotify_{userId}";
                _logger.LogInformation($"Sending notification to user group: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("ReceiveNotification", notification, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending notification to user {userId}: {ex.Message}");
            }
        }

        public async Task SendNotificationToUserAsync(ulong userId, string eventName, object notification, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"UserNotify_{userId}";
                _logger.LogInformation($"Sending {eventName} notification to user group: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync(eventName, notification, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending {eventName} notification to user {userId}: {ex.Message}");
            }
        }

        public async Task UpdateUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"Update user message in chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("UpdateUserMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending update user message to chat room: {ex.Message}");
            }
        }

        public async Task RevokeUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"Revoke user message in chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("RevokeUserMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending revoke user message to chat room: {ex.Message}");
            }
        }

        public async Task ReactUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default)
        {
            try
            {
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"React user message in chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("ReactUserMessage", message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending react user message to chat room: {ex.Message}");
            }
        }

        public async Task NotifyGroupChatCreatedAsync(ulong chatInfoId, string chatCode, string title, List<ulong> participantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying group chat created: {chatCode} with {participantUserIds.Count} participants");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "GroupChatCreated",
                    CreatedAt = DateTime.UtcNow,
                    ParticipantCount = participantUserIds.Count
                };

                // Gửi thông báo đến tất cả participants
                foreach (var userId in participantUserIds)
                {
                    string groupName = $"UserNotify_{userId}";
                    _logger.LogInformation($"Sending group chat created notification to user: {userId}");

                    await _hubContext.Clients.Group(groupName)
                        .SendAsync("GroupChatCreated", notificationData, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending group chat created notification: {ex.Message}");
            }
        }

        public async Task NotifyGroupChatUpdatedAsync(ulong chatInfoId, string chatCode, string title, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying group chat updated: {chatCode}");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "RoomChatUpdated",
                    UpdatedAt = DateTime.UtcNow
                };

                // Gửi thông báo đến tất cả participants trong chat room
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"Sending group chat updated notification to chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("RoomChatUpdated", notificationData, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending group chat updated notification: {ex.Message}");
            }
        }

        public async Task NotifyUserKickedFromGroupChatAsync(ulong chatInfoId, string chatCode, string title, List<ulong> kickedUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying users kicked from group chat: {chatCode}, kicked users: {kickedUserIds.Count}");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "UserKickedFromRoomChat",
                    KickedAt = DateTime.UtcNow
                };

                // Gửi thông báo riêng cho từng user bị kick
                foreach (var userId in kickedUserIds)
                {
                    string groupName = $"UserNotify_{userId}";
                    _logger.LogInformation($"Sending kicked notification to user: {userId}");

                    await _hubContext.Clients.Group(groupName)
                        .SendAsync("UserKickedFromGroupChat", notificationData, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending user kicked notification: {ex.Message}");
            }
        }

        public async Task NotifyFriendRequestSentAsync(ulong fromUserId, ulong toUserId, string inviteMessage, string requestCode, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying friend request sent from user {fromUserId} to user {toUserId}");

                var notificationData = new
                {
                    FromUserId = fromUserId,
                    ToUserId = toUserId,
                    RequestCode = requestCode,
                    InviteMessage = inviteMessage,
                    Type = "FriendRequestSent",
                    CreatedAt = DateTime.UtcNow
                };

                // Gửi thông báo đến user nhận lời mời
                string groupName = $"UserNotify_{toUserId}";
                _logger.LogInformation($"Sending friend request notification to user: {toUserId}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("FriendRequestSent", notificationData, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending friend request notification: {ex.Message}");
            }
        }
        
        public async Task NotifyFriendRequestAcceptedAsync(ulong fromUserId, ulong toUserId, string toUserName, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying friend request accepted from {toUserId} to {fromUserId}");
                var notificationData = new
                {
                    FromUserId = fromUserId,
                    ToUserId = toUserId,
                    Type = "FriendRequestAccepted",
                    Message = $"{toUserName} has accepted your friend request.",
                    CreatedAt = DateTime.UtcNow
                };
                string groupName = $"UserNotify_{fromUserId}";
                await _hubContext.Clients.Group(groupName)
                    .SendAsync("FriendRequestAccepted", notificationData, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending friend request accepted notification: {ex.Message}");
            }
        }

        public async Task NotifyFriendRequestRejectedAsync(ulong fromUserId, ulong toUserId, string toUserName, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying friend request rejected from {toUserId} to {fromUserId}");
                var notificationData = new
                {
                    FromUserId = fromUserId,
                    ToUserId = toUserId,
                    Type = "FriendRequestRejected",
                    Message = $"{toUserName} has rejected your friend request.",
                    CreatedAt = DateTime.UtcNow
                };
                string groupName = $"UserNotify_{fromUserId}";
                await _hubContext.Clients.Group(groupName)
                    .SendAsync("FriendRequestRejected", notificationData, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending friend request rejected notification: {ex.Message}");
            }
        }

        public async Task NotifyUserLeftGroupChatAsync(string chatCode, ulong userId, ulong chatInfoId, bool isAdmin, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying user left group chat: {chatCode}, userId: {userId}, isAdmin: {isAdmin}");

                var notificationData = new
                {
                    UserId = userId,
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    IsAdmin = isAdmin,
                    Type = "UserLeftGroupChat",
                    Action = "leave_group",
                    Timestamp = DateTime.UtcNow,
                    MessageType = "system_notification"
                };

                // Gửi thông báo đến tất cả thành viên trong chat room
                string groupName = $"ChatRoom_{chatCode}";
                _logger.LogInformation($"Sending user left group chat notification to chat room: {groupName}");

                await _hubContext.Clients.Group(groupName)
                    .SendAsync("UserLeftGroupChat", notificationData, cancellationToken);

                // Gửi thông báo riêng cho user đã rời nhóm
                string userGroupName = $"UserNotify_{userId}";
                _logger.LogInformation($"Sending leave confirmation notification to user: {userId}");

                await _hubContext.Clients.Group(userGroupName)
                    .SendAsync("UserLeftGroupChat", notificationData, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending user left group chat notification: {ex.Message}");
            }
        }

        public async Task NotifyGroupChatRemovedAsync(ulong chatInfoId, string chatCode, string title, List<ulong> participantUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying group chat removed: {chatCode} with {participantUserIds.Count} participants");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "GroupChatRemoved",
                    RemovedAt = DateTime.UtcNow,
                    ParticipantCount = participantUserIds.Count
                };

                // Gửi thông báo đến tất cả participants
                foreach (var userId in participantUserIds)
                {
                    string groupName = $"UserNotify_{userId}";
                    _logger.LogInformation($"Sending group chat removed notification to user: {userId}");

                    await _hubContext.Clients.Group(groupName)
                        .SendAsync("GroupChatRemoved", notificationData, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending group chat removed notification: {ex.Message}");
            }
        }

        public async Task RemoveUserFromChatRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Removing user {userId} from chat room: {chatCode}");

                // Lấy tất cả connection IDs của user từ database
                using var scope = _serviceScopeFactory.CreateScope();
                var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();

                var userDevices = await deviceRepository.Get(d => 
                    d.UserId == userId && 
                    d.Status == Convert.ToInt32(AppEnums.NormalStatus.Active) &&
                    !string.IsNullOrEmpty(d.SignalRconnectionId)).ToListAsync(cancellationToken);

                string groupName = $"ChatRoom_{chatCode}";

                foreach (var device in userDevices)
                {
                    if (!string.IsNullOrEmpty(device.SignalRconnectionId))
                    {
                        _logger.LogInformation($"Removing connection {device.SignalRconnectionId} from group {groupName}");
                        
                        await _hubContext.Groups.RemoveFromGroupAsync(device.SignalRconnectionId, groupName, cancellationToken);
                    }
                }

                _logger.LogInformation($"Successfully removed user {userId} from chat room {chatCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing user {userId} from chat room {chatCode}: {ex.Message}");
            }
        }

        public async Task NotifyMemberAddedToGroupChatAsync(ulong chatInfoId, string chatCode, string title, List<ulong> addedUserIds, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying members added to group chat: {chatCode}, added users: {addedUserIds.Count}");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "MemberAddedToGroupChat",
                    AddedAt = DateTime.UtcNow,
                    AddedUserCount = addedUserIds.Count
                };

                // Gửi thông báo riêng cho từng user được thêm vào
                foreach (var userId in addedUserIds)
                {
                    string groupName = $"UserNotify_{userId}";
                    _logger.LogInformation($"Sending member added notification to user: {userId}");

                    await _hubContext.Clients.Group(groupName)
                        .SendAsync("MemberAddedToGroupChat", notificationData, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending member added notification: {ex.Message}");
            }
        }

        public async Task NotifyUserVsUserChatCreatedAsync(ulong chatInfoId, string chatCode, string title, ulong userId1, ulong userId2, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation($"Notifying user vs user chat created: {chatCode} between users {userId1} and {userId2}");

                var notificationData = new
                {
                    ChatInfoId = chatInfoId,
                    ChatCode = chatCode,
                    Title = title,
                    Type = "UserVsUserChatCreated",
                    CreatedAt = DateTime.UtcNow,
                    UserId1 = userId1,
                    UserId2 = userId2
                };

                // Gửi thông báo đến cả 2 users
                var userIds = new List<ulong> { userId1, userId2 };
                foreach (var userId in userIds)
                {
                    string groupName = $"UserNotify_{userId}";
                    _logger.LogInformation($"Sending user vs user chat created notification to user: {userId}");

                    await _hubContext.Clients.Group(groupName)
                        .SendAsync("UserVsUserChatCreated", notificationData, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending user vs user chat created notification: {ex.Message}");
            }
        }
        
        
    }
}