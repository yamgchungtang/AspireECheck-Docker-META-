using System.ComponentModel.DataAnnotations;
using System.Configuration;
using FCB_BroadCast_Api.Common;

namespace FCB_BroadCast_Api.InputModels
{
    public class InputMessageDt
    {
        [StringValidator]
        [StringLength(10)]
        [ValidationNoHtml]
        public string CToBranch { get; set; } = "";
        [StringValidator]
        [StringLength(10)]
        [ValidationNoHtml]
        public string CSource { get; set; } = "";
        [StringValidator]
        [StringLength(200)]
        //[ValidationNoHtml]
        public string CTitle { get; set; } = "";
        [StringValidator]
        [StringLength(200)]
        //[ValidationNoHtml]
        public string CContent { get; set; } = "";
    }
}
