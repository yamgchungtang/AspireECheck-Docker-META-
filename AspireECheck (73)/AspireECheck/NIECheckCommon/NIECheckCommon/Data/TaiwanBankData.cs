using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace NIECheckCommon.Data
{
    /// <summary>
    /// 台灣銀行靜態代碼清單。
    /// 資料來源：財金資訊公司「跨行通匯業務參加金融機構一覽表」。
    /// </summary>
    public class TaiwanBankData
    {
        /// <summary>
        /// 取得台灣所有金融機構的代碼與名稱對照字典。
        /// </summary>
        /// <returns>
        /// <see cref="Dictionary{TKey, TValue}"/>，
        /// Key = 3 碼銀行代碼（例如 <c>"004"</c>），
        /// Value = 金融機構中文名稱（例如 <c>"臺灣銀行"</c>）。
        /// </returns>
        /// <example>
        /// <code>
        /// var banks = TaiwanBankData.GetFullBankList();
        /// string name = banks["004"]; // → "臺灣銀行"
        /// </code>
        /// </example>
        public static Dictionary<string, string> GetFullBankList()
        {
            return new Dictionary<string, string>
            {
                // --- 公股、政府及核心金融機構 ---
                { "000", "中央銀行國庫局" },
                { "004", "臺灣銀行" },
                { "005", "臺灣土地銀行" },
                { "006", "合作金庫商業銀行" },
                { "007", "第一商業銀行" },
                { "008", "華南商業銀行" },
                { "009", "彰化商業銀行" },
                { "018", "全國農業金庫" },
                { "050", "臺灣中小企業銀行" },

                // --- 民營商業銀行 ---
                { "011", "上海商業儲蓄銀行" },
                { "012", "台北富邦商業銀行" },
                { "013", "國泰世華商業銀行" },
                { "016", "高雄銀行" },
                { "017", "兆豐國際商業銀行" },
                { "048", "王道商業銀行" },
                { "052", "渣打國際商業銀行" },
                { "053", "台中商業銀行" },
                { "054", "京城商業銀行" },
                { "101", "瑞興商業銀行" },
                { "102", "華泰商業銀行" },
                { "103", "臺灣新光商業銀行" },
                { "108", "陽信商業銀行" },
                { "118", "板信商業銀行" },
                { "147", "三信商業銀行" },
                { "803", "聯邦商業銀行" },
                { "805", "遠東國際商業銀行" },
                { "806", "元大商業銀行" },
                { "807", "永豐商業銀行" },
                { "808", "玉山商業銀行" },
                { "809", "凱基商業銀行" },
                { "810", "星展(台灣)商業銀行" },
                { "812", "台新國際商業銀行" },
                { "816", "安泰商業銀行" },
                { "822", "中國信託商業銀行" },

                // --- 純網銀 ---
                { "823", "將來商業銀行" },
                { "824", "連線商業銀行" },
                { "826", "樂天國際商業銀行" },

                // --- 地方信用合作社 ---
                { "114", "基隆第一信用合作社" },
                { "115", "基隆市第二信用合作社" },
                { "119", "淡水第一信用合作社" },
                { "130", "新竹第一信用合作社" },
                { "132", "新竹第三信用合作社" },
                { "146", "台中市第二信用合作社" },
                { "162", "彰化第六信用合作社" },
                { "204", "高雄市第三信用合作社" },
                { "215", "花蓮第一信用合作社" },
                { "216", "花蓮第二信用合作社" },

                // --- 票券金融公司 ---
                { "060", "兆豐票券金融股份有限公司" },
                { "061", "中華票券金融股份有限公司" },
                { "062", "國際票券金融股份有限公司" },
                { "066", "萬通票券金融股份有限公司" },
                { "372", "大慶票券金融股份有限公司" },

                // --- 外商與大陸商銀行 (台北分行) ---
                { "020", "日商瑞穗銀行台北分行" },
                { "021", "花旗(台灣)商業銀行" },
                { "022", "美國銀行台北分行" },
                { "023", "泰國盤谷銀行台北分行" },
                { "025", "菲律賓首都銀行台北分行" },
                { "029", "新加坡大華銀行台北分行" },
                { "030", "美商道富銀行台北分行" },
                { "037", "法商法國興業銀行台北分行" },
                { "039", "澳商澳盛銀行台北分行" },
                { "072", "德商德意志銀行台北分行" },
                { "075", "香港商東亞銀行台北分行" },
                { "076", "美商摩根大通銀行台北分公司" },
                { "081", "匯豐(台灣)商業銀行" },
                { "082", "法國巴黎銀行台北分行" },
                { "085", "新加坡商新加坡華僑銀行台北分行" },
                { "086", "法商東方匯理銀行台北分行" },
                { "092", "瑞士商瑞士銀行台北分行" },
                { "093", "荷商安智銀行台北分行" },
                { "098", "日商三菱日聯銀行台北分行" },
                { "321", "日商三井住友銀行台北分行" },
                { "326", "西班牙商西班牙對外銀行臺北分行" },
                { "329", "印尼商印尼人民銀行台北分行" },
                { "330", "韓商韓亞銀行台北分行" },
                { "380", "大陸商中國銀行臺北分行" },
                { "381", "大陸商交通銀行臺北分行" },
                { "382", "大陸商中國建設銀行臺北分行" },

                // --- 郵局、農漁會及行政資訊中心 ---
                { "700", "中華郵政股份有限公司" },
                { "600", "農金資訊股份有限公司" },
                { "952", "財團法人農漁會南區資訊中心" },
                { "995", "關貿網路股份有限公司" },
                { "996", "財政部國庫署" },
                { "997", "中華民國信用合作社聯合社南區聯合資訊處理中心" }
            };
        }
    }

    /// <summary>
    /// 從本機 CSV 檔案讀取台灣銀行分行資料的服務。
    /// <para>
    /// CSV 來源：<see href="https://data.gov.tw/dataset/6041">政府資料開放平台 - 金融機構基本資料</see>
    /// </para>
    /// <para>CSV 欄位順序（0-based index）：</para>
    /// <list type="table">
    ///   <listheader><term>Index</term><description>欄位名稱</description></listheader>
    ///   <item><term>0</term><description>總機構代號（3碼銀行代碼）</description></item>
    ///   <item><term>1</term><description>機構代號（7碼，分行代碼；總行列此欄為空）</description></item>
    ///   <item><term>2</term><description>機構名稱</description></item>
    ///   <item><term>3</term><description>地址</description></item>
    ///   <item><term>4</term><description>電話</description></item>
    ///   <item><term>5</term><description>負責人</description></item>
    ///   <item><term>6</term><description>異動日期</description></item>
    ///   <item><term>7</term><description>金融機構網址</description></item>
    ///   <item><term>8</term><description>公告日期</description></item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// 此服務使用靜態快取，首次呼叫時讀取 CSV 檔案，後續呼叫直接從記憶體取得。
    /// 若需重新讀取，請呼叫 <see cref="ClearCache"/>。
    /// </remarks>
    public class BranchDataService
    {
        private readonly IWebHostEnvironment _env;
        private readonly Microsoft.Extensions.Logging.ILogger<BranchDataService> _logger;

        private static Dictionary<string, List<BranchInfo>>? _cache;
        private static readonly SemaphoreSlim _lock = new(1, 1);

        /// <summary>
        /// 初始化 <see cref="BranchDataService"/> 的新執行個體。
        /// </summary>
        /// <param name="env">用於取得應用程式根目錄路徑。</param>
        /// <param name="logger">日誌記錄器。</param>
        public BranchDataService(IWebHostEnvironment env, ILogger<BranchDataService> logger)
        {
            _env = env;
            _logger = logger;
        }

        /// <summary>
        /// 非同步取得所有銀行的分行資料字典（含靜態快取）。
        /// </summary>
        /// <returns>
        /// <see cref="Dictionary{TKey, TValue}"/>，
        /// Key = 3 碼銀行代碼，Value = 該銀行的 <see cref="BranchInfo"/> 清單。
        /// 若 CSV 檔案不存在，回傳空字典。
        /// </returns>
        public async Task<Dictionary<string, List<BranchInfo>>> GetAllBranchesAsync()
        {
            if (_cache is not null) return _cache;

            await _lock.WaitAsync();
            try
            {
                if (_cache is not null) return _cache;

                var filePath = Path.Combine(_env.ContentRootPath, "Data", "bank_branches.csv");

                if (!File.Exists(filePath))
                {
                    _logger.LogWarning("找不到分行資料檔案：{Path}", filePath);
                    return [];
                }

                var lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8);

                // 跳過標題列，僅保留有效分行列（機構代號 col[1] 不為空）
                _cache = lines
                    .Skip(1)
                    .Select(ParseLine)
                    .Where(r => r is not null)
                    .GroupBy(r => r!.BankCode)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(r => r!).ToList()
                    );

                _logger.LogInformation("共載入 {BankCount} 家銀行、{BranchCount} 個分行",
                    _cache.Count,
                    _cache.Values.Sum(v => v.Count));

                return _cache;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// 依銀行代碼（前 3 碼）非同步取得該銀行的所有分行清單。
        /// </summary>
        /// <param name="bankCode">3 碼銀行代碼，例如 <c>"004"</c>。</param>
        /// <returns>
        /// 符合的 <see cref="BranchInfo"/> 清單；若找不到則回傳空清單。
        /// </returns>
        /// <example>
        /// <code>
        /// var branches = await branchDataService.GetBranchesByBankCodeAsync("004");
        /// // → 取得臺灣銀行所有分行
        /// </code>
        /// </example>
        public async Task<List<BranchInfo>> GetBranchesByBankCodeAsync(string bankCode)
        {
            var all = await GetAllBranchesAsync();
            return all.TryGetValue(bankCode.PadLeft(3, '0'), out var list) ? list : [];
        }

        /// <summary>
        /// 清除靜態快取，下次呼叫時將重新從 CSV 讀取資料。
        /// </summary>
        public static void ClearCache() => _cache = null;

        /// <summary>
        /// 將單行 CSV 文字解析為 <see cref="BranchInfo"/>。
        /// 若該行為銀行總行列（機構代號為空）或格式不符，則回傳 <c>null</c>。
        /// </summary>
        /// <param name="line">CSV 單行字串。</param>
        /// <returns>解析成功的 <see cref="BranchInfo"/>；否則為 <c>null</c>。</returns>
        private static BranchInfo? ParseLine(string line)
        {
            try
            {
                // 實際 CSV 欄位：
                // [0] 總機構代號  [1] 機構代號(7碼)  [2] 機構名稱
                // [3] 地址        [4] 電話            [5] 負責人
                // [6] 異動日期    [7] 金融機構網址    [8] 公告日期
                var cols = line.Split(',');
                if (cols.Length < 3) return null;

                var fullCode = cols[1].Trim().Trim('"');

                // 跳過總行列（機構代號為空）
                if (string.IsNullOrWhiteSpace(fullCode)) return null;

                return new BranchInfo
                {
                    FullCode   = fullCode,
                    BankCode   = cols[0].Trim().Trim('"'),
                    BranchName = cols[2].Trim().Trim('"'),
                    Address    = cols.Length > 3 ? cols[3].Trim().Trim('"') : "",
                    Phone      = cols.Length > 4 ? cols[4].Trim().Trim('"') : "",
                    Manager    = cols.Length > 5 ? cols[5].Trim().Trim('"') : "",
                    UpdateDate = cols.Length > 6 ? cols[6].Trim().Trim('"') : "",
                    WebsiteUrl = cols.Length > 7 ? cols[7].Trim().Trim('"') : ""
                };
            }
            catch { return null; }
        }

        /// <summary>
        /// 由分行地址推算 5 碼地區代碼。
        /// 規則：取 <paramref name="branchInfo"/>.<see cref="BranchInfo.Address"/> 前 3 字為地名，
        /// 再透過 <see cref="NIECheckCommon.Common.BankCodeConverter"/> 的對照表轉換為 5 碼代碼。
        /// </summary>
        /// <param name="branchInfo">分行資訊。</param>
        /// <param name="fallback">轉換失敗時回傳值；未提供時會拋出例外。</param>
        /// <returns>5 碼地區代碼（例如：63000、65000）。</returns>
        /// <exception cref="ArgumentNullException">branchInfo 為 null。</exception>
        /// <exception cref="ArgumentException">Address 無效或無法轉換且未提供 fallback。</exception>
        public string GetFiveDigitPlaceCode(BranchInfo branchInfo, string? fallback = null)
        {
            if (branchInfo is null)
                throw new ArgumentNullException(nameof(branchInfo));

            if (TryGetFiveDigitPlaceCode(branchInfo, out var code))
                return code!;

            if (fallback is not null)
                return fallback;

            throw new ArgumentException(
                $"無法由地址 '{branchInfo.Address}' 解析 5 碼地區代碼。",
                nameof(branchInfo));
        }

        /// <summary>
        /// 嘗試由分行地址推算 5 碼地區代碼。
        /// </summary>
        /// <param name="branchInfo">分行資訊。</param>
        /// <param name="fiveDigitCode">輸出 5 碼地區代碼。</param>
        /// <returns>成功回傳 true，否則 false。</returns>
        public bool TryGetFiveDigitPlaceCode(BranchInfo? branchInfo, out string? fiveDigitCode)
        {
            fiveDigitCode = null;
            if (branchInfo is null) return false;
            if (string.IsNullOrWhiteSpace(branchInfo.Address)) return false;

            var address = branchInfo.Address.Trim();
            if (address.Length < 3) return false;

            var placeName = address[..3];

            // 這裡假設 BankCodeConverter 已提供地名 -> 5碼查詢方法
            return NIECheckCommon.Common.BankCodeConverter.TryMapPlaceNameTo5(
                placeName,
                out fiveDigitCode);
        }
    }

    /// <summary>
    /// 代表台灣某銀行的單一分行資訊。
    /// </summary>
    public class BranchInfo
    {
        /// <summary>
        /// 完整機構代號（7碼），格式為銀行代碼（3碼）+ 分行代碼（4碼）。
        /// 例如：<c>"0040037"</c>（臺灣銀行營業部）。
        /// </summary>
        public string FullCode { get; set; } = "";

        /// <summary>
        /// 3 碼銀行代碼，對應 <see cref="TaiwanBankData.GetFullBankList"/> 的 Key。
        /// 例如：<c>"004"</c>。
        /// </summary>
        public string BankCode { get; set; } = "";

        /// <summary>4 碼分行代碼（FullCode 後 4 碼）。</summary>
        public string SubCode => FullCode.Length >= 7 ? FullCode[3..] : "";

        /// <summary>分行中文名稱。例如：<c>"臺灣銀行營業部"</c>。</summary>
        public string BranchName { get; set; } = "";

        /// <summary>分行地址。</summary>
        public string Address { get; set; } = "";

        /// <summary>分行聯絡電話。</summary>
        public string Phone { get; set; } = "";

        /// <summary>分行負責人姓名。</summary>
        public string Manager { get; set; } = "";

        /// <summary>資料異動日期（格式：yyyyMMdd）。</summary>
        public string UpdateDate { get; set; } = "";

        /// <summary>金融機構官方網址。</summary>
        public string WebsiteUrl { get; set; } = "";
    }
}









