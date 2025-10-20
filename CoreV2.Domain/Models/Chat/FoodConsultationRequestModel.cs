namespace CoreV2.Domain.Models.Chat
{
    public class FoodConsultationRequestModel
    {
        public string SessionId { get; set; } = string.Empty;
        public List<string> ImagePaths { get; set; } = new List<string>();
        public string Text { get; set; } = string.Empty;
        public string TargetLang { get; set; } = "vi";
        public PersonalInfoModel PersonalInfo { get; set; } = new PersonalInfoModel();
        public string Model { get; set; } = string.Empty;
        public string ProviderType { get; set; } = string.Empty;
        public bool EnableThinking { get; set; } = true;
    }

    public class FoodConsultationResponseModel
    {
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public FoodConsultationDataModel Data { get; set; } = new FoodConsultationDataModel();
    }

    public class FoodConsultationDataModel
    {
        public string Analysis { get; set; } = string.Empty;
    }
} 