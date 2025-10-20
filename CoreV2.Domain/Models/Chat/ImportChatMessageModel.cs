using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Chat
{
    public class ImportChatMessageModel
    {
        [Required(ErrorMessage = "Chat code is required")]
        public string ChatCode { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Message text is required")]
        public string MessageText { get; set; } = string.Empty;
        
        public int MessageType { get; set; } = 1; // 1: Text, 2: Image, 3: File...
        
        public int SenderType { get; set; } = 1; // 1: User, 2: Bot
        
        public ulong? ReplyToMessageId { get; set; }
        
        public List<ChatAttachmentModel>? Attachments { get; set; }
    }
} 