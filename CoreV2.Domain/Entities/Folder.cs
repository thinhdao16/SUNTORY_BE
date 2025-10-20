using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class Folder
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public ulong? OrganizationId { get; set; }

    public int? IsDefault { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<Medium> Media { get; set; } = new List<Medium>();

    public virtual Organization? Organization { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }
}
