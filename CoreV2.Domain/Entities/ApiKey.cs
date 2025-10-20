using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class ApiKey
{
    public ulong Id { get; set; }

    public ulong? UserId { get; set; }

    public ulong? OrganizationId { get; set; }

    public string ApiKeyValue { get; set; } = null!;

    public DateTime ExpiryDate { get; set; }

    public bool? IsActive { get; set; }

    public int Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual Organization? Organization { get; set; }

    public virtual User? UpdateUserNavigation { get; set; }

    public virtual User? User { get; set; }
}
