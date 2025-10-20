using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class MedicationListModel : BaseModel
    {
        public string Name { get; set; } = string.Empty;
        public ulong MedicationCategoryId { get; set; }
        public sbyte IsDefault { get; set; }
        public MedicationCategoryModel? MedicationCategory { get; set; }
    }

    public class MedicationGroupedModel
    {
        public MedicationCategoryModel Category { get; set; } = new();
        public List<MedicationListModel> Medications { get; set; } = new();
    }

    public class UserMedicationModel
    {
        public ulong Id { get; set; }
        public string? Dosage { get; set; }
        public ulong? MedicationFrequencyId { get; set; }
        public ulong? MedicationTimeId { get; set; }
        public DateTime? CreateDate { get; set; }

        // Medication information
        public MedicationListModel Medication { get; set; } = new();

        // Related entities
        public MedicationFrequencyModel? MedicationFrequency { get; set; }
        public MedicationTimeModel? MedicationTime { get; set; }
    }

    public class MedicationCategoryModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class MedicationFrequencyModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class MedicationTimeModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}