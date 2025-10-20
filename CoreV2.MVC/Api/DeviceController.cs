using Asp.Versioning;
using CoreV2.Application.Features.Device.Commands;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [ControllerName("device")]
    [Authorize]
    public class DeviceController : BaseV1Controller
    {
        [HttpDelete("{deviceId}")]
        public async Task<ActionResult> DeleteDevice(string deviceId, CancellationToken cancellationToken)
        {
            var command = new DeleteDeviceCommand
            {
                DeviceId = deviceId
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<bool>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }

        [HttpPut("{deviceId}/online-status")]
        public async Task<ActionResult> UpdateOnlineStatus(string deviceId, [FromBody] UpdateDeviceOnlineStatusRequest request, CancellationToken cancellationToken)
        {
            var command = new UpdateDeviceOnlineStatusCommand
            {
                DeviceId = deviceId,
                IsOnline = request.IsOnline
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<bool>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }

        [HttpPut("update-new-device")]
        public async Task<ActionResult> UpdateUserDevice([FromBody] UpdateUserDeviceRequest request, CancellationToken cancellationToken)
        {
            var command = new UpdateUserDeviceCommand
            {
                DeviceId = request.DeviceId,
                FirebaseToken = request.FirebaseToken
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<CoreV2.Domain.Entities.Device>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
            });
        }
    }

    public class UpdateDeviceOnlineStatusRequest
    {
        public bool IsOnline { get; set; }
    }

    public class UpdateUserDeviceRequest
    {
        public string DeviceId { get; set; } = string.Empty;
        public string? FirebaseToken { get; set; }
    }
} 