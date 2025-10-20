using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class HealthDataModel
    {
        public List<BloodTypeListModel> BloodTypes { get; set; } = new();
        public List<HealthConditionGroupedModel> GroupedHealthConditions { get; set; } = new();
        public List<AllergyGroupedModel> GroupedAllergies { get; set; } = new();
        public List<MedicationGroupedModel> GroupedMedications { get; set; } = new();
        public List<LifestyleGroupedModel> GroupedLifestyles { get; set; } = new();
        public List<SeverityListModel> Severities { get; set; } = new();
        public List<MedicationTimeListModel> MedicationTimes { get; set; } = new();
        public List<MedicationFrequencyListModel> MedicationFrequencies { get; set; } = new();
    }
}