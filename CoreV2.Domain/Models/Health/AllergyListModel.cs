using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class AllergyListModel : BaseModel
    {
        public string Name { get; set; } = string.Empty;
        public ulong AllergyCategoryId { get; set; }
        public sbyte IsDefault { get; set; }
        public AllergyCategoryModel? AllergyCategory { get; set; }
    }

    public class AllergyGroupedModel
    {
        public AllergyCategoryModel Category { get; set; } = new();
        public List<AllergyListModel> Allergies { get; set; } = new();
    }

    public class UserAllergyModel
    {
        public ulong Id { get; set; }
        public ulong SeverityId { get; set; }
        public DateTime? CreateDate { get; set; }

        // Allergy information
        public AllergyListModel Allergy { get; set; } = new();

        // Related entities
        public SeverityListModel? Severity { get; set; }
    }

    public class AllergyCategoryModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }


}