using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Models.Firebase
{
    public class NotificationBatchModel
    {
        public ulong UserId { get; set; }
        public List<string> FirebaseTokens { get; set; } = new List<string>();
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? UrlImage { get; set; }
        public Dictionary<string, string> Data { get; set; } = new Dictionary<string, string>();
        public int NotificationType { get; set; }
        public List<string> QueueIds { get; set; } = new List<string>(); // IDs của các notifications đã được tổng hợp
    }
} 