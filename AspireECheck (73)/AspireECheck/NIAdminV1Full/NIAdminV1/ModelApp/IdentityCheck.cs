using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class IdentityCheck
    {
        /// <summary>
        /// AML系統查詢-系統驗證結果
        /// </summary>
        [EnumDataType(typeof(HasIt))]
        public HasIt AML_Auto { get; set; }

        /// <summary>
        /// 警示戶-系統驗證結果
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status Warning_Auto { get; set; }

        /// <summary>
        /// Z21查詢驗證-系統驗證結果
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status Z21_Auto { get; set; }

        /// <summary>
        /// Z21查詢驗證-人工驗證結果
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status Z21_Manual { get; set; }

        /// <summary>
        /// Z21查詢驗證-備註
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status Z21_Remark { get; set; }

        /// <summary>
        /// Z22查詢驗證-系統驗證結果
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status Z22_Auto { get; set; }

        /// <summary>
        /// Z22查詢驗證-人工驗證結果
        /// </summary>
        [EnumDataType(typeof(Status))]
        public Status2 Z22_Manual { get; set; }

        /// <summary>
        /// Z22查詢驗證-備註
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 Z22_Remark { get; set; }

        /// <summary>
        /// 短時間聯徵查詢次數-系統驗證結果
        /// </summary>
        public string JCIC_Auto { get; set; } = "";

        /// <summary>
        /// 短時間聯徵查詢次數-人工驗證結果
        /// </summary>
        [EnumDataType(typeof(Status2))]
        public Status2 JCIC_Manual { get; set; }

        /// <summary>
        /// 短時間聯徵查詢次數-備註
        /// </summary>
        [EnumDataType(typeof(Status3))]
        public Status3 JCIC_Remark { get; set; }

        /// <summary>
        /// 家事事件查詢-系統驗證結果
        /// </summary>
        [EnumDataType(typeof(HasIt))]
        public HasIt Judi_Auto { get; set; }

        /// <summary>
        /// 家事事件查詢-人工驗證結果
        /// </summary>
        [EnumDataType(typeof(HasIt))]
        public HasIt Judi_Manual { get; set; }
    }
}
