using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Language
{
    public class LanguageListModel : BaseModel
    {
        public required string Name { get; set; }
        public string? Image { get; set; }
    }
}

