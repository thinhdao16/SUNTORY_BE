namespace CoreV2.Domain.Models.LLM
{
    public class ResponseGenerateDescriptionModel
    {
        public required string status { get; set; }
        public required string message { get; set; }
        public required GenerateDescription data { get; set; }
    }


    public class GenerateDescription
    {
        public required string description { get; set; }
        public required string prompt_ready { get; set; }
    }
}