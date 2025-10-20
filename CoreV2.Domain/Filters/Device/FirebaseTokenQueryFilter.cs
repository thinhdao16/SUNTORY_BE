using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Constants;

namespace CoreV2.Domain.Filters.Device
{
    public class FirebaseTokenQueryFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public List<ulong>? Ids { get; set; }
        public int? Status { get; set; } = (int)AppEnums.NormalStatus.Active;
    }
}