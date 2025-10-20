using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class User
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public string? UserName { get; set; }

    public string? FullName { get; set; }

    public string? Firstname { get; set; }

    public string? Lastname { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordSalt { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTime? BirthDay { get; set; }

    public string? Phone { get; set; }

    public int? Gender { get; set; }

    public ulong? DefaultOrganizationId { get; set; }

    public string? Avatar { get; set; }

    public int Status { get; set; }

    public int? Height { get; set; }

    public int? Weight { get; set; }

    public string? HealthDocuments { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public int Type { get; set; }

    public ulong? BloodTypeId { get; set; }

    public virtual ICollection<AllergyCategory> AllergyCategoryCreateUserNavigations { get; set; } = new List<AllergyCategory>();

    public virtual ICollection<AllergyCategory> AllergyCategoryDeleteUserNavigations { get; set; } = new List<AllergyCategory>();

    public virtual ICollection<AllergyCategory> AllergyCategoryUpdateUserNavigations { get; set; } = new List<AllergyCategory>();

    public virtual ICollection<Allergy> AllergyCreateUserNavigations { get; set; } = new List<Allergy>();

    public virtual ICollection<Allergy> AllergyDeleteUserNavigations { get; set; } = new List<Allergy>();

    public virtual ICollection<Allergy> AllergyUpdateUserNavigations { get; set; } = new List<Allergy>();

    public virtual ICollection<AllergyUser> AllergyUserCreateUserNavigations { get; set; } = new List<AllergyUser>();

    public virtual ICollection<AllergyUser> AllergyUserDeleteUserNavigations { get; set; } = new List<AllergyUser>();

    public virtual ICollection<AllergyUser> AllergyUserUpdateUserNavigations { get; set; } = new List<AllergyUser>();

    public virtual ICollection<AllergyUser> AllergyUserUsers { get; set; } = new List<AllergyUser>();

    public virtual ICollection<ApiKey> ApiKeyCreateUserNavigations { get; set; } = new List<ApiKey>();

    public virtual ICollection<ApiKey> ApiKeyDeleteUserNavigations { get; set; } = new List<ApiKey>();

    public virtual ICollection<ApiKey> ApiKeyUpdateUserNavigations { get; set; } = new List<ApiKey>();

    public virtual ICollection<ApiKey> ApiKeyUsers { get; set; } = new List<ApiKey>();

    public virtual BloodType? BloodType { get; set; }

    public virtual ICollection<BloodType> BloodTypeCreateUserNavigations { get; set; } = new List<BloodType>();

    public virtual ICollection<BloodType> BloodTypeDeleteUserNavigations { get; set; } = new List<BloodType>();

    public virtual ICollection<BloodType> BloodTypeUpdateUserNavigations { get; set; } = new List<BloodType>();

    public virtual ICollection<BotInfo> BotInfoCreateUserNavigations { get; set; } = new List<BotInfo>();

    public virtual ICollection<BotInfo> BotInfoDeleteUserNavigations { get; set; } = new List<BotInfo>();

    public virtual ICollection<BotInfo> BotInfoUpdateUserNavigations { get; set; } = new List<BotInfo>();

    public virtual ICollection<ChatAttachment> ChatAttachmentCreateUserNavigations { get; set; } = new List<ChatAttachment>();

    public virtual ICollection<ChatAttachment> ChatAttachmentDeleteUserNavigations { get; set; } = new List<ChatAttachment>();

    public virtual ICollection<ChatAttachment> ChatAttachmentUpdateUserNavigations { get; set; } = new List<ChatAttachment>();

    public virtual ICollection<ChatInfo> ChatInfoCreateUserNavigations { get; set; } = new List<ChatInfo>();

    public virtual ICollection<ChatInfo> ChatInfoDeleteUserNavigations { get; set; } = new List<ChatInfo>();

    public virtual ICollection<ChatInfo> ChatInfoUpdateUserNavigations { get; set; } = new List<ChatInfo>();

    public virtual ICollection<ChatMessage> ChatMessageCreateUserNavigations { get; set; } = new List<ChatMessage>();

    public virtual ICollection<ChatMessage> ChatMessageDeleteUserNavigations { get; set; } = new List<ChatMessage>();

    public virtual ICollection<ChatMessageReaction> ChatMessageReactionCreateUserNavigations { get; set; } = new List<ChatMessageReaction>();

    public virtual ICollection<ChatMessageReaction> ChatMessageReactionDeleteUserNavigations { get; set; } = new List<ChatMessageReaction>();

    public virtual ICollection<ChatMessageReaction> ChatMessageReactionUpdateUserNavigations { get; set; } = new List<ChatMessageReaction>();

    public virtual ICollection<ChatMessageReaction> ChatMessageReactionUsers { get; set; } = new List<ChatMessageReaction>();

    public virtual ICollection<ChatMessage> ChatMessageUpdateUserNavigations { get; set; } = new List<ChatMessage>();

    public virtual ICollection<ChatMessage> ChatMessageUsers { get; set; } = new List<ChatMessage>();

    public virtual ICollection<ChatParticipant> ChatParticipantCreateUserNavigations { get; set; } = new List<ChatParticipant>();

    public virtual ICollection<ChatParticipant> ChatParticipantDeleteUserNavigations { get; set; } = new List<ChatParticipant>();

    public virtual ICollection<ChatParticipant> ChatParticipantUpdateUserNavigations { get; set; } = new List<ChatParticipant>();

    public virtual ICollection<ChatParticipant> ChatParticipantUsers { get; set; } = new List<ChatParticipant>();

    public virtual ICollection<Country> CountryCreateUserNavigations { get; set; } = new List<Country>();

    public virtual ICollection<Country> CountryDeleteUserNavigations { get; set; } = new List<Country>();

    public virtual ICollection<Country> CountryUpdateUserNavigations { get; set; } = new List<Country>();

    public virtual User? CreateUserNavigation { get; set; }

    public virtual Organization? DefaultOrganization { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<Device> DeviceCreateUserNavigations { get; set; } = new List<Device>();

    public virtual ICollection<Device> DeviceDeleteUserNavigations { get; set; } = new List<Device>();

    public virtual ICollection<Device> DeviceUpdateUserNavigations { get; set; } = new List<Device>();

    public virtual ICollection<Device> DeviceUsers { get; set; } = new List<Device>();

    public virtual ICollection<Folder> FolderCreateUserNavigations { get; set; } = new List<Folder>();

    public virtual ICollection<Folder> FolderDeleteUserNavigations { get; set; } = new List<Folder>();

    public virtual ICollection<Folder> FolderUpdateUserNavigations { get; set; } = new List<Folder>();

    public virtual ICollection<FoodComponent> FoodComponentCreateUserNavigations { get; set; } = new List<FoodComponent>();

    public virtual ICollection<FoodComponent> FoodComponentDeleteUserNavigations { get; set; } = new List<FoodComponent>();

    public virtual ICollection<FoodComponent> FoodComponentUpdateUserNavigations { get; set; } = new List<FoodComponent>();

    public virtual ICollection<Food> FoodCreateUserNavigations { get; set; } = new List<Food>();

    public virtual ICollection<Food> FoodDeleteUserNavigations { get; set; } = new List<Food>();

    public virtual ICollection<Food> FoodUpdateUserNavigations { get; set; } = new List<Food>();

    public virtual ICollection<FriendRequest> FriendRequestCreateUserNavigations { get; set; } = new List<FriendRequest>();

    public virtual ICollection<FriendRequest> FriendRequestDeleteUserNavigations { get; set; } = new List<FriendRequest>();

    public virtual ICollection<FriendRequest> FriendRequestFromUsers { get; set; } = new List<FriendRequest>();

    public virtual ICollection<FriendRequest> FriendRequestToUsers { get; set; } = new List<FriendRequest>();

    public virtual ICollection<FriendRequest> FriendRequestUpdateUserNavigations { get; set; } = new List<FriendRequest>();

    public virtual ICollection<Friendship> FriendshipCreateUserNavigations { get; set; } = new List<Friendship>();

    public virtual ICollection<Friendship> FriendshipDeleteUserNavigations { get; set; } = new List<Friendship>();

    public virtual ICollection<Friendship> FriendshipFriends { get; set; } = new List<Friendship>();

    public virtual ICollection<FriendshipHistory> FriendshipHistoryCreateUserNavigations { get; set; } = new List<FriendshipHistory>();

    public virtual ICollection<FriendshipHistory> FriendshipHistoryDeleteUserNavigations { get; set; } = new List<FriendshipHistory>();

    public virtual ICollection<FriendshipHistory> FriendshipHistoryFriends { get; set; } = new List<FriendshipHistory>();

    public virtual ICollection<FriendshipHistory> FriendshipHistoryUpdateUserNavigations { get; set; } = new List<FriendshipHistory>();

    public virtual ICollection<FriendshipHistory> FriendshipHistoryUsers { get; set; } = new List<FriendshipHistory>();

    public virtual ICollection<Friendship> FriendshipUpdateUserNavigations { get; set; } = new List<Friendship>();

    public virtual ICollection<Friendship> FriendshipUsers { get; set; } = new List<Friendship>();

    public virtual ICollection<HealthConditionCategory> HealthConditionCategoryCreateUserNavigations { get; set; } = new List<HealthConditionCategory>();

    public virtual ICollection<HealthConditionCategory> HealthConditionCategoryDeleteUserNavigations { get; set; } = new List<HealthConditionCategory>();

    public virtual ICollection<HealthConditionCategory> HealthConditionCategoryUpdateUserNavigations { get; set; } = new List<HealthConditionCategory>();

    public virtual ICollection<HealthCondition> HealthConditionCreateUserNavigations { get; set; } = new List<HealthCondition>();

    public virtual ICollection<HealthCondition> HealthConditionDeleteUserNavigations { get; set; } = new List<HealthCondition>();

    public virtual ICollection<HealthCondition> HealthConditionUpdateUserNavigations { get; set; } = new List<HealthCondition>();

    public virtual ICollection<User> InverseCreateUserNavigation { get; set; } = new List<User>();

    public virtual ICollection<User> InverseDeleteUserNavigation { get; set; } = new List<User>();

    public virtual ICollection<User> InverseUpdateUserNavigation { get; set; } = new List<User>();

    public virtual ICollection<Language> LanguageCreateUserNavigations { get; set; } = new List<Language>();

    public virtual ICollection<Language> LanguageDeleteUserNavigations { get; set; } = new List<Language>();

    public virtual ICollection<Language> LanguageUpdateUserNavigations { get; set; } = new List<Language>();

    public virtual ICollection<LifestyleCategory> LifestyleCategoryCreateUserNavigations { get; set; } = new List<LifestyleCategory>();

    public virtual ICollection<LifestyleCategory> LifestyleCategoryDeleteUserNavigations { get; set; } = new List<LifestyleCategory>();

    public virtual ICollection<LifestyleCategory> LifestyleCategoryUpdateUserNavigations { get; set; } = new List<LifestyleCategory>();

    public virtual ICollection<Lifestyle> LifestyleCreateUserNavigations { get; set; } = new List<Lifestyle>();

    public virtual ICollection<Lifestyle> LifestyleDeleteUserNavigations { get; set; } = new List<Lifestyle>();

    public virtual ICollection<Lifestyle> LifestyleUpdateUserNavigations { get; set; } = new List<Lifestyle>();

    public virtual ICollection<MedicationCategory> MedicationCategoryCreateUserNavigations { get; set; } = new List<MedicationCategory>();

    public virtual ICollection<MedicationCategory> MedicationCategoryDeleteUserNavigations { get; set; } = new List<MedicationCategory>();

    public virtual ICollection<MedicationCategory> MedicationCategoryUpdateUserNavigations { get; set; } = new List<MedicationCategory>();

    public virtual ICollection<Medication> MedicationCreateUserNavigations { get; set; } = new List<Medication>();

    public virtual ICollection<Medication> MedicationDeleteUserNavigations { get; set; } = new List<Medication>();

    public virtual ICollection<MedicationFrequency> MedicationFrequencyCreateUserNavigations { get; set; } = new List<MedicationFrequency>();

    public virtual ICollection<MedicationFrequency> MedicationFrequencyDeleteUserNavigations { get; set; } = new List<MedicationFrequency>();

    public virtual ICollection<MedicationFrequency> MedicationFrequencyUpdateUserNavigations { get; set; } = new List<MedicationFrequency>();

    public virtual ICollection<MedicationTime> MedicationTimeCreateUserNavigations { get; set; } = new List<MedicationTime>();

    public virtual ICollection<MedicationTime> MedicationTimeDeleteUserNavigations { get; set; } = new List<MedicationTime>();

    public virtual ICollection<MedicationTime> MedicationTimeUpdateUserNavigations { get; set; } = new List<MedicationTime>();

    public virtual ICollection<Medication> MedicationUpdateUserNavigations { get; set; } = new List<Medication>();

    public virtual ICollection<Medium> MediumCreateUserNavigations { get; set; } = new List<Medium>();

    public virtual ICollection<Medium> MediumDeleteUserNavigations { get; set; } = new List<Medium>();

    public virtual ICollection<Medium> MediumUpdateUserNavigations { get; set; } = new List<Medium>();

    public virtual ICollection<MenuTranslationHistory> MenuTranslationHistoryCreateUserNavigations { get; set; } = new List<MenuTranslationHistory>();

    public virtual ICollection<MenuTranslationHistory> MenuTranslationHistoryDeleteUserNavigations { get; set; } = new List<MenuTranslationHistory>();

    public virtual ICollection<MenuTranslationHistory> MenuTranslationHistoryUpdateUserNavigations { get; set; } = new List<MenuTranslationHistory>();

    public virtual ICollection<MenuTranslationHistory> MenuTranslationHistoryUsers { get; set; } = new List<MenuTranslationHistory>();

    public virtual ICollection<NotificationHistory> NotificationHistoryCreateUserNavigations { get; set; } = new List<NotificationHistory>();

    public virtual ICollection<NotificationHistory> NotificationHistoryDeleteUserNavigations { get; set; } = new List<NotificationHistory>();

    public virtual ICollection<NotificationHistory> NotificationHistoryUpdateUserNavigations { get; set; } = new List<NotificationHistory>();

    public virtual ICollection<Organization> OrganizationCreateUserNavigations { get; set; } = new List<Organization>();

    public virtual ICollection<Organization> OrganizationDeleteUserNavigations { get; set; } = new List<Organization>();

    public virtual ICollection<Organization> OrganizationUpdateUserNavigations { get; set; } = new List<Organization>();

    public virtual ICollection<OrganizationUser> OrganizationUserCreateUserNavigations { get; set; } = new List<OrganizationUser>();

    public virtual ICollection<OrganizationUser> OrganizationUserDeleteUserNavigations { get; set; } = new List<OrganizationUser>();

    public virtual ICollection<OrganizationUser> OrganizationUserUpdateUserNavigations { get; set; } = new List<OrganizationUser>();

    public virtual ICollection<OrganizationUser> OrganizationUserUsers { get; set; } = new List<OrganizationUser>();

    public virtual ICollection<ReactionType> ReactionTypeCreateUserNavigations { get; set; } = new List<ReactionType>();

    public virtual ICollection<ReactionType> ReactionTypeDeleteUserNavigations { get; set; } = new List<ReactionType>();

    public virtual ICollection<ReactionType> ReactionTypeUpdateUserNavigations { get; set; } = new List<ReactionType>();

    public virtual ICollection<RefreshToken> RefreshTokenCreateUserNavigations { get; set; } = new List<RefreshToken>();

    public virtual ICollection<RefreshToken> RefreshTokenDeleteUserNavigations { get; set; } = new List<RefreshToken>();

    public virtual ICollection<RefreshToken> RefreshTokenUpdateUserNavigations { get; set; } = new List<RefreshToken>();

    public virtual ICollection<RefreshToken> RefreshTokenUsers { get; set; } = new List<RefreshToken>();

    public virtual ICollection<S3fileInfo> S3fileInfoCreateUserNavigations { get; set; } = new List<S3fileInfo>();

    public virtual ICollection<S3fileInfo> S3fileInfoDeleteUserNavigations { get; set; } = new List<S3fileInfo>();

    public virtual ICollection<S3fileInfo> S3fileInfoUpdateUserNavigations { get; set; } = new List<S3fileInfo>();

    public virtual ICollection<S3fileInfo> S3fileInfoUsers { get; set; } = new List<S3fileInfo>();

    public virtual ICollection<Severity> SeverityCreateUserNavigations { get; set; } = new List<Severity>();

    public virtual ICollection<Severity> SeverityDeleteUserNavigations { get; set; } = new List<Severity>();

    public virtual ICollection<Severity> SeverityUpdateUserNavigations { get; set; } = new List<Severity>();

    public virtual ICollection<TranslationHistory> TranslationHistoryCreateUserNavigations { get; set; } = new List<TranslationHistory>();

    public virtual ICollection<TranslationHistory> TranslationHistoryDeleteUserNavigations { get; set; } = new List<TranslationHistory>();

    public virtual ICollection<TranslationHistory> TranslationHistoryUpdateUserNavigations { get; set; } = new List<TranslationHistory>();

    public virtual ICollection<TranslationHistory> TranslationHistoryUsers { get; set; } = new List<TranslationHistory>();

    public virtual ICollection<TranslationLanguage> TranslationLanguageCreateUserNavigations { get; set; } = new List<TranslationLanguage>();

    public virtual ICollection<TranslationLanguage> TranslationLanguageDeleteUserNavigations { get; set; } = new List<TranslationLanguage>();

    public virtual ICollection<TranslationLanguage> TranslationLanguageUpdateUserNavigations { get; set; } = new List<TranslationLanguage>();

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual ICollection<UserHashCode> UserHashCodeCreateUserNavigations { get; set; } = new List<UserHashCode>();

    public virtual ICollection<UserHashCode> UserHashCodeDeleteUserNavigations { get; set; } = new List<UserHashCode>();

    public virtual ICollection<UserHashCode> UserHashCodeUpdateUserNavigations { get; set; } = new List<UserHashCode>();

    public virtual ICollection<UserHashCode> UserHashCodeUsers { get; set; } = new List<UserHashCode>();

    public virtual ICollection<UserHealthCondition> UserHealthConditionCreateUserNavigations { get; set; } = new List<UserHealthCondition>();

    public virtual ICollection<UserHealthCondition> UserHealthConditionDeleteUserNavigations { get; set; } = new List<UserHealthCondition>();

    public virtual ICollection<UserHealthCondition> UserHealthConditionUpdateUserNavigations { get; set; } = new List<UserHealthCondition>();

    public virtual ICollection<UserHealthCondition> UserHealthConditionUsers { get; set; } = new List<UserHealthCondition>();

    public virtual ICollection<UserLifestyle> UserLifestyleCreateUserNavigations { get; set; } = new List<UserLifestyle>();

    public virtual ICollection<UserLifestyle> UserLifestyleDeleteUserNavigations { get; set; } = new List<UserLifestyle>();

    public virtual ICollection<UserLifestyle> UserLifestyleUpdateUserNavigations { get; set; } = new List<UserLifestyle>();

    public virtual ICollection<UserLifestyle> UserLifestyleUsers { get; set; } = new List<UserLifestyle>();

    public virtual ICollection<UserMedication> UserMedicationCreateUserNavigations { get; set; } = new List<UserMedication>();

    public virtual ICollection<UserMedication> UserMedicationDeleteUserNavigations { get; set; } = new List<UserMedication>();

    public virtual ICollection<UserMedication> UserMedicationUpdateUserNavigations { get; set; } = new List<UserMedication>();

    public virtual ICollection<UserMedication> UserMedicationUsers { get; set; } = new List<UserMedication>();

    public virtual ICollection<UserOtp> UserOtpCreateUserNavigations { get; set; } = new List<UserOtp>();

    public virtual ICollection<UserOtp> UserOtpDeleteUserNavigations { get; set; } = new List<UserOtp>();

    public virtual ICollection<UserOtp> UserOtpUpdateUserNavigations { get; set; } = new List<UserOtp>();

    public virtual ICollection<UserOtp> UserOtpUsers { get; set; } = new List<UserOtp>();
}
