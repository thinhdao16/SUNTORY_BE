using CoreV2.Domain.Models.Common;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Models.Language
{
    public class LanguageModel : BaseModel
    {
        [Required(ErrorMessage = "Please enter the language code")]
        public required override string Code { get; set; }

        [Required(ErrorMessage = "Please enter the language name")]
        public required string Name { get; set; }

        public string? Image { get; set; }
    }
}

