using System.ComponentModel.DataAnnotations;
using System.Text;
using Newtonsoft.Json;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 電子支票簽發申請資料模型
    /// Electronic Check Issuance Request Data Model
    /// </summary>
    public class CheckIssueRequest
    {
        /// <summary>
        /// 支票號碼，前 2 位為英文字軌，後 7 位為數字
        /// Check number, first 2 characters are English letters, last 7 are digits
        /// </summary>
        /// <example>AB1234567</example>
        [Required(ErrorMessage = "支票號碼為必填欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "支票號碼長度必須為 9 碼")]
        [RegularExpression(@"^[A-Z]{2}\d{7}$", ErrorMessage = "支票號碼格式錯誤，前 2 碼為英文字母，後 7 碼為數字")]
        [Display(Name = "支票號碼")]
        public string checkNo { get; set; } = string.Empty;

        /// <summary>
        /// 發票日，格式為 yyyyMMdd (西元年)
        /// Issue date in format yyyyMMdd (Gregorian calendar)
        /// </summary>
        /// <example>20260115</example>
        [Required(ErrorMessage = "發票日為必填欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "發票日長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "發票日格式錯誤，必須為 yyyyMMdd 格式")]
        [Display(Name = "發票日")]
        public string checkD { get; set; } = string.Empty;

        /// <summary>
        /// 幣別代號，固定使用 "TWD" 台幣
        /// Currency code, fixed as "TWD" for Taiwan Dollar
        /// </summary>
        /// <example>TWD</example>
        [Required(ErrorMessage = "幣別代號為必填欄位")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "幣別代號長度必須為 3 碼")]
        [RegularExpression(@"^TWD$", ErrorMessage = "幣別代號必須為 TWD")]
        [Display(Name = "幣別代號")]
        public string currCod { get; set; } = "TWD";

        /// <summary>
        /// 金額，單位為元，必須為整數 (1 到 10 位數)
        /// Amount in dollars, must be an integer (1 to 10 digits)
        /// </summary>
        /// <example>100000</example>
        [Required(ErrorMessage = "金額為必填欄位")]
        [Range(1, 9999999999, ErrorMessage = "金額必須介於 1 到 9,999,999,999 之間")]
        [Display(Name = "金額(元)")]
        public int amt { get; set; }

        /// <summary>
        /// 票據種類
        /// Check type
        /// "61": 電子支票 (Electronic Check)
        /// "62": 電子本行支票 (Electronic Bank Check)
        /// </summary>
        /// <example>61</example>
        [Required(ErrorMessage = "票據種類為必填欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "票據種類長度必須為 2 碼")]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "票據種類必須為 61(電子支票) 或 62(電子本行支票)")]
        [Display(Name = "票據種類")]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 付款行代號，其格式為 2 碼交換區碼 + 3 碼銀行代碼 + 4 碼分行代碼
        /// Paying bank code format: 2-digit clearing zone + 3-digit bank code + 4-digit branch code
        /// 交換區碼：
        /// (01) 台北市、新北市、基隆市、宜蘭縣
        /// (07) 桃園市
        /// (08) 新竹縣市 
        /// (14) 嘉義縣市
        /// (04) 台南市
        /// (05) 高雄市、屏東縣
        /// (19) 花蓮縣
        /// (20) 台東縣
        /// (21) 澎湖縣
        /// </summary>
        /// <example>011234567</example>
        [Required(ErrorMessage = "付款行代號為必填欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "付款行代號長度必須為 9 碼")]
        [RegularExpression(@"^(01|03|04|05|07|08|14|19|20|21)\d{7}$", ErrorMessage = "付款行代號格式錯誤")]
        [Display(Name = "付款行代號")]
        public string payingBkCod { get; set; } = string.Empty;

        /// <summary>
        /// 發票人帳號 (支存帳號)
        /// Drawer account number (checking account)
        /// </summary>
        /// <example>123456789</example>
        [Required(ErrorMessage = "發票人帳號為必填欄位")]
        [StringLength(16, MinimumLength = 9, ErrorMessage = "發票人帳號長度必須介於 9 到 16 碼")]
        [Display(Name = "發票人帳號")]
        public string drwrAcctNo { get; set; } = string.Empty;

        /// <summary>
        /// 提示行代號 (7 碼)
        /// Presenting bank code (7 digits)
        /// </summary>
        /// <example>0123456</example>
        [Required(ErrorMessage = "提示行代號為必填欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "提示行代號長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "提示行代號必須為 7 位數字")]
        [Display(Name = "提示行代號")]
        public string payeeBkCod { get; set; } = string.Empty;

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補 0，需填滿 16 位
        /// Payee account number, right-aligned, left-padded with zeros, must be 16 digits
        /// </summary>
        /// <example>0000001234567890</example>
        [Required(ErrorMessage = "執票人帳號為必填欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "執票人帳號長度必須為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "執票人帳號必須為 16 位數字")]
        [Display(Name = "執票人帳號")]
        public string payeeAcctInfo { get; set; } = string.Empty;

        /// <summary>
        /// 執票人身份識別代碼
        /// Payee identification type code
        /// "01": 企業戶統編 (Corporate Tax ID)
        /// "02": 個人戶手機號碼 (Individual Mobile Number)
        /// "03": 個人戶戶名 (Individual Account Name)
        /// "04": 個人戶統編末 4 碼 (Individual Tax ID Last 4 Digits)
        /// </summary>
        /// <example>01</example>
        [Required(ErrorMessage = "執票人身份識別代碼為必填欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "執票人身份識別代碼長度必須為 2 碼")]
        [RegularExpression(@"^(01|02|03|04)$", ErrorMessage = "執票人身份識別代碼必須為 01、02、03 或 04")]
        [Display(Name = "執票人身份識別代碼")]
        public string payeeNo { get; set; } = string.Empty;

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：
        /// Payee identification information based on identification type:
        /// 企業戶：統一編號
        /// Corporate: Tax ID Number
        /// 個人戶：手機號碼/戶名/統編末 4 碼 三擇一
        /// Individual: Mobile Number / Account Name / Tax ID Last 4 Digits (choose one)
        /// 
        /// 戶名涉及中文採用數位發展部之「CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對
        /// For Chinese names, use CNS11643 Chinese Standard Interchange Code encoding
        /// 本欄位採用 CNS11643 編碼後，再以 Base64 進行編碼
        /// This field is encoded with CNS11643 then Base64 encoded
        /// </summary>
        /// <example>12345678</example>
        [Required(ErrorMessage = "執票人身份資訊為必填欄位")]
        [StringLength(534, MinimumLength = 1, ErrorMessage = "執票人身份資訊長度必須介於 1 到 534 碼")]
        [Display(Name = "執票人身份資訊")]
        public string payeeIdNo { get; set; } = string.Empty;

        ///// <summary>
        ///// 簽發申請交易中無需發票人簽章與加密之欄位
        ///// Unsigned data object in issuance request transaction (no drawer signature and encryption required)
        ///// </summary>
        //[Display(Name = "未簽章資料物件")]
        //public object? userUnsignedData { get; set; }

        #region Serialization Methods

        /// <summary>
        /// 將目前物件序列化為 JSON 並轉換為 Base64 字串
        /// Serializes the current object to JSON and converts it to a Base64 string
        /// </summary>
        /// <returns>Base64 編碼的 JSON 字串 / Base64-encoded JSON string</returns>
        /// <exception cref="JsonException">當序列化失敗時拋出 / Thrown when serialization fails</exception>
        /// <example>
        /// <code>
        /// var request = new CheckIssueRequest { checkNo = "AB1234567", ... };
        /// string base64 = request.ToBase64();
        /// // Returns: eyJjaGVja05vIjoiQUIxMjM0NTY3Ii...
        /// </code>
        /// </example>
        public string ToBase64()
        {
            try
            {
                // 序列化為 JSON (使用 Newtonsoft.Json)
                var jsonSettings = new JsonSerializerSettings
                {
                    Formatting = Formatting.None,
                    NullValueHandling = NullValueHandling.Ignore,
                    ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
                };

                string jsonString = JsonConvert.SerializeObject(this, jsonSettings);

                // 轉換為 Base64
                byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonString);
                return Convert.ToBase64String(jsonBytes);
            }
            catch (Exception ex)
            {
                throw new JsonException($"序列化為 Base64 失敗 / Failed to serialize to Base64: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 從 Base64 字串反序列化為 CheckIssueRequest 物件
        /// Deserializes a Base64 string back to a CheckIssueRequest object
        /// </summary>
        /// <param name="base64String">Base64 編碼的 JSON 字串 / Base64-encoded JSON string</param>
        /// <returns>反序列化的 CheckIssueRequest 物件 / Deserialized CheckIssueRequest object</returns>
        /// <exception cref="ArgumentNullException">當輸入字串為 null 或空白時拋出 / Thrown when input is null or empty</exception>
        /// <exception cref="FormatException">當 Base64 格式錯誤時拋出 / Thrown when Base64 format is invalid</exception>
        /// <exception cref="JsonException">當 JSON 反序列化失敗時拋出 / Thrown when JSON deserialization fails</exception>
        /// <example>
        /// <code>
        /// string base64 = "eyJjaGVja05vIjoiQUIxMjM0NTY3Ii...";
        /// var request = CheckIssueRequest.FromBase64(base64);
        /// Console.WriteLine(request.checkNo); // Output: AB1234567
        /// </code>
        /// </example>
        public static CheckIssueRequest FromBase64(string base64String)
        {
            if (string.IsNullOrWhiteSpace(base64String))
            {
                throw new ArgumentNullException(nameof(base64String), "Base64 字串不可為空 / Base64 string cannot be null or empty");
            }

            try
            {
                // 從 Base64 解碼
                byte[] jsonBytes = Convert.FromBase64String(base64String);
                string jsonString = Encoding.UTF8.GetString(jsonBytes);

                // 反序列化為物件 (使用 Newtonsoft.Json)
                var jsonSettings = new JsonSerializerSettings
                {
                    ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
                };

                var result = JsonConvert.DeserializeObject<CheckIssueRequest>(jsonString, jsonSettings);

                if (result == null)
                {
                    throw new JsonException("反序列化結果為 null / Deserialization result is null");
                }

                return result;
            }
            catch (FormatException ex)
            {
                throw new FormatException($"Base64 格式錯誤 / Invalid Base64 format: {ex.Message}", ex);
            }
            catch (JsonException ex)
            {
                throw new JsonException($"JSON 反序列化失敗 / JSON deserialization failed: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"從 Base64 還原失敗 / Failed to restore from Base64: {ex.Message}", ex);
            }
        }

        #endregion
    }

    /// <summary>
    /// 交換區碼列舉
    /// Clearing Zone Code Enumeration
    /// </summary>
    public enum ClearingZoneCode
    {
        /// <summary>
        /// 01 - 台北市、新北市、基隆市、宜蘭縣
        /// Taipei City, New Taipei City, Keelung City, Yilan County
        /// </summary>
        [Display(Name = "台北區")]
        Taipei = 01,

        /// <summary>
        /// 03 - 台中市、彰化縣、南投縣、苗栗縣、雲林縣
        /// Taichung City, Changhua County, Nantou County, Miaoli County, Yunlin County
        /// </summary>
        [Display(Name = "台中區")]
        Taichung = 03,

        /// <summary>
        /// 04 - 台南市
        /// Tainan City
        /// </summary>
        [Display(Name = "台南區")]
        Tainan = 04,

        /// <summary>
        /// 05 - 高雄市、屏東縣
        /// Kaohsiung City, Pingtung County
        /// </summary>
        [Display(Name = "高雄區")]
        Kaohsiung = 05,

        /// <summary>
        /// 07 - 桃園市
        /// Taoyuan City
        /// </summary>
        [Display(Name = "桃園區")]
        Taoyuan = 07,

        /// <summary>
        /// 08 - 新竹縣市
        /// Hsinchu County and City
        /// </summary>
        [Display(Name = "新竹區")]
        Hsinchu = 08,

        /// <summary>
        /// 14 - 嘉義縣市
        /// Chiayi County and City
        /// </summary>
        [Display(Name = "嘉義區")]
        Chiayi = 14,

        /// <summary>
        /// 19 - 花蓮縣
        /// Hualien County
        /// </summary>
        [Display(Name = "花蓮區")]
        Hualien = 19,

        /// <summary>
        /// 20 - 台東縣
        /// Taitung County
        /// </summary>
        [Display(Name = "台東區")]
        Taitung = 20,

        /// <summary>
        /// 21 - 澎湖縣
        /// Penghu County
        /// </summary>
        [Display(Name = "澎湖區")]
        Penghu = 21
    }

    /// <summary>
    /// 票據種類列舉
    /// Check Type Enumeration
    /// </summary>
    public enum CheckTypeCode
    {
        /// <summary>
        /// 61 - 電子支票
        /// Electronic Check
        /// </summary>
        [Display(Name = "電子支票")]
        ElectronicCheck = 61,

        /// <summary>
        /// 62 - 電子本行支票
        /// Electronic Bank Check
        /// </summary>
        [Display(Name = "電子本行支票")]
        ElectronicBankCheck = 62
    }

    /// <summary>
    /// 執票人身份識別代碼列舉
    /// Payee Identification Type Enumeration
    /// </summary>
    public enum PayeeIdentificationType
    {
        /// <summary>
        /// 01 - 企業戶統編
        /// Corporate Tax ID
        /// </summary>
        [Display(Name = "企業戶統編")]
        CorporateTaxId = 01,

        /// <summary>
        /// 02 - 個人戶手機號碼
        /// Individual Mobile Number
        /// </summary>
        [Display(Name = "個人戶手機號碼")]
        IndividualMobile = 02,

        /// <summary>
        /// 03 - 個人戶戶名
        /// Individual Account Name
        /// </summary>
        [Display(Name = "個人戶戶名")]
        IndividualName = 03,

        /// <summary>
        /// 04 - 個人戶統編末 4 碼
        /// Individual Tax ID Last 4 Digits
        /// </summary>
        [Display(Name = "個人戶統編末4碼")]
        IndividualTaxIdLast4 = 04
    }
}