using System.ComponentModel.DataAnnotations;
using System.Configuration;
using NIBankAttendance.Common;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIBankAttendance.InputModels
{
    public class InputDocDt : IValidatableObject
    {
        [StringLength(25)]
        [ValidationNoHtml]
        public string? nilobid { get; set; } = "";

        [StringLength(3)]
        [ValidationNoHtml]
        public string? branch { get; set; } = "";

        [LongValidator]
        public long pageNum { get; set; } = 0;

        [LongValidator]
        public long pageNum_switch { get; set; } = 0;

        [IntegerValidator]
        public int page { get; set; } = 0;

        [IntegerValidator]
        public int pageSize { get; set; } = 0;
        //*/
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (nilobid == null)
            {
                yield return new ValidationResult("不為Null", new[] { "帳號" });
            }
            if (page == 0 && pageSize == 0)
            {
                pageSize = 30;
            }
            if (pageSize > 100)
            {
                yield return new ValidationResult("不能大於100", new[] { "pageSize" });
            }
        }
        //*/
    }
}