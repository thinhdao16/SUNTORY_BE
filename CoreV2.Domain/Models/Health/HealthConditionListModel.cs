using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class HealthConditionListModel : BaseModel
    {
        public string Name { get; set; } = string.Empty;
        public ulong HealthConditionCategoryId { get; set; }
        public sbyte IsDefault { get; set; }
        public HealthConditionCategoryModel? HealthConditionCategory { get; set; }
    }

    public class HealthConditionGroupedModel
    {
        public HealthConditionCategoryModel Category { get; set; } = new();
        public List<HealthConditionListModel> HealthConditions { get; set; } = new();
    }

    public class HealthConditionCategoryModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}