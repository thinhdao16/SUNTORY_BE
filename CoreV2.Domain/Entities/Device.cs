using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class Device
{
    public ulong Id { get; set; }

    public ulong UserId { get; set; }

    public string DeviceId { get; set; } = null!;

    public string? FirebaseToken { get; set; }

    public string? SignalRconnectionId { get; set; }

    public sbyte IsOnline { get; set; }

    public DateTime? LastOnlineDate { get; set; }

    public sbyte IsLogout { get; set; }

    public DateTime? LastLogoutDate { get; set; }

    public sbyte? IsQuiet { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User User { get; set; } = null!;
}
