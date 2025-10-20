using System;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Common
{
	public class BaseDetailQuery : BaseFields
    {
        [Required]
        public required ulong Id { get; set; }
    }
}

