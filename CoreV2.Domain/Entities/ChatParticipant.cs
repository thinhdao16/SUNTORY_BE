using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class ChatParticipant
{
    public ulong Id { get; set; }

    public ulong ChatInfoId { get; set; }

    public ulong? UserId { get; set; }

    public ulong? BotInfoId { get; set; }

    public ulong? LastReadMessageId { get; set; }

    public long? UnreadCount { get; set; }

    public int Type { get; set; }

    public sbyte IsQuiet { get; set; }

    public int? Role { get; set; }

    public sbyte IsAdmin { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual BotInfo? BotInfo { get; set; }

    public virtual ChatInfo ChatInfo { get; set; } = null!;

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ChatMessage? LastReadMessage { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User? User { get; set; }
}
