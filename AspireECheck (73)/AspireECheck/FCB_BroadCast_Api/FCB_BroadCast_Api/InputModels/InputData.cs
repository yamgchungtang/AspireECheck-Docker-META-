using FCB_BroadCast_Api.Common;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Text.RegularExpressions;

namespace FCB_BroadCast_Api.InputModels
{
    public class InputData: IValidatableObject
    {
        public List<string> CSources { get; set; } = new List<string>();
        [StringValidator]
        [StringLength(10)]
        [ValidationNoHtml]
        public string Branch { get; set; } = "";
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            //string pattern = @"[\W_]+";
            string pattern = @"[~!@#$%^&*()_+=\-`\[\]{}';:"".,<>/?\|]";
            foreach (var item in CSources)
            {
                string test_result = Regex.Replace(item ?? "", pattern, "").Trim();
                if (item?.Length != test_result.Length)
                {
                    yield return new ValidationResult("不可有Html符號", new[] { "cSource" });
                    break;
                }
                if (item?.Length > 10)
                {
                    yield return new ValidationResult("長度不可以超過10", new[] { "cSource" });
                    break;
                }
            }
        }
        //End
    }
}
