using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class HealthCondition
{
    public ulong Id { get; set; }

    public string Name { get; set; } = null!;

    public ulong HealthConditionCategoryId { get; set; }

    public int Status { get; set; }

    public sbyte IsDefault { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual HealthConditionCategory HealthConditionCategory { get; set; } = null!;

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual ICollection<UserHealthCondition> UserHealthConditions { get; set; } = new List<UserHealthCondition>();
}
