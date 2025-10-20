using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Models.Health
{
    public class MedicationInfoModel
    {
        public string Name { get; set; } = null!;
        public string? Dosage { get; set; }
        public ulong? MedicationCategoryId { get; set; }
        public ulong? MedicationFrequencyId { get; set; }
        public ulong? MedicationTimeId { get; set; }
    }

    public class AllergyInfoModel
    {
        public ulong AllergyId { get; set; }
        public ulong SeverityId { get; set; }
    }

    public class CustomAllergyInfoModel
    {
        public string Name { get; set; }
        public ulong AllergyCategoryId { get; set; }
        public ulong SeverityId { get; set; }
    }

    public class CustomHealthConditionInfoModel
    {
        public string Name { get; set; }
        public ulong HealthConditionCategoryId { get; set; }
    }
    
    public class CustomAllergyHealthConditionModel
    {
        public string Name { get; set; }
        public ulong? AllergyId { get; set; }
        public ulong? AllergyCategoryId { get; set; } = Convert.ToUInt64(AppEnums.AllergyCategory.Order);
        public ulong SeverityId { get; set; }
    }
}