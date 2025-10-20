using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Health
{
    public class AllergiesModel
    {
        public List<MedicineAllergyModel>? Medicine { get; set; }
        public List<string>? Food { get; set; }
        public AllergiesAttributeModel? Attribute { get; set; }
    }

    public class MedicineAllergyModel
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Severity { get; set; } = string.Empty;
    }

    public class AllergiesAttributeModel
    {
        public AttributeDetailModel? Lactose { get; set; }
        public AttributeDetailModel? Pollen { get; set; }
    }

    public class AttributeDetailModel
    {
        public bool IsActive { get; set; }
        public string? Detail { get; set; }
    }
}