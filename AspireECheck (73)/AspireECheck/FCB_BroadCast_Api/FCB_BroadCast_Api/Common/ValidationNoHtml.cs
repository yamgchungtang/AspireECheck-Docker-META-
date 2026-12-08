using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace FCB_BroadCast_Api.Common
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
                result.ErrorMessage = "不可有標點符號(半型)";
                return result;
            }
            return ValidationResult.Success;
        }
    }
}
