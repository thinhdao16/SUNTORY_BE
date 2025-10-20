using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Food;

namespace CoreV2.Domain.Models.MenuTranslation
{
    public class MenuTranslationHistoryModel
    {
        public ulong Id { get; set; }
        public ulong FileInfoId { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;
        public DateTime? CreateDate { get; set; }
        public int? TotalFood { get; set; } = 0;
    }
}