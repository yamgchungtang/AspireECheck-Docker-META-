using AutoMapper;
using Newtonsoft.Json;
using NIECheckCommon.Common;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Serialization;

namespace NIECheckCommon.Models.ECheckModelsG
{
    public class TransData
    {
        /// <summary>
        /// 票人對電子支票的簽章，採用 PKCS#7 簽章格式的 Base64 編碼txType = "01"則為必要 下述 PKCS#7 簽章封包內含：發票人的支票簽章內容（請參考
        /// userSignedSignature 的 Payload 格式），發票人的簽章憑證，簽章演算法，簽章時間戳簽章值等內容。
        /// </summary>
        /// <remarks>
        /// <para>為發票人簽章欄位，含發票人的原始簽章。</para>
        /// <para>Contains drawer's signed fields including the original drawer signature.</para>
        /// </remarks>
        [Display(Name = "發票人電子支票簽發資訊")]   // "userSignedSignature" Payload p68 txType="01" api 1
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string? userSignedSignature { get; set; }

        /// <summary>
        /// 背書人對電子支票的簽章，採用 PKCS#7 簽章格式的 Base64 編碼 txType = "02"則為必要
        ///下述 PKCS#7 簽章封包內含：背書人的支票背書轉讓簽章內容（請參考endorserSignedSignature 的 Payload 格式）背書人的簽章憑證，
        ///簽章演算法，簽章時間戳
        ///簽章值等內容。
        /// </summary>
        /// <remarks>
        /// <para>為背書人簽章欄位，含背書人的原始簽章。</para>
        /// <para>Contains endorser's signed fields including the original endorser signature.</para>
        /// </remarks>
        [Display(Name = "背書人電子支票背書資訊")]  //"endorserSignedSignature " Payload 格式 p69tx Type="02" api 1
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string? endorserSignedSignature { get; set; }

        /// <summary>
        /// 改存的電子支票資訊（非必要，txType="03" 時為必要）
        /// Deposit-converted eCheck information (Optional; Required when txType="03")
        /// </summary>
        [Display(Name = "改存電子支票資訊")]  // p71 api 1 api 2 Type="03" "depositCheckInfo"包含改存（txType="03"）的交易內容，無需簽章。格式如下
        [JsonProperty("depositCheckInfo")]
        [JsonPropertyName("depositCheckInfo")]
        public ECheck.Models.API02.DepositCheckInfo? depositCheckInfo { get; set; }

        /// <summary>
        /// 退回的電子支票資訊（非必要，txType="04" 時為必要）api 2
        /// Returned eCheck information (Optional; Required when txType="04")
        /// </summary>
        [Display(Name = "退回電子支票資訊")]
        [JsonProperty("returnCheckInfo")]
        [JsonPropertyName("returnCheckInfo")]
        public ECheck.Models.API02.ReturnCheckInfo? returnCheckInfo { get; set; }

        /// <summary>
        /// 發票人的電子支票簽發資訊，為發票人簽章欄位（含發票人的原始簽章）。txType="01"則為必要 api 2
        /// </summary>
        [JsonProperty("userSignedInfo")]
        [JsonPropertyName("userSignedInfo")]
        public ECheck.Models.API02.UserSignedInfo? userSignedInfo { get; set; }


        /// <summary>
        /// 背書人的電子支票背書資訊，為背書人簽章欄位（含背書人的原始簽章）。txType="02"則為必要 api 2
        /// </summary>
        [JsonProperty("endorseSignedInfo")]
        [JsonPropertyName("endorseSignedInfo")]
        public ECheck.Models.API02.EndorseSignedInfo? endorseSignedInfo { get; set; }

      

    }

    //public class TransData<T_UserUnsignedData>
    //{
    //    ///// <summary> 發票人對電子支票的簽章 (txType='01'時必要，PKCS#7 Base64格式) </summary>
    //    //[Display(Name = "發票人對電子支票的簽章")]
    //    //[JsonProperty("userSignedSignature")]
    //    //[JsonPropertyName("userSignedSignature")]
    //    //public string userSignedSignature { get; set; } // [cite: 144]

    //    ///// <summary> 背書人對電子支票的簽章 (txType='02'時必要，PKCS#7 Base64格式) </summary>
    //    //[Display(Name = "背書人對電子支票的簽章")]
    //    //[JsonProperty("endorserSignedSignature")]
    //    //[JsonPropertyName("endorserSignedSignature")]
    //    //public string endorserSignedSignature { get; set; } // [cite: 144]

    //    ///// <summary> 改存電子支票資訊區塊 (txType='03'時必要) </summary>
    //    //[Display(Name = "改存電子支票資訊")]
    //    //[JsonProperty("depositCheckInfo")]
    //    //[JsonPropertyName("depositCheckInfo")]
    //    //public DepositCheckInfo depositCheckInfo { get; set; } // [cite: 144]

    //    /// <summary> 交易中無需簽章與加密之常規檢核欄位 </summary>
    //    [Required(ErrorMessage = "{0}為必要欄位")]
    //    [Display(Name = "無需簽章與加密欄位")]
    //    [JsonProperty("userUnsignedData")]
    //    [JsonPropertyName("userUnsignedData")]
    //    public T_UserUnsignedData userUnsignedData { get; set; } // [cite: 144]
    //}


    public class TransData<T_UserUnsignedData>
    {
        [Display(Name = "發票人電子支票簽發資訊")]
        [JsonProperty("userSignedInfo")]
        [JsonPropertyName("userSignedInfo")]
        public ECheck.Models.API02.UserSignedInfo? userSignedInfo { get; set; } = null;

        [Display(Name = "背書人電子支票背書資訊")]
        [JsonProperty("endorseSignedInfo")]
        [JsonPropertyName("endorseSignedInfo")]
        public ECheck.Models.API02.EndorseSignedInfo? endorseSignedInfo { get; set; } = null;

        [Display(Name = "發票人對電子支票的簽章")]
        [JsonProperty("userSignedSignature")]
        [JsonPropertyName("userSignedSignature")]
        public string? userSignedSignature { get; set; } = null;

        [Display(Name = "背書人對電子支票的簽章")]
        [JsonProperty("endorserSignedSignature")]
        [JsonPropertyName("endorserSignedSignature")]
        public string? endorserSignedSignature { get; set; } = null;

        /// <summary> 改存電子支票資訊區塊 (txType='03'時必要) </summary>
        [Display(Name = "改存電子支票資訊")]
        [JsonProperty("depositCheckInfo")]
        [JsonPropertyName("depositCheckInfo")]
        public ECheck.Models.API01.DepositCheckInfo? depositCheckInfo { get; set; } = null; // [cite: 144]


        [Required(ErrorMessage = "{0}為必要欄位")]
        [Display(Name = "無需簽章與加密欄位")]
        [JsonProperty("userUnsignedData")]
        [JsonPropertyName("userUnsignedData")]
        public T_UserUnsignedData? userUnsignedData { get; set; }

     
        //public ECheck.Models.API02.UserSignedInfo ToUserSignedInfo()
        //{
        //    var phBytes = Convert.FromBase64String(this.userSignedSignature);
        //    var phJson = Encoding.UTF8.GetString(phBytes);
        //    SignedDataMultiSignatureDto dto = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(phJson);
        //    var dtoSDM = dto.ToGeneric<ECheck.Models.API01.UserSignedSignaturePayload>();
        //    ECheck.Models.API02.UserSignedSignaturePayload userSignedSignaturePayloadAPI02 = dtoSDM;

        //    ECheck.Models.API02.UserSignedInfo userSignedInfo = new ECheck.Models.API02.UserSignedInfo();
        //    userSignedInfo.userSignedSignature = this.userSignedSignature;
        //    userSignedInfo.signedPayload = dtoSDM.payload;
        //    userSignedInfo.userSigndValue = dtoSDM.signatures[0].signature;
        //    return userSignedInfo;
        //}

        public ECheck.Models.API02.UserSignedInfo ToUserSignedInfo(IMapper mapper)
        {
            if (this.userSignedSignature == null) return null;
            // 依規格 肆-三-1.2/1.3：userSignedSignature 為 PKCS#7 簽章封包的 Base64 編碼，封包內嵌
            // 發票人簽章當時的 Payload（JSON），須直接從 PKCS#7 還原，而非解析 JWS-style JSON envelope。
            var extracted = NIECheckCommon.Common.Pkcs7ContentExtractor.Extract(this.userSignedSignature);
            var payload = JsonConvert.DeserializeObject<ECheck.Models.API01.UserSignedSignaturePayload>(
                extracted.ContentJson ?? throw new InvalidOperationException("userSignedSignature 的 PKCS#7 封包未內嵌原始 Payload。"));

            var userSignedSignaturePayloadAPI02 =
                mapper.Map<ECheck.Models.API02.UserSignedSignaturePayload>(payload);

            ECheck.Models.API02.UserSignedInfo userSignedInfo = new ECheck.Models.API02.UserSignedInfo();
            userSignedInfo.userSignedSignature = this.userSignedSignature;
            userSignedInfo.signedPayload = userSignedSignaturePayloadAPI02;
            userSignedInfo.userSigndValue = extracted.SignatureValueBase64;
            return userSignedInfo;
        }

        public ECheck.Models.API02.EndorseSignedInfo? ToEndorseSignedInfo(IMapper mapper)
        {
            if (this.endorserSignedSignature == null) return null;
            // 依規格 肆-三-1.4：endorserSignedSignature 為 PKCS#7 簽章封包的 Base64 編碼，封包內嵌
            // 背書人簽章當時的 Payload（JSON）。修正：原本誤讀 this.userSignedSignature 來還原背書人
            // 內容，改為正確讀取 this.endorserSignedSignature；並改為直接還原 PKCS#7，而非解析
            // JWS-style JSON envelope。
            var extracted = NIECheckCommon.Common.Pkcs7ContentExtractor.Extract(this.endorserSignedSignature);
            var payload = JsonConvert.DeserializeObject<ECheck.Models.API01.EndorserSignedSignaturePayload>(
                extracted.ContentJson ?? throw new InvalidOperationException("endorserSignedSignature 的 PKCS#7 封包未內嵌原始 Payload。"));

            var userEndorserSignedSignaturePayload =
                mapper.Map<ECheck.Models.API02.EndorserSignedSignaturePayload>(payload);
            ECheck.Models.API02.EndorseSignedInfo endorseSignedInfo = new ECheck.Models.API02.EndorseSignedInfo();
            endorseSignedInfo.endorserSignedSignature = this.endorserSignedSignature;
            endorseSignedInfo.signedPayload = userEndorserSignedSignaturePayload;
            endorseSignedInfo.userSignedSignature = this.userSignedSignature;
            // 修正：前一手簽章值應取自背書人簽章 Payload 內的 exUserSignValue 欄位（規格 肆-三-1.4），
            // 而非本次背書人自己的簽章值。
            endorseSignedInfo.exUserSigndValue = userEndorserSignedSignaturePayload?.exUserSignValue;
            return endorseSignedInfo;
        }

        public NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned ToCheckBaseInfoForUserSigned(IMapper mapper)
        {
            var payload = NIECheckCommon.Common.Pkcs7ContentExtractor.ExtractPayload<ECheck.Models.API01.UserSignedSignaturePayload>(this.userSignedSignature);

            NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned checkBaseInfo =
                 mapper.Map<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned>(payload.checkBaseInfo);

            return checkBaseInfo;
        }

        public NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForEndorser ToCheckBaseInfoForEndorser(IMapper mapper)
        {
            // 修正：原本以 UserSignedSignaturePayload 型別解析 endorserSignedSignature 的內容，
            // 改為正確的 EndorserSignedSignaturePayload 型別。
            var payload = NIECheckCommon.Common.Pkcs7ContentExtractor.ExtractPayload<ECheck.Models.API01.EndorserSignedSignaturePayload>(this.endorserSignedSignature);

            NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForEndorser checkBaseInfo =
                 mapper.Map<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForEndorser>(payload.checkBaseInfo);

            return checkBaseInfo;
        }

        public NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForDeposit ToCheckBaseInfoForDeposit(IMapper mapper)
        {
            //var phBytes = Convert.FromBase64String(this.userSignedSignature);
            //var phJson = Encoding.UTF8.GetString(phBytes);
            //SignedDataMultiSignatureDto dto = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(phJson);
            //var dtoSDM = dto.ToGeneric<ECheck.Models.API01.UserSignedSignaturePayload>();

            NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForDeposit checkBaseInfo =
                 mapper.Map<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForDeposit>(this.depositCheckInfo.checkBaseInfo);

            return checkBaseInfo;
        }
    }


    public class Request
    {
        /// <summary> 發送此API的銀行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } = null!;

        /// <summary> 電子支票平台代號，固定為 "9990000" </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } = null!;

        /// <summary> 系統交易編號，7碼數字，同一交易日不可重複 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7, ErrorMessage = "{0}長度必須為 7 碼")]
        [RegularExpression(@"^\d{7}$", ErrorMessage = "{0}必須為 7 碼數字")]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } = null!;

        /// <summary> 交易日期時間，格式：yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; }= System.DateTimeOffset.Now.ToString("yyyyMMddHHmmss");

        ///// <summary> 交易型態 (01:簽發支票, 02:背書轉讓, 03:改存) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(2, MinimumLength = 2, ErrorMessage = "{0}長度必須為 2 碼")]
        //[RegularExpression(@"^(01|02|03)$", ErrorMessage = "{0}必須為 01:簽發支票, 02:背書轉讓, 03:改存")]
        //[Display(Name = "交易型態")]
        //[JsonProperty("txType")]
        //[JsonPropertyName("txType")]
        //public string? txType { get; set; } = null!;
    }


    public class Request<T_UserUnsignedData>: Request
    {
        /// <summary> API交易明細資料內容區塊 </summary>
        // Defaulted to a fresh instance (not left null): callers that build a Request<T> purely server-side
        // via "new()" - e.g. OutGoingController.SendCheck constructs its own ECheckTransferRequest<...> and
        // then assigns straight into request.TransData.userUnsignedData/userSignedSignature, never through
        // model binding - relied on TransData already being non-null. Without this default that threw
        // NullReferenceException at the first such assignment. (Model-bound requests - where TransData
        // itself was never null; JSON binding already yields the sub-object - are unaffected either way.)
        [Display(Name = "API交易資料內容")]
        [JsonProperty("TransData")]
        [JsonPropertyName("TransData")]
        //public TransData TransData { get; set; }
        public NIECheckCommon.Models.ECheckModelsG.TransData<T_UserUnsignedData> TransData { get; set; } = new();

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

        public Request<T_UserUnsignedData> FromBase64(string base64String, JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };
            byte[] bytes = Base64UrlHelper.Decode(base64String);
            string json = Encoding.UTF8.GetString(bytes);
            var obj = JsonConvert.DeserializeObject<Request<T_UserUnsignedData>>(json, settings);
            return obj;
        }
        #endregion Base64 helper methods

        #region add unsigned data
        public void AddUnsignedData(T_UserUnsignedData data)
        {
            this.TransData.userUnsignedData = data;
           
        }
        public void AddUserSignedInfo(ECheck.Models.API02.UserSignedInfo? data)
        {
            if (data == null) return;
            if (this.TransData == null) return;

            this.TransData.userSignedInfo = data;
        }

        public void AddEndorseSignedInfo(ECheck.Models.API02.EndorseSignedInfo? data)
        {
            if (data == null) return;
            if (this.TransData == null) return;

            this.TransData.endorseSignedInfo = data;
        }

        public void AddDepositCheckInfo(ECheck.Models.API01.DepositCheckInfo? data)
        {
            if (data == null) return;
            if (this.TransData == null) return;

            this.TransData.depositCheckInfo = data;
        }

        public void AddUserSignedSignature(string? data)
        {
            if (data == null) return;
            if (this.TransData == null) return;

            this.TransData.userSignedSignature = data;
        }

        public void AddEndrserSignature(string? data)
        {
            if (data == null) return;
            if (this.TransData == null) return;

            this.TransData.endorserSignedSignature = data;
        }
        //public void AddUserSignedSignature(string? data)
        //{
        //    if (data == null) return;
        //    if (this.TransData == null) return;

        //    // 用反射檢查 TransData 的實際型別是否有 userSignedSignature 屬性
        //    var prop = this.TransData
        //        .GetType()
        //        .GetProperty("userSignedSignature");

        //    if (prop != null && prop.CanWrite)
        //    {
        //        prop.SetValue(this.TransData, data);
        //    }
        //}

        ////public void AddEndrserSignature(string data)
        ////{
        ////    this.TransData.endorserSignedSignature = data;
        ////}
        //public void AddEndrserSignature(string? data)
        //{
        //    if (data == null) return;
        //    if (this.TransData == null) return;

        //    // 用反射檢查 TransData 的實際型別是否有 userSignedSignature 屬性
        //    var prop = this.TransData
        //        .GetType()
        //        .GetProperty("endorserSignedSignature");

        //    if (prop != null && prop.CanWrite)
        //    {
        //        prop.SetValue(this.TransData, data);
        //    }
        //}

        //public void AddUserSignedInfo(ECheck.Models.API02.UserSignedInfo? data)
        //{
        //    if (data == null) return;
        //    if (this.TransData == null) return;

        //    // 用反射檢查 TransData 的實際型別是否有 userSignedSignature 屬性
        //    var prop = this.TransData
        //        .GetType()
        //        .GetProperty("userSignedInfo");

        //    if (prop != null && prop.CanWrite)
        //    {
        //        prop.SetValue(this.TransData, data);
        //    }
        //}

        #endregion add unsigned data

        private string? _signedDataMultiSignatureBase64;
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        #region AddUserSignedPayload


        // If caller provides unsigned payload object (SignedDataMultiSignature of UnsignedDataPayload)
        public void AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload)
        {
            this.TransData.userSignedSignature = AddUserSignedPayload(data);
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
            //userSignedSignature = _signedDataMultiSignatureBase64;

        }
        // Simpler overload that only contains UserSignedPayload
       
        private string AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload data)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.UserSignedSignaturePayload>(data);
            //{
            //    payload = data,
            //    signatures = new List<Signature>()
            //};
            // 儲存序列化後的 base64
            _signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return _signedDataMultiSignatureBase64;
        }



        public void AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            this.TransData.userSignedSignature = AddUserSignedPayload(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
        }
        private string AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.UserSignedSignaturePayload>(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);

            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64(/*string dataBase64*/signedDataMultiSignature.ToBase64<ECheck.Models.API01.UserSignedSignaturePayload>(data), pfxBytes, pfxPassword, detached, digestOid);

            return pkcs7Base64;
        }


        public void AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            this.TransData.userSignedSignature = AddUserSignedPayload(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
        }
        // 在 Request<T> 類別中，加入使用憑證庫/USB key 的 overload（片段替換）
        private string AddUserSignedPayload(ECheck.Models.API01.UserSignedSignaturePayload       data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.UserSignedSignaturePayload>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);

            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(/*string dataBase64*/signedDataMultiSignature.ToBase64<ECheck.Models.API01.UserSignedSignaturePayload>(data), certThumbprint, storeName, storeLocation, detached, digestOid);

            return pkcs7Base64;

        }



        #endregion AddUserSignedPayload
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        #region AddEndrserSignedPayload
        public void AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload)
        {
            this.TransData.endorserSignedSignature = AddEndrserSignedPayload(data);
            //endrserSignature = _signedDataMultiSignatureBase64;
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;

        }
        private string AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data)
        {
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.EndorserSignedSignaturePayload>
            {
                payload = data,
                signatures = new List<Signature>()
            };

            // 儲存序列化後的 base64
            _signedDataMultiSignatureBase64 = signedDataMultiSignature.ToBase64();
            return _signedDataMultiSignatureBase64;
        }

        public void AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            this.TransData.endorserSignedSignature = AddEndrserSignedPayload(data, pfxBytes, pfxPassword, detached, digestOid);
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
        }
        private string AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            // 依規格 肆-三-1.2/1.4：endorserSignedSignature 與 userSignedSignature 一致，
            // 皆為 PKCS#7 簽章封包的 Base64 編碼，直接回傳 pkcs7Base64，不再包成 JWS envelope。
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.EndorserSignedSignaturePayload>(data, pfxBytes, pfxPassword, detached, digestOid);

            string pkcs7Base64 = /*Pkcs7Signer*/BouncyCastlePkcs7Signer.SignBase64(/*string dataBase64*/signedDataMultiSignature.ToBase64<ECheck.Models.API01.EndorserSignedSignaturePayload>(data), pfxBytes, pfxPassword, detached, digestOid);

            return pkcs7Base64;
        }

        public void AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data, T_UserUnsignedData? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            this.TransData.endorserSignedSignature = AddEndrserSignedPayload(data, certThumbprint, storeName, storeLocation, detached, digestOid);
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
        }
        // 在 Request<T> 類別中，加入使用憑證庫/USB key 的 overload（片段替換）
        private string AddEndrserSignedPayload(ECheck.Models.API01.EndorserSignedSignaturePayload data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        {
            // 依規格 肆-三-1.2/1.4：endorserSignedSignature 與 userSignedSignature 一致，
            // 皆為 PKCS#7 簽章封包的 Base64 編碼，直接回傳 pkcs7Base64，不再包成 JWS envelope。
            var signedDataMultiSignature = new SignedDataMultiSignature<ECheck.Models.API01.EndorserSignedSignaturePayload>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);

            string pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(signedDataMultiSignature.ToBase64<ECheck.Models.API01.EndorserSignedSignaturePayload>(data), certThumbprint, storeName, storeLocation, detached, digestOid);

            return pkcs7Base64;
        }


        #endregion AddEndrserSignedPayload
        //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++==
        #region template 
        // T1 UserSignedPayload or EndrserSignedPayload
        // T any class, normal unsignedDataPayload
        public void AddUserSignedPayload<T1>(T1? data, T_UserUnsignedData? unsignedDataPayload, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
        where T1 : class
        {
            if (data is UserSignedPayload usp)
            {
                this.TransData.userSignedSignature = AddUserSignedPayload(usp, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            }
            else if (data is EndrserSignedPayload usp1)
            {
                // 否則使用泛型實作簽章（會建立 SignedDataMultiSignature<T1> 並簽章）
                this.TransData.endorserSignedSignature = AddUserSignedPayload<T1>(data, pfxBytes, pfxPassword, detached, digestOid, protectedHeader0);
            }
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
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
        public void AddUserSignedPayload<T1>(T1? data, T_UserUnsignedData? unsignedDataPayload, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
       where T1 : class
        {
            if (data is UserSignedPayload usp)
            {
                this.TransData.userSignedSignature = AddUserSignedPayload(usp, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);
            }
            else if (data is EndrserSignedPayload usp1)
            {
                // 否則使用泛型實作簽章（會建立 SignedDataMultiSignature<T1> 並簽章）
                this.TransData.endorserSignedSignature = AddUserSignedPayload<T1>(data, certThumbprint, storeName, storeLocation, detached, digestOid, protectedHeader0);
            }
            if (unsignedDataPayload != null) this.TransData.userUnsignedData = unsignedDataPayload;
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
        public SignedDataMultiSignature<Request<T_UserUnsignedData>> GetSignedDataMultiSignature()
        {
            return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(this);
        }
        public SignedDataMultiSignature<Request<T_UserUnsignedData>> GetSignedDataMultiSignature(string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(this, certThumbprint, storeName, storeLocation, detached, digestOid);
        }
        public SignedDataMultiSignature<Request<T_UserUnsignedData>> GetSignedDataMultiSignature(byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(this, pfxBytes, pfxPassword, detached, digestOid);
        }
        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T_UserUnsignedData>> SignedData, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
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
        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T_UserUnsignedData>> SignedData, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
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

        public bool AddSignedDataMultiSignature(SignedDataMultiSignature<Request<T_UserUnsignedData>> SignedData, BankCredential? bankCredential, ProtectedHeader? protectedHeader0)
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

        public SignedDataMultiSignature<Request<T_UserUnsignedData>>? GetSignedDataMultiSignatureEx(BankCredential bankCredential = null, ProtectedHeader protectedHeader = null)
        {
            try
            {
                //if(bankCredential0 != null) bankCredential = bankCredential0;
                //if (protectedHeader0 != null) protectedHeader = protectedHeader0;

                if (bankCredential == null)
                {
                    return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(
                        this);
                }
                if (bankCredential.bankCredentialA != null)
                {
                    // 傳遞 protectedHeader0 到 SignedDataMultiSignature 的建構子
                    return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(
                        this,
                        bankCredential.bankCredentialA.pfxBytes,
                        bankCredential.bankCredentialA.pfxPassword,
                        bankCredential.bankCredentialA.detached,
                        bankCredential.bankCredentialA.digestOid,
                        protectedHeader);
                }
                else if (bankCredential.bankCredentialB != null)
                {
                    return new SignedDataMultiSignature<Request<T_UserUnsignedData>>(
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

    }

    public class ECheckTransferResponseBase
    {
        /// <summary> 同請求訊息的發送行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7)]
        [Display(Name = "發送行代號")]
        [JsonProperty("sourceID")]
        [JsonPropertyName("sourceID")]
        public string sourceID { get; set; } // [cite: 242, 244, 246]

        /// <summary> 同請求訊息的目的行代號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7)]
        [Display(Name = "目的行代號")]
        [JsonProperty("destID")]
        [JsonPropertyName("destID")]
        public string destID { get; set; } // [cite: 247, 249, 251]

        /// <summary> 同請求訊息的系統交易編號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(7, MinimumLength = 7)]
        [Display(Name = "系統交易編號")]
        [JsonProperty("seqNo")]
        [JsonPropertyName("seqNo")]
        public string seqNo { get; set; } // [cite: 252, 254, 256]

        /// <summary> 同請求訊息的交易日期時間 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14)]
        [Display(Name = "交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } // [cite: 257, 259, 262]

        /// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(4, MinimumLength = 4)]
        [Display(Name = "回應代碼")]
        [JsonProperty("rCode")]
        [JsonPropertyName("rCode")]
        public string rCode { get; set; } // [cite: 263, 265, 267, 303]

        /// <summary> 回應代碼的中文訊息說明 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(300)]
        [Display(Name = "回應代碼說明")]
        [JsonProperty("rCodeDesc")]
        [JsonPropertyName("rCodeDesc")]
        public string rCodeDesc { get; set; } // [cite: 268, 270, 276]

        // BUG FIX (2026-10-27): added to satisfy OutGoingController.UpdateSignedDataResponse8Async's
        // "signedDataMsgDB.payerTxID = response.txId;" call site (marked "JUST FOR TRACEABILITY - omit
        // from JSON" there), which referenced this property on every TResponse even though it was never
        // declared on this shared base class. Not part of the original wire format - never [Required],
        // and deliberately never serialized (both JsonIgnore attributes below, matching this codebase's
        // existing dual-attribute "never serialize" convention - see TxListItem.Id/SignedDataMsgDBId/
        // signedDataMsgDB in XChangeDBModels.cs) so adding it cannot change any existing API response
        // payload. Paired with a new SignedDataMsgDB.payerTxID column (see XChangeDBModels.cs) - that
        // side still needs an EF Core migration (Add-Migration + Update-Database in Visual Studio)
        // before this compiles against a real database.
        /// <summary> 外部交易識別碼，僅供追蹤用，不序列化進 JSON </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public string? txId { get; set; }

        ///// <summary> 報表對帳營業日期，格式：yyyyMMdd </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(8, MinimumLength = 8)]
        //[RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        //[Display(Name = "對帳日期")]
        //[JsonProperty("bizDate")]
        //[JsonPropertyName("bizDate")]
        //public string bizDate { get; set; } // [cite: 272, 274, 277]

        ///// <summary> 交易成功後的支票狀態 (如：簽發、背書轉讓、改存) </summary>
        //[StringLength(20)]
        //[Display(Name = "支票狀態")]
        //[JsonProperty("checkStatus")]
        //[JsonPropertyName("checkStatus")]
        //public string checkStatus { get; set; } // [cite: 279, 280, 283]
    }
}



namespace NIECheckCommon.Models.ECheckModelsG
{
    /// <summary>
    /// 每日 seqNo 產生器（7碼數字，同日不重複）
    /// 適用：單一伺服器 / 單進程部署
    /// </summary>
    public static class SeqNoGenerator
    {
        private static int _counter = 0;
        private static string _currentDate = string.Empty;
        private static readonly object _lock = new();

        /// <summary>
        /// 產生當日唯一的 7 碼數字序號
        /// </summary>
        public static string Generate()
        {
            lock (_lock)
            {
                string today = DateTimeOffset.Now.ToString("yyyyMMdd");

                // 跨日自動重置
                if (_currentDate != today)
                {
                    _currentDate = today;
                    _counter = 0;
                }

                int seq = Interlocked.Increment(ref _counter);

                if (seq > 9_999_999)
                    throw new InvalidOperationException("當日 seqNo 已達上限 9,999,999");

                // 補零到 7 碼
                return seq.ToString("D7");
            }
        }
    }

    /*
     var req = new Request
        {
            sourceID   = "0120001",
            destID     = "9990000",
            seqNo      = SeqNoGenerator.Generate(),  // e.g. "0000001"
            txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss")
        };
     
     
     */
}
