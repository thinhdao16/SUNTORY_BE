using CoreV2.Domain.Models.Common;

namespace CoreV2.Domain.Filters.TranslationLanguage
{
    public class TranslationLanguageQueryFilter : BaseFields
    {
        public ulong Id { get; set; }
        public List<ulong>? Ids { get; set; }
    }
} 