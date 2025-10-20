using CoreV2.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Filters.Food
{
    public class ListFoodQueryFilter
    {
        [Required]
        public ulong HistoryId { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;
    }
}