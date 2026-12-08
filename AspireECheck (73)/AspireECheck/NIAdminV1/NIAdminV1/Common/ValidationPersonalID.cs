using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace NIAdminV1.Common
{
    public class TaiwanPersonalIdAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var id = value as string;

            if (string.IsNullOrWhiteSpace(id))
                return ValidationResult.Success; // Let [Required] handle empty case

            if (!Regex.IsMatch(id, @"^[A-Z][12]\d{8}$"))
                return new ValidationResult("身分證字號格式錯誤");

            string letters = "ABCDEFGHJKLMNPQRSTUVXYWZIO";
            int index = letters.IndexOf(id[0]);
            if (index == -1)
                return new ValidationResult("身分證字號地區碼無效");

            int code = index + 10;
            int sum = (code / 10) + (code % 10) * 9;

            for (int i = 1; i < 9; i++)
                sum += (id[i] - '0') * (9 - i);

            sum += (id[9] - '0');

            if (sum % 10 != 0)
                return new ValidationResult("身分證字號無效");

            return ValidationResult.Success;
        }
    }

}
