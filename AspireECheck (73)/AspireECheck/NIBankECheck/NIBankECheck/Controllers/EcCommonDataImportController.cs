using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NIBankECheck.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// EC01-EC08（共用資料檔）匯入的手動觸發 API：從 SFTP 下載 NIECheck 端打包好的
    /// eCHECK_CommonData_UTF8.zip（見 NIECheck/NIECheck/Common/EcBatchFileExportService.cs 的
    /// ZipAndUploadToSftpAsync），解壓縮、解析後整批寫入本專案的 Identity_DbContext（清空舊內容再寫入
    /// ——見 <see cref="EcCommonDataImportService"/> 的說明）。
    /// </summary>
    /// <remarks>
    /// 這個 Controller 只是薄薄一層轉接，實際邏輯都在 <see cref="EcCommonDataImportService"/>。
    /// <para>
    /// <strong>本次新增、尚未向使用者確認的假設</strong>：沒有加 [Authorize] 或其他權限檢查，與同
    /// 目錄下 Ec01BankDetailsController 等 CRUD controller、以及 NIECheck 端對應的
    /// EcBatchExportController 目前的作法一致。<see cref="ImportFromSftp"/> 會清空並覆寫本機
    /// Identity_DbContext 裡 EC01-08 這 8 張表的全部內容，風險比單純的 CRUD controller 更高，正式
    /// 對外開放或部署到正式環境前應該重新考慮是否需要限制呼叫者。
    /// </para>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class EcCommonDataImportController : ControllerBase
    {
        private readonly EcCommonDataImportService _importService;
        private readonly ILogger<EcCommonDataImportController> _logger;

        public EcCommonDataImportController(EcCommonDataImportService importService, ILogger<EcCommonDataImportController> logger)
        {
            _importService = importService;
            _logger = logger;
        }

        /// <summary>
        /// 立即從 SFTP 下載 eCHECK_CommonData_UTF8.zip 並匯入 EC01-08，清空各表舊內容後整批寫入。
        /// 8 個檔案各自獨立處理：單一檔案失敗不會擋住其餘檔案（見 <see cref="EcCommonDataImportService"/>
        /// 的說明），只要下載或解壓縮這類整批層級失敗，或任一檔案匯入失敗，就回傳 500（結果內容仍會列出
        /// 每個檔案各自的成功/失敗狀態）。
        /// </summary>
        /// <remarks> POST: api/EcCommonDataImport/ImportFromSftp </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(EcCommonDataImportResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(EcCommonDataImportResult), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ImportFromSftp(CancellationToken ct)
        {
            var result = await _importService.ImportFromSftpAsync(ct);

            bool overallSuccess = result.DownloadSuccess
                && result.UnzipSuccess
                && result.FileResults.Count > 0
                && result.FileResults.All(f => f.Success);

            if (!overallSuccess)
            {
                _logger.LogWarning("EcCommonDataImportController：匯入未完全成功：{ErrorMessage}", result.ErrorMessage);
                return StatusCode(StatusCodes.Status500InternalServerError, result);
            }

            _logger.LogInformation("EcCommonDataImportController：匯入完成，共 {Count} 個檔案。", result.FileResults.Count);
            return Ok(result);
        }

        /// <summary>
        /// 用目前資料庫裡的 Ec02BranchDetails（EC02）更新 BankInfoDB 的
        /// Code／Name／BankPlace，既有的 Code 就更新、沒有的就新增（見
        /// <see cref="EcCommonDataImportService.SyncBankInfoFromEc02Async"/> 的說明）。這個端點
        /// 本身不會重新下載/匯入 EC02——如果要用最新的 SFTP 資料
        /// 同步，呼叫前應先呼叫 <see cref="ImportFromSftp"/>。
        /// </summary>
        /// <remarks> POST: api/EcCommonDataImport/SyncBankInfoFromEc02 </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(EcBankInfoSyncResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(EcBankInfoSyncResult), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SyncBankInfoFromEc02(CancellationToken ct)
        {
            var result = await _importService.SyncBankInfoFromEc02Async(ct);
            if (!result.Success)
            {
                _logger.LogWarning("EcCommonDataImportController：BankInfoDB 同步未完全成功：{ErrorMessage}", result.ErrorMessage);
                return StatusCode(StatusCodes.Status500InternalServerError, result);
            }

            _logger.LogInformation("EcCommonDataImportController：BankInfoDB 同步完成，共 {Total} 筆 EC02，更新 {Updated} 筆、新增 {Inserted} 筆、略過 {Skipped} 筆。", result.TotalBranches, result.Updated, result.Inserted, result.Skipped);
            return Ok(result);
        }
    }
}
