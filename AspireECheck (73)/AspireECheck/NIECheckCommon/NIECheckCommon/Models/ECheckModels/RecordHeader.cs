
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 記錄標頭資料模型 (Record Header); 五、 提回退票電子資料檔 
    /// 用於處理票據交換系統的檔頭資訊
    /// </summary>
    public class RecordHeader
    {
        /// <summary>
        /// 首錄別 (Record Type Identifier)
        /// 固定值: 'BOF' (Beginning Of File)
        /// </summary>
        [Display(Name = "首錄別")]
        [Description("記錄類型識別碼，固定為 'BOF'")]
        [Required]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression("^BOF$", ErrorMessage = "首錄別必須為 'BOF'")]
        public string RH_BOF { get; set; } = "BOF";

        /// <summary>
        /// 資料代號 (Data Code)
        /// 固定值: 'RC01'
        /// </summary>
        [Display(Name = "資料代號")]
        [Description("資料類型代碼，固定為 'RC01'")]
        [Required]
        [StringLength(4, MinimumLength = 4)]
        [RegularExpression("^RC01$", ErrorMessage = "資料代號必須為 'RC01'")]
        public string RH_CDATA { get; set; } = "RC01";

        /// <summary>
        /// 處理日期 (Processing Date)
        /// 格式: 民國年 yyyyMMdd (例如: 11301015 代表民國113年01月15日)
        /// </summary>
        [Display(Name = "處理日期")]
        [Description("資料處理日期 (民國年格式 yyyyMMdd)")]
        [Required]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "處理日期必須為8位數字")]
        public string RH_TDATE { get; set; } = string.Empty;

        /// <summary>
        /// 處理時間 (Processing Time)
        /// 格式: hhmmss (24小時制，例如: 143058 代表 14:30:58)
        /// </summary>
        [Display(Name = "處理時間")]
        [Description("資料處理時間 (格式 hhmmss)")]
        [Required]
        [StringLength(6, MinimumLength = 6)]
        [RegularExpression(@"^([01]\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "處理時間格式錯誤 (hhmmss)")]
        public string RH_TTIME { get; set; } = string.Empty;

        /// <summary>
        /// 發送單位代號 (Sender Organization Code)
        /// 固定值: '019990000'
        /// </summary>
        [Display(Name = "發送單位代號")]
        [Description("發送單位識別碼，固定為 '019990000'")]
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "發送單位代號必須為9位數字")]
        public string RH_SORG { get; set; } = "019990000";

        /// <summary>
        /// 接收單位代號 (Receiver Organization Code)
        /// 代表行代號 (9位數字)
        /// </summary>
        [Display(Name = "接收單位代號")]
        [Description("接收單位識別碼 (代表行代號)")]
        [Required]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "接收單位代號必須為9位數字")]
        public string RH_RORG { get; set; } = string.Empty;

        /// <summary>
        /// 備用欄位 (Reserved Field)
        /// 保留供未來使用，長度 41 字元
        /// </summary>
        [Display(Name = "備用欄位")]
        [Description("保留欄位，供未來擴充使用")]
        [StringLength(41)]
        public string? RH_FILLER { get; set; }

        /// <summary>
        /// 取得完整記錄長度
        /// </summary>
        /// <returns>記錄總長度 (80 bytes)</returns>
        public int GetRecordLength()
        {
            return 3 + 4 + 8 + 6 + 9 + 9 + 41; // Total: 80 bytes
        }

        /// <summary>
        /// 轉換為固定長度字串格式 (用於檔案輸出)
        /// </summary>
        /// <returns>80 字元的固定長度字串</returns>
        public string ToFixedLengthString()
        {
            return $"{RH_BOF,-3}" +
                   $"{RH_CDATA,-4}" +
                   $"{RH_TDATE,-8}" +
                   $"{RH_TTIME,-6}" +
                   $"{RH_SORG,-9}" +
                   $"{RH_RORG,-9}" +
                   $"{(RH_FILLER ?? string.Empty),-41}";
        }

        /// <summary>
        /// 從固定長度字串解析 (用於檔案讀取)
        /// </summary>
        /// <param name="line">80 字元的固定長度字串</param>
        /// <returns>RecordHeader 物件</returns>
        /// <exception cref="ArgumentException">當輸入字串長度不正確時</exception>
        public static RecordHeader ParseFromFixedLengthString(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length < 80)
            {
                throw new ArgumentException("輸入字串長度必須至少為 80 字元", nameof(line));
            }

            return new RecordHeader
            {
                RH_BOF = line.Substring(0, 3).Trim(),
                RH_CDATA = line.Substring(3, 4).Trim(),
                RH_TDATE = line.Substring(7, 8).Trim(),
                RH_TTIME = line.Substring(15, 6).Trim(),
                RH_SORG = line.Substring(21, 9).Trim(),
                RH_RORG = line.Substring(30, 9).Trim(),
                RH_FILLER = line.Substring(39, 41).Trim()
            };
        }

        /// <summary>
        /// 驗證資料完整性
        /// </summary>
        /// <returns>驗證結果訊息列表</returns>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (RH_BOF != "BOF")
                errors.Add("首錄別必須為 'BOF'");

            if (RH_CDATA != "RC01")
                errors.Add("資料代號必須為 'RC01'");

            if (RH_TDATE.Length != 8 || !RH_TDATE.All(char.IsDigit))
                errors.Add("處理日期必須為8位數字");

            if (RH_TTIME.Length != 6 || !RH_TTIME.All(char.IsDigit))
                errors.Add("處理時間必須為6位數字");

            if (RH_SORG != "019990000")
                errors.Add("發送單位代號必須為 '019990000'");

            if (RH_RORG.Length != 9 || !RH_RORG.All(char.IsDigit))
                errors.Add("接收單位代號必須為9位數字");

            return errors;
        }
    }
      
    /// <summary>
    /// 退票記錄資料模型 (Dishonored Check Record)
    /// 用於處理票據交換系統的退票資訊 (RC01 Detail Record)
    /// 記錄長度: 80 bytes
    /// </summary>
    public class DishonoredCheckRecord
    {
        /// <summary>
        /// 發票人帳號 (Drawer Account Number)
        /// 長度: 9 位數字
        /// </summary>
        [Display(Name = "發票人帳號")]
        [Description("票據發票人的銀行帳號")]
        [Required(ErrorMessage = "發票人帳號為必填")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "發票人帳號必須為 9 位數字")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "發票人帳號必須為 9 位數字")]
        public string RR_CLNO { get; set; } = string.Empty;

        /// <summary>
        /// 票據種類 (Check Type)
        /// 長度: 2 位數字
        /// 例如: 11=支票, 12=本票, 13=匯票
        /// </summary>
        [Display(Name = "票據種類")]
        [Description("票據類型代碼 (11:支票, 12:本票, 13:匯票)")]
        [Required(ErrorMessage = "票據種類為必填")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "票據種類必須為 2 位數字")]
        [RegularExpression(@"^\d{2}$", ErrorMessage = "票據種類必須為 2 位數字")]
        public string RR_CHTYPE { get; set; } = string.Empty;

        /// <summary>
        /// 票據號碼 (Check Number)
        /// 長度: 7 位數字
        /// </summary>
        [Display(Name = "票據號碼")]
        [Description("票據編號 (7 位數字)")]
        [Required(ErrorMessage = "票據號碼為必填")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "票據號碼必須為 7 位數字")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "票據號碼必須為 7 位數字")]
        public string RR_CKNO { get; set; } = string.Empty;

        /// <summary>
        /// 票面金額 (Check Amount)
        /// 長度: 15 位數字 (含小數點後兩位，但以整數表示，單位:元)
        /// 例如: 000000000123456 表示 123,456 元
        /// </summary>
        [Display(Name = "票面金額")]
        [Description("票據金額 (15 位數字，單位:元)")]
        [Required(ErrorMessage = "票面金額為必填")]
        [StringLength(15, MinimumLength = 15, ErrorMessage = "票面金額必須為 15 位數字")]
        [RegularExpression(@"^\d{15}$", ErrorMessage = "票面金額必須為 15 位數字")]
        public string RR_AMT { get; set; } = string.Empty;

        /// <summary>
        /// 退票日 (Dishonor Date)
        /// 格式: 民國年 yyyyMMdd
        /// 例如: 11301015 表示民國 113 年 01 月 15 日
        /// </summary>
        [Display(Name = "退票日")]
        [Description("票據退票日期 (民國年格式 yyyyMMdd)")]
        [Required(ErrorMessage = "退票日為必填")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "退票日必須為 8 位數字")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "退票日必須為 8 位數字")]
        public string RR_RRDT { get; set; } = string.Empty;

        /// <summary>
        /// 退票行代號 (Dishonoring Bank Code)
        /// 長度: 9 位數字
        /// 付款行/退票行的銀行代號
        /// </summary>
        [Display(Name = "退票行代號")]
        [Description("退票銀行的代號 (9 位數字)")]
        [Required(ErrorMessage = "退票行代號為必填")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "退票行代號必須為 9 位數字")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "退票行代號必須為 9 位數字")]
        public string RR_RBANK { get; set; } = string.Empty;

        /// <summary>
        /// 退票理由代號 (Dishonor Reason Code)
        /// 長度: 2 位數字
        /// 例如: 01=存款不足, 02=發票人簽章不符, 03=帳戶結清...
        /// </summary>
        [Display(Name = "退票理由代號")]
        [Description("退票原因代碼 (01:存款不足, 02:簽章不符, 03:帳戶結清...)")]
        [Required(ErrorMessage = "退票理由代號為必填")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "退票理由代號必須為 2 位數字")]
        [RegularExpression(@"^\d{2}$", ErrorMessage = "退票理由代號必須為 2 位數字")]
        public string RR_RRES { get; set; } = string.Empty;

        /// <summary>
        /// 提示行代號 (Presenting Bank Code)
        /// 長度: 9 位數字
        /// 提示行/受款行的銀行代號
        /// </summary>
        [Display(Name = "提示行代號")]
        [Description("提示票據的銀行代號 (9 位數字)")]
        [Required(ErrorMessage = "提示行代號為必填")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "提示行代號必須為 9 位數字")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "提示行代號必須為 9 位數字")]
        public string RR_PBANK { get; set; } = string.Empty;

        /// <summary>
        /// 提示人(行)存款帳號或代號 (Presenter Account Number or Code)
        /// 長度: 14 位數字
        /// 受款人或提示行的帳號
        /// </summary>
        [Display(Name = "提示人存款帳號")]
        [Description("提示人或提示行的存款帳號 (14 位數字)")]
        [Required(ErrorMessage = "提示人存款帳號為必填")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "提示人存款帳號必須為 14 位數字")]
        [RegularExpression(@"^\d{14}$", ErrorMessage = "提示人存款帳號必須為 14 位數字")]
        public string RR_PCLNO { get; set; } = string.Empty;

        /// <summary>
        /// 外埠託收單位代號 (Out-of-Town Collection Unit Code)
        /// 長度: 2 字元
        /// 若為本地票則為空白或 "00"
        /// </summary>
        [Display(Name = "外埠託收單位代號")]
        [Description("外埠票據託收單位代碼 (2 字元，本地票為空白)")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "外埠託收單位代號必須為 2 字元")]
        public string RR_OUCO { get; set; } = "  ";

        /// <summary>
        /// 非當日退票註記 (Non-Same-Day Dishonor Mark)
        /// 長度: 1 字元
        /// 'N' = 非當日退票, ' ' = 當日退票
        /// </summary>
        [Display(Name = "非當日退票註記")]
        [Description("標記是否為非當日退票 ('N':非當日退票, 空白:當日退票)")]
        [StringLength(1, MinimumLength = 1, ErrorMessage = "非當日退票註記必須為 1 字元")]
        [RegularExpression(@"^[N ]$", ErrorMessage = "非當日退票註記必須為 'N' 或空白")]
        public string RR_NMARK { get; set; } = " ";

        /// <summary>
        /// 退票類型 (Dishonor Type)
        /// 長度: 1 位數字
        /// 例如: 1=一般退票, 2=空白票, 3=其他
        /// </summary>
        [Display(Name = "退票類型")]
        [Description("退票類型代碼 (1:一般退票, 2:空白票, 3:其他)")]
        [Required(ErrorMessage = "退票類型為必填")]
        [StringLength(1, MinimumLength = 1, ErrorMessage = "退票類型必須為 1 位數字")]
        [RegularExpression(@"^\d{1}$", ErrorMessage = "退票類型必須為 1 位數字")]
        public string RR_RTYPE { get; set; } = string.Empty;

        /// <summary>
        /// 備用欄位 (Reserved Field)
        /// 長度: 1 字元
        /// 保留供未來使用
        /// </summary>
        [Display(Name = "備用欄位")]
        [Description("保留欄位，供未來擴充使用")]
        [StringLength(1)]
        public string? RR_FILLER { get; set; }

        /// <summary>
        /// 取得完整記錄長度
        /// </summary>
        /// <returns>記錄總長度 (80 bytes)</returns>
        public int GetRecordLength()
        {
            return 9 + 2 + 7 + 15 + 8 + 9 + 2 + 9 + 14 + 2 + 1 + 1 + 1; // Total: 80 bytes
        }

        /// <summary>
        /// 轉換為固定長度字串格式 (用於檔案輸出)
        /// </summary>
        /// <returns>80 字元的固定長度字串</returns>
        public string ToFixedLengthString()
        {
            return $"{RR_CLNO,9}" +
                    $"{RR_CHTYPE,2}" +
                    $"{RR_CKNO,7}" +
                    $"{RR_AMT,15}" +
                    $"{RR_RRDT,8}" +
                    $"{RR_RBANK,9}" +
                    $"{RR_RRES,2}" +
                    $"{RR_PBANK,9}" +
                    $"{RR_PCLNO,14}" +
                    $"{RR_OUCO,2}" +
                    $"{RR_NMARK,1}" +
                    $"{RR_RTYPE,1}" +
                    $"{(RR_FILLER ?? " "),1}";
        }

        /// <summary>
        /// 從固定長度字串解析 (用於檔案讀取)
        /// </summary>
        /// <param name="line">80 字元的固定長度字串</param>
        /// <returns>DishonoredCheckRecord 物件</returns>
        /// <exception cref="ArgumentException">當輸入字串長度不正確時</exception>
        public static DishonoredCheckRecord ParseFromFixedLengthString(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length < 80)
            {
                throw new ArgumentException("輸入字串長度必須至少為 80 字元", nameof(line));
            }

            return new DishonoredCheckRecord
            {
                RR_CLNO = line.Substring(0, 9).Trim(),
                RR_CHTYPE = line.Substring(9, 2).Trim(),
                RR_CKNO = line.Substring(11, 7).Trim(),
                RR_AMT = line.Substring(18, 15).Trim(),
                RR_RRDT = line.Substring(33, 8).Trim(),
                RR_RBANK = line.Substring(41, 9).Trim(),
                RR_RRES = line.Substring(50, 2).Trim(),
                RR_PBANK = line.Substring(52, 9).Trim(),
                RR_PCLNO = line.Substring(61, 14).Trim(),
                RR_OUCO = line.Substring(75, 2),
                RR_NMARK = line.Substring(77, 1),
                RR_RTYPE = line.Substring(78, 1).Trim(),
                RR_FILLER = line.Length > 79 ? line.Substring(79, 1) : " "
            };
        }

        /// <summary>
        /// 驗證資料完整性
        /// </summary>
        /// <returns>驗證結果訊息列表</returns>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(RR_CLNO) || RR_CLNO.Length != 9 || !RR_CLNO.All(char.IsDigit))
                errors.Add("發票人帳號必須為 9 位數字");

            if (string.IsNullOrEmpty(RR_CHTYPE) || RR_CHTYPE.Length != 2 || !RR_CHTYPE.All(char.IsDigit))
                errors.Add("票據種類必須為 2 位數字");

            if (string.IsNullOrEmpty(RR_CKNO) || RR_CKNO.Length != 7 || !RR_CKNO.All(char.IsDigit))
                errors.Add("票據號碼必須為 7 位數字");

            if (string.IsNullOrEmpty(RR_AMT) || RR_AMT.Length != 15 || !RR_AMT.All(char.IsDigit))
                errors.Add("票面金額必須為 15 位數字");

            if (string.IsNullOrEmpty(RR_RRDT) || RR_RRDT.Length != 8 || !RR_RRDT.All(char.IsDigit))
                errors.Add("退票日必須為 8 位數字");

            if (string.IsNullOrEmpty(RR_RBANK) || RR_RBANK.Length != 9 || !RR_RBANK.All(char.IsDigit))
                errors.Add("退票行代號必須為 9 位數字");

            if (string.IsNullOrEmpty(RR_RRES) || RR_RRES.Length != 2 || !RR_RRES.All(char.IsDigit))
                errors.Add("退票理由代號必須為 2 位數字");

            if (string.IsNullOrEmpty(RR_PBANK) || RR_PBANK.Length != 9 || !RR_PBANK.All(char.IsDigit))
                errors.Add("提示行代號必須為 9 位數字");

            if (string.IsNullOrEmpty(RR_PCLNO) || RR_PCLNO.Length != 14 || !RR_PCLNO.All(char.IsDigit))
                errors.Add("提示人存款帳號必須為 14 位數字");

            if (RR_OUCO?.Length != 2)
                errors.Add("外埠託收單位代號必須為 2 字元");

            if (RR_NMARK?.Length != 1 || (RR_NMARK != "N" && RR_NMARK != " "))
                errors.Add("非當日退票註記必須為 'N' 或空白");

            if (string.IsNullOrEmpty(RR_RTYPE) || RR_RTYPE.Length != 1 || !RR_RTYPE.All(char.IsDigit))
                errors.Add("退票類型必須為 1 位數字");

            return errors;
        }
    }
   


    /// <summary>
    /// 記錄尾錄資料模型 (Record Trailer / End-of-File Record)
    /// 用於處理票據交換系統的檔尾資訊
    /// 記錄長度: 80 bytes
    /// </summary>
    public class RecordTrailer
    {
        /// <summary>
        /// 尾錄別 (End-of-File Identifier)
        /// 固定值: 'EOF' (End Of File)
        /// </summary>
        [Display(Name = "尾錄別")]
        [Description("記錄結束識別碼，固定為 'EOF'")]
        [Required(ErrorMessage = "尾錄別為必填")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "尾錄別必須為 3 字元")]
        [RegularExpression("^EOF$", ErrorMessage = "尾錄別必須為 'EOF'")]
        public string RT_EOF { get; set; } = "EOF";

        /// <summary>
        /// 資料代號 (Data Code)
        /// 固定值: 'RC01'
        /// </summary>
        [Display(Name = "資料代號")]
        [Description("資料類型代碼，固定為 'RC01'")]
        [Required(ErrorMessage = "資料代號為必填")]
        [StringLength(4, MinimumLength = 4, ErrorMessage = "資料代號必須為 4 字元")]
        [RegularExpression("^RC01$", ErrorMessage = "資料代號必須為 'RC01'")]
        public string RT_CDATA { get; set; } = "RC01";

        /// <summary>
        /// 處理日期 (Processing Date)
        /// 格式: 民國年 yyyyMMdd (例如: 11301015 代表民國113年01月15日)
        /// </summary>
        [Display(Name = "處理日期")]
        [Description("資料處理日期 (民國年格式 yyyyMMdd)")]
        [Required(ErrorMessage = "處理日期為必填")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "處理日期必須為 8 位數字")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "處理日期必須為 8 位數字")]
        public string RT_TDATE { get; set; } = string.Empty;

        /// <summary>
        /// 發送單位代號 (Sender Organization Code)
        /// 固定值: '019990000'
        /// </summary>
        [Display(Name = "發送單位代號")]
        [Description("發送單位識別碼，固定為 '019990000'")]
        [Required(ErrorMessage = "發送單位代號為必填")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "發送單位代號必須為 9 位數字")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "發送單位代號必須為 9 位數字")]
        public string RT_SORG { get; set; } = "019990000";

        /// <summary>
        /// 接收單位代號 (Receiver Organization Code)
        /// 代表行代號 (9位數字)
        /// </summary>
        [Display(Name = "接收單位代號")]
        [Description("接收單位識別碼 (代表行代號)")]
        [Required(ErrorMessage = "接收單位代號為必填")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "接收單位代號必須為 9 位數字")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "接收單位代號必須為 9 位數字")]
        public string RT_RORG { get; set; } = string.Empty;

        /// <summary>
        /// 總張數 (Total Count of Records)
        /// 長度: 8 位數字
        /// 表示該檔案內包含的退票記錄總筆數
        /// </summary>
        [Display(Name = "總張數")]
        [Description("檔案中包含的退票記錄總筆數 (8 位數字)")]
        [Required(ErrorMessage = "總張數為必填")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "總張數必須為 8 位數字")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "總張數必須為 8 位數字")]
        public string RT_TAMOUNT { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 總金額 (Total Amount)
        /// 長度: 15 位數字
        /// 表示該檔案內所有退票記錄的金額總和 (單位:元)
        /// </summary>
        [Display(Name = "總金額")]
        [Description("檔案中所有退票記錄的金額總和 (15 位數字，單位:元)")]
        [Required(ErrorMessage = "總金額為必填")]
        [StringLength(15, MinimumLength = 15, ErrorMessage = "總金額必須為 15 位數字")]
        [RegularExpression(@"^\d{15}$", ErrorMessage = "總金額必須為 15 位數字")]
        public string RT_TAMT { get; set; } = "000000000000000";

        /// <summary>
        /// 備用欄位 (Reserved Field)
        /// 長度: 24 字元
        /// 保留供未來使用
        /// </summary>
        [Display(Name = "備用欄位")]
        [Description("保留欄位，供未來擴充使用")]
        [StringLength(24)]
        public string? RT_FILLER { get; set; }

        /// <summary>
        /// 取得完整記錄長度
        /// </summary>
        /// <returns>記錄總長度 (80 bytes)</returns>
        public int GetRecordLength()
        {
            return 3 + 4 + 8 + 9 + 9 + 8 + 15 + 24; // Total: 80 bytes
        }

        /// <summary>
        /// 轉換為固定長度字串格式 (用於檔案輸出)
        /// </summary>
        /// <returns>80 字元的固定長度字串</returns>
        public string ToFixedLengthString()
        {
            return $"{RT_EOF,-3}" +
                    $"{RT_CDATA,-4}" +
                    $"{RT_TDATE,-8}" +
                    $"{RT_SORG,-9}" +
                    $"{RT_RORG,-9}" +
                    $"{RT_TAMOUNT,8}" +
                    $"{RT_TAMT,15}" +
                    $"{(RT_FILLER ?? new string(' ', 24)),-24}";
        }

        /// <summary>
        /// 從固定長度字串解析 (用於檔案讀取)
        /// </summary>
        /// <param name="line">80 字元的固定長度字串</param>
        /// <returns>RecordTrailer 物件</returns>
        /// <exception cref="ArgumentException">當輸入字串長度不正確時</exception>
        public static RecordTrailer ParseFromFixedLengthString(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length < 80)
            {
                throw new ArgumentException("輸入字串長度必須至少為 80 字元", nameof(line));
            }

            return new RecordTrailer
            {
                RT_EOF = line.Substring(0, 3).Trim(),
                RT_CDATA = line.Substring(3, 4).Trim(),
                RT_TDATE = line.Substring(7, 8).Trim(),
                RT_SORG = line.Substring(15, 9).Trim(),
                RT_RORG = line.Substring(24, 9).Trim(),
                RT_TAMOUNT = line.Substring(33, 8).Trim(),
                RT_TAMT = line.Substring(41, 15).Trim(),
                RT_FILLER = line.Length >= 80 ? line.Substring(56, 24).Trim() : null
            };
        }

        /// <summary>
        /// 驗證資料完整性
        /// </summary>
        /// <returns>驗證結果訊息列表</returns>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (RT_EOF != "EOF")
                errors.Add("尾錄別必須為 'EOF'");

            if (RT_CDATA != "RC01")
                errors.Add("資料代號必須為 'RC01'");

            if (string.IsNullOrEmpty(RT_TDATE) || RT_TDATE.Length != 8 || !RT_TDATE.All(char.IsDigit))
                errors.Add("處理日期必須為 8 位數字");

            if (RT_SORG != "019990000")
                errors.Add("發送單位代號必須為 '019990000'");

            if (string.IsNullOrEmpty(RT_RORG) || RT_RORG.Length != 9 || !RT_RORG.All(char.IsDigit))
                errors.Add("接收單位代號必須為 9 位數字");

            if (string.IsNullOrEmpty(RT_TAMOUNT) || RT_TAMOUNT.Length != 8 || !RT_TAMOUNT.All(char.IsDigit))
                errors.Add("總張數必須為 8 位數字");

            if (string.IsNullOrEmpty(RT_TAMT) || RT_TAMT.Length != 15 || !RT_TAMT.All(char.IsDigit))
                errors.Add("總金額必須為 15 位數字");

            return errors;
        }

        ///// <summary>
        ///// 驗證總張數與總金額是否與明細記錄相符
        ///// </summary>
        ///// <param name="records">明細記錄列表</param>
        ///// <returns>驗證結果訊息列表</returns>
        //public List<string> ValidateAgainstDetails(List<DishonoredCheckRecord> records)
        //{
        //    var errors = new List<string>();

        //    // 驗證總張數
        //    int actualCount = records.Count;
        //    int declaredCount = GetTotalCount();

        //    if (actualCount != declaredCount)
        //    {
        //        errors.Add($"總張數不符: 宣告 {declaredCount} 筆，實際 {actualCount} 筆");
        //    }

        //    // 驗證總金額
        //    decimal actualTotal = records.Sum(r => r.GetAmount());
        //    decimal declaredTotal = GetTotalAmount();

        //    if (actualTotal != declaredTotal)
        //    {
        //        errors.Add($"總金額不符: 宣告 {declaredTotal:N0} 元，實際 {actualTotal:N0} 元");
        //    }

        //    return errors;
        //}

        /// <summary>
        /// 驗證總張數與總金額是否與明細記錄相符
        /// </summary>
        /// <param name="records">明細記錄列表</param>
        /// <returns>驗證結果訊息列表</returns>
        public List<string> ValidateAgainstDetails(List<DishonoredCheckRecord> records)
        {
            var errors = new List<string>();

            // 驗證總張數
            int actualCount = records.Count;

            // ✅ FIX: Parse directly instead of using extension method
            if (!int.TryParse(RT_TAMOUNT, out int declaredCount))
            {
                errors.Add("總張數格式錯誤");
                return errors;
            }

            if (actualCount != declaredCount)
            {
                errors.Add($"總張數不符: 宣告 {declaredCount} 筆，實際 {actualCount} 筆");
            }

            // 驗證總金額
            decimal actualTotal = 0;
            foreach (var record in records)
            {
                // ✅ FIX: Parse directly instead of using extension method
                if (long.TryParse(record.RR_AMT, out long amount))
                {
                    actualTotal += amount;
                }
            }

            // ✅ FIX: Parse directly instead of using extension method
            if (!long.TryParse(RT_TAMT, out long declaredTotal))
            {
                errors.Add("總金額格式錯誤");
                return errors;
            }

            if (actualTotal != declaredTotal)
            {
                errors.Add($"總金額不符: 宣告 {declaredTotal:N0} 元，實際 {actualTotal:N0} 元");
            }

            return errors;
        }



    }



}