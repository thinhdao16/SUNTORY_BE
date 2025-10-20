using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.Translation
{
    public class EmotionAwareTranslationResponseModel
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public EmotionAwareTranslationDataModel? Data { get; set; }
    }

    public class EmotionAwareTranslationDataModel
    {
        [JsonPropertyName("translation")]
        public string Translation { get; set; } = string.Empty;

        [JsonPropertyName("reverse_translation")]
        public string ReverseTranslation { get; set; } = string.Empty;

        [JsonPropertyName("ai_reasoning")]
        public string AiReasoning { get; set; } = string.Empty;

        [JsonPropertyName("source_lang_name")]
        public string SourceLangName { get; set; } = string.Empty;

        [JsonPropertyName("source_lang_code")]
        public string SourceLangCode { get; set; } = string.Empty;
    }


    public class TranslationChatResponseModel
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public TranslationChatModel? Data { get; set; }
    }
} 