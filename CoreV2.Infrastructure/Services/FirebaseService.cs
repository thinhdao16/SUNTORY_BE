using CoreV2.Application.Services;
using Microsoft.Extensions.Logging;
using FirebaseAdmin.Messaging;
using CoreV2.Domain.Models.Firebase;

namespace CoreV2.Infrastructure.Services
{
    public class FirebaseService : IFirebaseService
    {
        private readonly ILogger<FirebaseService> _logger;
        private readonly FirebaseMessaging _firebaseMessaging;

        public FirebaseService(ILogger<FirebaseService> logger, FirebaseMessaging firebaseMessaging)
        {
            _logger = logger;
            _firebaseMessaging = firebaseMessaging;
        }

        public async Task<FirebaseResponseModel> SendToDeviceAsync(string firebaseToken, FirebaseNotificationModel notification, CancellationToken cancellationToken = default)
        {
            try
            {
                // Create message with notification and data
                var message = new Message()
                {
                    Token = firebaseToken,
                    Notification = new Notification()
                    {
                        Title = notification.Title ?? "",
                        Body = notification.Body ?? "",
                        ImageUrl = Uri.TryCreate(notification.ImageUrl, UriKind.Absolute, out var uriResult) 
                            ? uriResult.ToString() 
                            : null
                    },
                    Data = notification.Data ?? new Dictionary<string, string>()
                };

                // Send notification
                var response = await _firebaseMessaging.SendAsync(message, cancellationToken);

                // Firebase.SendAsync always returns a string (message ID) if successful
                _logger.LogInformation("Firebase notification sent successfully. MessageId: {MessageId}", response);
                
                return new FirebaseResponseModel()
                {
                    IsSuccess = true,
                    Message = "Notification sent successfully",
                    SuccessCount = 1,
                    FailureCount = 0,
                    FailedTokens = new List<string>(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to device {Token}", firebaseToken);
                return new FirebaseResponseModel()
                {
                    IsSuccess = false,
                    Message = $"Failed to send notification: {ex.Message}",
                    SuccessCount = 0,
                    FailureCount = 1,
                    FailedTokens = new List<string> { firebaseToken }
                };
            }
        }

        public async Task<FirebaseResponseModel> SendToMultipleDevicesAsync(List<string> firebaseTokens, FirebaseNotificationModel notification, CancellationToken cancellationToken = default)
        {
            try
            {
                // Create message with notification and data
                var message = new MulticastMessage()
                {
                    Tokens = firebaseTokens,
                    Notification = new Notification()
                    {
                        Title = notification.Title ?? "",
                        Body = notification.Body ?? "",
                        ImageUrl = Uri.TryCreate(notification.ImageUrl, UriKind.Absolute, out var uriResult) 
                            ? uriResult.ToString() 
                            : null
                    },
                    Data = notification.Data ?? new Dictionary<string, string>()
                };

                // Send notification
                var response = await _firebaseMessaging.SendEachForMulticastAsync(message, cancellationToken);

                _logger.LogInformation("Firebase multicast notification sent. Success: {SuccessCount}, Failure: {FailureCount}", 
                    response.SuccessCount, response.FailureCount);

                // Return success response
                return new FirebaseResponseModel()
                {
                    IsSuccess = response.SuccessCount > 0,
                    Message = $"Notifications sent. Success: {response.SuccessCount}, Failure: {response.FailureCount}",
                    SuccessCount = response.SuccessCount,
                    FailureCount = response.FailureCount,
                    FailedTokens = response.Responses?.Where(r => !r.IsSuccess).Select(r => r.MessageId).ToList() ?? new List<string>()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to multiple devices");
                return new FirebaseResponseModel()
                {
                    IsSuccess = false,
                    Message = $"Failed to send notifications: {ex.Message}",
                    SuccessCount = 0,
                    FailureCount = firebaseTokens.Count,
                    FailedTokens = firebaseTokens
                };
            }
        }
    }
}