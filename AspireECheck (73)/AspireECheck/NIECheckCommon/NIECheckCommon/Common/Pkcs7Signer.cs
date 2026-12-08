using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Store;
using Org.BouncyCastle.Utilities.Collections;  // ✅ 必須引入
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Collections.Generic;
using System.IO;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;
using NIECheckCommon.Common;


namespace NIECheckCommon.Common
{
    /// <summary>
    /// PKCS#7 數位簽章工具類別（使用 Windows 原生 API）
    /// </summary>
    public static class Pkcs7Signer
    {
        public static string SignBase64(
            string toBeSigned,
            byte[] pfxBytes,
            string pfxPassword,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            if (string.IsNullOrWhiteSpace(toBeSigned)) throw new ArgumentNullException(nameof(toBeSigned));
            if (pfxBytes == null || pfxBytes.Length == 0) throw new ArgumentNullException(nameof(pfxBytes));

            byte[] data = /*Base64UrlHelper.Decode(dataBase64)*/Encoding.UTF8.GetBytes(toBeSigned);
            var contentInfo = new ContentInfo(data);
            var signedCms = new SignedCms(contentInfo, detached);

            using var cert = new System.Security.Cryptography.X509Certificates.X509Certificate2(
                pfxBytes,
                pfxPassword,
                X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable
            );

            if (!cert.HasPrivateKey)
                throw new CryptographicException("提供的 PFX 檔案不包含私鑰。");

            var signer = new CmsSigner(cert)
            {
                IncludeOption = X509IncludeOption.EndCertOnly,
                DigestAlgorithm = new Oid(digestOid)
            };

            signedCms.ComputeSignature(signer, silent: true);

            byte[] pkcs7 = signedCms.Encode();
            // Spec (參-三 PKCS#7 訊息簽章 / 肆-三 userSignedSignature 等欄位) mandates plain Base64
            // for the raw PKCS#7 envelope itself — NOT Base64URL. (Base64URL only applies to the
            // outer JWS envelope's payload/protected/signature; callers building that outer
            // "signature" member must explicitly convert via Base64UrlHelper.ToBase64Url.)
            return Convert.ToBase64String(pkcs7);
        }

        public static string SignBase64WithCertificateFromStore(
            string toBeSigned,
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3",
            bool silent = false)
        {
            if (string.IsNullOrWhiteSpace(toBeSigned)) throw new ArgumentNullException(nameof(toBeSigned));
            if (string.IsNullOrWhiteSpace(thumbprint)) throw new ArgumentNullException(nameof(thumbprint));

            byte[] data = /*Base64UrlHelper.Decode(dataBase64)*/Encoding.UTF8.GetBytes(toBeSigned);
            var contentInfo = new ContentInfo(data);
            var signedCms = new SignedCms(contentInfo, detached);

            string normalizedThumbprint = thumbprint.Replace(" ", "").Replace(":", "").ToUpperInvariant();

            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

            var foundCerts = store.Certificates.Find(X509FindType.FindByThumbprint, normalizedThumbprint, validOnly: false);

            if (foundCerts.Count == 0)
                throw new CryptographicException($"找不到指紋為 '{thumbprint}' 的憑證");

            var cert = foundCerts[0];

            if (!cert.HasPrivateKey)
                throw new CryptographicException("選取的憑證沒有可用的私鑰。");

            var signer = new CmsSigner(cert)
            {
                IncludeOption = X509IncludeOption.EndCertOnly,
                DigestAlgorithm = new Oid(digestOid)
            };

            try
            {
                signedCms.ComputeSignature(signer, silent: silent);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("簽章失敗。", ex);
            }

            byte[] pkcs7 = signedCms.Encode();
            // See note in SignBase64: raw PKCS#7 envelope uses plain Base64 per spec.
            return Convert.ToBase64String(pkcs7);
        }

        /// <summary>
        /// 依指紋從本機憑證存放區（預設 CurrentUser\My）查出憑證的到期時間（NotAfter，本機時區）。
        /// 查無此憑證時回傳 null，供呼叫端（AccountController.GetCertStatus）判斷「尚未匯入憑證」與
        /// 「憑證已到期」兩種不同情況 - 沿用 SignBase64WithCertificateFromStore 同一套指紋正規化與查找
        /// 邏輯，但不檢查是否有私鑰（這裡只關心有效期，簽章本身要不要用的篩選交由
        /// SignBase64WithCertificateFromStore 自己處理）。
        /// </summary>
        /// <param name="thumbprint">憑證指紋（可含空白或冒號分隔，會自動正規化）。</param>
        /// <returns>憑證的 NotAfter；找不到該指紋對應的憑證時回傳 null。</returns>
        public static DateTime? GetCertificateNotAfterFromStore(
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser)
        {
            if (string.IsNullOrWhiteSpace(thumbprint)) throw new ArgumentNullException(nameof(thumbprint));

            string normalizedThumbprint = thumbprint.Replace(" ", "").Replace(":", "").ToUpperInvariant();

            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly);

            var foundCerts = store.Certificates.Find(X509FindType.FindByThumbprint, normalizedThumbprint, validOnly: false);
            if (foundCerts.Count == 0)
            {
                return null;
            }

            using var cert = foundCerts[0];
            return cert.NotAfter;
        }

        /// <summary>
        /// 在既有的 PKCS#7（SignedCms）訊息上，以另一張憑證追加一個簽章（Co-signing / 多重簽章），
        /// 並回傳重新編碼後的 Base64 PKCS#7 字串。原始簽章與內容均保留，僅新增一筆 SignerInfo。
        /// </summary>
        /// <param name="pkcs7Base64">既有的 PKCS#7 Base64 字串</param>
        /// <param name="originalData">原始被簽章的內容；當 detached 為 true（預設）時必須提供，須與原始簽章時使用的內容完全相同</param>
        /// <param name="thumbprint">用於追加簽章的憑證指紋</param>
        /// <param name="storeName">憑證所在的存放區，預設為 My（個人）</param>
        /// <param name="storeLocation">憑證存放區位置，預設為 CurrentUser</param>
        /// <param name="detached">原始 PKCS#7 是否為 detached（不包含內容），預設為 true</param>
        /// <param name="digestOid">雜湊演算法 OID，預設為 SHA-256</param>
        /// <param name="silent">是否禁止互動式 UI（例如憑證存取提示）</param>
        /// <returns>追加簽章後、重新編碼的 Base64 PKCS#7 字串</returns>
        public static string AddSignatureWithCertificateFromStore(
            string pkcs7Base64,
            string originalData,
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3",
            bool silent = false)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64)) throw new ArgumentNullException(nameof(pkcs7Base64));
            if (string.IsNullOrWhiteSpace(thumbprint)) throw new ArgumentNullException(nameof(thumbprint));

            byte[] pkcs7 = Convert.FromBase64String(pkcs7Base64);

            SignedCms signedCms;
            if (detached)
            {
                if (string.IsNullOrEmpty(originalData)) throw new ArgumentNullException(nameof(originalData));
                byte[] data = Encoding.UTF8.GetBytes(originalData);
                var contentInfo = new ContentInfo(data);
                signedCms = new SignedCms(contentInfo, true);
            }
            else
            {
                signedCms = new SignedCms();
            }

            try
            {
                signedCms.Decode(pkcs7);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("既有的 PKCS#7 內容無法解碼，請確認 pkcs7Base64 與 detached/originalData 參數正確。", ex);
            }

            string normalizedThumbprint = thumbprint.Replace(" ", "").Replace(":", "").ToUpperInvariant();

            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

            var foundCerts = store.Certificates.Find(X509FindType.FindByThumbprint, normalizedThumbprint, validOnly: false);

            if (foundCerts.Count == 0)
                throw new CryptographicException($"找不到指紋為 '{thumbprint}' 的憑證");

            var cert = foundCerts[0];

            if (!cert.HasPrivateKey)
                throw new CryptographicException("選取的憑證沒有可用的私鑰。");

            var signer = new CmsSigner(cert)
            {
                IncludeOption = X509IncludeOption.EndCertOnly,
                DigestAlgorithm = new Oid(digestOid)
            };

            try
            {
                // 對已簽章的 SignedCms 再次呼叫 ComputeSignature 會以追加 SignerInfo 的方式
                // 進行共同簽署（co-signing），而不會覆蓋既有的簽章。
                signedCms.ComputeSignature(signer, silent: silent);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("追加簽章失敗。", ex);
            }

            byte[] resultPkcs7 = signedCms.Encode();
            return Convert.ToBase64String(resultPkcs7);
        }

        public static bool VerifyBase64(string pkcs7Base64, byte[]? detachedData = null, bool validateChain = false)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64)) throw new ArgumentNullException(nameof(pkcs7Base64));

            try
            {
                byte[] pkcs7 = Base64UrlHelper.Decode(pkcs7Base64);
                SignedCms signedCms;

                if (detachedData != null && detachedData.Length > 0)
                {
                    var contentInfo = new ContentInfo(detachedData);
                    signedCms = new SignedCms(contentInfo, true);
                    signedCms.Decode(pkcs7);
                }
                else
                {
                    signedCms = new SignedCms();
                    signedCms.Decode(pkcs7);
                }

                signedCms.CheckSignature(verifySignatureOnly: !validateChain);

                return true;
            }
            catch (CryptographicException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// PKCS#7 簽章工具類別（使用 BouncyCastle 2.x）
    /// </summary>
    public static class BouncyCastlePkcs7Signer
    {
        public static string SignBase64(
            string toBeSigned,
            byte[] pfxBytes,
            string pfxPassword,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            if (string.IsNullOrWhiteSpace(toBeSigned)) throw new ArgumentNullException(nameof(toBeSigned));

            // 載入 PKCS#12
            Pkcs12Store store = new Pkcs12StoreBuilder().Build();
            using (var ms = new MemoryStream(pfxBytes))
            {
                store.Load(ms, pfxPassword.ToCharArray());
            }

            string? alias = null;
            foreach (string a in store.Aliases)
            {
                if (store.IsKeyEntry(a))
                {
                    alias = a;
                    break;
                }
            }

            if (alias == null)
                throw new ArgumentException("PFX 中找不到私鑰。");

            AsymmetricKeyEntry keyEntry = store.GetKey(alias);
            X509CertificateEntry[] chainEntries = store.GetCertificateChain(alias);

            var certList = new List<X509Certificate>();
            foreach (var entry in chainEntries)
            {
                certList.Add(entry.Certificate);
            }

            // 建立簽章生成器
            CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
            string digestName = OidToDigestName(digestOid);
            generator.AddSigner(keyEntry.Key, certList[0], digestName);

            // ✅ 修正：BouncyCastle 2.x 使用 CollectionUtilities
            IStore<X509Certificate> certStore = CollectionUtilities.CreateStore(certList);
            generator.AddCertificates(certStore);

            // 簽章
            byte[] data = /*Base64UrlHelper.Decode(dataBase64)*/Encoding.UTF8.GetBytes(toBeSigned);
            var content = new CmsProcessableByteArray(data);
            CmsSignedData signedData = generator.Generate(content, !detached);

            // See note in Pkcs7Signer.SignBase64: raw PKCS#7 envelope uses plain Base64 per spec
            // (參-三 PKCS#7 訊息簽章 / 肆-三 userSignedSignature 等欄位), not Base64URL.
            return Convert.ToBase64String(signedData.GetEncoded());
        }

        public static bool VerifyBase64(string pkcs7Base64, byte[]? detachedData = null)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64)) throw new ArgumentNullException(nameof(pkcs7Base64));

            try
            {
                byte[] signatureBytes = Base64UrlHelper.Decode(pkcs7Base64);
                CmsSignedData cms;

                if (detachedData != null)
                {
                    var content = new CmsProcessableByteArray(detachedData);
                    cms = new CmsSignedData(content, signatureBytes);
                }
                else
                {
                    cms = new CmsSignedData(signatureBytes);
                }

                // 取得簽章者資訊
                SignerInformationStore signers = cms.GetSignerInfos();

                // ✅ 修正：BouncyCastle 2.x 使用 GetCertificates() (無參數)
                IStore<X509Certificate> certs = cms.GetCertificates();

                bool success = true;

                foreach (SignerInformation signer in signers.GetSigners())
                {
                    // ✅ 修正：新版 GetMatches 返回 ICollection
                    var certCollection = certs.EnumerateMatches(signer.SignerID);
                    var certList = new List<X509Certificate>();

                    foreach (X509Certificate c in certCollection)
                    {
                        certList.Add(c);
                    }

                    if (certList.Count == 0) return false;

                    X509Certificate cert = certList.First();

                    if (!signer.Verify(cert))
                    {
                        success = false;
                    }
                }

                return success;
            }
            catch
            {
                return false;
            }
        }

        public static string SignBase64WithCertificateFromStore(
            string toBeSigned,
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.3")
        {
            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint.Replace(" ", ""), false);

            if (found.Count == 0) throw new Exception("找不到憑證");
            var winCert = found[0];

            try
            {
                var bcCert = DotNetUtilities.FromX509Certificate(winCert);

                // ✅ 修正：.NET 平台相容性處理
                var keyPair = DotNetUtilities.GetKeyPair(winCert.GetRSAPrivateKey());

                CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
                string digestName = OidToDigestName(digestOid);
                generator.AddSigner(keyPair.Private, bcCert, digestName);

                var certList = new List<X509Certificate> { bcCert };

                // ✅ 修正：使用 CollectionUtilities
                IStore<X509Certificate> certStore = CollectionUtilities.CreateStore(certList);
                generator.AddCertificates(certStore);

                byte[] data = /*Base64UrlHelper.Decode(dataBase64)*/Encoding.UTF8.GetBytes(toBeSigned);
                var content = new CmsProcessableByteArray(data);
                CmsSignedData signedData = generator.Generate(content, !detached);

                // See note above: raw PKCS#7 envelope uses plain Base64 per spec.
                return Convert.ToBase64String(signedData.GetEncoded());
            }
            catch (Exception)
            {
                // 回退到 Windows 原生簽章
                return Pkcs7Signer.SignBase64WithCertificateFromStore(
                    toBeSigned, thumbprint, storeName, storeLocation, detached, digestOid, silent: false);
            }
        }

        private static string OidToDigestName(string oid)
        {
            return oid switch
            {
                "2.16.840.1.101.3.4.2.1" => CmsSignedDataGenerator.DigestSha256,
                "2.16.840.1.101.3.4.2.3" => CmsSignedDataGenerator.DigestSha512,
                "1.3.14.3.2.26" => CmsSignedDataGenerator.DigestSha1,
                _ => CmsSignedDataGenerator.DigestSha256
            };
        }
        /// <summary>
        /// Merges N independently-produced, encapsulated (non-detached) CMS/PKCS#7 blobs - each one
        /// signing the identical original content - into a single CMS blob carrying every one of
        /// their SignerInfos, in the order given (index 0 stays the "primary" signer, since
        /// Pkcs7ContentExtractor.Extract reads GetSigners().FirstOrDefault()). This does NOT create
        /// any new signature: it only re-packages existing, independently-verifiable SignerInfo
        /// objects - the standard BouncyCastle "gathering signatures" / co-signing technique - plus
        /// the union of every signer's certificates, alongside the one shared original content.
        /// Used by the PendingIssuance multi-signature workflow (Option A: strict order, single
        /// growing CMS) each time a new signer's solo blob needs folding into the running one.
        /// </summary>
        /// <param name="pkcs7Base64List">
        /// Ordered list of encapsulated CMS blobs to merge, earliest/primary signer first. Every
        /// blob must be plain Base64 (matching this class's own SignBase64 output, not Base64Url)
        /// and must encapsulate the identical original content - i.e. each one was produced with
        /// detached:false against the same source bytes.
        /// </param>
        public static string MergeSignedData(IReadOnlyList<string> pkcs7Base64List)
        {
            if (pkcs7Base64List == null || pkcs7Base64List.Count == 0)
                throw new ArgumentException("pkcs7Base64List 不可為空。", nameof(pkcs7Base64List));

            var parsed = new List<CmsSignedData>();
            foreach (var b64 in pkcs7Base64List)
            {
                byte[] bytes = Convert.FromBase64String(b64);
                parsed.Add(new CmsSignedData(bytes));
            }

            // Recover the shared original content from the first blob - every blob must encapsulate
            // the identical bytes, so any one of them would do.
            byte[] content;
            var firstContent = parsed[0].SignedContent;
            if (firstContent == null)
                throw new InvalidOperationException("MergeSignedData 要求每一筆來源 CMS 都是內嵌式（非分離式），但第一筆沒有內嵌內容。");
            using (var ms = new MemoryStream())
            {
                firstContent.Write(ms);
                content = ms.ToArray();
            }

            // Collect every SignerInfo and every certificate, preserving the given order so index 0
            // (the primary signer) stays first in the merged SignerInformationStore.
            var signerInfos = new List<SignerInformation>();
            var certList = new List<X509Certificate>();
            foreach (var cms in parsed)
            {
                foreach (SignerInformation si in cms.GetSignerInfos().GetSigners())
                {
                    signerInfos.Add(si);
                }

                foreach (X509Certificate cert in cms.GetCertificates().EnumerateMatches(null))
                {
                    certList.Add(cert);
                }
            }

            var generator = new CmsSignedDataGenerator();
            generator.AddSigners(new SignerInformationStore(signerInfos));
            generator.AddCertificates(CollectionUtilities.CreateStore(certList));

            // encapsulate: true - the merged blob must stay attached, same as every source blob.
            CmsSignedData merged = generator.Generate(new CmsProcessableByteArray(content), true);
            return Convert.ToBase64String(merged.GetEncoded());
        }
        /// <summary>
        /// Verifies pkcs7Base64 is a valid encapsulated (non-detached) PKCS#7/CMS signature whose
        /// embedded content matches expectedContent exactly, and that every SignerInfo it carries
        /// verifies against its own certificate (same per-signer loop as VerifyBase64, but decodes
        /// with Convert.FromBase64String - plain Base64, matching this class's own SignBase64
        /// output - rather than Base64UrlHelper.Decode).
        /// </summary>
        /// <remarks>
        /// Deliberately lives here rather than in a calling controller: a consumer such as
        /// OutGoingController also references twPDF, whose vendored copy of BouncyCastle shares the
        /// exact same namespace/type names (Org.BouncyCastle.Cms.CmsSignedData/SignerInformation,
        /// Org.BouncyCastle.X509.X509Certificate) as the real BouncyCastle.Cryptography package -
        /// even a fully-qualified reference to those types from such a project is ambiguous
        /// (CS0433). This method's own signature only exposes string/byte[]/bool/out string, so
        /// callers never need to name the BouncyCastle types themselves.
        /// </remarks>
        public static bool TryVerifyEncapsulatedContent(string pkcs7Base64, byte[] expectedContent, out string error)
        {
            error = null;
            try
            {
                byte[] pkcs7Bytes = Convert.FromBase64String(pkcs7Base64);
                var cms = new CmsSignedData(pkcs7Bytes);

                var signedContent = cms.SignedContent;
                if (signedContent == null)
                {
                    error = "PKCS#7 未內嵌原始內容（必須為 encapsulated，非 detached）。";
                    return false;
                }

                byte[] actualContent;
                using (var ms = new MemoryStream())
                {
                    signedContent.Write(ms);
                    actualContent = ms.ToArray();
                }

                if (!actualContent.AsSpan().SequenceEqual(expectedContent))
                {
                    error = "PKCS#7 內嵌的內容與預期內容不相符。";
                    return false;
                }

                SignerInformationStore signerStore = cms.GetSignerInfos();
                IStore<X509Certificate> certStore = cms.GetCertificates();
                bool anySigner = false;
                foreach (SignerInformation signer in signerStore.GetSigners())
                {
                    anySigner = true;
                    var matches = certStore.EnumerateMatches(signer.SignerID).Cast<X509Certificate>().ToList();
                    if (matches.Count == 0)
                    {
                        error = "找不到對應的簽章憑證。";
                        return false;
                    }
                    if (!signer.Verify(matches[0]))
                    {
                        error = "簽章驗證失敗（憑證與簽章不符）。";
                        return false;
                    }
                }
                if (!anySigner)
                {
                    error = "PKCS#7 未包含任何簽章者資訊。";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    //public class PfxExporter
    //{
    //    public static void GetPublicKey(string pfxPath, string password)
    //    {
    //        // 1. Load the PFX file
    //        // Note: Use X509KeyStorageFlags depending on your environment (e.g., MachineKeySet for web apps)
    //        using (X509Certificate2 cert = new X509Certificate2(pfxPath, password))
    //        {
    //            // 2. Get the Public Key object
    //            PublicKey publicKey = cert.PublicKey;

    //            // 3. Export to a readable format (e.g., PEM/SubjectPublicKeyInfo)
    //            // Available in .NET 6.0 and later
    //            string pemEncoded = cert.PublicKey.ExportSubjectPublicKeyInfoPem();

    //            Console.WriteLine("Public Key (PEM format):");
    //            Console.WriteLine(pemEncoded);

    //            // Accessing raw bytes if needed
    //            byte[] rawPublicKey = publicKey.EncodedKeyValue.RawData;
    //        }
    //    }
    //}

    public class PfxExporter
    {
        //public static void GetPublicKey(string pfxPath, string password)
        //{
        //    // 1. Load the PFX file
        //    // Note: Use X509KeyStorageFlags depending on your environment (e.g., MachineKeySet for web apps)
        //    using (X509Certificate2 cert = new X509Certificate2(pfxPath, password))
        //    {
        //        // 2. Get the Public Key object
        //        PublicKey publicKey = cert.PublicKey;

        //        // 3. Export to a readable format (e.g., PEM/SubjectPublicKeyInfo)
        //        // 使用相容於較舊 .NET 版本的方法
        //        byte[] publicKeyBytes = cert.GetPublicKey();
        //        string base64PublicKey = Convert.ToBase64String(publicKeyBytes);

        //        // 手動建立 PEM 格式
        //        string pemEncoded = "-----BEGIN PUBLIC KEY-----\n" +
        //                            FormatBase64(base64PublicKey, 64) +
        //                            "-----END PUBLIC KEY-----";

        //        Console.WriteLine("Public Key (PEM format):");
        //        Console.WriteLine(pemEncoded);

        //        // Accessing raw bytes if needed
        //        byte[] rawPublicKey = publicKey.EncodedKeyValue.RawData;
        //    }
        //}

        //private static string FormatBase64(string base64String, int lineLength)
        //{
        //    var sb = new StringBuilder();
        //    for (int i = 0; i < base64String.Length; i += lineLength)
        //    {
        //        int length = Math.Min(lineLength, base64String.Length - i);
        //        sb.AppendLine(base64String.Substring(i, length));
        //    }
        //    return sb.ToString();
        //}

        public static string GetPublicKeyAsPem(X509Certificate2 cert)
        {
            // 1. Get the raw bytes of the public key
            byte[] publicKeyBytes = cert.Export(X509ContentType.Cert);

            // 2. Convert to Base64
            string base64 = Convert.ToBase64String(publicKeyBytes, Base64FormattingOptions.InsertLineBreaks);

            // 3. Wrap with standard PEM headers
            return "-----BEGIN CERTIFICATE-----\n" + base64 + "\n-----END CERTIFICATE-----";
            return base64;
        }

        public static string GetPublicKey(string pfxPath, string password)
        {
            using (X509Certificate2 cert = new X509Certificate2(pfxPath, password))
            {
                string pem = GetPublicKeyAsPem(cert);
                Console.WriteLine("Public Key (PEM format):");
                Console.WriteLine(pem);
                return pem;
            }
        }

        public static string  GetCertIdentifiers(string pfxPath, string password)
        {
            // Use X509KeyStorageFlags.EphemeralKeySet to avoid leaving traces in the private key store
            using (var cert = new X509Certificate2(pfxPath, password, X509KeyStorageFlags.EphemeralKeySet))
            {
                // 1. The Thumbprint (Most Common Unique ID)
                // This is a SHA-1 hash of the certificate data.
                string thumbprint = cert.Thumbprint;

                // 2. The Serial Number 
                // This is the ID assigned by the Certificate Authority.
                string serialNumber = cert.SerialNumber;

                Console.WriteLine($"Thumbprint (ID): {thumbprint}");
                Console.WriteLine($"Serial Number:   {serialNumber}");
                return thumbprint;
            }
        }

        /// <summary>
        /// 將指定的 .pfx 憑證檔案匯入（安装）到指定的憑證存放區，並回傳其指紋 (Thumbprint)。
        /// </summary>
        /// <param name="pfxPath">.pfx 憑證檔案路徑</param>
        /// <param name="password">.pfx 檔案的保護密碼</param>
        /// <param name="storeName">目標憑證存放區，預設為 My（個人）</param>
        /// <param name="storeLocation">目標存放區位置，預設為 CurrentUser</param>
        /// <param name="exportable">是否允許私鑰之後被匯出，預設為 true</param>
        /// <returns>匯入憑證的 Thumbprint</returns>
        public static string ImportPfxToStore(
            string pfxPath,
            string password,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool exportable = true)
        {
            // 使用 PersistKeySet，讓私鑰實際寫入金鑰儲存區（而非 EphemeralKeySet 僅存於記憶體）
            var keyStorageFlags = X509KeyStorageFlags.PersistKeySet;
            if (exportable)
            {
                keyStorageFlags |= X509KeyStorageFlags.Exportable;
            }
            if (storeLocation == StoreLocation.LocalMachine)
            {
                keyStorageFlags |= X509KeyStorageFlags.MachineKeySet;
            }
            else
            {
                keyStorageFlags |= X509KeyStorageFlags.UserKeySet;
            }

            using (var cert = new X509Certificate2(pfxPath, password, keyStorageFlags))
            {
                using (var store = new X509Store(storeName, storeLocation))
                {
                    store.Open(OpenFlags.ReadWrite);
                    try
                    {
                        store.Add(cert);
                    }
                    finally
                    {
                        store.Close();
                    }
                }

                string thumbprint = cert.Thumbprint;
                Console.WriteLine($"已匯入憑證至 {storeLocation}\\{storeName}，Thumbprint: {thumbprint}");
                return thumbprint;
            }
        }

        /// <summary>
        /// 將記憶體中的 .pfx 憑證位元組匯入（安裝）到指定的憑證存放區，並回傳其指紋 (Thumbprint)。
        /// </summary>
        /// <param name="pfxBytes">.pfx 憑證檔案的位元組內容</param>
        /// <param name="password">.pfx 的保護密碼</param>
        /// <param name="storeName">目標憑證存放區，預設為 My（個人）</param>
        /// <param name="storeLocation">目標存放區位置，預設為 CurrentUser</param>
        /// <param name="exportable">是否允許私鑰之後被匯出，預設為 true</param>
        /// <returns>匯入憑證的 Thumbprint</returns>
        public static string ImportPfxToStore(
            byte[] pfxBytes,
            string password,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool exportable = true)
        {
            // 使用 PersistKeySet，讓私鑰實際寫入金鑰儲存區（而非 EphemeralKeySet 僅存於記憶體）
            var keyStorageFlags = X509KeyStorageFlags.PersistKeySet;
            if (exportable)
            {
                keyStorageFlags |= X509KeyStorageFlags.Exportable;
            }
            if (storeLocation == StoreLocation.LocalMachine)
            {
                keyStorageFlags |= X509KeyStorageFlags.MachineKeySet;
            }
            else
            {
                keyStorageFlags |= X509KeyStorageFlags.UserKeySet;
            }

            using (var cert = new X509Certificate2(pfxBytes, password, keyStorageFlags))
            {
                using (var store = new X509Store(storeName, storeLocation))
                {
                    store.Open(OpenFlags.ReadWrite);
                    try
                    {
                        store.Add(cert);
                    }
                    finally
                    {
                        store.Close();
                    }
                }

                string thumbprint = cert.Thumbprint;
                Console.WriteLine($"已匯入憑證至 {storeLocation}\\{storeName}，Thumbprint: {thumbprint}");
                return thumbprint;
            }
        }

        /// <summary>
        /// 以一張已載入（通常是從憑證存放區取出）、具私鑰的憑證作為簽發者 (issuer)，簽發一張新的子憑證。
        /// 子憑證會有自己獨立產生的 RSA 金鑰對，並由父憑證的私鑰簽章；回傳的憑證物件已內含子憑證的私鑰
        /// （以 PFX 匯出/匯入一輪的方式合併，詳見方法內註解），可直接用於簽章或匯出，但尚未匯入任何
        /// 憑證存放區 - 若要連同私鑰一併存入存放區，請改用下方的 <see cref="CreateChildCertificateInStore"/>，
        /// 或自行將回傳值 Export(X509ContentType.Pfx, ...) 後交給上面的 ImportPfxToStore。
        /// </summary>
        /// <param name="parentCert">
        /// 作為簽發者的父憑證，必須 HasPrivateKey == true。目前實作假設父憑證的金鑰演算法為 RSA
        /// （與 TestCerts/*.pfx 一致）；CertificateRequest.Create(X509Certificate2, ...) 這個簡化多載
        /// 只支援 RSA 簽發者，若父憑證是 ECDSA 金鑰，需改用 CertificateRequest.Create(X509SignatureGenerator, ...)
        /// 多載，本方法尚未支援此情境。
        /// </param>
        /// <param name="childSubjectName">
        /// 子憑證的主體名稱。若未包含 "="（例如只傳入 "MyChildCert"），會自動視為 CN= 處理；
        /// 也可以直接傳入完整的 DN 字串，例如 "CN=MyChildCert, O=MyOrg"。
        /// </param>
        /// <param name="childPfxPassword">
        /// 合併子憑證私鑰時中間暫用的 PFX 保護密碼（僅在方法內部的匯出/匯入一輪使用，不會對外回傳）。
        /// </param>
        /// <param name="validityDays">子憑證有效天數，預設 730 天（2 年）。</param>
        /// <param name="childIsCA">
        /// 子憑證是否本身也作為 CA（可再簽發下一層憑證）。預設 false，代表一般末端（end-entity）憑證，
        /// KeyUsage 為 DigitalSignature + KeyEncipherment；若為 true，KeyUsage 改為
        /// KeyCertSign + CrlSign + DigitalSignature，且 BasicConstraints 的路徑長度限制為 0
        /// （只能再簽一層，不能無限延伸）。
        /// </param>
        /// <param name="keySizeBits">子憑證 RSA 金鑰長度，預設 2048。</param>
        /// <returns>已簽發、內含私鑰（EphemeralKeySet，呼叫端可自行匯出或再匯入存放區）的子憑證。</returns>
        public static X509Certificate2 CreateChildCertificate(
            X509Certificate2 parentCert,
            string childSubjectName,
            string childPfxPassword,
            int validityDays = 730,
            bool childIsCA = false,
            int keySizeBits = 2048)
        {
            if (parentCert == null)
            {
                throw new ArgumentNullException(nameof(parentCert));
            }
            if (!parentCert.HasPrivateKey)
            {
                throw new InvalidOperationException(
                    $"父憑證（{parentCert.Subject}，指紋 {parentCert.Thumbprint}）沒有私鑰，無法用於簽發子憑證。");
            }

            string subjectDn = childSubjectName.Contains("=") ? childSubjectName : $"CN={childSubjectName}";

            using RSA childKey = RSA.Create(keySizeBits);

            var childRequest = new CertificateRequest(
                new X500DistinguishedName(subjectDn),
                childKey,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            // BasicConstraints／KeyUsage 依 childIsCA 決定是「可再簽發下一層的 CA」還是一般末端憑證。
            childRequest.CertificateExtensions.Add(
                new X509BasicConstraintsExtension(
                    certificateAuthority: childIsCA,
                    hasPathLengthConstraint: childIsCA,
                    pathLengthConstraint: 0,
                    critical: true));

            childRequest.CertificateExtensions.Add(
                new X509KeyUsageExtension(
                    childIsCA
                        ? X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign | X509KeyUsageFlags.DigitalSignature
                        : X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
                    critical: true));

            // SubjectKeyIdentifier／AuthorityKeyIdentifier：讓子憑證正確指回父憑證的金鑰，
            // 之後用 X509Chain 建立憑證鏈時才能正確串起來，而不只是靠主體名稱字串比對。
            childRequest.CertificateExtensions.Add(
                new X509SubjectKeyIdentifierExtension(childRequest.PublicKey, critical: false));
            childRequest.CertificateExtensions.Add(
                X509AuthorityKeyIdentifierExtension.CreateFromCertificate(
                    parentCert, includeKeyIdentifier: true, includeIssuerAndSerial: false));

            byte[] serialNumber = RandomNumberGenerator.GetBytes(16);
            serialNumber[0] &= 0x7F; // 清除最高位元，確保序號視為正數

            DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddMinutes(-5); // 容忍機器間時鐘誤差
            DateTimeOffset notAfter = notBefore.AddDays(validityDays);

            // 以父憑證的私鑰簽發子憑證；這個簡化多載只支援 RSA 簽發者（見本方法的 parentCert 參數說明）。
            using X509Certificate2 childCertNoKey = childRequest.Create(parentCert, notBefore, notAfter, serialNumber);

            // Create() 回傳的憑證不含私鑰，CopyWithPrivateKey() 合併後得到的是暫存（ephemeral）金鑰 -
            // 透過 PFX 匯出/匯入一輪，讓呼叫端拿到的憑證物件之後可以用 X509KeyStorageFlags.PersistKeySet
            // 真正匯入憑證存放區（CreateChildCertificateInStore 即是這樣做；見上方 ImportPfxToStore 的註解）。
            using X509Certificate2 childCertEphemeral = childCertNoKey.CopyWithPrivateKey(childKey);
            byte[] pfxBytes = childCertEphemeral.Export(X509ContentType.Pfx, childPfxPassword);

            var childCert = new X509Certificate2(
                pfxBytes, childPfxPassword,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);

            Console.WriteLine($"已簽發子憑證：{subjectDn}（指紋 {childCert.Thumbprint}），簽發者：{parentCert.Subject}（指紋 {parentCert.Thumbprint}）。");
            return childCert;
        }

        /// <summary>
        /// 從指定憑證存放區中、依指紋找出一張具私鑰的憑證作為簽發者（父憑證），呼叫
        /// <see cref="CreateChildCertificate"/> 簽發一張新的子憑證，並將子憑證（含私鑰）匯入回同一個
        /// 憑證存放區（透過上方的 ImportPfxToStore，PersistKeySet，私鑰才會真正留存，而非僅存於記憶體）。
        /// 對應使用情境：「從存放區裡的一張憑證，簽發一張子憑證，並把子憑證也存進同一個存放區」。
        /// </summary>
        /// <param name="parentThumbprint">父憑證（簽發者）的指紋，須已存在於下方 storeName/storeLocation 存放區且具私鑰。</param>
        /// <param name="childSubjectName">子憑證的主體名稱；規則同 <see cref="CreateChildCertificate"/>。</param>
        /// <param name="childPfxPassword">簽發／匯入子憑證過程中暫用的 PFX 保護密碼。</param>
        /// <param name="storeName">父憑證所在、也是子憑證匯入目標的憑證存放區，預設為 My（個人）。</param>
        /// <param name="storeLocation">存放區位置，預設為 CurrentUser。</param>
        /// <param name="childIsCA">子憑證是否本身也作為 CA，預設 false；規則同 <see cref="CreateChildCertificate"/>。</param>
        /// <param name="validityDays">子憑證有效天數，預設 730 天（2 年）。</param>
        /// <param name="keySizeBits">子憑證 RSA 金鑰長度，預設 2048。</param>
        /// <param name="exportable">子憑證私鑰是否允許之後被匯出，預設為 true。</param>
        /// <returns>新簽發並已匯入存放區的子憑證之 Thumbprint。</returns>
        public static string CreateChildCertificateInStore(
            string parentThumbprint,
            string childSubjectName,
            string childPfxPassword,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool childIsCA = false,
            int validityDays = 730,
            int keySizeBits = 2048,
            bool exportable = true)
        {
            X509Certificate2Collection found;
            using (var lookupStore = new X509Store(storeName, storeLocation))
            {
                lookupStore.Open(OpenFlags.ReadOnly);
                try
                {
                    found = lookupStore.Certificates.Find(X509FindType.FindByThumbprint, parentThumbprint, validOnly: false);
                }
                finally
                {
                    lookupStore.Close();
                }
            }

            if (found.Count == 0)
            {
                throw new InvalidOperationException(
                    $"找不到指紋為 {parentThumbprint} 的父憑證於 {storeLocation}\\{storeName}。");
            }

            using X509Certificate2 parentCert = found[0];
            using X509Certificate2 childCert = CreateChildCertificate(
                parentCert, childSubjectName, childPfxPassword, validityDays, childIsCA, keySizeBits);

            byte[] pfxBytes = childCert.Export(X509ContentType.Pfx, childPfxPassword);
            string childThumbprint = ImportPfxToStore(pfxBytes, childPfxPassword, storeName, storeLocation, exportable);

            Console.WriteLine(
                $"子憑證已簽發並匯入 {storeLocation}\\{storeName}，父憑證指紋: {parentThumbprint}，子憑證指紋: {childThumbprint}");
            return childThumbprint;
        }

    }


    /// <summary>
    /// PKCS#7 簽章範例程式碼
    /// </summary>
    public static class Pkcs7SignerExamples
    {
        public static void ListMyCertificates()
        {
            using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

            Console.WriteLine($"在 CurrentUser\\My 中找到 {store.Certificates.Count} 個憑證：");

            foreach (var cert in store.Certificates.Cast<System.Security.Cryptography.X509Certificates.X509Certificate2>())
            {
                try
                {
                    Console.WriteLine($"主體: {cert.Subject}");
                    Console.WriteLine($"指紋: {cert.Thumbprint}");
                    Console.WriteLine($"有私鑰: {cert.HasPrivateKey}");
                    Console.WriteLine(new string('-', 40));
                }
                finally
                {
                    cert.Dispose();
                }
            }
        }

        public static void ExampleSignWithStoreCert(string certThumbprint)
        {
            byte[] raw = Encoding.UTF8.GetBytes("這是用於簽章的測試訊息。");
            string rawBase64 = Convert.ToBase64String(raw);

            Console.WriteLine("原始資料 (Base64): " + rawBase64);

            try
            {
                string pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(
                    toBeSigned: rawBase64,
                    thumbprint: certThumbprint,
                    detached: true,
                    digestOid: "2.16.840.1.101.3.4.2.3",
                    silent: false
                );

                Console.WriteLine("PKCS#7 (分離式) 長度: " + pkcs7Base64.Length);

                bool isDetachedValid = Pkcs7Signer.VerifyBase64(pkcs7Base64, detachedData: raw, validateChain: false);
                Console.WriteLine($"驗證結果 (分離式): {isDetachedValid}");

                string pkcs7Attached = Pkcs7Signer.SignBase64WithCertificateFromStore(
                    toBeSigned: rawBase64,
                    thumbprint: certThumbprint,
                    detached: false,
                    digestOid: "2.16.840.1.101.3.4.2.3",
                    silent: false
                );

                Console.WriteLine("PKCS#7 (嵌入式) 長度: " + pkcs7Attached.Length);

                bool isAttachedValid = Pkcs7Signer.VerifyBase64(pkcs7Attached, detachedData: null, validateChain: false);
                Console.WriteLine($"驗證結果 (嵌入式): {isAttachedValid}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"發生錯誤: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}


/*
 One thing that determines the exact implementation:
does this USB token register itself as a Windows CNG/CSP provider (i.e., 
does the cert show up in certmgr.msc → Personal → Certificates with a hardware-backed key), 
or is it PKCS#11-only middleware with no Windows store integration? 
If it's CNG/CSP-registered, the helper is nearly free — wrap the existing Pkcs7Signer method. 
If it's PKCS#11-only, you'd need a .NET PKCS#11 wrapper (e.g. Pkcs11Interop) instead of X509Store, 
which is more work but the same overall shape. Do you know which kind this token is?
 */