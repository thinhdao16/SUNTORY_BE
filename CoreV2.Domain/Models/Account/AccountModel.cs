using System;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Account
{
	public class AccountModel : BaseModel
    {
		public required string Firstname { get; set; }
		public required string Lastname { get; set; }
        public string Name
        {
            get
            {
                return $"{this.Firstname} {this.Lastname}";
            }
        }
        public required string Email { get; set; }
        public string? Phone { get; set; }
    }
}

