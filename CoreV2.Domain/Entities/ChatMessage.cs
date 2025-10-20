using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class ChatMessage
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

    public ulong? ReplyToMessageId { get; set; }

    public int Status { get; set; }

    public sbyte IsRevoked { get; set; }

    public sbyte IsEdited { get; set; }

    public ulong ChatInfoId { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual BotInfo? BotInfo { get; set; }

    public virtual ICollection<ChatAttachment> ChatAttachments { get; set; } = new List<ChatAttachment>();

    public virtual ChatInfo ChatInfo { get; set; } = null!;

    public virtual ICollection<ChatInfo> ChatInfos { get; set; } = new List<ChatInfo>();

    public virtual ICollection<ChatMessageReaction> ChatMessageReactions { get; set; } = new List<ChatMessageReaction>();

    public virtual ICollection<ChatParticipant> ChatParticipants { get; set; } = new List<ChatParticipant>();

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<ChatMessage> InverseReplyToMessage { get; set; } = new List<ChatMessage>();

    public virtual ChatMessage? ReplyToMessage { get; set; }

    public virtual ICollection<S3fileInfo> S3fileInfos { get; set; } = new List<S3fileInfo>();

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User? User { get; set; }
}
