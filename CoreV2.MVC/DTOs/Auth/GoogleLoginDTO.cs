using System.ComponentModel.DataAnnotations;

namespace CoreV2.MVC.DTOs.Auth
{
    public class GoogleLoginDTO
    {
        [Required]
        public required string Token { get; set; }

        public string? ProviderId { get; set; }
    }
} 