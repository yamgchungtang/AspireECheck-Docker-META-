using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NIBankECheck.Common
{
    /// <summary>
    /// 從 SFTP 下載 eCHECK_CommonData_UTF8.zip（V4 規格「共用資料檔」EC01-EC08，見
    /// NIECheck/NIECheck/Common/EcBatchFileExportService.cs 的 ZipAndUploadToSftpAsync 是產生/上傳
    /// 這份 zip 的那一端），解壓縮、解析每個 EC0x 檔案，清空 Identity_DbContext 對應資料表後整批寫入。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 下載二進位內容用 <see cref="IssueControllerFtpHelpers.DownloadBytesFromSftpAsync"/>（新增，
    /// 比照既有 <see cref="IssueControllerFtpHelpers.UploadBytesToSftpAsync"/> 的 3 次重試邏輯；既有的
    /// <see cref="IssueControllerFtpHelpers.ReadStringFromSftpAsync"/> 會把內容用 Encoding 文字解碼，
    /// 對 zip 這種二進位格式會把內容弄壞，不能沿用）。
    /// </para>
    /// <para>
    /// 解析每個 EC0x 檔案用新增的 <see cref="EcBatchFileReader.ParseEcFile{T}"/>（與既有的
    /// <see cref="EcBatchFileWriter.BuildEcFile"/> 對應），直接解析成 DB 版本的衍生類別
    /// （例如 <see cref="Ec01BankDetailDB"/>），解析完的物件可以直接 AddRange 寫入 EF Core，不需要
    /// 額外的手動屬性對應。
    /// </para>
    /// <para>
    /// 「清空舊內容再寫入」用 EF Core 7+ 的 <c>ExecuteDeleteAsync</c>（本專案 EF Core 版本 10.0.9，
    /// 有支援）直接在資料庫端執行刪除，不經過變更追蹤——這 8 張表都是查表用的參照資料（銀行代號、
    /// 分行代號、手續費代號等），目前沒有發現其他資料表對它們設定外鍵約束。
    /// </para>
    /// <para>
    /// 8 個檔案各自獨立 try/catch：單一檔案解析或寫入失敗不會擋住其餘檔案繼續匯入，與既有
    /// EcBatchFileExportService.RunNowAsync「個別產檔邏輯各自 try/catch，互不影響」的既有慣例一致。
    /// </para>
    /// <para>
    /// 刻意不對 EC06 的筆數做任何業務邏輯層級的驗證：EC06 產檔端目前會跳過交換區碼 01、03（規格書
    /// 附錄文字與欄寬定義互相矛盾，正式名稱待確認，見 EcBatchFileExportService.GenerateEc06Async），
    /// 匯入端只管「這個檔案實際有幾筆就寫幾筆」，不會因為筆數比某個預期值少就視為錯誤或警告。
    /// </para>
    /// </remarks>
    public class EcCommonDataImportService
    {
        private readonly Identity_DbContext _context;
        private readonly IConfiguration _config;
        private readonly ILogger<EcCommonDataImportService> _logger;

        /// <summary>
        /// EC01-08 共用資料檔打包後的 zip 檔名，與 NIECheck 端的
        /// EcBatchFileExportService.CommonDataZipFileName 相同（規格書 P.240：8 個檔案統一打包成這個
        /// 檔名，無日期戳）。
        /// </summary>
        internal const string CommonDataZipFileName = "eCHECK_CommonData_UTF8.zip";

        public EcCommonDataImportService(Identity_DbContext context, IConfiguration config, ILogger<EcCommonDataImportService> logger)
        {
            _context = context;
            _config = config;
            _logger = logger;
        }

        /// <summary>
        /// SFTP 連線設定（appsettings.json 的 "CenterSFTPServer"/"CenterSFTPUsername"/
        /// "CenterSFTPPassword"，與 NIECheck 端上傳這份 zip 時使用的同一組設定值）。Port 沿用既有
        /// 呼叫端慣例固定為 22——appsettings.json 目前沒有提供個別的 Port 設定。
        /// </summary>
        private (string Host, int Port, string Username, string Password) GetSftpSettings()
        {
            return (
                _config["CenterSFTPServer"] ?? string.Empty,
                22,
                _config["CenterSFTPUsername"] ?? string.Empty,
                _config["CenterSFTPPassword"] ?? string.Empty);
        }

        /// <summary>
        /// 執行一次完整匯入：下載 → 解壓縮 → 逐一解析/清空/寫入 EC01-08。任何一步失敗都會回報在
        /// 回傳結果裡，不會丟出例外給呼叫端（呼叫端是 Controller，統一用回傳結果決定要回 200 還是
        /// 500，與既有 EcBatchExportController/ZipAndUploadToSftp 的作法一致）。
        /// </summary>
        public async Task<EcCommonDataImportResult> ImportFromSftpAsync(CancellationToken ct)
        {
            var result = new EcCommonDataImportResult();

            var (host, port, username, password) = GetSftpSettings();
            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username))
            {
                result.ErrorMessage = "appsettings.json 缺少 CenterSFTPServer/CenterSFTPUsername 設定。";
                _logger.LogError("EcCommonDataImportService：{Error}", result.ErrorMessage);
                return result;
            }

            var sftpLogger = NLog.LogManager.GetCurrentClassLogger();
            var (downloadSuccess, zipBytes, errorCode, errorMessage) = await IssueControllerFtpHelpers.DownloadBytesFromSftpAsync(
                host: host,
                port: port,
                username: username,
                password: password,
                remotePath: CommonDataZipFileName,
                logger: sftpLogger,
                ct: ct);

            if (!downloadSuccess || zipBytes == null)
            {
                result.ErrorMessage = $"下載 {CommonDataZipFileName} 失敗：{errorCode} - {errorMessage}";
                _logger.LogError("EcCommonDataImportService：{Error}", result.ErrorMessage);
                return result;
            }

            result.DownloadSuccess = true;
            _logger.LogInformation("EcCommonDataImportService：{ZipFileName} 下載完成，{ByteCount} bytes。", CommonDataZipFileName, zipBytes.Length);

            Dictionary<string, byte[]> entries;
            try
            {
                entries = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                using var zipStream = new MemoryStream(zipBytes);
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);
                foreach (var entry in archive.Entries)
                {
                    using var entryStream = entry.Open();
                    using var ms = new MemoryStream();
                    await entryStream.CopyToAsync(ms, ct);
                    entries[entry.Name] = ms.ToArray();
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"解壓縮 {CommonDataZipFileName} 失敗：{ex.Message}";
                _logger.LogError(ex, "EcCommonDataImportService：{Error}", result.ErrorMessage);
                return result;
            }

            result.UnzipSuccess = true;
            _logger.LogInformation("EcCommonDataImportService：解壓縮完成，共 {Count} 個檔案。", entries.Count);

            await ImportOneAsync(entries, "bgbk.txt", "EC01", Ec01Fields, () => _context.Ec01BankDetails, result, ct);
            await ImportOneAsync(entries, "bkbr.txt", "EC02", Ec02Fields, () => _context.Ec02BranchDetails, result, ct);
            await ImportOneAsync(entries, "feecode.txt", "EC03", Ec03Fields, () => _context.Ec03FeeCodeDetails, result, ct);
            await ImportOneAsync(entries, "txnerrorcode.txt", "EC04", Ec04Fields, () => _context.Ec04ErrorCodeDetails, result, ct);
            await ImportOneAsync(entries, "purposecode.txt", "EC05", Ec05Fields, () => _context.Ec05PurposeCodeDetails, result, ct);
            await ImportOneAsync(entries, "exchcode.txt", "EC06", Ec06Fields, () => _context.Ec06ExchangeZoneDetails, result, ct);
            await ImportOneAsync(entries, "citycode.txt", "EC07", Ec07Fields, () => _context.Ec07CityCodeDetails, result, ct);
            await ImportOneAsync(entries, "member.txt", "EC08", Ec08Fields, () => _context.Ec08MemberDetails, result, ct);

            return result;
        }

        // 欄位順序必須與 NIECheckCommon.Common.EcCommonDataModels.cs 內對應 Ec0XDetail 類別的屬性宣告
        // 順序完全一致（即 EcCommonDataGenerators 產檔時實際使用的順序）——這是
        // EcBatchFileReader.ParseEcFile 解析定寬記錄時唯一的依據，不會也不應該用反射自動推斷。
        private static readonly string[] Ec01Fields = { "BankCode", "BankName", "ActivateDate", "DeactivateDate" };
        private static readonly string[] Ec02Fields = { "BranchCode", "HeadBankCode", "BranchShortName", "ActivateDate", "DeactivateDate", "ExchangeZoneCode", "CityCode", "SyncWithHeadBank" };
        private static readonly string[] Ec03Fields = { "FeeCode", "ItemName", "IssuerFeeSign", "IssuerFee", "DiscountIssuerFeeSign", "DiscountIssuerFee", "ReceiverFeeSign", "ReceiverFee", "DiscountReceiverFeeSign", "DiscountReceiverFee", "ClearingFeeSign", "ClearingFee", "DiscountClearingFeeSign", "DiscountClearingFee", "ActivateDate", "Remark" };
        private static readonly string[] Ec04Fields = { "TxCategoryCode", "StatusCode", "TxErrorCode", "Description" };
        private static readonly string[] Ec05Fields = { "PurposeCode", "PurposeName" };
        private static readonly string[] Ec06Fields = { "ExchangeZoneCode", "ExchangeZoneName" };
        private static readonly string[] Ec07Fields = { "CityCode", "CityName" };
        private static readonly string[] Ec08Fields = { "MemberCode", "MemberName", "MemberTaxId", "ActivateDate", "DeactivateDate" };

        /// <summary>
        /// 單一 EC0x 檔案的「解析 → 清空舊資料 → 整批寫入」，失敗只記錄在這個檔案自己的結果裡，
        /// 不丟例外給呼叫端，讓其餘檔案可以繼續匯入（見本類別的 remarks 說明）。
        /// </summary>
        private async Task ImportOneAsync<TDb>(
            Dictionary<string, byte[]> entries,
            string fileName,
            string dataCode,
            string[] fieldOrder,
            Func<DbSet<TDb>> dbSetAccessor,
            EcCommonDataImportResult result,
            CancellationToken ct)
            where TDb : class, new()
        {
            if (!entries.TryGetValue(fileName, out var bytes))
            {
                result.FileResults.Add(new EcCommonDataImportFileResult
                {
                    DataCode = dataCode,
                    FileName = fileName,
                    Success = false,
                    ErrorMessage = "zip 內找不到此檔案。",
                });
                _logger.LogWarning("EcCommonDataImportService：zip 內找不到 {FileName}（{DataCode}）。", fileName, dataCode);
                return;
            }

            try
            {
                var (details, declaredCount, warning) = EcBatchFileReader.ParseEcFile<TDb>(bytes, dataCode, fieldOrder);
                if (warning != null)
                {
                    _logger.LogWarning("EcCommonDataImportService：{Warning}", warning);
                }

                var dbSet = dbSetAccessor();
                await dbSet.ExecuteDeleteAsync(ct);
                if (details.Count > 0)
                {
                    await dbSet.AddRangeAsync(details, ct);
                }
                await _context.SaveChangesAsync(ct);

                result.FileResults.Add(new EcCommonDataImportFileResult
                {
                    DataCode = dataCode,
                    FileName = fileName,
                    Success = true,
                    RowCount = details.Count,
                    Warning = warning,
                });
                _logger.LogInformation("EcCommonDataImportService：{DataCode}（{FileName}）匯入完成，共 {Count} 筆。", dataCode, fileName, details.Count);
            }
            catch (Exception ex)
            {
                // BUG FIX (2026-10-29): this class's own remarks claim "單一檔案失敗不會擋住其餘檔案
                // 繼續匯入" (one file's failure shouldn't block the rest), but that wasn't actually
                // true - every file shares the same _context instance (injected once per service
                // instance/request), and a failed SaveChangesAsync does NOT roll back the change
                // tracker: the rows this file just AddRangeAsync'd stay tracked as Added. The NEXT
                // file's SaveChangesAsync call (on the same _context) then tries to re-save THOSE
                // leftover rows too, on top of its own - so one bad file was silently cascading into
                // failing every file after it, even when their own data was perfectly fine. Observed
                // exactly this: EC06 failed (a real data/schema issue - a still-unmigrated composite
                // unique index), then EC07 and EC08 both failed right after with the same generic
                // "error occurred while saving the entity changes", even though neither import's own
                // data had anything wrong with it. ChangeTracker.Clear() (EF Core 7+) drops every
                // tracked entity - including this file's own now-abandoned Added rows - so the next
                // file starts from a clean slate and the per-file isolation this class already claims
                // to have actually holds.
                _context.ChangeTracker.Clear();

                result.FileResults.Add(new EcCommonDataImportFileResult
                {
                    DataCode = dataCode,
                    FileName = fileName,
                    Success = false,
                    ErrorMessage = ex.Message,
                });
                _logger.LogError(ex, "EcCommonDataImportService：{DataCode}（{FileName}）匯入失敗。", dataCode, fileName);
            }
        }
        /// <summary>
        /// 用 Ec02BranchDetails（EC02，分行代碼檔，通常是剛從 SFTP 匯入的最新版本，見
        /// <see cref="ImportFromSftpAsync"/>，但這個方法本身只讀目前資料庫裡現有的內容，不會自己重新
        /// 下載/匯入）更新 BankInfoDB 的 Code／Name／BankPlace 三個欄位：Code 對應 BranchCode（7 碼，
        /// 兩者本來就是同一個數值，只是 BankInfoDB.Code 是字串、Ec02BranchDetails.BranchCode 是 long，
        /// 見 SeedEc02Async 原本「反方向」推導的註解）；Name 對應 BranchShortName；BankPlace 對應
        /// CityCode（5 碼縣市代碼，兩者本來就是同一個值，EC02 產檔時的 ExchangeZoneCode 是從
        /// bankPlace 另外轉換出來的衍生值，這裡不需要、也無法從 ExchangeZoneCode 反推回
        /// bankPlace——轉換本身是多對一，不可逆）。以 Code 為自然鍵：BankInfoDB 裡已有
        /// 該 Code 就更新，沒有就新增一筆（只設定這 3 個欄位，其餘欄位如
        /// MobileIP／bankTel／listAliasDB 留給呼叫端或既有維護畫面補）。
        /// </summary>
        /// <remarks>
        /// <para>
        /// CityCode 為 0 時（EC02 產檔時 bankPlace 空白或轉換失敗的既有慣例，見 SeedEc02Async 的
        /// 說明）視為「這筆 EC02 沒有有效的縣市資料」，不會寫入假的 "00000"：更新既有
        /// BankInfoDB 列時保留原有 bankPlace 不動，新增列時 bankPlace 留 null。
        /// </para>
        /// <para>
        /// BankInfoDB.Code 沒有唯一索引（既有 SeedEc02Async 的註解已指出清冊裡可能有重複 Code），
        /// 若恰好有多筆相同 Code，比照既有慣例只取第一筆更新，其餘重複列不動、不刪除。
        /// </para>
        /// <para>
        /// 純粹的 upsert：只更新/新增，不會因為某個 Code 不在目前的 Ec02BranchDetails 裡就刪除對應的
        /// BankInfoDB 列（例如分行已停用但尚未從 EC02 移除，或反過來），刪除留給使用者另外決定。
        /// </para>
        /// </remarks>
        public async Task<EcBankInfoSyncResult> SyncBankInfoFromEc02Async(CancellationToken ct)
        {
            var result = new EcBankInfoSyncResult();

            var branches = await _context.Ec02BranchDetails.AsNoTracking().OrderBy(e => e.BranchCode).ToListAsync(ct);
            result.TotalBranches = branches.Count;

            if (branches.Count == 0)
            {
                result.ErrorMessage = "Ec02BranchDetails 目前沒有任何資料，請先匯入 EC02（例如先呼叫 ImportFromSftp）。";
                _logger.LogWarning("EcCommonDataImportService：{Error}", result.ErrorMessage);
                return result;
            }

            try
            {
                var existingBanks = await _context.BankInfoDBs.ToListAsync(ct);
                var byCode = existingBanks
                    .Where(b => !string.IsNullOrWhiteSpace(b.Code))
                    .GroupBy(b => b.Code)
                    .ToDictionary(g => g.Key, g => g.First());

                foreach (var branch in branches)
                {
                    string code = branch.BranchCode.ToString("D7");
                    if (code.Length != 7)
                    {
                        result.Skipped++;
                        result.SkippedDetails.Add($"BranchCode={branch.BranchCode}：轉成字串後長度不是 7 碼（{code}），略過。");
                        continue;
                    }

                    string name = branch.BranchShortName ?? "";
                    string? bankPlace = branch.CityCode > 0 ? branch.CityCode.ToString("D5") : null;

                    if (byCode.TryGetValue(code, out var existingBank))
                    {
                        existingBank.Name = name;
                        if (bankPlace != null)
                        {
                            existingBank.bankPlace = bankPlace;
                        }
                        result.Updated++;
                    }
                    else
                    {
                        var newBank = new BankInfoDB
                        {
                            Code = code,
                            Name = name,
                            bankPlace = bankPlace,
                        };
                        _context.BankInfoDBs.Add(newBank);
                        result.Inserted++;
                    }
                }

                await _context.SaveChangesAsync(ct);
                result.Success = true;
                _logger.LogInformation(
                    "EcCommonDataImportService：BankInfoDB 同步完成，共 {Total} 筆 EC02，更新 {Updated} 筆、新增 {Inserted} 筆、略過 {Skipped} 筆。",
                    result.TotalBranches, result.Updated, result.Inserted, result.Skipped);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "EcCommonDataImportService：BankInfoDB 同步失敗。");
            }

            return result;
        }
    }

    /// <summary> <see cref="EcCommonDataImportService.SyncBankInfoFromEc02Async"/> 的回傳結果。 </summary>
    public class EcBankInfoSyncResult
    {
        public bool Success { get; set; }
        /// <summary> Ec02BranchDetails 目前的總筆數（本次要同步的來源筆數）。 </summary>
        public int TotalBranches { get; set; }
        /// <summary> 更新了既有 BankInfoDB 列的筆數。 </summary>
        public int Updated { get; set; }
        /// <summary> 新增 BankInfoDB 列的筆數。 </summary>
        public int Inserted { get; set; }
        /// <summary> 略過（例如 BranchCode 格式異常）的筆數。 </summary>
        public int Skipped { get; set; }
        /// <summary> 每一筆被略過的原因說明。 </summary>
        public List<string> SkippedDetails { get; set; } = new();
        /// <summary> 整批失敗時的錯誤說明；成功時為 null。 </summary>
        public string? ErrorMessage { get; set; }
    }

    /// <summary> <see cref="EcCommonDataImportService.ImportFromSftpAsync"/> 的整體回傳結果。 </summary>
    public class EcCommonDataImportResult
    {
        /// <summary> SFTP 下載是否成功。 </summary>
        public bool DownloadSuccess { get; set; }
        /// <summary> zip 解壓縮是否成功。 </summary>
        public bool UnzipSuccess { get; set; }
        /// <summary> 下載或解壓縮這類「整批」層級失敗時的錯誤說明；兩者都成功時為 null。 </summary>
        public string? ErrorMessage { get; set; }
        /// <summary> 8 個 EC0x 檔案各自的匯入結果（只有下載+解壓縮都成功才會有內容）。 </summary>
        public List<EcCommonDataImportFileResult> FileResults { get; set; } = new();
    }

    /// <summary> 單一 EC0x 檔案的匯入結果。 </summary>
    public class EcCommonDataImportFileResult
    {
        public string DataCode { get; set; } = "";
        public string FileName { get; set; } = "";
        public bool Success { get; set; }
        /// <summary> 成功時：實際寫入的筆數。 </summary>
        public int RowCount { get; set; }
        /// <summary> 控制尾錄宣告筆數與實際明細錄筆數不一致時的警告（不影響 Success）。 </summary>
        public string? Warning { get; set; }
        /// <summary> 失敗時的錯誤說明。 </summary>
        public string? ErrorMessage { get; set; }
    }
}
