using CoreV2.Domain.Models.Chat;

namespace CoreV2.Application.Services
{
    public interface ILatestMessageService
    {
        /// <summary>
        /// Lưu latest message cho một room chat
        /// </summary>
        Task<bool> SaveLatestMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy latest message của một room chat
        /// </summary>
        Task<ChatMessageListModel?> GetLatestMessageAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cập nhật latest message cho một room chat
        /// </summary>
        Task<bool> UpdateLatestMessageAsync(string chatCode, ChatMessageListModel message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xóa latest message của một room chat
        /// </summary>
        Task<bool> DeleteLatestMessageAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Kiểm tra xem latest message có tồn tại không
        /// </summary>
        Task<bool> LatestMessageExistsAsync(string chatCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy latest message ID của một room chat
        /// </summary>
        Task<ulong?> GetLatestMessageIdAsync(string chatCode, CancellationToken cancellationToken = default);
    }
} 