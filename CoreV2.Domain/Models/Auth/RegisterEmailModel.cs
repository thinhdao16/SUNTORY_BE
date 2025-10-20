using System;
using System.ComponentModel.DataAnnotations;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Auth
{
	public class RegisterEmailModel : BaseEmailModel
    {
        [Required]
        public required string ConfirmationLink { get; set; }   
    }
}

