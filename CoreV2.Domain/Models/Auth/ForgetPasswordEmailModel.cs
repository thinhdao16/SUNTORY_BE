using System;
using CoreV2.Domain.Models.Common;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Auth
{
	public class ForgetPasswordEmailModel : BaseEmailModel
    {
        [Required]
        public required string ResetLink { get; set; }
    }
}

