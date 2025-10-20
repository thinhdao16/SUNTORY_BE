namespace CoreV2.Domain.Models.Chat
{
    public class ResponseUploadFileChat
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public ResponseUploadFileData Data { get; set; }
    }

    public class ResponseUploadFileData
    {
        public string document_id { get; set; }
        public List<string> chunks { get; set; }
    }
}
