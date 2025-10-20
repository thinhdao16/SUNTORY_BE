using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Filters.S3
{
    public class S3KeysQueryFilter
    {
        public List<ulong>? ChatMessageIds { get; set; }
        public int? Status { get; set; } = Convert.ToInt32(AppEnums.NormalStatus.Active);
    }
}