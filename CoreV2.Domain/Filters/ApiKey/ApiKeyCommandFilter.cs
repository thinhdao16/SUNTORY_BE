using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.ApiKey
{
    public class ApiKeyCommandFilter : BaseFields
    {
        public ulong? Id { get; set; }
        public string? ApiKeyValue { get; set; }
        public List<ulong>? Ids { get; set; }
    }
}

