using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class FoodComponent
{
    public ulong Id { get; set; }

    public ulong FoodId { get; set; }

    public ulong? FileInfoId { get; set; }

    public string Name { get; set; } = null!;

    public int? Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual S3fileInfo? FileInfo { get; set; }

    public virtual Food Food { get; set; } = null!;

    public virtual User? UpdateUserNavigation { get; set; }
}
