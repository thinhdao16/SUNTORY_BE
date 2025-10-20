using AutoMapper;
using CoreV2.Application.Features.Account.Queries;
using CoreV2.Application.Features.Auth.Event;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using static Dapper.SqlMapper;

namespace CoreV2.Application.Features.Auth.Commands
{

    public class RegisterV3Command : IRequest<RegisterV3ResponseModel>
    {
        [Required(ErrorMessage = "Mail is required")]
        public required string Mail { get; set; }

        [Required(ErrorMessage = "FullName is required")]
        public required string FullName { get; set; }

        [Required(ErrorMessage = "BirthDay is required")]
        public required DateTime BirthDay { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        public required int Gender { get; set; }
        //public string? Image { get; set; }

        // Health information - optional
        public int? Height { get; set; }
        public int? Weight { get; set; }
        public List<string>? HealthDocuments { get; set; }

        public ulong? CountryId { get; set; } = 1; //Default
        public ulong? PhoneCountryId { get; set; } = 1; //Default
        public string? Phone { get; set; }

        // New health fields
        public ulong? BloodTypeId { get; set; }
        public List<ulong>? LifestyleIds { get; set; }
        public List<ulong>? HealthConditionIds { get; set; }
        public string? CustomPathology { get; set; }
        public string? CustomSurgery { get; set; }
        public List<MedicationInfoModel>? Medications { get; set; }
        public string? CustomSupplement { get; set; }
        public List<AllergyInfoModel>? Allergies { get; set; }
        public string? CustomAllergy { get; set; }

        [JsonIgnore]
        public string? IPAddress { get; set; }

        public class RegisterV3CommandHandler : IRequestHandler<RegisterV3Command, RegisterV3ResponseModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IMediator _mediator;
            private readonly IUnitOfWork _unitOfWork;
            private readonly Config _config;
            private readonly IPublisher _publisher;
            private readonly IMapper _mapper;
            private readonly IUserLifestyleRepository _userLifestyleRepository;
            private readonly IUserHealthConditionRepository _userHealthConditionRepository;
            private readonly IHealthConditionRepository _healthConditionRepository;
            private readonly IUserMedicationRepository _userMedicationRepository;
            private readonly IMedicationRepository _medicationRepository;
            private readonly IAllergyUserRepository _allergyUserRepository;
            private readonly IAllergyRepository _allergyRepository;

            public RegisterV3CommandHandler(IUserRepository userRepository,
                IMediator mediator,
                IUnitOfWork unitOfWork,
                IOptions<Config> config,
                IPublisher publisher,
                IMapper mapper,
                IUserLifestyleRepository userLifestyleRepository,
                IUserHealthConditionRepository userHealthConditionRepository,
                IHealthConditionRepository healthConditionRepository,
                IUserMedicationRepository userMedicationRepository,
                IMedicationRepository medicationRepository,
                IAllergyUserRepository allergyUserRepository,
                IAllergyRepository allergyRepository)
            {
                _userRepository = userRepository;
                _mediator = mediator;
                _unitOfWork = unitOfWork;
                _config = config.Value;
                _publisher = publisher;
                _mapper = mapper;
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

            public async Task<RegisterV3ResponseModel> Handle(RegisterV3Command command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Tìm user đã tồn tại từ bước đăng ký đơn giản
                var user = await _userRepository.GetOne(filter: u => u.Email == command.Mail, cancellationToken: cancellationToken);
                if (user == null)
                {
                    throw new Exception("User not found. Please complete simple registration first.");
                }

                if (user.Status == Convert.ToInt32(AppEnums.UserStatus.OTPEmail))
                {
                    throw new Exception($"[OTP Email] Email is unconfirmed, please confirm it first.");
                }
                else if (user.Status == Convert.ToInt32(AppEnums.UserStatus.Active))
                {
                    throw new Exception("This user is already registered");
                }
                else if (user.Status != Convert.ToInt32(AppEnums.UserStatus.ActiveSimple))
                {
                    throw new Exception("[User is not active] Please complete simple registration first.");
                }

                // Kiểm tra phone number chưa được sử dụng bởi user khác
                await _mediator.Send(new CheckExistPhoneUserQuery { Phone = command.Phone, ExcludeUserId = user.Id }, cancellationToken);

                // Bắt đầu transaction để có thể rollback khi có lỗi
                var (transactionId, transaction) = await _unitOfWork.BeginTransactionAsync(cancellationToken: cancellationToken);
                try
                {
                    // Cập nhật thông tin đầy đủ cho user
                    user.Phone = command.Phone.Trim();
                    //user.Avatar = command.Image;
                    user.Height = command.Height;
                    user.Weight = command.Weight;
                    user.HealthDocuments = command.HealthDocuments != null ? JsonSerializer.Serialize(command.HealthDocuments) : null;
                    user.FullName = command.FullName;
                    user.BirthDay = command.BirthDay;
                    user.Gender = command.Gender;
                    user.UpdateDate = dateNow;

                    // Cập nhật BloodType nếu có
                    if (command.BloodTypeId.HasValue)
                    {
                        user.BloodTypeId = command.BloodTypeId.Value;
                    }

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

                    // Xử lý Custom Pathology
                    if (!string.IsNullOrEmpty(command.CustomPathology))
                    {
                        var existingHealthCondition = await _healthConditionRepository.GetOne(
                            filter: hc => hc.Name == command.CustomPathology.Trim() && hc.HealthConditionCategoryId == Convert.ToUInt64(AppEnums.HealthConditionCategory.Pathology));

                        HealthCondition healthCondition;
                        if (existingHealthCondition != null)
                        {
                            healthCondition = existingHealthCondition;
                        }
                        else
                        {
                            healthCondition = new HealthCondition
                            {
                                Name = command.CustomPathology.Trim(),
                                HealthConditionCategoryId = Convert.ToUInt64(AppEnums.HealthConditionCategory.Pathology),
                                IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _healthConditionRepository.Add(healthCondition);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);
                        }

                        // Xóa existing UserHealthCondition cho custom pathology này nếu có
                        var existingUserHealthCondition = await _userHealthConditionRepository.GetOne(
                            filter: uhc => uhc.UserId == user.Id && uhc.HealthConditionId == healthCondition.Id);
                        if (existingUserHealthCondition != null)
                        {
                            _userHealthConditionRepository.Remove(existingUserHealthCondition);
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

                    // Xử lý Custom Surgery
                    if (!string.IsNullOrEmpty(command.CustomSurgery))
                    {
                        var existingHealthCondition = await _healthConditionRepository.GetOne(
                            filter: hc => hc.Name == command.CustomSurgery.Trim() && hc.HealthConditionCategoryId == Convert.ToUInt64(AppEnums.HealthConditionCategory.Surgery));

                        HealthCondition healthCondition;
                        if (existingHealthCondition != null)
                        {
                            healthCondition = existingHealthCondition;
                        }
                        else
                        {
                            healthCondition = new HealthCondition
                            {
                                Name = command.CustomSurgery.Trim(),
                                HealthConditionCategoryId = Convert.ToUInt64(AppEnums.HealthConditionCategory.Surgery),
                                IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _healthConditionRepository.Add(healthCondition);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);
                        }

                        // Xóa existing UserHealthCondition cho custom surgery này nếu có
                        var existingUserHealthCondition = await _userHealthConditionRepository.GetOne(
                            filter: uhc => uhc.UserId == user.Id && uhc.HealthConditionId == healthCondition.Id);
                        if (existingUserHealthCondition != null)
                        {
                            _userHealthConditionRepository.Remove(existingUserHealthCondition);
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

                    // Xử lý Medications
                    if (command.Medications != null && command.Medications.Count > 0)
                    {
                        foreach (var medicationInfo in command.Medications)
                        {
                            var medication = new Medication
                            {
                                Name = medicationInfo.Name.Trim(),
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                MedicationCategoryId = Convert.ToUInt64(AppEnums.MedicationCategory.Medicine),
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

                    // Xử lý Custom Supplement
                    if (!string.IsNullOrEmpty(command.CustomSupplement))
                    {
                        var medication = new Medication
                        {
                            Name = command.CustomSupplement.Trim(),
                            MedicationCategoryId = Convert.ToUInt64(AppEnums.MedicationCategory.Supplement),
                            IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                            Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                            CreateUser = user.Id,
                            CreateDate = dateNow
                        };
                        _medicationRepository.Add(medication);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);

                        var userMedication = new UserMedication
                        {
                            UserId = user.Id,
                            Medication = medication,
                            CreateUser = user.Id,
                            CreateDate = dateNow
                        };
                        _userMedicationRepository.Add(userMedication);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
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

                    // Xử lý Custom Allergy
                    if (!string.IsNullOrEmpty(command.CustomAllergy))
                    {
                        var existingAllergy = await _allergyRepository.GetOne(
                            filter: a => a.Name == command.CustomAllergy.Trim() && a.AllergyCategoryId == Convert.ToUInt64(AppEnums.AllergyCategory.Medicine));

                        Allergy allergy;
                        if (existingAllergy != null)
                        {
                            allergy = existingAllergy;
                        }
                        else
                        {
                            allergy = new Allergy
                            {
                                Name = command.CustomAllergy.Trim(),
                                AllergyCategoryId = Convert.ToUInt64(AppEnums.AllergyCategory.Medicine),
                                IsDefault = Convert.ToSByte(AppEnums.DefaultStatus.False),
                                Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                                CreateUser = user.Id,
                                CreateDate = dateNow
                            };
                            _allergyRepository.Add(allergy);
                            await _unitOfWork.SaveChangesAsync(cancellationToken);
                        }

                        // Xóa existing AllergyUser cho custom allergy này nếu có
                        var existingAllergyUser = await _allergyUserRepository.GetOne(
                            filter: au => au.UserId == user.Id && au.AllergyId == allergy.Id);
                        if (existingAllergyUser != null)
                        {
                            _allergyUserRepository.Remove(existingAllergyUser);
                        }

                        var allergyUser = new AllergyUser
                        {
                            UserId = user.Id,
                            AllergyId = allergy.Id,
                            SeverityId = 1, // Default severity, có thể cần điều chỉnh
                            CreateUser = user.Id,
                            CreateDate = dateNow
                        };
                        _allergyUserRepository.Add(allergyUser);
                    }

                    // Cập nhật thông tin organization
                    var organization = user.OrganizationUserUsers?.FirstOrDefault()?.Organization;
                    if (organization != null)
                    {
                        organization.Phone = command.Phone;
                        organization.PhoneCountryId = command.PhoneCountryId;
                        organization.CountryId = command.CountryId;
                        organization.UpdateDate = dateNow;
                    }

                    user.Status = Convert.ToInt32(AppEnums.UserStatus.Active);

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Commit transaction nếu mọi thứ thành công
                    await _unitOfWork.CommitTransactionAsync(transactionId, cancellationToken);

                    // Generate authentication token giống AcceptOTPCommand
                    var authentication = await _mediator.Send(new GenerateAuthenticationQuery
                    {
                        User = user,
                    }, cancellationToken);

                    await _publisher.Publish(new LoginSuccessEvent
                    {
                        Token = authentication.Token,
                        RefreshToken = authentication.RefreshToken,
                        IPAddress = command.IPAddress,
                        UserId = user.Id,
                    }, cancellationToken);

                    var accountModel = _mapper.Map<AccountModel>(user);

                    return new RegisterV3ResponseModel
                    {
                        Account = accountModel,
                        Token = authentication.Token ?? "",
                        RefreshToken = authentication.RefreshToken ?? "",
                    };
                }
                catch (Exception ex)
                {
                    // Rollback transaction nếu có lỗi
                    await _unitOfWork.RollbackTransactionAsync(transactionId, cancellationToken);

                    // Re-throw exception để caller có thể xử lý
                    throw new Exception($"Register not success: {ex.Message}", ex);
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

