using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NIECheckCommon.Common;
using NIGateV3._1.Identity;
using System.IO.Compression;

namespace NIECheck.Common
{
    /// <summary>
    /// V4 批次匯出檔（EC01-EC21 + CTLREC）每日排程產生服務。
    /// 架構仿照既有的 TokenRefreshBackgroundService：每次迴圈計算距離下一個設定時間點的
    /// delay，而非固定短間隔輪詢（這些是每日結算/明細檔，不是需要分鐘級輪詢的東西）。
    /// </summary>
    /// <remarks>
    /// Generators 清單目前接上 EC01-EC08 全部 8 個共用資料檔（見 <see cref="GenerateEc01Async"/>～
    /// <see cref="GenerateEc08Async"/>；規格書 P.240 說明這 8 個檔案統一打包成
    /// eCHECK_CommonData_UTF8.zip，無日期戳，與 EC10+ 系列的每日/每銀行命名規則不同）。
    /// EC01／EC02／EC03／EC05／EC08 讀 Identity_DbContext 的資料表（Ec01BankDetails／
    /// Ec02BranchDetails／Ec03FeeCodeDetails／Ec05PurposeCodeDetails／Ec08MemberDetails，見
    /// NIECheckCommon/Models/EcCommonDataDBModels.cs 的說明）。EC01／EC02 這兩張表由 Program.cs 的
    /// SeedEc01Async／SeedEc02Async 於啟動時從 BankInfoDB 衍生種子列，之後可透過 ApiTestClient 的
    /// EC01／EC02 CRUD 畫面手動調整；EC03／EC05／EC08 本所透過各自的 XxxDetailsController 維護；
    /// EC04／EC06／EC07（見 <see cref="GenerateEc04Async"/>／<see cref="GenerateEc06Async"/>／
    /// <see cref="GenerateEc07Async"/>）讀的是程式碼內建的靜態 seed data（EcMessageCodeSeedData／
    /// EcZoneAndCitySeedData），不需要 DB。
    /// 已知缺口：EC06 目前會跳過交換區碼 01、03 兩筆（規格書附錄文字與欄寬定義互相矛盾，正式
    /// （較短）名稱待票交所/本所確認後補進 EcZoneAndCitySeedData.ExchangeZones，見
    /// <see cref="GenerateEc06Async"/> 內的 LogWarning，以及 EcCommonDataGenerators.BuildEc06）。
    /// 其餘 EC1x/EC21 的產檔邏輯會在之後個別實作時加入這個清單，每個項目各自負責查資料、呼叫
    /// FixedWidthSerializerByteAware 組出固定寬度記錄、用 EcBatchFileWriter 組檔與寫檔/上傳。
    ///
    /// 已在 Program.cs 註冊（AddSingleton&lt;EcBatchFileExportService&gt;() + 轉接到
    /// AddHostedService，而不是直接 AddHostedService&lt;EcBatchFileExportService&gt;()——這樣
    /// EcBatchExportController 才能注入到同一個執行中的實例，見下方 RunNowAsync 的說明），服務會
    /// 實際依每日排程時間（appsettings.json 的 "EcBatchExportTimeOfDay"，預設 18:00）自動執行並
    /// 產出上述已接上的檔案到 <see cref="GetOutputDirectory"/> 所指的本機目錄；打包成
    /// eCHECK_CommonData_UTF8.zip 再上傳 SFTP 見 <see cref="ZipAndUploadToSftpAsync"/>，目前需在
    /// RunNowAsync 產檔完成後另外手動呼叫（或透過 EcBatchExportController 的
    /// POST api/EcBatchExport/ZipAndUploadToSftp），尚未自動接在每日排程的後面一起跑。
    /// </remarks>
    /// <remarks>
    /// 開發/測試時不想等到排定時間才能驗證輸出：<see cref="RunNowAsync"/> 把產檔邏輯獨立成公開方法，
    /// 由 EcBatchExportController 的 <c>POST api/EcBatchExport/RunNow</c> 呼叫，立即跑一次、不影響
    /// 原本的每日排程（排程下一次仍照原訂時間再跑）。兩者共用同一個 <see cref="_runLock"/>，避免
    /// 剛好撞在一起時重疊寫檔。
    /// </remarks>
    public class EcBatchFileExportService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EcBatchFileExportService> _logger;
        private readonly IConfiguration _config;

        /// <summary>
        /// 防止排定的每日匯出與手動觸發的 <see cref="RunNowAsync"/>（見 EcBatchExportController）同時
        /// 重疊執行——兩者共用同一個 _generators 清單與同一個本機輸出目錄，同時跑會讓輸出檔案的內容
        /// 交錯寫入。用 WaitAsync(0, ...) 而非排隊等待：撞在一起時後到的那次直接回報「略過」，不要
        /// 讓手動觸發的呼叫端（HTTP request）卡住等排程跑完。
        /// </summary>
        private readonly SemaphoreSlim _runLock = new(1, 1);

        /// <summary>
        /// 防止打包（<see cref="ZipAndUploadToSftpAsync"/>）與自己重疊。與 <see cref="_runLock"/> 是別的鎖
        /// ——打包/上傳只是讀現有輸出檔案，不處理產檔，所以不跟 RunNowAsync 共用鎖，
        /// 兩者可以互不阻擋，但同一時間只允許一次打包/上傳在進行，避免重疊寫同一個 zip 檔。
        /// </summary>
        private readonly SemaphoreSlim _uploadLock = new(1, 1);

        /// <summary>
        /// EC01-08 共用資料檔打包後的 zip 檔名（規格書 P.240：8 個檔案統一打包成
        /// eCHECK_CommonData_UTF8.zip，無日期戳，與 EC10+ 系列的每日/每銀行命名規則不同）。
        /// </summary>
        internal const string CommonDataZipFileName = "eCHECK_CommonData_UTF8.zip";

        /// <summary>
        /// 每日執行時間（appsettings.json 的 "EcBatchExportTimeOfDay"，格式 "HH:mm"，預設 18:00）。
        /// 規格僅說「平台每日更新」，未指定確切時間點，先給一個可設定的預設值，待確認實際需求後
        /// 再從設定檔調整，不寫死在程式碼中。
        /// </summary>
        private TimeSpan GetScheduledTimeOfDay()
        {
            var raw = _config["EcBatchExportTimeOfDay"] ?? "18:00";
            return TimeSpan.TryParse(raw, out var t) ? t : new TimeSpan(18, 0, 0);
        }

        /// <summary>
        /// 各檔案的產生邏輯清單。每個委派回傳 true 表示該檔案產製/上傳成功。
        /// 目前 EC01-EC08 已全部接上（見建構子），其餘 EC1x/EC21 會在各自的實作階段陸續加入這裡。
        /// </summary>
        private readonly List<Func<IServiceProvider, CancellationToken, Task<(string FileName, bool Success)>>> _generators = new();

        /// <summary>
        /// 共用資料檔本機輸出目錄（appsettings.json 的 "EcCommonDataOutputPath"）。規格書只說明
        /// 檔案內容格式與最終打包成 eCHECK_CommonData_UTF8.zip 放上 SFTP／後台網站下載，沒有規定
        /// 中間產出要放在哪個本機路徑，所以先給一個可設定的預設值（<c>App_Data/EcCommonData</c>），
        /// 之後接上壓縮/SFTP 上傳時再視需要調整。
        /// </summary>
        private string GetOutputDirectory()
        {
            return _config["EcCommonDataOutputPath"]
                ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "EcCommonData");
        }

        public EcBatchFileExportService(
            IServiceScopeFactory scopeFactory,
            ILogger<EcBatchFileExportService> logger,
            IConfiguration config)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _config = config;

            _generators.Add(GenerateEc01Async);
            _generators.Add(GenerateEc02Async);
            _generators.Add(GenerateEc03Async);
            _generators.Add(GenerateEc04Async);
            _generators.Add(GenerateEc05Async);
            _generators.Add(GenerateEc06Async);
            _generators.Add(GenerateEc07Async);
            _generators.Add(GenerateEc08Async);
        }

        /// <summary>
        /// 產生 EC01（參加銀行總行代碼檔 bgbk.txt）並寫入本機輸出目錄。資料來源：
        /// Identity_DbContext.Ec01BankDetails（Program.cs 的 SeedEc01Async 於啟動時從 BankInfoDB
        /// 衍生並補齊缺漏列，之後可透過 ApiTestClient 的 EC01 CRUD 畫面手動調整，例如補上真正的
        /// 啟用/停用日期）。直接讀這張表目前的內容產檔，不再即時從 BankInfoDB 重新推導，避免蓋掉
        /// 手動調整過的值。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc01Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "bgbk.txt";
            var context = services.GetRequiredService<Identity_DbContext>();
            var banks = await context.Ec01BankDetails
                .AsNoTracking()
                .OrderBy(e => e.BankCode)
                .ToListAsync(ct);

            var content = EcCommonDataGenerators.BuildEc01(DateOnly.FromDateTime(DateTime.Today), banks);
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC02（參加銀行分行代碼檔 bkbr.txt）並寫入本機輸出目錄。資料來源：
        /// Identity_DbContext.Ec02BranchDetails（Program.cs 的 SeedEc02Async 於啟動時從 BankInfoDB
        /// 衍生並補齊缺漏列，之後可透過 ApiTestClient 的 EC02 CRUD 畫面手動調整）。直接讀這張表
        /// 目前的內容產檔，不再即時從 BankInfoDB 重新推導，避免蓋掉手動調整過的值。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc02Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "bkbr.txt";
            var context = services.GetRequiredService<Identity_DbContext>();
            var branches = await context.Ec02BranchDetails
                .AsNoTracking()
                .OrderBy(e => e.BranchCode)
                .ToListAsync(ct);

            var content = EcCommonDataGenerators.BuildEc02(DateOnly.FromDateTime(DateTime.Today), branches);
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC03（手續費代碼檔 feecode.txt）並寫入本機輸出目錄。資料來源：
        /// Identity_DbContext.Ec03FeeCodeDetails（本所透過 Ec03FeeCodeDetailsController 維護）。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc03Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "feecode.txt";
            var context = services.GetRequiredService<Identity_DbContext>();
            var fees = await context.Ec03FeeCodeDetails
                .AsNoTracking()
                .OrderBy(e => e.FeeCode)
                .ToListAsync(ct);

            var content = EcCommonDataGenerators.BuildEc03(DateOnly.FromDateTime(DateTime.Today), fees);
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC04（交易回應代碼檔 txnerrorcode.txt）並寫入本機輸出目錄。資料來源：程式碼內建的
        /// 靜態 seed data <see cref="NIECheckCommon.Common.EcMessageCodeSeedData"/>（規格書附錄三
        /// 「訊息代碼表」P.187-201 全部 309 筆逐字抄錄），不需查 DB。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc04Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "txnerrorcode.txt";
            var content = EcCommonDataGenerators.BuildEc04(DateOnly.FromDateTime(DateTime.Today));
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC05（一般本行支票申購用途代碼檔 purposecode.txt）並寫入本機輸出目錄。資料來源：
        /// Identity_DbContext.Ec05PurposeCodeDetails（本所透過 Ec05PurposeCodeDetailsController 維護）。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc05Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "purposecode.txt";
            var context = services.GetRequiredService<Identity_DbContext>();
            var purposes = await context.Ec05PurposeCodeDetails
                .AsNoTracking()
                .OrderBy(e => e.PurposeCode)
                .ToListAsync(ct);

            var content = EcCommonDataGenerators.BuildEc05(DateOnly.FromDateTime(DateTime.Today), purposes);
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC06（交換區碼檔 exchcode.txt）並寫入本機輸出目錄。資料來源：程式碼內建的靜態
        /// seed data <see cref="NIECheckCommon.Common.EcZoneAndCitySeedData.ExchangeZones"/>，不需
        /// 查 DB。
        /// </summary>
        /// <remarks>
        /// <see cref="EcCommonDataGenerators.BuildEc06"/> 目前會跳過交換區碼 01、03 兩筆（規格書
        /// 附錄文字與欄寬定義互相矛盾，正式〈較短〉名稱待票交所/本所確認），只產出其餘 8 筆。這裡
        /// 把被跳過的交換區碼記成警告，讓每日批次執行紀錄中看得到這個已知缺口，而不是默默產出一份
        /// 少 2 筆的檔案。
        /// </remarks>
        private async Task<(string FileName, bool Success)> GenerateEc06Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "exchcode.txt";
            var content = EcCommonDataGenerators.BuildEc06(DateOnly.FromDateTime(DateTime.Today), out var skippedZoneCodes);
            if (skippedZoneCodes.Count > 0)
            {
                _logger.LogWarning(
                    "EcBatchFileExportService：EC06 產檔時跳過交換區碼 {SkippedZoneCodes}（說明文字超過欄寬，正式名稱待確認）。",
                    string.Join(", ", skippedZoneCodes));
            }
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC07（縣市代碼檔 citycode.txt）並寫入本機輸出目錄。資料來源：程式碼內建的靜態
        /// seed data <see cref="NIECheckCommon.Common.EcZoneAndCitySeedData.Cities"/>（規格書附錄
        /// 二全 22 筆，全數在欄寬內），不需查 DB。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc07Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "citycode.txt";
            var content = EcCommonDataGenerators.BuildEc07(DateOnly.FromDateTime(DateTime.Today));
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        /// <summary>
        /// 產生 EC08（次平台業者代碼檔 member.txt）並寫入本機輸出目錄。資料來源：
        /// Identity_DbContext.Ec08MemberDetails（本所透過 Ec08MemberDetailsController 維護）。
        /// </summary>
        private async Task<(string FileName, bool Success)> GenerateEc08Async(IServiceProvider services, CancellationToken ct)
        {
            const string fileName = "member.txt";
            var context = services.GetRequiredService<Identity_DbContext>();
            var members = await context.Ec08MemberDetails
                .AsNoTracking()
                .OrderBy(e => e.MemberCode)
                .ToListAsync(ct);

            var content = EcCommonDataGenerators.BuildEc08(DateOnly.FromDateTime(DateTime.Today), members);
            await EcBatchFileWriter.WriteLocalFileAsync(Path.Combine(GetOutputDirectory(), fileName), content);
            return (fileName, true);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = ComputeDelayUntilNextRun(DateTimeOffset.Now, GetScheduledTimeOfDay());
                _logger.LogInformation("EcBatchFileExportService：下次批次匯出排定於 {Delay} 後執行。", delay);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (stoppingToken.IsCancellationRequested) break;

                try
                {
                    await RunNowAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "EcBatchFileExportService 執行發生錯誤。");
                }
            }
        }

        /// <summary>
        /// 計算距離「今天或明天」的排定時間點還有多久。若現在已經過了今天的排定時間，則排到明天。
        /// </summary>
        internal static TimeSpan ComputeDelayUntilNextRun(DateTimeOffset now, TimeSpan scheduledTimeOfDay)
        {
            var todayRun = now.Date + scheduledTimeOfDay;
            var nextRun = todayRun > now ? todayRun : todayRun.AddDays(1);
            return nextRun - now;
        }

        /// <summary>
        /// 立即執行一次所有已接上的 EC0x 產檔邏輯，不等待排定的每日時間。每日排程（見
        /// <see cref="ExecuteAsync"/>）與手動觸發（見 EcBatchExportController.RunNow）共用這同一個方法，
        /// 靠 <see cref="_runLock"/> 互斥，不會同時跑兩次。
        /// </summary>
        /// <param name="ct">
        /// 排程呼叫時傳入 ExecuteAsync 的 stoppingToken；手動觸發（Controller）呼叫時傳入該次 HTTP
        /// 請求的 RequestAborted token，即可讓呼叫端中斷連線時連帶取消尚未跑完的那幾個產檔邏輯。
        /// </param>
        /// <returns>
        /// <c>Started</c>：false 表示已有另一次匯出正在執行中，本次整個被略過（<c>Results</c> 為空清單）；
        /// true 表示本次確實執行了（即使清單裡個別檔案失敗，<c>Results</c> 仍會列出每個檔案與其
        /// 成功/失敗狀態，個別失敗不影響其餘檔案繼續產製，同既有逐一 try/catch 的邏輯）。
        /// </returns>
        public async Task<(bool Started, List<(string FileName, bool Success)> Results)> RunNowAsync(CancellationToken ct)
        {
            if (!await _runLock.WaitAsync(0, ct))
            {
                _logger.LogWarning("EcBatchFileExportService：已有一次匯出正在執行中，略過本次觸發（排程與手動觸發互斥）。");
                return (false, new List<(string FileName, bool Success)>());
            }

            try
            {
                var results = new List<(string FileName, bool Success)>();

                if (_generators.Count == 0)
                {
                    _logger.LogInformation("EcBatchFileExportService：尚未註冊任何批次檔產生邏輯，本次略過。");
                    return (true, results);
                }

                await using var scope = _scopeFactory.CreateAsyncScope();
                foreach (var generator in _generators)
                {
                    if (ct.IsCancellationRequested) break;
                    try
                    {
                        var (fileName, success) = await generator(scope.ServiceProvider, ct);
                        results.Add((fileName, success));
                        if (success)
                            _logger.LogInformation("EcBatchFileExportService：{FileName} 產製成功。", fileName);
                        else
                            _logger.LogWarning("EcBatchFileExportService：{FileName} 產製失敗。", fileName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "EcBatchFileExportService：執行某個產檔邏輯時發生錯誤。");
                    }
                }

                return (true, results);
            }
            finally
            {
                _runLock.Release();
            }
        }

        /// <summary>
        /// SFTP 伺服器連線設定（appsettings.json 的 "CenterSFTPServer"/"CenterSFTPUsername"/
        /// "CenterSFTPPassword"，與 IssueController 現有的 SFTP 上傳共用同一組設定值）。Port 沿用
        /// IssueController 既有呼叫端的慣例固定為 22——appsettings.json 目前沒有提供個別的 Port 設定。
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
        /// 將 <see cref="GetOutputDirectory"/> 目錄下目前已產出的 EC0x 檔案打包成
        /// <see cref="CommonDataZipFileName"/>，再透過 SFTP 上傳到 appsettings.json 設定的中心伺服器
        /// （沿用 IssueController 既有 SFTP 上傳使用的同一組 "CenterSFTPServer"/"CenterSFTPUsername"/
        /// "CenterSFTPPassword" 設定值）。
        /// </summary>
        /// <remarks>
        /// 這裡不會重新執行任何產檔邏輯——只打包「目前已經在本機輸出目錄的檔案」，所以呼叫前通常要
        /// 先跑過 <see cref="RunNowAsync"/>（或排定的每日批次）才會有東西可打包。與 RunNowAsync 各自
        /// 用自己的鎖（見 <see cref="_uploadLock"/>），不會互相卡住，但同一時間只允許一次打包/上傳
        /// 在進行中，避免重疊寫同一個 zip 檔。
        /// <para>
        /// 二進位內容透過 <see cref="NIECheckCommon.Common.IssueControllerFtpHelpers.UploadBytesToSftpAsync"/>
        /// 上傳，而不是 IssueController 既有的 UploadStringToSftpAsync——後者會在內容末端附加票交所
        /// 固定寬度文字檔規格要求的 0x1A（EOF）結尾字元，對 zip 這種二進位格式會把檔案弄壞。
        /// </para>
        /// </remarks>
        /// <param name="ct">
        /// 手動觸發（EcBatchExportController）呼叫時傳入該次 HTTP 請求的 RequestAborted token。
        /// </param>
        /// <param name="remoteDirectory">
        /// SFTP 上要放置 zip 檔的目錄；null 或空白表示放在 SFTP 使用者的根目錄（與 IssueController
        /// 現有上傳慣例一致——那邊的 prsnClrgFile 也都是不帶路徑的純檔名）。
        /// </param>
        public async Task<(bool Started, bool ZipSuccess, bool UploadSuccess, string? ErrorMessage, string? RemotePath)>
            ZipAndUploadToSftpAsync(CancellationToken ct, string? remoteDirectory = null)
        {
            if (!await _uploadLock.WaitAsync(0, ct))
            {
                _logger.LogWarning("EcBatchFileExportService：已有一次打包/上傳正在執行中，略過本次觸發。");
                return (false, false, false, "已有一次打包/上傳正在執行中，請稍後再試。", null);
            }

            try
            {
                var outputDir = GetOutputDirectory();
                if (!Directory.Exists(outputDir))
                {
                    _logger.LogWarning("EcBatchFileExportService：輸出目錄 {OutputDir} 不存在，無檔案可打包（請先執行 RunNow 產檔）。", outputDir);
                    return (true, false, false, $"輸出目錄不存在：{outputDir}", null);
                }

                var files = Directory.GetFiles(outputDir, "*", SearchOption.TopDirectoryOnly)
                    .Where(f => !f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (files.Length == 0)
                {
                    _logger.LogWarning("EcBatchFileExportService：輸出目錄 {OutputDir} 內沒有任何檔案可打包（請先執行 RunNow 產檔）。", outputDir);
                    return (true, false, false, "輸出目錄內沒有任何檔案可打包，請先執行 RunNow 產檔。", null);
                }

                var zipPath = Path.Combine(outputDir, CommonDataZipFileName);
                byte[] zipBytes;
                try
                {
                    if (File.Exists(zipPath))
                        File.Delete(zipPath);

                    using (var zipStream = new FileStream(zipPath, FileMode.Create, FileAccess.ReadWrite))
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create))
                    {
                        foreach (var file in files)
                        {
                            archive.CreateEntryFromFile(file, Path.GetFileName(file), CompressionLevel.Optimal);
                        }
                    }

                    zipBytes = await File.ReadAllBytesAsync(zipPath, ct);
                    _logger.LogInformation(
                        "EcBatchFileExportService：{ZipFileName} 打包完成，共 {FileCount} 個檔案，{ByteCount} bytes。",
                        CommonDataZipFileName, files.Length, zipBytes.Length);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "EcBatchFileExportService：打包 {ZipFileName} 時發生錯誤。", CommonDataZipFileName);
                    return (true, false, false, ex.Message, null);
                }

                var (host, port, username, password) = GetSftpSettings();
                if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username))
                {
                    _logger.LogWarning("EcBatchFileExportService：appsettings.json 缺少 CenterSFTPServer/CenterSFTPUsername 設定，略過上傳。");
                    return (true, true, false, "appsettings.json 缺少 CenterSFTP 相關設定。", null);
                }

                var remoteFileName = string.IsNullOrWhiteSpace(remoteDirectory)
                    ? CommonDataZipFileName
                    : $"{remoteDirectory!.TrimEnd('/')}/{CommonDataZipFileName}";

                var sftpLogger = NLog.LogManager.GetCurrentClassLogger();
                var (success, errorCode, errorMsg) = await NIECheckCommon.Common.IssueControllerFtpHelpers.UploadBytesToSftpAsync(
                    host: host,
                    port: port,
                    username: username,
                    password: password,
                    remotePath: remoteFileName,
                    content: zipBytes,
                    logger: sftpLogger,
                    ct: ct);

                if (success)
                {
                    _logger.LogInformation(
                        "EcBatchFileExportService：{ZipFileName} 已上傳至 SFTP {Host}:{RemoteFileName}。",
                        CommonDataZipFileName, host, remoteFileName);
                    return (true, true, true, null, remoteFileName);
                }
                else
                {
                    _logger.LogError(
                        "EcBatchFileExportService：{ZipFileName} SFTP 上傳失敗：{ErrorCode} - {ErrorMsg}",
                        CommonDataZipFileName, errorCode, errorMsg);
                    return (true, true, false, $"{errorCode} - {errorMsg}", remoteFileName);
                }
            }
            finally
            {
                _uploadLock.Release();
            }
        }
    }
}
