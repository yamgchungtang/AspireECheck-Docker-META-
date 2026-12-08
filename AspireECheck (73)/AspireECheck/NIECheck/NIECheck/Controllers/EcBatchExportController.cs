using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NIECheck.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NIECheck.Controllers
{
    /// <summary>
    /// EC01-EC08（共用資料檔）批次匯出的手動觸發 API。開發/測試用途：不必等到
    /// <see cref="EcBatchFileExportService"/> 排定的每日時間（appsettings.json 的
    /// "EcBatchExportTimeOfDay"，預設 18:00）才能驗證輸出，呼叫這支 API 可以立即跑一次，
    /// 不影響原本排程本身（排程下一次仍照原訂時間再跑）。產檔完成後，另外提供
    /// <see cref="ZipAndUploadToSftp"/> 把輸出目錄裡現有的檔案打包成 zip 並上傳 SFTP，兩支 API 是分開的
    /// 步驟（產檔跟打包/上傳各自用自己的鎖，互不阻擋），不是自動連在一起跑。
    /// </summary>
    /// <remarks>
    /// 這個 Controller 只是薄薄一層轉接：實際的匯出邏輯（含「排程與手動觸發互斥，不會同時跑」的
    /// 保護）都在 <see cref="EcBatchFileExportService.RunNowAsync"/>，這裡注入的是 Program.cs 用
    /// AddSingleton + 轉接到 AddHostedService 註冊的「同一個」執行中實例（不是另外建立一個新的
    /// EcBatchFileExportService）。
    /// <para>
    /// <strong>本次新增、尚未向使用者確認的假設</strong>：沒有加 [Authorize] 或其他權限檢查，與同
    /// 目錄下 Ec01BankDetailsController 等 CRUD controller 目前的作法一致（這個專案目前沒有任何
    /// controller 加 [Authorize]）。<see cref="RunNow"/> 會實際覆寫本機輸出目錄裡的 EC01-08 正式批次檔，
    /// <see cref="ZipAndUploadToSftp"/> 更會把打包後的檔案送到外部的 SFTP 伺服器（使用 appsettings.json
    /// 裡明文儲存的 "CenterSFTPPassword"），風險比單純的 CRUD controller 更高。之後要正式對外開放或
    /// 部署到正式環境前，應該重新考慮是否需要限制呼叫者。
    /// </para>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class EcBatchExportController : ControllerBase
    {
        private readonly EcBatchFileExportService _exportService;
        private readonly ILogger<EcBatchExportController> _logger;

        public EcBatchExportController(EcBatchFileExportService exportService, ILogger<EcBatchExportController> logger)
        {
            _exportService = exportService;
            _logger = logger;
        }

        /// <summary>
        /// 立即執行一次 EC01-08 共用資料檔匯出，不等排定的每日時間。已有另一次匯出（排程或手動）
        /// 正在執行中時回傳 409，不會重疊執行。
        /// </summary>
        /// <remarks> POST: api/EcBatchExport/RunNow </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(IEnumerable<EcBatchExportFileResult>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RunNow(CancellationToken ct)
        {
            var (started, results) = await _exportService.RunNowAsync(ct);
            if (!started)
            {
                return Conflict(new { error = "已有一次匯出正在執行中，請稍後再試。" });
            }

            _logger.LogInformation("EcBatchExportController：手動觸發匯出完成，共 {Count} 個檔案。", results.Count);
            return Ok(results.Select(r => new EcBatchExportFileResult
            {
                FileName = r.FileName,
                Success = r.Success,
            }));
        }

        /// <summary>
        /// 將目前本機輸出目錄裡已產出的 EC01-08 檔案打包成 eCHECK_CommonData_UTF8.zip，再透過 SFTP
        /// 上傳到 appsettings.json 設定的中心伺服器（"CenterSFTPServer"/"CenterSFTPUsername"/
        /// "CenterSFTPPassword"）。呼叫前通常要先呼叫過 <see cref="RunNow"/>，否則輸出目錄可能還
        /// 沒有任何檔案可打包。已有另一次打包/上傳正在執行中時回傳 409，不會重疊執行。
        /// </summary>
        /// <param name="remoteDirectory">
        /// 選填：SFTP 上要放置 zip 檔的目錄；不帶則放在 SFTP 使用者的根目錄。
        /// </param>
        /// <remarks> POST: api/EcBatchExport/ZipAndUploadToSftp </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(EcBatchExportZipUploadResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(EcBatchExportZipUploadResult), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ZipAndUploadToSftp(CancellationToken ct, [FromQuery] string? remoteDirectory = null)
        {
            var (started, zipSuccess, uploadSuccess, errorMessage, remotePath) =
                await _exportService.ZipAndUploadToSftpAsync(ct, remoteDirectory);

            if (!started)
            {
                return Conflict(new { error = errorMessage ?? "已有一次打包/上傳正在執行中，請稍後再試。" });
            }

            var result = new EcBatchExportZipUploadResult
            {
                ZipSuccess = zipSuccess,
                UploadSuccess = uploadSuccess,
                ErrorMessage = errorMessage,
                RemotePath = remotePath,
            };

            if (!zipSuccess || !uploadSuccess)
            {
                _logger.LogWarning("EcBatchExportController：打包/上傳未完全成功：{ErrorMessage}", errorMessage);
                return StatusCode(StatusCodes.Status500InternalServerError, result);
            }

            _logger.LogInformation("EcBatchExportController：已打包並上傳至 SFTP：{RemotePath}", remotePath);
            return Ok(result);
        }
    }

    /// <summary> <see cref="EcBatchExportController.RunNow"/> 回傳清單中，單一檔案的產製結果。 </summary>
    public class EcBatchExportFileResult
    {
        public string FileName { get; set; } = "";
        public bool Success { get; set; }
    }

    /// <summary> <see cref="EcBatchExportController.ZipAndUploadToSftp"/> 的回應內容。 </summary>
    public class EcBatchExportZipUploadResult
    {
        /// <summary> 本機打包成 zip 是否成功（不代表上傳也成功）。 </summary>
        public bool ZipSuccess { get; set; }
        /// <summary> SFTP 上傳是否成功。 </summary>
        public bool UploadSuccess { get; set; }
        /// <summary> 打包或上傳失敗時的錯誤說明；兩者都成功時為 null。 </summary>
        public string? ErrorMessage { get; set; }
        /// <summary> 上傳成功時，zip 檔在 SFTP 伺服器上的完整路徑/檔名。 </summary>
        public string? RemotePath { get; set; }
    }
}
