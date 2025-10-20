using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class TokenBlacklist
{
    public ulong Id { get; set; }

    public string Token { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
}
