
namespace CoreV2.Application.Services
{
    public interface ISignalRHubContext
    {
        /// <summary>
        /// Gửi thông báo đến tất cả client trong group
        /// </summary>
        Task SendToGroupAsync(string groupName, string method, object data, CancellationToken cancellationToken = default);
    }
} 