using NIGateV3._1.Common;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Configuration;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIGateV3._1.InputModels
{
    public class InputUserDt
    {
        [ValidationNoHtml]
        [StringValidator]
        public string uid { get; set; } = "";

        [PasswordPropertyText]
        public string upass { get; set; } = ""; // name

        [ValidationNoHtml]
        public string uname { get; set; } = "";

        [ValidationNoHtml]
        public string UserName { get; set; } = "";  // id
        /// <summary>
        /// a sequence of role names separated by " ", ",", ";"
        /// </summary>

        [StringValidator]
        public string roles { get; set; } = "";

        /// <summary>
        /// claims list of claims to be added. separator ';'. The key-value of a claim is separated by ' ', or','; A claim ("branch", userData.branch) is added.
        /// </summary>
        [StringValidator]
        public string claims { get; set; } = "";

        /// <summary>
        /// The branch id of the user
        /// </summary>
        [StringValidator]
        public string branch { get; set; } = "";

        /// <summary>
        /// The key value of the initial claim
        /// </summary>
        [StringValidator]
        public string type { get; set; } = "";

        /// <summary>
        /// The value of the initial claim
        /// </summary>
        [StringValidator]
        public string value { get; set; } = "";

    }

    public class InputUserDtEx: InputUserDt
    {
        /// <summary>
        /// 銀行代號 like 0170089
        /// </summary>
        [Display(Name = "銀行代號")]
        [StringLength(7, MinimumLength = 7)]
        public string Code { get; set; } = null!;
    }
}
