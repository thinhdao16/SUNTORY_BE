namespace CoreV2.Domain.Models.Chat
{
    public class DocumentTranslationRequestModel
    {
        public string SessionId { get; set; } = string.Empty;
        public List<string> ImagePaths { get; set; } = new List<string>();
        public string Text { get; set; } = string.Empty;
        public string TargetLang { get; set; } = "vi";
        public string Model { get; set; } = string.Empty;
        public string ProviderType { get; set; } = string.Empty;
        public bool EnableThinking { get; set; } = true;
    }

    public class DocumentTranslationResponseModel
    {
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DocumentTranslationDataModel Data { get; set; } = new DocumentTranslationDataModel();
    }

    public class DocumentTranslationDataModel
    {
        public List<string> OcrText { get; set; }
        public string SourceLanguage { get; set; } = string.Empty;
        public string TargetLanguage { get; set; } = string.Empty;
        public string Analysis { get; set; } = string.Empty;
    }
} 