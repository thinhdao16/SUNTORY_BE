using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.N8N
{
    public class PushNewsWordpressModel
    {
        [JsonPropertyName("token")]
        public required string Token { get; set; }

        [JsonPropertyName("userId")]
        public required ulong UserId { get; set; }

        [JsonPropertyName("newsId")]
        public ulong? NewsId { get; set; }

        [JsonPropertyName("templateCategoryId")]
        public ulong? TemplateCategoryId { get; set; }

        [JsonPropertyName("templateNewsId")]
        public ulong? TemplateNewsId { get; set; }

        [JsonPropertyName("time")]
        public DateTime? Time { get; set; }

        [JsonPropertyName("isPublish")]
        public required int IsPublish { get; set; }
    }
}

