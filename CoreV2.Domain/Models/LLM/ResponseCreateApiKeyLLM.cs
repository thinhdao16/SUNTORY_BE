namespace CoreV2.Domain.Models.Chat
{
    public class ResponseCreateApiKeyLLM
    {
        public string status { get; set; }
        public string message { get; set; }
        public ResponseDataCreateApiKeyLLM? data { get; set; }
    }

    public class ResponseDataCreateApiKeyLLM
    {
        public string id { get; set; }
        public string api_key { get; set; }
        public string user_id { get; set; }
        public string user_name { get; set; }
        public string organization_id { get; set; }
        public string name { get; set; }
        public string role { get; set; }
        public DateTime expiry_date { get; set; }
        public bool is_active { get; set; }
    }
}
