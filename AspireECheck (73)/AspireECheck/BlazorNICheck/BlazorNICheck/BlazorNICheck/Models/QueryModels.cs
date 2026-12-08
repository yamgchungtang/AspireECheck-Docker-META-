//using AutoMapper;
using System.ComponentModel.DataAnnotations;

namespace BlazorAdminV3.Models
{
    /// <summary>
    /// 報表查詢輸入 - 使用者登 出/入 明細表
    /// 輸入欄位: 識別號, 分行別, 登 出/入 類別, 登 出/入 日期(西元)(起/迄)
    /// </summary>
    public class WebBCPQueryInputViewing /* : ModelCacheBase */
    {
        [Newtonsoft.Json.JsonProperty("p_ID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[識別號]最多只能輸入 50 字元...")]
        //[Required(ErrorMessage = "[識別號]不得 輸入空字串/為空白...")]
        [Display(Name = "識別號")]
        public string? p_ID { get; set; }
        //[Newtonsoft.Json.JsonProperty("p_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[System.ComponentModel.DataAnnotations.StringLength(50)]
        //[MaxLength(50, ErrorMessage = "[姓名]最多只能輸入 50 字元...")]
        ////[Required(ErrorMessage = "[姓名]不得 輸入空字串/為空白...")]
        //[Display(Name = "姓名")]
        //public string? p_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(500)]
        //[MaxLength(500, ErrorMessage = "[分行別編號]最多只能輸入 500 字元...")]
        [MaxLength(500, ErrorMessage = "[分行別]最多只能輸入 500 字元...")]
        ////[Required(ErrorMessage = "[分行別編號]不得 輸入空字串/為空白...")]
        //[Required(ErrorMessage = "[分行別]不得 輸入空字串/為空白...")]
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; }
        //[Newtonsoft.Json.JsonProperty("bankBranchName", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[System.ComponentModel.DataAnnotations.StringLength(500)]
        //[MaxLength(500, ErrorMessage = "[分行別名稱]最多只能輸入 500 字元...")]
        ////[Required(ErrorMessage = "[分行別名稱]不得 輸入空字串/為空白...")]
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        /*
        [Newtonsoft.Json.JsonProperty("dataType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "日期區域類別")]
        public string? DataType { get; set; } //0: 一般資料區域, 1: 歷史資料區域
         */

        [Newtonsoft.Json.JsonProperty("logType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "[登 出/入 類別]最多只能輸入 10 字元...")]
        //[Required(ErrorMessage = "[登 出/入 類別]不得為空白...")]
        [Display(Name = "登 出/入 類別")]
        public string? LogType { get; set; } //"": 全部, Login: 登入, Logout: 登出
        [Newtonsoft.Json.JsonProperty("logDateStart", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required(ErrorMessage = "[登 出/入 日期(西元年)(起)]不得為空白...")]
        [Display(Name = "登 出/入 日期(西元年)(起)")]
        [DisplayFormat(DataFormatString = "{0:yyyy/MM/dd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? LogDateStart { get; set; } = DateTimeOffset.Now;
        [Newtonsoft.Json.JsonProperty("logDateEnd", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required(ErrorMessage = "[登 出/入 日期(西元年)(迄)]不得為空白...")]
        [Display(Name = "登 出/入 日期(西元年)(迄)")]
        [DisplayFormat(DataFormatString = "{0:yyyy/MM/dd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? LogDateEnd { get; set; } = DateTimeOffset.Now;
        //[Newtonsoft.Json.JsonProperty("logIP", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[System.ComponentModel.DataAnnotations.StringLength(50)]
        //[MaxLength(50, ErrorMessage = "[登 出/入 IP]最多只能輸入 50 字元...")]
        ////[Required(ErrorMessage = "[登 出/入 IP]不得為空白...")]
        //[Display(Name = "登 出/入 IP Address")]
        //public string? LogIP { get; set; }
    }

    /// <summary>
    /// 報表查詢輸入 - 票據影像查詢
    /// 輸入欄位: 分行別(3 碼), 科目(2 碼), 帳號(6 碼), 金額, 票號(7 碼), 票據, 提回日期(西元年)(起/迄)
    /// </summary>
    public class WebBCPQueryInputTEST
    {
        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(5)]
        //[MaxLength(3, ErrorMessage = "[分行別編號]最多只能輸入 3 字元...")]
        [MaxLength(3, ErrorMessage = "[分行別]最多只能輸入 3 字元...")]
        ////[Required(ErrorMessage = "[分行別編號]不得 輸入空字串/為空白...")]
        //[Required(ErrorMessage = "[分行別]不得 輸入空字串/為空白...")]
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; }

        [Newtonsoft.Json.JsonProperty("subjectCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(5)]
        //[MaxLength(2, ErrorMessage = "[科目編號]最多只能輸入 2 字元...")]
        [MaxLength(2, ErrorMessage = "[科目]最多只能輸入 2 字元...")]
        ////[Required(ErrorMessage = "[科目編號]不得 輸入空字串/為空白...")]
        //[Required(ErrorMessage = "[科目]不得 輸入空字串/為空白...")]
        //[Display(Name = "科目編號")]
        [Display(Name = "科目")]
        public string? SubjectCode { get; set; } = "20";

        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[MaxLength(6, ErrorMessage = "[帳號 ID]最多只能輸入 6 字元...")]
        [MaxLength(6, ErrorMessage = "[帳號]最多只能輸入 6 字元...")]
        ////[Required(ErrorMessage = "[帳號 ID]不得 輸入空字串/為空白...")]
        //[Required(ErrorMessage = "[帳號]不得 輸入空字串/為空白...")]
        //[Display(Name = "帳號 ID")]
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }

        [Newtonsoft.Json.JsonProperty("totalAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(20)]
        [MaxLength(20, ErrorMessage = "[金額]最多只能輸入 20 字元...")]
        [RegularExpression(@"^[0-9]+(.[0-9]{2})?$", ErrorMessage = "請輸入有效金額...")]
        //[Required(ErrorMessage = "[金額]不得 輸入空字串/為空白...")]
        [Display(Name = "金額")]
        public string? TotalAmount { get; set; }

        [Newtonsoft.Json.JsonProperty("bankNoteNo", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(7, ErrorMessage = "[票號]最多只能輸入 7 字元...")]
        //[Required(ErrorMessage = "[票號]不得 輸入空字串/為空白...")]
        [Display(Name = "票號")]
        public string? BankNoteNo { get; set; }
        [Newtonsoft.Json.JsonProperty("bankNoteType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[MaxLength(5, ErrorMessage = "[票據類別]最多只能輸入 5 字元...")]
        [MaxLength(5, ErrorMessage = "[票據]最多只能輸入 5 字元...")]
        ////[Required(ErrorMessage = "[票據類別]不得 輸入空字串/為空白...")]
        //[Required(ErrorMessage = "[票據]不得 輸入空字串/為空白...")]
        //[Display(Name = "票據類別")]
        [Display(Name = "票據")]
        public string? BankNoteType { get; set; }

        [Newtonsoft.Json.JsonProperty("tDateStart", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required(ErrorMessage = "[提回日期(西元年)(起)]不得為空白...")]
        [Display(Name = "提回日期(西元年)(起)")]
        public DateTimeOffset? TDateStart { get; set; }
        [Newtonsoft.Json.JsonProperty("tDateEnd", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required(ErrorMessage = "[提回日期(西元年)(迄)]不得為空白...")]
        [Display(Name = "提回日期(西元年)(迄)")]
        public DateTimeOffset? TDateEnd { get; set; }
    }
    //----------//----------//----------//
    /// <summary>
    /// 報表查詢輸出 - 使用者登 出/入 明細表
    /// 輸出欄位: ID, 序號, 識別號, 姓名, 分行別, 登 出/入 類別, 登 出/入 日期/時間, 登 出/入 IP Address
    /// </summary>
    public class WebBCPQueryOutputViewing /* : ModelCacheBase */
    {
        [Newtonsoft.Json.JsonProperty("id", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Required]
        public Int64 Id { get; set; } = 0;
        //----------
        [Newtonsoft.Json.JsonProperty("seqNum", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [Newtonsoft.Json.JsonProperty("p_ID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        //[Required] //20250208_David
        [Display(Name = "識別號")]
        public string? P_ID { get; set; } = "";
        [Newtonsoft.Json.JsonProperty("p_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        //[Required] //20250208_David
        [Display(Name = "姓名")]
        public string? P_Name { get; set; } = "";

        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(500)]
        //[Required] //20250208_David
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; } = "";
        //[Newtonsoft.Json.JsonProperty("bankBranchName", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[System.ComponentModel.DataAnnotations.StringLength(500)]
        ////[Required] //20250208_David
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; } = "";

        [Newtonsoft.Json.JsonProperty("logType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        //[Required] //20250208_David
        [Display(Name = "登 出/入 類別")]
        public string? LogType { get; set; } = "";
        [Newtonsoft.Json.JsonProperty("logTime", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required] //20250208_David
        [Display(Name = "登 出/入 日期/時間")]
        public DateTimeOffset? LogTime { get; set; }
        [Newtonsoft.Json.JsonProperty("logIP", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        //[Required] //20250208_David
        [Display(Name = "登 出/入 IP Address")]
        public string? LogIP { get; set; } = "";

        //20250304_David(START)
        [Newtonsoft.Json.JsonProperty("logResult", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[Required]
        [Display(Name = "登 出/入 結果")]
        public string? LogResult { get; set; }
        [Newtonsoft.Json.JsonProperty("logRemark", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required]
        [Display(Name = "登 出/入 備註")]
        public string? LogRemark { get; set; }
        //20250304_David(START)
    }

    /// <summary>
    /// 報表查詢輸出 - 票據影像查詢
    /// 輸入欄位: 分行別(3 碼), 科目(2 碼), 帳號(6 碼), 金額, 票號(7 碼), 票據, 提回日期(西元年)
    /// </summary>
    public class WebBCPQueryOutputTEST
    {
        [Newtonsoft.Json.JsonProperty("id", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Required]
        public Int64 Id { get; set; } = 0;
        //----------
        [Newtonsoft.Json.JsonProperty("seqNum", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(5)]
        //[Required]
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; } = "";

        [Newtonsoft.Json.JsonProperty("subjectCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(5)]
        //[Required]
        //[Display(Name = "科目編號")]
        [Display(Name = "科目")]
        public string? SubjectCode { get; set; } = "";
		
        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[Required]
        //[Display(Name = "帳號 ID")]
        [Display(Name = "帳號")]
        public string? AccountID { get; set; } = "";
		
        [Newtonsoft.Json.JsonProperty("totalAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(20)]
        //[Required]
        [Display(Name = "金額")]
        public string? TotalAmount { get; set; } = "";
		
        [Newtonsoft.Json.JsonProperty("bankNoteNo", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[Required]
        [Display(Name = "票號")]
        public string? BankNoteNo { get; set; } = "";
        [Newtonsoft.Json.JsonProperty("bankNoteType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        //[Required]
        [Display(Name = "票據")]
        public string? BankNoteType { get; set; } = "";
		
        [Newtonsoft.Json.JsonProperty("tDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Required] //20250208_David
        [Display(Name = "提回 日期/時間")]
        public DateTimeOffset? TDate { get; set; }
    }
}
