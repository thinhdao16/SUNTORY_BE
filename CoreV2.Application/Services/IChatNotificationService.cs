using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface IChatNotificationService
    {
        Task SendMessageToGroupAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);
        Task SendUserMessageToChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);
        Task SendMessageAsync(string chatCode, object message, CancellationToken cancellationToken = default);
        Task SendMessageStreamAsync(string chatCode, IAsyncEnumerable<string> messageStream, CancellationToken cancellationToken = default);
        Task SendStreamChunkAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string chunk, string completeText, CancellationToken cancellationToken = default);
        Task SendStreamCompleteAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, CancellationToken cancellationToken = default);
        Task SendStreamErrorAsync(string deviceId, string chatCode, ulong botMessageId, string botMessageCode, ulong userMessageId, string userMessageCode, string errorMessage, CancellationToken cancellationToken = default);
        Task SendNotificationToUserAsync(ulong userId, object notification, CancellationToken cancellationToken = default);
        Task SendNotificationToUserAsync(ulong userId, string eventName, object notification, CancellationToken cancellationToken = default);
        Task UpdateUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);
        Task RevokeUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);
        Task ReactUserMessageInChatRoomAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);
        Task NotifyGroupChatCreatedAsync(ulong chatInfoId, string chatCode, string title, List<ulong> participantUserIds, CancellationToken cancellationToken = default);
        Task NotifyGroupChatUpdatedAsync(ulong chatInfoId, string chatCode, string title, CancellationToken cancellationToken = default);
        Task NotifyUserKickedFromGroupChatAsync(ulong chatInfoId, string chatCode, string title, List<ulong> kickedUserIds, CancellationToken cancellationToken = default);
        Task NotifyFriendRequestSentAsync(ulong fromUserId, ulong toUserId, string inviteMessage, string requestCode, CancellationToken cancellationToken = default);
        Task NotifyFriendRequestAcceptedAsync(ulong fromUserId, ulong toUserId, string toUserName, CancellationToken cancellationToken = default);
        Task NotifyFriendRequestRejectedAsync(ulong fromUserId, ulong toUserId, string toUserName, CancellationToken cancellationToken = default);
        Task NotifyUserLeftGroupChatAsync(string chatCode, ulong userId, ulong chatInfoId, bool isAdmin, CancellationToken cancellationToken = default);
        Task NotifyGroupChatRemovedAsync(ulong chatInfoId, string chatCode, string title, List<ulong> participantUserIds, CancellationToken cancellationToken = default);
        Task NotifyMemberAddedToGroupChatAsync(ulong chatInfoId, string chatCode, string title, List<ulong> addedUserIds, CancellationToken cancellationToken = default);
        Task NotifyUserVsUserChatCreatedAsync(ulong chatInfoId, string chatCode, string title, ulong userId1, ulong userId2, CancellationToken cancellationToken = default);
        Task RemoveUserFromChatRoomAsync(ulong userId, string chatCode, CancellationToken cancellationToken = default);
    }
} 