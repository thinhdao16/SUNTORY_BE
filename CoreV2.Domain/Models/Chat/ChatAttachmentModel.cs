using System;

namespace CoreV2.Domain.Models.Chat
{
    public class ChatAttachmentModel
    {
        public ulong Id { get; set; }
        public ulong ChatMessageId { get; set; }
        public string? FileUrl { get; set; }
        public int FileType { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public DateTime? CreateDate { get; set; }
        
        // Thông tin user đã tạo attachment
        public UserModel? CreateUser { get; set; }
    }
} 