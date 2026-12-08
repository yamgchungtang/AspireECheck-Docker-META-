
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheck.Models;
using NIECheckCommon.Common;
using NIECheckCommon.Models.ECheckModels;
using NIECheckCommon.shared;
using Org.BouncyCastle.Asn1.Ocsp;
using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIECheckCommon.Models
{

    /// <summary>
    /// 表示一個通用的簽章資料結構 (JWS Compact Serialization 或類似格式)
    /// 其中 T 代表交易/回應資料的內容型別。
    /// </summary>
    public class SignedData<T> where T : class
    {
        /// <summary>
        /// 交易（或回應）資料內容（JSON 格式）的Base64URL 編碼
        /// 這裡的 T 是實際的 Payload 物件型別。
        /// </summary>
        public T payload { get; set; }

        /// <summary>
        /// JWS Protected Header（JSON 格式）的Base64URL 編碼
        /// </summary>
        [Required]
        public ProtectedHeader protectedHeader { get; set; }

        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        public string signature { get; set; }
    }



    /// <summary>
    /// 表示一個通用的帶有訊息頭和簽章數據的消息結構。
    /// T 代表實際的業務數據內容 (Payload) 的型別。
    /// </summary>
    public class SignedDataMsg<T> where T : class
    {
        // --- 訊息頭 (Message Header) 欄位 ---

        /// <summary>
        /// 發送此API 的銀行代號
        /// </summary>
        [StringLength(7)]
        [Required]
        public string sourceID { get; set; }

        /// <summary>
        /// 9990250 (接收方代號)
        /// </summary>
        [StringLength(7)]
        [Required]
        public string destID { get; set; }

        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        [Required]
        public string txNo { get; set; }

        /// <summary>
        /// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00'
        /// </summary>
        [StringLength(25)]
        [Required]
        public string time { get; set; } = System.DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool flagType { get; set; } = false;

        /// <summary>
        /// 01:簽發支票，02:背書轉讓，03:轉存
        /// </summary>
        [StringLength(2)]
        [Required]
        public string txType { get; set; }

        // --- 泛型簽章數據欄位 ---

        /// <summary>
        /// 包含實際業務數據 T 和簽章信息的數據結構。
        /// </summary>
        public SignedData<T> signedData { get; set; }
    }

    public class SignedDataMsgBase0
    {
        /// <summary>
        /// 發送此API 的銀行代號 
        /// </summary>
        /// 
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string sourceID { get; set; }
        /// <summary>
        /// 9990250
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string destID { get; set; }

        /// <summary>
        /// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        /// </summary>
        [StringLength(25)]
        [Required]
        public string time { get; set; }
        ///// <summary>
        ///// true:重送交易 false:非重送交易 預設值為false
        ///// </summary>
        //public bool flagType { get; set; } = false;

        public SignedData signedData { get; set; }

    }
    public class SignedDataMsgBase : SignedDataMsgBase0
    {

        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        //[Required]
        public string txNo { get; set; }


    }

    public class SignedDataResponseMsgBase0
    {
        /// <summary>
        /// 原發送此API 的銀行代號，同請求訊息的sourceID  3 碼銀行代碼+4 碼分行代碼
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string sourceID { get; set; }
        /// <summary>
        /// 9990250
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string destID { get; set; } = "9990250";


        /// <summary>
        /// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        /// </summary>
        [StringLength(25, MinimumLength = 25)]
        [Required]
        public string time { get; set; } = System.DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

        /// <summary>
        /// 回應代碼
        /// </summary>
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string rCode { get; set; } = "0000";

        /// <summary>
        /// 回應代碼說明，於此欄位說明rCode 訊息內容
        /// </summary>
        [StringLength(300, MinimumLength = 0)]
        [Required]
        public string rCodeDesc { get; set; } = "Success";


    }

    public class SignedDataResponseMsgBase : SignedDataResponseMsgBase0
    {

        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        [Required]
        public string seqNo { get; set; } = "0000000000";
    }
    #region 1.1 簽發申請/背書轉讓API 請求訊息內容

    public class SignedDataMsg : SignedDataMsgBase
    {
        ///// <summary>
        ///// 發送此API 的銀行代號 
        ///// </summary>
        //[StringLength(7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7)]
        //[Required]
        //public string destID { get; set; }
        ///// <summary>
        ///// API 交易唯一編號，應以UUID 方式編列
        ///// </summary>
        //[StringLength(36)]
        //[Required]
        //public string txNo { get; set; }
        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25)]
        //[Required]
        //public string time { get; set; }

        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool flagType { get; set; } = false;
        /// <summary>
        ///  01:簽發支票，02:背書轉讓，03:轉存
        /// </summary>
        [StringLength(2)]
        [Required]
        public string txType { get; set; }

        //public SignedData signedData { get; set; }

    }

    /// <summary>
    /// "signedData"的內容是由發送此 API 的銀行（發票人/背書人/轉存銀行）對簽發/背書轉讓/轉存支票交易內容進行 JWS 簽章：
    /// </summary>
    public class SignedData
    {
        /// <summary>
        /// 交易（或回應）資料內容（JSON 格式）的Base64URL 編碼  JWS Protected Header 包含以下欄位              
        /// </summary>

        [Required]
        [JsonProperty("payload")]
        [JsonPropertyName("payload")]
        public string payload { get; set; }
        /// <summary>
        /// JWS Protected Header（JSON 格式）的Base64URL 編碼
        /// </summary>
        [JsonProperty("protected")]
        [JsonPropertyName("protected")]
        [Required]
        public ProtectedHeader protectedHeader { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        [JsonProperty("signature")]
        [JsonPropertyName("signature")]
        public string signature { get; set; }
    }

    /// <summary>
    /// JWS Protected Header（JSON 格式）的Base64URL 編碼
    /// </summary>
    public class ProtectedHeaderBase
    {
        /// <summary>
        /// JWS 的格式，固定為 "JOSE+JSON"
        /// </summary>
        [StringLength(9)]
        [Required]
        public string typ { get; set; } = "JOSE+JSON";
        /// <summary>
        /// Payload 格式，固定為 "JSON" 
        /// </summary>
        [StringLength(4)]
        [Required]
        public string cty { get; set; } = "JSON";
        /// <summary>
        /// 發票銀行簽章/押碼演算法："PS512"：RSASSA-PSS using SHA-512 and MGF1 with SHA-512 
        /// </summary>
        [StringLength(5)]
        [Required]
        public string alg { get; set; } = "PS512";
       
        /// <summary>
        /// 簽章時戳(Unix Timestamp 時間戳) 從UTC1970 年1 月1 日0 時0 分0 秒起至現在的總秒數
        /// </summary>
        [Required]
        public int timeStamp { get; set; } = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>
        /// kid 之值以金融機構代號三位、減號及版本號碼組成，版本號碼以00 及01 代表兩代基碼，採用兩代基碼主要目的當週期性更換基碼時，交易不受其中一代基碼更新所影響
        /// 規格書 肆-四「JWS 訊息簽章」的範例中，protected header 本身即含 kid（例如
        /// {"typ":"JOSE+JSON","cty":"JWT","alg":"PS256","kid":"9990250-01","timeStamp":...}），
        /// 因此直接放在 base class，避免呼叫端誤用 ProtectedHeaderBase 而遺漏 kid。
        /// 保留為 nullable，讓不需要 kid 的既有序列化路徑（NullValueHandling.Ignore）不受影響。
        /// </summary>
        [StringLength(64, MinimumLength = 1)]
        public string? kid { get; set; }
    }

    public class ProtectedHeader : ProtectedHeaderBase
    {
        // kid 已上移至 ProtectedHeaderBase，此類別保留供既有程式碼相容使用。
    }
    public class SignedDataPayload
    {
        /// <summary>
        /// 交易（或回應）資料內容（JSON 格式）的Base64URL 編碼                
        /// </summary>userSigned

        //public string payload { get; set; }
        //[JsonProperty("userSigned")]
        [JsonProperty("userSigned", NullValueHandling = NullValueHandling.Ignore)]
        [JsonPropertyName("userSigned")]  // System.Text.Json
        [System.Text.Json.Serialization.JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]  // System.Text.Json 的 null 處理
        [Required]
        public UserSignedPayload? userSignedPayload { get; set; } = null;
        [JsonProperty("endrserSigned")]
        [JsonPropertyName("endrserSigned")]  // System.Text.Json
        [System.Text.Json.Serialization.JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]  // System.Text.Json 的 null 處理

        public EndrserSignedPayload? endrserSignedPayload { get; set; } = null;
        [JsonProperty("unsignedData")]
        [JsonPropertyName("unsignedData")]  // System.Text.Json
        [System.Text.Json.Serialization.JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]  // System.Text.Json 的 null 處理

        [Required]
        public UnsignedDataPayload? unsignedDataPayload { get; set; } = null;
        [Newtonsoft.Json.JsonIgnore]
        public string sig { get; set; } = null;
    }

    //public class TransferData
    //{
    //    /// <summary>
    //    /// 交易（或回應）資料內容（JSON 格式）的Base64URL 編碼                
    //    /// </summary>userSigned

    //    //public string payload { get; set; }
    //    [JsonProperty("userSignedSignature")]
    //    public string? userSignedSignature { get; set; } = null;
    //    [JsonProperty("endrserSignature")]
    //    public string? endrserSignature { get; set; } = null;
    //    [JsonProperty("userUnsignedData")]
    //    public UnsignedDataPayload? userUnsignedData { get; set; } = null;
    //    [JsonProperty("comment")]
    //    public string comment { get; set; }
    //}

    /// <summary>
    /// Inquery account no and name
    /// </summary>
    public class UnsignedDataPayload0
    {
        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string payeeBkCod { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 5)]
        [Required]
        public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        //[Required]
        public string payeeNo { get; set; } = "02";

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        //[Required]
        public string payeeIdNo { get; set; }
    }

    public class SignedDataResponseMsg0 : SignedDataResponseMsg
    {
        [JsonProperty("name")]
        [JsonPropertyName("name")]
        public string name { get; set; }
    }

    #region Get payload string, need only userUnsignedData to be defined
    //++++++++++++++++++++++Get payload string, need only userUnsignedData to be defined+++++++++++++++++++++++++++++
    public class TransData<T>
    {
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string? userSignedSignature { get; set; } = null;
        [JsonProperty("endrserSignature")]
        [JsonPropertyName("endrserSignature")]
        public string? endrserSignature { get; set; } = null;
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public T userUnsignedData { get; set; }
        //[JsonProperty("comment")]
        //public string? comment { get; set; } = null;

        public UserSignedPayload1_1 ToSignedLoad()
        {
            // 依規格 肆-三-1.2/1.3：userSignedSignature 為 PKCS#7 簽章封包的 Base64 編碼，直接還原
            // 封包內嵌的 Payload，而非解析 JWS-style JSON envelope。
            return Pkcs7ContentExtractor.ExtractPayload<UserSignedPayload1_1>(this.userSignedSignature);
        }

        public EndrserSignedPayload/*1_2*/ ToEndrserLoad()
        {
            // 依規格 肆-三-1.2/1.4：endrserSignature（endorserSignedSignature）為 PKCS#7 簽章封包的
            // Base64 編碼，直接還原封包內嵌的 Payload，而非解析 JWS-style JSON envelope。
            return Pkcs7ContentExtractor.ExtractPayload<EndrserSignedPayload/*1_2*/>(this.endrserSignature);
        }

        public string ToJsonString(JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
            return json;
        }
    }
    

    // 1. Define the interface or base class for the signing behavior
    public interface ISignedDataMsg
    {

        /// <summary>
        /// 發送此API 的銀行代號 
        /// </summary>
        /// 
        [StringLength(7, MinimumLength = 7)]
        public string sourceID { get; set; }
        /// <summary>
        /// 9990250
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        public string destID { get; set; }
        /// <summary>
        /// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        /// </summary>
        [StringLength(25)]
        public string time { get; set; }
        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        public string? txNo { get; set; }
        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool? flagType { get; set; }
        /// <summary>
        ///  01:簽發支票，02:背書轉讓，03:轉存
        /// </summary>
        [StringLength(2)]
        public string? txType { get; set; }
        // <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        public string? seqNo { get; set; }
        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        public string? txFlag { get; set; }
    }



    // 2. The Request inherits directly from TransData<T> (No containment)
    //    and implements the signing interface.
    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="T">the type of userUnisignedData</typeparam>
    public class Request<T> :  ISignedDataMsg
    {
        //public string time { get; set; } = System.DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm");

        public string time { get; set; } = System.DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");//System.DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm");
        public string sourceID { get; set; } = string.Empty;
        public string? txNo { get; set; } = Guid.NewGuid().ToString();
        public string destID { get; set; } = "9990250";
        public string? txType { get; set; } = null;
        public bool? flagType { get; set; } = false;


        public string? seqNo { get; set; } = null;
        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        public string? txFlag { get; set; } = null;

        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        public TransData<T>? transData { get; set; } = new();

        //private string _alg = "PS512";
        //public string alg
        //{
        //    get { return _alg; }
        //    set { _alg = value; }
        //}
        //private string _kid = "EC-9910000-01";
        //public string kid
        //{
        //    get { return _kid; }
        //    set { _kid = value; }
        //}

        // the protected header for signing the full request
        //private ProtectedHeader? _protectedHeader = null;
        //public ProtectedHeader? protectedHeader
        //{
        //    get { return _protectedHeader; }
        //    set { _protectedHeader = value; }
        //}
        //private BankCredential? _bankCredential = null;
        //public BankCredential? bankCredential
        //{
        //    get { return _bankCredential; }
        //    set { _bankCredential = value; }
        //}

        #region Base64 helper methods
        /// <summary>
        /// 將目前物件序列化為 JSON（預設忽略 null），再回傳 UTF8 之 Base64 字串。
        /// </summary>
        public string ToBase64(JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            // Spec (肆-四 JWS 訊息簽章) requires BASE64URL encoding for "payload".
            return Base64UrlHelper.Encode(bytes);
        }

        public string ToBase64(object data, JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(data, Formatting.None, settings);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return Base64UrlHelper.Encode(bytes);
        }

        public void FromBase64(string base64String, JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };
            byte[] bytes = Base64UrlHelper.Decode(base64String);
            string json = Encoding.UTF8.GetString(bytes);
            var obj = JsonConvert.DeserializeObject<Request<T>>(json, settings);
            if (obj != null)
            {
                this.sourceID = obj.sourceID;
                this.destID = obj.destID;
                this.time = obj.time;
                this.txNo = obj.txNo;
                this.flagType = obj.flagType;
                this.txType = obj.txType;
                this.transData.userUnsignedData = obj.transData.userUnsignedData;
                this.transData.userSignedSignature = obj.transData.userSignedSignature;
                this.transData.endrserSignature = obj.transData.endrserSignature;
                //this.transData.comment = obj.transData.comment;
            }
        }
        #endregion Base64 helper methods

        #region add unsigned data
        public void AddUnsignedData(T data)
        {
            this.transData.userUnsignedData = data;
        }
        public void AddUserSignedSignature(string? data)
        {
            if(data != null) this.transData.userSignedSignature = data;
        }
        public void AddEndrserSignature(string data)
        {
            this.transData.endrserSignature = data;
        }


        #endregion add unsigned data
        // Replace the generic field with a non-generic Base64 holder
       

        #region template 
        // T1 UserSignedPayload or EndrserSignedPayload
        // T any class, normal unsignedDataPayload
        public void AddUserSignedPayload<T1>(T1? data, T? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        where T1 : class
        {
            if (data is UserSignedPayload usp)
            {
                this.transData.userSignedSignature = AddUserSignedPayload(usp, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            }
            else if (data is EndrserSignedPayload usp1)
            {
                // 否則使用泛型實作簽章（會建立 SignedDataMultiSignature<T1> 並簽章）
                this.transData.endrserSignature = AddUserSignedPayload<T1>(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            }
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        private string AddUserSignedPayload<T2>(T2 data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        where T2 : class
        {
            // 正確地把 data 傳給泛型建構子 (不要傳型別名稱 T2)
            var signedDataMultiSignature = new SignedDataMultiSignature<T2>(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);

            // 已經在建構子裡用 pfx 做了簽章並加入 signatures，
            // 現在序列化整個 SignedDataMultiSignature 並回傳 Base64
            string signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return signedDataMultiSignatureBase64;
        }
        public void AddUserSignedPayload<T1>(T1? data, T? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
       where T1 : class
        {
            if (data is UserSignedPayload usp)
            {
                this.transData.userSignedSignature = AddUserSignedPayload(usp, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);
            }
            else if (data is EndrserSignedPayload usp1)
            {
                // 否則使用泛型實作簽章（會建立 SignedDataMultiSignature<T1> 並簽章）
                this.transData.endrserSignature = AddUserSignedPayload<T1>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);
            }
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        private string AddUserSignedPayload<T2>(T2 data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        where T2 : class
        {
            // 正確地把 data 傳給泛型建構子 (不要傳型別名稱 T2)
            var signedDataMultiSignature = new SignedDataMultiSignature<T2>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);

            // 已經在建構子裡用 pfx 做了簽章並加入 signatures，
            // 現在序列化整個 SignedDataMultiSignature 並回傳 Base64
            string signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return signedDataMultiSignatureBase64;
        }

        #region JWS the request
        public SignedDataMultiSignature<Request<T>> GetSignedDataMultiSignature()
        {
            return new SignedDataMultiSignature<Request<T>>(this);
        }
        public SignedDataMultiSignature<Request<T>> GetSignedDataMultiSignature(string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            return new SignedDataMultiSignature<Request<T>>(this, certThumbprint, storeName, storeLocation, detached, digestOid);
        }
        public SignedDataMultiSignature<Request<T>> GetSignedDataMultiSignature(byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            return new SignedDataMultiSignature<Request<T>>(this, pfxBytes, pfxPassword, detached, digestOid);
        }
        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T>> SignedData, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            try
            {
                string payloadBase64 = ToBase64(SignedData.payload);

                // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
                string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(payloadBase64, certThumbprint, storeName, storeLocation, detached, digestOid);
                // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
                string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

                // 3) 建立 Signature 並加入 signatures
                Signature signature = new Signature
                {
                    protectedHeader = protectedHeader0 == null ?
                    new ProtectedHeader
                    {
                        alg = "PS512",
                        cty = "JSON",
                        kid = "EC-9910000-01",
                        timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        typ = "JOSE+JSON"
                    } : protectedHeader0,
                    header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
                    signature = signatureBase64Url
                };

                SignedData.signatures.Add(signature);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T>> SignedData, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            try
            {
                string payloadBase64 = ToBase64(SignedData.payload);

                // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
                string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, pfxBytes, pfxPassword, detached, digestOid);
                // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
                string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

                // 3) 建立 Signature 並加入 signatures
                Signature signature = new Signature
                {
                    protectedHeader = protectedHeader0 == null ?
                    new ProtectedHeader
                    {
                        alg = "PS512",
                        cty = "JSON",
                        kid = "EC-9910000-01",
                        timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        typ = "JOSE+JSON"
                    } : protectedHeader0,
                    header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
                    signature = signatureBase64Url
                };

                SignedData.signatures.Add(signature);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T>> SignedData, BankCredential? bankCredential, ProtectedHeader? protectedHeader0)
        {
            try
            {
                //if( bankCredential==null ) bankCredential = this.bankCredential;
                //if (protectedHeader0 == null) protectedHeader0 = this.protectedHeader;
                string payloadBase64 = ToBase64(SignedData.payload);

                // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
                string pkcs7Base64 = "";
                if (bankCredential.bankCredentialA != null)
                    pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, bankCredential.bankCredentialA.pfxBytes, bankCredential.bankCredentialA.pfxPassword, bankCredential.bankCredentialA.detached, bankCredential.bankCredentialA.digestOid);
                else if (bankCredential.bankCredentialB != null)
                    pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(payloadBase64,
                        bankCredential.bankCredentialB.certThumbprint, bankCredential.bankCredentialB.storeName, bankCredential.bankCredentialB.storeLocation, bankCredential.bankCredentialB.detached, bankCredential.bankCredentialB.digestOid);
                else return false;

                // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
                string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

                // 3) 建立 Signature 並加入 signatures
                Signature signature = new Signature
                {
                    protectedHeader = protectedHeader0 == null ?
                    new ProtectedHeader
                    {
                        alg = "PS512",
                        cty = "JSON",
                        kid = "EC-9910000-01",
                        timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        typ = "JOSE+JSON"
                    } : protectedHeader0,
                    header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
                    signature = signatureBase64Url
                };

                SignedData.signatures.Add(signature);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        //public SignedDataMultiSignature<Request<T>> GetSignedDataMultiSignature(BankCredential bankCredential, ProtectedHeader protectedHeader0)
        //{
        //    try
        //    {            
        //        if (bankCredential.bankCredentialA!=null)
        //            return new SignedDataMultiSignature<Request<T>>(this, bankCredential.bankCredentialA.pfxBytes, bankCredential.bankCredentialA.pfxPassword, bankCredential.bankCredentialA.detached, bankCredential.bankCredentialA.digestOid);
        //        else if (bankCredential.bankCredentialB != null)
        //            return new SignedDataMultiSignature<Request<T>>(this, bankCredential.bankCredentialB.certThumbprint, bankCredential.bankCredentialB.storeName, bankCredential.bankCredentialB.storeLocation, bankCredential.bankCredentialB.detached, bankCredential.bankCredentialB.digestOid);

        //        else return null;
        //    }
        //    catch (Exception ex)
        //    {
        //        return null;
        //    }
        //}

        public SignedDataMultiSignature<Request<T>>? GetSignedDataMultiSignatureEx(BankCredential bankCredential = null, ProtectedHeader protectedHeader = null)
        {
            try
            {
                //if(bankCredential0 != null) bankCredential = bankCredential0;
                //if (protectedHeader0 != null) protectedHeader = protectedHeader0;

                if (bankCredential == null) {
                    return new SignedDataMultiSignature<Request<T>>(
                        this);
                }
                if (bankCredential.bankCredentialA != null)
                {
                    // 傳遞 protectedHeader0 到 SignedDataMultiSignature 的建構子
                    return new SignedDataMultiSignature<Request<T>>(
                        this,
                        bankCredential.bankCredentialA.pfxBytes,
                        bankCredential.bankCredentialA.pfxPassword,
                        bankCredential.bankCredentialA.detached,
                        bankCredential.bankCredentialA.digestOid,
                        protectedHeader);
                }
                else if (bankCredential.bankCredentialB != null)
                {
                    return new SignedDataMultiSignature<Request<T>>(
                        this,
                        bankCredential.bankCredentialB.certThumbprint,
                        bankCredential.bankCredentialB.storeName,
                        bankCredential.bankCredentialB.storeLocation,
                        bankCredential.bankCredentialB.detached,
                        bankCredential.bankCredentialB.digestOid,
                        protectedHeader);
                }
                else
                {
                }

                    return null;
            }
            catch
            {
                return null;
            }
        }



        #endregion JWS thr request

        #endregion template 

        private string? _signedDataMultiSignatureBase64;
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        #region AddUserSignedPayload
        // If caller provides unsigned payload object (SignedDataMultiSignature of UnsignedDataPayload)
        public void AddUserSignedPayload(UserSignedPayload data,T? unsignedDataPayload)
        {
            this.transData.userSignedSignature = AddUserSignedPayload(data);
            if(unsignedDataPayload!= null) this.transData.userUnsignedData = unsignedDataPayload;
            //userSignedSignature = _signedDataMultiSignatureBase64;
            
        }
        // Simpler overload that only contains UserSignedPayload
        private string  AddUserSignedPayload(UserSignedPayload data)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<UserSignedPayload>(data);
            //{
            //    payload = data,
            //    signatures = new List<Signature>()
            //};
            // 儲存序列化後的 base64
            _signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return _signedDataMultiSignatureBase64;
        }
        
        
        
        public void AddUserSignedPayload(UserSignedPayload data, T? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            this.transData.userSignedSignature = AddUserSignedPayload(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        private string AddUserSignedPayload(UserSignedPayload data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<UserSignedPayload>(data,  pfxBytes,  pfxPassword, detached, digestOid, protectedHeader0);
            
            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64(/*string dataBase64*/signedDataMultiSignature.ToBase64<UserSignedPayload>(data), pfxBytes, pfxPassword, detached, digestOid);

            return pkcs7Base64;
        }
        public void AddUserSignedPayload(UserSignedPayload data, T? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            this.transData.userSignedSignature = AddUserSignedPayload(data, certThumbprint, storeName, storeLocation, detached, digestOid ,protectedHeader0);
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        // 在 Request<T> 類別中，加入使用憑證庫/USB key 的 overload（片段替換）
        private string AddUserSignedPayload(UserSignedPayload data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<UserSignedPayload>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);

            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(/*string dataBase64*/signedDataMultiSignature.ToBase64<UserSignedPayload>(data), certThumbprint, storeName, storeLocation, detached, digestOid);

            return pkcs7Base64;

        }

      

        #endregion AddUserSignedPayload
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        #region AddEndrserSignedPayload
        public void AddEndrserSignedPayload(EndrserSignedPayload data,T? unsignedDataPayload)
        {
            this.transData.endrserSignature = AddEndrserSignedPayload(data);
            //endrserSignature = _signedDataMultiSignatureBase64;
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;

        }
        private string AddEndrserSignedPayload(EndrserSignedPayload data)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<EndrserSignedPayload>
            {
                payload = data,
                signatures = new List<Signature>()
            };

            // 儲存序列化後的 base64
            _signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return _signedDataMultiSignatureBase64;
        }

        public void AddEndrserSignedPayload(EndrserSignedPayload data, T? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            this.transData.endrserSignature = AddEndrserSignedPayload(data, pfxBytes, pfxPassword, detached, digestOid);
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        private string AddEndrserSignedPayload(EndrserSignedPayload data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            // 依規格 肆-三-1.2/1.4：endorserSignedSignature（endrserSignature）與 userSignedSignature 一致，
            // 皆為 PKCS#7 簽章封包的 Base64 編碼，直接回傳 pkcs7Base64，不再包成 JWS envelope。
            var signedDataMultiSignature = new SignedDataMultiSignature<EndrserSignedPayload>(data, pfxBytes, pfxPassword, detached, digestOid);

            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64(/*string dataBase64*/signedDataMultiSignature.ToBase64<EndrserSignedPayload>(data), pfxBytes, pfxPassword, detached, digestOid);

            return pkcs7Base64;
        }

        public void AddEndrserSignedPayload(EndrserSignedPayload data, T? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            this.transData.endrserSignature = AddEndrserSignedPayload(data, certThumbprint, storeName, storeLocation, detached, digestOid);
            if (unsignedDataPayload != null) this.transData.userUnsignedData = unsignedDataPayload;
        }
        // 在 Request<T> 類別中，加入使用憑證庫/USB key 的 overload（片段替換）
        private string AddEndrserSignedPayload(EndrserSignedPayload data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            // 依規格 肆-三-1.2/1.4：endorserSignedSignature（endrserSignature）與 userSignedSignature 一致，
            // 皆為 PKCS#7 簽章封包的 Base64 編碼，直接回傳 pkcs7Base64，不再包成 JWS envelope。
            var signedDataMultiSignature = new SignedDataMultiSignature<EndrserSignedPayload>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);

            string pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(signedDataMultiSignature.ToBase64<EndrserSignedPayload>(data), certThumbprint, storeName, storeLocation, detached, digestOid);

            return pkcs7Base64;
        }


        #endregion AddEndrserSignedPayload
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++==

    }


    //public class Base64JsonConverter : JsonConverter
    //{
    //    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    //    {
    //        if (value == null)
    //        {
    //            writer.WriteNull();
    //            return;
    //        }

    //        // 1. Serialize the object (ProtectedHeader) into a generic JSON string
    //        // We use Formatting.None to keep it compact (no newlines/spaces)
    //        string jsonString = JsonConvert.SerializeObject(value, Formatting.None);

    //        // 2. Convert that JSON string to bytes
    //        byte[] bytes = Encoding.UTF8.GetBytes(jsonString);

    //        // 3. Convert bytes to Base64 string
    //        string base64String = Convert.ToBase64String(bytes);

    //        // 4. Write the Base64 string to the main JSON output
    //        writer.WriteValue(base64String);
    //    }

    //    // We only need this for Serialization based on your request, 
    //    // so we can disable Reading (Deserialization) or implement it if needed.
    //    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    //    {
    //        throw new NotImplementedException("Deserialization not implemented for this converter.");
    //    }

    //    public override bool CanConvert(Type objectType)
    //    {
    //        return true;
    //    }
    //}
    //public class Base64JsonConverter : JsonConverter
    //{
    //    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    //    {
    //        if (value == null)
    //        {
    //            writer.WriteNull();
    //            return;
    //        }

    //        string jsonString = JsonConvert.SerializeObject(value, Formatting.None);
    //        byte[] bytes = Encoding.UTF8.GetBytes(jsonString);
    //        string base64String = Convert.ToBase64String(bytes);
    //        writer.WriteValue(base64String);
    //    }

    //    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    //    {
    //        // if null token
    //        if (reader.TokenType == JsonToken.Null) return null;

    //        // expect a base64 string
    //        var base64 = reader.Value as string;
    //        if (string.IsNullOrEmpty(base64))
    //        {
    //            // try to handle if token is a raw object (fallback)
    //            if (reader.TokenType == JsonToken.StartObject)
    //            {
    //                return serializer.Deserialize(reader, objectType);
    //            }
    //            return null;
    //        }

    //        try
    //        {
    //            var bytes = Convert.FromBase64String(base64);
    //            var json = Encoding.UTF8.GetString(bytes);
    //            // deserialize inner JSON to target type
    //            return JsonConvert.DeserializeObject(json, objectType);
    //        }
    //        catch
    //        {
    //            // 若失敗，回退到 null（或拋例外視需求）
    //            return null;
    //        }
    //    }

    //    public override bool CanConvert(Type objectType)
    //    {
    //        return true;
    //    }

    //    public override bool CanRead => true;
    //}
    public class Base64JsonConverter : Newtonsoft.Json.JsonConverter
    {
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            //string jsonString = JsonConvert.SerializeObject(value, Formatting.None);
            JsonSerializerSettings? settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };
            string jsonString = JsonConvert.SerializeObject(value, Formatting.None, settings);

            byte[] bytes = Encoding.UTF8.GetBytes(jsonString);
            // Spec (肆-四 JWS 訊息簽章) requires BASE64URL encoding for "payload"/"protected".
            string base64String = Base64UrlHelper.Encode(bytes);
            writer.WriteValue(base64String);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            // Null token
            if (reader.TokenType == JsonToken.Null) return null;

            try
            {
                // If the token is an object, let the default serializer handle it
                if (reader.TokenType == JsonToken.StartObject)
                {
                    return serializer.Deserialize(reader, objectType);
                }

                // Expecting a base64 (string)
                if (reader.TokenType != JsonToken.String)
                {
                    throw new JsonSerializationException($"Base64JsonConverter expected a string or object token but got {reader.TokenType}.");
                }

                var base64 = (string?)reader.Value;
                if (string.IsNullOrWhiteSpace(base64))
                {
                    return null;
                }

                // Support base64url (spec-mandated) as well as legacy standard base64.
                byte[] bytes;
                try
                {
                    bytes = Base64UrlHelper.Decode(base64);
                }
                catch (FormatException fe)
                {
                    throw new JsonSerializationException("Base64JsonConverter: value is not valid Base64/Base64Url.", fe);
                }

                string innerJson = Encoding.UTF8.GetString(bytes);

                object? result;
                try
                {
                    result = JsonConvert.DeserializeObject(innerJson, objectType);
                }
                catch (Exception ex)
                {
                    // Provide the inner JSON in the error to help debugging (but avoid leaking secrets in production)
                    throw new JsonSerializationException($"Base64JsonConverter: failed to deserialize inner JSON to type {objectType.FullName}. Inner JSON: {innerJson}", ex);
                }

                if (result == null)
                {
                    throw new JsonSerializationException($"Base64JsonConverter: deserialized inner JSON to type {objectType.FullName} returned null. Inner JSON: {innerJson}");
                }

                return result;
            }
            catch (JsonSerializationException)
            {
                // rethrow to preserve our descriptive exceptions
                throw;
            }
            catch (Exception ex)
            {
                // fallback: wrap any unexpected exception with JsonSerializationException
                throw new JsonSerializationException("Base64JsonConverter: unexpected error while reading JSON.", ex);
            }
        }

        public override bool CanConvert(Type objectType)
        {
            // converter may be applied to arbitrary target types (payload / protected header)
            return true;
        }

        public override bool CanRead => true;
    }
    #endregion Get payload string, need only userUnsignedData to be defined
    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

    public class UserSignedPayload : CheckIssueRequest
    {    }

    public class UserSignedPayload1_1
    {
        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo { get; set; }

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }
        /// <summary>
        /// 幣別代號，固定使用"TWD"台幣
        /// </summary>
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string currCod { get; set; } = "TWD";

        /// <summary>
        /// 金額，單位為元，必須為整數
        /// </summary>
        [Required]
        public int amt { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string payeeBkCod { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [Required]
        public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string payeeNo { get; set; }

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Required]
        public string payeeIdNo { get; set; }

        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        /// <summary>
        /// 是否禁止背書轉讓，
        /// </summary>
        //[Display(Name = "禁止背書轉讓")]
        //[Required]
        //public bool payeeOnly { get; set; }

        ///// <summary>
        ///// 附言欄， 如:押標金用途，無資料時可空白
        ///// </summary>
        //[Display(Name = "附言欄")]
        //[StringLength(80, MinimumLength = 0)]
        //[Required]
        //public string comment { get; set; }
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


    }

    /// <summary>
    /// 表示已背書支票交易的有效載荷，包含支票資訊、金額等詳細信息，
    /// 以及背書資料。
    /// </summary>
    /// <remarks>This class is used to encapsulate all the necessary information for processing an endorsed
    /// check transaction.  It includes details about the check, the drawer, the endorsee, and other related metadata. 
    /// All fields are required and must adhere to specific formats and constraints as described in their respective
    /// properties.</remarks>
    /// 
    public class EndrserSignedPayload : EndorsementTransferRequest
    {
    }

    public class EndrserSignedPayload1_2
    {
        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        [Display(Name = "支票號碼")]
        public string checkNo { get; set; }

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        [Display(Name = "發票日")]
        public string checkD { get; set; }
        /// <summary>
        /// 幣別代號，固定使用"TWD"台幣
        /// </summary>
        [StringLength(3, MinimumLength = 3)]
        [Required]
        [Display(Name = "TWD")]
        public string currCod { get; set; } = "TWD";

        /// <summary>
        /// 金額，單位為元，必須為整數
        /// </summary>
        [Required]
        [Display(Name = "金額")]
        public int amt { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [Display(Name = "票據種類")]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "付款行代號")]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "發票人帳號")]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 被背書人銀行代號 如txType=”03””則為轉存銀行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        [Display(Name = "被背書人銀行代號")]
        public string endrseeBkCod { get; set; }

        /// <summary>
        /// 轉讓日期，格式為yyyyMMdd(西元年)
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        [Display(Name = "轉讓日期")]
        public string trnsfDate { get; set; }

        /// <summary>
        /// 被背書人帳號，被背書人銀行往來帳號，右靠左補0，需填滿16 位如txType=”03”則為轉存帳號
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [Required]
        [Display(Name = "被背書人帳號")]
        public string endrseeAcctInfo { get; set; }

        /// <summary>
        /// 被背書人身份識別代碼： "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼如 txType =”03”則限定為”01” 
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [Display(Name = "被背書人身份識別代碼")]
        public string endrseeNo { get; set; }

        /// <summary>
        /// 被背書人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Required]
        [Display(Name = "被背書人身份資訊")]
        public string endrseIdNo { get; set; }


        /// <summary>
        /// 前手簽章值，以 Base64URL 編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        [Display(Name = "前手簽章值")]
        public string exuserSignValue { get; set; }
    }
    /// <summary>
    /// for issue check
    /// </summary>
    public class UnsignedDataPayload1_1: UnsignedDataPayload/*CheckInfo1_3*/
    {
    }


    /// <summary>
    /// for endorse check
    /// </summary>
    public class UnsignedDataPayload1_2 : UnsignedDataPayload
    {
    }

    public class UnsignedDataPayload/*: CheckInfo1_3*/
    {
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")] // System.Text.Json
        public UnsignedDataPayload1DTO /*CheckInfo1_3*/ checkInfo { get; set; }

        //[JsonProperty("checkInfo")]
        //public CheckInfo1_3 checkInfo { get; set; } = new();

        /// <summary>
        /// 背書歷程資訊陣列 (選填，當 txType="02"或"03"時為必要)
        /// Endorsement history array (Optional, required when txType="02" or "03")
        /// </summary>
        /// <remarks>
        /// <para><strong>⚠️ 重要說明：</strong></para>
        /// <list type="bullet">
        ///   <item>txType="02"(背書轉讓) 或 txType="03"(託收) 時為必要</item>
        ///   <item>若為改存，無需將該筆記錄列入背書轉讓歷程</item>
        ///   <item>記錄完整的背書轉讓鏈</item>
        /// </list>
        /// </remarks>

        [NotMapped]
        [JsonProperty("endorsement")]
        [JsonPropertyName("endorsement")] // System.Text.Json
        public List<Endorsement>? endorsement { get; set; } = null;

        [NotMapped]
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")] // System.Text.Json
        public List<Bond>? bonds { get; set; } = null;

        /// <summary>
        /// 單據筆數
        /// </summary>
        public int? proofsCount { get; set; } = null;
        [NotMapped]
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")] // System.Text.Json
        public List<Proof>? proofs { get; set; } = null;

        //[NotMapped]
        //[JsonProperty("proofattach")]
        //public List<ProofAttach> proofattach { get; set; } = new();

        /// <summary>
        /// 附言欄，如:押標金用途，  無資料時可空白
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Required]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")] // System.Text.Json
        public string comment { get; set; } = "N/A";
    }

    public class CheckInfo1_3: CheckAccountInfo0
    {
        /// <summary>
        /// 是否禁止背書轉讓，
        /// </summary>
        [Display(Name = "禁止背書轉讓")]
        [Required]
        public bool payeeOnly { get; set; }
    }

    public class CheckAccountInfo0
    {
        /// <summary>
        /// 付款地：(付款銀行所在地) ： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [Required]
        [Display(Name = "付款銀行所在地")]
        public string payingPlace { get; set; }


        /// <summary>
        /// 付款行名稱 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]

        [Required]
        [Display(Name = "付款行名稱")]
        public string payingBkName { get; set; }

        /// <summary>
        /// 付款行電話， 區碼與電話須以”-“隔開
        /// </summary>         
        [StringLength(20, MinimumLength = 8)]
        [Required]
        [Display(Name = "付款行電話")]
        public string payingBkTel { get; set; }


        /// <summary>
        /// 票據樣式”C”:中文樣式 “E”:英文樣式 預設值為”C” 
        /// </summary>
        [StringLength(1, MinimumLength = 1)]
        [Required]
        [Display(Name = "票據樣式 ")]
        public string chTmplt { get; set; } = "C";

        /// <summary>
        /// 發票人資訊：公司名稱/戶名(付款人  姓名或商號) 中文UTF-8 編碼
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        [Required]
        [Display(Name = "發票人資訊 ")]
        public string drwr { get; set; }

        ///// <summary>
        ///// 發票人統一編號
        ///// </summary>
        //[StringLength(10, MinimumLength = 8)]
        //[Required]
        //public string drwrID { get; set; }

        /// <summary>
        /// 發票地：(支存戶登記地址) 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [Required]
        [Display(Name = "支存戶登記地址 ")]
        public string drwrPlace { get; set; }

       
    }

    public class CheckAccountInfo: CheckAccountInfo0
    {
        ///// <summary>
        ///// 執票人統一編號編   txType=”03”則為必要
        ///// </summary>
        //[StringLength(10, MinimumLength = 8)]
        //public string assignID { get; set; }
    }

    public class CheckAccountInfoQuery
    {
        /// <summary>
        /// 付款地：(付款銀行所在地) ： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        //[StringLength(5, MinimumLength = 5)]

        [Display(Name = "付款銀行所在地")]
        public string? payingPlace { get; set; } = null;


        /// <summary>
        /// 付款行名稱 
        /// </summary>
        //[StringLength(80, MinimumLength = 1)]
        //[Required]
        [Display(Name = "付款行名稱 ")]
        public string? payingBkName { get; set; } = null;

        /// <summary>
        /// 付款行電話， 區碼與電話須以”-“隔開
        /// </summary>         
        //[StringLength(20, MinimumLength = 8)]
        //[Required]
        [Display(Name = "付款行電話 ")]
        public string? payingBkTel { get; set; } = null;


        /// <summary>
        /// 票據樣式”C”:中文樣式 “E”:英文樣式 預設值為”C” 
        /// </summary>
        //[StringLength(1, MinimumLength = 1)]
        //[Required]
        [Display(Name = "票據樣式 ")]
        public string? chTmplt { get; set; } = "C";

        /// <summary>
        /// 發票人資訊：公司名稱/戶名(付款人  姓名或商號) 中文UTF-8 編碼
        ///// </summary>
        //[StringLength(160, MinimumLength = 1)]
        //[Required]
        [Display(Name = "發票人資訊 ")]
        public string? drwr { get; set; } = null;

        ///// <summary>
        ///// 發票人統一編號
        ///// </summary>
        //[StringLength(10, MinimumLength = 8)]
        //[Required]
        //public string drwrID { get; set; }

        /// <summary>
        /// 發票地：(支存戶登記地址) 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        //[StringLength(5, MinimumLength = 5)]
        //[Required]
        [Display(Name = "支存戶登記地址 ")]
        public string? drwrPlace { get; set; } = null;

        //---------------------------------------------------------------------------
        /// <summary>
        /// 提示行代號
        /// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        //[StringLength(9, MinimumLength = 9)]
        //[Required]
        [Display(Name = "發票人帳號")]
        public string? drwrAcctNo { get; set; } = null;

     
        /// <summary>
        /// 支票號碼前綴
        /// </summary>
        [StringLength(7, MinimumLength = 0)]
        [Display(Name = "支票號碼前綴")]
        public string? checkNoPrefix { get; set; } = "EK";
        /// <summary>
        /// 支票號碼
        /// </summary>
        //[StringLength(7, MinimumLength = 7)]
        [Display(Name = "下一個支票號碼")]
        public string? checkNoNow { get; set; } =/* string.Empty*/null;
        /// <summary>
        /// 剩餘支票數
        /// </summary>
        [Display(Name = "剩餘支票數")]
        public int? availCheckCount { get; set; } = null;


        [Display(Name = "增加數量日期開始")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? AlterDateTimeBegin { get; set; } = null;


        [Display(Name = "增加數量日期結束")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? AlterDateTimeEnd { get; set; } = null;

    }

    /// <summary> <see cref="NIBankECheck.Controllers.CheckAccountInfoDBsController.QueryCheckLocalThenFeel"/> 的過濾條件；繼承 <see cref="CheckAccountInfoQuery"/> 並加上分頁參數。 </summary>
    public class CheckAccountInfoQueryEx : CheckAccountInfoQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }

    #endregion 1.1 簽發申請/背書轉讓API 請求訊息內容 https://{echeck-host}/ECHECK_API/ V1/transfer/depECheck 

    #region 1.2 簽發申請/背書轉讓 API 回應訊息內容 
    public class SignedDataResponseMsg1_1: SignedDataResponseMsg
    {

    }
    public class SignedDataResponseMsg: SignedDataResponseMsgBase
    {
        ///// <summary>
        ///// 發送此API 的銀行代號，同請求訊息的sourceID
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string destID { get; set; } = "9990250";
        ///// <summary>
        ///// API 交易唯一編號，同請求訊息的tx_no。
        /// </summary>
        [StringLength(36, MinimumLength = 36)]
        //[Required]
        public string txNo { get; set; }
        [StringLength(10, MinimumLength = 1)]
        //[Required]
        public string? checkstatus { get; set; } = "N/A";
        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25, MinimumLength = 25)]
        //[Required]
        //public string time { get; set; }

        ///// <summary>
        ///// 系統交易識別碼
        ///// </summary>
        //[StringLength(10, MinimumLength = 10)]
        //[Required]
        //public string seqNo { get; set; }

        ///// <summary>
        ///// 回應代碼
        ///// </summary>
        //[StringLength(4, MinimumLength = 4)]
        //[Required]
        //public string rCode { get; set; }

        ///// <summary>
        ///// 回應代碼說明，於此欄位說明rCode 訊息內容
        ///// </summary>
        //[StringLength(300, MinimumLength = 0)]
        //[Required]
        //public string rCodeDesc { get; set; }
    }
    #endregion 1.2 簽發申請/背書轉讓 API 回應訊息內容 

    #region 2. 「帳號確認及存入託收」API訊息規格 https://{銀行 host}/ECHECK_API/V1/transfer/depAccount 
    #region 2.1 帳號確認及存入託收 API請求訊息內容


    public class SignedDataPayload2_1 
    {
        [JsonProperty("unsignedData")]
        [JsonPropertyName("unsignedData")]
        public UnsignedDataPayload2_1 unsignedDataPayload2_1 { get; set; }
    }

    public class UnsignedDataPayload2_1/*: CheckInfo*/
    {
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo checkInfo { get; set; } = new();

        //public CheckInfo checkInfo { get; set; } = new();
        [JsonProperty("bonds")]
        [JsonPropertyName("bonds")]
        public List<Bond> bonds { get; set; } = new();


        /// <summary>
        /// 單據筆數
        /// </summary>
        public int proofsCount { get; set; } = 0;
        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")]
        public List<Proof> proofs { get; set; } = new();

        //public List<ProofAttach> proofattach { get; set; } = new();

        /// <summary>
        /// 附言欄，無資料時可空白
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Display(Name = "附言欄")]
        [Required]
        public string comment { get; set; } = " ";
    }

    public class CheckInfo2
    {
        #region basic data
        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }
        /// <summary>
        /// 轉讓日期，格式為yyyyMMdd (西元年) txType =”02”或txType=”03”則為必要
        /// </summary>
        [Display(Name = "轉讓日期")]
        [StringLength(8, MinimumLength = 8)]
        public string trnsfDate { get; set; }

        /// <summary>
        /// 幣別代號，固定使用"TWD"台幣
        /// </summary>
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string currCod { get; set; } = "TWD";

        /// <summary>
        /// 金額，單位為元，必須為整數
        /// </summary>
        [Required]
        public int amt { get; set; } = 0;

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 票據樣式”C”:中文樣式 “E”:英文樣式 預設值為”C” 
        /// </summary>
        [StringLength(1, MinimumLength = 1)]
        [Required]
        public string chTmplt { get; set; } = "C";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo { get; set; }

        /// <summary>
        /// 是否禁止背書轉讓，
        /// </summary>
        [Required]
        public bool payeeOnly { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [Display(Name = "發票人帳號(支存帳號)")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 發票人資訊：公司名稱/戶名(付款人  姓名或商號) 中文UTF-8 編碼
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        [Required]
        public string drwr { get; set; }

        /// <summary>
        /// 發票人統一編號
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Required]
        public string drwrID { get; set; }

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 付款行名稱 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string payingBkName { get; set; }

        /// <summary>
        /// 付款地： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [Required]
        public string payingPlace { get; set; }

        /// <summary>
        /// 付款行電話， 區碼與電話須以”-“隔開
        /// </summary>         
        [StringLength(20, MinimumLength = 8)]
        [Required]
        public string payingBkTel { get; set; }

        /// <summary>
        /// 背書人資訊：公司名稱/戶名  (背書人姓名或商號)  txType =”02”則為必要
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        public string endorser { get; set; }

        /// <summary>
        /// 背書人統一編號編  txType=”02”則為必要
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        public string endorsID { get; set; }

        /// <summary>
        /// 執票人統一編號編   txType=”03”則為必要
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        public string assignID { get; set; }

        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string payeeBkCod { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [Required]
        public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string payeeNo { get; set; }

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Required]
        public string payeeIdNo { get; set; }

        #endregion basic data
        /// <summary>
        /// 背書歷程資訊  txType=”02”或”03”則為必要，若電子 支票經過轉存，僅列入過往背書轉讓 歷程，無需列入轉存歷程。
        /// /// </summary>
       // public List<Endorsement> endorsement { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼 txType=”01”則為必要
        /// </summary>
        [StringLength(344, MinimumLength = 1)]

        public string userSigValue { get; set; }

        /// <summary>
        /// 背書人/轉存人簽章值資料， 以Base64URL 編碼 txType=”02”或”03”則為必要
        /// </summary>
        [StringLength(344, MinimumLength = 1)]

        public string endrserSigValue { get; set; }
        /// <summary>
        /// txType=”01”則為付款行簽章值， txType=”02”則為背書行簽章值， txType=”03”則為轉存行簽章值 以 Base64URL 編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        public string bankSigValue { get; set; }

        /// <summary>
        /// 票據狀態  "01"; pending confirm "03"; confirmed normal
        /// </summary>
        [Display(Name = "票據狀態")]
        [StringLength(10, MinimumLength = 1)]
        [Required]
        public string checkstatus { get; set; }

        [NotMapped]
        [JsonProperty("endorsement")]
        [JsonPropertyName("endorsement")]
        public List<Endorsement> endorsement { get; set; } = new();
    }


    public class CheckInfo2_1 : CheckInfoBase
    {
        #region basic data
        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


        ///// <summary>
        ///// 轉讓日期，格式為yyyyMMdd (西元年) txType =”02”或txType=”03”則為必要
        ///// </summary>
        //[Display(Name = "轉讓日期")]
        //[StringLength(8, MinimumLength = 8)]
        //public string trnsfDate { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        ///// <summary>
        ///// 背書人資訊：公司名稱/戶名  (背書人姓名或商號)  txType =”02”則為必要
        ///// </summary>
        //[StringLength(160, MinimumLength = 1)]
        //public string endorser { get; set; } = "N/A";

        ///// <summary>
        ///// 背書人統一編號編  txType=”02”則為必要
        ///// </summary>
        //[StringLength(10, MinimumLength = 8)]
        //public string endorsID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 執票人統一編號編   txType=”03”則為必要
        /// </summary>
        //[StringLength(10, MinimumLength = 8)]
        //public string assignID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";
        ///// <summary>
        ///// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        ///// </summary>
        //[StringLength(2, MinimumLength = 2)]
        //[Required]
        //public string payeeNo { get; set; } = "00";

        ///// <summary>
        ///// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        ///// </summary>
        //[StringLength(534, MinimumLength = 1)]
        //[Required]
        //public string payeeIdNo { get; set; } = "N/A";

        #endregion basic data
        /// <summary>
        /// 背書歷程資訊  txType=”02”或”03”則為必要，若電子 支票經過轉存，僅列入過往背書轉讓 歷程，無需列入轉存歷程。
        /// /// </summary>
       // public List<Endorsement> endorsement { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼 txType=”01”則為必要
        /// </summary>
        //[StringLength(344, MinimumLength = 1)]

        //public string? userSigValue { get; set; } = "N/A";

        /// <summary>
        /// 背書人/轉存人簽章值資料， 以Base64URL 編碼 txType=”02”或”03”則為必要
        /// </summary>
        //[StringLength(344, MinimumLength = 1)]
        //public string? endrserSigValue { get; set; } = "N/A";
        /// <summary>
        /// txType=”01”則為付款行簽章值， txType=”02”則為背書行簽章值， txType=”03”則為轉存行簽章值 以 Base64URL 編碼
        /// </summary>
       // [StringLength(344, MinimumLength = 1)]
        //[Required]
        //public string? bankSigValue { get; set; } = "N/A";
        [NotMapped]
        [JsonProperty("endorsement")]
        public List<Endorsement> endorsement { get; set; } = new();
    }
    public class CheckInfo: CheckInfo2_1
    {
        
        /// <summary>
        /// 背書歷程資訊  txType=”02”或”03”則為必要，若電子 支票經過轉存，僅列入過往背書轉讓 歷程，無需列入轉存歷程。
        /// /// </summary>
       // public List<Endorsement> endorsement { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼 txType=”01”則為必要
        /// </summary>
        //[StringLength(344, MinimumLength = 1)]
        //public string? userSigValue { get; set; } = "N/A";

        /// <summary>
        /// 背書人/轉存人簽章值資料， 以Base64URL 編碼 txType=”02”或”03”則為必要
        /// </summary>
        //[StringLength(344, MinimumLength = 1)]

        //public string? endrserSigValue { get; set; } = "N/A";
        ///// <summary>
        ///// txType=”01”則為付款行簽章值， txType=”02”則為背書行簽章值， txType=”03”則為轉存行簽章值 以 Base64URL 編碼
        ///// </summary>
        //[StringLength(344, MinimumLength = 1)]
        //[Required]
        //public string bankSigValue { get; set; } = "N/A";

              
    }


    public class Endorsement
    {
        /// <summary>
        /// 背書人資訊：公司名稱/戶名 (背書人姓名或商號)中文UTF-8 編碼
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        [Required]
        [Display(Name = "背書人資訊")]
        public string endorser { get; set; }

        /// <summary>
        /// 背書人統一編號編
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Required]
        [Display(Name = "背書人統一編號編")]
        public string enendorsID { get; set; }

        /// <summary>
        /// 背書人銀行代號 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "背書人銀行代號")]
        public string endorseBank { get; set; }

        /// <summary>
        /// 背書人之銀行往來帳號， 右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [Required]
        [Display(Name = "背書人之銀行往來帳號")]
        public string endorseAcct { get; set; }

        /// <summary>
        /// 被背書人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Display(Name = "被背書人身份資訊")]
        [Required]
        public string endrseIdNo { get; set; }

        /// <summary>
        /// 被背書人銀行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Display(Name = "被背書人銀行代號")]
        [Required]
        public string endrseeBkCod { get; set; }

        /// <summary>
        /// 被背書人帳號，被背書人銀行 往來帳號，右靠左補 0，需填  滿 16 位
        /// </summary>
        [StringLength(16, MinimumLength = 16)]
        [Display(Name = "被背書人帳號")]
        [Required]
        public string endrseeAcctInfo { get; set; }

        /// <summary>
        /// 是否禁止背書轉讓（此筆背書當下的狀態，逐筆記錄，供後續判斷禁止背書轉讓的責任歸屬，V4 新增，預設 false）
        /// </summary>
        [Display(Name = "禁止背書轉讓")]
        [Required]
        public bool payeeOnly { get; set; } = false;

    }

    public class EndorsementExtended : Endorsement
    {
        /// <summary>
        /// 背書日期，格式為yyyyMMdd(西元年)
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
        //[Required]
        //[Display(Name = "背書日期")]
        //public string endorseDate { get; set; }


        ///// <summary>
        ///// 被背書人銀行代號，格式為 2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼
        ///// </summary>
        //[StringLength(9, MinimumLength = 9)]
        //[Display(Name = "被背書人銀行代號")]
        //public string endorseeBkCod { get; set; }

        /// <summary>
        /// 轉讓日期， 格式為 yyyyMMdd(西元年)
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "轉讓日期")]
        public string trnsfDate { get; set; }

        /// <summary>
        /// 被背書人身份識別代碼： "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼如 txType =”03”則限定為”01” 
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [Display(Name = "被背書人身份識別代碼")]
        public string endrseeNo { get; set; }

        // 01: normal 02: revoke
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [Display(Name = "狀態")]
        public string status { get; set; } = "01";
        //public string? endrseeNo { get; set; } = null;
        ///// <summary>
        ///// 被背書人帳號，右靠左補 0，需填滿16 位
        ///// </summary>
        //[StringLength(16, MinimumLength = 16)]
        //[Display(Name = "被背書人帳號")]
        //public string endorseeAcctInfo { get; set; }
    }



    public class BondBase {
        /// <summary>
        /// 標案案號
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        [Display(Name = "標案案號")]
        public string tender { get; set; }

       

        /// <summary>
        /// 招標機關代碼 
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        [Display(Name = "招標機關代碼")]
        public string tenderingCode { get; set; }

        /// <summary>
        /// 招標機關統一編號
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        [Display(Name = "招標機關統一編號")]
        public string tenderingID { get; set; }
    }

    /// <summary>
    /// 押標金資料，無資料時則不會有
    /// </summary>
    public class Bond: BondDTO/*BondBase*/
    {
        /// <summary>
        /// 公告序號(公告傳輸次數) 
        /// </summary>
        //[StringLength(2, MinimumLength = 2)]
        //[Required]
        //public string announceNum { get; set; }
    }
    /// <summary>
    /// 單據資料
    /// </summary>
    public class ProofItem
    {
        /// <summary>
        /// 單據名稱 如:統一發票、銷貨單號、出貨單 號、進貨單號、提貨單號、報關號碼…等
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string proofName { get; set; }

        /// <summary>
        /// 單據號碼
        /// </summary>
        [StringLength(50, MinimumLength = 1)]
        [Required]
        public string proofNumber { get; set; }

        /// <summary>
        /// 單據日期
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        public string proofDate { get; set; }
    }
    public class Proof: ProofDTO
    {
        //public int proofCount { get; set; }
        //[JsonProperty("proof")]
        //public List<ProofItem> proofItems { get; set; }
    }

    /// <summary>
    /// 單據夾帶檔(暫不使用) 
    /// </summary>
   
    public class ProofAttach
    { 
        public int attachCount { get; set; }
        public List<string> attachFiles { get; set; }
    }

    #endregion 2.1 帳號確認及存入託收 API請求訊息內容
    public class SignedData2_1Msg : SignedDataMsg  //same as 1.0
    {
    }
    


    public class SignedData2_1ResponseMsg: SignedDataResponseMsgBase
    {
        ///// <summary>
        ///// 發送此API 的銀行代號，同請求訊息的sourceID
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string destID { get; set; } = "9990250";



        ///// <summary>
        ///// 系統交易識別碼
        ///// </summary>
        //[StringLength(10, MinimumLength = 10)]
        //[Required]
        //public string seqNo { get; set; }

        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25, MinimumLength = 25)]
        //[Required]
        //public string time { get; set; }

        ///// <summary>
        ///// 回應代碼
        ///// </summary>
        //[StringLength(4, MinimumLength = 4)]
        //[Required]
        //public string rCode { get; set; }

        ///// <summary>
        ///// 回應代碼說明，於此欄位說明rCode 訊息內容
        ///// </summary>
        //[StringLength(300, MinimumLength = 0)]
        //[Required]
        //public string rCodeDesc { get; set; }
    }
    #endregion 2. 「帳號確認及存入託收」API訊息規格 

    #region 3. 「電子支票申請作業」API 訊息規格 bank-->center https://{echeck-host}/ECHECK_API/V1/apply/operECheck 
    #region 3.1 電子支票申請作業 API請求訊息內容
    public class SignedData3_1Msg : SignedDataMsgBase
    {
        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool flagType { get; set; } = false;
        /// <summary>
        ///  01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示)，08:退票假處份  
        ///  </summary>
        [StringLength(2)]
        [Required]
        public string txType { get; set; }
    }
    public class SignedDataPayload3_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload3_1 unsignedDataPayload3_1 { get; set; }
    }

    public class UnsignedDataPayload3_1 /*: CheckInfo3_1*/
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo3_1 checkInfo { get; set; } = new();
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo3_1 checkInfo3_1 { get; set; }

        /// <summary>
        /// 單據筆數
        /// </summary>
        public int proofsCount { get; set; } = 0;


        [JsonProperty("proofs")]
        [JsonPropertyName("proofs")] // System.Text.Json
        public List<Proof>? proofs { get; set; } = null;

        //[JsonProperty("proofattach")]
        //public List<ProofAttach> proofattach { get; set; }

        /// <summary>
        /// 附言欄，無資料時可空白
        /// </summary>
        [StringLength(80, MinimumLength = 0)]
        [Required]
        public string comment { get; set; }
    }


    public class CheckInfo3_1
    {
        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; }


        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [Display(Name = "發票人帳號(支存帳號)")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [Display(Name = "付款行代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 融資銀行代號 txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資銀行代號")]
        [StringLength(7, MinimumLength = 7)]
        public string discntBkCod { get; set; }

        /// <summary>
        /// 融資備償專戶帳號，右靠左補0 txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資備償專戶帳號")]
        [StringLength(7, MinimumLength = 7)]
        public string discntAcctNo { get; set; }

        /// <summary>
        /// 融資申請人ID txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資申請人ID")]
        [StringLength(16, MinimumLength = 16)]
        public string discntID { get; set; }

    }

    #endregion 3.1 電子支票申請作業 API請求訊息內容
    #region 3.2 申請作業 API回應訊息內容
    public class SignedData3_1ResponseMsg: SignedDataResponseMsgBase
    {
        ///// <summary>
        ///// 原發送此API 的銀行代號，同請求訊息的sourceID
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string destID { get; set; } = "9990250";


        /// <summary>
        /// API 交易唯一編號，同請求訊息的tx_no
        /// </summary>
        [StringLength(36, MinimumLength = 36)]
        [Required]
        public string txNo { get; set; }


        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25, MinimumLength = 25)]
        //[Required]
        //public string time { get; set; }

        ///// <summary>
        ///// 系統交易識別碼
        ///// </summary>
        //[StringLength(10, MinimumLength = 10)]
        //[Required]
        //public string seqNo { get; set; }

        /// <summary>
        /// txType=”07”則為必要  提示交換日，格式為 yyyyMMdd(西元年)欲提示日期， 如暫不提示則為”99999999”
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        public string prsnClrgD { get; set; } = "99999999";

        ///// <summary>
        ///// 回應代碼
        ///// </summary>
        //[StringLength(4, MinimumLength = 4)]
        //[Required]
        //public string rCode { get; set; }

        ///// <summary>
        ///// 回應代碼說明，於此欄位說明rCode 訊息內容
        ///// </summary>
        //[StringLength(300, MinimumLength = 0)]
        //[Required]
        //public string rCodeDesc { get; set; }
    }
    #endregion 3.2 申請作業 API回應訊息內容
    #endregion 3. 「電子支票申請作業」API 訊息規格

    #region 4. 「申請訊息通知」API 訊息規格 center-->bank https://{銀行 host}/ECHECK_API/V1/msg/msgECheck 
    #region 4.1 申請訊息通知 API 請求訊息內容 

    public class SignedData4_1Msg : SignedDataMsgBase
    {
        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool flagType { get; set; } = false;
        /// <summary>
        ///  01:退回，02:作廢，
        ///  03:撤銷付款委託通知，04:取消撤銷付款委託通知，05:退票假處份通知06:交易結果通知10:本所代為操作重行提示，11:本所代為操作退回，12:本所代為操作作廢

        [StringLength(2)]
        [Required]
        public string txType { get; set; }
    }
    public class SignedDataPayload4_1
    {
        /// <summary>
        /// 原交易系統交易識別碼。txType="01"、"02"或"06"則為必要
        /// </summary>
        public string org_seqNo { get; set; }
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload4_1 unsignedDataPayload4_1 { get; set; }
    }

    public class UnsignedDataPayload4_1/*: CheckInfo4_1*/
    {

        /// <summary>
        /// 原交易系統交易識別碼。txType="01"、"02"或"06"則為必要
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        public string org_seqNo { get; set; }


        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo4_1 checkInfo4_1 { get; set; } = new();

        /// <summary>
        /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
        /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉
        /// 讓成功)、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。
        /// </summary>
        [StringLength(10, MinimumLength = 1)]
        [Required]
        public string checkstatus { get; set; } = "N/A";

        /// <summary>
        /// 押標金返還資料，包含以下欄位：txType=”01”或”11”如為退回押標金之交易則為必要
        /// </summary>
        [JsonProperty("refundInfo")]
        [JsonPropertyName("refundInfo")]
        public RefundInfo refundInfo { get; set; } = new();
        [StringLength(80, MinimumLength = 1)]
        [Required]
        [Display(Name = "附言欄")]
        [JsonProperty("comment")]
        [JsonPropertyName("comment")] // System.Text.Json
        public string comment { get; set; } = "N/A";
       
    }

    public class CheckInfo4_1
    {
        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo
        {
            get; set;
        }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }
    }
    #endregion 4.1 申請訊息通知 API 請求訊息內容
    #region 4.2 申請訊息通知 API 回應訊息內容
    public class SignedData4_1ResponseMsg: SignedDataResponseMsgBase
    {
        ///// <summary>
        ///// 原發送此API 的銀行代號，同請求訊息的sourceID
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //public string destID { get; set; } = "9990250";

        ///// <summary>
        ///// 系統交易識別碼
        ///// </summary>
        //[StringLength(10, MinimumLength = 10)]
        //[Required]
        //public string seqNo { get; set; }

        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25, MinimumLength = 25)]
        //[Required]
        //public string time { get; set; }

        ///// <summary>
        ///// 回應代碼
        ///// </summary>
        //[StringLength(4, MinimumLength = 4)]
        //[Required]
        //public string rCode { get; set; }

        ///// <summary>
        ///// 回應代碼說明，於此欄位說明rCode 訊息內容
        ///// </summary>
        //[StringLength(300, MinimumLength = 0)]
        //[Required]
        //public string rCodeDesc { get; set; }

       
    }
    #endregion 4.2 申請訊息通知 API 回應訊息內容 
    #endregion 4. 「申請訊息通知」API 訊息規格 

    #region 5. 「變更提示日申請」API 訊息規格 https://{echeck-host}/ECHECK_API/V1/apply/chgECheckClrD 

    #region 5.1 變更提示日申請 API 請求訊息內容
    public class SignedData5_1Msg:SignedDataMsgBase
    {
        ///// <summary>
        ///// 發送此API 的銀行代號 
        ///// </summary>
        //[StringLength(7)]
        //[Required]
        //public string sourceID { get; set; }
        ///// <summary>
        ///// 9990250
        ///// </summary>
        //[StringLength(7)]
        //[Required]
        //public string destID { get; set; }
        ///// <summary>
        ///// API 交易唯一編號，應以UUID 方式編列
        ///// </summary>
        //[StringLength(36)]
        //[Required]
        //public string txNo { get; set; }
        ///// <summary>
        ///// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        ///// </summary>
        //[StringLength(25)]
        //[Required]
        //public string time { get; set; }
        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        public bool flagType { get; set; } = false;

        //public SignedData signedData { get; set; }

    }
   
    public class SignedDataPayload5_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload5_1 unsignedDataPayload5_1 { get; set; }
    }

    public class UnsignedDataPayload5_1/*: CheckInfo5_1*/
    {
        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo5_1 checkInfo5_1 { get; set; } = new();
        public string comment { get; set; }
    }

    public class CheckInfo5_1 
    {
        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo
        {
            get; set;
        }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 欲提示日期， 如暫不提示則為”99999999”
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prsnClrgD { get; set; }
    }
    #endregion 5.1 變更提示日申請 API 請求訊息內容
    #region 5.2 變更提示日申請 API 回應訊息內容

    #endregion 5.2 變更提示日申請 API 回應訊息內容
    public class SignedData5_1ResponseMsg : SignedDataResponseMsgBase
    {
        /// <summary>
        /// API 交易唯一編號，同請求訊息的tx_no
        /// </summary>
        [StringLength(36, MinimumLength = 36)]
        [Required]
        public string txNo { get; set; }

    }
    #endregion 5. 「變更提示日申請」API 訊息規格

    #region 6. 「查詢申請」API 訊息規格  bank-->center  https://{echeck-host}/ECHECK_API/V1/inquiry/txnECheck
    #region 6.1 查詢申請 API 請求訊息內容
    public class SignedData6_1Msg : SignedDataMsgBase
    {
        /// <summary>
        ///  01:發票人 02:執票人 03:背書人 04:被背書人
        /// </summary>
        [StringLength(2)]
        [Required]
        public string txType { get; set; }

    }

    public class SignedDataPayload6_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload6_1 unsignedDataPayload6_1 { get; set; }
    }
    /// <summary>
    /// Represents an unsigned data payload for version 6.1, containing information about a check and an optional
    /// comment.
    /// </summary>
    /// <remarks>This class is used to encapsulate data related to a specific check, including its details and
    /// any associated comments.</remarks>
    public class UnsignedDataPayload6_1/*:CheckInfo6_1*/
    {

        [JsonProperty("checkInfo")]
        [JsonPropertyName("checkInfo")]
        public CheckInfo6_1 checkInfo6_1 { get; set; } = new();
        /// <summary>
        /// Represents the check information associated with this object.
        /// </summary>
        /// <remarks>This field is serialized or deserialized using the JSON property name
        /// "checkInfo".</remarks>
        //[JsonProperty("checkInfo")]            // 若專案使用 Newtonsoft.Json，保留此屬性
        //                                       //[JsonPropertyName("checkInfo")]      // 若專案使用 System.Text.Json，改用這行（並移除上行）
        //[Required]
        //public CheckInfo6_1 checkInfo { get; set; } = new CheckInfo6_1();

        /// <summary>
        /// 附言
        /// </summary>
        //public string comment { get; set; } = string.Empty;
    }


    //public class UnsignedDataPayload6_1
    //{
    //    /// <summary>
    //    /// 票據種類，如以下值： "61": 電子支票
    //    /// </summary>
    //    [StringLength(2, MinimumLength = 2)]
    //    [Required]
    //    public string checkType { get; set; } = "61";

    //    /// <summary>
    //    /// 支票號碼，前2 位為英文字軌，後7位為數字
    //    /// </summary>
    //    [StringLength(9, MinimumLength = 9)]
    //    [Required]
    //    public string checkNo
    //    {
    //        get; set;
    //    }

    //    /// <summary>
    //    /// 發票人帳號(支存帳號) 
    //    /// </summary>
    //    [StringLength(16, MinimumLength = 9)]
    //    [Required]
    //    public string drwrAcctNo { get; set; }

    //    /// <summary>
    //    /// 發票日，格式為yyyyMMdd (西元年) 
    //    /// </summary>
    //    [StringLength(8, MinimumLength = 8)]
    //    [Required]
    //    public string checkD { get; set; }

    //    /// <summary>
    //    /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
    //    /// </summary>
    //    [StringLength(9, MinimumLength = 9)]
    //    [Required]
    //    public string payingBkCod { get; set; }

    //    /// <summary>
    //    /// 查詢日期起
    //    /// </summary>
    //    [StringLength(8, MinimumLength = 8)]
    //    [Required]
    //    public string inquBegD { get; set; }

    //    /// <summary>
    //    /// 查詢日期迄
    //    /// </summary>
    //    [StringLength(8, MinimumLength = 8)]
    //    [Required]
    //    public string inquEndD { get; set; }

    //    /// <summary>
    //    /// 附言
    //    /// </summary>
    //    public string comment { get; set; } = string.Empty;
    //}

    public class CheckInfo6_1
    {
        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
       // [StringLength(2, MinimumLength = 2)]
        [StringLength(2)]
        public string checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]
        [StringLength(9)]
        public string? checkNo
        {
            get; set;
        } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        //[StringLength(16, MinimumLength = 0)]
        [StringLength(16)]
        public string? drwrAcctNo { get; set; } = null;

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
      
        //public string? checkD { get; set; } = null;

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]
        [StringLength(9)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 查詢日期起
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
        [StringLength(8)]
        public string? inquBegD { get; set; } = null;

        /// <summary>
        /// 查詢日期迄
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
        [StringLength(8)]
        public string? inquEndD { get; set; } = null;


        /// <summary>
        /// 提示行代號
        /// </summary>
        //[Display(Name = "提示行代號")]
        //[StringLength(7, MinimumLength = 3)]
        //public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        //[Display(Name = "執票人帳號")]
        //[StringLength(16, MinimumLength = 16)]
        //public string? payeeAcctInfo { get; set; } = null;
    }

    public class CheckInfo6_1Query   
    {
        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [StringLength(2)]

        public string? checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [StringLength(9)]

        public string? checkNo
        {
            get; set;
        } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(16)]

        public string? drwrAcctNo { get; set; } = null;

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [StringLength(8)]

        public string? checkD { get; set; } = null;

        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 查詢日期起
        /// </summary>
        [StringLength(8)]
        public string? inquBegD { get; set; } = null;

        /// <summary>
        /// 查詢日期迄
        /// </summary>
        [StringLength(8)]
        public string? inquEndD { get; set; } = null;
    }
    #endregion 6.1 查詢申請 API 請求訊息內容


    #region 6.2 查詢申請 API 回應訊息內容
    public class SignedData6_1ResponseMsg : SignedDataResponseMsgBase
    {
        /// <summary>
        /// API 交易唯一編號，同請求訊息的tx_no
        /// </summary>
        [StringLength(36, MinimumLength = 36)]
        [Required]
        public string txNo { get; set; }
        /// <summary>
        /// 筆數
        /// </summary>
        [StringLength(5, MinimumLength = 0)]
        [Required]
        public string recordNum { get; set; }

        [JsonProperty("checkList")]
        public List<CheckInfo6_2> listCheckInfo { get; set; } = new();


    }

    public class SignedData6_1ResponseMsgLLocal : SignedDataResponseMsgBase
    {
        /// <summary>
        /// API 交易唯一編號，同請求訊息的tx_no
        /// </summary>
        [StringLength(36, MinimumLength = 36)]
        [Required]
        public string txNo { get; set; }
        /// <summary>
        /// 筆數
        /// </summary>
        [StringLength(5, MinimumLength = 0)]
        [Required]
        public string recordNum { get; set; }

        [JsonProperty("checkList")]
        public List<CheckInfoDB> listCheckInfo { get; set; } = new();


    }

    [Index("drwrAcctNo", Name = "IX_CheckInfoBase_drwrAcctNo")]
    public class CheckInfoBase
    {
        #region basic data

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string checkNo { get; set; } = "000000000";


        /// <summary>
        /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
        /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉
        /// 讓成功)、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。
        /// </summary>
        [Display(Name = "票據狀態")]
        [StringLength(10, MinimumLength = 1)]
        [Required]
        public string checkstatus { get; set; } = "N/A";

        /// <summary>
        /// 兌付狀態 "01" not  presented  "02"  presented
        /// </summary>
        [Display(Name = "兌付狀態")]
        [StringLength(10, MinimumLength = 1)]
        [Required]
        public string paidstatus { get; set; } = "01";


        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [Display(Name = "發票人帳號(支存帳號)")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; } = "000000000";

        /// <summary>
        /// 發票人資訊：公司名稱/戶名(付款人  姓名或商號) 中文UTF-8 編碼
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        [Required]
        public string drwr { get; set; } = "N/A";


        /// <summary>
        /// 發票人統一編號
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Required]
        public string drwrID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; } = "000000000";


        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 幣別代號，固定使用"TWD"台幣
        /// </summary>
        [Display(Name = "幣別代號")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string currCod { get; set; } = "TWD";

        /// <summary>
        /// 金額，單位為元，必須為整數
        [Display(Name = "金額(元)")]
        //[StringLength(10, MinimumLength = 10)]
        [Required]
        public int amt { get; set; } = 0;

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票     "62": 電子本行支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; } = "61";


        /// <summary>
        /// 票據樣式”C”:中文樣式 “E”:英文樣式 預設值為”C” 
        /// </summary>
        [Display(Name = "票據樣式")]
        [StringLength(1, MinimumLength = 1)]
        [Required]
        public string chTmplt { get; set; } = "C";

        /// <summary>
        /// 提示行代號
        /// </summary>
        [Display(Name = "提示行代號")]
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string payeeBkCod { get; set; } = "0000000";


        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [Display(Name = "執票人帳號")]
        [StringLength(16, MinimumLength = 16)]
        [Required]
        public string payeeAcctInfo { get; set; } = "0000000000000000";

        /// <summary>
        /// 是否禁止背書轉讓，
        /// </summary>
        [Display(Name = "禁止背書轉讓")]
        [Required]
        public bool payeeOnly { get; set; } = false;

        /// <summary>
        /// 付款地： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        [Display(Name = "付款地")]
        [StringLength(5, MinimumLength = 5)]
        [Required]
        public string payingPlace { get; set; } = "00000";

        /// <summary>
        /// 付款行名稱 
        /// </summary>
        [Display(Name = "付款行名稱")]
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string payingBkName { get; set; } = "N/A";


        /// <summary>
        /// 付款行電話， 區碼與電話須以”-“隔開
        /// </summary>         
        [Display(Name = "付款行電話")]
        [StringLength(20, MinimumLength = 8)]
        [Required]
        public string payingBkTel { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


        /// <summary>
        /// 轉讓日期，格式為yyyyMMdd (西元年) txType =”02”或txType=”03”則為必要
        /// </summary>
        [Display(Name = "轉讓日期")]
        [StringLength(8, MinimumLength = 8)]
        public string trnsfDate { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 背書人資訊：公司名稱/戶名  (背書人姓名或商號)  txType =”02”則為必要
        /// </summary>
        [StringLength(160, MinimumLength = 1)]
        [Display(Name = "背書人資訊")]
        public string endorser { get; set; } = "N/A";

        /// <summary>
        /// 背書人統一編號編  txType=”02”則為必要
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "背書人統一編號編")]
        public string endorsID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";

        /// <summary>
        /// 執票人統一編號編   txType=”03”則為必要
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Display(Name = "執票人統一編號編")]
        public string assignID { get; set; } = "REDACTED_CONFIGURE_LOCALLY";
        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [Display(Name = "執票人身份識別代碼")]
        public string payeeNo { get; set; } = "01";

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        [Required]
        [Display(Name = "執票人身份資訊")]
        public string payeeIdNo { get; set; } = "N/A";

        #endregion basic data
        /// <summary>
        /// 背書歷程資訊  txType=”02”或”03”則為必要，若電子 支票經過轉存，僅列入過往背書轉讓 歷程，無需列入轉存歷程。
        /// /// </summary>
       // public List<Endorsement> endorsement { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼 txType=”01”則為必要
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Display(Name = "簽章演算法產生的簽章值")]
        public string userSigValue { get; set; } = "N/A";

        /// <summary>
        /// 背書人/轉存人簽章值資料， 以Base64URL 編碼 txType=”02”或”03”則為必要
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Display(Name = "背書人/轉存人簽章值資料")]
        public string endrserSigValue { get; set; } = "N/A";
        /// <summary>
        /// txType=”01”則為付款行簽章值， txType=”02”則為背書行簽章值， txType=”03”則為轉存行簽章值 以 Base64URL 編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        [Display(Name = "付款行,背書行,轉存行簽章值")]
        public string bankSigValue { get; set; } = "N/A";
    }


    public class CheckInfo6_2 : CheckInfoBase
    {
        #region basic data
        [JsonProperty("endorseInfo")]
       // public List<EndorsementExtended> listEndorsementExtended { get; set; }
        public List<Endorsement> listEndorsement { get; set; }
        [JsonProperty("bonds")]
        public List<BondBase> listBondBase { get; set; }
        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        /// <summary>
        /// 附言欄， 如:押標金用途，無資料時可空白
        /// </summary>
        [Display(Name = "附言欄")]
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string comment { get; set; }
        #endregion basic data

    }

   

    //public class CheckInfo0 : CheckInfo2_1
    //{
    //    [NotMapped]
    //    [JsonProperty("endorsement")]
    //    public List<Endorsement> endorsement { get; set; } = new();
    //}
    #endregion 6.2 查詢申請 API 回應訊息內容

    #endregion  6. 「查詢申請」API 訊息規格

    #region 7. 「帳號戶名查詢」API 訊息規格  bank(out) -- center ---bank(in)

    #region 7.1 帳號戶名查詢 API 請求訊息內容  https://{echeck-host}/ECHECK_API/V1/inquiry/holdersCheck 
    /// <summary>
    /// 帳號戶名查詢 bank(out) -- center
    /// </summary>
    public class UnsignedDataPayload7_1
    {
        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        [Display(Name = "提示行代號")]
        public string payeeBkCod { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 5)]
        [Required]
        [Display(Name = "執票人帳號")]
        public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        //[Required]
        [Display(Name = "執票人身份識別代碼")]
        public string payeeNo { get; set; } = "02";

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        //[Required]
        [Display(Name = "執票人身份資訊")]
        public string payeeIdNo { get; set; }
    }



    #endregion 7.1 帳號戶名查詢 API 請求訊息內容

    #region 7.2 帳號戶名查詢 API 回應訊息內容
    public class SignedDataResponseMsg7_1 : SignedDataResponseMsg
    {
        [Display(Name = "帳號戶名")]
        [JsonProperty("holderName")]
        [JsonPropertyName("holderName")]
        public string holderName { get; set; }
    }
    #endregion 7.2 帳號戶名查詢 API 回應訊息內容

    #region 7.3 帳號戶名查詢 API 請求訊息內容 center ---bank(in)  https://{銀行 host}/ECHECK_API/V1/inquiry/holdersCheck
    /// <summary>
    /// 帳號戶名查詢
    /// </summary>
    public class UnsignedDataPayload7_3
    {
        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string payeeBkCod { get; set; }

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [StringLength(16, MinimumLength = 5)]
        [Required]
        public string payeeAcctInfo { get; set; }

        /// <summary>
        /// 執票人身份識別代碼: "01":企業戶統編 "02":個人戶手機號碼 "03":個人戶戶名 "04":個人戶統編未4 碼
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        //[Required]
        public string payeeNo { get; set; } = "02";

        /// <summary>
        /// 執票人身份資訊，依據「身份識別代碼」可以是：企業戶：統一編號 個人戶：手機號號/戶名/統編未4 碼三擇1 戶名涉及中文採用數位發展部之「 CNS11643 中文標準交換碼全字庫」進行編碼轉換與比對本欄位採用CNS11643 編碼後，再以Base64 進行編碼
        /// </summary>
        [StringLength(534, MinimumLength = 1)]
        //[Required]
        public string payeeIdNo { get; set; }
    }
    #endregion 7.3 帳號戶名查詢 API 請求訊息內容


    #region 7.4 帳號戶名查詢 API 回應訊息內容
    public class SignedDataResponseMsg7_3 : SignedDataResponseMsg
    {
        [JsonProperty("holderName")]
        public string holderName { get; set; }
    }
    #endregion 7.4 帳號戶名查詢 API 回應訊息內容

    #endregion 7. 「帳號戶名查詢」API 訊息規格

    #region 8. 「提示通知」API 訊息規格  center--> bank  (8, 9)    15:40~16:30
    #region 8.1 提示通知 API 請求訊息內容  https://{銀行 host}/ECHECK_API/V1/msg/prsnClrgReq 
    public class SignedDat8_1Msg : SignedDataMsgBase0
    {
        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        [Required]
        public string seqNo { get; set; }
    }
    public class SignedDataPayload8_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload8_1 unsignedDataPayload8_1 { get; set; }
    }
    public class UnsignedDataPayload8_1: CheckInfo8_1
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo7_1 checkInfo7_1 { get; set; } = new();

    }
    public class CheckInfo8_1:ECheck.Models.API09.UserUnsignedData
    {
        ///// <summary>
        ///// 提示交換筆數
        ///// </summary>
        //[StringLength(6, MinimumLength = 1)]
        //[Required]
        //[Display(Name = "提示交換筆數")]
        //public string prsnClrgN { get; set; }

        ///// <summary>
        ///// 提示交換總金額
        ///// </summary>
        //[StringLength(14, MinimumLength = 1)]
        //[Required]
        //[Display(Name = "提示交換總金額")]
        //public string prsnClrgTotal { get; set; }

        ///// <summary>
        ///// 提示交換日
        ///// </summary>
        //[StringLength(8, MinimumLength = 8)]
        //[Required]
        //[Display(Name = "提示交換日")]
        //public string prsnClrgD { get; set; }


        ///// <summary>
        ///// 提示行代號，其格式為 3 碼銀行代碼+4 碼分行代碼
        ///// </summary>
        ////[StringLength(8, MinimumLength = 8)]
        //// UnsignedData8DB.payeeBkCod (NIBankECheck, this class's own derived DB entity) is already
        //// nvarchar(7) in the current EF Core model snapshot - activating this attribute just makes
        //// CheckInfo8_1's own [Required]-driven validation agree with what the DB column already is,
        //// no migration needed.
        //[StringLength(7, MinimumLength = 7)]
        //[Required]
        //[Display(Name = "提示行代號")]
        //public string payeeBkCod { get; set; }

        ///// <summary>
        ///// FTP 連結 IP
        ///// </summary>
        ////[StringLength(10, MinimumLength = 10)]
        //[StringLength(15, MinimumLength = 7)]
        //[Required]
        //[Display(Name = "FTP 連結 IP")]
        //public string prsnClrgFTP { get; set; }
        ///// <summary>
        ///// FTP 應提示交換明細檔      p+8 碼銀行代碼 EC_b+7碼銀行代碼_FILE002  FTP 應提示交換明細檔
        ////        p+8 碼銀行代碼_FILE002
        ///// </summary>
        //[StringLength(17, MinimumLength = 1)]
        //[Required]
        //[Display(Name = "提示交換明細檔")]
        //public string prsnClrgFile { get; set; }

        ///// <summary>
        ///// 應提示交換明細檔時間戳記 “2024-11-19T00:05:23+08:00”
        ///// </summary>
        //[StringLength(25, MinimumLength = 1)]
        //[Required]
        //[Display(Name = "提示交換明細檔時間戳記")]
        //public string prsnClrgFileTime { get; set; }

        ///// <summary>
        ///// 註解
        ///// </summary>
        //[StringLength(80, MinimumLength = 1)]
        //[Display(Name = "註解")]
        //public string comment { get; set; }
    }
    #endregion 8.1 提示通知 API 請求訊息內容
    #region 8.2 提示通知 API 回應訊息內容
    public class SignedData8_1ResponseMsg : SignedDataResponseMsgBase
    {
       
    }
    #endregion 8.2 提示通知 API 回應訊息內容
    #endregion 8. 「提示通知」API 訊息規格


    #region 9. 「確認回覆」API 訊息規格  bank---> center 16:30~18:00
    #region 9.1 確認回覆 API 請求訊息內容 https://{echeck-host}/ECHECK_API/V1/msg/prsnClrgConf 
    public class SignedData9_1Msg : SignedDataMsgBase
    {
       
    }
    public class SignedDataPayload9_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload9_1 unsignedDataPayload9_1 { get; set; }
    }
    public class UnsignedDataPayload9_1: CheckInfo9_1
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo8_1 checkInfo8_1 { get; set; } = new();

    }
    public class CheckInfo9_1
    {
        /// <summary>
        /// 提示回覆筆數
        /// </summary>
        [StringLength(6, MinimumLength = 1)]
        [Required]
        public string prsnClrgConfN { get; set; }

        /// <summary>
        /// 提示交換總金額
        /// </summary>
        [StringLength(14, MinimumLength = 1)]
        [Required]
        public string prsnClrgConfTotal { get; set; }

        /// <summary>
        /// 提示交換日
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prsnClrgD { get; set; }


        /// <summary>
        /// 提示行代號，其格式為 2 碼交換區碼+3 碼銀行代碼+3 碼分行代碼
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prsnClrgBkCod { get; set; }


        /// <summary>
        /// FTP 提示確認回覆檔名    b+8 碼銀行代碼
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string prsnClrgConfR { get; set; }

        /// <summary>
        /// 確認回覆檔時間戳記“2024-11-19T00:05:23+08:00”
        /// </summary>
        [StringLength(25, MinimumLength = 25)]
        [Required]
        public string prsnClrgConfTime { get; set; }
        
        /// <summary>
        /// comment 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        public string comment { get; set; }
    }
    #endregion 9.1 確認回覆 API 請求訊息內容

    #region 9.2 確認回覆 API 回應訊息內容
    public class SignedData9_1ResponseMsg : SignedDataResponseMsgBase0
    {
        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        [Required]
        public string txNo { get; set; }

    }
    #endregion 9.2 確認回覆 API 回應訊息內容

    #endregion 9. 「確認回覆」API 訊息規格


    #region 10. 「提回通知」API 訊息規格 center --> bank  20:00 後
    #region 10.1 提回通知 API 請求訊息內容  https://{銀行 host}/ECHECK_API/V1/msg/paidInfoReq 
    public class SignedData10_1Msg : SignedDataMsgBase0
    {
        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        [Required]
        public string seqNo { get; set; }
    }
    public class SignedDataPayload10_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload10_1 unsignedDataPayload10_1 { get; set; } = new();
    }
    public class UnsignedDataPayload10_1: /*CheckInfo10_1*/ECheck.Models.API11.UserUnsignedData
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo9_1 checkInfo9_1 { get; set; } = new();

    }
    public class CheckInfo10_1
    {
        /// <summary>
        /// 提回付款筆數
        /// </summary>
        [StringLength(6, MinimumLength = 1)]
        [Required]
        public string paidInfoN { get; set; }


        /// <summary>
        /// 提回付款總金額
        /// </summary>
        [StringLength(14, MinimumLength = 1)]
        [Required]
        public string paidInfoTotal { get; set; }

        /// <summary>
        /// 提回交換日
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string paidInfoD { get; set; }


        /// <summary>
        /// 提回行代號，其格式為 3 碼銀行代碼+4 碼分行代碼
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string paidBkCod { get; set; } = "01004057";

        /// <summary>
        /// FTP 連結 IP 
        /// </summary>
        //[StringLength(10, MinimumLength = 10)]
        [StringLength(15, MinimumLength = 7)]
        [Required]
        public string paidInfoFTP { get; set; } = "10.59.7.143";
        /// <summary>
        /// FTP 提回付款明細檔名8 碼銀行代碼
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string paidInfoFile { get; set; } = "EC_0040578_FILE001";

        /// <summary>
        /// 應提示交換明細檔時間戳記 “2024-11-19T00:05:23+08:00”
        /// </summary>
        [StringLength(25, MinimumLength = 25)]
        [Required]
        public string paidInfoFileTime { get; set; } = "2025-11-\r\n13T20:03:05+08:00";

        /// <summary>
        /// comment 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        public string comment { get; set; } = "";
    }
    #endregion 10.1 提回通知 API 請求訊息內容

    #region 10.2 提回通知 API 回應訊息內容
    public class SignedData10_1ResponseMsg : SignedDataResponseMsgBase
    {
        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        [Required]
        public string txNo { get; set; }

    }
    #endregion 10.2 提回通知 API 回應訊息內容

    #endregion 10. 提回通知 API 回應訊息內容


    #region 11. 「開關機通知」API 訊息規格  
    #region 11.1 開關機通知 API 請求訊息內容  center-->bank  https://{銀行 host}/ECHECK_API/V1/msg/notice 

    public class SignedData11_1Msg : SignedDataMsgBase0
    {
        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txFlag { get; set; }

        
    }
    public class SignedDataPayload11_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload11_1 unsignedDataPayload10_1 { get; set; }
    }
    public class UnsignedDataPayload11_1: CheckInfo11_1
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo10_1 checkInfo10_1 { get; set; } = new();

    }
    public class CheckInfo11_1
    {
        /// <summary>
        /// 平台單位代號”9990250”
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string unitCod { get; set; } = "9990250";

        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string type { get; set; } = "01";

       

        /// <summary>
        /// 時間戳記“2024-11-19T00:05:23+08:00” 
        /// </summary>
        [StringLength(25, MinimumLength = 25)]
        [Required]
        public string time { get; set; }


        /// <summary>
        /// 應用系統代碼“2100” 
        /// </summary>
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string apID { get; set; } = "2100";

        
        /// <summary>
        /// comment 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        public string comment { get; set; }
    }


    #endregion 11.1 開關機通知 API 請求訊息內容

    #region 11.2 開關機通知 API 回應訊息內容
    public class SignedData11_1ResponseMsg : SignedDataResponseMsgBase0
    {
      
    }
    #endregion 11.2 開關機通知 API 回應訊息內容


    #region 11.3 開關機通知 API 請求訊息內容 bank--> center https://{echeck-host}/ECHECK_API/V1/msg/notice 
    public class SignedData11_3Msg : SignedDataMsgBase0
    {
        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txFlag { get; set; }

        /// <summary>
        /// 01:通知，02:查詢
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txItem { get; set; }
    }
    public class SignedDataPayload11_3
    {
        public UnsignedDataPayload11_3 unsignedDataPayload11_3 { get; set; }
    }
    public class UnsignedDataPayload11_3: CheckInfo11_3
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo10_3 checkInfo10_3 { get; set; } = new();

    }
    public class CheckInfo11_3
    {
        /// <summary>
        /// 參加單位代號，7 碼銀行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string unitCod { get; set; }


        /// <summary>
        /// 01:開機，02:關機
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string type { get; set; } = "01";


        /// <summary>
        /// 時間戳記“2024-11-19T00:05:23+08:00” 
        /// </summary>
        [StringLength(25, MinimumLength = 25)]
        [Required]
        public string time { get; set; }


        /// <summary>
        /// 應用系統代碼“2100” 
        /// </summary>
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string apID { get; set; } = "2100";

        /// <summary>
        /// comment 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        public string comment { get; set; }
    }
    #endregion 11.3 開關機通知 API 請求訊息內容

    #region 11.4 開關機通知 API 回應訊息內容
    public class SignedData11_3ResponseMsg : SignedDataResponseMsgBase0
    {

    }
    #endregion 11.4 開關機通知 API 回應訊息內容
    #endregion 11. 「開關機通知」API 訊息規格


    #region 12. 「查詢招標機關銀行代號及帳號」API 訊息規格  bank--> center  https://{echeck-host}/ECHECK_API/V1/deposit/getPccUnitInfo 

    #region 12.1 查詢招標機關銀行代號及帳號 API 請求訊息內容. 「開票銀行」發送到「電子支票平台」訊息
    public class SignedData12_1Msg : SignedDataMsgBase
    {

    }
    public class SignedDataPayload12_1
    {
        [JsonProperty("unsignedData")]
        public UnsignedDataPayload12_1 unsignedDataPayload12_1 { get; set; }
    }
    public class UnsignedDataPayload12_1: CheckInfo12_1
    {
        //[JsonProperty("checkInfo")]
        //public CheckInfo11_1 checkInfo11_1 { get; set; } = new();

    }
    public class CheckInfo12_1
    {
        /// <summary>
        /// 招標機關代碼
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        public string tenderingCode { get; set; }


        /// <summary>
        /// 標案案號
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        public string tender { get; set; }

       

        /// <summary>
        /// 公告序號(公告傳輸次數) 
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        [JsonProperty("tenderNo")]
        public string announceNum { get; set; }

         
        /// <summary>
        /// comment 
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        public string comment { get; set; }
    }
    #endregion 12.1 查詢招標機關銀行代號及帳號 API 請求訊息內容

    #region 12.2 查詢招標機關銀行代號及帳號 API 回應訊息內容
    public class SignedData12_1ResponseMsg : SignedDataResponseMsgBase0
    {
        /// <summary>
        /// API 交易唯一編號，應以UUID 方式編列
        /// </summary>
        [StringLength(36)]
        [Required]
        public string txNo { get; set; }

        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10, MinimumLength = 10)]
        [Required]
        public string seqNo { get; set; } = "0001";


        [JsonProperty("bonds")]
        public CheckInfo12_2 bonds;

        /// <summary>
        /// 公告序號(公告傳輸次數) 
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string announceNum { get; set; }

    }

    public class CheckInfo12_2
    {
        /// <summary>
        /// 招標機關代碼
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        public string tenderingCode { get; set; }

        /// <summary>
        /// 招標機關統一編號
        /// </summary>
        [StringLength(10, MinimumLength = 8)]
        [Required]
        public string tenderingID { get; set; }


        /// <summary>
        /// 招標機關名稱
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string tenderingName { get; set; }



        /// <summary>
        /// 標案案號
        /// </summary>
        [StringLength(30, MinimumLength = 1)]
        [Required]
        public string tender { get; set; }


        /// <summary>
        /// 標案名稱
        /// </summary>
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string tenderName { get; set; }

        /// <summary>
        /// 招標傳輸次數(公告序號) 
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string tenderNo { get; set; }


        /// <summary>
        /// 招標機關銀行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string tenderingBK { get; set; }

        /// <summary>
        /// 招標機關銀行帳號
        /// </summary>
        [StringLength(16, MinimumLength = 9)]
        [Required]
        public string tenderingAcct { get; set; }


        ///// <summary>
        ///// 押標金最低金額，單位為元
        ///// </summary>
        //[StringLength(10, MinimumLength = 1)]
        //[Required]
        //public string bondMim { get; set; }

        ///// <summary>
        ///// 是否前次無法決標，公告序號如大於 1 才會有
        ///// </summary>
        //[StringLength(10, MinimumLength = 1)]
        //[Required]
        //public string tenderfail { get; set; }
    

    }
    #endregion 12.2 查詢招標機關銀行代號及帳號 API 回應訊息內容

    #endregion 12. 「查詢招標機關銀行代號及帳號」API 訊息規格

    #region templates 
    public class SignedDataPayload<T> where T : class
    {
        [JsonProperty("unsignedData")]
        public T tUnsign { get; }

        [Newtonsoft.Json.JsonConstructor]
        public SignedDataPayload(T tUnsign)
        {
            this.tUnsign = tUnsign ?? throw new System.ArgumentNullException(nameof(tUnsign));
        }
    }

    public class UnsignedDataPayload<T> where T : class
    {
        [JsonProperty("checkInfo")]
        public T tPayload { get; }

        [Newtonsoft.Json.JsonConstructor]
        public UnsignedDataPayload(T tPayload)
        {
            this.tPayload = tPayload ?? throw new System.ArgumentNullException(nameof(tPayload));
        }
    }


    #endregion templates 
}

namespace NIECheckCommon.shared
{
    // 修正：移除錯誤語法並提供正確的泛型類別宣告
    // SignedDataPayload<T> 與 UnsignedDataPayload<T> 為 DTO/反序列化用的泛型型別。
    // 注意：專案內已存在無泛型的 SignedDataPayload（具體版本），泛型版本與其同名但不同 arity（允許）。
    public class ProtectedHeader
    {
        /// <summary>
        /// JWS 的格式，固定為 "JOSE+JSON"
        /// </summary>
        [StringLength(9)]
        [Required]
        public string typ { get; set; } = "JOSE+JSON";
        /// <summary>
        /// Payload 格式，固定為 "JSON" 
        /// </summary>
        [StringLength(4)]
        [Required]
        public string cty { get; set; } = "JSON";
        /// <summary>
        /// 發票銀行簽章/押碼演算法："PS512"：RSASSA-PSS using SHA-512 and MGF1 with SHA-512
        /// </summary>
        [StringLength(5)]
        [Required]
        public string alg { get; set; } = "PS512";
        /// <summary>
        /// kid 之值以金融機構代號三位、減號及版本號碼組成，版本號碼以00 及01 代表兩代基碼，採用兩代基碼主要目的當週期性更換基碼時，交易不受其中一代基碼更新所影響
        /// </summary>
        [StringLength(64, MinimumLength = 1)]
        [Required]
        public string kid { get; set; }

        /// <summary>
        /// 簽章時戳(Unix Timestamp 時間戳) 從UTC1970 年1 月1 日0 時0 分0 秒起至現在的總秒數
        /// </summary>
        [Required]
        public int timeStamp { get; set; } = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    }
    public class SignedData
    {
        /// <summary>
        /// 交易（或回應）資料內容（JSON 格式）的Base64URL 編碼                
        /// </summary>
        [Required]
        [JsonProperty("payload")]
        public string payload { get; set; }
        /// <summary>
        /// JWS Protected Header（JSON 格式）的Base64URL 編碼
        /// </summary>
        [Required]
        [JsonProperty("protected")]
        public ProtectedHeader protectedHeader { get; set; }
        /// <summary>
        /// 簽章演算法產生的簽章值，以 Base64URL編碼
        /// </summary>
        [StringLength(344, MinimumLength = 1)]
        [Required]
        [JsonProperty("signature")]
        public string signature { get; set; }
    }

    //public class SignedDataPayload<T> where T : class
    //{
    //    [JsonProperty("unsignedData")]
    //    public T tUnsign { get; }

    //    [JsonConstructor]
    //    public SignedDataPayload(T tUnsign)
    //    {
    //        this.tUnsign = tUnsign ?? throw new System.ArgumentNullException(nameof(tUnsign));
    //    }
    //}

    //public class UnsignedDataPayload<T> where T : class
    //{
    //    [JsonProperty("checkInfo")]
    //    public T tPayload { get; }

    //    [JsonConstructor]
    //    public UnsignedDataPayload(T tPayload)
    //    {
    //        this.tPayload = tPayload ?? throw new System.ArgumentNullException(nameof(tPayload));
    //    }
    //}

    //四、 提出交換票據資料檔
    public class PresentFTPRecord
    {
        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 支票號碼，7 位（最終定案，2026-10-22，證據見下）。原宣告 9 碼（誤植註解「前2位為
        /// 英文字軌，後7位為數字」），2026-10-22 這天先改 7、又因一筆長度 162 的下載內容剛好
        /// 162/54=3 整除而誤判改回 9，最後用真實一批「01004071AB00003...」3 筆內容逐欄位解碼
        /// 定案：用 7 碼寬度（單筆 52 bytes）解出 checkType="61"（文件上唯一合法值，電子支票）、
        /// checkD=20261002/05/07（合理的連續日期）；用 9 碼寬度（單筆 54 bytes）解出的 checkType=
        /// "00"（不是合法值）、checkD="26100201" 這種不成形的亂碼 - 證明 7 碼才是真正對的欄寬，
        /// 跟 V4 規格書 P.204 欄位表、以及 FixedWidthSerializer.cs 自己內建範例（checkNo="AB00001"，
        /// 標註寬度 7）完全一致。之前誤判改回 9 碼，很可能是因為拿 DB 裡「這次修正之前」就已經存在、
        /// 用舊的 9 碼慣例產生的舊資料（162 bytes／3 筆＝54 bytes/筆）去跟改成 7 碼之後的新程式碼比
        /// 對，純屬新舊資料格式交替期的舊資料不相容，不是這個 9 碼才是對的證據 - FixedWidthSerializerLeftPad.
        /// Serialize 完全依 [StringLength] 反射決定寬度，IssueController.cs 的編碼邏輯本身沒有另外的 bug。
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(7, MinimumLength = 7)]

        public string checkNo { get; set; }

        /// <summary>
        /// 提示行代號
        /// </summary>
        [Display(Name = "提示行代號")]
        [StringLength(8, MinimumLength = 8)]
        public string payeeBkCod { get; set; }

        [Display(Name = "發票人帳號")]
        [StringLength(9, MinimumLength = 9)]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string checkType { get; set; }

        /// <summary>
        /// 金額，單位為元，必須為整數
        [Display(Name = "金額(元)")]
        [StringLength(10, MinimumLength = 10)]
        [Required]
        public int amt { get; set; }

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string checkD { get; set; }
    }
    public class PresentFTPLastRecord
    {
        /// <summary>
        /// 合計筆數
        /// </summary>
        [Display(Name = "合計筆數")]
        [StringLength(6, MinimumLength = 1)]
        [Required]
        public string totalN { get; set; }
        /// <summary>
        /// 合計金額
        /// </summary>
        [Display(Name = "合計金額")]
        [StringLength(14, MinimumLength = 1)]
        [Required]
        public string totalAmt { get; set; }

        /// <summary>
        /// EOF
        /// </summary>
        [Display(Name = "EOF")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string eof { get; set; } = "EOF";
    }

    //六、 提出交換票據資料結果檔
    public class PresentFTPRecordToPay : PresentFTPRecord
    {   /// <summary>
        /// 交換結果
        /// </summary>
        [Display(Name = "交換結果")]
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string result { get; set; }
    }

    //五、 提回交換票據資料檔
    public class PaidFTPRecord
    {
        /// <summary>
        /// 提示行代號 ==> "mrdf_send_bank" 05009830
        /// </summary>
        [Display(Name = "提示行代號")]
        [StringLength(8, MinimumLength = 8)]
        public string payeeBkCod { get; set; }


        // BUG FIX (2026-10-26): blank1/blank2/backup/machineCode/reserve are pure fixed-width-file
        // filler/reserved bytes - PresentFTPRecord (this type's 提示-direction sibling) has no equivalent
        // fields at all, so AutoMapper's CreateMap<PaidFTPRecord, PresentFTPRecordToPay>().ReverseMap()
        // (used by IssueController.ProcessOnePresentFTPRecord10_1 to build a PaidFTPRecord/PaidFTPRecordDB
        // from a PresentFTPRecordToPay) has no source member to map these 5 properties from, and the
        // CheckInfoDB/CheckDBEx -> PaidFTPRecord maps (AutoMapperProfile.cs) don't set them either - so
        // every PaidFTPRecord built that way kept these 5 as C#'s default null, which is harmless until
        // SaveChangesAsync() actually tries to INSERT the mapped PaidFTPRecordDB row: 'backup' has no
        // [Required]/[StringLength] validation that rejects null (StringLengthAttribute treats null as
        // valid), but the DB column is NOT NULL, so EF Core's SqlException only surfaces at that INSERT -
        // "無法插入 NULL 值到資料行 'backup'" (file: IssueController.cs:6334, the SaveChangesAsync call right
        // after AddAsync(paidFTPRecordDB)). blank1/blank2/machineCode/reserve are exactly the same class of
        // gap (also non-nullable string, also never set by any of those maps) and would fail the same way
        // on whichever one SQL happens to check first once 'backup' is fixed - given space-padded defaults
        // here, matching their own declared [StringLength] width, so a freshly-mapped record is never null
        // and (if ever run through FixedWidthSerializer, which blindly PadLeft/Substrings these) never hits
        // a NullReferenceException there either. Same fix philosophy already used for
        // PresentFTPRecordToPay.result (see CreateMap<PresentFTPRecord, PresentFTPRecordToPay>()'s own
        // comment in AutoMapperProfile.cs) - a quiet "unmapped destination member stays default(T)" gap,
        // just caught one step later here (at INSERT) instead of at read time.
        [StringLength(3, MinimumLength = 3)]
        public string blank1 { get; set; } = "   ";

        /// <summary>
        /// 支票號碼，7 位（最終定案，2026-10-22，與 PresentFTPRecord.checkNo 同步修正 - 完整的
        /// 逐欄位真實資料解碼證據見該欄位自己的註解）。mrdf_bill_no 0277679 範例只顯示後 7 位數字
        /// 部分，不是這個欄位真正的寬度依據。
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(7, MinimumLength = 7)]
        public string checkNo { get; set; }


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// 付款行代號為2碼交換所別”01”+銀行代號前6碼
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        public string payingBkCod { get; set; }


        [StringLength(5, MinimumLength = 5)]
        public string blank2 { get; set; } = "     ";

        /// <summary>
        ///發票人帳號 mrdf_acc_id_no   05327002330
        /// </summary>
        [Display(Name = "發票人帳號")]
        [StringLength(9, MinimumLength = 9)]
        public string drwrAcctNo { get; set; }

        [StringLength(4, MinimumLength = 4)]
        public string backup { get; set; } = "    ";
        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        public string checkType { get; set; }

        /// <summary>
        /// 金額，單位為元，必須為整數   mrdf_txn_amt  1754196
        [Display(Name = "金額(元)")]
        public int amt { get; set; }

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) mrdf_txn_date
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        public string exDate { get; set; }


        [StringLength(2, MinimumLength = 2)]
        public string machineCode { get; set; } = "  ";

        [StringLength(1, MinimumLength = 1)]
        public string reserve { get; set; } = " ";

    }
    public class PaidFTPRecordLastRecord
    {
        /// <summary>
        /// 合計筆數
        /// </summary>
        [Display(Name = "合計筆數")]
        [StringLength(6, MinimumLength = 1)]
        [Required]
        public string totalN { get; set; }
        /// <summary>
        /// 合計金額
        /// </summary>
        [Display(Name = "合計金額")]
        [StringLength(14, MinimumLength = 1)]
        [Required]
        public string totalAmt { get; set; }

        // CORRECTION (2026-10-27): a same-day earlier fix wrongly added an eof("EOF", 3 bytes) field
        // here, reasoning from the real downloaded content, which did end in a literal "EOF" at the
        // time. Checked directly against the V4 spec PDF (電子支票OpenAPI介接規格說明書銀行版V4.pdf,
        // page 203, 「五、提回交換票據資料檔」「檔案最後一筆資料」) per the user's correction: the spec
        // table for THIS file explicitly lists only 2 rows for the trailer - 提回票據總張數(6 bytes) and
        // 提回票據總金額(14 bytes), 20 bytes total, with NO third "EOF" row - unlike the adjacent
        // 「四、提出交換票據資料檔」/「六、提出交換票據資料結果檔」sections (page 202/204), whose own
        // trailers explicitly DO list a third row, EOF(3 bytes), 23 bytes total. The spec deliberately
        // gives this one file (提回, FILE001) a 20-byte trailer with no EOF marker, different from its
        // 提出-direction siblings - this type must stay totalN+totalAmt only, matching that.
        // The real cause of the "合計金額：00000060540EOF" symptom this was chasing was NOT a missing
        // field on this type - it was IssueController.PaidOneBank0 (the method that builds this very
        // file) accidentally serializing a PresentFTPLastRecord (the WRONG, 提示-direction type, which
        // DOES carry an eof="EOF" default) instead of this type, fixed separately in IssueController.cs
        // the same day (see that method's own fix comment). That type-mismatch fix alone - once this
        // type is correctly kept at 20 bytes, no eof field - makes PaidOneBank0 stop writing the stray
        // "EOF" onto new files at all, so no eof field belongs on this type.
    }



    // 七、 提出退票電子資料檔 - V4 規格書 P.205（附件三）：控制首錄（PH-xxx）+ 明細錄（PR-xxx，一筆退票一行）
    // + 控制尾錄（PT-xxx）。規格原文註記（原文三點）：(1) 檔案為 text 檔，內含 ASCII 碼；(2) 新一行為 hex
    // 0D0A（CRLF）——這點跟 PresentFTPRecord/PaidFTPRecord 系列「整段字元流、完全沒有分隔字元」不同，這份
    // 檔案的明細錄之間規格明文要求用 CRLF 分隔；(3) 明細錄欄位名稱前的 "*" 記號代表該欄位為必要輸入欄位
    // （已對應標成 [Required]）。目前只有資料模型，尚未接上實際的檔案組裝/解析/SFTP 收送邏輯（Phase 2 的
    // EC10-EC15+CTLREC/EC11/EC21 仍「尚未開始規格解讀」，這組新模型屬於同一批尚待銜接的統計/明細檔工作）。

    /// <summary>提出退票電子資料檔 - 控制首錄（PH-xxx，V4 規格書 P.205）。</summary>
    public class SubmitReturnedCheckControlHeaderRecord
    {
        /// <summary>首錄別（PH-BOF），固定值 'BOF'。</summary>
        [Display(Name = "首錄別")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string phBof { get; set; } = "BOF";

        /// <summary>資料代號（PH-CDATA），固定值 'RM01'。</summary>
        [Display(Name = "資料代號")]
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string phCdata { get; set; } = "RM01";

        /// <summary>處理日期（PH-TDATE），民國年 xxxxyyzz 格式（年4碼+月2碼+日2碼）。</summary>
        [Display(Name = "處理日期")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string phTdate { get; set; }

        /// <summary>處理時間（PH-TTIME），hhmmss 格式。</summary>
        [Display(Name = "處理時間")]
        [StringLength(6, MinimumLength = 6)]
        [Required]
        public string phTtime { get; set; }

        /// <summary>發送單位代號（PH-SORG），代表行代號。</summary>
        [Display(Name = "發送單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string phSorg { get; set; }

        /// <summary>接收單位代號（PH-RORG），固定值 '019990250'。</summary>
        [Display(Name = "接收單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string phRorg { get; set; } = "019990250";

        /// <summary>備用（PH-FILLER）。</summary>
        [StringLength(81, MinimumLength = 81)]
        public string phFiller { get; set; }
    }

    /// <summary>提出退票電子資料檔 - 明細錄（PR-xxx，一筆退票一行，V4 規格書 P.205）。</summary>
    public class SubmitReturnedCheckDetailRecord
    {
        /// <summary>發票人帳號（PR-CLNO）。*必要輸入欄位。</summary>
        [Display(Name = "發票人帳號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string prClno { get; set; }

        /// <summary>票據種類（PR-CHTYPE）。</summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        public string prChtype { get; set; }

        /// <summary>票據號碼（PR-CKNO）。*必要輸入欄位。</summary>
        [Display(Name = "票據號碼")]
        [StringLength(7, MinimumLength = 7)]
        [Required]
        public string prCkno { get; set; }

        /// <summary>
        /// 票面金額（PR-AMT）。*必要輸入欄位。15 位數字，刻意以 <see cref="long"/> 儲存而不是
        /// <see cref="string"/>：FixedWidthSerializer(LeftPad).Serialize 對數字型別屬性會自動用屬性上
        /// [StringLength] 宣告的寬度做 ToString().PadLeft(width, '0')，呼叫端只需直接指派數值，不需要
        /// 自己手動組一個補零字串再指派。這是吸取 PresentFTPLastRecord.totalN/totalAmt（string 型別，呼叫端
        /// 在 IssueController.cs 手動補零卻補錯寬度，導致合計筆數/合計金額被 Serialize 的「超長字串從左邊
        /// 截斷」邏輯靜默算錯，2026-10-21 才查出並修正）的教訓後，刻意在新模型裡避免重蹈覆轍的設計選擇。
        /// </summary>
        [Display(Name = "票面金額")]
        [StringLength(15, MinimumLength = 15)]
        [Required]
        public long prAmt { get; set; }

        /// <summary>退票日（PR-RRDT）。*必要輸入欄位。</summary>
        [Display(Name = "退票日")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prRrdt { get; set; }

        /// <summary>退票類型（PR-RTYPE）。*必要輸入欄位。</summary>
        [Display(Name = "退票類型")]
        [StringLength(1, MinimumLength = 1)]
        [Required]
        public string prRtype { get; set; }

        /// <summary>提示行代號（PR-PBANK）。*必要輸入欄位。</summary>
        [Display(Name = "提示行代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string prPbank { get; set; }

        /// <summary>理由單號碼（PR-RNO）。*必要輸入欄位。</summary>
        [Display(Name = "理由單號碼")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prRno { get; set; }

        /// <summary>退票理由代號（PR-RRES）。*必要輸入欄位。</summary>
        [Display(Name = "退票理由代號")]
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string prRres { get; set; }

        /// <summary>組織型態（PR-TYPE）。</summary>
        [Display(Name = "組織型態")]
        [StringLength(1, MinimumLength = 1)]
        public string prType { get; set; }

        /// <summary>身分證統一編號（PR-PID）。</summary>
        [Display(Name = "身分證統一編號")]
        [StringLength(10, MinimumLength = 10)]
        public string prPid { get; set; }

        /// <summary>營利事業統一編號（PR-ID）。</summary>
        [Display(Name = "營利事業統一編號")]
        [StringLength(8, MinimumLength = 8)]
        public string prId { get; set; }

        /// <summary>出生年月日（PR-BRD）。</summary>
        [Display(Name = "出生年月日")]
        [StringLength(8, MinimumLength = 8)]
        public string prBrd { get; set; }

        /// <summary>退票行代號（PR-RBANK）。*必要輸入欄位。</summary>
        [Display(Name = "退票行代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string prRbank { get; set; }

        /// <summary>提示人(行)存款帳號或代號（PR-PCLNO）。</summary>
        [Display(Name = "提示人(行)存款帳號或代號")]
        [StringLength(14, MinimumLength = 14)]
        public string prPclno { get; set; }

        /// <summary>外埠託收單位代號（PR-OUCO）。</summary>
        [Display(Name = "外埠託收單位代號")]
        [StringLength(2, MinimumLength = 2)]
        public string prOuco { get; set; }

        /// <summary>非當日退票註記（PR-NMARK）。"N"：非當日退票。</summary>
        [Display(Name = "非當日退票註記")]
        [StringLength(1, MinimumLength = 1)]
        public string prNmark { get; set; }

        /// <summary>備用（PR-FILLER）。</summary>
        [StringLength(6, MinimumLength = 6)]
        public string prFiller { get; set; }
    }

    /// <summary>提出退票電子資料檔 - 控制尾錄（PT-xxx，V4 規格書 P.205）。</summary>
    public class SubmitReturnedCheckControlTrailerRecord
    {
        /// <summary>尾錄別（PT-EOF），固定值 'EOF'。</summary>
        [Display(Name = "尾錄別")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string ptEof { get; set; } = "EOF";

        /// <summary>資料代號（PT-CDATA），固定值 'RM01'。</summary>
        [Display(Name = "資料代號")]
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string ptCdata { get; set; } = "RM01";

        /// <summary>處理日期（PT-TDATE），民國年 xxxxyyzz 格式。</summary>
        [Display(Name = "處理日期")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string ptTdate { get; set; }

        /// <summary>發送單位代號（PT-SORG），代表行代號。</summary>
        [Display(Name = "發送單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string ptSorg { get; set; }

        /// <summary>接收單位代號（PT-RORG），固定值 '019990250'。</summary>
        [Display(Name = "接收單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string ptRorg { get; set; } = "019990250";

        /// <summary>總張數（PT-TAMOUNT）。8 位數字，以 <see cref="int"/> 儲存（理由同 PR-AMT 的註解）。</summary>
        [Display(Name = "總張數")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public int ptTamount { get; set; }

        /// <summary>總金額（PT-TAMT）。15 位數字，以 <see cref="long"/> 儲存（理由同 PR-AMT 的註解）。</summary>
        [Display(Name = "總金額")]
        [StringLength(15, MinimumLength = 15)]
        [Required]
        public long ptTamt { get; set; }

        /// <summary>備用（PT-FILLER）。</summary>
        [StringLength(64, MinimumLength = 64)]
        public string ptFiller { get; set; }
    }

    // 八、 提回退票電子資料檔 - V4 規格書 P.206-207（附件三）：控制首錄（RH-xxx）+ 明細錄（RR-xxx，一筆退票一行）
    // + 控制尾錄（RT-xxx）。這份檔案跟上面「七、提出退票電子資料檔」是一對方向相反的檔案：七是銀行把退票資料
    // 提出給本所（PH-SORG=銀行自己的代表行代號、PH-RORG 固定為本所代號 "019990250"）；八是本所把退票資料提回
    // （轉送）給銀行（RH-SORG 固定為本所代號 "019990000"——注意這個固定值跟七的 "019990250" 不同，規格書原文
    // 兩處就是不同的常數，不是抄錄錯誤、也未混用；RH-RORG 則是收件銀行自己的代表行代號，隨呼叫對象而變，不是
    // 固定值）。規格原文註記（原文只有兩點，跟七的三點不同——這份規格書在這裡沒有用 "*" 記號標示明細錄欄位哪些
    // 是必要輸入欄位，故以下明細錄欄位都不加 [Required]，只有控制首/尾錄本身一定會有值的欄位才加）：(1) 檔案為
    // text 檔，內含 ASCII 碼；(2) 新一行為 hex 0D0A（CRLF）——跟七一樣，明細錄之間規格明文要求用 CRLF 分隔，
    // 跟 PresentFTPRecord/PaidFTPRecord 系列「整段字元流、完全沒有分隔字元」不同。目前只有資料模型，尚未接上
    // 實際的檔案組裝/解析/SFTP 收送邏輯（與七同屬一批尚待銜接的工作）。

    /// <summary>提回退票電子資料檔 - 控制首錄（RH-xxx，V4 規格書 P.206）。</summary>
    public class RetrieveReturnedCheckControlHeaderRecord
    {
        /// <summary>首錄別（RH-BOF），固定值 'BOF'。</summary>
        [Display(Name = "首錄別")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string rhBof { get; set; } = "BOF";

        /// <summary>資料代號（RH-CDATA），固定值 'RC01'。</summary>
        [Display(Name = "資料代號")]
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string rhCdata { get; set; } = "RC01";

        /// <summary>處理日期（RH-TDATE），民國年 xxxxyyzz 格式（年4碼+月2碼+日2碼）。</summary>
        [Display(Name = "處理日期")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string rhTdate { get; set; }

        /// <summary>處理時間（RH-TTIME），hhmmss 格式。</summary>
        [Display(Name = "處理時間")]
        [StringLength(6, MinimumLength = 6)]
        [Required]
        public string rhTtime { get; set; }

        /// <summary>發送單位代號（RH-SORG），固定值 '019990000'（本所，非 PH-RORG 的 '019990250'——
        /// 規格書這兩處本來就是不同的常數）。</summary>
        [Display(Name = "發送單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string rhSorg { get; set; } = "019990000";

        /// <summary>接收單位代號（RH-RORG），代表行代號——收件銀行自己的代碼，隨呼叫對象而變，不是固定值。</summary>
        [Display(Name = "接收單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string rhRorg { get; set; }

        /// <summary>備用（RH-FILLER）。</summary>
        [StringLength(41, MinimumLength = 41)]
        public string rhFiller { get; set; }
    }

    /// <summary>提回退票電子資料檔 - 明細錄（RR-xxx，一筆退票一行，V4 規格書 P.206-207）。規格書這裡沒有用
    /// "*" 記號標示必要輸入欄位（跟「七、提出退票電子資料檔」不同），故以下皆未加 [Required]。</summary>
    // BUG FIX (2026-10-27): every string property below is deliberately non-[Required] per this
    // class's own doc comment (spec never marks these with "*"), but with <Nullable>enable</Nullable>
    // (NIECheckCommon.csproj) and no `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`
    // override in NIBankECheck's Program.cs, ASP.NET Core's [ApiController] auto-validation treats
    // every non-nullable `string` property as implicitly required anyway - invisible until this type
    // was actually bound as a request parameter (BuildRetrieveReturnedFileRequest.DetailRecords) and a
    // caller omitted one (hit as HTTP 400 "field is required" on rrOuco/rrNmark/rrPclno/rrRtype - the
    // specific 4 the caller happened to leave unset; any of the others would fail the same way if left
    // unset). Made every string property `string?` to match this class's own already-stated intent
    // instead of flipping the global option (which would affect every other validated DTO in the app).
    public class RetrieveReturnedCheckDetailRecord
    {
        /// <summary>發票人帳號（RR-CLNO）。</summary>
        [Display(Name = "發票人帳號")]
        [StringLength(9, MinimumLength = 9)]
        public string? rrClno { get; set; }

        /// <summary>票據種類（RR-CHTYPE）。</summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]
        public string? rrChtype { get; set; }

        /// <summary>票據號碼（RR-CKNO）。</summary>
        [Display(Name = "票據號碼")]
        [StringLength(7, MinimumLength = 7)]
        public string? rrCkno { get; set; }

        /// <summary>
        /// 票面金額（RR-AMT）。15 位數字，刻意以 <see cref="long"/> 儲存而不是 <see cref="string"/>：
        /// 理由同 SubmitReturnedCheckDetailRecord.prAmt 的註解——避免重蹈 PresentFTPLastRecord.totalN/totalAmt
        /// （string 型別、呼叫端手動補零補錯寬度，被 FixedWidthSerializerLeftPad.Serialize 的「超長字串從左邊
        /// 截斷」邏輯靜默算錯，2026-10-21 查出並修正）的覆轍。
        /// </summary>
        // BUG FIX (2026-10-27): [StringLength] on a long property is intentional metadata for
        // FixedWidthSerializer.Serialize (reads the declared width to zero-pad when writing the fixed-
        // width file - see this property's own doc comment above), but ASP.NET Core's built-in
        // StringLengthAttribute.IsValid does a hard `(string)value` cast with no type check, so the
        // moment this type is bound from a POST body (BuildRetrieveReturnedFileRequest.DetailRecords),
        // [ApiController]'s automatic model validation throws InvalidCastException ("Unable to cast
        // object of type 'System.Int64' to type 'System.String'") instead of a normal 400. [ValidateNever]
        // tells the validation visitor to skip this property while leaving [StringLength] itself fully
        // intact for FixedWidthSerializer's reflection-based use - same technique already established in
        // XChangeDBModels.cs (CheckInfoDB's 4 [ValidateNever] properties, see InCheckInfoDBsController.cs/
        // OutCheckInfoDBsController.cs for the precedent).
        [Display(Name = "票面金額")]
        [StringLength(15, MinimumLength = 15)]
        [ValidateNever]
        public long rrAmt { get; set; }

        /// <summary>退票日（RR-RRDT）。</summary>
        [Display(Name = "退票日")]
        [StringLength(8, MinimumLength = 8)]
        public string? rrRrdt { get; set; }

        /// <summary>退票行代號（RR-RBANK）。</summary>
        [Display(Name = "退票行代號")]
        [StringLength(9, MinimumLength = 9)]
        public string? rrRbank { get; set; }

        /// <summary>退票理由代號（RR-RRES）。</summary>
        [Display(Name = "退票理由代號")]
        [StringLength(2, MinimumLength = 2)]
        public string? rrRres { get; set; }

        /// <summary>提示行代號（RR-PBANK）。</summary>
        [Display(Name = "提示行代號")]
        [StringLength(9, MinimumLength = 9)]
        public string? rrPbank { get; set; }

        /// <summary>提示人(行)存款帳號或代號（RR-PCLNO）。</summary>
        [Display(Name = "提示人(行)存款帳號或代號")]
        [StringLength(14, MinimumLength = 14)]
        public string? rrPclno { get; set; }

        /// <summary>外埠託收單位代號（RR-OUCO）。</summary>
        [Display(Name = "外埠託收單位代號")]
        [StringLength(2, MinimumLength = 2)]
        public string? rrOuco { get; set; }

        /// <summary>非當日退票註記（RR-NMARK）。"N"：非當日退票。</summary>
        [Display(Name = "非當日退票註記")]
        [StringLength(1, MinimumLength = 1)]
        public string? rrNmark { get; set; }

        /// <summary>退票類型（RR-RTYPE）。</summary>
        [Display(Name = "退票類型")]
        [StringLength(1, MinimumLength = 1)]
        public string? rrRtype { get; set; }

        /// <summary>備用（RR-FILLER）。</summary>
        [StringLength(1, MinimumLength = 1)]
        public string? rrFiller { get; set; }
    }

    /// <summary>提回退票電子資料檔 - 控制尾錄（RT-xxx，V4 規格書 P.207）。</summary>
    public class RetrieveReturnedCheckControlTrailerRecord
    {
        /// <summary>尾錄別（RT-EOF），固定值 'EOF'。</summary>
        [Display(Name = "尾錄別")]
        [StringLength(3, MinimumLength = 3)]
        [Required]
        public string rtEof { get; set; } = "EOF";

        /// <summary>資料代號（RT-CDATA），固定值 'RC01'。</summary>
        [Display(Name = "資料代號")]
        [StringLength(4, MinimumLength = 4)]
        [Required]
        public string rtCdata { get; set; } = "RC01";

        /// <summary>處理日期（RT-TDATE），民國年 xxxxyyzz 格式。</summary>
        [Display(Name = "處理日期")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string rtTdate { get; set; }

        /// <summary>發送單位代號（RT-SORG），固定值 '019990000'（本所）。</summary>
        [Display(Name = "發送單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string rtSorg { get; set; } = "019990000";

        /// <summary>接收單位代號（RT-RORG），代表行代號——收件銀行自己的代碼，隨呼叫對象而變，不是固定值。</summary>
        [Display(Name = "接收單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string rtRorg { get; set; }

        /// <summary>總張數（RT-TAMOUNT）。8 位數字，以 <see cref="int"/> 儲存（理由同 RR-AMT 的註解）。</summary>
        // BUG FIX (2026-10-27): same InvalidCastException risk as RR-AMT above (see that property's
        // comment) - not currently bound from client input (built server-side in
        // OutGoingController.BuildRetrieveReturnedFile, never a request parameter itself), but fixed
        // preemptively since it's the sibling record of the same feature in the same file.
        [Display(Name = "總張數")]
        [StringLength(8, MinimumLength = 8)]
        [Required]
        [ValidateNever]
        public int rtTamount { get; set; }

        /// <summary>總金額（RT-TAMT）。15 位數字，以 <see cref="long"/> 儲存（理由同 RR-AMT 的註解）。</summary>
        [Display(Name = "總金額")]
        [StringLength(15, MinimumLength = 15)]
        [Required]
        [ValidateNever]
        public long rtTamt { get; set; }

        /// <summary>備用（RT-FILLER）。</summary>
        [StringLength(24, MinimumLength = 24)]
        public string rtFiller { get; set; }
    }
}