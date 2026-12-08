using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Models
{
    /// <summary>
    /// 表示電子支票 (eCheck) 登入和驗證所需的數據，包括付款人、收款人和
    /// 交易詳情。
    /// </summary>
    /// <remarks>This class encapsulates information necessary for eCheck processing, such as bank codes,
    /// account numbers, and identity verification fields. It is typically used to transfer eCheck login data between
    /// client and server in banking or financial applications. All required fields must be populated according to the
    /// specified formats to ensure successful validation and processing.</remarks>
    public class ECheckLoginData
    {
        ///// <summary>
        ///// 支票號碼，前2 位為英文字軌，後7位為數字
        ///// </summary>
        //[StringLength(9, MinimumLength = 9)]
        //[Required]
        //public string checkNo { get; set; }

        ///// <summary>
        ///// 發票日，格式為yyyyMMdd (西元年) 
        ///// </summary>
        //[StringLength(8, MinimumLength = 8)]
        //[Required]
        //public string checkD { get; set; }
        ///// <summary>
        ///// 幣別代號，固定使用"TWD"台幣
        ///// </summary>
        //[StringLength(3, MinimumLength = 3)]
        //[Required]
        //public string currCod { get; set; } = "TWD";

        ///// <summary>
        ///// 金額，單位為元，必須為整數
        ///// </summary>
        //[Required]
        //public int amt { get; set; }

        ///// <summary>
        ///// 票據種類，如以下值： "61": 電子支票
        ///// </summary>
        //[StringLength(2, MinimumLength = 2)]
        //[Required]
        //public string checkType { get; set; } = "61";

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [Display(Name = "付款行代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "發票人帳號")]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 提示行代號  3碼銀行代碼+4 碼分行代碼
        /// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //[Display(Name = "提示行代號")]
        //public string payeeBkCod { get; set; }

        /// <summary>
        /// IP 
        /// </summary>
        [Display(Name = "IP")]
        public string IP { get; set; }

        /// <summary>
        /// [Display(Name = "IP")] or role ,  one only
        /// </summary>
        [Display(Name = "group")]
        public string group { get; set; }
        /// <summary>
        /// error check string  encrypyion of drwrAcctNo
        /// </summary>
        [Display(Name = "MAC")]
        public string strError_Message { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        //[StringLength(16, MinimumLength = 16)]
        //[Required]
        //public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        //[StringLength(2, MinimumLength = 2)]
        //[Required]
        //public string payeeNo { get; set; }

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        //[StringLength(534, MinimumLength = 1)]
        //[Required]
        //public string payeeIdNo { get; set; }
    }


    public class InputLoginDtViewing //20241224_David_使用者登入
    {
        [System.ComponentModel.DataAnnotations.StringLength(25)]
        //[Required]
        [Editable(false)]
        [Display(AutoGenerateField = false, Name = "UId")]
        public string? Uid { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(25)]
        [MaxLength(25, ErrorMessage = "[使用者識別號]最多只能輸入 25 字元...")]
        [Required(ErrorMessage = "[使用者識別號]不得 輸入空字串/為空白...")]
        [Display(Name = "使用者識別號")]
        public string UserName { get; set; } = "";

        [Required(ErrorMessage = "[使用者密碼]不得 輸入空字串/為空白...")]
        [Display(Name = "使用者密碼")]
        public string Password { get; set; } = "";
    }


    public class UserCheckDataDTO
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
        [StringLength(16, MinimumLength = 4)]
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

}
