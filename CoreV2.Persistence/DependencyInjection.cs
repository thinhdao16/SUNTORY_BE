using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Persistence.Contexts;
using CoreV2.Persistence.Repositories;
using CoreV2.Persistence.Repositories.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoreV2.Persistence;

public static class DependencyInjection
{
    public static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<DatabaseContext>(options =>
               options.UseMySql(configuration.GetConnectionString("WriteConnection"), ServerVersion.Parse("8.4.3-mysql"))
                      .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.MultipleCollectionIncludeWarning)), ServiceLifetime.Scoped, ServiceLifetime.Scoped);

        services.AddScoped<CustomDBContext>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IEFRepository<>), typeof(EFRepository<>));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IFolderRepository, FolderRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<IUserHashCodeRepository, UserHashCodeRepository>();
        services.AddScoped<IUserOTPRepository, UserOTPRepository>();
        services.AddScoped<IUserHashCodeRepository, UserHashCodeRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IOrganizationUserRepository, OrganizationUserRepository>();
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddScoped<IChatInfoRepository, ChatInfoRepository>();
        services.AddScoped<IChatParticipantRepository, ChatParticipantRepository>();
        services.AddScoped<IChatAttachmentRepository, ChatAttachmentRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IChatMessageReactionRepository, ChatMessageReactionRepository>();
        services.AddScoped<IReactionTypeRepository, ReactionTypeRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<ITranslationLanguageRepository, TranslationLanguageRepository>();
        services.AddScoped<ITranslationHistoryRepository, TranslationHistoryRepository>();
        services.AddScoped<IS3FileInfoRepository, S3FileInfoRepository>();
        services.AddScoped<INotificationHistoryRepository, NotificationHistoryRepository>();
        services.AddScoped<IFoodRepository, FoodRepository>();
        services.AddScoped<IFoodComponentRepository, FoodComponentRepository>();
        services.AddScoped<IMenuTranslationRepository, MenuTranslationRepository>();
        
        // Friendship related repositories
        services.AddScoped<IFriendshipRepository, FriendshipRepository>();
        services.AddScoped<IFriendRequestRepository, FriendRequestRepository>();
        services.AddScoped<IFriendshipHistoryRepository, FriendshipHistoryRepository>();

        // Health related repositories
        services.AddScoped<IBloodTypeRepository, BloodTypeRepository>();
        services.AddScoped<IUserHealthConditionRepository, UserHealthConditionRepository>();
        services.AddScoped<IHealthConditionRepository, HealthConditionRepository>();
        services.AddScoped<IHealthConditionCategoryRepository, HealthConditionCategoryRepository>();
        services.AddScoped<IAllergyUserRepository, AllergyUserRepository>();
        services.AddScoped<IAllergyRepository, AllergyRepository>();
        services.AddScoped<ISeverityRepository, SeverityRepository>();
        services.AddScoped<IAllergyCategoryRepository, AllergyCategoryRepository>();
        services.AddScoped<IUserMedicationRepository, UserMedicationRepository>();
        services.AddScoped<IMedicationTimeRepository, MedicationTimeRepository>();
        services.AddScoped<IMedicationFrequencyRepository, MedicationFrequencyRepository>();
        services.AddScoped<IMedicationRepository, MedicationRepository>();
        services.AddScoped<IMedicationCategoryRepository, MedicationCategoryRepository>();
        services.AddScoped<IUserLifestyleRepository, UserLifestyleRepository>();
        services.AddScoped<ILifestyleRepository, LifestyleRepository>();
        services.AddScoped<ILifestyleCategoryRepository, LifestyleCategoryRepository>();
    }
}

