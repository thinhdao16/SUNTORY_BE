using System;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Organization;
using CoreV2.Domain.Models.Health;
using CoreV2.Domain.Models.Device;

namespace CoreV2.Domain.Models.Auth
{
    public class AuthenticationModel
    {
        public required ulong Id { get; set; }
        public required string Code { get; set; }
        public required string Firstname { get; set; }
        public required string Lastname { get; set; }
        public string Name
        {
            get
            {
                return $"{this.Firstname} {this.Lastname}";
            }
        }
        public required string Email { get; set; }
        public string? Phone { get; set; }
        public AppEnums.Gender Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Avatar { get; set; }
        public string? AvatarLink { get; set; }
        public required ulong OrganizationId { get; set; }
        public required AppEnums.OrganizationUserRole OrganizationRole { get; set; }
        public required string Token { get; set; }
        public required string RefreshToken { get; set; }
        public required int? UserType { get; set; }

        public int? Height { get; set; }
        public int? Weight { get; set; }
        public List<string>? HealthDocuments { get; set; }
        public required List<OrganizationListModel> Organizations { get; set; }

        // Device information
        public List<DeviceInfoModel>? Devices { get; set; }

        // Health related information (flat format for backward compatibility)
        public List<HealthConditionListModel>? HealthConditions { get; set; }
        public List<LifestyleListModel>? Lifestyles { get; set; }
        public List<UserMedicationModel>? Medications { get; set; }
        public List<UserAllergyModel>? Allergies { get; set; }

        // Grouped health information by category
        public List<HealthConditionGroupedModel>? GroupedHealthConditions { get; set; }
        public List<LifestyleGroupedModel>? GroupedLifestyles { get; set; }
        public List<MedicationGroupedModel>? GroupedMedications { get; set; }
        public List<AllergyGroupedModel>? GroupedAllergies { get; set; }
    }
}

