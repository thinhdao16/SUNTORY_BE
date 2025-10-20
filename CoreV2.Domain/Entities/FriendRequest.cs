using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class FriendRequest
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public ulong FromUserId { get; set; }

    public ulong ToUserId { get; set; }

    public int InviteStatus { get; set; }

    public string? InviteMessage { get; set; }

    public int InviteType { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual User FromUser { get; set; } = null!;

    public virtual User ToUser { get; set; } = null!;

    public virtual User? UpdateUserNavigation { get; set; }
}
