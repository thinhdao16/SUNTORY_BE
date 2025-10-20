using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Entities;
using CoreV2.Application.Features.ChatUser.Commands;

namespace CoreV2.Application.Services
{
    public interface IChatFirebaseNotificationService
    {
        /// <summary>
        /// Gửi Firebase notification cho tin nhắn chat đến các thành viên trong room
        /// </summary>
        /// <param name="chatCode">Mã chat room</param>
        /// <param name="message">Thông tin tin nhắn</param>
        /// <param name="senderUserId">ID của người gửi (để không gửi notification cho chính người gửi)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendChatMessageNotificationAsync(string chatCode, ChatMessageListModel message, ulong senderUserId, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification đến một user cụ thể
        /// </summary>
        /// <param name="userId">ID của user nhận notification</param>
        /// <param name="title">Tiêu đề notification</param>
        /// <param name="body">Nội dung notification</param>
        /// <param name="data">Dữ liệu bổ sung</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendNotificationToUserAsync(ulong userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification đến nhiều users
        /// </summary>
        /// <param name="userIds">Danh sách ID của users nhận notification</param>
        /// <param name="title">Tiêu đề notification</param>
        /// <param name="body">Nội dung notification</param>
        /// <param name="data">Dữ liệu bổ sung</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendNotificationToUsersAsync(List<ulong> userIds, string title, string body, Dictionary<string, string>? data = null, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi tạo group chat mới
        /// </summary>
        /// <param name="response">Response model của group chat đã tạo</param>
        /// <param name="creatorUserId">ID của user tạo group</param>
        /// <param name="creatorName">Tên của user tạo group</param>
        /// <param name="participantUserIds">Danh sách ID của participants (bao gồm cả creator)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendGroupChatCreatedNotificationAsync(CreateGroupChatResponseModel response, ulong creatorUserId, string creatorName, List<ulong> participantUserIds, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi cập nhật group chat
        /// </summary>
        /// <param name="response">Response model của group chat đã cập nhật</param>
        /// <param name="updaterUserId">ID của user cập nhật group</param>
        /// <param name="updaterName">Tên của user cập nhật group</param>
        /// <param name="participantUserIds">Danh sách ID của participants hiện tại</param>
        /// <param name="kickedUserIds">Danh sách ID của users bị kick khỏi group</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendGroupChatUpdatedNotificationAsync(UpdateGroupChatResponseModel response, ulong updaterUserId, string updaterName, List<ulong> participantUserIds, List<ulong> kickedUserIds, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi có member mới được thêm vào group chat
        /// </summary>
        /// <param name="response">Response model của việc thêm member</param>
        /// <param name="adderUserId">ID của user thêm member</param>
        /// <param name="adderName">Tên của user thêm member</param>
        /// <param name="addedUserIds">Danh sách ID của users được thêm vào</param>
        /// <param name="allParticipantUserIds">Danh sách ID của tất cả participants hiện tại</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendMemberAddedToGroupNotificationAsync(AddMemberToGroupResponseModel response, ulong adderUserId, string adderName, List<ulong> addedUserIds, List<ulong> allParticipantUserIds, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi group chat bị xóa
        /// </summary>
        /// <param name="response">Response model của group chat đã xóa</param>
        /// <param name="removerUserId">ID của user xóa group</param>
        /// <param name="removerName">Tên của user xóa group</param>
        /// <param name="participantUserIds">Danh sách ID của participants trong group</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendGroupChatRemovedNotificationAsync(RemoveGroupChatResponseModel response, ulong removerUserId, string removerName, List<ulong> participantUserIds, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi có member bị remove khỏi group chat
        /// </summary>
        /// <param name="response">Response model của việc remove member</param>
        /// <param name="removerUserId">ID của user remove member</param>
        /// <param name="removerName">Tên của user remove member</param>
        /// <param name="remainingParticipantUserIds">Danh sách ID của participants còn lại trong group</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendMemberRemovedFromGroupNotificationAsync(RemoveMemberToGroupResponseModel response, ulong removerUserId, string removerName, List<ulong> remainingParticipantUserIds, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi có friend request được gửi
        /// </summary>
        /// <param name="fromUserId">ID của user gửi friend request</param>
        /// <param name="fromUserName">Tên của user gửi friend request</param>
        /// <param name="toUserId">ID của user nhận friend request</param>
        /// <param name="inviteMessage">Tin nhắn kèm theo lời mời (có thể null)</param>
        /// <param name="friendRequestCode">Mã code của friend request</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendFriendRequestNotificationAsync(ulong fromUserId, string fromUserName, ulong toUserId, string? inviteMessage, string friendRequestCode, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gửi Firebase notification khi friend request được accept
        /// </summary>
        /// <param name="fromUserId">ID của user gửi friend request ban đầu</param>
        /// <param name="accepterUserId">ID của user accept friend request</param>
        /// <param name="accepterName">Tên của user accept friend request</param>
        /// <param name="chatCode">Mã code của chat room được tạo</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Task hoàn thành</returns>
        Task SendFriendRequestAcceptedNotificationAsync(ulong fromUserId, ulong accepterUserId, string accepterName, string chatCode, CancellationToken cancellationToken = default);
    }
} 