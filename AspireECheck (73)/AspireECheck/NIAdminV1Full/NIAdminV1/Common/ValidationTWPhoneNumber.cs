
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace NIAdminV1.Common
{
   

    public class TaiwanPhoneNumberAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not string input || string.IsNullOrWhiteSpace(input))
                return ValidationResult.Success;

            input = input.Trim();

            // Matches: 09xx-xxx-xxx, 09xxxxxxxx, 02-xxxx-xxxx, 037-xxx-xxx, etc.
            var pattern = @"^(09\d{8}|0\d{1,2}-?\d{6,8})$";
            if (Regex.IsMatch(input, pattern))
                return ValidationResult.Success;

            return new ValidationResult("請輸入有效的台灣電話號碼");
        }
    }

}
