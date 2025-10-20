using CoreV2.Application.Services;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Models.Chat;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using static CoreV2.Domain.Constants.AppEnums;
using CoreV2.Domain.Entities;
using CoreV2.Application.Helpers;
using CoreV2.Application.Models.Common;

namespace CoreV2.Application.Features.HealthSupport.Commands
{
    public class HealthAnalysisSupportCommand : IRequest<string>
    {
        public string UserMessage { get; set; } = string.Empty;
        public List<MediaCreateChatModel>? Files { get; set; }
        public ulong UserId { get; set; }
        public string Language { get; set; }
        public ChatInfo? ChatInfo { get; set; }

        public class HealthAnalysisSupportCommandHandler : IRequestHandler<HealthAnalysisSupportCommand, string>
        {
            private readonly IHealthAnalysisSupportService _healthAnalysisSupportService;
            private readonly IUserRepository _userRepository;
            private readonly IAllergyUserRepository _allergyUserRepository;
            private readonly IUserLifestyleRepository _userLifestyleRepository;
            private readonly IUserMedicationRepository _userMedicationRepository;
            private readonly IUserHealthConditionRepository _userHealthConditionRepository;
            private readonly IChatInfoRepository _chatInfoRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly HttpClient _httpClient;
            private readonly IConfiguration _configuration;
            private readonly Config _config;
            private readonly ILogger<HealthAnalysisSupportCommandHandler> _logger;
            private readonly ISessionService _sessionService;
            private readonly IOptions<LLMConfiguration> _llmConfig;
            private readonly UrlHelper _urlHelper;
            public HealthAnalysisSupportCommandHandler(
                IHealthAnalysisSupportService healthAnalysisSupportService,
                IUserRepository userRepository,
                IAllergyUserRepository allergyUserRepository,
                IUserLifestyleRepository userLifestyleRepository,
                IUserMedicationRepository userMedicationRepository,
                IUserHealthConditionRepository userHealthConditionRepository,
                IChatInfoRepository chatInfoRepository,
                IUnitOfWork unitOfWork,
                HttpClient httpClient,
                IConfiguration configuration,
                IOptions<Config> config,
                ISessionService sessionService,
                ILogger<HealthAnalysisSupportCommandHandler> logger,
                IOptions<LLMConfiguration> llmConfig,
                UrlHelper urlHelper)
            {
                _healthAnalysisSupportService = healthAnalysisSupportService;
                _userRepository = userRepository;
                _allergyUserRepository = allergyUserRepository;
                _userLifestyleRepository = userLifestyleRepository;
                _userMedicationRepository = userMedicationRepository;
                _userHealthConditionRepository = userHealthConditionRepository;
                _chatInfoRepository = chatInfoRepository;
                _unitOfWork = unitOfWork;
                _httpClient = httpClient;
                _configuration = configuration;
                _config = config.Value;
                _logger = logger;
                _sessionService = sessionService;
                _llmConfig = llmConfig;
                _urlHelper = urlHelper;
                // Thiết lập timeout cho HttpClient - mặc định 5 phút (300 giây)
                var timeoutSeconds = _configuration.GetValue<int>("LLM:TimeoutSeconds", 300);
                _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            }

            public async Task<string> Handle(HealthAnalysisSupportCommand request, CancellationToken cancellationToken)
            {
                try
                {
                    var healthAnalysisRequest = await CreateHealthAnalysisSupportRequestAsync(request, cancellationToken);
                    var analysis = await _healthAnalysisSupportService.GetHealthAnalysisAsync(healthAnalysisRequest, cancellationToken);
                    
                    return analysis;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing HealthAnalysis support request for user {UserId}", request.UserId);
                    return "An error occurred while processing the health support request. Please try again later.";
                }
            }

            private async Task<HealthAnalysisSupportRequestModel> CreateHealthAnalysisSupportRequestAsync(HealthAnalysisSupportCommand command, CancellationToken cancellationToken)
            {
                string sessionId = "4856434e-ae34-4afd-bd42-e8ebebab78d6"; // Default fallback

                if (command.ChatInfo != null)
                {
                    if (!string.IsNullOrEmpty(command.ChatInfo.SessionChatId))
                    {
                        sessionId = command.ChatInfo.SessionChatId;
                    }
                    else
                    {
                        // Tạo session mới và cập nhật vào ChatInfo
                        sessionId = await _sessionService.CreateNewSessionAsync(command.ChatInfo.Code, cancellationToken);
                        if (!string.IsNullOrEmpty(sessionId))
                        {
                            command.ChatInfo.SessionChatId = sessionId;
                            command.ChatInfo.UpdateDate = DateTime.Now;
                            command.ChatInfo.UpdateUser = command.UserId;

                            // Update ChatInfo với SessionChatId mới
                            // Với việc đã lưu ChatInfo trước trong CreateChatCommand, Id sẽ luôn > 0
                            if (command.ChatInfo.Id > 0)
                            {
                                _chatInfoRepository.Update(command.ChatInfo);
                                await _unitOfWork.SaveChangesAsync(cancellationToken);

                                _logger.LogInformation("Updated ChatInfo {ChatCode} with new SessionChatId {SessionId}", command.ChatInfo.Code, sessionId);
                            }
                            else
                            {
                                _logger.LogWarning("ChatInfo {ChatCode} has invalid Id {Id}, cannot update", command.ChatInfo.Code, command.ChatInfo.Id);
                            }
                        }
                    }
                }

                // Create request with information from command
                var request = new HealthAnalysisSupportRequestModel
                {
                    SessionId = sessionId,
                    Text = command.UserMessage,
                    TargetLang = command.Language,
                    Model = _llmConfig.Value.DefaultModel,
                    ProviderType = _llmConfig.Value.ProviderType,
                    EnableThinking = true
                };

                // Handle all files if available
                if (command.Files?.Count > 0)
                {
                   request.ImagePaths = command.Files.Select(file => 
                       _urlHelper.BuildFileChatStorageUrl(_config.BaseUrl, file.Name)).ToList();
                }

                // Get actual personal information from database
                request.PersonalInfo = await CreatePersonalInfoFromDatabaseAsync(command.UserId, cancellationToken);

                return request;
            }

            private async Task<PersonalInfoModel> CreatePersonalInfoFromDatabaseAsync(ulong userId, CancellationToken cancellationToken)
            {
                try
                {
                    // 1. Lấy thông tin User cơ bản
                    var user = await _userRepository.GetOne(u => u.Id == userId && u.DeleteDate == null,
                        includes: query => query.Include(u => u.BloodType),
                        cancellationToken: cancellationToken);

                    if (user == null)
                    {
                        _logger.LogWarning("User not found: {UserId}", userId);
                        return CreateDefaultPersonalInfo();
                    }

                    // 2. Lấy thông tin Allergies
                    var userAllergies = await _allergyUserRepository.Get(au => au.UserId == userId && au.DeleteDate == null)
                        .Include(au => au.Allergy)
                        .ThenInclude(a => a.AllergyCategory)
                        .Include(au => au.Severity)
                        .ToListAsync(cancellationToken);

                    // 3. Lấy thông tin Medications
                    var userMedications = await _userMedicationRepository.Get(um => um.UserId == userId && um.DeleteDate == null)
                        .Include(um => um.Medication)
                        .ThenInclude(m => m.MedicationCategory)
                        .Include(um => um.MedicationFrequency)
                        .Include(um => um.MedicationTime)
                        .ToListAsync(cancellationToken);

                    // 4. Lấy thông tin Health Conditions
                    var userHealthConditions = await _userHealthConditionRepository.Get(uhc => uhc.UserId == userId && uhc.DeleteDate == null)
                        .Include(uhc => uhc.HealthCondition)
                        .ThenInclude(hc => hc.HealthConditionCategory)
                        .ToListAsync(cancellationToken);

                    // 5. Lấy thông tin Lifestyle
                    var userLifestyles = await _userLifestyleRepository.Get(ul => ul.UserId == userId && ul.DeleteDate == null)
                        .Include(ul => ul.Lifestyle)
                        .ThenInclude(l => l.LifestyleCategory)
                        .ToListAsync(cancellationToken);

                    // 6. Map dữ liệu vào PersonalInfoModel
                    return MapToPersonalInfoModel(user, userAllergies, userMedications, userHealthConditions, userLifestyles);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating personal info from database for user {UserId}", userId);
                    return CreateDefaultPersonalInfo();
                }
            }

            private PersonalInfoModel MapToPersonalInfoModel(
                CoreV2.Domain.Entities.User user,
                List<CoreV2.Domain.Entities.AllergyUser> userAllergies,
                List<CoreV2.Domain.Entities.UserMedication> userMedications,
                List<CoreV2.Domain.Entities.UserHealthCondition> userHealthConditions,
                List<CoreV2.Domain.Entities.UserLifestyle> userLifestyles)
            {
                return new PersonalInfoModel
                {
                    Demographics = MapDemographics(user),
                    MedicalHistory = MapMedicalHistory(userHealthConditions),
                    AllergiesAndIntolerances = MapAllergiesAndIntolerances(userAllergies),
                    CurrentMedications = MapCurrentMedications(userMedications),
                    OrganFunction = MapOrganFunction(),
                    Lifestyle = MapLifestyle(userLifestyles),
                    SpecialInfo = MapSpecialInfo(user)
                };
            }

            private DemographicsModel MapDemographics(CoreV2.Domain.Entities.User user)
            {
                var genderString = user.Gender switch
                {
                    (int)Gender.Male => "male",
                    (int)Gender.Female => "female",
                    _ => "other"
                };

                return new DemographicsModel
                {
                    DateOfBirth = user.BirthDay?.ToString("yyyy-MM-dd") ?? "",
                    Gender = genderString,
                    WeightKg = user.Weight ?? 0,
                    HeightCm = user.Height ?? 0,
                    PregnancyBreastfeeding = new PregnancyBreastfeedingModel
                    {
                        IsPregnant = false, // TODO: Thêm field này vào User table nếu cần
                        IsBreastfeeding = false, // TODO: Thêm field này vào User table nếu cần
                        GestationalWeek = 0
                    }
                };
            }

            private MedicalHistoryModel MapMedicalHistory(List<CoreV2.Domain.Entities.UserHealthCondition> userHealthConditions)
            {
                var currentConditions = new List<ConditionModel>();
                var pastSurgeries = new List<SurgeryModel>();
                var familyConditions = new List<FamilyConditionModel>();
                var pastConditions = new List<ConditionModel>();

                foreach (var uhc in userHealthConditions)
                {
                    var conditionName = uhc.HealthCondition?.Name ?? "Unknown";
                    var categoryType = uhc.HealthCondition?.HealthConditionCategoryId ?? 0;

                    // Phân loại theo category (1: Pathology, 2: Surgery, 3: Order)
                    switch (categoryType)
                    {
                        case (int)AppEnums.HealthConditionCategory.Pathology:
                            currentConditions.Add(new ConditionModel
                            {
                                Name = conditionName,
                                DiagnosedYear = uhc.CreateDate?.Year ?? DateTime.Now.Year
                            });
                            break;
                        case (int)AppEnums.HealthConditionCategory.Surgery:
                            pastSurgeries.Add(new SurgeryModel
                            {
                                Procedure = conditionName,
                                Year = uhc.CreateDate?.Year ?? DateTime.Now.Year
                            });
                            break;
                        default:
                            pastConditions.Add(new ConditionModel
                            {
                                Name = conditionName,
                                DiagnosedYear = uhc.CreateDate?.Year ?? DateTime.Now.Year
                            });
                            break;
                    }
                }

                return new MedicalHistoryModel
                {
                    CurrentChronicConditions = currentConditions,
                    PastSurgeries = pastSurgeries,
                    FamilyGeneticConditions = familyConditions, // TODO: Thêm logic để phân biệt family history
                    SignificantPastConditions = pastConditions
                };
            }

            private AllergiesAndIntolerancesModel MapAllergiesAndIntolerances(List<CoreV2.Domain.Entities.AllergyUser> userAllergies)
            {
                var drugAllergies = new List<AllergyModel>();
                var foodAllergies = new List<AllergyModel>();
                var otherAllergies = new List<AllergyModel>();

                foreach (var ua in userAllergies)
                {
                    var allergyName = ua.Allergy?.Name ?? "Unknown";
                    var severityName = ua.Severity?.Name ?? "Unknown";
                    var categoryType = ua.Allergy?.AllergyCategoryId ?? 0;

                    var allergyModel = new AllergyModel
                    {
                        Substance = allergyName,
                        Reaction = "allergic reaction", // TODO: Thêm field reaction vào AllergyUser
                        Severity = MapSeverityToValidValue(severityName)
                    };

                    // Phân loại theo category (1: Medicine, 2: Food, 3: Other)
                    switch (categoryType)
                    {
                        case (int)AppEnums.AllergyCategory.Medicine:
                            drugAllergies.Add(allergyModel);
                            break;
                        case (int)AppEnums.AllergyCategory.Food:
                            foodAllergies.Add(allergyModel);
                            break;
                        default:
                            otherAllergies.Add(allergyModel);
                            break;
                    }
                }

                return new AllergiesAndIntolerancesModel
                {
                    DrugAllergies = drugAllergies,
                    FoodAllergies = foodAllergies,
                    OtherAllergies = otherAllergies,
                    Intolerances = new List<IntoleranceModel>() // TODO: Thêm logic cho intolerances
                };
            }

            private string MapSeverityToValidValue(string severityName)
            {
                return severityName?.ToLower() switch
                {
                    "mild" => "mild",
                    "moderate" => "moderate", 
                    "severe" => "severe",
                    "nhe" => "mild",
                    "vua" => "moderate",
                    "nang" => "severe",
                    _ => "mild" // Default to mild for any unknown values
                };
            }

            private CurrentMedicationsModel MapCurrentMedications(List<CoreV2.Domain.Entities.UserMedication> userMedications)
            {
                var regularMedications = new List<MedicationModel>();
                var supplements = new List<SupplementModel>();

                foreach (var um in userMedications)
                {
                    var medicationName = um.Medication?.Name ?? "Unknown";
                    var categoryType = um.Medication?.MedicationCategoryId ?? 0;
                    var dose = um.Dosage ?? "Unknown";
                    var frequency = um.MedicationFrequency?.Name ?? "Unknown";

                    // Phân loại theo category (1: Medicine, 2: Supplement)
                    if (categoryType == (int)AppEnums.MedicationCategory.Medicine)
                    {
                        regularMedications.Add(new MedicationModel
                        {
                            Name = medicationName,
                            Dose = dose,
                            Frequency = frequency,
                            Route = "oral", // TODO: Thêm field route vào UserMedication
                            StartDate = um.CreateDate?.ToString("yyyy-MM-dd") ?? ""
                        });
                    }
                    else
                    {
                        supplements.Add(new SupplementModel
                        {
                            Name = medicationName,
                            Dose = dose,
                            Frequency = frequency
                        });
                    }
                }

                return new CurrentMedicationsModel
                {
                    RegularMedications = regularMedications,
                    SupplementsVitamins = supplements,
                    HerbalOrTraditional = new List<SupplementModel>() // TODO: Thêm logic cho herbal
                };
            }

            private OrganFunctionModel MapOrganFunction()
            {
                // TODO: Thêm bảng để lưu thông tin organ function
                return new OrganFunctionModel
                {
                    Liver = new LiverModel { Status = "normal", Alt = 0, Ast = 0 },
                    Kidney = new KidneyModel { Egfr = 0, Status = "normal" },
                    DigestiveIssues = new List<string>()
                };
            }

            private LifestyleModel MapLifestyle(List<CoreV2.Domain.Entities.UserLifestyle> userLifestyles)
            {
                var dietItems = new List<string>();
                var habitItems = new List<string>();

                foreach (var ul in userLifestyles)
                {
                    var lifestyleName = ul.Lifestyle?.Name ?? "Unknown";
                    var categoryType = ul.Lifestyle?.LifestyleCategoryId ?? 0;

                    // Phân loại theo category (1: Diet, 2: Habit)
                    if (categoryType == (int)AppEnums.LifestyleCategory.Diet)
                    {
                        dietItems.Add(lifestyleName);
                    }
                    else
                    {
                        habitItems.Add(lifestyleName);
                    }
                }

                return new LifestyleModel
                {
                    Diet = string.Join(", ", dietItems.DefaultIfEmpty("balanced diet")),
                    PhysicalActivityLevel = "moderate", // Valid value: none|low|moderate|high
                    SmokingStatus = MapSmokingStatus(habitItems),
                    AlcoholConsumption = MapAlcoholConsumption(habitItems),
                    Sleep = new SleepModel { AverageHours = 7, Quality = "good" } // TODO: Thêm field này
                };
            }

            private string MapSmokingStatus(List<string> habitItems)
            {
                var smokingItem = habitItems.FirstOrDefault(h => h.ToLower().Contains("smoking") || h.ToLower().Contains("hut"));
                if (smokingItem != null)
                {
                    if (smokingItem.ToLower().Contains("former") || smokingItem.ToLower().Contains("quit") || smokingItem.ToLower().Contains("bo"))
                        return "former";
                    return "current";
                }
                return "never"; // Default to never
            }

            private string MapAlcoholConsumption(List<string> habitItems)
            {
                var alcoholItem = habitItems.FirstOrDefault(h => h.ToLower().Contains("alcohol") || h.ToLower().Contains("ruou"));
                if (alcoholItem != null)
                {
                    if (alcoholItem.ToLower().Contains("heavy") || alcoholItem.ToLower().Contains("much") || alcoholItem.ToLower().Contains("nhieu"))
                        return "heavy";
                    if (alcoholItem.ToLower().Contains("moderate") || alcoholItem.ToLower().Contains("vua"))
                        return "moderate";
                    return "light";
                }
                return "none"; // Default to none
            }

            private SpecialInfoModel MapSpecialInfo(CoreV2.Domain.Entities.User user)
            {
                return new SpecialInfoModel
                {
                    BloodType = user.BloodType?.Name ?? "Unknown",
                    ImmunityStatus = new List<ImmunityModel>(), // TODO: Thêm bảng vaccine history
                    CulturalRestrictions = "none" // TODO: Thêm field này
                };
            }

            private PersonalInfoModel CreateDefaultPersonalInfo()
            {
                // Fallback với thông tin mặc định khi không lấy được từ database
                return new PersonalInfoModel
                {
                    Demographics = new DemographicsModel
                    {
                        DateOfBirth = "",
                        Gender = "other", // Changed from "unknown" to valid value
                        WeightKg = 0,
                        HeightCm = 0,
                        PregnancyBreastfeeding = new PregnancyBreastfeedingModel()
                    },
                    MedicalHistory = new MedicalHistoryModel(),
                    AllergiesAndIntolerances = new AllergiesAndIntolerancesModel(),
                    CurrentMedications = new CurrentMedicationsModel(),
                    OrganFunction = new OrganFunctionModel
                    {
                        Liver = new LiverModel { Status = "normal", Alt = 0, Ast = 0 },
                        Kidney = new KidneyModel { Egfr = 0, Status = "normal" },
                        DigestiveIssues = new List<string>()
                    },
                    Lifestyle = new LifestyleModel
                    {
                        Diet = "balanced diet",
                        PhysicalActivityLevel = "moderate", // Valid value: none|low|moderate|high
                        SmokingStatus = "never", // Valid value: never|former|current
                        AlcoholConsumption = "none", // Valid value: none|light|moderate|heavy
                        Sleep = new SleepModel { AverageHours = 7, Quality = "good" }
                    },
                    SpecialInfo = new SpecialInfoModel
                    {
                        BloodType = "Unknown",
                        ImmunityStatus = new List<ImmunityModel>(),
                        CulturalRestrictions = "none"
                    }
                };
            }
        }
    }
} 