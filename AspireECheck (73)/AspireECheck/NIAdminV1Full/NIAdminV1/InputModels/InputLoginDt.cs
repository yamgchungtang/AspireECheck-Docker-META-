using NIAdminV1.Common;
using NIAdminV1.OutputModels;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIAdminV1.InputModels
{
    public class InputLoginDt : IValidatableObject
    {
        [StringLength(2048)]
        //[ValidationNoHtml]
        public string Uid { get; set; } = "";
        [Required]
        [StringLength(25)]
        [ValidationNoHtml]
        public string UserName { get; set; } = "";
        [Required]
        public string Password { get; set; } = "";
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            //所有收進來的資料都可以再這裡比對
            //檢驗不過會return 400
            //string pattern = @"[\W_]+";
            string pattern = @"[~!@#$%^&*()_+=\-`\[\]{}';:"".,<>/?\|]";
            string test_result = Regex.Replace(UserName ?? "", pattern, "").Trim();
            if (UserName?.Length != test_result.Length)
            {
                yield return new ValidationResult("不可有標點符號", new[] { "使用者帳號" });
            }
            if (UserName?.Length > 25)
            {
                yield return new ValidationResult("長度不可以超過25", new[] { "使用者帳號" });
            }
        }


        public class UserConfirmData
        {
            public string strErrorCode { get; set; } = "";
            public string strError_Message { get; set; } = "";
            public string userID { get; set; } = ""; // agent id
            public string userName { get; set; } = "";
            public string branchID { get; set; } = "";

            public string group { get; set; } = "";
            public string IP { get; set; } = "";

        }
        //
    }


}
