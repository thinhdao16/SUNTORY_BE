using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoreV2.Application.Features.Account.Commands
{
    public class UpdateAccountV3Command : BaseFields, IRequest<AccountModel>
    {
        // New health fields
        public ulong? BloodTypeId { get; set; }
        public List<ulong>? LifestyleIds { get; set; }
        public List<ulong>? HealthConditionIds { get; set; }
        public List<CustomHealthConditionInfoModel>? CustomHealthConditions { get; set; }
        public List<MedicationInfoModel>? CustomMedications { get; set; }
        public List<AllergyInfoModel>? Allergies { get; set; }
        public List<CustomAllergyInfoModel>? CustomAllergies { get; set; }

        public class UpdateAccountV3CommandHandler : IRequestHandler<UpdateAccountV3Command, AccountModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IMediator _mediator;
            private readonly IUserLifestyleRepository _userLifestyleRepository;
            private readonly IUserHealthConditionRepository _userHealthConditionRepository;
            private readonly IHealthConditionRepository _healthConditionRepository;
            private readonly IUserMedicationRepository _userMedicationRepository;
            private readonly IMedicationRepository _medicationRepository;
            private readonly IAllergyUserRepository _allergyUserRepository;
            private readonly IAllergyRepository _allergyRepository;

            public UpdateAccountV3CommandHandler(IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IMediator mediator,
                IUserLifestyleRepository userLifestyleRepository,
                IUserHealthConditionRepository userHealthConditionRepository,
                IHealthConditionRepository healthConditionRepository,
                IUserMedicationRepository userMedicationRepository,
                IMedicationRepository medicationRepository,
                IAllergyUserRepository allergyUserRepository,
                IAllergyRepository allergyRepository)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _mediator = mediator;
                _userLifestyleRepository = userLifestyleRepository;
                _userHealthConditionRepository = userHealthConditionRepository;
                _healthConditionRepository = healthConditionRepository;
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

                // Xóa tất cả UserHealthCondition cũ
                var existingHealthConditions = await _userHealthConditionRepository
                    .Get(filter: uhc => uhc.UserId == userId)
                    .ToListAsync(cancellationToken);
                if (existingHealthConditions.Any())
                {
                    foreach (var healthCondition in existingHealthConditions)
                    {
                        _userHealthConditionRepository.Remove(healthCondition);
                    }
                }

                // Xóa tất cả UserMedication cũ
                var existingUserMedications = await _userMedicationRepository
                    .Get(filter: um => um.UserId == userId)
                    .ToListAsync(cancellationToken);
                if (existingUserMedications.Any())
                {
                    foreach (var userMedication in existingUserMedications)
                    {
                        _userMedicationRepository.Remove(userMedication);
                    }
                }

                // Xóa tất cả Medication do user này tạo
                var existingMedications = await _medicationRepository
                    .Get(filter: m => m.CreateUser == userId)
                    .ToListAsync(cancellationToken);
                if (existingMedications.Any())
                {
                    foreach (var medication in existingMedications)
                    {
                        _medicationRepository.Remove(medication);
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

                // Xóa tất cả Allergy custom do user này tạo
                var existingAllergies = await _allergyRepository
                    .Get(filter: a => a.CreateUser == userId && a.IsDefault == Convert.ToSByte(AppEnums.DefaultStatus.False))
                    .ToListAsync(cancellationToken);
                if (existingAllergies.Any())
                {
                    foreach (var allergy in existingAllergies)
                    {
                        _allergyRepository.Remove(allergy);
                    }
                }

                // Xóa tất cả HealthCondition custom do user này tạo
                var existingHealthConditionsCustom = await _healthConditionRepository
                    .Get(filter: hc => hc.CreateUser == userId && hc.IsDefault == Convert.ToSByte(AppEnums.DefaultStatus.False))
                    .ToListAsync(cancellationToken);
                if (existingHealthConditionsCustom.Any())
                {
                    foreach (var healthCondition in existingHealthConditionsCustom)
                    {
                        _healthConditionRepository.Remove(healthCondition);
                    }
                }

                // Lưu thay đổi để xóa dữ liệu cũ
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            public async Task<AccountModel> Handle(UpdateAccountV3Command command, CancellationToken cancellationToken)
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
                    // Cập nhật BloodType nếu có
                    if (command.BloodTypeId.HasValue)
                    {
                        user.BloodTypeId = command.BloodTypeId.Value;
                    }

                    user.UpdateDate = dateNow;
                    user.UpdateUser = command.UserId;

                    // Xóa tất cả thông tin sức khỏe cũ của user trước khi thêm mới
                    await ClearExistingHealthData(user.Id, cancellationToken);

                    // Xử lý Lifestyle
                    if (command.LifestyleIds != null && command.LifestyleIds.Count > 0)
                    {
                        foreach (var lifestyleId in command.LifestyleIds)
                        {
                            var userLifestyle = new UserLifestyle
                            {
                                UserId = user.Id,
                                LifestyleId = lifestyleId,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _userLifestyleRepository.Add(userLifestyle);
                        }
                    }

                    // Xử lý HealthCondition
                    if (command.HealthConditionIds != null && command.HealthConditionIds.Count > 0)
                    {
                        foreach (var healthConditionId in command.HealthConditionIds)
                        {
                            var userHealthCondition = new UserHealthCondition
                            {
                                UserId = user.Id,
                                HealthConditionId = healthConditionId,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _userHealthConditionRepository.Add(userHealthCondition);
                        }
                    }

                    // Xử lý Custom HealthCondition
                    if (command.CustomHealthConditions != null && command.CustomHealthConditions.Count > 0)
                    {
                        foreach (var pathologyInfo in command.CustomHealthConditions)
                        {
                            var existingHealthCondition = await _healthConditionRepository.GetOne(
                                filter: hc => hc.Name == pathologyInfo.Name.Trim() && hc.HealthConditionCategoryId == pathologyInfo.HealthConditionCategoryId);

                            HealthCondition healthCondition;
                            if (existingHealthCondition != null)
                            {
                                healthCondition = existingHealthCondition;
                            }
                            else
                            {
                                healthCondition = new HealthCondition
                                {
                                    Name = pathologyInfo.Name.Trim(),
                                    HealthConditionCategoryId = pathologyInfo.HealthConditionCategoryId,
                                    IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                    CreateUser = user.Id,
                                    CreateDate = dateNow
                                };
                                _healthConditionRepository.Add(healthCondition);
                                await _unitOfWork.SaveChangesAsync(cancellationToken);
                            }

                            var userHealthCondition = new UserHealthCondition
                            {
                                UserId = user.Id,
                                HealthConditionId = healthCondition.Id,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _userHealthConditionRepository.Add(userHealthCondition);
                        }
                    }

                    // Xử lý Medications
                    if (command.CustomMedications != null && command.CustomMedications.Count > 0)
                    {
                        foreach (var medicationInfo in command.CustomMedications)
                        {
                            var medication = new Medication
                            {
                                Name = medicationInfo.Name.Trim(),
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                MedicationCategoryId = medicationInfo.MedicationCategoryId ?? Convert.ToUInt64(AppEnums.MedicationCategory.Medicine),
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _medicationRepository.Add(medication);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);

                            var userMedication = new UserMedication
                            {
                                UserId = user.Id,
                                MedicationId = medication.Id,
                                Dosage = medicationInfo.Dosage,
                                MedicationFrequencyId = medicationInfo.MedicationFrequencyId ?? 1,
                                MedicationTimeId = medicationInfo.MedicationTimeId ?? 1,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _userMedicationRepository.Add(userMedication);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);
                        }
                    }

                    // Xử lý Allergies
                    if (command.Allergies != null && command.Allergies.Count > 0)
                    {
                        foreach (var allergyInfo in command.Allergies)
                        {
                            var allergyUser = new AllergyUser
                            {
                                UserId = user.Id,
                                AllergyId = allergyInfo.AllergyId,
                                SeverityId = allergyInfo.SeverityId,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _allergyUserRepository.Add(allergyUser);
                        }
                    }

                    // Xử lý Custom Allergies
                    if (command.CustomAllergies != null && command.CustomAllergies.Count > 0)
                    {
                        foreach (var allergyInfo in command.CustomAllergies)
                        {
                            var allergy = new Allergy
                            {
                                Name = allergyInfo.Name.Trim(),
                                AllergyCategoryId = allergyInfo.AllergyCategoryId,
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
                                SeverityId = allergyInfo.SeverityId,
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _allergyUserRepository.Add(allergyUser);
                        }
                    }

                    // Update organization information if CountryId or PhoneCountryId is provided
                    //if (command.CountryId.HasValue || command.PhoneCountryId.HasValue || !string.IsNullOrEmpty(command.Address))
                    //{
                    //    var organization = user.OrganizationUserUsers?.FirstOrDefault()?.Organization;
                    //    if (organization != null)
                    //    {
                    //        if (command.CountryId.HasValue)
                    //            organization.CountryId = command.CountryId.Value;

                    //        if (command.PhoneCountryId.HasValue)
                    //            organization.PhoneCountryId = command.PhoneCountryId.Value;

                    //        if (!string.IsNullOrEmpty(command.Address))
                    //            organization.Address = command.Address;

                    //        if (!string.IsNullOrEmpty(command.Phone))
                    //            organization.Phone = command.Phone.Trim();

                    //        organization.UpdateDate = dateNow;
                    //    }
                    //}

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Commit transaction nếu mọi thứ thành công
                    await _unitOfWork.CommitTransactionAsync(transactionId, cancellationToken);

                    return _mapper.Map<AccountModel>(user);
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