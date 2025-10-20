using CoreV2.Domain.Models.Common;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Invitation
{
    public class InvitationEmailModel : BaseEmailModel
    {
        [Required]
        public required string OrganizationName { get; set; }

        [Required]
        public required string OrganizationUserRole { get; set; }

        [Required]
        public required string AcceptLink { get; set; }
    }
}

