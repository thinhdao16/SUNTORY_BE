using System;
using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.Translation
{
    public class TranslationHistoryListModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public ulong UserId { get; set; }
        public long? FromLanguageId { get; set; }
        public long? ToLanguageId { get; set; }
        public string? OriginalText { get; set; }
        public string? Context { get; set; }
        public string? EmotionType { get; set; }
        public string? TranslatedText { get; set; }
        public string? ReverseTranslation { get; set; }
        public string? AiReviewInsights { get; set; }
        public int? Status { get; set; }
        public DateTime? CreateDate { get; set; }
        public ulong? CreateUser { get; set; }
        public DateTime? UpdateDate { get; set; }
        public ulong? UpdateUser { get; set; }
    }

    public class TranslationChatModel
    {
        [JsonPropertyName("translated_text")]
        public string? TranslatedText { get; set; }
    }
} 