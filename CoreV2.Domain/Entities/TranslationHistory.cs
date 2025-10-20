using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class TranslationHistory
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public ulong UserId { get; set; }

    public long? FromLanguageId { get; set; }

    public long? ToLanguageId { get; set; }

    public string? OriginalText { get; set; }

    public string? Context { get; set; }

    public string? EmotionType { get; set; }

    public string? TranslatedText { get; set; }

    public string? ReverseTranslation { get; set; }

    public string? AiReviewInsights { get; set; }

    public int? Status { get; set; }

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
