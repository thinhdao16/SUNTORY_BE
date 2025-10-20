using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class Country
{
    public ulong Id { get; set; }

    public string Code { get; set; } = null!;

    public string? Name { get; set; }

    public string? PhonePrefix { get; set; }

    public string? PhonePrefixDescription { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<Organization> OrganizationCountries { get; set; } = new List<Organization>();

    public virtual ICollection<Organization> OrganizationPhoneCountries { get; set; } = new List<Organization>();

    public virtual User? UpdateUserNavigation { get; set; }
}
