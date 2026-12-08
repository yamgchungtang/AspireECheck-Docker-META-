using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace NIAdminV1.Common
{
    public class ValidationPersonalIDorBusinessID
    {
    }



    public class TaiwanIdOrBusinessIdAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var input = value as string;
            if (string.IsNullOrWhiteSpace(input))
                return ValidationResult.Success; // Let [Required] handle empty

            if (IsValidPersonalId(input) || IsValidBusinessId(input))
                return ValidationResult.Success;

            return new ValidationResult("請輸入有效的身分證字號或統一編號");
        }

        private bool IsValidPersonalId(string id)
        {
            if (!Regex.IsMatch(id, @"^[A-Z][12]\d{8}$"))
                return false;

            string letters = "ABCDEFGHJKLMNPQRSTUVXYWZIO";
            int index = letters.IndexOf(id[0]);
            if (index == -1) return false;

            int code = index + 10;
            int sum = (code / 10) + (code % 10) * 9;

            for (int i = 1; i < 9; i++)
                sum += (id[i] - '0') * (9 - i);

            sum += (id[9] - '0');
            return sum % 10 == 0;
        }

        private bool IsValidBusinessId(string id)
        {
            if (!Regex.IsMatch(id, @"^\d{8}$"))
                return false;

            int[] weights = { 1, 2, 1, 2, 1, 2, 4, 1 };
            int sum = 0;

            for (int i = 0; i < 8; i++)
            {
                int product = (id[i] - '0') * weights[i];
                sum += (product / 10) + (product % 10);
            }

            return sum % 10 == 0 || (id[6] == '7' && (sum + 1) % 10 == 0);
        }
    }

}
