using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Models.Translation
{
    public class TranslationLanguageListModel : BaseModel
    {
        public string Name { get; set; } = null!;
        public string NativeName { get; set; } = null!;
        public int? OrderView { get; set; }
    }
} 