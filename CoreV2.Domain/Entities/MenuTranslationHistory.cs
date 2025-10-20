using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class MenuTranslationHistory
{
    public ulong Id { get; set; }

    public ulong UserId { get; set; }

    public ulong FileInfoId { get; set; }

    public int? Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual S3fileInfo FileInfo { get; set; } = null!;

    public virtual ICollection<Food> Foods { get; set; } = new List<Food>();

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User User { get; set; } = null!;
}
