using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.ApiKey
{
    public class ApiKeyListModel : BaseModel
    {
        public string ApiKeyValue { get; set; } = null!;
        public ulong? UserId { get; set; }

        public DateTime? ExpiryDate { get; set; }
    }
}

