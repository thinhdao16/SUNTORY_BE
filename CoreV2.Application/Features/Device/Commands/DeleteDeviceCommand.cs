using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Device.Commands
{
    public class DeleteDeviceCommand : BaseFields, IRequest<bool>
    {
        [Required]
        public string DeviceId { get; set; }

        public class DeleteDeviceCommandHandler : IRequestHandler<DeleteDeviceCommand, bool>
        {
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;

            public DeleteDeviceCommandHandler(
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork)
            {
                _deviceRepository = deviceRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<bool> Handle(DeleteDeviceCommand command, CancellationToken cancellationToken)
            {
                var device = await _deviceRepository.GetOne(
                    filter: d => d.DeviceId == command.DeviceId && d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    cancellationToken: cancellationToken);

                if (device == null)
                {
                    throw new Exception("Device not found or already deleted");
                }

                if (device.UserId != command.UserId)
                {
                    throw new Exception("You are not allowed to delete this device");
                }

                // Soft delete
                device.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                device.DeleteDate = DateTime.UtcNow;
                device.DeleteUser = command.UserId;

                _deviceRepository.Update(device);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return true;
            }
        }
    }
} 