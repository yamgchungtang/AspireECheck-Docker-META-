#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
using NIBankAttendance.Common;
using System.ComponentModel;
using System.Configuration;


namespace NIBankAttendance.InputModels
{
    public class UserSearchData
    {
        public string role { get; set; } = "";
    }

    public class UserQueryData
    {
        [ValidationNoHtml]
        [StringValidator]
        public string uid { get; set; } = "";  // startwith

        [ValidationNoHtml]
        public string uname { get; set; } = "";  // startwith

        [ValidationNoHtml]
        public string UserName { get; set; } = "";  // startwith
        public bool bUserNameExact { get; set; } = false;
        /// <summary>
        /// a sequence of role names separated by " ", ",", ";"
        /// </summary>

        [StringValidator]
        public string roles { get; set; } = "";

        public bool bRoleAny { get; set; } = true;

        /// <summary>
        /// claims list of claims to be added. separator ';'. The key-value of a claim is separated by ' ', or','; A claim ("branch", userData.branch) is added.
        /// </summary>
        [StringValidator]
        public string claims { get; set; } = "";
        public bool bClaimAny { get; set; } = true;

        /// <summary>
        /// The branch id of the user
        /// </summary>
        [StringValidator]
        public string branch { get; set; } = "";  // like
        public bool bBranchExact { get; set; } = false;

        public string udateBegin { get; set; } = "";

        public string udateEnd { get; set; } = "";

        public string ubuild { get; set; } = "";  // like
    }
}
