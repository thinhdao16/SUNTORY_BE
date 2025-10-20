using Asp.Versioning;
using CoreV2.Application.Services;
using CoreV2.Domain.Models.Firebase;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("firebase")]
    public class FirebaseController : BaseV1Controller
    {
        private readonly IFirebaseService _firebaseService;

        public FirebaseController(IFirebaseService firebaseService)
        {
            _firebaseService = firebaseService;
        }

        /// <summary>
        /// Gửi notification đến một device cụ thể
        /// </summary>
        /// <param name="request">Thông tin notification và token</param>
        /// <returns>Kết quả gửi notification</returns>
        [HttpPost("send-to-device")]
        public async Task<ActionResult<FirebaseResponseModel>> SendToDevice([FromBody] SendToDeviceRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.FirebaseToken))
                {
                    return BadRequest("Firebase token is required");
                }

                if (request.Notification == null)
                {
                    return BadRequest("Notification is required");
                }

                var result = await _firebaseService.SendToDeviceAsync(
                    request.FirebaseToken, 
                    request.Notification, 
                    CancellationToken.None);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error sending notification", message = ex.Message });
            }
        }

        /// <summary>
        /// Gửi notification đến nhiều devices
        /// </summary>
        /// <param name="request">Thông tin notification và danh sách tokens</param>
        /// <returns>Kết quả gửi notification</returns>
        [HttpPost("send-to-multiple-devices")]
        public async Task<ActionResult<FirebaseResponseModel>> SendToMultipleDevices([FromBody] SendToMultipleDevicesRequest request)
        {
            try
            {
                if (request.FirebaseTokens == null || !request.FirebaseTokens.Any())
                {
                    return BadRequest("Firebase tokens is required");
                }

                if (request.Notification == null)
                {
                    return BadRequest("Notification is required");
                }

                var result = await _firebaseService.SendToMultipleDevicesAsync(
                    request.FirebaseTokens, 
                    request.Notification, 
                    CancellationToken.None);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error sending notification", message = ex.Message });
            }
        }
    }

    /// <summary>
    /// Request model để gửi notification đến một device
    /// </summary>
    public class SendToDeviceRequest
    {
        public string FirebaseToken { get; set; } = string.Empty;
        public FirebaseNotificationModel Notification { get; set; } = new();
    }

    /// <summary>
    /// Request model để gửi notification đến nhiều devices
    /// </summary>
    public class SendToMultipleDevicesRequest
    {
        public List<string> FirebaseTokens { get; set; } = new();
        public FirebaseNotificationModel Notification { get; set; } = new();
    }
} 