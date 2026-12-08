using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIBankAttendance.Common
{
    public class ValidationNoHtml : ValidationAttribute
    {
        protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
        {
            ValidationResult result = new("");
            if (value == null)
            {
                result.ErrorMessage = "不可為Null";
                return result;
            }
            string originalString = value + "";
            //string pattern = @"[\W_]+";
            string pattern = @"[~!@#$%^&*()_+=\-`\[\]{}';:"".,<>/?\|]";
            string test_result = Regex.Replace(originalString, pattern, "").Trim();
            if (originalString.Length != test_result.Length)
            {
                result.ErrorMessage = "不可有Html符號";
                return result;
            }
            return ValidationResult.Success;
        }
    }
}
