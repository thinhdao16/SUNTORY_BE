using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class ChatInfo
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? AvatarRoomChat { get; set; }

    public int Type { get; set; }

    public int? Topic { get; set; }

    public ulong? LastMessageId { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public string? SessionChatId { get; set; }

    public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

    public virtual ICollection<ChatParticipant> ChatParticipants { get; set; } = new List<ChatParticipant>();

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ChatMessage? LastMessage { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }
}
