using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class ChatAttachment
{
    public ulong Id { get; set; }

    public ulong ChatMessageId { get; set; }

    public string? FileUrl { get; set; }

    public int FileType { get; set; }

    public string? FileName { get; set; }

    public long? FileSize { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual ChatMessage ChatMessage { get; set; } = null!;

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }
}
