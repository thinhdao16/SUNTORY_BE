using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Device.Commands
{
    public class LogoutDeviceCommand : BaseFields, IRequest<bool>
    {
        [Required]
        public string DeviceId { get; set; } = string.Empty;

        [Required]
        public ulong UserId { get; set; }

        public class LogoutDeviceCommandHandler : IRequestHandler<LogoutDeviceCommand, bool>
        {
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;

            public LogoutDeviceCommandHandler(
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork)
            {
                _deviceRepository = deviceRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<bool> Handle(LogoutDeviceCommand command, CancellationToken cancellationToken)
            {
                var device = await _deviceRepository.GetOne(
                    filter: d => d.UserId == command.UserId && 
                                d.DeviceId == command.DeviceId &&
                                d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    cancellationToken: cancellationToken);

                if (device == null)
                {
                    throw new Exception("Device not found");
                }

                device.IsLogout = 1;
                device.IsOnline = 0;
                device.FirebaseToken = null; // Xóa FirebaseToken khi logout
                device.SignalRconnectionId = null; // Xóa SignalR connection ID khi logout
                device.LastLogoutDate = DateTime.UtcNow;
                device.UpdateDate = DateTime.UtcNow;
                device.UpdateUser = command.UserId;

                _deviceRepository.Update(device);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return true;
            }
        }
    }
} 