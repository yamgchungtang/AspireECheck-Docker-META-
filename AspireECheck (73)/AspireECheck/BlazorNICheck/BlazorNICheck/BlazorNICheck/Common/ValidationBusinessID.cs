using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;


namespace NIAdminV1.Common
{
    public class TaiwanBusinessIdAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var id = value as string;

            if (string.IsNullOrWhiteSpace(id))
                return ValidationResult.Success; // Let [Required] handle null or empty

            if (!Regex.IsMatch(id, @"^\d{8}$"))
                return new ValidationResult("統一編號必須是8位數字");

            int[] weights = { 1, 2, 1, 2, 1, 2, 4, 1 };
            int sum = 0;

            for (int i = 0; i < 8; i++)
            {
                int product = (id[i] - '0') * weights[i];
                sum += (product / 10) + (product % 10);
            }

            bool valid = sum % 10 == 0 || (id[6] == '7' && (sum + 1) % 10 == 0);

            return valid ? ValidationResult.Success : new ValidationResult("統一編號格式錯誤");
        }
    }

}
