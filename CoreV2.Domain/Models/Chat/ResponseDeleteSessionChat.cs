namespace CoreV2.Domain.Models.Chat
{
    public class ResponseDeleteSessionChat
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public ResponseData Data { get; set; }
    }

    public class ResponseData
    {
        public string Session { get; set; }
        public List<string> Documents { get; set; }
        public List<string> Collections { get; set; }
    }
}
