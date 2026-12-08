using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIBankAttendance.Common
{
    public class ValidationIsBase64 : ValidationAttribute
    {
        protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
        {
            ValidationResult result = new("");
            if (value == null)
            {
                result.ErrorMessage = "不可為Null";
                return result;
            }
            string base64 = value + "";
            base64 = base64.Trim();
            if (base64.Split(',').Length == 2)
            {
                base64 = base64.Split(",")[1];
            }
            bool test_result = (base64.Length % 4 == 0)
                && Regex.IsMatch(base64, @"^[a-zA-Z0-9\+/]*={0,3}$", RegexOptions.None);
            if (!test_result)
            {
                result.ErrorMessage = "不是Base64";
                return result;
            }
            return ValidationResult.Success;
        }
    }
}
