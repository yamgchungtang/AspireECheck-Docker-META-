using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentFTP;
using NLog;
using Renci.SshNet;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// FTP / HTTP 上傳與下載輔助工具類別（從 IssueController 的 FTP 區域抽離）
    /// </summary>
    /// <remarks>
    /// <para><strong>功能說明：</strong></para>
    /// <list type="bullet">
    ///   <item>支援 FTP/FTPS 檔案上傳與下載</item>
    ///   <item>支援 HTTP/HTTPS PUT 方式上傳</item>
    ///   <item>支援本地檔案寫入</item>
    ///   <item>所有方法為靜態方法，並需傳入外部 logger（NLog.Logger）與必要參數</item>
    /// </list>
    /// <para><strong>支援的協定：</strong></para>
    /// <list type="table">
    ///   <listheader>
    ///     <term>協定</term>
    ///     <description>說明</description>
    ///   </listheader>
    ///   <item><term>FTP</term><description>使用 FtpWebRequest 或 FluentFTP</description></item>
    ///   <item><term>FTPS</term><description>明確加密模式（Explicit）</description></item>
    ///   <item><term>HTTP/HTTPS</term><description>使用 HttpClient PUT 方法</description></item>
    /// </list>
    /// </remarks>
    public static partial class IssueControllerFtpHelpers
    {
        /// <summary>
        /// 使用 FtpWebRequest 上傳字串內容到 FTP 伺服器（支援 FTP/FTPS）
        /// </summary>
        /// <param name="ftpFullPath">完整的 FTP 路徑（例如：ftp://server/path/file.txt 或 ftps://server/path/file.txt）</param>
        /// <param name="content">要上傳的字串內容</param>
        /// <param name="logger">NLog Logger 實例（用於記錄上傳過程）</param>
        /// <param name="username">FTP 使用者名稱（可選，null 表示匿名登入）</param>
        /// <param name="password">FTP 密碼（可選）</param>
        /// <param name="eof">檔案結束標記位元組（預設 0x1A，即 Ctrl+Z）</param>
        /// <param name="useBinary">true=二進位模式傳輸，false=ASCII 模式（預設 true）</param>
        /// <param name="ct">取消權杖，用於取消上傳操作</param>
        /// <returns>上傳成功回傳 true，失敗回傳 false</returns>
        /// <exception cref="ArgumentException">當 ftpFullPath 為 null 或空白時拋出</exception>
        /// <remarks>
        /// <para><strong>上傳流程：</strong></para>
        /// <list type="number">
        ///   <item>將字串轉為 UTF-8 位元組陣列</item>
        ///   <item>附加 EOF 標記（0x1A）</item>
        ///   <item>建立 FtpWebRequest 並設定為被動模式（UsePassive=true）</item>
        ///   <item>上傳資料到伺服器</item>
        ///   <item>檢查回應狀態（ClosingData 或 CommandOK）</item>
        /// </list>
        /// <para><strong>支援的協定：</strong></para>
        /// <list type="bullet">
        ///   <item>ftp:// - 標準 FTP（明文傳輸）</item>
        ///   <item>ftps:// - FTP over SSL/TLS</item>
        /// </list>
        /// <para><strong>注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>使用被動模式（UsePassive=true）避免防火牆問題</item>
        ///   <item>KeepAlive=false 確保連線正確關閉</item>
        ///   <item>支援取消操作（透過 CancellationToken）</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// var logger = LogManager.GetCurrentClassLogger();
        /// bool success = await IssueControllerFtpHelpers.UploadStringToFtpAsync(
        ///     ftpFullPath: "ftp://192.168.1.100/files/test.txt",
        ///     content: "測試內容",
        ///     logger: logger,
        ///     username: "ftpuser",
        ///     password: "REDACTED_CONFIGURE_LOCALLY"
        /// );
        /// </code>
        /// </example>
        public static async Task<bool> UploadStringToFtpAsync(
            string ftpFullPath,
            string content,
            Logger logger,
            string? username = null,
            string? password = null,
            string eof = "EOF",
            bool useBinary = true,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath)) throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = Encoding.UTF8.GetBytes(eof ?? string.Empty);
            var all = new byte[contentBytes.Length + eofBytes.Length];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            Buffer.BlockCopy(eofBytes, 0, all, contentBytes.Length, eofBytes.Length);

            var request = (FtpWebRequest)WebRequest.Create(ftpFullPath);
            request.Method = WebRequestMethods.Ftp.UploadFile;
            request.UseBinary = useBinary;
            request.UsePassive = true;
            request.KeepAlive = false;
            if (!string.IsNullOrEmpty(username))
                request.Credentials = new NetworkCredential(username, password ?? string.Empty);

            CancellationTokenRegistration? ctr = null;
            if (ct.CanBeCanceled)
            {
                ctr = ct.Register(() =>
                {
                    try { request.Abort(); } catch { /* ignore */ }
                });
            }

            try
            {
                using (var reqStream = await request.GetRequestStreamAsync().ConfigureAwait(false))
                {
                    await reqStream.WriteAsync(all, 0, all.Length, ct).ConfigureAwait(false);
                }

                using (var resp = (FtpWebResponse)await request.GetResponseAsync().ConfigureAwait(false))
                {
                    return resp.StatusCode == FtpStatusCode.ClosingData || resp.StatusCode == FtpStatusCode.CommandOK;
                }
            }
            catch (OperationCanceledException)
            {
                logger?.Warn("UploadStringToFtpAsync cancelled: {0}", ftpFullPath);
                return false;
            }
            catch (WebException wex) when (wex.Response is FtpWebResponse ftpResp)
            {
                logger?.Error(wex, "UploadStringToFtpAsync FTP error: {0} - {1}", ftpFullPath, ftpResp.StatusDescription);
                return false;
            }
            catch (Exception ex)
            {
                logger?.Error(ex, "UploadStringToFtpAsync failed: {0}", ftpFullPath);
                return false;
            }
            finally
            {
                ctr?.Dispose();
            }
        }

        /// <summary>
        /// 使用 HTTP PUT 方法上傳字串內容到 HTTP(S) 伺服器
        /// </summary>
        /// <param name="url">目標 URL（支援 http:// 或 https://）</param>
        /// <param name="content">要上傳的字串內容</param>
        /// <param name="logger">NLog Logger 實例</param>
        /// <param name="username">HTTP Basic 認證使用者名稱（可選）</param>
        /// <param name="password">HTTP Basic 認證密碼（可選）</param>
        /// <param name="eof">檔案結束標記字串（依規格為文字 "EOF" 三個字元，預設 "EOF"）</param>
        /// <param name="ct">取消權杖</param>
        /// <returns>上傳成功回傳 true，失敗回傳 false</returns>
        /// <exception cref="ArgumentException">當 url 為 null 或空白時拋出</exception>
        /// <remarks>
        /// <para><strong>認證方式：</strong></para>
        /// <para>使用 HTTP Basic Authentication（Base64 編碼的 username:password）</para>
        /// <para><strong>Content-Type：</strong>text/plain; charset=utf-8</para>
        /// <para><strong>HTTP 方法：</strong>PUT</para>
        /// <para><strong>注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>每次呼叫建立新的 HttpClient 實例</item>
        ///   <item>自動附加 EOF 標記到內容末尾</item>
        ///   <item>支援取消操作（透過 CancellationToken）</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// var logger = LogManager.GetCurrentClassLogger();
        /// bool success = await IssueControllerFtpHelpers.UploadStringToHttpAsync(
        ///     url: "https://api.example.com/upload/file.txt",
        ///     content: "測試內容",
        ///     logger: logger,
        ///     username: "apiuser",
        ///     password: "REDACTED_CONFIGURE_LOCALLY"
        /// );
        /// </code>
        /// </example>
        public static async Task<bool> UploadStringToHttpAsync(
            string url,
            string content,
            Logger logger,
            string? username = null,
            string? password = null,
            string eof = "EOF",
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("url required", nameof(url));

            var payload = (content ?? string.Empty) + eof;

            using var http = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, url)
            {
                Content = new StringContent(payload, Encoding.UTF8, "text/plain")
            };

            if (!string.IsNullOrEmpty(username))
            {
                var cred = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password ?? string.Empty}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", cred);
            }

            try
            {
                using var resp = await http.SendAsync(request, ct).ConfigureAwait(false);
                return resp.IsSuccessStatusCode;
            }
            catch (OperationCanceledException)
            {
                logger?.Warn("UploadStringToHttpAsync cancelled: {0}", url);
                return false;
            }
            catch (Exception ex)
            {
                logger?.Error(ex, "UploadStringToHttpAsync failed: {0}", url);
                return false;
            }
        }

        /// <summary>
        /// 使用 FluentFTP 函式庫上傳字串內容到 FTP/FTPS 伺服器（支援重試機制）
        /// </summary>
        /// <param name="ftpFullPath">完整的 FTP 路徑（支援 ftp:// 或 ftps://）</param>
        /// <param name="content">要上傳的字串內容</param>
        /// <param name="logger">NLog Logger 實例</param>
        /// <param name="username">FTP 使用者名稱（可選，null 表示匿名）</param>
        /// <param name="password">FTP 密碼（可選）</param>
        /// <param name="eof">檔案結束標記位元組（預設 0x1A）</param>
        /// <param name="acceptAllCerts">true=接受所有 SSL 憑證（包含自簽憑證），false=僅接受受信任的憑證</param>
        /// <param name="ct">取消權杖</param>
        /// <returns>
        /// Tuple 包含三個值：
        /// <list type="bullet">
        ///   <item><term>Success</term><description>上傳是否成功</description></item>
        ///   <item><term>ErrorCode</term><description>錯誤代碼（成功時為 "0000"）</description></item>
        ///   <item><term>ErrorMessage</term><description>錯誤訊息（成功時為 null）</description></item>
        /// </list>
        /// </returns>
        /// <exception cref="ArgumentException">當 ftpFullPath 為 null 或空白時拋出</exception>
        /// <remarks>
        /// <para><strong>重試機制：</strong></para>
        /// <list type="bullet">
        ///   <item>最多重試 3 次</item>
        ///   <item>每次重試間隔：500ms × 嘗試次數（第 1 次 500ms，第 2 次 1000ms，第 3 次 1500ms）</item>
        ///   <item>自動斷開並重新連接</item>
        /// </list>
        /// <para><strong>FTPS 支援：</strong></para>
        /// <list type="bullet">
        ///   <item>協定 scheme 為 "ftps" 時自動啟用加密（Explicit 模式）</item>
        ///   <item>可選擇是否接受自簽憑證（acceptAllCerts 參數）</item>
        /// </list>
        /// <para><strong>錯誤代碼對照：</strong></para>
        /// <list type="table">
        ///   <item><term>0000</term><description>成功</description></item>
        ///   <item><term>F001</term><description>FTP 路徑格式無效</description></item>
        ///   <item><term>F002</term><description>上傳過程發生例外</description></item>
        ///   <item><term>F003</term><description>上傳狀態不是 Success</description></item>
        ///   <item><term>F004</term><description>操作被取消</description></item>
        ///   <item><term>F999</term><description>未知錯誤</description></item>
        /// </list>
        /// <para><strong>自動目錄建立：</strong></para>
        /// <para>如果遠端路徑的目錄不存在，會自動建立（CreateDirectory with force=true）</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var logger = LogManager.GetCurrentClassLogger();
        /// var (success, errorCode, errorMsg) = await IssueControllerFtpHelpers.UploadStringWithFluentFtpAsync(
        ///     ftpFullPath: "ftps://secure-ftp.example.com/upload/data.txt",
        ///     content: "測試資料",
        ///     logger: logger,
        ///     username: "ftpuser",
        ///     password: "REDACTED_CONFIGURE_LOCALLY",
        ///     acceptAllCerts: true  // 接受自簽憑證
        /// );
        /// 
        /// if (success)
        /// {
        ///     Console.WriteLine("上傳成功！");
        /// }
        /// else
        /// {
        ///     Console.WriteLine($"上傳失敗：{errorCode} - {errorMsg}");
        /// }
        /// </code>
        /// </example>
        public static async Task<(bool Success, string ErrorCode, string? ErrorMessage)> UploadStringWithFluentFtpAsync(
            string ftpFullPath,
            string content,
            Logger logger,
            string? username = null,
            string? password = null,
            string eof = "EOF",
            bool acceptAllCerts = false,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath))
                throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            Uri uri;
            try
            {
                uri = new Uri(ftpFullPath);
            }
            catch (Exception ex)
            {
                logger?.Error(ex, "Invalid ftpFullPath: {0}", ftpFullPath);
                return (false, "F001", "Invalid FTP path");
            }

            var host = uri.Host;
            var remotePath = uri.AbsolutePath;
            var port = uri.IsDefaultPort ? 21 : uri.Port;

            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = Encoding.UTF8.GetBytes(eof ?? string.Empty);
            var all = new byte[contentBytes.Length + eofBytes.Length];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            Buffer.BlockCopy(eofBytes, 0, all, contentBytes.Length, eofBytes.Length);

            const int maxAttempts = 3;
            int attempt = 0;
            var delayMs = 500;

            while (attempt < maxAttempts)
            {
                attempt++;
                var client = new FtpClient(host, port);
                try
                {
                    if (!string.IsNullOrEmpty(username))
                    {
                        client.Credentials = new NetworkCredential(username, password ?? string.Empty);
                    }

                    if (uri.Scheme.Equals("ftps", StringComparison.OrdinalIgnoreCase))
                    {
                        client.Config.EncryptionMode = FtpEncryptionMode.Explicit;
                        client.Config.DataConnectionEncryption = true;
                    }

                    if (acceptAllCerts)
                    {
                        client.Config.ValidateAnyCertificate = true;
                    }

                    logger?.Info("FTP upload attempt {0}/{1} to {2}{3}", attempt, maxAttempts, host, remotePath);

                    await Task.Run(() => client.Connect(), ct).ConfigureAwait(false);

                    var dir = Path.GetDirectoryName(remotePath)?.Replace('\\', '/');
                    if (!string.IsNullOrEmpty(dir))
                    {
                        await Task.Run(() => client.CreateDirectory(dir, true), ct).ConfigureAwait(false);
                    }

                    var status = await Task.Run(() => client.UploadBytes(all, remotePath, FtpRemoteExists.Overwrite, true), ct).ConfigureAwait(false);

                    await Task.Run(() => client.Disconnect(), CancellationToken.None).ConfigureAwait(false);

                    if (status == FtpStatus.Success)
                    {
                        logger?.Info("FTP upload succeeded to {0}{1} (attempt {2})", host, remotePath, attempt);
                        return (true, "0000", null);
                    }
                    else
                    {
                        logger?.Warn("FTP upload returned status {0} to {1}{2} (attempt {3})", status, host, remotePath, attempt);
                        if (attempt < maxAttempts)
                            await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        else
                            return (false, "F003", $"Upload failed: {status}");
                    }
                }
                catch (OperationCanceledException)
                {
                    logger?.Warn("FTP upload cancelled to {0}{1} (attempt {2})", host, remotePath, attempt);
                    try { client.Disconnect(); } catch { }
                    client.Dispose();
                    return (false, "F004", "Operation cancelled");
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "FTP upload exception to {0}{1} (attempt {2})", host, remotePath, attempt);
                    try { client.Disconnect(); } catch { }
                    client.Dispose();
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "F002", ex.Message);
                }
                finally
                {
                    try { client.Dispose(); } catch { }
                }
            }

            return (false, "F999", "Unknown error");
        }

        /// <summary>
        /// 使用 FluentFTP 函式庫從 FTP/FTPS 伺服器下載檔案內容為字串
        /// </summary>
        /// <param name="ftpFullPath">完整的 FTP 路徑（例如：ftp://server/path/file.txt 或 ftps://server/path/file.txt）</param>
        /// <param name="logger">NLog Logger 實例</param>
        /// <param name="username">FTP 使用者名稱（可選）</param>
        /// <param name="password">FTP 密碼（可選）</param>
        /// <param name="acceptAllCerts">true=接受所有 SSL 憑證（包含自簽憑證），false=僅接受受信任的憑證</param>
        /// <param name="encoding">字元編碼（預設 UTF-8）</param>
        /// <param name="ct">取消權杖</param>
        /// <returns>
        /// Tuple 包含四個值：
        /// <list type="bullet">
        ///   <item><term>Success</term><description>下載是否成功</description></item>
        ///   <item><term>Content</term><description>檔案內容字串（失敗時為 null）</description></item>
        ///   <item><term>ErrorCode</term><description>錯誤代碼（成功時為 "0000"）</description></item>
        ///   <item><term>ErrorMessage</term><description>錯誤訊息（成功時為 null）</description></item>
        /// </list>
        /// </returns>
        /// <exception cref="ArgumentException">當 ftpFullPath 為 null 或空白時拋出</exception>
        /// <remarks>
        /// <para><strong>下載流程：</strong></para>
        /// <list type="number">
        ///   <item>解析 FTP URL（主機、路徑、埠號）</item>
        ///   <item>建立 FluentFTP 客戶端並連接</item>
        ///   <item>開啟遠端檔案讀取串流</item>
        ///   <item>將內容讀入 MemoryStream</item>
        ///   <item>使用指定編碼轉為字串</item>
        /// </list>
        /// <para><strong>錯誤代碼對照：</strong></para>
        /// <list type="table">
        ///   <item><term>0000</term><description>成功</description></item>
        ///   <item><term>F001</term><description>FTP 路徑格式無效</description></item>
        ///   <item><term>F002</term><description>下載過程發生例外</description></item>
        ///   <item><term>F004</term><description>操作被取消</description></item>
        /// </list>
        /// <para><strong>空檔案處理：</strong></para>
        /// <para>如果下載的檔案為空（0 位元組），仍回傳成功狀態，Content 為空字串。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var logger = LogManager.GetCurrentClassLogger();
        /// var (success, content, errorCode, errorMsg) = await IssueControllerFtpHelpers.ReadStringFromFtpAsync(
        ///     ftpFullPath: "ftp://192.168.1.100/files/data.txt",
        ///     logger: logger,
        ///     username: "ftpuser",
        ///     password: "REDACTED_CONFIGURE_LOCALLY",
        ///     encoding: Encoding.UTF8
        /// );
        /// 
        /// if (success)
        /// {
        ///     Console.WriteLine($"下載成功，內容長度：{content?.Length ?? 0}");
        /// }
        /// else
        /// {
        ///     Console.WriteLine($"下載失敗：{errorCode} - {errorMsg}");
        /// }
        /// </code>
        /// </example>
        public static async Task<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)> ReadStringFromFtpAsync(
            string ftpFullPath,
            Logger logger,
            string? username = null,
            string? password = null,
            bool acceptAllCerts = false,
            Encoding? encoding = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath))
                throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            encoding ??= Encoding.UTF8;

            Uri uri;
            try
            {
                uri = new Uri(ftpFullPath);
            }
            catch (Exception ex)
            {
                logger?.Error(ex, "Invalid ftpFullPath: {0}", ftpFullPath);
                return (false, null, "F001", "Invalid FTP path");
            }

            var host = uri.Host;
            var remotePath = uri.AbsolutePath;
            var port = uri.IsDefaultPort ? 21 : uri.Port;

            var client = new FtpClient(host, port);
            try
            {
                if (!string.IsNullOrEmpty(username))
                    client.Credentials = new NetworkCredential(username, password ?? string.Empty);

                if (uri.Scheme.Equals("ftps", StringComparison.OrdinalIgnoreCase))
                {
                    client.Config.EncryptionMode = FtpEncryptionMode.Explicit;
                    client.Config.DataConnectionEncryption = true;
                }

                if (acceptAllCerts)
                    client.Config.ValidateAnyCertificate = true;

                logger?.Info("FTP download connecting to {0}{1}", host, remotePath);

                await Task.Run(() => client.Connect(), ct).ConfigureAwait(false);

                var bytes = await Task.Run(() =>
                {
                    using var rs = client.OpenRead(remotePath);
                    if (rs == null) return Array.Empty<byte>();
                    using var ms = new MemoryStream();
                    rs.CopyTo(ms);
                    return ms.ToArray();
                }, ct).ConfigureAwait(false);

                if (bytes == null || bytes.Length == 0)
                {
                    logger?.Warn("FTP download returned empty for {0}", ftpFullPath);
                    return (true, string.Empty, "0000", null);
                }

                var content = encoding.GetString(bytes);
                logger?.Info("FTP download succeeded: {0} (bytes={1})", ftpFullPath, bytes.Length);

                await Task.Run(() => client.Disconnect(), CancellationToken.None).ConfigureAwait(false);

                return (true, content, "0000", null);
            }
            catch (OperationCanceledException)
            {
                try { client.Disconnect(); } catch { }
                client.Dispose();
                logger?.Warn("FTP download cancelled: {0}", ftpFullPath);
                return (false, null, "F004", "Operation cancelled");
            }
            catch (Exception ex)
            {
                try { client.Disconnect(); } catch { }
                client.Dispose();
                logger?.Error(ex, "FTP download error: {0}", ftpFullPath);
                return (false, null, "F002", ex.Message);
            }
            finally
            {
                try { client.Dispose(); } catch { }
            }
        }

        /// <summary>
        /// 將字串內容寫入本地檔案系統（自動建立目錄）
        /// </summary>
        /// <param name="filePath">檔案完整路徑（例如：C:\Data\output.txt）</param>
        /// <param name="content">要寫入的字串內容</param>
        /// <returns>寫入成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <list type="bullet">
        ///   <item>如果目錄不存在，自動建立所有必要的父目錄</item>
        ///   <item>使用 UTF-8 編碼寫入檔案</item>
        ///   <item>發生任何例外時回傳 false（不拋出例外）</item>
        /// </list>
        /// <para><strong>注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>此方法會覆寫已存在的檔案</item>
        ///   <item>異常被吞掉（捕獲但不記錄），建議搭配外部 logger 使用</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// bool success = await IssueControllerFtpHelpers.WriteToFileAsync(
        ///     filePath: @"C:\Output\Data\result.txt",
        ///     content: "處理結果內容"
        /// );
        /// 
        /// if (success)
        /// {
        ///     Console.WriteLine("檔案寫入成功");
        /// }
        /// </code>
        /// </example>
        public static async Task<bool> WriteToFileAsync(string filePath, string content)
        {
            try
            {
                // 確保目錄存在
                var directory = System.IO.Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                }

                // 寫入檔案
                await System.IO.File.WriteAllTextAsync(filePath, content, System.Text.Encoding.UTF8);

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
    public static partial class IssueControllerFtpHelpers
    {
        /// <summary>
        /// 使用 SFTP (SSH File Transfer Protocol) 上傳字串內容
        /// </summary>
        /// <param name="eof">檔案結束標記字串（依規格為文字 "EOF" 三個字元，預設 "EOF"；之前版本誤用單一
        /// 控制字元 0x1A，已修正為規格要求的字面文字）</param>
        public static async Task<(bool Success, string ErrorCode, string? ErrorMessage)>
            UploadStringToSftpAsync(
                string host,  //192.168.10.107
                int port, // 22
                string username, // "sftpuser"
                string password, // "REDACTED_CONFIGURE_LOCALLY"
                string remotePath, // "/upload/test.txt"
                string content,
                Logger logger,
                string eof = "EOF",
                CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("host required", nameof(host));
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username required", nameof(username));
            if (string.IsNullOrWhiteSpace(remotePath))
                throw new ArgumentException("remotePath required", nameof(remotePath));

            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = Encoding.UTF8.GetBytes(eof ?? string.Empty);
            var all = new byte[contentBytes.Length + eofBytes.Length];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            Buffer.BlockCopy(eofBytes, 0, all, contentBytes.Length, eofBytes.Length);

            const int maxAttempts = 3;
            int attempt = 0;
            var delayMs = 500;

            while (attempt < maxAttempts)
            {
                attempt++;

                // ✅ 明確指定返回類型
                return await Task.Run<(bool Success, string ErrorCode, string? ErrorMessage)>(async () =>
                {
                    try
                    {
                        logger?.Info("SFTP 上傳嘗試 {0}/{1} 到 {2}:{3}", attempt, maxAttempts, host, port);

                        using (var client = new SftpClient(host, port, username, password))
                        {
                            client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);
                            client.OperationTimeout = TimeSpan.FromSeconds(60);

                            ct.ThrowIfCancellationRequested();

                            client.Connect();
                            logger?.Info("✅ SFTP 連線成功 (嘗試 {0})", attempt);

                            var directory = System.IO.Path.GetDirectoryName(remotePath)?.Replace('\\', '/');
                            if (!string.IsNullOrEmpty(directory))
                            {
                                CreateSftpDirectory(client, directory, logger);
                            }

                            ct.ThrowIfCancellationRequested();

                            using (var stream = new System.IO.MemoryStream(all))
                            {
                                client.UploadFile(stream, remotePath, true);
                            }

                            client.Disconnect();
                            logger?.Info("✅ SFTP 上傳成功：{0} (嘗試 {1})", remotePath, attempt);

                            return (true, "0000", null);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        logger?.Warn("⏱️ SFTP 上傳被取消 (嘗試 {0})", attempt);
                        return (false, "S004", "Operation cancelled");
                    }
                    catch (Renci.SshNet.Common.SshAuthenticationException ex)
                    {
                        logger?.Error(ex, "❌ SFTP 認證失敗 (嘗試 {0})", attempt);
                        return (false, "S001", "Authentication failed");
                    }
                    catch (Renci.SshNet.Common.SshConnectionException ex)
                    {
                        logger?.Error(ex, "❌ SFTP 連線失敗 (嘗試 {0})", attempt);
                        if (attempt < maxAttempts)
                        {
                            await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                            return await UploadStringToSftpAsyncRetry(host, port, username, password, remotePath, all, logger, attempt, delayMs, maxAttempts, ct);
                        }
                        return (false, "S002", "Connection failed");
                    }
                    catch (Exception ex)
                    {
                        logger?.Error(ex, "❌ SFTP 上傳發生錯誤 (嘗試 {0})", attempt);
                        if (attempt < maxAttempts)
                        {
                            await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                            return await UploadStringToSftpAsyncRetry(host, port, username, password, remotePath, all, logger, attempt, delayMs, maxAttempts, ct);
                        }
                        return (false, "S003", ex.Message);
                    }
                }, ct);
            }

            return (false, "S999", "Unknown error");
        }

        /// <summary>
        /// SFTP 上傳重試輔助方法
        /// </summary>
        private static async Task<(bool Success, string ErrorCode, string? ErrorMessage)>
            UploadStringToSftpAsyncRetry(
                string host,
                int port,
                string username,
                string password,
                string remotePath,
                byte[] all,
                Logger logger,
                int currentAttempt,
                int delayMs,
                int maxAttempts,
                CancellationToken ct)
        {
            int attempt = currentAttempt;

            while (attempt < maxAttempts)
            {
                attempt++;

                try
                {
                    logger?.Info("SFTP 上傳嘗試 {0}/{1} 到 {2}:{3}", attempt, maxAttempts, host, port);

                    using (var client = new SftpClient(host, port, username, password))
                    {
                        client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);
                        client.OperationTimeout = TimeSpan.FromSeconds(60);

                        ct.ThrowIfCancellationRequested();

                        client.Connect();
                        logger?.Info("✅ SFTP 連線成功 (嘗試 {0})", attempt);

                        var directory = System.IO.Path.GetDirectoryName(remotePath)?.Replace('\\', '/');
                        if (!string.IsNullOrEmpty(directory))
                        {
                            CreateSftpDirectory(client, directory, logger);
                        }

                        ct.ThrowIfCancellationRequested();

                        using (var stream = new System.IO.MemoryStream(all))
                        {
                            client.UploadFile(stream, remotePath, true);
                        }

                        client.Disconnect();
                        logger?.Info("✅ SFTP 上傳成功：{0} (嘗試 {1})", remotePath, attempt);

                        return (true, "0000", null);
                    }
                }
                catch (OperationCanceledException)
                {
                    logger?.Warn("⏱️ SFTP 上傳被取消 (嘗試 {0})", attempt);
                    return (false, "S004", "Operation cancelled");
                }
                catch (Renci.SshNet.Common.SshAuthenticationException ex)
                {
                    logger?.Error(ex, "❌ SFTP 認證失敗 (嘗試 {0})", attempt);
                    return (false, "S001", "Authentication failed");
                }
                catch (Renci.SshNet.Common.SshConnectionException ex)
                {
                    logger?.Error(ex, "❌ SFTP 連線失敗 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "S002", "Connection failed");
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "❌ SFTP 上傳發生錯誤 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "S003", ex.Message);
                }
            }

            return (false, "S999", "Unknown error");
        }

        /// <summary>
        /// 使用 SFTP 上傳二進位內容（例如 EC01-08 共用資料檔打包成的 zip）。與
        /// <see cref="UploadStringToSftpAsync"/> 不同，這裡不會在內容後方附加 0x1A（EOF）結尾字元
        /// ——那個慣例是給票交所固定寬度文字檔規格用的，對 zip 這類二進位格式直接附加會把檔案弄壞。
        /// </summary>
        public static async Task<(bool Success, string ErrorCode, string? ErrorMessage)>
            UploadBytesToSftpAsync(
                string host,
                int port,
                string username,
                string password,
                string remotePath,
                byte[] content,
                Logger logger,
                CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("host required", nameof(host));
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username required", nameof(username));
            if (string.IsNullOrWhiteSpace(remotePath))
                throw new ArgumentException("remotePath required", nameof(remotePath));
            if (content == null)
                throw new ArgumentException("content required", nameof(content));

            const int maxAttempts = 3;
            var delayMs = 500;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    return await Task.Run<(bool Success, string ErrorCode, string? ErrorMessage)>(() =>
                    {
                        logger?.Info("SFTP (binary) 上傳嘗試 {0}/{1} 到 {2}:{3}", attempt, maxAttempts, host, port);

                        using (var client = new SftpClient(host, port, username, password))
                        {
                            client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);
                            client.OperationTimeout = TimeSpan.FromSeconds(60);

                            ct.ThrowIfCancellationRequested();

                            client.Connect();
                            logger?.Info("✅ SFTP 連線成功 (嘗試 {0})", attempt);

                            var directory = System.IO.Path.GetDirectoryName(remotePath)?.Replace('\\', '/');
                            if (!string.IsNullOrEmpty(directory))
                            {
                                CreateSftpDirectory(client, directory, logger);
                            }

                            ct.ThrowIfCancellationRequested();

                            using (var stream = new System.IO.MemoryStream(content))
                            {
                                client.UploadFile(stream, remotePath, true);
                            }

                            client.Disconnect();
                            logger?.Info("✅ SFTP (binary) 上傳成功：{0} (嘗試 {1}, {2} bytes)", remotePath, attempt, content.Length);

                            return (true, "0000", (string?)null);
                        }
                    }, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    logger?.Warn("⏱️ SFTP (binary) 上傳被取消 (嘗試 {0})", attempt);
                    return (false, "S004", "Operation cancelled");
                }
                catch (Renci.SshNet.Common.SshAuthenticationException ex)
                {
                    logger?.Error(ex, "❌ SFTP (binary) 認證失敗 (嘗試 {0})", attempt);
                    return (false, "S001", "Authentication failed");
                }
                catch (Renci.SshNet.Common.SshConnectionException ex)
                {
                    logger?.Error(ex, "❌ SFTP (binary) 連線失敗 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "S002", "Connection failed");
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "❌ SFTP (binary) 上傳發生錯誤 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "S003", ex.Message);
                }
            }

            return (false, "S999", "Unknown error");
        }

        /// <summary>
        /// 使用 SFTP 下載二進位內容(例如 EC01-08 共用資料檔打包成的 zip)。與既有的
        /// <see cref="ReadStringFromSftpAsync"/> 不同，這裡不會把下載到的 byte 內容用 Encoding
        /// 文字解碼--zip 這類二進位格式用文字解碼會把內容弄壞，呼叫端應直接拿 byte[] 使用(例如
        /// 傳給 <see cref="System.IO.Compression.ZipArchive"/> 解壓縮)。重試邏輯比照既有的
        /// <see cref="UploadBytesToSftpAsync"/>(3 次重試)，而不是 <see cref="ReadStringFromSftpAsync"/>
        /// 目前沒有重試的作法。
        /// </summary>
        public static async Task<(bool Success, byte[]? Content, string ErrorCode, string? ErrorMessage)>
            DownloadBytesFromSftpAsync(
                string host,
                int port,
                string username,
                string password,
                string remotePath,
                Logger logger,
                CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("host required", nameof(host));
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username required", nameof(username));
            if (string.IsNullOrWhiteSpace(remotePath))
                throw new ArgumentException("remotePath required", nameof(remotePath));

            const int maxAttempts = 3;
            var delayMs = 500;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    return await Task.Run<(bool Success, byte[]? Content, string ErrorCode, string? ErrorMessage)>(() =>
                    {
                        logger?.Info("SFTP (binary) 下載嘗試 {0}/{1} 到 {2}:{3}", attempt, maxAttempts, host, port);

                        using (var client = new SftpClient(host, port, username, password))
                        {
                            client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);
                            client.OperationTimeout = TimeSpan.FromSeconds(60);

                            ct.ThrowIfCancellationRequested();

                            client.Connect();
                            logger?.Info("SFTP 連線成功 (嘗試 {0})", attempt);

                            ct.ThrowIfCancellationRequested();

                            using (var stream = new System.IO.MemoryStream())
                            {
                                client.DownloadFile(remotePath, stream);
                                var bytes = stream.ToArray();

                                client.Disconnect();
                                logger?.Info("SFTP (binary) 下載成功：{0} (嘗試 {1}, {2} bytes)", remotePath, attempt, bytes.Length);

                                return (true, bytes, "0000", (string?)null);
                            }
                        }
                    }, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    logger?.Warn("SFTP (binary) 下載被取消 (嘗試 {0})", attempt);
                    return (false, null, "S004", "Operation cancelled");
                }
                catch (Renci.SshNet.Common.SshAuthenticationException ex)
                {
                    logger?.Error(ex, "SFTP (binary) 認證失敗 (嘗試 {0})", attempt);
                    return (false, null, "S001", "Authentication failed");
                }
                catch (Renci.SshNet.Common.SftpPathNotFoundException ex)
                {
                    logger?.Error(ex, "SFTP (binary) 檔案不存在：{0} (嘗試 {1})", remotePath, attempt);
                    return (false, null, "S005", "File not found");
                }
                catch (Renci.SshNet.Common.SshConnectionException ex)
                {
                    logger?.Error(ex, "SFTP (binary) 連線失敗 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, null, "S002", "Connection failed");
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "SFTP (binary) 下載發生錯誤 (嘗試 {0})", attempt);
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, null, "S003", ex.Message);
                }
            }

            return (false, null, "S999", "Unknown error");
        }

        /// <summary>
        /// 從 SFTP 伺服器下載檔案內容為字串
        /// </summary>
        public static async Task<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)>
            ReadStringFromSftpAsync(
                string host,
                int port,
                string username,
                string password,
                string remotePath,
                Logger logger,
                Encoding? encoding = null,
                CancellationToken ct = default)
        {
            encoding ??= Encoding.UTF8;

            // ✅ 明確指定返回類型（4 個元素的 Tuple）
            return await Task.Run<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)>(() =>
            {
                try
                {
                    logger?.Info("SFTP 連線到 {0}:{1}", host, port);

                    using (var client = new SftpClient(host, port, username, password))
                    {
                        client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);
                        client.OperationTimeout = TimeSpan.FromSeconds(60);

                        ct.ThrowIfCancellationRequested();

                        client.Connect();
                        logger?.Info("✅ SFTP 連線成功");

                        ct.ThrowIfCancellationRequested();

                        using (var stream = new System.IO.MemoryStream())
                        {
                            client.DownloadFile(remotePath, stream);
                            stream.Position = 0;

                            var content = encoding.GetString(stream.ToArray());
                            logger?.Info("✅ SFTP 下載成功：{0} (bytes={1})", remotePath, stream.Length);

                            client.Disconnect();
                            return (true, content, "0000", null);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    logger?.Warn("⏱️ SFTP 下載被取消");
                    return (false, null, "S004", "Operation cancelled");
                }
                catch (Renci.SshNet.Common.SshAuthenticationException ex)
                {
                    logger?.Error(ex, "❌ SFTP 認證失敗");
                    return (false, null, "S001", "Authentication failed");
                }
                catch (Renci.SshNet.Common.SftpPathNotFoundException ex)
                {
                    logger?.Error(ex, "❌ SFTP 檔案不存在：{0}", remotePath);
                    return (false, null, "S005", "File not found");
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "❌ SFTP 下載發生錯誤");
                    return (false, null, "S003", ex.Message);
                }
            }, ct);
        }

        /// <summary>
        /// 遞迴建立 SFTP 目錄
        /// </summary>
        private static void CreateSftpDirectory(SftpClient client, string path, Logger logger)
        {
            if (string.IsNullOrEmpty(path) || path == "/" || path == ".")
                return;

            if (client.Exists(path))
            {
                if (client.GetAttributes(path).IsDirectory)
                    return;
            }

            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                CreateSftpDirectory(client, parent, logger);
            }

            try
            {
                client.CreateDirectory(path);
                logger?.Info("📁 建立 SFTP 目錄：{0}", path);
            }
            catch (Renci.SshNet.Common.SftpPermissionDeniedException)
            {
                logger?.Warn("⚠️ 無權限建立目錄：{0}", path);
            }
            catch (Exception ex)
            {
                logger?.Warn(ex, "⚠️ 建立目錄失敗：{0}", path);
            }
        }
    }
}