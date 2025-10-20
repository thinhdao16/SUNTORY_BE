using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Device.Commands
{
    public class UpdateDeviceOnlineStatusCommand : BaseFields, IRequest<bool>
    {
        [Required]
        public string DeviceId { get; set; }

        [Required]
        public bool IsOnline { get; set; }

        public class UpdateDeviceOnlineStatusCommandHandler : IRequestHandler<UpdateDeviceOnlineStatusCommand, bool>
        {
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;

            public UpdateDeviceOnlineStatusCommandHandler(
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork)
            {
                _deviceRepository = deviceRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<bool> Handle(UpdateDeviceOnlineStatusCommand command, CancellationToken cancellationToken)
            {
                var device = await _deviceRepository.GetOne(
                    filter: d => d.DeviceId == command.DeviceId && d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    cancellationToken: cancellationToken);

                if (device == null)
                {
                    throw new Exception("Device not found");
                }

                device.IsOnline = (sbyte)(command.IsOnline ? 1 : 0);
                device.LastOnlineDate = command.IsOnline ? DateTime.UtcNow : device.LastOnlineDate;
                device.UpdateDate = DateTime.UtcNow;
                device.UpdateUser = command.UserId;

                _deviceRepository.Update(device);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return true;
            }
        }
    }
} 