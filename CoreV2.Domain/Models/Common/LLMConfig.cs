namespace CoreV2.Domain.Models.Common
{
    public class LLMConfig
    {
        public required string BaseUrl { get; set; }
        public required string ApiKey { get; set; }
        public required string ProviderType { get; set; }
        public required string DefaultModel { get; set; }
        public required int TimeoutSeconds { get; set; }
    }
}