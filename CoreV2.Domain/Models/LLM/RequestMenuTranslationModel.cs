namespace CoreV2.Domain.Models.LLM
{
    public class RequestMenuTranslationModel
    {
        public required string image_path { get; set; }
        public required string provider_type { get; set; }
        public required string model_name { get; set; }
    }
}