namespace CoreV2.Domain.Models.ApiKey
{
    public class ApiKeyResponseModel
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public ApiKeyData Data { get; set; }
    }

    public class ApiKeyData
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
