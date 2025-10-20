namespace CoreV2.Domain.Models.Chat
{
    public class ResponseValidateApiKeyLLM
    {
        public string status { get; set; }
        public string message { get; set; }
        public ResponseDataValidateApiKeyLLM? data { get; set; }
    }

    public class ResponseDataValidateApiKeyLLM
    {
        public string apiKeyValue { get; set; }
        public DateTime createdDate { get; set; }
        public DateTime expiryDate { get; set; }
    }
}
