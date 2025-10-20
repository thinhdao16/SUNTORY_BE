using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Health
{
    public class LifestyleListModel : BaseModel
    {
        public string Name { get; set; } = string.Empty;
        public ulong LifestyleCategoryId { get; set; }
        public sbyte IsDefault { get; set; }
        public LifestyleCategoryModel? LifestyleCategory { get; set; }
    }

    public class LifestyleGroupedModel
    {
        public LifestyleCategoryModel Category { get; set; } = new();
        public List<LifestyleListModel> Lifestyles { get; set; } = new();
    }

    public class LifestyleCategoryModel
    {
        public ulong Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}