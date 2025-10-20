using System;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Account
{
	public class UserHashCodeModel : BaseModel
    {
        public ulong? UserId { get; set; }
        public required string Email { get; set; }
        public string? Firstname { get; set; }
        public string? Lastname { get; set; }
        public string Name
        {
            get
            {
                return $"{this.Firstname ?? ""} {this.Lastname ?? ""}".Trim();
            }
        }
        public required string HashCode { get; set; }
        public DateTime ExpirationDate { get; set; }
        public bool IsUsed { get; set; }
        public AppEnums.HashCodeType Type { get; set; }
        public bool IsHaveAccount
        {
            get
            {
                return UserId.HasValue;
            }
        }
    }
}

