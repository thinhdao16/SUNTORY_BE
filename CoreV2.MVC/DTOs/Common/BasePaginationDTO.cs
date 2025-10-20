using System.ComponentModel.DataAnnotations;

namespace CoreV2.MVC.DTOs.Common
{
    public class BasePaginationDTO
    {
        [Required]
        public required ulong PageNumber { get; set; }

        [Required]
        public required ulong PageSize { get; set; }
    }
}

