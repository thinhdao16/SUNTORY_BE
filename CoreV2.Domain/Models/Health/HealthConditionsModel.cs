namespace CoreV2.Domain.Models.Health
{
    public class HealthConditionsModel
    {
        public List<string>? Disease { get; set; }
        public HealthConditionsAttributeModel? Attribute { get; set; }
    }

    public class HealthConditionsAttributeModel
    {
        public AttributeDetailModel? Breastfeeding { get; set; }
        public AttributeDetailModel? Surgical { get; set; }
    }
}