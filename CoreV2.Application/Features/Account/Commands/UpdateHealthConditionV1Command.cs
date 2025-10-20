using MediatR;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using Microsoft.EntityFrameworkCore;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Entities;

namespace CoreV2.Application.Features.Account.Commands
{

    public class UpdateHealthConditionV1Command : BaseFields, IRequest<bool>
    {
        public List<CustomAllergyHealthConditionModel>? Allergies { get; set; }
        public ulong? LifestyleId { get; set; }


        public class UpdateHealthConditionV1CommandHandler : IRequestHandler<UpdateHealthConditionV1Command, bool>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IUserLifestyleRepository _userLifestyleRepository;
            private readonly IUserHealthConditionRepository _userHealthConditionRepository;
            private readonly IUserMedicationRepository _userMedicationRepository;
            private readonly IMedicationRepository _medicationRepository;
            private readonly IAllergyUserRepository _allergyUserRepository;
            private readonly IAllergyRepository _allergyRepository;

            public UpdateHealthConditionV1CommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork, IUserLifestyleRepository userLifestyleRepository, IUserHealthConditionRepository userHealthConditionRepository, IUserMedicationRepository userMedicationRepository, IMedicationRepository medicationRepository, IAllergyUserRepository allergyUserRepository, IAllergyRepository allergyRepository)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _userLifestyleRepository = userLifestyleRepository;
                _userHealthConditionRepository = userHealthConditionRepository;
                _userMedicationRepository = userMedicationRepository;
                _medicationRepository = medicationRepository;
                _allergyUserRepository = allergyUserRepository;
                _allergyRepository = allergyRepository;
            }

            private async Task ClearExistingHealthData(ulong userId, CancellationToken cancellationToken)
            {
                // Xóa tất cả UserLifestyle cũ
                var existingLifestyles = await _userLifestyleRepository
                    .Get(filter: ul => ul.UserId == userId)
                    .ToListAsync(cancellationToken);
                if (existingLifestyles.Any())
                {
                    foreach (var lifestyle in existingLifestyles)
                    {
                        _userLifestyleRepository.Remove(lifestyle);
                    }
                }

                // Xóa tất cả AllergyUser cũ
                var existingAllergyUsers = await _allergyUserRepository
                    .Get(filter: au => au.UserId == userId)
                    .ToListAsync(cancellationToken);
                if (existingAllergyUsers.Any())
                {
                    foreach (var allergyUser in existingAllergyUsers)
                    {
                        _allergyUserRepository.Remove(allergyUser);
                    }
                }

                // Lưu thay đổi để xóa dữ liệu cũ
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            public async Task<bool> Handle(UpdateHealthConditionV1Command command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var user = await _userRepository.GetOne(x => x.Id == command.UserId, cancellationToken: cancellationToken);
                if (user == null)
                {
                    throw new Exception("User not found");
                }

                // Bắt đầu transaction để có thể rollback khi có lỗi
                var (transactionId, transaction) = await _unitOfWork.BeginTransactionAsync(cancellationToken: cancellationToken);
                try
                {   
                    user.UpdateDate = dateNow;
                    user.UpdateUser = command.UserId;
                    // Xóa tất cả thông tin sức khỏe cũ của user trước khi thêm mới
                    await ClearExistingHealthData(user.Id, cancellationToken);
                    // Xử lý Lifestyle
                    if (command.LifestyleId != null)
                    {
                        var userLifestyle = new UserLifestyle
                        {
                            UserId = user.Id,
                            LifestyleId = command.LifestyleId.Value,
                            CreateUser = user.Id,
                            CreateDate = dateNow
                        };
                        _userLifestyleRepository.Add(userLifestyle);
                    }

                    // Xử lý Allergies
                    if (command.Allergies != null && command.Allergies.Count > 0)
                    {
                        foreach (var allergyInfo in command.Allergies)
                        {
                            if (allergyInfo.AllergyId > 0)
                            {
                                var allergyUser = new AllergyUser
                                {
                                    UserId = user.Id,
                                    AllergyId = allergyInfo.AllergyId.Value,
                                    SeverityId = allergyInfo.SeverityId == 0 ? Convert.ToUInt64(AppEnums.SeverityAllergy.Mild) : allergyInfo.SeverityId,
                                    CreateUser = user.Id,
                                    CreateDate = dateNow
                                };
                                _allergyUserRepository.Add(allergyUser);
                            }
                            else
                            {
                                var allergy = new Allergy
                                {
                                    Name = allergyInfo.Name.Trim(),
                                    AllergyCategoryId = Convert.ToUInt64(AppEnums.AllergyCategory.Order),
                                    IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                    CreateUser = user.Id,
                                    CreateDate = dateNow
                                };
                                _allergyRepository.Add(allergy);
                                await _unitOfWork.SaveChangesAsync(cancellationToken);

                                var allergyUser = new AllergyUser
                                {
                                    UserId = user.Id,
                                    AllergyId = allergy.Id,
                                    SeverityId = allergyInfo.SeverityId == 0 ? Convert.ToUInt64(AppEnums.SeverityAllergy.Mild) : allergyInfo.SeverityId,
                                    CreateUser = user.Id,
                                    CreateDate = dateNow
                                };
                                _allergyUserRepository.Add(allergyUser);
                            }
                        }
                    }

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Commit transaction nếu mọi thứ thành công
                    await _unitOfWork.CommitTransactionAsync(transactionId, cancellationToken);

                    return true;
                }
                catch (Exception ex)
                {
                    // Rollback transaction nếu có lỗi
                    await _unitOfWork.RollbackTransactionAsync(transactionId, cancellationToken);

                    // Re-throw exception để caller có thể xử lý
                    throw new Exception($"Update account not success: {ex.Message}", ex);
                }
                finally
                {
                    // Dispose transaction
                    transaction?.Dispose();
                }
            }
        }
    }
}