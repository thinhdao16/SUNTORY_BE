using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class NotificationHistory
{
    public ulong Id { get; set; }

    public ulong UserId { get; set; }

    public string DeviceId { get; set; } = null!;

    public string DeviceToken { get; set; } = null!;

    public int NotificationType { get; set; }

    public string? Title { get; set; }

    public string? Body { get; set; }

    public string? ImageUrl { get; set; }

    public string? Data { get; set; }

    public sbyte IsSuccess { get; set; }

    public int AttemptCount { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime? SentDate { get; set; }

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
}
