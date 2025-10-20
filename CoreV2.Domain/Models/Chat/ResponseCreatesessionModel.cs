using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.Chat
{
    public class ResponseBaseLLM
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public string Data { get; set; }
    }
}
