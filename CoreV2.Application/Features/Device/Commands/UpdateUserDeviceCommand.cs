using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Device.Commands
{
    public class UpdateUserDeviceCommand : BaseFields, IRequest<CoreV2.Domain.Entities.Device>
    {
        [Required]
        public string DeviceId { get; set; } = string.Empty;

        public string? FirebaseToken { get; set; }

        public class UpdateUserDeviceCommandHandler : IRequestHandler<UpdateUserDeviceCommand, CoreV2.Domain.Entities.Device>
        {
            private readonly IDeviceRepository _deviceRepository;
            private readonly IUnitOfWork _unitOfWork;

            public UpdateUserDeviceCommandHandler(
                IDeviceRepository deviceRepository,
                IUnitOfWork unitOfWork)
            {
                _deviceRepository = deviceRepository;
                _unitOfWork = unitOfWork;
            }

            public async Task<CoreV2.Domain.Entities.Device> Handle(UpdateUserDeviceCommand command, CancellationToken cancellationToken)
            {
                // Kiểm tra xem device của user hiện tại đã tồn tại chưa
                var existingDevice = await _deviceRepository.GetOne(
                    filter: d => d.UserId == command.UserId && 
                                d.DeviceId == command.DeviceId &&
                                d.Status != Convert.ToInt32(AppEnums.NormalStatus.Remove),
                    cancellationToken: cancellationToken);

                if (existingDevice != null)
                {
                    // Nếu device đã tồn tại, cập nhật thông tin
                    existingDevice.IsOnline = 1;
                    existingDevice.IsLogout = 0;
                    existingDevice.LastOnlineDate = DateTime.UtcNow;
                    existingDevice.UpdateDate = DateTime.UtcNow;
                    existingDevice.UpdateUser = command.UserId;
                    
                    if (!string.IsNullOrEmpty(command.FirebaseToken))
                    {
                        existingDevice.FirebaseToken = command.FirebaseToken;
                    }

                    _deviceRepository.Update(existingDevice);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    
                    return existingDevice;
                }

                // Tạo device mới nếu chưa có
                var newDevice = new CoreV2.Domain.Entities.Device
                {
                    UserId = command.UserId,
                    DeviceId = command.DeviceId,
                    FirebaseToken = command.FirebaseToken,
                    SignalRconnectionId = command.DeviceId,
                    IsOnline = 1,
                    IsLogout = 0,
                    LastOnlineDate = DateTime.UtcNow,
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = DateTime.UtcNow,
                    CreateUser = command.UserId
                };

                _deviceRepository.Add(newDevice);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return newDevice;
            }
        }
    }
} 