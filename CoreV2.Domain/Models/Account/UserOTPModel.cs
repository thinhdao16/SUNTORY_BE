using System;
using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Models.Account
{
	public class UserOTPModel
	{
        public ulong UserId { get; set; }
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
        public required string OTP { get; set; }
        public DateTime ExpirationDate { get; set; }
        public ulong IsUsed { get; set; }
        public AppEnums.HashCodeType Type { get; set; }
    }
}

