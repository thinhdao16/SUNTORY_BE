using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Country
{
    public class CountryListModel : BaseModel
    {
        public string Code { get; set; }
        public string? Name { get; set; }
        public string? PhonePrefix { get; set; }
        public string? PhonePrefixDescription { get; set; }
    }
}

