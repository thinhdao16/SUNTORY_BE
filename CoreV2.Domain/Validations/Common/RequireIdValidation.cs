using System.ComponentModel.DataAnnotations;

namespace CoreV2.Domain.Validations.Common
{
    public class RequireIdValidation : ValidationAttribute
    {
        public RequireIdValidation()
        {

        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value == null || Convert.ToUInt64(value) < 1)
            {
                return new ValidationResult(ErrorMessage);
            }

            return ValidationResult.Success;
        }
    }
}

