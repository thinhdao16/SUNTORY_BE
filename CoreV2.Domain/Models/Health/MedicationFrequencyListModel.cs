using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class MedicationFrequencyListModel : BaseModel
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}