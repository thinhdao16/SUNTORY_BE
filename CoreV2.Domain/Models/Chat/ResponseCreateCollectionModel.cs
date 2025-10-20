namespace CoreV2.Domain.Models.Chat
{
    public class ResponseCreateCollectionModel
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public CreateCollectionData Data { get; set; }
    }

    public class CreateCollectionData
    {
        public string collection_name { get; set; }
        public string organization_id { get; set; }
        public bool is_personal { get; set; }
    }
}
