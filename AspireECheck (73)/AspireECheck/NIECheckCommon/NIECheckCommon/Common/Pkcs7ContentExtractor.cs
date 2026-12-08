using Newtonsoft.Json;
using Org.BouncyCastle.Cms;
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 從 PKCS#7 (CMS SignedData) 封包中還原內嵌的原始 Payload 內容與簽章值。
    /// 對應規格 參-三「PKCS#7 訊息簽章」：userSignedSignature／endorserSignedSignature 欄位
    /// 為「PKCS#7 簽章封包的 Base64 編碼」，且封包內含簽章原始資料（即採用 enveloping/attached
    /// 簽章，而非 detached 簽章），因此可直接從封包本身還原出簽章當時的 Payload JSON 內容。
    /// </summary>
    public static class Pkcs7ContentExtractor
    {
        public class ExtractedContent
        {
            /// <summary>PKCS#7 封包內嵌的原始（簽章當時）內容位元組；若為 detached 簽章則為 null。</summary>
            public byte[]? Content { get; set; }

            /// <summary>Content 以 UTF-8 解碼後的 JSON 字串；若為 detached 簽章則為 null。</summary>
            public string? ContentJson { get; set; }

            /// <summary>簽署者的簽章值（SignerInfo 內的原始簽章位元組，非整個 PKCS#7 封包）。</summary>
            public byte[]? SignatureValue { get; set; }

            /// <summary>簽章值的 Base64 編碼，對應規格中 userSigndValue／exUserSigndValue 等欄位。</summary>
            public string? SignatureValueBase64 { get; set; }
        }

        /// <summary>
        /// 解析 PKCS#7 Base64（或 Base64URL）字串，還原內嵌內容與簽章值。
        /// </summary>
        /// <exception cref="ArgumentNullException">pkcs7Base64 為空。</exception>
        /// <exception cref="InvalidOperationException">PKCS#7 封包解析失敗。</exception>
        public static ExtractedContent Extract(string pkcs7Base64)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64))
                throw new ArgumentNullException(nameof(pkcs7Base64));

            byte[] pkcs7Bytes;
            try
            {
                // 容忍標準 Base64 與 Base64URL 兩種輸入（規格要求本欄位使用標準 Base64，
                // 但保留容錯以避免上游誤用造成解析失敗）。
                pkcs7Bytes = Base64UrlHelper.Decode(pkcs7Base64);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("PKCS#7 欄位不是有效的 Base64 字串。", ex);
            }

            CmsSignedData cms;
            try
            {
                cms = new CmsSignedData(pkcs7Bytes);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("PKCS#7 封包解析失敗，可能不是有效的 CMS SignedData 結構。", ex);
            }

            byte[]? content = null;
            var signedContent = cms.SignedContent;
            if (signedContent != null)
            {
                using var ms = new MemoryStream();
                signedContent.Write(ms);
                content = ms.ToArray();
            }

            SignerInformationStore signerStore = cms.GetSignerInfos();
            SignerInformation? signer = signerStore.GetSigners().Cast<SignerInformation>().FirstOrDefault();
            byte[]? sigValue = signer?.GetSignature();

            return new ExtractedContent
            {
                Content = content,
                ContentJson = content != null ? NormalizeToJson(Encoding.UTF8.GetString(content)) : null,
                SignatureValue = sigValue,
                SignatureValueBase64 = sigValue != null ? Convert.ToBase64String(sigValue) : null
            };
        }

        /// <summary>
        /// 容忍封包內嵌內容實際上是「Base64(URL) 編碼後的 JSON 文字」而非規格要求的原始 JSON
        /// 位元組——某些用戶端簽章實作把這個欄位當成類似 JWS payload 處理，在送進 PKCS#7
        /// 封包前多包了一層 Base64。徵兆：UTF-8 解碼後的字串以 "eyJ"（即 '{"' 的 Base64 編碼
        /// 前綴）開頭，直接丟給 JsonConvert.DeserializeObject 會在 line 0, position 0 丟出
        /// "Unexpected character encountered while parsing value: e."——這正是本方法要解決的
        /// 實際案例（NIBankECheck InGoingController.EndorseCheck 的 0132 錯誤）。
        /// 判斷方式：trim 空白字元/BOM 後，第一個非空白字元若不是 JSON 容器起始字元
        /// （'{' 或 '['），視為多包了一層 Base64，嘗試再解碼一次；解碼或之後仍不是合法 JSON
        /// 容器開頭，則放棄備援、原樣傳回，讓呼叫端照常拋出有意義的 JSON 例外（不吞掉真正的
        /// 格式錯誤）。
        /// </summary>
        private static string NormalizeToJson(string decoded)
        {
            var trimmed = decoded?.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
            if (string.IsNullOrEmpty(trimmed) || trimmed[0] == '{' || trimmed[0] == '[')
                return decoded; // 已經是（或空字串，留給呼叫端處理）原始 JSON，符合規格

            try
            {
                var innerBytes = Base64UrlHelper.Decode(trimmed);
                var inner = Encoding.UTF8.GetString(innerBytes);
                var innerTrimmed = inner.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                if (innerTrimmed.Length > 0 && (innerTrimmed[0] == '{' || innerTrimmed[0] == '['))
                    return inner;
            }
            catch
            {
                // 不是合法的 Base64(URL)，放棄備援。
            }

            return decoded;
        }

        /// <summary>
        /// 解析 PKCS#7 Base64 字串並將內嵌內容反序列化為指定型別。
        /// 若封包為 detached 簽章（未內嵌原始內容），將丟出例外 —— 依規格，
        /// userSignedSignature／endorserSignedSignature 封包必須內含簽章原始資料。
        /// </summary>
        public static T ExtractPayload<T>(string pkcs7Base64) where T : class
        {
            var extracted = Extract(pkcs7Base64);
            if (extracted.ContentJson == null)
                throw new InvalidOperationException(
                    "PKCS#7 封包未內嵌簽章原始資料（可能為 detached 簽章），無法還原 Payload。" +
                    "依規格 參-三「PKCS#7 訊息簽章」，userSignedSignature／endorserSignedSignature " +
                    "封包應內含簽章原始資料（enveloping/attached 簽章）。");

            var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
            return JsonConvert.DeserializeObject<T>(extracted.ContentJson, settings)
                   ?? throw new InvalidOperationException("PKCS#7 封包內嵌內容無法反序列化為指定型別。");
        }
    }
}
