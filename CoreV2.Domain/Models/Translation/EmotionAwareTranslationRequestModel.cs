using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.Translation
{
    public class EmotionAwareTranslationRequestModel
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("source_lang")]
        public string SourceLang { get; set; } = string.Empty;

        [JsonPropertyName("target_lang")]
        public string TargetLang { get; set; } = string.Empty;

        [JsonPropertyName("emotions")]
        public List<string> Emotions { get; set; } = new List<string>();

        [JsonPropertyName("context")]
        public string? Context { get; set; }

        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("provider_type")]
        public string ProviderType { get; set; } = string.Empty;

        [JsonPropertyName("enable_thinking")]
        public bool EnableThinking { get; set; } = true;
    }

    public class TranslationChatRequestModel
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("source_lang")]
        public string SourceLang { get; set; } = string.Empty;

        [JsonPropertyName("target_lang")]
        public string TargetLang { get; set; } = string.Empty;

        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("provider_type")]
        public string ProviderType { get; set; } = string.Empty;

        [JsonPropertyName("enable_thinking")]
        public bool EnableThinking { get; set; } = true;
    }
} 