using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class AccountOpenCheck
    {
        /// <summary>
        /// 身分證/第二證件檢核-1
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status IdentityCheck_1 { get; set; }

        /// <summary>
        /// 身分證/第二證件檢核-2
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status IdentityCheck_2 { get; set; }

        /// <summary>
        /// 身分證/第二證件檢核-3
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status IdentityCheck_3 { get; set; }

        /// <summary>
        /// 非本人辦理開戶...檢核-1
        /// </summary>
        [Display(Name = "不適用")]
        public bool AgentCheck_1 { get; set; }

        /// <summary>
        /// 非本人辦理開戶...檢核-2
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status AgentCheck_2 { get; set; }

        /// <summary>
        /// 非本人辦理開戶...檢核-3
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status AgentCheck_3 { get; set; }

        /// <summary>
        /// 非本人辦理開戶...檢核-4
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status AgentCheck_4 { get; set; }

        /// <summary>
        /// 非本人辦理開戶...檢核-5
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status AgentCheck_5 { get; set; }

        /// <summary>
        /// 其他項目-1
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 OtherCheck_1 { get; set; }

        /// <summary>
        /// 其他項目-2
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 OtherCheck_2 { get; set; }

        /// <summary>
        /// 其他項目-3
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 OtherCheck_3 { get; set; }

        /// <summary>
        /// 其他項目-4
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 OtherCheck_4 { get; set; }

        /// <summary>
        /// 其他項目-5
        /// </summary>
        [EnumDataType(typeof(Status6))]
        public Status6 OtherCheck_5 { get; set; }

        /// <summary>
        /// 其他項目-6
        /// </summary>
        [EnumDataType(typeof(Status6))]
        public Status6 OtherCheck_6 { get; set; }

        /// <summary>
        /// 其他項目-7-1
        /// </summary>
        [EnumDataType(typeof(HasIt))]
        [Display(Name = "是否為本行既有客戶")]
        public HasIt OtherCheck_7_1 { get; set; }

        /// <summary>
        /// 其他項目-7-2
        /// </summary>
        [EnumDataType(typeof(Status4))]
        public Status4 OtherCheck_7_2 { get; set; }

        /// <summary>
        /// 其他項目-8
        /// </summary>
        [EnumDataType(typeof(HasIt))]
        [Display(Name = "是否為其他特殊行業別")]
        public HasIt OtherCheck_8 { get; set; }

        /// <summary>
        /// 其他項目-9
        /// </summary>
        [EnumDataType(typeof(Status5))]
        public Status5 OtherCheck_9 { get; set; }

        /// <summary>
        /// 其他項目-10-1
        /// </summary>
        [Display(Name = "雖有異常，惟經斟酌仍受理開戶之理由")]
        public string OtherCheck_10_1 { get; set; } = "";

        /// <summary>
        /// 其他項目-10-2
        /// </summary>
        [Display(Name = "已向客戶宣導...")]
        public bool OtherCheck_10_2 { get; set; }
    }
}
