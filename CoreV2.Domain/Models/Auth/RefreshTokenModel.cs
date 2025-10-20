using System;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Auth
{
	public class RefreshTokenModel : BaseModel
    {
        public required string Value { get; set; }
        public required string Token { get; set; }
        public DateTime Expiration { get; set; }
        public string? Ipaddress { get; set; }
        public ulong IsUsed { get; set; }
        public ulong UserId { get; set; }
    }
}

