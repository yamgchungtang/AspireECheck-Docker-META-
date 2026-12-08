using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using NIECheckCommon.Common;
using System.Collections.Generic;
using System.Text;
//using static System.Runtime.InteropServices.JavaScript.JSType;

//using Newtonsoft.Json;
//using Newtonsoft.Json.Linq;
//using Newtonsoft.Json.Serialization;
//using NIECheckCommon.Common;
//using System.Collections.Generic;
//using System.Text;

namespace NIECheckCommon.Models.ECheckModelsG
{
    #region Signature
    public class KeyName
    {
        public string kid { get; set; } = "EC-9910000-01";
    }
    public class Signature
    {
        [JsonProperty("protected")]
        //[JsonConverter(typeof(Base64JsonConverter))]
        public ProtectedHeaderBase protectedHeader { get; set; }  
        
        [JsonProperty("header")]
        public KeyName header { get; set; }
        public string signature { get; set; }

        public SignatureDto ToSignatureDTO()
        {
            // protectedHeader 會在序列化時被 Base64JsonConverter 轉成 base64 字串
            var phJson = JsonConvert.SerializeObject(protectedHeader);
            var phBytes = Encoding.UTF8.GetBytes(phJson);
            // Spec (肆-四 JWS 訊息簽章) requires BASE64URL encoding for "protected".
            var protectedHeaderBase64 = Base64UrlHelper.Encode(phBytes);
            // header is normal JSON object (no special converter)
            //var headerDto = JsonConvert.DeserializeObject<KeyNameDto>(JsonConvert.SerializeObject(header));
            return new SignatureDto
            {
                protectedHeaderBase64 = protectedHeaderBase64,
                header = header,
                signature = signature
            };
        }
    }

    /// <summary>
    /// 表示數位簽名，包括受保護和未受保護的標頭以及簽名值，用於
    /// 加密訊息格式，例如 JSON Web Signature (JWS)。    
    /// </summary>
    /// <remarks>This data transfer object is typically used to serialize or deserialize signature information
    /// when working with cryptographic protocols that require detached or embedded signatures. The structure aligns
    /// with common standards for representing digital signatures in JSON-based formats.</remarks>
    public class SignatureDto
    {
        [JsonProperty("protected")]
        //[JsonConverter(typeof(Base64JsonConverter))]
        //public ProtectedHeader protectedHeader { get; set; }
        public string protectedHeaderBase64 { get; set; } = "";
        [JsonProperty("header")]
        public KeyName header { get; set; }

        [JsonProperty("signature")]
        public string signature { get; set; }

        public Signature ToSignature()
        {
            ProtectedHeaderBase? protectedHeader = null;
            if (!string.IsNullOrEmpty(protectedHeaderBase64))
            {
                // protectedBase64 is Base64URL of JSON (spec 肆-四 JWS 訊息簽章). Tolerant of legacy
                // standard Base64 too, since older senders may not yet be spec-compliant.
                var phBytes = Base64UrlHelper.Decode(protectedHeaderBase64);
                var phJson = Encoding.UTF8.GetString(phBytes);
                protectedHeader = JsonConvert.DeserializeObject<ProtectedHeaderBase>(phJson);
            }
            // header is normal JSON object (no special converter)
            var headerObj = header != null ? JsonConvert.DeserializeObject<KeyName>(JsonConvert.SerializeObject(header)) : new KeyName();
            return new Signature
            {
                protectedHeader = protectedHeader ?? new ProtectedHeaderBase(),
                header = headerObj ?? new KeyName(),
                signature = signature
            };
        }
    }
    #endregion Signature
    //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
    #region JWS
    /// <summary>
    /// JWS user signed data with multi signatures
    /// </summary>
    /// <typeparam name="T">payload type</typeparam>
    public class SignedDataMultiSignature<T>
    where T : class
    {
        #region properties
        [JsonProperty("payload")]
        //[JsonConverter(typeof(Base64JsonConverter))]
        public T payload { get; set; }

        // 修正：移除多餘空白，確保序列化的屬性名稱正確
        [JsonProperty("signatures")]
        public List<Signature> signatures { get; set; } = new List<Signature>();
        #endregion properties


        #region CONSTRUCTORS 

        public SignedDataMultiSignature()
        {
            // 預設建構子，允許序列化 / 逐步建構
        }

        public SignedDataMultiSignature(T data) : this()
        {
            payload = data;
        }


        /// <summary>
        /// 建構時同時用憑證庫中的憑證對 payload 簽章（會呼叫外部 Pkcs7Signer）
        /// 若簽章失敗會拋例外，建議呼叫端以 try/catch 處理。
        /// </summary>
        public SignedDataMultiSignature(T data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation,
            bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null,
            bool bUsingBouncyCastle = true)
            : this(data)
        {
            // 1) 先取得 payload 的 base64 表示

            payload = data;
            string payloadBase64 = ToBase64(data);
            string payloadBase64URL = Base64UrlHelper.ToBase64Url(payloadBase64);

            string strkid = ComputeStrKidFromSourceId(payload);


            var protectedHeader = protectedHeader0 == null ?
                new ProtectedHeaderBase
                {
                    alg = "PS512",
                    cty = "JSON",
                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                    kid = null/*"EC-9910000-01"*/,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                } : protectedHeader0;

            string protectedHeaderBase64 = ToBase64(protectedHeader);
            string protectedHeaderBase64URL = Base64UrlHelper.ToBase64Url(protectedHeaderBase64);

            string strSignPayload = $"{protectedHeaderBase64URL}.{payloadBase64URL}";

            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
            string pkcs7Base64 = "";
            if (bUsingBouncyCastle)
            {
                pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(/*payloadBase64*/strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);
                // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼（有別於
                // PKCS#7 原始封包本身使用的標準 Base64，見 Pkcs7Signer 內的說明）。
            }
            else
            {
                pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(/*payloadBase64*/strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);
            }
            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);
            // 3) 建立 Signature 並加入 signatures
            Signature signature = new Signature
            {
                protectedHeader = protectedHeader,
                //protectedHeader = protectedHeader0 == null ?
                //new ProtectedHeaderBase
                //{
                //    alg = "PS512",
                //    cty = "JSON",
                //    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                //    kid = null/*"EC-9910000-01"*/,
                //    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                //    typ = "JOSE+JSON"
                //} : protectedHeader0,
                header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? strkid : protectedHeader0.kid },
                signature = signatureBase64Url
            };
            // signature.protectedHeader.kid = null;
            signatures.Add(signature);
        }
        /// <summary>
        /// 建構時同時用憑證庫中的憑證對 payload 簽章（會呼叫外部 Pkcs7Signer）
        /// 若簽章失敗會拋例外，建議呼叫端以 try/catch 處理。
        /// </summary>
        public SignedDataMultiSignature(T data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3"/*"2.16.840.1.101.3.4.2.1"*/, ProtectedHeader? protectedHeader0 = null,
            bool bUsingBouncyCastle = true)
           : this(data)
        {
            // 1) 先取得 payload 的 base64 表示

            payload = data;
            string payloadBase64 = ToBase64(data);
            string payloadBase64URL = Base64UrlHelper.ToBase64Url(payloadBase64);

            string strkid = ComputeStrKidFromSourceId(payload);


            var protectedHeader = protectedHeader0 == null ?
                new ProtectedHeaderBase
                {
                    alg = "PS512",
                    cty = "JSON",
                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                    kid = null/*"EC-9910000-01"*/,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                } : protectedHeader0;

            string protectedHeaderBase64 = ToBase64(protectedHeader);
            string protectedHeaderBase64URL = Base64UrlHelper.ToBase64Url(protectedHeaderBase64);

            string strSignPayload = $"{protectedHeaderBase64URL}.{payloadBase64URL}";

            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
            //string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(/*payloadBase64*/strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);

            string pkcs7Base64 = "";
            if(bUsingBouncyCastle)
             pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(strSignPayload, pfxBytes, pfxPassword, detached, digestOid);
            else
             pkcs7Base64 = Pkcs7Signer.SignBase64(strSignPayload, pfxBytes, pfxPassword, detached, digestOid);
            // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼（有別於
            // PKCS#7 原始封包本身使用的標準 Base64，見 Pkcs7Signer 內的說明）。
            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            // 3) 建立 Signature 並加入 signatures
            Signature signature = new Signature
            {
                protectedHeader = protectedHeader,
                //protectedHeader = protectedHeader0 == null ?
                //new ProtectedHeaderBase
                //{
                //    alg = "PS512",
                //    cty = "JSON",
                //    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                //    kid = null/*"EC-9910000-01"*/,
                //    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                //    typ = "JOSE+JSON"
                //} : protectedHeader0,
                header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? strkid : protectedHeader0.kid },
                signature = signatureBase64Url
            };
            // signature.protectedHeader.kid = null;
            signatures.Add(signature);
            //payload = data;
            //// 1) 先取得 payload 的 base64 表示
            //string payloadBase64 = ToBase64(data);

            //// 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
            //string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, pfxBytes, pfxPassword, detached, digestOid);
            //// 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
            //string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            //// 3) 建立 Signature 並加入 signatures
            //Signature signature = new Signature
            //{
            //    protectedHeader = protectedHeader0 == null ?
            //    new ProtectedHeaderBase
            //    {
            //        alg = "PS512",
            //        cty = "JSON",
            //        // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
            //        kid = "EC-9910000-01",
            //        timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            //        typ = "JOSE+JSON"
            //    } : protectedHeader0,
            //    header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
            //    signature = signatureBase64Url
            //};
            ////signature.protectedHeader.kid = null;
            //signatures.Add(signature);
        }

        public SignedDataMultiSignature(T data, BankCredential? bankCredential, ProtectedHeader? protectedHeader0 = null,
            bool bUsingBouncyCastle = true)
        //: this(data)
        {
            payload = data;
            // 1) 先取得 payload 的 base64 表示
            string payloadBase64 = ToBase64(data);
            string payloadBase64URL = Base64UrlHelper.ToBase64Url(payloadBase64);

            string strkid = ComputeStrKidFromSourceId(payload);


            var protectedHeader = protectedHeader0 == null ?
            new ProtectedHeaderBase
            {
                alg = "PS512",
                cty = "JSON",
                // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                kid = null/*"EC-9910000-01"*/,
                timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                typ = "JOSE+JSON"
            } : protectedHeader0;
            string protectedHeaderBase64 = ToBase64(protectedHeader);
            string protectedHeaderBase64URL = Base64UrlHelper.ToBase64Url(protectedHeaderBase64);

            string strSignPayload = $"{protectedHeaderBase64URL}.{payloadBase64URL}";
            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
            if (bankCredential?.bankCredentialA == null && bankCredential?.bankCredentialB == null)
            {
                // 之前這裡會靜默把 pkcs7Base64 設為空字串，產生一個看似「已簽章」但其實
                // signature 值為空的 SignedDataMultiSignature，錯誤只會在對方驗章時才會被發現。
                // 改為在本地立即失敗，讓呼叫端能馬上知道憑證設定有誤。
                throw new InvalidOperationException("BankCredential 未設定 bankCredentialA 或 bankCredentialB，無法簽章。");
            }

            string pkcs7Base64 = "";
            if(bUsingBouncyCastle)
            {
                if (bankCredential?.bankCredentialA != null)
                    pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(strSignPayload, bankCredential.bankCredentialA.pfxBytes, bankCredential.bankCredentialA.pfxPassword, bankCredential.bankCredentialA.detached, bankCredential.bankCredentialA.digestOid);
                else if (bankCredential?.bankCredentialB != null)
                    pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(strSignPayload,
                        bankCredential.bankCredentialB.certThumbprint, bankCredential.bankCredentialB.storeName, bankCredential.bankCredentialB.storeLocation, bankCredential.bankCredentialB.detached, bankCredential.bankCredentialB.digestOid);
            }
            else
            {
                if (bankCredential?.bankCredentialA != null)
                    pkcs7Base64 = Pkcs7Signer.SignBase64(strSignPayload, bankCredential.bankCredentialA.pfxBytes, bankCredential.bankCredentialA.pfxPassword, bankCredential.bankCredentialA.detached, bankCredential.bankCredentialA.digestOid);
                else if (bankCredential?.bankCredentialB != null)
                    pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(strSignPayload,
                        bankCredential.bankCredentialB.certThumbprint, bankCredential.bankCredentialB.storeName, bankCredential.bankCredentialB.storeLocation, bankCredential.bankCredentialB.detached, bankCredential.bankCredentialB.digestOid);
            }
           

            // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            // 3) 建立 Signature 並加入 signatures
            Signature signature = new Signature
            {
                protectedHeader = protectedHeader,
                //protectedHeader = protectedHeader0 == null ?
                //new ProtectedHeaderBase
                //{
                //    alg = "PS512",
                //    cty = "JSON",
                //    kid = "EC-9910000-01",
                //    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                //    typ = "JOSE+JSON"
                //} : protectedHeader0,
                header = new KeyName { kid = protectedHeader0 == null ? strkid : protectedHeader0.kid },
                signature = signatureBase64Url
            };
            signatures.Add(signature);
        }
        #endregion CONSTRUCTORS 

        /// <summary>
        /// 嘗試從 payload 的 "sourceID" 屬性值取出前 3 個字元組成測試用 kid（例如 "004-ECKTEST-01"）。
        /// 修正：原本 5 個地方各自重複 txProp.GetValue(payload).ToString().Substring(0, 3) 這段，
        /// 若 sourceID 屬性值為 null 會先在 ToString() 丟 NullReferenceException，若值長度小於
        /// 3 個字元則會在 Substring 丟 ArgumentOutOfRangeException。現在集中在這一個方法裡，
        /// 對兩種情況都容忍並退回 null（呼叫端已把 strkid 設為 null 視為「沒有從 payload 取得
        /// kid」的正常情況）。
        /// </summary>
        private static string ComputeStrKidFromSourceId(T data)
        {
            var txProp = data?.GetType().GetProperty("sourceID");
            if (txProp == null) return null;

            string sourceIdValue = txProp.GetValue(data)?.ToString();
            if (string.IsNullOrEmpty(sourceIdValue)) return null;

            string prefix = sourceIdValue.Length >= 3 ? sourceIdValue.Substring(0, 3) : sourceIdValue;
            return $"{prefix}-ECKTEST-01";
        }


        #region Base64 helper methods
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

        public string ToJsonString(JsonSerializerSettings? settings = null)
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
            return json;
        }

        public string ToBase64<T1>(T1 data, JsonSerializerSettings? settings = null)
            where T1 : class
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(data, Formatting.None, settings);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return Base64UrlHelper.Encode(bytes);
        }


        public T FromBase64<T>(string base64String, JsonSerializerSettings? settings = null)
        where T : class
        {
            if (string.IsNullOrWhiteSpace(base64String))
            {
                throw new ArgumentNullException(nameof(base64String), "Base64 字串不可為空 / Base64 string cannot be null or empty");
            }

            try
            {
                settings ??= new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };

                // 從 Base64URL 解碼（同時容忍舊資料使用的標準 Base64）
                byte[] bytes = Base64UrlHelper.Decode(base64String);

                // 轉換為 JSON 字串
                string json = Encoding.UTF8.GetString(bytes);

                // 反序列化為物件
                var result = JsonConvert.DeserializeObject<T>(json, settings);

                if (result == null)
                {
                    throw new JsonException($"反序列化結果為 null / Deserialization result is null for type {typeof(T).Name}");
                }

                return result;
            }
            catch (FormatException ex)
            {
                throw new FormatException($"Base64 格式錯誤 / Invalid Base64 format: {ex.Message}", ex);
            }
            catch (JsonException ex)
            {
                throw new JsonException($"JSON 反序列化失敗 / JSON deserialization failed for type {typeof(T).Name}: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"從 Base64 還原失敗 / Failed to restore from Base64 for type {typeof(T).Name}: {ex.Message}", ex);
            }
        }
        #endregion Base64 helper methods
        /// <summary>
        /// 在已建立物件後可用此方法加入 payload
        /// </summary>
        public void AddPayload(T data)
        {
            this.payload = data;
        }

        /// <summary>
        /// 在已建立物件後可用此方法以 store 憑證新增簽章（比把簽章邏輯放在建構子更可控）
        /// </summary>
        public void AddSignatureFromStore(string certThumbprint,
            System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My,
            System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser,
            bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null, 
            bool bUsingBouncyCastle = true
            )
        {
            string payloadBase64 = ToBase64(this.payload);
            string payloadBase64URL = Base64UrlHelper.ToBase64Url(payloadBase64);

            string strkid = ComputeStrKidFromSourceId(payload);


            var protectedHeader = protectedHeader0 == null ?
                new ProtectedHeaderBase
                {
                    alg = "PS512",
                    cty = "JSON",
                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                    kid = null/*"EC-9910000-01"*/,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                } : protectedHeader0;

            string protectedHeaderBase64 = ToBase64(protectedHeader);
            string protectedHeaderBase64URL = Base64UrlHelper.ToBase64Url(protectedHeaderBase64);

            string strSignPayload = $"{protectedHeaderBase64URL}.{payloadBase64URL}";
            string pkcs7Base64 = "";
            if (bUsingBouncyCastle)
            {
                pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);

            }
            else
            {
                pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);    
            }
         
            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            Signature signature = new Signature
            {
                protectedHeader = protectedHeader,
                //protectedHeader = protectedHeader0 == null ? new ProtectedHeader
                //{
                //    alg = "PS512",
                //    cty = "JSON",
                //    kid = "EC-9910000-01",
                //    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                //    typ = "JOSE+JSON"
                //} : protectedHeader0,
                header = new KeyName { kid = protectedHeader0 == null ? strkid : protectedHeader0.kid },
                signature = signatureBase64Url
            };
            signatures.Add(signature);
        }

        /// <summary>
        /// 在已建立物件後可用此方法以 store 憑證新增簽章（比把簽章邏輯放在建構子更可控）
        /// </summary>
        public void AddSignatureFromStore(byte[] pfxBytes, string pfxPassword, bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null, 
            bool bUsingBouncyCastle = true
            )
        {

            string payloadBase64 = ToBase64(this.payload);
            string payloadBase64URL = Base64UrlHelper.ToBase64Url(payloadBase64);

            string strkid = ComputeStrKidFromSourceId(payload);


            var protectedHeader = protectedHeader0 == null ?
                new ProtectedHeaderBase
                {
                    alg = "PS512",
                    cty = "JSON",
                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
                    kid = null/*"EC-9910000-01"*/,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                } : protectedHeader0;

            string protectedHeaderBase64 = ToBase64(protectedHeader);
            string protectedHeaderBase64URL = Base64UrlHelper.ToBase64Url(protectedHeaderBase64);

            string strSignPayload = $"{protectedHeaderBase64URL}.{payloadBase64URL}";

            string pkcs7Base64 = "";
            // string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(strSignPayload, certThumbprint, storeName, storeLocation, detached, digestOid);
            if (bUsingBouncyCastle)
            {
                pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(strSignPayload, pfxBytes, pfxPassword, detached, digestOid);
            }
            else
            {
                pkcs7Base64 = Pkcs7Signer.SignBase64(strSignPayload, pfxBytes, pfxPassword, detached, digestOid);
            }

            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            Signature signature = new Signature
            {
                protectedHeader = protectedHeader,
                //protectedHeader = protectedHeader0 == null ? new ProtectedHeader
                //{
                //    alg = "PS512",
                //    cty = "JSON",
                //    kid = "EC-9910000-01",
                //    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                //    typ = "JOSE+JSON"
                //} : protectedHeader0,
                header = new KeyName { kid = protectedHeader0 == null ? strkid : protectedHeader0.kid },
                signature = signatureBase64Url
            };
            signatures.Add(signature);
            //string payloadBase64 = ToBase64(this.payload);
            //string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, pfxBytes, pfxPassword, detached, digestOid);
            //string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

            //Signature signature = new Signature
            //{
            //    protectedHeader = protectedHeader0 == null ? new ProtectedHeader
            //    {
            //        alg = "PS512",
            //        cty = "JSON",
            //        kid = "EC-9910000-01",
            //        timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            //        typ = "JOSE+JSON"
            //    } : protectedHeader0,
            //    header = new KeyName { kid = protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
            //    signature = signatureBase64Url
            //};

            //signatures.Add(signature);
        }

        public SignedDataMultiSignatureDto ToDto()
        {
            string payloadBase64 = ToBase64(this.payload);

            var dto = new SignedDataMultiSignatureDto
            {
                payload = /*payloadBase64*/Base64UrlHelper.ToBase64Url(payloadBase64),
                signatures = new List<SignatureDto>()
            };
            if (signatures != null)
                foreach (var sig in signatures)
                {
                    dto.signatures.Add(sig.ToSignatureDTO());
                }
            return dto;
        }

    }

    #endregion JWS
    #region JWS dto
    /// <summary>
    /// 表示一個資料傳輸對象，它封裝了有效載荷和一組數位簽名，用於
    /// 多重簽名場景。
    /// </summary>
    /// <remarks>This class is typically used to serialize and transfer data that requires validation by
    /// multiple signatures. The payload is encoded in Base64 format during serialization. The signatures collection
    /// contains one or more digital signatures associated with the payload.</remarks>
    /// <typeparam name="T">The type of the payload to be signed. Must be a reference type.</typeparam>
    public class SignedDataMultiSignatureDto<T>
        where T : class
    {
        // 與現有行為分離：DTO 只描述要序列化的資料
        [JsonProperty("payload")]
        [JsonConverter(typeof(Base64JsonConverter))]
        public T payload { get; set; }

        [JsonProperty("signatures")]
        public List<SignatureDto> signatures { get; set; } = new List<SignatureDto>();
    }

    //public class SignedDataMultiSignatureDto
    //{
    //    // 與現有行為分離：DTO 只描述要序列化的資料
    //    [JsonProperty("payload")]
    //    [JsonConverter(typeof(Base64JsonConverter))]
    //    public T payload { get; set; }

    //    [JsonProperty("signatures")]
    //    public List<SignatureDto> signatures { get; set; } = new List<SignatureDto>();
    //}

    public class SignedDataMultiSignatureDto
    {
        // 與現有行為分離：DTO 只描述要序列化的資料
        [JsonProperty("payload")]
        // 修正：跟 signatures（List<SignatureDto>?）一樣，payload 實際上可能是 null／缺漏
        // （例如來源 JSON 沒有這個欄位），原本宣告成非 nullable 的 string 跟專案已開啟的
        // <Nullable>enable</Nullable> 不一致。改成 string? 並在下面三個轉換方法一開始就
        // 明確檢查、丟出有說明的例外，而不是讓 Base64UrlHelper.Decode(null) 靜默回傳空
        // byte[]、再讓 JsonConvert.DeserializeObject 靜默產生一個 payload 是 null 的物件。
        public string? payload { get; set; }

        [JsonProperty("signatures")]
        public List<SignatureDto>? signatures { get; set; } = new List<SignatureDto>();


        public static SignedDataMultiSignatureDto? FromJson(string strJson)
        {
            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };
            // 修正：settings 原本建立了卻沒有實際傳給 DeserializeObject，
            // NullValueHandling.Ignore 從來沒有生效過。
            var v = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(strJson, settings);
            return v;
        }

        /// <summary>
        /// 驗證 signatures 裡每一筆簽章是否都能對上 payload。原本是 private，只能透過
        /// ToGeneric&lt;T&gt;() 間接呼叫；改成 public，讓呼叫端可以單獨檢查「這筆資料的簽章
        /// 有沒有效」，不需要連帶把 payload 轉型成特定的 T。
        /// </summary>
        public bool Verify()
        {
            // 修正：原本對 null/空的 signatures、null 的 signature 項目完全沒有防護——
            // signatures 為 null 會在 foreach 丟 NullReferenceException；sig.signature 為
            // null/空字串會讓 BouncyCastlePkcs7Signer.VerifyBase64 丟 ArgumentNullException。
            // 這兩種例外都沒有被下面呼叫端 ToGeneric<T>() 自己的 try/catch 包住（Verify() 是在
            // try 區塊之前就呼叫的），會直接外洩給呼叫端，跟這個類別其他失敗路徑一律包成
            // InvalidOperationException 的慣例不一致。現在對「沒有任何可驗證的簽章」一律視為
            // 驗證失敗（回傳 false），而不是讓例外往外跑。
            if (signatures == null || signatures.Count == 0) return false;

            foreach (var sig in signatures)
            {
                if (sig == null || string.IsNullOrWhiteSpace(sig.signature)) return false;

                string strSignPayload = $"{sig.protectedHeaderBase64}.{payload}";
                byte[] bytesSignPayload = Encoding.UTF8.GetBytes(strSignPayload);
                bool ret = BouncyCastlePkcs7Signer.VerifyBase64(sig.signature, bytesSignPayload);
                if (ret == false) return false;
            }
            return true;
        }

        public SignedDataMultiSignatureDto<T> ToGenericDto<T>() where T : class
        {
            try
            {
                // 修正：payload 為 null／空字串時，Base64UrlHelper.Decode 會靜默回傳空 byte[]，
                // 接著 JsonConvert.DeserializeObject 又會靜默產生一個 payload 是 null 的物件，
                // 整個轉換「成功」但結果是無意義的。改成在這裡立即、明確地失敗。
                if (string.IsNullOrEmpty(payload))
                {
                    throw new InvalidOperationException("payload 為 null 或空字串，無法反序列化。");
                }

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };
                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

                var dto = new SignedDataMultiSignatureDto<T>
                {
                    payload = Payload1,
                    signatures = new List<SignatureDto>()
                };

                // 修正：signatures 可能是 null（見 Verify() 同樣的問題），加上防護避免 NullReferenceException。
                if (signatures != null)
                    foreach (var sig in signatures)
                    {
                        dto.signatures.Add(sig);
                    }
                return dto;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignatureDto<{typeof(T).Name}>: {ex.Message}", ex);
            }
        }

        public SignedDataMultiSignature<T> ToGenericDtoEx<T>() where T : class
        {
            try
            {
                // 修正：payload 為 null／空字串時，Base64UrlHelper.Decode 會靜默回傳空 byte[]，
                // 接著 JsonConvert.DeserializeObject 又會靜默產生一個 payload 是 null 的物件，
                // 整個轉換「成功」但結果是無意義的。改成在這裡立即、明確地失敗。
                if (string.IsNullOrEmpty(payload))
                {
                    throw new InvalidOperationException("payload 為 null 或空字串，無法反序列化。");
                }

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };
                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

                var sdm = new SignedDataMultiSignature<T>
                {
                    payload = Payload1,
                    signatures = new List<Signature>()
                };

                // 修正：signatures 可能是 null（見 Verify() 同樣的問題），加上防護避免 NullReferenceException。
                if (signatures != null)
                    foreach (var sig in signatures)
                    {
                        sdm.signatures.Add(sig.ToSignature());
                    }
                return sdm;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignature<{typeof(T).Name}>: {ex.Message}", ex);
            }
        }

        public SignedDataMultiSignature<T> ToGeneric<T>() where T : class
        {
            if (!Verify())
            {
                throw new InvalidOperationException("Signature verification failed. The signatures do not match the payload.");
            }


            try
            {
                // 修正：payload 為 null／空字串時，Base64UrlHelper.Decode 會靜默回傳空 byte[]，
                // 接著 JsonConvert.DeserializeObject 又會靜默產生一個 payload 是 null 的物件，
                // 整個轉換「成功」但結果是無意義的。改成在這裡立即、明確地失敗。
                if (string.IsNullOrEmpty(payload))
                {
                    throw new InvalidOperationException("payload 為 null 或空字串，無法反序列化。");
                }

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };
                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

                var dto = new SignedDataMultiSignature<T>
                {
                    payload = Payload1,
                    signatures = new List<Signature>()
                };
                foreach (var sig in signatures)
                {
                    dto.signatures.Add(sig.ToSignature());
                }
                return dto;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignature<{typeof(T).Name}>: {ex.Message}", ex);
            }
        }

        public string ToBase64(JsonSerializerSettings? settings = null)  // base64url
        {
            settings ??= new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return Base64UrlHelper.Encode(bytes);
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
    #endregion JWS dto


    /// <summary>
    /// 表示包含用於加密或識別的金鑰標識符 (kid) 的資料傳輸對象
    /// 目的。
    /// </summary>
    //public class KeyNameDto
    //{
    //    // 若要在 JSON 中隱藏 kid，改用 [JsonIgnore]；此處保留為可序列化
    //    public string kid { get; set; } = "EC-9910000-01";
    //}



    public class IgnoreProtectedHeaderConverterResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization memberSerialization)
        {
            var prop = base.CreateProperty(member, memberSerialization);
            if (prop.PropertyName == "protected")
            {
                prop.Converter = null; // 關閉屬性上的 JsonConverter
            }
            return prop;
        }
    }

    public class IgnorePayloadConverterResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization memberSerialization)
        {
            var prop = base.CreateProperty(member, memberSerialization);
            if (prop.PropertyName == "payload")
            {
                prop.Converter = null; // 關閉屬性上的 JsonConverter
            }
            return prop;
        }
    }
    public class AddSignature
    {
        public SignedDataMultiSignatureDto? signedDataMultiSignature { get; set; }
        public SignatureDto? signature { get; set; }
        //public SignedDataMultiSignature<T>? signedDataMultiSignature { get; set; }
        //public string strSDM { get; set; } = "";
        //public string strSig { get; set; } = "";
        //public NIECheckCommon.Models.Signature signature { get; set; }
    }
}




//namespace NIECheckCommon.Models
//{
//    // 簡單 payload 範例型別
//    public class MyPayload
//    {
//        public string Name { get; set; }
//        public int Value { get; set; }
//    }

//    public static class SignedDataMultiSignatureDtoExample
//    {
//        public static void RunExample()
//        {
//            // 建立 DTO 實例
//            var dto = new SignedDataMultiSignatureDto<MyPayload>
//            {
//                payload = new MyPayload { Name = "Alice", Value = 42 },
//                signatures = new List<SignatureDto>
//                {
//                    new SignatureDto
//                    {
//                        // protectedHeader 會在序列化時被 Base64JsonConverter 轉成 base64 字串
//                        protectedHeader = new ProtectedHeader { typ = "JOSE+JSON", cty = "JSON", alg = "PS512", kid = "EC-9910000-01" , timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds()},
//                        header = new KeyNameDto { kid = "EC-9910000-01" },
//                        signature = "BASE64_PKC7_PLACEHOLDER"
//                    }
//                }
//            };

//            // 序列化（payload 會變成 base64）
//            string json = JsonConvert.SerializeObject(dto, Formatting.Indented);
//            Console.WriteLine("Serialized JSON:");
//            Console.WriteLine(json);

//            // 反序列化（因 Base64JsonConverter 未實作 ReadJson，改用手動解析）
//            var dto2 = DeserializeSignedDataMultiSignature<MyPayload>(json);

//            Console.WriteLine();
//            Console.WriteLine("Deserialized payload:");
//            Console.WriteLine($"Name={dto2.payload.Name}, Value={dto2.payload.Value}");
//            Console.WriteLine("Deserialized signatures count: " + dto2.signatures.Count);
//            Console.WriteLine("First signature header.kid: " + dto2.signatures[0].header.kid);
//            Console.WriteLine("First signature protectedHeader.alg: " + dto2.signatures[0].protectedHeader.alg);
//        }

//        // 手動反序列化 helper：解析 top-level payload 的 base64，解析 signatures 的 protected header base64
//        public static SignedDataMultiSignatureDto<T> DeserializeSignedDataMultiSignature<T>(string json) where T : class
//        {
//            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentNullException(nameof(json));

//            var j = JObject.Parse(json);

//            // payload: base64 -> json -> T
//            var payloadBase64 = (string?)j["payload"];
//            if (payloadBase64 == null) throw new JsonException("payload missing");

//            var payloadBytes = Convert.FromBase64String(payloadBase64);
//            var payloadJson = Encoding.UTF8.GetString(payloadBytes);
//            var payloadObj = JsonConvert.DeserializeObject<T>(payloadJson)
//                             ?? throw new JsonException("failed to deserialize payload");

//            // signatures: 每個 signature object 裡的 "protected" 欄位是 base64（Base64JsonConverter 寫出來的）
//            var result = new SignedDataMultiSignatureDto<T>
//            {
//                payload = payloadObj,
//                signatures = new List<SignatureDto>()
//            };

//            var sigArray = j["signatures"] as JArray;
//            if (sigArray != null)
//            {
//                foreach (var s in sigArray)
//                {
//                    var protectedBase64 = (string?)s["protected"];
//                    ProtectedHeader? protectedHeader = null;
//                    if (!string.IsNullOrEmpty(protectedBase64))
//                    {
//                        // protectedBase64 is base64 of JSON (the Base64JsonConverter did: Convert.ToBase64String(Encoding.UTF8.GetBytes(jsonOfProtectedHeader)))
//                        var phBytes = Convert.FromBase64String(protectedBase64);
//                        var phJson = Encoding.UTF8.GetString(phBytes);
//                        protectedHeader = JsonConvert.DeserializeObject<ProtectedHeader>(phJson);
//                    }

//                    // header is normal JSON object (no special converter)
//                    var headerToken = s["header"];
//                    var headerObj = headerToken != null ? headerToken.ToObject<KeyNameDto>() : new KeyNameDto();

//                    var signature = (string?)s["signature"] ?? string.Empty;

//                    result.signatures.Add(new SignatureDto
//                    {
//                        protectedHeader = protectedHeader ?? new ProtectedHeader(),
//                        header = headerObj ?? new KeyNameDto(),
//                        signature = signature
//                    });
//                }
//            }

//            return result;
//        }
//    }



//}
//RunExample()
//{
//    "payload": "eyJOYW1lIjoiQWxpY2UiLCJWYWx1ZSI6NDJ9",
//  "signatures": [
//    {
//        "protected": "<BASE64_OF_PROTECTED_HEADER_WITH_timeStamp_XXXXXXX>",
//      "header": {
//            "kid": "EC-9910000-01"
//      },
//      "signature": "BASE64_PKC7_PLACEHOLDER"
//    }
//  ]
//}




//using Newtonsoft.Json;
//using Newtonsoft.Json.Linq;
//using Newtonsoft.Json.Serialization;
//using NIECheckCommon.Common;
//using System.Collections.Generic;
//using System.Text;

//namespace NIECheckCommon.Models.ECheckModelsG
//{
//    public class KeyName
//    {
//        public string kid { get; set; } = "EC-9910000-01";
//    }
//    public class Signature
//    {
//        [JsonProperty("protected")]
//        //[JsonConverter(typeof(Base64JsonConverter))]
//        public ProtectedHeaderBase protectedHeader { get; set; }
//        [JsonProperty("header")]
//        public KeyName header { get; set; }
//        public string signature { get; set; }

//        public SignatureDto ToSignatureDTO()
//        {
//            // protectedHeader 會在序列化時被 Base64JsonConverter 轉成 base64 字串
//            var phJson = JsonConvert.SerializeObject(protectedHeader);
//            var phBytes = Encoding.UTF8.GetBytes(phJson);
//            // Spec (肆-四 JWS 訊息簽章) requires BASE64URL encoding for "protected".
//            var protectedHeaderBase64 = Base64UrlHelper.Encode(phBytes);
//            // header is normal JSON object (no special converter)
//            //var headerDto = JsonConvert.DeserializeObject<KeyNameDto>(JsonConvert.SerializeObject(header));
//            return new SignatureDto
//            {
//                protectedHeaderBase64 = protectedHeaderBase64,
//                header = header,
//                signature = signature
//            };
//        }
//    }

//    /// <summary>
//    /// 表示數位簽名，包括受保護和未受保護的標頭以及簽名值，用於
//    /// 加密訊息格式，例如 JSON Web Signature (JWS)。    
//    /// </summary>
//    /// <remarks>This data transfer object is typically used to serialize or deserialize signature information
//    /// when working with cryptographic protocols that require detached or embedded signatures. The structure aligns
//    /// with common standards for representing digital signatures in JSON-based formats.</remarks>
//    public class SignatureDto
//    {
//        [JsonProperty("protected")]
//        //[JsonConverter(typeof(Base64JsonConverter))]
//        //public ProtectedHeader protectedHeader { get; set; }
//        public string protectedHeaderBase64 { get; set; } = "";
//        [JsonProperty("header")]
//        public KeyName header { get; set; }

//        [JsonProperty("signature")]
//        public string signature { get; set; }

//        public Signature ToSignature()
//        {
//            ProtectedHeaderBase? protectedHeader = null;
//            if (!string.IsNullOrEmpty(protectedHeaderBase64))
//            {
//                // protectedBase64 is Base64URL of JSON (spec 肆-四 JWS 訊息簽章). Tolerant of legacy
//                // standard Base64 too, since older senders may not yet be spec-compliant.
//                var phBytes = Base64UrlHelper.Decode(protectedHeaderBase64);
//                var phJson = Encoding.UTF8.GetString(phBytes);
//                protectedHeader = JsonConvert.DeserializeObject<ProtectedHeaderBase>(phJson);
//            }
//            // header is normal JSON object (no special converter)
//            var headerObj = header != null ? JsonConvert.DeserializeObject<KeyName>(JsonConvert.SerializeObject(header)) : new KeyName();
//            return new Signature
//            {
//                protectedHeader = protectedHeader ?? new ProtectedHeaderBase(),
//                header = headerObj ?? new KeyName(),
//                signature = signature
//            };
//        }
//    }

//    //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
//    /// <summary>
//    /// JWS user signed data with multi signatures
//    /// </summary>
//    /// <typeparam name="T">payload type</typeparam>
//    public class SignedDataMultiSignature<T>
//    where T : class
//    {

//        [JsonProperty("payload")]
//        //[JsonConverter(typeof(Base64JsonConverter))]
//        public T payload { get; set; }

//        // 修正：移除多餘空白，確保序列化的屬性名稱正確
//        [JsonProperty("signatures")]
//        public List<Signature> signatures { get; set; } = new List<Signature>();

//        public SignedDataMultiSignature()
//        {
//            // 預設建構子，允許序列化 / 逐步建構
//        }

//        public SignedDataMultiSignature(T data) : this()
//        {
//            payload = data;
//        }

//        /// <summary>
//        /// 建構時同時用憑證庫中的憑證對 payload 簽章（會呼叫外部 Pkcs7Signer）
//        /// 若簽章失敗會拋例外，建議呼叫端以 try/catch 處理。
//        /// </summary>
//        public SignedDataMultiSignature(T data, string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName,
//            System.Security.Cryptography.X509Certificates.StoreLocation storeLocation, bool detached = true, 
//            string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
//            : this(data)
//        {
//            // 1) 先取得 payload 的 base64 表示

//            payload = data;
//            string payloadBase64 = ToBase64(data);

//            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
//            string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(payloadBase64, certThumbprint, storeName, storeLocation, detached, digestOid);
//            // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼（有別於
//            // PKCS#7 原始封包本身使用的標準 Base64，見 Pkcs7Signer 內的說明）。
//            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

//            // 3) 建立 Signature 並加入 signatures
//            Signature signature = new Signature
//            {
//                protectedHeader = protectedHeader0 == null ?
//                new ProtectedHeaderBase
//                {
//                    alg = "PS512",
//                    cty = "JSON",
//                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
//                    kid = "EC-9910000-01",
//                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
//                    typ = "JOSE+JSON"
//                } : protectedHeader0,
//                header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
//                signature = signatureBase64Url
//            };
//            // signature.protectedHeader.kid = null;
//            signatures.Add(signature);
//        }
//        /// <summary>
//        /// 建構時同時用憑證庫中的憑證對 payload 簽章（會呼叫外部 Pkcs7Signer）
//        /// 若簽章失敗會拋例外，建議呼叫端以 try/catch 處理。
//        /// </summary>
//        public SignedDataMultiSignature(T data, byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3"/*"2.16.840.1.101.3.4.2.1"*/, ProtectedHeader? protectedHeader0 = null)
//           : this(data)
//        {

//            payload = data;
//            // 1) 先取得 payload 的 base64 表示
//            string payloadBase64 = ToBase64(data);

//            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
//            string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, pfxBytes, pfxPassword, detached, digestOid);
//            // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
//            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

//            // 3) 建立 Signature 並加入 signatures
//            Signature signature = new Signature
//            {
//                protectedHeader = protectedHeader0 == null ?
//                new ProtectedHeaderBase
//                {
//                    alg = "PS512",
//                    cty = "JSON",
//                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
//                    kid = "EC-9910000-01",
//                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
//                    typ = "JOSE+JSON"
//                } : protectedHeader0,
//                header = new KeyName { kid = /*"EC-9910000-01"*/protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
//                signature = signatureBase64Url
//            };
//            //signature.protectedHeader.kid = null;
//            signatures.Add(signature);
//        }

//        public SignedDataMultiSignature(T data, BankCredential? bankCredential, ProtectedHeader? protectedHeader0 = null)
//        //: this(data)
//        {

//            payload = data;
//            // 1) 先取得 payload 的 base64 表示
//            string payloadBase64 = ToBase64(data);

//            // 2) 使用憑證庫中的憑證簽章（底層可能會彈出 PIN 對話框，視 token driver 而定）
//            string pkcs7Base64;
//            if (bankCredential?.bankCredentialA != null)
//                pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, bankCredential.bankCredentialA.pfxBytes, bankCredential.bankCredentialA.pfxPassword, bankCredential.bankCredentialA.detached, bankCredential.bankCredentialA.digestOid);
//            else if (bankCredential?.bankCredentialB != null)
//                pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(payloadBase64,
//                    bankCredential.bankCredentialB.certThumbprint, bankCredential.bankCredentialB.storeName, bankCredential.bankCredentialB.storeLocation, bankCredential.bankCredentialB.detached, bankCredential.bankCredentialB.digestOid);
//            else
//                // 之前這裡會靜默把 pkcs7Base64 設為 null，產生一個看似「已簽章」但其實
//                // signature 值為 null 的 SignedDataMultiSignature，錯誤只會在對方驗章時才會被發現。
//                // 改為在本地立即失敗，讓呼叫端能馬上知道憑證設定有誤。
//                throw new InvalidOperationException("BankCredential 未設定 bankCredentialA 或 bankCredentialB，無法簽章。");

//            // 規格 肆-四「JWS 訊息簽章」要求 signature 值須採用 BASE64URL 編碼。
//            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

//            // 3) 建立 Signature 並加入 signatures
//            Signature signature = new Signature
//            {
//                protectedHeader = protectedHeader0 == null ?
//                new ProtectedHeaderBase
//                {
//                    alg = "PS512",
//                    cty = "JSON",
//                    // 規格 肆-四「JWS 訊息簽章」範例的 protected header 本身即含 kid，此處補上。
//                    kid = "EC-9910000-01",
//                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
//                    typ = "JOSE+JSON"
//                } : protectedHeader0,
//                header = new KeyName { kid = protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
//                signature = signatureBase64Url
//            };
//            signatures.Add(signature);
//        }



//        #region Base64 helper methods
//        public string ToBase64(JsonSerializerSettings? settings = null)
//        {
//            settings ??= new JsonSerializerSettings
//            {
//                NullValueHandling = NullValueHandling.Ignore
//            };
//            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
//            byte[] bytes = Encoding.UTF8.GetBytes(json);
//            // Spec (肆-四 JWS 訊息簽章) requires BASE64URL encoding for "payload".
//            return Base64UrlHelper.Encode(bytes);
//        }

//        public string ToJsonString(JsonSerializerSettings? settings = null)
//        {
//            settings ??= new JsonSerializerSettings
//            {
//                NullValueHandling = NullValueHandling.Ignore
//            };

//            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
//            return json;
//        }

//        public string ToBase64<T1>(T1 data, JsonSerializerSettings? settings = null)
//            where T1 : class
//        {
//            settings ??= new JsonSerializerSettings
//            {
//                NullValueHandling = NullValueHandling.Ignore
//            };

//            string json = JsonConvert.SerializeObject(data, Formatting.None, settings);
//            byte[] bytes = Encoding.UTF8.GetBytes(json);
//            return Base64UrlHelper.Encode(bytes);
//        }


//        public T FromBase64<T>(string base64String, JsonSerializerSettings? settings = null)
//        where T : class
//        {
//            if (string.IsNullOrWhiteSpace(base64String))
//            {
//                throw new ArgumentNullException(nameof(base64String), "Base64 字串不可為空 / Base64 string cannot be null or empty");
//            }

//            try
//            {
//                settings ??= new JsonSerializerSettings
//                {
//                    NullValueHandling = NullValueHandling.Ignore
//                };

//                // 從 Base64URL 解碼（同時容忍舊資料使用的標準 Base64）
//                byte[] bytes = Base64UrlHelper.Decode(base64String);

//                // 轉換為 JSON 字串
//                string json = Encoding.UTF8.GetString(bytes);

//                // 反序列化為物件
//                var result = JsonConvert.DeserializeObject<T>(json, settings);

//                if (result == null)
//                {
//                    throw new JsonException($"反序列化結果為 null / Deserialization result is null for type {typeof(T).Name}");
//                }

//                return result;
//            }
//            catch (FormatException ex)
//            {
//                throw new FormatException($"Base64 格式錯誤 / Invalid Base64 format: {ex.Message}", ex);
//            }
//            catch (JsonException ex)
//            {
//                throw new JsonException($"JSON 反序列化失敗 / JSON deserialization failed for type {typeof(T).Name}: {ex.Message}", ex);
//            }
//            catch (Exception ex)
//            {
//                throw new InvalidOperationException($"從 Base64 還原失敗 / Failed to restore from Base64 for type {typeof(T).Name}: {ex.Message}", ex);
//            }
//        }
//        #endregion Base64 helper methods
//        /// <summary>
//        /// 在已建立物件後可用此方法加入 payload
//        /// </summary>
//        public void AddPayload(T data)
//        {
//            this.payload = data;
//        }

//        /// <summary>
//        /// 在已建立物件後可用此方法以 store 憑證新增簽章（比把簽章邏輯放在建構子更可控）
//        /// </summary>
//        public void AddSignatureFromStore(string certThumbprint, System.Security.Cryptography.X509Certificates.StoreName storeName = System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation storeLocation = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
//        {
//            string payloadBase64 = ToBase64(this.payload);
//            string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(payloadBase64, certThumbprint, storeName, storeLocation, detached, digestOid);
//            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

//            Signature signature = new Signature
//            {
//                protectedHeader = protectedHeader0 == null ? new ProtectedHeader
//                {
//                    alg = "PS512",
//                    cty = "JSON",
//                    kid = "EC-9910000-01",
//                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
//                    typ = "JOSE+JSON"
//                } : protectedHeader0,
//                header = new KeyName { kid = protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
//                signature = signatureBase64Url
//            };
//            signatures.Add(signature);
//        }

//        /// <summary>
//        /// 在已建立物件後可用此方法以 store 憑證新增簽章（比把簽章邏輯放在建構子更可控）
//        /// </summary>
//        public void AddSignatureFromStore(byte[] pfxBytes, string pfxPassword, bool detached = true, string digestOid = "2.16.840.1.101.3.4.2.3", ProtectedHeader? protectedHeader0 = null)
//        {
//            string payloadBase64 = ToBase64(this.payload);
//            string pkcs7Base64 = BouncyCastlePkcs7Signer.SignBase64(payloadBase64, pfxBytes, pfxPassword, detached, digestOid);
//            string signatureBase64Url = Base64UrlHelper.ToBase64Url(pkcs7Base64);

//            Signature signature = new Signature
//            {
//                protectedHeader = protectedHeader0 == null ? new ProtectedHeader
//                {
//                    alg = "PS512",
//                    cty = "JSON",
//                    kid = "EC-9910000-01",
//                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
//                    typ = "JOSE+JSON"
//                } : protectedHeader0,
//                header = new KeyName { kid = protectedHeader0 == null ? "EC-9910000-01" : protectedHeader0.kid },
//                signature = signatureBase64Url
//            };

//            signatures.Add(signature);
//        }

//        public SignedDataMultiSignatureDto ToDto()
//        {
//            string payloadBase64 = ToBase64(this.payload);

//            var dto = new SignedDataMultiSignatureDto
//            {
//                payload = payloadBase64,
//                signatures = new List<SignatureDto>()
//            };
//            if (signatures != null)
//            foreach (var sig in signatures)
//            {
//                dto.signatures.Add(sig.ToSignatureDTO());
//            }
//            return dto;
//        }

//    }
//    /// <summary>
//    /// 表示一個資料傳輸對象，它封裝了有效載荷和一組數位簽名，用於
//    /// 多重簽名場景。
//    /// </summary>
//    /// <remarks>This class is typically used to serialize and transfer data that requires validation by
//    /// multiple signatures. The payload is encoded in Base64 format during serialization. The signatures collection
//    /// contains one or more digital signatures associated with the payload.</remarks>
//    /// <typeparam name="T">The type of the payload to be signed. Must be a reference type.</typeparam>
//    public class SignedDataMultiSignatureDto<T>
//        where T : class
//    {
//        // 與現有行為分離：DTO 只描述要序列化的資料
//        [JsonProperty("payload")]
//        [JsonConverter(typeof(Base64JsonConverter))]
//        public T payload { get; set; }

//        [JsonProperty("signatures")]
//        public List<SignatureDto> signatures { get; set; } = new List<SignatureDto>();
//    }

//    //public class SignedDataMultiSignatureDto
//    //{
//    //    // 與現有行為分離：DTO 只描述要序列化的資料
//    //    [JsonProperty("payload")]
//    //    [JsonConverter(typeof(Base64JsonConverter))]
//    //    public T payload { get; set; }

//    //    [JsonProperty("signatures")]
//    //    public List<SignatureDto> signatures { get; set; } = new List<SignatureDto>();
//    //}

//    public class SignedDataMultiSignatureDto
//    {
//        // 與現有行為分離：DTO 只描述要序列化的資料
//        [JsonProperty("payload")]
//        public string payload { get; set; }

//        [JsonProperty("signatures")]
//        public List<SignatureDto>? signatures { get; set; } = new List<SignatureDto>();


//        public SignedDataMultiSignatureDto<T> ToGenericDto<T>() where T : class
//        {
//            try
//            {
//                var settings = new JsonSerializerSettings
//                {
//                    NullValueHandling = NullValueHandling.Ignore
//                };
//                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
//                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

//                var dto = new SignedDataMultiSignatureDto<T>
//                {
//                    payload = Payload1,
//                    signatures = new List<SignatureDto>()
//                };

//                foreach (var sig in signatures)
//                {
//                    dto.signatures.Add(sig);
//                }
//                return dto;
//            }
//            catch (Exception ex)
//            {
//                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignatureDto<{typeof(T).Name}>: {ex.Message}", ex);
//            }
//        }

//        public SignedDataMultiSignature<T> ToGenericDtoEx<T>() where T : class
//        {
//            try
//            {
//                var settings = new JsonSerializerSettings
//                {
//                    NullValueHandling = NullValueHandling.Ignore
//                };
//                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
//                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

//                var sdm = new SignedDataMultiSignature<T>
//                {
//                    payload = Payload1,
//                    signatures = new List<Signature>()
//                };

//                foreach (var sig in signatures)
//                {
//                    sdm.signatures.Add(sig.ToSignature());
//                }
//                return sdm;
//            }
//            catch (Exception ex)
//            {
//                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignature<{typeof(T).Name}>: {ex.Message}", ex);
//            }
//        }

//        public SignedDataMultiSignature<T> ToGeneric<T>() where T : class
//        {
//            try
//            {
//                var settings = new JsonSerializerSettings
//                {
//                    NullValueHandling = NullValueHandling.Ignore
//                };
//                byte[] payloadBytes = Base64UrlHelper.Decode(payload);
//                T Payload1 = JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(payloadBytes), settings);

//                var dto = new SignedDataMultiSignature<T>
//                {
//                    payload = Payload1,
//                    signatures = new List<Signature>()
//                };
//                foreach (var sig in signatures)
//                {
//                    dto.signatures.Add(sig.ToSignature());
//                }
//                return dto;
//            } catch (Exception ex)
//            {
//                throw new InvalidOperationException($"Failed to convert SignedDataMultiSignatureDto to SignedDataMultiSignature<{typeof(T).Name}>: {ex.Message}", ex);
//            }
//        }

//        public string ToBase64(JsonSerializerSettings? settings = null)
//        {
//            settings ??= new JsonSerializerSettings
//            {
//                NullValueHandling = NullValueHandling.Ignore
//            };

//            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
//            byte[] bytes = Encoding.UTF8.GetBytes(json);
//            return Base64UrlHelper.Encode(bytes);
//        }

//        public string ToJsonString(JsonSerializerSettings? settings = null)
//        {
//            settings ??= new JsonSerializerSettings
//            {
//                NullValueHandling = NullValueHandling.Ignore
//            };

//            string json = JsonConvert.SerializeObject(this, Formatting.None, settings);
//            return json;
//        }
//    }



//    /// <summary>
//    /// 表示包含用於加密或識別的金鑰標識符 (kid) 的資料傳輸對象
//    /// 目的。
//    /// </summary>
//    //public class KeyNameDto
//    //{
//    //    // 若要在 JSON 中隱藏 kid，改用 [JsonIgnore]；此處保留為可序列化
//    //    public string kid { get; set; } = "EC-9910000-01";
//    //}



//    public class IgnoreProtectedHeaderConverterResolver : DefaultContractResolver
//    {
//        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization memberSerialization)
//        {
//            var prop = base.CreateProperty(member, memberSerialization);
//            if (prop.PropertyName == "protected")
//            {
//                prop.Converter = null; // 關閉屬性上的 JsonConverter
//            }
//            return prop;
//        }
//    }

//    public class IgnorePayloadConverterResolver : DefaultContractResolver
//    {
//        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization memberSerialization)
//        {
//            var prop = base.CreateProperty(member, memberSerialization);
//            if (prop.PropertyName == "payload")
//            {
//                prop.Converter = null; // 關閉屬性上的 JsonConverter
//            }
//            return prop;
//        }
//    }
//    public class AddSignature 
//    {
//        public SignedDataMultiSignatureDto? signedDataMultiSignature { get; set; }
//        public SignatureDto? signature { get; set; }
//        //public SignedDataMultiSignature<T>? signedDataMultiSignature { get; set; }
//        //public string strSDM { get; set; } = "";
//        //public string strSig { get; set; } = "";
//        //public NIECheckCommon.Models.Signature signature { get; set; }
//    }
//}




////namespace NIECheckCommon.Models
////{
////    // 簡單 payload 範例型別
////    public class MyPayload
////    {
////        public string Name { get; set; }
////        public int Value { get; set; }
////    }

////    public static class SignedDataMultiSignatureDtoExample
////    {
////        public static void RunExample()
////        {
////            // 建立 DTO 實例
////            var dto = new SignedDataMultiSignatureDto<MyPayload>
////            {
////                payload = new MyPayload { Name = "Alice", Value = 42 },
////                signatures = new List<SignatureDto>
////                {
////                    new SignatureDto
////                    {
////                        // protectedHeader 會在序列化時被 Base64JsonConverter 轉成 base64 字串
////                        protectedHeader = new ProtectedHeader { typ = "JOSE+JSON", cty = "JSON", alg = "PS512", kid = "EC-9910000-01" , timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds()},
////                        header = new KeyNameDto { kid = "EC-9910000-01" },
////                        signature = "BASE64_PKC7_PLACEHOLDER"
////                    }
////                }
////            };

////            // 序列化（payload 會變成 base64）
////            string json = JsonConvert.SerializeObject(dto, Formatting.Indented);
////            Console.WriteLine("Serialized JSON:");
////            Console.WriteLine(json);

////            // 反序列化（因 Base64JsonConverter 未實作 ReadJson，改用手動解析）
////            var dto2 = DeserializeSignedDataMultiSignature<MyPayload>(json);

////            Console.WriteLine();
////            Console.WriteLine("Deserialized payload:");
////            Console.WriteLine($"Name={dto2.payload.Name}, Value={dto2.payload.Value}");
////            Console.WriteLine("Deserialized signatures count: " + dto2.signatures.Count);
////            Console.WriteLine("First signature header.kid: " + dto2.signatures[0].header.kid);
////            Console.WriteLine("First signature protectedHeader.alg: " + dto2.signatures[0].protectedHeader.alg);
////        }

////        // 手動反序列化 helper：解析 top-level payload 的 base64，解析 signatures 的 protected header base64
////        public static SignedDataMultiSignatureDto<T> DeserializeSignedDataMultiSignature<T>(string json) where T : class
////        {
////            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentNullException(nameof(json));

////            var j = JObject.Parse(json);

////            // payload: base64 -> json -> T
////            var payloadBase64 = (string?)j["payload"];
////            if (payloadBase64 == null) throw new JsonException("payload missing");

////            var payloadBytes = Convert.FromBase64String(payloadBase64);
////            var payloadJson = Encoding.UTF8.GetString(payloadBytes);
////            var payloadObj = JsonConvert.DeserializeObject<T>(payloadJson)
////                             ?? throw new JsonException("failed to deserialize payload");

////            // signatures: 每個 signature object 裡的 "protected" 欄位是 base64（Base64JsonConverter 寫出來的）
////            var result = new SignedDataMultiSignatureDto<T>
////            {
////                payload = payloadObj,
////                signatures = new List<SignatureDto>()
////            };

////            var sigArray = j["signatures"] as JArray;
////            if (sigArray != null)
////            {
////                foreach (var s in sigArray)
////                {
////                    var protectedBase64 = (string?)s["protected"];
////                    ProtectedHeader? protectedHeader = null;
////                    if (!string.IsNullOrEmpty(protectedBase64))
////                    {
////                        // protectedBase64 is base64 of JSON (the Base64JsonConverter did: Convert.ToBase64String(Encoding.UTF8.GetBytes(jsonOfProtectedHeader)))
////                        var phBytes = Convert.FromBase64String(protectedBase64);
////                        var phJson = Encoding.UTF8.GetString(phBytes);
////                        protectedHeader = JsonConvert.DeserializeObject<ProtectedHeader>(phJson);
////                    }

////                    // header is normal JSON object (no special converter)
////                    var headerToken = s["header"];
////                    var headerObj = headerToken != null ? headerToken.ToObject<KeyNameDto>() : new KeyNameDto();

////                    var signature = (string?)s["signature"] ?? string.Empty;

////                    result.signatures.Add(new SignatureDto
////                    {
////                        protectedHeader = protectedHeader ?? new ProtectedHeader(),
////                        header = headerObj ?? new KeyNameDto(),
////                        signature = signature
////                    });
////                }
////            }

////            return result;
////        }
////    }



////}
////RunExample()
////{
////    "payload": "eyJOYW1lIjoiQWxpY2UiLCJWYWx1ZSI6NDJ9",
////  "signatures": [
////    {
////        "protected": "<BASE64_OF_PROTECTED_HEADER_WITH_timeStamp_XXXXXXX>",
////      "header": {
////            "kid": "EC-9910000-01"
////      },
////      "signature": "BASE64_PKC7_PLACEHOLDER"
////    }
////  ]
////}