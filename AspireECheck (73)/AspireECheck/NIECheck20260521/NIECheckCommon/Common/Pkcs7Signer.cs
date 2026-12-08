using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Store;
using Org.BouncyCastle.Utilities.Collections;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Collections.Generic;
using System.IO;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// PKCS#7 數位簽章工具類別（使用 Windows 原生 API）
    /// </summary>
    /// <remarks>
    /// <para><strong>功能說明：</strong></para>
    /// <list type="bullet">
    ///   <item>提供 PKCS#7 (CMS/S/MIME) 格式的數位簽章功能</item>
    ///   <item>支援使用 PFX 檔案或系統憑證存放區進行簽章</item>
    ///   <item>支援分離式（Detached）與嵌入式（Attached）簽章</item>
    ///   <item>支援多種雜湊演算法（SHA-1、SHA-256、SHA-512）</item>
    ///   <item>提供簽章驗證功能</item>
    /// </list>
    /// <para><strong>使用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>電子文件簽署</item>
    ///   <item>API 請求簽章</item>
    ///   <item>檔案完整性驗證</item>
    ///   <item>數位憑證管理</item>
    /// </list>
    /// </remarks>
    public static class Pkcs7Signer
    {
        /// <summary>
        /// 使用 PFX 檔案對 Base64 編碼的資料進行 PKCS#7 簽章
        /// </summary>
        /// <param name="dataBase64">要簽章的資料（Base64 編碼）</param>
        /// <param name="pfxBytes">PFX 憑證檔案的位元組陣列</param>
        /// <param name="pfxPassword">PFX 憑證密碼</param>
        /// <param name="detached">true=分離式簽章（簽章不包含原始資料），false=嵌入式簽章（預設 true）</param>
        /// <param name="digestOid">雜湊演算法 OID（預設 SHA-256: "2.16.840.1.101.3.4.2.1"）</param>
        /// <returns>PKCS#7 簽章結果（Base64 編碼）</returns>
        /// <exception cref="ArgumentNullException">當 dataBase64 或 pfxBytes 為 null 時拋出</exception>
        /// <exception cref="CryptographicException">當憑證不包含私鑰或簽章失敗時拋出</exception>
        /// <remarks>
        /// <para><strong>雜湊演算法 OID 對照：</strong></para>
        /// <list type="table">
        ///   <item><term>SHA-1</term><description>1.3.14.3.2.26</description></item>
        ///   <item><term>SHA-256</term><description>2.16.840.1.101.3.4.2.1（建議使用）</description></item>
        ///   <item><term>SHA-512</term><description>2.16.840.1.101.3.4.2.3</description></item>
        /// </list>
        /// <para><strong>分離式 vs 嵌入式簽章：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>分離式（Detached）：</strong>簽章檔案不包含原始資料，體積較小，需要同時傳送原始資料與簽章</item>
        ///   <item><strong>嵌入式（Attached）：</strong>簽章檔案包含原始資料，可獨立驗證，但體積較大</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 載入 PFX 檔案
        /// byte[] pfxBytes = File.ReadAllBytes("mycert.pfx");
        /// 
        /// // 準備要簽章的資料
        /// string originalData = "重要的合約內容";
        /// string dataBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(originalData));
        /// 
        /// // 使用 SHA-256 進行分離式簽章
        /// string signature = Pkcs7Signer.SignBase64(
        ///     dataBase64: dataBase64,
        ///     pfxBytes: pfxBytes,
        ///     pfxPassword: "REDACTED_CONFIGURE_LOCALLY",
        ///     detached: true,
        ///     digestOid: "2.16.840.1.101.3.4.2.1"
        /// );
        /// 
        /// Console.WriteLine($"簽章結果（Base64）: {signature}");
        /// </code>
        /// </example>
        public static string SignBase64(
            string dataBase64,
            byte[] pfxBytes,
            string pfxPassword,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.1")
        {
            if (string.IsNullOrWhiteSpace(dataBase64)) throw new ArgumentNullException(nameof(dataBase64));
            if (pfxBytes == null || pfxBytes.Length == 0) throw new ArgumentNullException(nameof(pfxBytes));

            byte[] data = Convert.FromBase64String(dataBase64);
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
            return Convert.ToBase64String(pkcs7);
        }

        /// <summary>
        /// 使用 Windows 憑證存放區中的憑證對 Base64 編碼的資料進行 PKCS#7 簽章
        /// </summary>
        /// <param name="dataBase64">要簽章的資料（Base64 編碼）</param>
        /// <param name="thumbprint">憑證指紋（Thumbprint），可包含空格和冒號</param>
        /// <param name="storeName">憑證存放區名稱（預設 My）</param>
        /// <param name="storeLocation">憑證存放區位置（預設 CurrentUser）</param>
        /// <param name="detached">true=分離式簽章，false=嵌入式簽章（預設 true）</param>
        /// <param name="digestOid">雜湊演算法 OID（預設 SHA-256）</param>
        /// <param name="silent">true=不顯示 UI 提示，false=可能顯示密碼輸入框（預設 false）</param>
        /// <returns>PKCS#7 簽章結果（Base64 編碼）</returns>
        /// <exception cref="ArgumentNullException">當 dataBase64 或 thumbprint 為 null 時拋出</exception>
        /// <exception cref="CryptographicException">當找不到憑證或憑證沒有私鑰時拋出</exception>
        /// <exception cref="InvalidOperationException">當簽章操作失敗時拋出</exception>
        /// <remarks>
        /// <para><strong>憑證存放區位置：</strong></para>
        /// <list type="table">
        ///   <item><term>CurrentUser</term><description>目前使用者的個人憑證（預設）</description></item>
        ///   <item><term>LocalMachine</term><description>本機電腦的憑證（需要管理員權限）</description></item>
        /// </list>
        /// <para><strong>憑證存放區名稱：</strong></para>
        /// <list type="table">
        ///   <item><term>My</term><description>個人憑證存放區（預設）</description></item>
        ///   <item><term>Root</term><description>受信任的根憑證授權單位</description></item>
        ///   <item><term>CA</term><description>中繼憑證授權單位</description></item>
        ///   <item><term>TrustedPeople</term><description>受信任的人員</description></item>
        /// </list>
        /// <para><strong>如何取得憑證指紋：</strong></para>
        /// <list type="number">
        ///   <item>開啟「執行」(Win+R)，輸入 <c>certmgr.msc</c></item>
        ///   <item>展開「個人」→「憑證」</item>
        ///   <item>雙擊憑證，切換到「詳細資料」頁籤</item>
        ///   <item>捲動到「指紋」欄位，複製值</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 準備要簽章的資料
        /// string data = "重要文件內容";
        /// string dataBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(data));
        /// 
        /// // 使用憑證存放區中的憑證簽章
        /// string signature = Pkcs7Signer.SignBase64WithCertificateFromStore(
        ///     dataBase64: dataBase64,
        ///     thumbprint: "A1 B2 C3 D4 E5 F6 ...",  // 憑證指紋
        ///     storeName: StoreName.My,
        ///     storeLocation: StoreLocation.CurrentUser,
        ///     detached: true,
        ///     digestOid: "2.16.840.1.101.3.4.2.1",  // SHA-256
        ///     silent: true  // 不顯示 UI
        /// );
        /// 
        /// Console.WriteLine("簽章成功！");
        /// </code>
        /// </example>
        public static string SignBase64WithCertificateFromStore(
            string dataBase64,
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.1",
            bool silent = false)
        {
            if (string.IsNullOrWhiteSpace(dataBase64)) throw new ArgumentNullException(nameof(dataBase64));
            if (string.IsNullOrWhiteSpace(thumbprint)) throw new ArgumentNullException(nameof(thumbprint));

            byte[] data = Convert.FromBase64String(dataBase64);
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
            return Convert.ToBase64String(pkcs7);
        }

        /// <summary>
        /// 驗證 PKCS#7 簽章的有效性
        /// </summary>
        /// <param name="pkcs7Base64">PKCS#7 簽章資料（Base64 編碼）</param>
        /// <param name="detachedData">分離式簽章的原始資料（如果是嵌入式簽章則為 null）</param>
        /// <param name="validateChain">是否驗證憑證鏈（預設 false）</param>
        /// <returns>true=簽章有效，false=簽章無效或驗證失敗</returns>
        /// <exception cref="ArgumentNullException">當 pkcs7Base64 為 null 時拋出</exception>
        /// <remarks>
        /// <para><strong>驗證內容：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>簽章驗證（validateChain=false）：</strong>僅驗證簽章本身是否正確，不檢查憑證有效性</item>
        ///   <item><strong>完整驗證（validateChain=true）：</strong>驗證簽章 + 檢查憑證鏈、有效期、撤銷狀態等</item>
        /// </list>
        /// <para><strong>注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>分離式簽章必須提供 <paramref name="detachedData"/> 參數</item>
        ///   <item>嵌入式簽章的 <paramref name="detachedData"/> 參數應為 null</item>
        ///   <item>完整驗證需要憑證鏈完整且未過期</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 驗證分離式簽章
        /// byte[] originalData = Encoding.UTF8.GetBytes("原始資料");
        /// string signature = "...";  // 從簽章取得的 Base64 字串
        /// 
        /// bool isValid = Pkcs7Signer.VerifyBase64(
        ///     pkcs7Base64: signature,
        ///     detachedData: originalData,
        ///     validateChain: false  // 僅驗證簽章，不驗證憑證鏈
        /// );
        /// 
        /// if (isValid)
        /// {
        ///     Console.WriteLine("✅ 簽章驗證成功！");
        /// }
        /// else
        /// {
        ///     Console.WriteLine("❌ 簽章驗證失敗！");
        /// }
        /// 
        /// // 驗證嵌入式簽章
        /// bool isValidAttached = Pkcs7Signer.VerifyBase64(
        ///     pkcs7Base64: attachedSignature,
        ///     detachedData: null,  // 嵌入式不需要原始資料
        ///     validateChain: true  // 完整驗證（包含憑證鏈）
        /// );
        /// </code>
        /// </example>
        public static bool VerifyBase64(string pkcs7Base64, byte[]? detachedData = null, bool validateChain = false)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64)) throw new ArgumentNullException(nameof(pkcs7Base64));

            try
            {
                byte[] pkcs7 = Convert.FromBase64String(pkcs7Base64);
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
    /// PKCS#7 簽章工具類別（使用 BouncyCastle 2.x 函式庫）
    /// </summary>
    /// <remarks>
    /// <para><strong>與 Pkcs7Signer 的差異：</strong></para>
    /// <list type="table">
    ///   <item><term>實作方式</term><description>使用 BouncyCastle 開源函式庫，跨平台支援更好</description></item>
    ///   <item><term>相容性</term><description>可在 Linux/macOS 上運行，不依賴 Windows API</description></item>
    ///   <item><term>效能</term><description>略慢於 Windows 原生 API</description></item>
    ///   <item><term>功能</term><description>與 Pkcs7Signer 相同，API 介面一致</description></item>
    /// </list>
    /// <para><strong>使用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>需要跨平台執行的應用程式</item>
    ///   <item>容器化部署（Docker）</item>
    ///   <item>雲端環境（Azure App Service on Linux、AWS Lambda）</item>
    ///   <item>需要精細控制簽章格式</item>
    /// </list>
    /// </remarks>
    public static class BouncyCastlePkcs7Signer
    {
        /// <summary>
        /// 使用 PFX 檔案對 Base64 編碼的資料進行 PKCS#7 簽章（BouncyCastle 實作）
        /// </summary>
        /// <param name="dataBase64">要簽章的資料（Base64 編碼）</param>
        /// <param name="pfxBytes">PFX 憑證檔案的位元組陣列</param>
        /// <param name="pfxPassword">PFX 憑證密碼</param>
        /// <param name="detached">true=分離式簽章，false=嵌入式簽章（預設 true）</param>
        /// <param name="digestOid">雜湊演算法 OID（預設 SHA-256）</param>
        /// <returns>PKCS#7 簽章結果（Base64 編碼）</returns>
        /// <exception cref="ArgumentNullException">當 dataBase64 為 null 時拋出</exception>
        /// <exception cref="ArgumentException">當 PFX 中找不到私鑰時拋出</exception>
        /// <remarks>
        /// <para>此方法功能與 <see cref="Pkcs7Signer.SignBase64"/> 相同，但使用 BouncyCastle 函式庫實作。</para>
        /// <para><strong>BouncyCastle 優勢：</strong></para>
        /// <list type="bullet">
        ///   <item>跨平台支援（Windows/Linux/macOS）</item>
        ///   <item>不依賴 Windows Crypto API</item>
        ///   <item>支援更多加密演算法</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// byte[] pfx = File.ReadAllBytes("cert.pfx");
        /// string data = Convert.ToBase64String(Encoding.UTF8.GetBytes("測試資料"));
        /// 
        /// string signature = BouncyCastlePkcs7Signer.SignBase64(
        ///     dataBase64: data,
        ///     pfxBytes: pfx,
        ///     pfxPassword: "REDACTED_CONFIGURE_LOCALLY",
        ///     detached: true
        /// );
        /// </code>
        /// </example>
        public static string SignBase64(
            string dataBase64,
            byte[] pfxBytes,
            string pfxPassword,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.1")
        {
            if (string.IsNullOrWhiteSpace(dataBase64)) throw new ArgumentNullException(nameof(dataBase64));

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

            CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
            string digestName = OidToDigestName(digestOid);
            generator.AddSigner(keyEntry.Key, certList[0], digestName);

            IStore<X509Certificate> certStore = CollectionUtilities.CreateStore(certList);
            generator.AddCertificates(certStore);

            byte[] data = Convert.FromBase64String(dataBase64);
            var content = new CmsProcessableByteArray(data);
            CmsSignedData signedData = generator.Generate(content, !detached);

            return Convert.ToBase64String(signedData.GetEncoded());
        }

        /// <summary>
        /// 驗證 PKCS#7 簽章的有效性（BouncyCastle 實作）
        /// </summary>
        /// <param name="pkcs7Base64">PKCS#7 簽章資料（Base64 編碼）</param>
        /// <param name="detachedData">分離式簽章的原始資料（如果是嵌入式簽章則為 null）</param>
        /// <returns>true=簽章有效，false=簽章無效</returns>
        /// <exception cref="ArgumentNullException">當 pkcs7Base64 為 null 時拋出</exception>
        /// <remarks>
        /// <para>此方法功能與 <see cref="Pkcs7Signer.VerifyBase64"/> 相同，但使用 BouncyCastle 函式庫實作。</para>
        /// </remarks>
        public static bool VerifyBase64(string pkcs7Base64, byte[]? detachedData = null)
        {
            if (string.IsNullOrWhiteSpace(pkcs7Base64)) throw new ArgumentNullException(nameof(pkcs7Base64));

            try
            {
                byte[] signatureBytes = Convert.FromBase64String(pkcs7Base64);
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

                SignerInformationStore signers = cms.GetSignerInfos();
                IStore<X509Certificate> certs = cms.GetCertificates();

                bool success = true;

                foreach (SignerInformation signer in signers.GetSigners())
                {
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

        /// <summary>
        /// 使用 Windows 憑證存放區中的憑證進行簽章（BouncyCastle 實作，失敗時回退到 Windows API）
        /// </summary>
        /// <param name="dataBase64">要簽章的資料（Base64 編碼）</param>
        /// <param name="thumbprint">憑證指紋</param>
        /// <param name="storeName">憑證存放區名稱</param>
        /// <param name="storeLocation">憑證存放區位置</param>
        /// <param name="detached">true=分離式簽章，false=嵌入式簽章</param>
        /// <param name="digestOid">雜湊演算法 OID</param>
        /// <returns>PKCS#7 簽章結果（Base64 編碼）</returns>
        /// <exception cref="Exception">當找不到憑證時拋出</exception>
        /// <remarks>
        /// <para>此方法會先嘗試使用 BouncyCastle 進行簽章，如果失敗則回退到 Windows 原生 API。</para>
        /// </remarks>
        public static string SignBase64WithCertificateFromStore(
            string dataBase64,
            string thumbprint,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            bool detached = true,
            string digestOid = "2.16.840.1.101.3.4.2.1")
        {
            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint.Replace(" ", ""), false);

            if (found.Count == 0) throw new Exception("找不到憑證");
            var winCert = found[0];

            try
            {
                var bcCert = DotNetUtilities.FromX509Certificate(winCert);
                var keyPair = DotNetUtilities.GetKeyPair(winCert.GetRSAPrivateKey());

                CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
                string digestName = OidToDigestName(digestOid);
                generator.AddSigner(keyPair.Private, bcCert, digestName);

                var certList = new List<X509Certificate> { bcCert };
                IStore<X509Certificate> certStore = CollectionUtilities.CreateStore(certList);
                generator.AddCertificates(certStore);

                byte[] data = Convert.FromBase64String(dataBase64);
                var content = new CmsProcessableByteArray(data);
                CmsSignedData signedData = generator.Generate(content, !detached);

                return Convert.ToBase64String(signedData.GetEncoded());
            }
            catch (Exception)
            {
                return Pkcs7Signer.SignBase64WithCertificateFromStore(
                    dataBase64, thumbprint, storeName, storeLocation, detached, digestOid, silent: false);
            }
        }

        /// <summary>
        /// 將 OID 字串轉換為 BouncyCastle 的雜湊演算法名稱
        /// </summary>
        /// <param name="oid">雜湊演算法 OID</param>
        /// <returns>BouncyCastle 雜湊演算法名稱</returns>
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
    }

    /// <summary>
    /// PKCS#7 簽章範例程式碼與輔助工具
    /// </summary>
    /// <remarks>
    /// <para>提供常用的範例程式碼，協助開發者快速上手 PKCS#7 簽章功能。</para>
    /// </remarks>
    public static class Pkcs7SignerExamples
    {
        /// <summary>
        /// 列出目前使用者個人憑證存放區中的所有憑證
        /// </summary>
        /// <remarks>
        /// <para>此方法會顯示每個憑證的主體、指紋、是否有私鑰等資訊。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 列出所有憑證
        /// Pkcs7SignerExamples.ListMyCertificates();
        /// 
        /// // 輸出範例：
        /// // 在 CurrentUser\My 中找到 3 個憑證：
        /// // 主體: CN=測試憑證, O=測試公司
        /// // 指紋: A1B2C3D4E5F6...
        /// // 有私鑰: True
        /// // ----------------------------------------
        /// </code>
        /// </example>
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

        /// <summary>
        /// 使用憑證存放區中的憑證進行簽章與驗證的完整範例
        /// </summary>
        /// <param name="certThumbprint">憑證指紋</param>
        /// <remarks>
        /// <para>此方法示範完整的簽章與驗證流程，包含分離式與嵌入式簽章。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 使用指定憑證進行簽章測試
        /// Pkcs7SignerExamples.ExampleSignWithStoreCert("A1 B2 C3 D4 E5 F6 ...");
        /// </code>
        /// </example>
        public static void ExampleSignWithStoreCert(string certThumbprint)
        {
            byte[] raw = Encoding.UTF8.GetBytes("這是用於簽章的測試訊息。");
            string rawBase64 = Convert.ToBase64String(raw);

            Console.WriteLine("原始資料 (Base64): " + rawBase64);

            try
            {
                string pkcs7Base64 = Pkcs7Signer.SignBase64WithCertificateFromStore(
                    dataBase64: rawBase64,
                    thumbprint: certThumbprint,
                    detached: true,
                    digestOid: "2.16.840.1.101.3.4.2.3",
                    silent: false
                );

                Console.WriteLine("PKCS#7 (分離式) 長度: " + pkcs7Base64.Length);

                bool isDetachedValid = Pkcs7Signer.VerifyBase64(pkcs7Base64, detachedData: raw, validateChain: false);
                Console.WriteLine($"驗證結果 (分離式): {isDetachedValid}");

                string pkcs7Attached = Pkcs7Signer.SignBase64WithCertificateFromStore(
                    dataBase64: rawBase64,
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