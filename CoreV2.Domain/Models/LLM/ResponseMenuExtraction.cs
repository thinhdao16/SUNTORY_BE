namespace CoreV2.Domain.Models.LLM
{
    public class ResponseMenuExtraction
    {
        public required string status { get; set; }
        public required string message { get; set; }
        public required List<FoodItem> data { get; set; }
    }

    public class FoodItem
    {
        public required string name { get; set; }
        public required Decimal price { get; set; }
        public required string currency { get; set; }
        public string? description { get; set; } = string.Empty;
        public string? category { get; set; } = string.Empty;
    }
}