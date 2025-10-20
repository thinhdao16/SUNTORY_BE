using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class S3fileInfo
{
    public ulong Id { get; set; }

    public ulong UserId { get; set; }

    public ulong? ChatMessageId { get; set; }

    public string S3bucketName { get; set; } = null!;

    public string S3key { get; set; } = null!;

    public string? S3region { get; set; }

    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    public string? FileName { get; set; }

    public sbyte IsPublic { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual ChatMessage? ChatMessage { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<FoodComponent> FoodComponents { get; set; } = new List<FoodComponent>();

    public virtual ICollection<MenuTranslationHistory> MenuTranslationHistories { get; set; } = new List<MenuTranslationHistory>();

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User User { get; set; } = null!;
}
