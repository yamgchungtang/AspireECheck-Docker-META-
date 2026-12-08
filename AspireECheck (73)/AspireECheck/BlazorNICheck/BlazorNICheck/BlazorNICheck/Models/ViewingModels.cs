//using AutoMapper;
using BlazorAdminV3;
using BlazorNICheck;
using System.ComponentModel.DataAnnotations;

namespace BlazorAdminV3.Models
{
    public class BankBranchCodeViewing : IValidatableObject //作業維護設定 - 分行別維護(20231101_David)
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(10)]
        [Required]
        [Display(Name = "分行別編號")]
        public string BankBranchCode { get; set; }

        [StringLength(15)]
        [Required]
        [Display(Name = "分行別名稱")]
        public string BankBranchName { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }

    public class BCPFormCodeViewing : IValidatableObject //作業維護設定 - 表單編號維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(50)]
        [Required]
        [Display(Name = "表單編號")]
        public string FormCode { get; set; }

        [StringLength(256)]
        [Required]
        [Display(Name = "表單名稱")]
        public string FormName { get; set; }

        [DataType(DataType.Upload)]
        //[FileExtensions(Extensions = "pdf")]
        [Required]
        [Display(Name = "PDF 檔案")]
        public IFormFile formFile { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }

    public class BCPRoleGroupViewing : IValidatableObject //作業維護設定 - 角色群組維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(45)]
        [Required]
        [Display(Name = "功能名稱")]
        public string ActionName { get; set; }

        [StringLength(100)]
        [Required]
        [Display(Name = "功能 URL")]
        public string ActionURL { get; set; }

        [StringLength(100)]
        [Required]
        [Display(Name = "許可角色")]
        public string ActionAcceptRoles { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }

    public class GenericDecisionViewing : IValidatableObject //作業維護設定 - 決策維護
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[功能名稱]最多只能輸入 100 字元...")] //20241224_David
        //[Required(ErrorMessage = "[功能名稱]不得為空白...")] //20241224_David
        public string? ActionName { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(500)] //20241224_David
        [MaxLength(500, ErrorMessage = "[功能 URL]最多只能輸入 500 字元...")] //20241224_David
        [Required(ErrorMessage = "[功能 URL]不得為空白...")] //20241224_David
        [Display(Name = "功能 URL")]
        public string ActionURL { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[許可角色]最多只能輸入 100 字元...")] //20241224_David
        //[Required(ErrorMessage = "[許可角色]不得為空白...")] //20241224_David
        [Display(Name = "許可角色")]
        public string? ActionAcceptRoles { get; set; }
        //----------
        //[Required(ErrorMessage = "[Format]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "Format")]
        public string? Format { get; set; }

        //[Required(ErrorMessage = "[Validations]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "Validations")]
        public string? Validations { get; set; }
        //----------
        //[Required(ErrorMessage = "[Params]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "Params")]
		public string? Params { get; set; }
        //[Required(ErrorMessage = "[FEELExp]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "FEELExp")]
		public string? FeelExp { get; set; }
        //[Required(ErrorMessage = "[ToDo]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "ToDo")]
		public string? ToDo { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }

	public class InputUserDtViewing : InputUserDt //作業維護設定 - 使用者維護
	{
		public int index { get; set; } = 0;
        //----------
        //----------
        public List<ComboboxDataViewing> RoleDetails { get; set; } = new();
        public List<ClaimViewing> ClaimDetails { get; set; } = new();
    }
    //-----
	public class ComboboxDataViewing : ComboboxData //作業維護設定 - 角色維護
    {
        [Display(Name = "編號")]
        public int index { get; set; } = 0;
	}

    public class RoleDataViewing : ComboboxData //作業維護設定 - 角色維護
    {
        [Display(Name = "編號")]
        public int index { get; set; } = 0;
        //----------
        //----------
        public List<ClaimViewing> ClaimDetails { get; set; } = new();
    }
    //----
    public class ClaimViewing //作業維護設定 - 角色維護=>聲明維護
    {
        //public string? Id { get; set; } = "";
        public Int64 Id { get; set; }
        //----------
        [Display(Name = "編號")]
        public int index { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "聲明類型")]
        public string? ClaimType { get; set; } = "";

        [Required]
        [Display(Name = "聲明值")]
        public string? ClaimValue { get; set; } = "";
	}
	//----------//----------//----------//----------//----------//
	/// <summary>
	/// 當日影像查詢 - 案件清單
	/// 輸入欄位: 分行別, 客戶 ID, 案件狀態, 操作日期(西元年)(起/迄), 操作經辦編號
	/// </summary>
	public class WebBCPQueryInput
    {
        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        //[Display(Name = "客戶姓名")]
        //public string? AccountName { get; set; }

        [Newtonsoft.Json.JsonProperty("blobStatus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        [Newtonsoft.Json.JsonProperty("changeDateStart", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作日期(西元年)(起)")]
        public DateTime? ChangeDateStart { get; set; }
        [Newtonsoft.Json.JsonProperty("changeDateEnd", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作日期(西元年)(迄)")]
        public DateTime? ChangeDateEnd { get; set; }

        [Newtonsoft.Json.JsonProperty("p_ID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作經辦編號")]
        public string? P_ID { get; set; }
        //[Display(Name = "操作經辦姓名")]
        //public string? P_Name { get; set; }
    }

    /// <summary>
    /// 報表查詢 - 作業狀態明細表
    /// 輸入欄位: 分行別, 客戶 ID, 交易狀態, 操作經辦編號/姓名, 操作日期(西元年)(起/迄), 覆核/刪除人員編號/姓名, 覆核/刪除日期(西元年)
    /// </summary>
    public class WebBCPQueryInput2
    {
        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[Display(Name = "分行別編號")]
        [Display(Name = "分行別")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        //[Display(Name = "客戶姓名")]
        //public string? AccountName { get; set; }

        [Newtonsoft.Json.JsonProperty("tradeStatus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "交易狀態")]
        public string? TradeStatus { get; set; }

        [Newtonsoft.Json.JsonProperty("p_ID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作經辦編號")]
        public string? P_ID { get; set; }
        [Newtonsoft.Json.JsonProperty("p_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作經辦姓名")]
        public string? P_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("changeDateStart", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作日期(西元年)(起)")]
        public System.DateTime? ChangeDateStart { get; set; }
        [Newtonsoft.Json.JsonProperty("changeDateEnd", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作日期(西元年)(迄)")]
        public System.DateTime? ChangeDateEnd { get; set; }

        [Newtonsoft.Json.JsonProperty("a_ID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核/刪除人員編號")]
        public string? A_ID { get; set; }
        [Newtonsoft.Json.JsonProperty("a_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核/刪除人員姓名")]
        public string? A_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("approveDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核/刪除日期(西元年)")]
        public System.DateTime? ApproveDate { get; set; }
    }
    //----------//----------//----------//----------//
    /// <summary>
    /// 當日影像查詢 - 案件清單
    /// </summary>
    public class WebBCPLogReport //20231101_David
    {
        [Newtonsoft.Json.JsonProperty("id", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public long Id { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("seqNum", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "序號")]
        public int SeqNum { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("tradeID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "案件編號")]
        public string? TradeID { get; set; }

        [Newtonsoft.Json.JsonProperty("blobID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "交易代號")]
        public string? BlobID { get; set; }

        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        [Newtonsoft.Json.JsonProperty("accountName", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "客戶姓名")]
        public string? AccountName { get; set; }

        [Newtonsoft.Json.JsonProperty("blobStatus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        [Newtonsoft.Json.JsonProperty("p_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作經辦")]
        public string? P_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("changeTime", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作時間")]
        public System.DateTime? ChangeTime { get; set; }

        [Newtonsoft.Json.JsonProperty("a_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核主管")]
        public string? A_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("approveDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核時間")]
        public System.DateTime? ApproveDate { get; set; }
    }

    /// <summary>
    /// 報表查詢 - 作業狀態明細表
    /// </summary>
    public class WebBCPLogReport2
    {
        [Newtonsoft.Json.JsonProperty("id", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public long Id { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("seqNum", Required = Newtonsoft.Json.Required.DisallowNull, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "序號")]
        public int SeqNum { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("tradeID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "案件編號")]
        public string? TradeID { get; set; }

        [Newtonsoft.Json.JsonProperty("blobID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "交易代號")]
        public string? BlobID { get; set; }

        [Newtonsoft.Json.JsonProperty("accountID", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }

        [Newtonsoft.Json.JsonProperty("bankBranchCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "分行別編號")]
        public string? BankBranchCode { get; set; }

        [Newtonsoft.Json.JsonProperty("blobStatus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        [Newtonsoft.Json.JsonProperty("p_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作經辦")]
        public string? P_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("changeTime", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "操作時間")]
        public System.DateTime? ChangeTime { get; set; }

        [Newtonsoft.Json.JsonProperty("a_Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核/刪除人員")]
        public string? A_Name { get; set; }

        [Newtonsoft.Json.JsonProperty("approveDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [Display(Name = "覆核/刪除時間")]
        public System.DateTime? ApproveDate { get; set; }
    }

    //----------//----------//----------//----------//----------//----------//----------//----------//----------//----------//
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

    public class ChangePasswordViewing //使用者密碼修改
    {
        [System.ComponentModel.DataAnnotations.StringLength(25)] //20240611_David
        [MaxLength(25, ErrorMessage = "[使用者識別號]最多只能輸入 25 字元...")] //20241224_David
        [Editable(false)] //20240611_David
        [Required(ErrorMessage = "[使用者識別號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "使用者識別號")]
		public string UserName { get; set; } = "";

        [Editable(false)] //20240611_David
        //[Required(ErrorMessage = "[使用者(舊)密碼]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "使用者(舊)密碼")]
		public string PassOld { get; set; } = "";
        [Required(ErrorMessage = "[使用者(新)密碼]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "使用者(新)密碼")]
		public string PassNew { get; set; } = "";
        [Required(ErrorMessage = "[使用者(新)密碼確認]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "使用者(新)密碼確認")]
		public string PassNewConfirm { get; set;} = "";
    }
    //----------//----------//----------//----------//----------//
    public class GenericFormCodeViewing : IValidatableObject //通用表單編號維護
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[表單編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[表單編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "表單編號")]
        public string FormCode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(256)] //20241224_David
        [MaxLength(256, ErrorMessage = "[表單名稱]最多只能輸入 256 字元...")] //20241224_David
        [Required(ErrorMessage = "[表單名稱]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "表單名稱")]
        public string FormName { get; set; }
        //----------
        [DataType(DataType.Upload)]
        //[FileExtensions(Extensions = "pdf")]
        //[Required]
        [Display(Name = "附件 PDF 檔案")]
        public IFormFile formFile { get; set; }
        //-----
        [Required(ErrorMessage = "[附件 PDF]不得為空...")] //20241224_David
        [Display(Name = "附件 PDF")]
        public byte[] FormFileContent { get; set; }
        //[Required(ErrorMessage = "[附件 PDF 名稱不得為空...")] //20241224_David
        [Required(ErrorMessage = "[附件 PDF 檔案不得為空...")] //20241224_David
        //[Display(Name = "附件 PDF 名稱")]
        [Display(Name = "附件 PDF 檔案")] //20240925_David
        public string FormFileName { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[狀態]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[狀態]不得為空白...")] //20241224_David
        [Display(Name = "狀態")]
        public string Status { get; set; }

        [StringLength(50)] //20240925_David
        [MaxLength(50, ErrorMessage = "[經辦代碼]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[經辦代碼]不得為空白...")] //20241224_David
        [Display(Name = "經辦代碼")]
        public string AgentCode { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        //[MaxLength(100, ErrorMessage = "[批准路徑]最多只能輸入 100 字元...")] //20241224_David
        //[Required(ErrorMessage = "[批准路徑]不得為空白...")] //20241224_David
        [Display(Name = "批准路徑")]
        public string? ApprovePath { get; set; } // Pending, Normal, Reject
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[批准路徑-PM]最多只能輸入 100 字元...")] //20241224_David
        //[Required(ErrorMessage = "[批准路徑-PM]不得為空白...")] //20241224_David
        [Display(Name = "批准路徑-PM")]
        public string? ApprovePM { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[批准路徑-Manager]最多只能輸入 100 字元...")] //20241224_David
        [Required(ErrorMessage = "[批准路徑-Manager]不得為空白...")] //20241224_David
        [Display(Name = "批准路徑-Manager")]
        public string ApproveMA { get; set; }
        //-----
        [StringLength(20)] //20240925_David
        [MaxLength(20, ErrorMessage = "[核可步驟]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[核可步驟]不得為空白...")] //20241224_David
        [Display(Name = "核可步驟")]
        public string? NextStep { get; set; }
        [StringLength(50)] //20240925_David
        [MaxLength(50, ErrorMessage = "[簽核人代碼]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[簽核人代碼]不得為空白...")] //20241224_David
        [Display(Name = "簽核人代碼")]
        public string? NextStepApprover { get; set; }
        //20250103_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [MaxLength(100, ErrorMessage = "[審核意見]最多只能輸入 100 字元...")]
        //[Required(ErrorMessage = "[審核意見]不得 輸入空字串/為空白...")]
        [Display(Name = "審核意見")]
        public string? ApproveContent { get; set; }
        //20250103_David(END)
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CreateUserID { get; set; } = ""; //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? RevisionDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? RevisionUserID { get; set; } = ""; //20240925_David
        [Required]
        [Display(Name = "修訂版號")]
        public Int64 Revision { get; set; } = 0;
        //----------//----------//----------//
        //public List<GenericFormProperty>? GenericFormCodeViewingProperty { get; set; } = new List<GenericFormProperty>();
        public List<GenericFormCodeViewingProperty>? GenericFormProperties { get; set; } = new List<GenericFormCodeViewingProperty>(); //20241227_David
        //----------
        public List<GenericFormCodeViewingApproveLog>? GenericFormApproveLogs { get; set; } = new List<GenericFormCodeViewingApproveLog>(); //20250103_David
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
        //----------//----------//----------//----------//
        public Dictionary<string, string> AllProperties()
        {
            Dictionary<string, string> dic = new();


            foreach (var item in GenericFormProperties)
                dic.Add(item.Tag, item.Value);
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                if (pType.Name == typeof(DateTimeOffset).Name)
                {
                    var val = (DateTimeOffset)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("yyyyMMddHHmmss"));
                }
                else if (pType.Name == typeof(Int64).Name)
                {
                    var val = (Int64)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("D10"));
                }
                else if (pType.Name == typeof(byte[]).Name)
                {
                    var val = (byte[])pInfo.GetValue(this);


                    // convert to radix 64

                    dic.Add(pInfo.Name, Convert.ToBase64String(val));
                }
                else
                    dic.Add(pInfo.Name, pInfo.GetValue(this) as string);
            }


            return dic;
        }
        public Dictionary<string, string> AllPropertyTypes()
        {
            Dictionary<string, string> dic = new();

            foreach (var item in GenericFormProperties)
                dic.Add(item.Tag, "string");
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                dic.Add(pInfo.Name, pType.Name);
            }


            return dic;
        }
        //----------//----------//----------//
        public object GetProperty(string strName)
        {
            Dictionary<string, string> dic = new();
            //----------
            var val = GenericFormProperties.FirstOrDefault(e => e.Tag == strName);


            if (val == null)
            {
                Type type = GetType();
                //-----
                var pInfos = type.GetProperties();


                foreach (var pInfo in pInfos)
                {
                    var pType = pInfo.GetType();


                    if (pInfo.Name == strName)
                        return pInfo.GetValue(this);
                }


                return null;
            }
            else
                return val.Value;
        }
        //----------//----------//----------//
        public string GetPropertyString(string strName)
        {
            Dictionary<string, string> all = AllProperties();


            return all[strName];
        }
    }
    //----------//----------//----------//
    public class GenericFormCodeViewingProperty
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        public int index { get; set; } = 0;
        //----------
        //[ForeignKey("GenericFormCodeId")]
        [Required] //20240823_David
        public Int64 GenericFormCodeId { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[屬性標籤]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[屬性標籤]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "屬性標籤")]
        //public string? Tag { get; set; } = "";
        public string Tag { get; set; } //20240823_David
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[屬性值]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[屬性值]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "屬性值")]
        //public string? Value { get; set; } = "";
        public string Value { get; set; } //20240823_David
        //----------
        [Display(Name = "建立 日期/時間")]
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CreateUserID { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")]
        //public DateTimeOffset ModifyDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? ModifyDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? ModifyUserID { get; set; } //20240925_David
        //----------
        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }
    public class GenericFormCodeViewingApproveLog //20250103_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        public int index { get; set; } = 0;
        //----------
        //[ForeignKey("GenericFormCodeId")]
        [Required]
        public Int64 GenericFormCodeId { get; set; } = 0;
        //----------
        [StringLength(20)]
        [MaxLength(20, ErrorMessage = "[簽核步驟]最多只能輸入 20 字元...")]
        [Required(ErrorMessage = "[簽核步驟]不得為空白...")]
        [Display(Name = "簽核步驟")]
        public string ApproveStep { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[簽核人編號]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[簽核人編號]不得為空白...")]
        [Display(Name = "簽核人編號")]
        public string ApproverCode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[簽核人姓名]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[簽核人姓名]不得為空白...")]
        [Display(Name = "簽核人姓名")]
        public string ApproverName { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "[簽核狀態]最多只能輸入 10 字元...")]
        [Required(ErrorMessage = "[簽核狀態]不得為空白...")]
        [Display(Name = "簽核狀態")]
        public string Status { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [MaxLength(100, ErrorMessage = "[簽核意見]最多只能輸入 100 字元...")]
        //[Required(ErrorMessage = "[簽核意見]不得 輸入空字串/為空白...")]
        [Display(Name = "簽核意見")]
        public string? ApproveContent { get; set; }

        [Display(Name = "簽核 日期/時間")]
        [Required(ErrorMessage = "[簽核 日期/時間]不得為空白...")]
        public DateTimeOffset ApproveDateTime { get; set; }
    }

    public class NISoftRequestViewing : IValidatableObject //軟體請求維護
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[申請人編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[申請人編號]不得為空白...")] //20241224_David
        [Display(Name = "申請人編號")]
        public string ApplicantCode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[申請人姓名]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[申請人姓名]不得為空白...")] //20241224_David
        [Display(Name = "申請人姓名")]
        public string ApplicantName { get; set; }

        //[Display(Name = "申請時間")]
        [Display(Name = "申請 日期/時間")] //20240823_David
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[目標軟體]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[目標軟體]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "目標軟體")]
        public string? TargetSoftware { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[目標描述]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[目標描述]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "目標描述")]
        public string TargetDescription { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        //[MaxLength(50, ErrorMessage = "[執行什麼]最多只能輸入 50 字元...")] //20241224_David
        [MaxLength(50, ErrorMessage = "[ToDo]最多只能輸入 50 字元...")] //20241224_David
        ////[Required(ErrorMessage = "[執行什麼]不得 輸入空字串/為空白...")] //20241224_David
        //[Required(ErrorMessage = "[ToDo]不得 輸入空字串/為空白...")] //20241224_David
        //[Display(Name = "執行什麼")]
        [Display(Name = "ToDo")] //20240925_David
        public string? ToDo { get; set; }
        //----------
        [DataType(DataType.Upload)]
        //[FileExtensions(Extensions = "pdf")]
        //[Required]
        [Display(Name = "附件 PDF 檔案")]
        public IFormFile formFile { get; set; }
        //-----
        //[Required(ErrorMessage = "[附件 PDF]不得為空...")] //20241224_David
        [Display(Name = "附件 PDF")]
        public byte[]? FormFileContent { get; set; }
        ////[Required(ErrorMessage = "[附件 PDF 名稱不得為空...")] //20241224_David
        //[Required(ErrorMessage = "[附件 PDF 檔案不得為空...")] //20241224_David
        //[Display(Name = "附件 PDF 名稱")]
        [Display(Name = "附件 PDF 檔案")] //20240925_David
        public string? FormFileName { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[狀態]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[狀態]不得為空白...")] //20241224_David
        [Display(Name = "狀態")]
        public string Status { get; set; }
        //20250121_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "[狀態]最多只能輸入 10 字元...")]
        //[Required(ErrorMessage = "[狀態]不得為空白...")]
        [Display(Name = "狀態")]
        public string? Status2 { get; set; }
        //20250121_David(END)

        //[Display(Name = "批准時間")]
        [Display(Name = "批准 日期/時間")] //20240823_David
        //public DateTimeOffset ApprovalDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? ApprovalDateTime { get; set; } //20240925_David
        //-----
        //[Display(Name = "結束時間")]
        [Display(Name = "結束 日期/時間")] //20240823_David
        //public DateTimeOffset FinishDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? FinishDateTime { get; set; } //20240925_David

        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[審核主管]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[審核主管]不得為空白...")] //20241224_David
        [Display(Name = "審核主管")]
        public string? AgentCode { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[分配給]最多只能輸入 100 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分配給]不得為空白...")] //20241224_David
        [Display(Name = "分配給")]
        public string? AssognedTo { get; set; }

        [StringLength(20)] //20240925_David
        [MaxLength(20, ErrorMessage = "[核可步驟]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[核可步驟]不得為空白...")] //20241224_David
        [Display(Name = "核可步驟")]
        public string? NextStep { get; set; }
        [StringLength(50)] //20240925_David
        [MaxLength(50, ErrorMessage = "[簽核人代碼]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[簽核人代碼]不得為空白...")] //20241224_David
        [Display(Name = "簽核人代碼")]
        public string? NextStepApprover { get; set; }
        //20250103_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [MaxLength(100, ErrorMessage = "[審核意見]最多只能輸入 100 字元...")]
        //[Required(ErrorMessage = "[審核意見]不得 輸入空字串/為空白...")]
        [Display(Name = "審核意見")]
        public string? AgentContent { get; set; }
        //20250103_David(END)
        //20250121_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(450)] 
        [MaxLength(450, ErrorMessage = "[驗收內容]最多只能輸入 450 字元...")] 
        //[Required(ErrorMessage = "[驗收內容]不得為空白...")] 
        [Display(Name = "驗收內容")]
        public string? ExContent { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(450)] 
        [MaxLength(450, ErrorMessage = "[驗收備註]最多只能輸入 450 字元...")] 
        //[Required(ErrorMessage = "[驗收備註]不得為空白...")]
        [Display(Name = "驗收備註")]
        public string? ExRemark { get; set; }
        //20250121_David(END)
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CUserID { get; set; } = ""; //20240925_David
		//-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MUserID { get; set; } = ""; //20240925_David
        //----------//----------//----------//
        //public List<NISoftRequestProperty>? NISoftRequestViewingProperty { get; set; } = new List<NISoftRequestProperty>();
        public List<NISoftRequestViewingProperty>? NISoftRequestProperties { get; set; } = new List<NISoftRequestViewingProperty>();
        //----------
        public List<NISoftRequestViewingExLog>? NISoftRequestExLogs { get; set; } = new List<NISoftRequestViewingExLog>(); //20250121_David
        //----------
        public List<NISoftRequestViewingApproveLog>? NISoftRequestApproveLogs { get; set; } = new List<NISoftRequestViewingApproveLog>();
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
        //----------//----------//----------//----------//
        public Dictionary<string, string> AllProperties()
        {
            Dictionary<string, string> dic = new();


            foreach (var item in NISoftRequestProperties)
                dic.Add(item.Tag, item.Value);
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                if (pType.Name == typeof(DateTimeOffset).Name)
                {
                    var val = (DateTimeOffset)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("yyyyMMddHHmmss"));
                }
                else if (pType.Name == typeof(Int64).Name)
                {
                    var val = (Int64)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("D10"));
                }
                else if (pType.Name == typeof(byte[]).Name)
                {
                    var val = (byte[])pInfo.GetValue(this);


                    // convert to radix 64

                    dic.Add(pInfo.Name, Convert.ToBase64String(val));
                }
                else
                    dic.Add(pInfo.Name, pInfo.GetValue(this) as string);
            }


            return dic;
        }
        public Dictionary<string, string> AllPropertyTypes()
        {
            Dictionary<string, string> dic = new();

            foreach (var item in NISoftRequestProperties)
                dic.Add(item.Tag, "string");
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                dic.Add(pInfo.Name, pType.Name);
            }


            return dic;
        }
        //----------//----------//----------//
        public object GetProperty(string strName)
        {
            Dictionary<string, string> dic = new();
            //----------
            var val = NISoftRequestProperties.FirstOrDefault(e => e.Tag == strName);


            if (val == null)
            {
                Type type = GetType();
                //-----
                var pInfos = type.GetProperties();


                foreach (var pInfo in pInfos)
                {
                    var pType = pInfo.GetType();


                    if (pInfo.Name == strName)
                        return pInfo.GetValue(this);
                }


                return null;
            }
            else
                return val.Value;
        }
        //----------//----------//----------//
        public string GetPropertyString(string strName)
        {
            Dictionary<string, string> all = AllProperties();


            return all[strName];
        }
    }
    //----------//----------//----------//
    public class NISoftRequestViewingProperty
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        public int index { get; set; } = 0;
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required] //20240823_David
        public Int64 NISoftRequestId { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[備註標籤]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[備註標籤]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "備註標籤")]
        //public string? Tag { get; set; } = "";
        public string Tag { get; set; } //20240823_David
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[屬性值]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[屬性值]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "屬性值")]
        //public string? Value { get; set; } = "";
        public string Value { get; set; } //20240823_David
        //----------
        [Display(Name = "建立 日期/時間")]
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CreateUserID { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")]
        //public DateTimeOffset ModifyDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? ModifyDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? ModifyUserID { get; set; } //20240925_David
        //----------
        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }
    public class NISoftRequestViewingExLog //20250121_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        public int index { get; set; } = 0;
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required]
        public Int64 NISoftRequestId { get; set; } = 0;
        //----------
        [StringLength(20)]
        [MaxLength(20, ErrorMessage = "[驗收步驟]最多只能輸入 20 字元...")]
        [Required(ErrorMessage = "[驗收步驟]不得為空白...")]
        [Display(Name = "驗收步驟")]
        public string ExStep { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[驗收人編號]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[驗收人編號]不得為空白...")]
        [Display(Name = "驗收人編號")]
        public string ExerCode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[驗收人姓名]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[驗收人姓名]不得為空白...")]
        [Display(Name = "驗收人姓名")]
        public string ExerName { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "[驗收狀態]最多只能輸入 10 字元...")]
        [Required(ErrorMessage = "[驗收狀態]不得為空白...")]
        [Display(Name = "驗收狀態")]
        public string Status { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(450)]
        [MaxLength(450, ErrorMessage = "[驗收內容]最多只能輸入 450 字元...")]
        [Required(ErrorMessage = "[驗收內容]不得 輸入空字串/為空白...")]
        [Display(Name = "驗收內容")]
        public string ExContent { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(450)]
        [MaxLength(450, ErrorMessage = "[驗收備註]最多只能輸入 450 字元...")]
        //[Required(ErrorMessage = "[驗收備註]不得 輸入空字串/為空白...")]
        [Display(Name = "驗收備註")]
        public string? ExRemark { get; set; }

        [Display(Name = "驗收 日期/時間")]
        [Required(ErrorMessage = "[驗收 日期/時間]不得為空白...")]
        public DateTimeOffset ExDateTime { get; set; }
    }
    public class NISoftRequestViewingApproveLog //20250103_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        public int index { get; set; } = 0;
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required]
        public Int64 NISoftRequestId { get; set; } = 0;
        //----------
        [StringLength(20)]
        [MaxLength(20, ErrorMessage = "[簽核步驟]最多只能輸入 20 字元...")]
        [Required(ErrorMessage = "[簽核步驟]不得為空白...")]
        [Display(Name = "簽核步驟")]
        public string ApproveStep { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[簽核人編號]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[簽核人編號]不得為空白...")]
        [Display(Name = "簽核人編號")]
        public string ApproverCode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[簽核人姓名]最多只能輸入 50 字元...")]
        [Required(ErrorMessage = "[簽核人姓名]不得為空白...")]
        [Display(Name = "簽核人姓名")]
        public string ApproverName { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "[簽核狀態]最多只能輸入 10 字元...")]
        [Required(ErrorMessage = "[簽核狀態]不得為空白...")]
        [Display(Name = "簽核狀態")]
        public string Status { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [MaxLength(100, ErrorMessage = "[簽核意見]最多只能輸入 100 字元...")]
        //[Required(ErrorMessage = "[簽核意見]不得 輸入空字串/為空白...")]
        [Display(Name = "簽核意見")]
        public string? ApproveContent { get; set; }

        [Display(Name = "簽核 日期/時間")]
        [Required(ErrorMessage = "[簽核 日期/時間]不得為空白...")]
        public DateTimeOffset ApproveDateTime { get; set; }
    }
    //----------//----------//----------//----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class CustomerBank
    public partial class GenericCustomerBank //20241025_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(40)] //20241224_David
        [MaxLength(40, ErrorMessage = "[銀行名稱]最多只能輸入 40 字元...")] //20241224_David
        [Required(ErrorMessage = "[銀行名稱]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "銀行名稱")]
        public string Cname { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? Cdate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? Cuserid { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? Mdate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? Muserid { get; set; } //20240925_David
        //----------//----------//----------//
        public System.Collections.Generic.ICollection<GenericCustomer>? Customers { get; set; } //20241025_David
    }
    //----------//----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class Customer
    public partial class GenericCustomer //20240814_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[客戶編號]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[客戶編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "客戶編號")]
        public string Cid { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(40)] //20241224_David
        [MaxLength(40, ErrorMessage = "[銀行名稱]最多只能輸入 40 字元...")] //20241224_David
        [Required(ErrorMessage = "[銀行名稱]不得為空白...")] //20241224_David
        [Display(Name = "銀行名稱")]
        public string Cname { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(8)] //20241224_David
        [MaxLength(8, ErrorMessage = "[分行/單位 代號]最多只能輸入 8 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分行/單位 代號]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "分行/單位 代號")]
        //public string Crbranchno { get; set; }
        public string? Crbranchno { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(3)] //20241224_David
        //[MaxLength(3, ErrorMessage = "[分行/單位 代號長度]最多只能輸入 3 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分行/單位 代號長度]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "分行/單位 代號長度")]
        public string? Crbranchlen { get; set; } = "0";
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[分行/單位 名稱]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分行/單位 名稱]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "分行/單位 名稱")]
        //public string Cunit { get; set; }
        public string? Cunit { get; set; } //20250114_David

        [System.ComponentModel.DataAnnotations.StringLength(8)] //20241224_David
        [MaxLength(8, ErrorMessage = "[分行/單位 統編]最多只能輸入 8 字元...")] //20241224_David
        [RegularExpression(@"^[0-9]{8}$", ErrorMessage = "請輸入有效統一編號...")] //20240813_David
        //[Required(ErrorMessage = "[分行/單位 統編]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "分行/單位 統編")]
        //public string Ccid { get; set; }
        public string? Ccid { get; set; } //20250114_David

        [System.ComponentModel.DataAnnotations.StringLength(14)] //20241224_David
        [MaxLength(14, ErrorMessage = "[聯絡人]最多只能輸入 14 字元...")] //20241224_David
        //[Required(ErrorMessage = "[聯絡人]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "聯絡人")]
        //public string Cuser { get; set; }
        public string? Cuser { get; set; } //20250114_David

        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[電話號碼一]最多只能輸入 20 字元...")] //20241224_David
        [RegularExpression(@"^(\(\d{2,3}\))?\d{3,4}-?\d{4}(#\d{1,5})?$", ErrorMessage = "請輸入有效電話號碼...")] //20240813_David
        //[Required(ErrorMessage = "[電話號碼一]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "電話號碼一")]
        //public string CteL1 { get; set; }
        public string? CteL1 { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[電話號碼二]最多只能輸入 20 字元...")] //20241224_David
        [RegularExpression(@"^(\(\d{2,3}\))?\d{3,4}-?\d{4}(#\d{1,5})?$", ErrorMessage = "請輸入有效電話號碼...")] //20240813_David
        //[Required(ErrorMessage = "[電話號碼二]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "電話號碼二")]
        public string? CteL2 { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(16)] //20241224_David
        [MaxLength(16, ErrorMessage = "[傳真號碼]最多只能輸入 16 字元...")] //20241224_David
        [RegularExpression(@"^(\(\d{2,3}\))?\d{3,4}-?\d{4}$", ErrorMessage = "請輸入有效傳真號碼...")] //20240813_David
        //[Required(ErrorMessage = "[傳真號碼]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "傳真號碼")]
        public string? Cfax { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[城市]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[城市]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "城市")]
        //public string Ccity { get; set; }
        public string? Ccity { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[地址]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[地址]不得 輸入空字串/為空白...")] //20250114_David
        [Display(Name = "地址")]
        //public string Croad { get; set; }
        public string? Croad { get; set; } //20250114_David
        //----------
        //20241014_David
        /*
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[產品別]最多只能輸入 100 字元...")] //20241224_David
        [Required(ErrorMessage = "[產品別]不得為空白...")] //20241224_David
        [Display(Name = "產品別")]
        public string Ctype { get; set; }
		 */
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? Cdate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? Cuserid { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? Mdate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? Muserid { get; set; } //20240925_David

        [System.ComponentModel.DataAnnotations.StringLength(60)] //20241224_David
        [MaxLength(60, ErrorMessage = "[備註]最多只能輸入 60 字元...")] //20241224_David
        //[Required(ErrorMessage = "[備註]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "備註")]
        public string? Cremark { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(3)] //20241224_David
        [MaxLength(3, ErrorMessage = "[(保留欄位)]最多只能輸入 3 字元...")] //20241224_David
        //[Required(ErrorMessage = "[(保留欄位)]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "(保留欄位)")] //20240611_David
        public string? Cclasslen { get; set; } = "0";
        [System.ComponentModel.DataAnnotations.StringLength(3)] //20241224_David
        [MaxLength(3, ErrorMessage = "[(保留欄位)]最多只能輸入 3 字元...")] //20241224_David
        //[Required(ErrorMessage = "[(保留欄位)]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "(保留欄位)")] //20240611_David
        public string? Cacctnolen { get; set; } = "0";
        [System.ComponentModel.DataAnnotations.StringLength(3)] //20241224_David
        [MaxLength(3, ErrorMessage = "[(保留欄位)]最多只能輸入 3 字元...")] //20241224_David
        //[Required(ErrorMessage = "[(保留欄位)]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "(保留欄位)")] //20240611_David
        public string? Cchecklen { get; set; } = "0";
        [System.ComponentModel.DataAnnotations.StringLength(3)] //20241224_David
        [MaxLength(3, ErrorMessage = "[(保留欄位)]最多只能輸入 3 字元...")] //20241224_David
        //[Required(ErrorMessage = "[(保留欄位)]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "(保留欄位)")] //20240611_David
        public string? Cextlen { get; set; } = "0";
        //----------//----------//----------//
        //public System.Collections.Generic.ICollection<CustomerDevice> CustomerDevices { get; set; }
        public System.Collections.Generic.ICollection<GenericCustomerDevice> CustomerDevices { get; set; } //20240814_David
        //----------
        //public System.Collections.Generic.ICollection<RegMaintContract> RegMaintContracts { get; set; }
        public System.Collections.Generic.ICollection<GenericRegMaintContract> RegMaintContracts { get; set; } //20240815_David
        //-----
        public System.Collections.Generic.ICollection<GenericRegMaintPayment>? RegMaintPayments { get; set; } //20240912_David
        public System.Collections.Generic.ICollection<GenericRegMaintRpt>? RegMaintRpts { get; set; } //20240912_David
    }
    
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class DeviceNameClass
    public partial class GenericDevice //20241226_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[設備型號]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[設備型號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "設備型號")]
        public string ModelNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[設備名稱]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[設備名稱]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "設備名稱")]
        public string DeviceName { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CUserID { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MUserID { get; set; } //20240925_David
        //----------//----------//----------//
        //public System.Collections.Generic.ICollection<CustomerDevice> CustomerDevices { get; set; }
        public System.Collections.Generic.ICollection<GenericCustomerDevice>? CustomerDevices { get; set; } //20240814_David
    }
    //----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class CustomerDevice
    public partial class GenericCustomerDevice //20240814_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        //20250218_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "[合約編號]最多只能輸入 50 字元...")]
        //[Required(ErrorMessage = "[合約編號]不得 輸入空字串/為空白...")]
        [Display(Name = "合約編號")]
        public string? ContractNo1 { get; set; }
        //20250218_David(START)
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[訂單編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[訂單編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "訂單編號")]
        public string ContractNo2 { get; set; }
        //----------
        //[ForeignKey("CustomerId")]
        [Required] //20240823_David
        public Int64 CustomerId { get; set; } = 0;
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[客戶編號]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[客戶編號]不得為空白...")] //20241224_David
        [Display(Name = "客戶編號")]
        public string Cid { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(40)] //20241224_David
        [MaxLength(40, ErrorMessage = "[銀行名稱]最多只能輸入 40 字元...")] //20241224_David
        [Required(ErrorMessage = "[銀行名稱]不得為空白...")] //20241224_David
        [Display(Name = "銀行名稱")]
        public string Cname { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(8)] //20241224_David
        [MaxLength(8, ErrorMessage = "[分行/單位 代號]最多只能輸入 8 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分行/單位 代號]不得為空白...")] //20250114_David
        [Display(Name = "分行/單位 代號")]
        //public string Crbranchno { get; set; }
        public string? Crbranchno { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[分行/單位 名稱]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[分行/單位 名稱]不得為空白...")] //20250114_David
        [Display(Name = "分行/單位 名稱")]
        //public string Cunit { get; set; }
        public string? Cunit { get; set; } //20250114_David
        //----------
        //[ForeignKey("DeviceNameClassId")]
        [Required] //20240823_David
        public Int64 DeviceNameClassId { get; set; } = 0;
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[設備型號]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[設備型號]不得為空白...")] //20241224_David
        [Display(Name = "設備型號")]
        public string ModelNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[設備名稱]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[設備名稱]不得為空白...")] //20241224_David
        [Display(Name = "設備名稱")]
        public string DeviceName { get; set; }

        //[System.ComponentModel.DataAnnotations.StringLength(25)] //20241224_David
        [System.ComponentModel.DataAnnotations.StringLength(500)] //20250214_David
        //[MaxLength(25, ErrorMessage = "[設備序號]最多只能輸入 25 字元...")] //20241224_David
        [MaxLength(500, ErrorMessage = "[設備序號]最多只能輸入 500 字元...")] //20250214_David
        //[Required(ErrorMessage = "[設備序號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "設備序號")]
        public string? SerialNumber { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[設備狀態]最多只能輸入 10 字元...")] //20241224_David
        //[Required(ErrorMessage = "[設備狀態]不得為空白...")] //20241224_David
        [Display(Name = "設備狀態")]
        public string? Status { get; set; }
        //----------
        //[Required(ErrorMessage = "[安裝日期]不得為空白...")] //20241224_David
        [Display(Name = "安裝日期")]
        public DateTimeOffset? InstallDate { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CUserID { get; set; }
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MUserID { get; set; } //20240925_David
    }
    //----------//----------//----------//----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class ContractType
    public partial class GenericContractType //20240925_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [Newtonsoft.Json.JsonProperty("code", Required = Newtonsoft.Json.Required.Always)]
        [Required(ErrorMessage = "[類型編號]不得為空白...")] //20241224_David
        [Display(Name = "類型編號")] //20240925_David
        public int Code { get; set; } = 0;
        
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[類型名稱]最多只能輸入 450 字元...")] //20241224_David
        [Required(ErrorMessage = "[類型名稱]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "類型名稱")]
        public string Value { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(450)] //20241224_David
        [MaxLength(450, ErrorMessage = "[類型描述]最多只能輸入 450 字元...")] //20241224_David
        //[Required(ErrorMessage = "[類型描述]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "類型描述")]
        public string? Description { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CUserID { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MUserID { get; set; } //20240925_David
        //----------//----------//----------//
        public System.Collections.Generic.ICollection<GenericRegMaintContract> RegMaintContracts { get; set; } //20240815_David
    }
    //----------//----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class RegMaintContract
    public partial class GenericRegMaintContract //20240815_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(40)] //20241224_David
        [MaxLength(40, ErrorMessage = "[銀行名稱]最多只能輸入 40 字元...")] //20241224_David
        [Required(ErrorMessage = "[銀行名稱]不得為空白...")] //20241224_David
        [Display(Name = "銀行名稱")]
        public string Cname { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[合約編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[合約名稱]最多只能輸入 100 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約名稱]不得 輸入空字串/為空白...")] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David

        [Required(ErrorMessage = "[合約客戶]不得為空白...")] //20241224_David
        [Display(Name = "合約客戶")] //20240925_David
        public string CrCid { get; set; } //20240925_David
        [Required(ErrorMessage = "[合約類型]不得為空白...")] //20241224_David
        [Display(Name = "合約類型")] //20240925_David
        public string CrType { get; set; } //20240925_David

        [Required(ErrorMessage = "[開始日期]不得為空白...")] //20241224_David
        [Display(Name = "開始日期")]
        public System.DateTimeOffset StartDate { get; set; }
        [Required(ErrorMessage = "[結束日期]不得為空白...")] //20241224_David
        [Display(Name = "結束日期")]
        public System.DateTimeOffset EndDate { get; set; }

        [Required] //20240611_David
        [Display(Name = "是否與其他合約合併執行")]
        public bool CanCombine { get; set; }

        [Required(ErrorMessage = "[執行合同月份]不得為空白...")] //20241224_David
        [Display(Name = "執行合同月份")]
        public System.Collections.Generic.ICollection<int> MonthlyMaint { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護模式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護模式]不得為空白...")] //20241224_David
        [Display(Name = "維護模式")]
        public string MaintMode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護開始月份]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護開始月份]不得為空白...")] //20241224_David
        [Display(Name = "維護開始月份")]
        public string MaintMon { get; set; }
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[續約模式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[續約模式]不得為空白...")] //20241224_David
        [Display(Name = "續約模式")]
        public string RenewMode { get; set; }
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[付款方式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[付款方式]不得為空白...")] //20241224_David
        [Display(Name = "付款方式")]
        public string PaymentMode { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[付款開始月份]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[付款開始月份]不得為空白...")] //20241224_David
        [Display(Name = "付款開始月份")]
        public string PaymentMon { get; set; }

        //[System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20250121_David
        //[MaxLength(10, ErrorMessage = "[付款抬頭]最多只能輸入 10 字元...")] //20241224_David
        [MaxLength(50, ErrorMessage = "[付款抬頭]最多只能輸入 50 字元...")] //20250121_David
        [Required(ErrorMessage = "[付款抬頭]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "付款抬頭")]
        public string PaymentTitle { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[發票方式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[發票方式]不得為空白...")] //20241224_David
        [Display(Name = "發票方式")]
        public string PaymentList { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護單模式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護單模式]不得為空白...")] //20241224_David
        [Display(Name = "維護單模式")]
        public string RegRptMode { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[套表編號]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[套表編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "套表編號")]
        public string FormNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[特殊單位套表編號]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[特殊單位套表編號]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "特殊單位套表編號")]
        public string SpecFormNo { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[套表特殊單位]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[套表特殊單位]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "套表特殊單位")]
        public string SpecUnit { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(200)] //20241224_David
        [MaxLength(200, ErrorMessage = "[維護單備註]最多只能輸入 200 字元...")] //20241224_David
        //[Required(ErrorMessage = "[維護單備註]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "維護單備註")]
        public string? MaintRptNote { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[合約費用]最多只能輸入 20 字元...")] //20241224_David
        [RegularExpression(@"^[0-9]+(.[0-9]{2})?$", ErrorMessage = "請輸入有效金額...")] //20240813_David
        [Required(ErrorMessage = "[合約費用]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "合約費用")]
        public string Camount { get; set; } = "0";
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? KeyinID { get; set; } //20240925_David
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? Mdate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MaintID { get; set; } //20240925_David

        [System.ComponentModel.DataAnnotations.StringLength(200)] //20241224_David
        [MaxLength(200, ErrorMessage = "[備註]最多只能輸入 200 字元...")] //20241224_David
        //[Required(ErrorMessage = "[備註]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "備註")]
        public string ContractMemo { get; set; }
        //----------//----------//----------//
        //public System.Collections.Generic.ICollection<Customer> Customers { get; set; }
        public System.Collections.Generic.ICollection<GenericCustomer> Customers { get; set; } //20240814_David
        //----------
        public System.Collections.Generic.ICollection<GenericCustomerDevice> Devices { get; set; } //20250218_David
        //----------
        //public System.Collections.Generic.ICollection<ContractType> ContractTypes { get; set; }
        public System.Collections.Generic.ICollection<GenericContractType> ContractTypes { get; set; } //20240925_David
        //----------
        //public System.Collections.Generic.ICollection<RegMaintPayment> RegMaintPayments { get; set; }
        public System.Collections.Generic.ICollection<GenericRegMaintPayment> RegMaintPayments { get; set; } //20240814_David
        //public System.Collections.Generic.ICollection<RegMaintRpt> RegMaintRpts { get; set; }
        public System.Collections.Generic.ICollection<GenericRegMaintRpt> RegMaintRpts { get; set; } //20240904_David
    }
    //----------//----------//
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class RegMaintPayment
    public partial class GenericRegMaintPayment //20240814_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        //[ForeignKey("RegMaintContractId")]
        [Required] //20240823_David
        public Int64 RegMaintContractId { get; set; } = 0;
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[合約編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約編號]不得為空白...")] //20241224_David
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[合約名稱]最多只能輸入 100 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約名稱]不得為空白...")] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[編號]最多只能輸入 20 字元...")] //20241224_David
        [Required(ErrorMessage = "[編號]不得為空白...")] //20241224_David
        [Display(Name = "編號")] //20240611_David
        public string CNo { get; set; }
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[發票開立狀態]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[發票開立狀態]不得為空白...")] //20241224_David
        [Display(Name = "發票開立狀態")]
        public string PaymentStatus { get; set; }

        //[System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20250121_David
        //[MaxLength(20, ErrorMessage = "[發票抬頭]最多只能輸入 20 字元...")] //20241224_David
        [MaxLength(50, ErrorMessage = "[發票抬頭]最多只能輸入 50 字元...")] //20250121_David
        //[Required(ErrorMessage = "[發票抬頭]不得為空白...")] //20241224_David
        [Display(Name = "發票抬頭")]
        public string? PaymentTitle { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[發票號碼]最多只能輸入 10 字元...")] //20241224_David
        [RegularExpression(@"^[a-zA-Z]{2}[-]?[0-9]{8}$", ErrorMessage = "請輸入有效發票號碼...")] //20240813_David
        //[Required(ErrorMessage = "[發票號碼]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "發票號碼")]
        public string? PaymentNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[發票開立月份]最多只能輸入 10 字元...")] //20241224_David
        //[Required(ErrorMessage = "[發票開立月份]不得為空白...")] //20241224_David
        [Display(Name = "發票開立月份")]
        public string? PaymentMon { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[(發票)金額]最多只能輸入 20 字元...")] //20241224_David
        [RegularExpression(@"^[0-9]+(.[0-9]{2})?$", ErrorMessage = "請輸入有效金額...")] //20240813_David
        [Required(ErrorMessage = "[(發票)金額]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "(發票)金額")]
        public string TotalAmount { get; set; } = "0";
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? KeyinID { get; set; }
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "登錄人員")] //20240925_David
        public string? MaintID { get; set; } //20240925_David

        [System.ComponentModel.DataAnnotations.StringLength(200)] //20241224_David
        [MaxLength(200, ErrorMessage = "[備註]最多只能輸入 200 字元...")] //20241224_David
        //[Required(ErrorMessage = "[備註]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "備註")]
        public string? PaymentMemo { get; set; }
        //----------//----------//----------//
        //public RegMaintContract RegMaintContract { get; set; }
        public GenericRegMaintContract RegMaintContract { get; set; } //20240815_David
    }
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class RegMaintRpt
    public partial class GenericRegMaintRpt //20240904_David
    {
        [Required]
        [Editable(false)]
        public Int64 Id { get; set; } = 0;
        //----------
        //[ForeignKey("RegMaintContractId")]
        [Required] //20240823_David
        public Int64 RegMaintContractId { get; set; } = 0;
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[合約編號]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約編號]不得為空白...")] //20241224_David
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(100)] //20241224_David
        [MaxLength(100, ErrorMessage = "[合約名稱]最多只能輸入 100 字元...")] //20241224_David
        [Required(ErrorMessage = "[合約名稱]不得為空白...")] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護單模式]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護單模式]不得為空白...")] //20241224_David
        [Display(Name = "維護單模式")]
        public string RegRptMode { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[套表編號]最多只能輸入 10 字元...")] //20241224_David
        //[Required(ErrorMessage = "[套表編號]不得為空白...")] //20241224_David
        [Display(Name = "套表編號")]
        public string? FormNo { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(200)] //20241224_David
        [MaxLength(200, ErrorMessage = "[維護單備註]最多只能輸入 200 字元...")] //20241224_David
        //[Required(ErrorMessage = "[維護單備註]不得為空白...")] //20241224_David
        [Display(Name = "維護單備註")]
        public string? MaintRptNote { get; set; }
        //----------
        //[ForeignKey("CustomerId")]
        [Required] //20240823_David
        public Int64 CustomerId { get; set; } = 0;
        //-----
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[客戶編號]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[客戶編號]不得為空白...")] //20241224_David
        [Display(Name = "客戶編號")] //20240611_David
        public string Cid { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(40)] //20241224_David
        [MaxLength(40, ErrorMessage = "[客戶名稱]最多只能輸入 40 字元...")] //20241224_David
        [Required(ErrorMessage = "[客戶名稱]不得為空白...")] //20241224_David
        [Display(Name = "客戶名稱")]
        public string Cname { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[使用單位]最多只能輸入 20 字元...")] //20241224_David
        //[Required(ErrorMessage = "[使用單位]不得為空白...")] //20250114_David
        [Display(Name = "使用單位")] //20241014_David
        //public string Cunit { get; set; }
        public string? Cunit { get; set; } //20250114_David

        [System.ComponentModel.DataAnnotations.StringLength(14)] //20241224_David
        [MaxLength(14, ErrorMessage = "[聯絡人]最多只能輸入 14 字元...")] //20241224_David
        //[Required(ErrorMessage = "[聯絡人]不得為空白...")] //20250114_David
        [Display(Name = "聯絡人")] //20241014_David
        //public string Cuser { get; set; }
        public string? Cuser { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[電話號碼]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[電話號碼]不得為空白...")] //20250114_David
        [Display(Name = "電話號碼")] //20241014_David
        //public string Ctel { get; set; }
        public string? Ctel { get; set; } //20250114_David
        [System.ComponentModel.DataAnnotations.StringLength(75)] //20241224_David
        [MaxLength(75, ErrorMessage = "[地址]最多只能輸入 75 字元...")] //20241224_David
        //[Required(ErrorMessage = "[地址]不得為空白...")] //20250114_David
        [Display(Name = "地址")] //20241014_David
        //public string Croad { get; set; }
        public string? Croad { get; set; } //20250114_David
        //----------
        [System.ComponentModel.DataAnnotations.StringLength(20)] //20241224_David
        [MaxLength(20, ErrorMessage = "[序號]最多只能輸入 20 字元...")] //20241224_David
        [Required(ErrorMessage = "[序號]不得為空白...")] //20241224_David
        [Display(Name = "序號")] //20240823_David
        public string SerialNo { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[日期]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[日期]不得為空白...")] //20241224_David
        [Display(Name = "日期")]
        public string StrDate { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[時間]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[時間]不得為空白...")] //20241224_David
        [Display(Name = "時間")]
        public string StrTime { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(5)] //20241224_David
        [MaxLength(5, ErrorMessage = "[維護年份]最多只能輸入 5 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護年份]不得為空白...")] //20241224_David
        [Display(Name = "維護年份")] //20240823_David
        public string MaintYear { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護月份]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護月份]不得為空白...")] //20241224_David
        [Display(Name = "維護月份")] //20240823_David
        public string MaintMon { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[維護期限]最多只能輸入 50 字元...")] //20241224_David
        //[Required(ErrorMessage = "[維護期限]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "維護期限")] //20240823_David
        public string? MaintDLine { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(10)] //20241224_David
        [MaxLength(10, ErrorMessage = "[維護狀態]最多只能輸入 10 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護狀態]不得為空白...")] //20241224_David
        [Display(Name = "維護狀態")]
        public string MaintStatus { get; set; }

        //[Required(ErrorMessage = "[維護 日期/時間]不得為空白...")] //20241224_David
        [Display(Name = "維護 日期/時間")]
        public System.DateTimeOffset? MaintDate { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(50)] //20241224_David
        [MaxLength(50, ErrorMessage = "[維護人員]最多只能輸入 50 字元...")] //20241224_David
        [Required(ErrorMessage = "[維護人員]不得為空白...")] //20241224_David
        [Display(Name = "維護人員")]
        public string MaintEngerNo { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? KeyinID { get; set; }
        //-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDate { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MaintID { get; set; } //20240925_David

        [System.ComponentModel.DataAnnotations.StringLength(200)] //20241224_David
        [MaxLength(200, ErrorMessage = "[備註]最多只能輸入 200 字元...")] //20241224_David
        //[Required(ErrorMessage = "[備註]不得 輸入空字串/為空白...")] //20241224_David
        [Display(Name = "備註")]
        public string? MaintRptMemo { get; set; }
        //----------//----------//----------//
        //public Customer Who { get; set; }
        public GenericCustomer Who { get; set; } //20240814_David
        //----------
        //public RegMaintContract RegMaintContract { get; set; }
        public GenericRegMaintContract RegMaintContract { get; set; } //20240815_David
    }
    [System.CodeDom.Compiler.GeneratedCode("NJsonSchema", "13.18.2.0 (NJsonSchema v10.8.0.0 (Newtonsoft.Json v11.0.0.0))")]
    //public partial class RegMaintRptDTO
    public partial class GenericRegMaintRptDTO //20241106_David
    {
        [Newtonsoft.Json.JsonProperty("cNo", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "The 客戶編號 should be maximum 10 characters long...")] //20240611_David
        [Required] //20240823_David
        [Display(Name = "客戶編號")]
        public string CNo { get; set; }
        [Newtonsoft.Json.JsonProperty("cname", Required = Newtonsoft.Json.Required.Always)]
        [System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(40)]
        [MaxLength(40, ErrorMessage = "The 客戶名稱 should be maximum 40 characters long...")] //20240611_David
        //[Required] //20240823_David
        [Display(Name = "客戶名稱")]
        public string Cname { get; set; }
        [Newtonsoft.Json.JsonProperty("serialNo", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(20)]
        [MaxLength(20, ErrorMessage = "The 序號 should be maximum 20 characters long...")] //20240611_David
        [Required] //20240823_David
        [Display(Name = "序號")]
        public string SerialNo { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("strDate", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "The 日期 should be maximum 10 characters long...")] //20240611_David
        [Required] //20240823_David
        [Display(Name = "日期")]
        public string StrDate { get; set; }
        [Newtonsoft.Json.JsonProperty("strTime", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(10)]
        [MaxLength(10, ErrorMessage = "The 時間 should be maximum 10 characters long...")] //20240611_David
        [Required] //20240823_David
        [Display(Name = "時間")]
        public string StrTime { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("cunit", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        [System.ComponentModel.DataAnnotations.StringLength(20)]
        [MaxLength(20, ErrorMessage = "The 使用單位 should be maximum 20 characters long...")] //20240611_David
        //[Required] //20250114_David
        [Display(Name = "使用單位")]
        //public string Cunit { get; set; }
        public string? Cunit { get; set; } //20250114_David

        [Newtonsoft.Json.JsonProperty("cuser", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(14)]
        [MaxLength(14, ErrorMessage = "The 聯絡人 should be maximum 14 characters long...")] //20240611_David
        //[Required] //20250114_David
        [Display(Name = "聯絡人")]
        //public string Cuser { get; set; }
        public string? Cuser { get; set; } //20250114_David
        [Newtonsoft.Json.JsonProperty("ctel", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        [MaxLength(50, ErrorMessage = "The 電話 should be maximum 50 characters long...")] //20240611_David
        //[Required] //20250114_David
        [Display(Name = "電話")]
        //public string Ctel { get; set; }
        public string? Ctel { get; set; } //20250114_David
        [Newtonsoft.Json.JsonProperty("croad", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(75)]
        [MaxLength(75, ErrorMessage = "The 地址 should be maximum 75 characters long...")] //20240611_David
        //[Required] //20250114_David
        [Display(Name = "地址")]
        //public string Croad { get; set; }
        public string? Croad { get; set; } //20250114_David

        [Newtonsoft.Json.JsonProperty("mainttype", Required = Newtonsoft.Json.Required.Always)]
        //[System.ComponentModel.DataAnnotations.Required(AllowEmptyStrings = true)]
        [System.ComponentModel.DataAnnotations.StringLength(200)]
        [MaxLength(200, ErrorMessage = "The 維修項目 should be maximum 200 characters long...")] //20240611_David
        [Required] //20240823_David
        [Display(Name = "維修項目")]
        public string Mainttype { get; set; }
        //----------
        [Newtonsoft.Json.JsonProperty("cremark", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        //[System.ComponentModel.DataAnnotations.StringLength(60)]
        //[MaxLength(60, ErrorMessage = "The 備註 should be maximum 60 characters long...")] //20240611_David
        //[Required] //20240823_David
        [Display(Name = "備註")]
        public string Cremark { get; set; }
    }
}
