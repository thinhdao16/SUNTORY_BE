using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Models.Firebase
{
    public class NotificationQueueModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public List<ulong> UserIds { get; set; } = new List<ulong>();
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? UrlImage { get; set; }
        public Dictionary<string, string> Data { get; set; } = new Dictionary<string, string>();
        public int NotificationType { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int Priority { get; set; } = 1; // 1: Thấp, 2: Trung bình, 3: Cao
    }
} 