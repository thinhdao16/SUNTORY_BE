using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CoreV2.Domain.Models.Chat
{
    public class ChatMessageListModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public ulong? UserId { get; set; }
        public ulong? BotInfoId { get; set; }
        public string? MessageText { get; set; }
        public int MessageType { get; set; }
        public int SenderType { get; set; }
        public sbyte HasAttachment { get; set; }
        public sbyte IsRead { get; set; }
        public sbyte IsRevoked { get; set; }
        public sbyte IsEdited { get; set; }
        public long UnreadCount { get; set; }
        public ulong? ReplyToMessageId { get; set; }
        public string? ReplyToMessageCode { get; set; }
        public int Status { get; set; }
        public ulong ChatInfoId { get; set; }
        public DateTime? CreateDate { get; set; }
        public string? UserName { get; set; }
        public string? BotName { get; set; }
        public string? UserAvatar { get; set; }
        public string? BotAvatarUrl { get; set; }
        public List<ChatAttachmentModel> ChatAttachments { get; set; } = new List<ChatAttachmentModel>();
        public string? TempId { get; set; }
        public bool IsNotifyRoomChat { get; set; } = true;
        
        // Thêm thông tin ChatInfo
        public ChatInfoModel? ChatInfo { get; set; }
        
        // Thêm thông tin BotInfo đầy đủ
        public BotInfoModel? BotInfo { get; set; }
        
        // Thêm thông tin UserChatMessage để chứa tin nhắn của user
        public ChatMessageListModel? UserChatMessage { get; set; }
        
        // Thêm thông tin ReplyToMessage để chứa tin nhắn được reply
        public ChatMessageListModel? ReplyToMessage { get; set; }
        
        // Danh sách reaction cho tin nhắn
        public List<ChatMessageReactionModel> Reactions { get; set; } = new List<ChatMessageReactionModel>();
        
        // Danh sách các user đã đọc tin nhắn này
        public List<UserHasReadModel> UserHasRead { get; set; } = new List<UserHasReadModel>();
    }

    public class BotInfoModel
    {
        public ulong Id { get; set; }
        public string Code { get; set; } = null!;
        public string? Name { get; set; }
        public string? AvatarUrl { get; set; }
        public int Status { get; set; }
        public DateTime? CreateDate { get; set; }
    }

    // Thêm model phụ cho reaction
    public class ChatMessageReactionModel
    {
        public ulong ReactionTypeId { get; set; }
        public string ReactionTypeName { get; set; } = null!;
        public string ReactionTypeEmoji { get; set; } = null!;
        public ulong UserId { get; set; }
        public string? UserName { get; set; }
    }
    
    // Model cho user đã đọc tin nhắn
    public class UserHasReadModel
    {
        public ulong UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserAvatar { get; set; }
        public DateTime? ReadTime { get; set; }
    }
} 