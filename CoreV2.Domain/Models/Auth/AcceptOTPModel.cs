using System;
using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Models.Auth
{
	public class AcceptOTPModel
	{
		public required string OTP { get; set; }
		public AppEnums.HashCodeType Type { get; set; }
		public AuthenticationModel? Authentication { get; set; }
    }
}

