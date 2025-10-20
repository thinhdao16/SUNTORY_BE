namespace CoreV2.Domain.Models.LLM
{
    public class RequestGenerateDescriptionModel
    {
        public required string name { get; set; }
        public required decimal price { get; set; }
        public required string currency { get; set; }
        public string? description { get; set; } = string.Empty;
        public string? category { get; set; } = string.Empty;
        public string? cultural_style { get; set; } = string.Empty;
        public string? country { get; set; } = string.Empty;
    }
}