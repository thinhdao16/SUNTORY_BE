namespace CoreV2.Application.Models.Common
{
    public class LLMConfiguration
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string ApiKey { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; }
        public string DefaultModel { get; set; } = "gpt-4.1-mini";
        public string ProviderType { get; set; } = "openai";
    }
} 