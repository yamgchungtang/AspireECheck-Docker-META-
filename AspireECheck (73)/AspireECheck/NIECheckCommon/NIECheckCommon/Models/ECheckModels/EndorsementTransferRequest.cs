using System.ComponentModel.DataAnnotations;
using System.Text;
using Newtonsoft.Json;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 電子支票背書轉讓申請資料模型 (Endorsement Transfer Request)
    /// 用於 API 1.0 背書轉讓交易（txType = "01"）或轉存交易（txType = "03"）
    /// </summary>
    /// <remarks>
    /// <para>此模型包含背書轉讓所需的完整資訊，包括支票基本資料、被背書人資訊及前手簽章值。</para>
    /// <para><strong>適用交易類型：</strong></para>
    /// <list type="bullet">
    ///   <item><description>txType = "01": 背書轉讓</description></item>
    ///   <item><description>txType = "03": 轉存（endrseeBkCod 改為轉存銀行代號，endrseeAcctInfo 改為轉存帳號）</description></item>
    /// </list>
    /// </remarks>
    public class EndorsementTransferRequest
    {
        #region 支票基本資訊 (Check Basic Information)

        /// <summary>
        /// 支票號碼，前 2 位為英文字軌，後 7 位為數字
        /// Check number: 2 English letters + 7 digits
        /// </summary>
        /// <example>AB1234567</example>
        [Required(ErrorMessage = "支票號碼為必填欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "支票號碼長度必須為 9 碼")]
        [RegularExpression(@"^[A-Z]{2}\d{7}$", ErrorMessage = "支票號碼格式錯誤：前 2 碼為英文字母，後 7 碼為數字")]
        [Display(Name = "支票號碼")]
        public string checkNo { get; set; } = string.Empty;

        /// <summary>
        /// 發票日，格式為 yyyyMMdd (西元年)
        /// Check issue date in format yyyyMMdd (Gregorian calendar)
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
        /// 付款行代號，格式為 2 碼交換區碼 + 3 碼銀行代碼 + 4 碼分行代碼
        /// Paying bank code: 2-digit clearing zone + 3-digit bank code + 4-digit branch code
        /// <para>交換區碼：</para>
        /// <list type="table">
        ///   <item><term>01</term><description>台北市、新北市、基隆市、宜蘭縣</description></item>
        ///   <item><term>07</term><description>桃園市</description></item>
        ///   <item><term>08</term><description>新竹縣市</description></item>
        ///   <item><term>03</term><description>台中市、彰化縣、南投縣、苗栗縣、雲林縣</description></item>
        ///   <item><term>14</term><description>嘉義縣市</description></item>
        ///   <item><term>04</term><description>台南市</description></item>
        ///   <item><term>05</term><description>高雄市、屏東縣</description></item>
        ///   <item><term>19</term><description>花蓮縣</description></item>
        ///   <item><term>20</term><description>台東縣</description></item>
        ///   <item><term>21</term><description>澎湖縣</description></item>
        /// </list>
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
        [StringLength(9, MinimumLength = 9, ErrorMessage = "發票人帳號長度必須為 9 碼")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "發票人帳號必須為 9 位數字")]
        [Display(Name = "發票人帳號")]
        public string drwrAcctNo { get; set; } = string.Empty;

        #endregion

        #region 被背書人/轉存資訊 (Endorsee/Transfer Information)

        /// <summary>
        /// 被背書人銀行代號 (7 碼)
        /// Endorsee bank code (7 digits)
        /// <para><strong>特殊說明：</strong></para>
        /// <list type="bullet">
        ///   <item><description>txType = "01" (背書轉讓): 被背書人銀行代號</description></item>
        ///   <item><description>txType = "03" (轉存): 改為轉存銀行代號</description></item>
        /// </list>
        /// </summary>
        /// <example>0123456</example>
        [Required(ErrorMessage = "被背書人銀行代號為必填欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "被背書人銀行代號長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "被背書人銀行代號必須為 7 位數字")]
        [Display(Name = "被背書人銀行代號")]
        public string endrseeBkCod { get; set; } = string.Empty;

        /// <summary>
        /// 轉讓日期，格式為 yyyyMMdd (西元年)
        /// Transfer date in format yyyyMMdd (Gregorian calendar)
        /// </summary>
        /// <example>20260115</example>
        [Required(ErrorMessage = "轉讓日期為必填欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "轉讓日期長度必須為 8 碼")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "轉讓日期格式錯誤，必須為 yyyyMMdd 格式")]
        [Display(Name = "轉讓日期")]
        public string trnsfDate { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人帳號，被背書人銀行往來帳號，右靠左補 0，需填滿 16 位
        /// Endorsee account number, right-aligned, left-padded with zeros, must be 16 digits
        /// <para><strong>特殊說明：</strong></para>
        /// <list type="bullet">
        ///   <item><description>txType = "01" (背書轉讓): 被背書人帳號</description></item>
        ///   <item><description>txType = "03" (轉存): 改為轉存帳號</description></item>
        /// </list>
        /// </summary>
        /// <example>0000001234567890</example>
        [Required(ErrorMessage = "被背書人帳號為必填欄位")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "被背書人帳號長度必須為 16 碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "被背書人帳號必須為 16 位數字")]
        [Display(Name = "被背書人帳號")]
        public string endrseeAcctInfo { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人身份識別代碼
        /// Endorsee identification type code
        /// <para><strong>可用值：</strong></para>
        /// <list type="table">
        ///   <item><term>01</term><description>企業戶統編 (Corporate Tax ID)</description></item>
        ///   <item><term>02</term><description>個人戶手機號碼 (Individual Mobile Number)</description></item>
        ///   <item><term>03</term><description>個人戶戶名 (Individual Account Name)</description></item>
        ///   <item><term>04</term><description>個人戶統編末 4 碼 (Individual Tax ID Last 4 Digits)</description></item>
        /// </list>
        /// <para><strong>特殊限制：</strong> 如 txType = "03" (轉存) 則限定為 "01"</para>
        /// </summary>
        /// <example>01</example>
        [Required(ErrorMessage = "被背書人身份識別代碼為必填欄位")]
        [StringLength(2, MinimumLength = 2, ErrorMessage = "被背書人身份識別代碼長度必須為 2 碼")]
        [RegularExpression(@"^(01|02|03|04)$", ErrorMessage = "被背書人身份識別代碼必須為 01、02、03 或 04")]
        [Display(Name = "被背書人身份識別代碼")]
        public string endrseeNo { get; set; } = string.Empty;

        /// <summary>
        /// 被背書人身份資訊，依據「身份識別代碼」可以是：
        /// Endorsee identification information based on identification type:
        /// <para><strong>企業戶 (Corporate)：</strong>統一編號 (Tax ID Number)</para>
        /// <para><strong>個人戶 (Individual)：</strong>手機號碼/戶名/統編末 4 碼 三擇一</para>
        /// <list type="bullet">
        ///   <item><description>手機號碼: 10 位數字 (例如: 0912345678)</description></item>
        ///   <item><description>戶名: 涉及中文採用數位發展部之「CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對</description></item>
        ///   <item><description>統編末 4 碼: 4 位數字</description></item>
        /// </list>
        /// <para><strong>編碼規則：</strong>本欄位採用 CNS11643 編碼後，再以 Base64 進行編碼</para>
        /// </summary>
        /// <example>12345678</example>
        [Required(ErrorMessage = "被背書人身份資訊為必填欄位")]
        [StringLength(534, MinimumLength = 1, ErrorMessage = "被背書人身份資訊長度必須介於 1 到 534 碼")]
        [Display(Name = "被背書人身份資訊")]
        public string endrseIdNo { get; set; } = string.Empty;

        #endregion

        #region 簽章資訊 (Signature Information)

        /// <summary>
        /// 前手簽章值，以 Base64 編碼
        /// Previous holder's signature value, Base64 encoded
        /// <para><strong>說明：</strong></para>
        /// <para>簽章值是指發票人或前手背書轉讓人的 PKCS#7 封包（userSignedSignature 或 endrserSignedSignature）內的簽章值。</para>
        /// <para>此欄位為前手（發票人或上一位背書人）的數位簽章，用於驗證交易的真實性與完整性。</para>
        /// </summary>
        /// <example>SGVsbG8gV29ybGQgU2lnbmF0dXJl...</example>
        [Required(ErrorMessage = "前手簽章值為必填欄位")]
        [StringLength(int.MaxValue, MinimumLength = 1, ErrorMessage = "前手簽章值不可為空")]
        [Display(Name = "前手簽章值")]
        public string exuserSignValue { get; set; } = string.Empty;

        #endregion

        #region Serialization Methods

        /// <summary>
        /// 將目前物件序列化為 JSON 並轉換為 Base64 字串
        /// Serializes the current object to JSON and converts it to a Base64 string
        /// </summary>
        /// <returns>Base64 編碼的 JSON 字串 / Base64-encoded JSON string</returns>
        /// <exception cref="JsonException">當序列化失敗時拋出 / Thrown when serialization fails</exception>
        /// <example>
        /// <code>
        /// var request = new EndorsementTransferRequest { checkNo = "AB1234567", ... };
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
        /// 從 Base64 字串反序列化為 EndorsementTransferRequest 物件
        /// Deserializes a Base64 string back to an EndorsementTransferRequest object
        /// </summary>
        /// <param name="base64String">Base64 編碼的 JSON 字串 / Base64-encoded JSON string</param>
        /// <returns>反序列化的 EndorsementTransferRequest 物件 / Deserialized EndorsementTransferRequest object</returns>
        /// <exception cref="ArgumentNullException">當輸入字串為 null 或空白時拋出 / Thrown when input is null or empty</exception>
        /// <exception cref="FormatException">當 Base64 格式錯誤時拋出 / Thrown when Base64 format is invalid</exception>
        /// <exception cref="JsonException">當 JSON 反序列化失敗時拋出 / Thrown when JSON deserialization fails</exception>
        /// <example>
        /// <code>
        /// string base64 = "eyJjaGVja05vIjoiQUIxMjM0NTY3Ii...");
        /// var request = EndorsementTransferRequest.FromBase64(base64);
        /// Console.WriteLine(request.checkNo); // Output: AB1234567
        /// </code>
        /// </example>
        public static EndorsementTransferRequest FromBase64(string base64String)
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

                var result = JsonConvert.DeserializeObject<EndorsementTransferRequest>(jsonString, jsonSettings);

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
    /// 被背書人身份識別類型列舉
    /// Endorsee Identification Type Enumeration
    /// </summary>
    public enum EndorseeIdentificationType
    {
        /// <summary>
        /// 01 - 企業戶統編 (Corporate Tax ID)
        /// </summary>
        [Display(Name = "企業戶統編")]
        CorporateTaxId = 01,

        /// <summary>
        /// 02 - 個人戶手機號碼 (Individual Mobile Number)
        /// </summary>
        [Display(Name = "個人戶手機號碼")]
        IndividualMobile = 02,

        /// <summary>
        /// 03 - 個人戶戶名 (Individual Account Name)
        /// </summary>
        [Display(Name = "個人戶戶名")]
        IndividualName = 03,

        /// <summary>
        /// 04 - 個人戶統編末 4 碼 (Individual Tax ID Last 4 Digits)
        /// </summary>
        [Display(Name = "個人戶統編末4碼")]
        IndividualTaxIdLast4 = 04
    }
}