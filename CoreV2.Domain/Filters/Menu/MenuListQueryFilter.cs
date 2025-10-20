using CoreV2.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Filters.Menu
{
    public class MenuListQueryFilter
    {
        [Required]
        public ulong UserId { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;
    }
}