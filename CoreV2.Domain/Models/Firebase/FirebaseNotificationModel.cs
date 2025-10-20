namespace CoreV2.Domain.Models.Firebase
{
    public class FirebaseNotificationModel
    {
        public string? Title { get; set; }
        public string? Body { get; set; }
        public string? ImageUrl { get; set; }
        public Dictionary<string, string>? Data { get; set; }
    }
}