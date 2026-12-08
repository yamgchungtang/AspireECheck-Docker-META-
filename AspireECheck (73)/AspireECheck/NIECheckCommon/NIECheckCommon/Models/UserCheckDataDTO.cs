using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Models
{
    public class CheckFillingDataDTO
    {
        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字  EK0214895  keep
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo { get; set; }

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年)  keep
        /// </summary>
        // [StringLength(12, MinimumLength = 12)]
        [Required]
        [Display(Name = "發票日")]
        public string checkD { get; set; }


        /// <summary>
        ///   支存帳號 台灣銀行埔里分行 +發票人帳號(支存帳號) 01-017-1234
        /// </summary>
        // [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "付款行支存帳號")]
        public string drwrAcctNo { get; set; }



        /// <summary>
        /// 受款人   payeeIdNo + 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(90, MinimumLength = 4)]
        [Required]
        [Display(Name = "受款人")]
        public string payeeAcctInfo { get; set; }


        /// <summary>
        /// 金額，單位為元，必須為整數 keep
        /// </summary>
        [Required]
        [Display(Name = "金額")]
        public string amtString { get; set; } = string.Empty;


        /// <summary>
        /// 金額，單位為元，必須為整數 keep
        /// </summary>
        [Required]
        [Display(Name = "金額")]
        public string amt { get; set; } = string.Empty;

        [Required]
        [Display(Name = "付 款 行")]
        public string drwrBank { get; set; } = string.Empty;

        /// <summary>
        /// 是否禁止背書轉讓，
        /// </summary>
        [Display(Name = "禁止背書轉讓")]
        public bool payeeOnly { get; set; }

        public string MICRString { get; set; } = string.Empty;


    }

    //public class UnsignedDataPayload7_1
    //{
    //    // 新增查詢帳號
    //    public string AccountNo { get; set; } = string.Empty;

    //    // 新增查詢銀行代碼
    //    public string BankCode { get; set; } = string.Empty;

    //    // 新增查詢日期
    //    public DateTime QueryDate { get; set; } = DateTime.Today;

    //    // ...原有欄位...
    //}
}
