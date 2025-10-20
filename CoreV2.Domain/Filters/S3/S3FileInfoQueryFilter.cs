using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Filters.S3
{
    public class S3FileInfoQueryFilter
    {
        public ulong? UserId { get; set; }
        public ulong? Id { get; set; }
        public int? Status { get; set; } = Convert.ToInt32(AppEnums.NormalStatus.Active);
    }
}