using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Health
{
    public class CurrentMedicationsModel
    {
        public List<MedicineDetailModel>? Medicine { get; set; }
        public List<string>? Supplements { get; set; }
    }

    public class MedicineDetailModel
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Dosage { get; set; }
        public string? Frequency { get; set; }
        public string? Timing { get; set; }
    }
}