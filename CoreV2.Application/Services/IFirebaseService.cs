using CoreV2.Domain.Models.Firebase;

namespace CoreV2.Application.Services
{
    public interface IFirebaseService
    {
        /// <summary>
        /// Gửi notification đến một device cụ thể
        /// </summary>
        Task<FirebaseResponseModel> SendToDeviceAsync(string firebaseToken, FirebaseNotificationModel notification, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gửi notification đến nhiều devices
        /// </summary>
        Task<FirebaseResponseModel> SendToMultipleDevicesAsync(List<string> firebaseTokens, FirebaseNotificationModel notification, CancellationToken cancellationToken = default);
    }
}