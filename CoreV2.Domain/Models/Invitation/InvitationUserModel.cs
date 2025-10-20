using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Invitation
{
    public class InvitationUserModel
    {
        [Required(ErrorMessage = "Please input first name")]
        public required string FirstName { get; set; }

        [Required(ErrorMessage = "Please input last name")]
        public required string LastName { get; set; }

        [Required(ErrorMessage = "Please input email")]
        public required string Email { get; set; }

        public string? Phone { get; set; }
        public string? Image { get; set; }

        [Required(ErrorMessage = "Please input password")]
        public required string Password { get; set; }
    }
}

