using System;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Auth
{
	public class ForgetPasswordOTPEmailModel : BaseEmailModel
    {
        public required string OTP { get; set; }
    }
}

