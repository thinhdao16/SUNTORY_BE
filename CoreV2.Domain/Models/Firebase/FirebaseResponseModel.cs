namespace CoreV2.Domain.Models.Firebase
{
    public class FirebaseResponseModel
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public List<string>? FailedTokens { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
    }
}