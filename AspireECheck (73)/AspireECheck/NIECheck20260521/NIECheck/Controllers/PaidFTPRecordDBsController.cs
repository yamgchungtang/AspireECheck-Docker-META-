using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
//using NIECheck.Identity;
using NIECheck.Models;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using NIGateV3._1.Identity;

namespace NIECheck.Controllers
{
    /// <summary>
    /// 已付款 FTP 記錄資料庫管理 API
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item>管理票據交換所傳送的已付款支票記錄</item>
    ///   <item>提供 CRUD 操作（建立、讀取、更新、刪除）</item>
    ///   <item>支援批次查詢與資料同步</item>
    ///   <item>記錄支票實際付款狀態與交換資訊</item>
    /// </list>
    /// <para><strong>資料用途：</strong></para>
    /// <para>PaidFTPRecord 用於記錄經票據交換所處理後，實際已付款的支票資料。這些記錄來自票據交換所的 FTP 傳輸檔案，包含支票號碼、金額、付款日期等重要資訊。</para>
    /// <para><strong>相關業務流程：</strong></para>
    /// <list type="number">
    ///   <item>票據交換所處理支票提示</item>
    ///   <item>付款銀行確認支票付款</item>
    ///   <item>票據交換所產生付款記錄檔案</item>
    ///   <item>系統透過 FTP 接收檔案並寫入此資料表</item>
    ///   <item>更新對應的支票狀態為「已付款」</item>
    /// </list>
    /// <para><strong>注意事項：</strong></para>
    /// <list type="bullet">
    ///   <item>此資料通常由自動化程序建立，手動操作需謹慎</item>
    ///   <item>記錄一旦建立，建議僅進行查詢，避免修改以保持稽核軌跡</item>
    ///   <item>刪除操作可能影響會計對帳，請確保有適當權限</item>
    /// </list>
    /// </remarks>
    [Route("api/[controller]")]
    [ApiController]
    public class PaidFTPRecordDBsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<PaidFTPRecordDBsController> _logger;

        /// <summary>
        /// 初始化 PaidFTPRecordDBsController 實例
        /// </summary>
        /// <param name="context">資料庫上下文，用於存取 PaidFTPRecordDB 資料表</param>
        /// <param name="logger">日誌記錄器，用於記錄操作日誌與錯誤追蹤</param>
        public PaidFTPRecordDBsController(
            Identity_DbContext context,
            ILogger<PaidFTPRecordDBsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有已付款 FTP 記錄
        /// </summary>
        /// <returns>所有已付款支票記錄的集合</returns>
        /// <response code="200">成功取得記錄清單</response>
        /// <response code="500">查詢過程發生伺服器錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>查詢資料庫中所有的已付款 FTP 記錄，返回完整的記錄清單。</para>
        /// <para><strong>效能考量：</strong></para>
        /// <list type="bullet">
        ///   <item>此方法會返回所有記錄，資料量可能很大</item>
        ///   <item>建議使用分頁或日期範圍篩選來限制返回資料量</item>
        ///   <item>大量資料查詢建議在非尖峰時段執行</item>
        /// </list>
        /// <para><strong>回傳欄位包含：</strong></para>
        /// <list type="bullet">
        ///   <item>支票號碼（CheckNo）</item>
        ///   <item>付款金額（Amt）</item>
        ///   <item>付款銀行代碼（PayingBkCod）</item>
        ///   <item>受款銀行代碼（PayeeBkCod）</item>
        ///   <item>到期日（ExDate）</item>
        ///   <item>實際付款日期（PaidDate）</item>
        ///   <item>記錄建立時間（CreatedAt）</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // JavaScript 查詢範例
        /// fetch('/api/PaidFTPRecordDBs')
        ///   .then(response => response.json())
        ///   .then(data => {
        ///     console.log(`取得 ${data.length} 筆已付款記錄`);
        ///     data.forEach(record => {
        ///       console.log(`支票號碼: ${record.checkNo}, 金額: ${record.amt}`);
        ///     });
        ///   });
        /// </code>
        /// </example>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<PaidFTPRecord>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetPaidFTPRecordDBs(CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("查詢所有已付款 FTP 記錄");
                var records = await _context.PaidFTPRecordDBs.ToListAsync(ct);
                _logger.LogInformation("成功取得 {Count} 筆已付款記錄", records.Count);
                return Ok(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "取得已付款 FTP 記錄時發生錯誤");
                return StatusCode(500, new { error = "查詢已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 根據 ID 取得特定已付款記錄
        /// </summary>
        /// <param name="id">記錄的主鍵 ID</param>
        /// <returns>指定 ID 的已付款支票記錄</returns>
        /// <response code="200">成功找到並返回記錄</response>
        /// <response code="404">找不到指定 ID 的記錄</response>
        /// <response code="500">查詢過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>根據資料庫主鍵 ID 查詢單一已付款記錄，用於查看特定支票的付款詳情。</para>
        /// <para><strong>使用場景：</strong></para>
        /// <list type="bullet">
        ///   <item>查詢特定支票的付款狀態</item>
        ///   <item>核對票據交換所的付款資料</item>
        ///   <item>追蹤支票付款軌跡</item>
        ///   <item>客戶查詢支票兌現狀態</item>
        /// </list>
        /// <para><strong>注意事項：</strong></para>
        /// <para>ID 是資料庫自動產生的流水號，與支票號碼（CheckNo）不同。如需用支票號碼查詢，請使用專用的查詢端點。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // C# 查詢範例
        /// var response = await httpClient.GetAsync("/api/PaidFTPRecordDBs/12345");
        /// if (response.IsSuccessStatusCode)
        /// {
        ///     var record = await response.Content.ReadFromJsonAsync&lt;PaidFTPRecord&gt;();
        ///     Console.WriteLine($"支票 {record.CheckNo} 已於 {record.PaidDate} 付款");
        /// }
        /// </code>
        /// </example>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(PaidFTPRecord), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PaidFTPRecord>> GetPaidFTPRecordDB(int id, CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("查詢已付款記錄，ID: {Id}", id);

                var record = await _context.PaidFTPRecordDBs.FindAsync(new object[] { id }, ct);

                if (record == null)
                {
                    _logger.LogWarning("找不到已付款記錄，ID: {Id}", id);
                    return NotFound(new { error = "找不到指定的已付款記錄", id });
                }

                _logger.LogInformation("成功取得已付款記錄，支票號碼: {checkNo}", record.checkNo);
                return Ok(record);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "取得已付款記錄時發生錯誤，ID: {Id}", id);
                return StatusCode(500, new { error = "查詢已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 根據支票號碼查詢已付款記錄
        /// </summary>
        /// <param name="checkNo">支票號碼（8碼）</param>
        /// <returns>符合支票號碼的已付款記錄清單</returns>
        /// <response code="200">成功查詢，返回符合條件的記錄（可能為空清單）</response>
        /// <response code="400">支票號碼格式錯誤</response>
        /// <response code="500">查詢過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>使用支票號碼作為查詢條件，找出對應的已付款記錄。由於可能有重複的支票號碼（不同銀行），返回結果為清單。</para>
        /// <para><strong>支票號碼規則：</strong></para>
        /// <list type="bullet">
        ///   <item>長度：8 碼數字</item>
        ///   <item>格式：純數字，不含英文或特殊符號</item>
        ///   <item>範例：12345678、00123456</item>
        /// </list>
        /// <para><strong>常見用途：</strong></para>
        /// <list type="bullet">
        ///   <item>客戶查詢：「我的支票付款了嗎？」</item>
        ///   <item>對帳作業：核對支票是否已兌現</item>
        ///   <item>會計處理：確認支票付款狀態</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 查詢支票號碼 12345678 的付款記錄
        /// GET /api/PaidFTPRecordDBs/by-check-no/12345678
        /// 
        /// // 回應範例
        /// [
        ///   {
        ///     "id": 1001,
        ///     "checkNo": "12345678",
        ///     "amt": 100000,
        ///     "payingBkCod": "00405700570",
        ///     "payeeBkCod": "00405710571",
        ///     "exDate": "20241225",
        ///     "paidDate": "20241225",
        ///     "createdAt": "2024-12-25T10:30:00Z"
        ///   }
        /// ]
        /// </code>
        /// </example>
        [HttpGet("by-check-no/{checkNo}")]
        [ProducesResponseType(typeof(IEnumerable<PaidFTPRecord>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetByCheckNo(string checkNo, CancellationToken ct = default)
        {
            try
            {
                // 驗證支票號碼格式
                if (string.IsNullOrWhiteSpace(checkNo) || checkNo.Length != 8 || !checkNo.All(char.IsDigit))
                {
                    _logger.LogWarning("支票號碼格式錯誤: {CheckNo}", checkNo);
                    return BadRequest(new { error = "支票號碼必須為 8 碼數字", checkNo });
                }

                _logger.LogInformation("查詢已付款記錄，支票號碼: {CheckNo}", checkNo);

                var records = await _context.PaidFTPRecordDBs
                    .Where(r => r.checkNo == checkNo)
                    .ToListAsync(ct);

                _logger.LogInformation("找到 {Count} 筆符合支票號碼 {CheckNo} 的記錄", records.Count, checkNo);

                return Ok(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "查詢支票號碼 {CheckNo} 時發生錯誤", checkNo);
                return StatusCode(500, new { error = "查詢已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 根據付款日期範圍查詢已付款記錄
        /// </summary>
        /// <param name="startDate">開始日期（格式：yyyyMMdd，例如：20241201）</param>
        /// <param name="endDate">結束日期（格式：yyyyMMdd，例如：20241231）</param>
        /// <returns>指定日期範圍內的已付款記錄</returns>
        /// <response code="200">成功查詢，返回符合條件的記錄</response>
        /// <response code="400">日期格式錯誤或結束日期早於開始日期</response>
        /// <response code="500">查詢過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>查詢指定日期範圍內的所有已付款記錄，常用於月結、年度對帳、報表產生等作業。</para>
        /// <para><strong>日期格式：</strong></para>
        /// <list type="bullet">
        ///   <item>格式：yyyyMMdd（8 碼數字）</item>
        ///   <item>範例：20241225（表示 2024年12月25日）</item>
        ///   <item>注意：不含分隔符號（-、/等）</item>
        /// </list>
        /// <para><strong>常見使用場景：</strong></para>
        /// <list type="bullet">
        ///   <item>月度對帳：查詢當月所有已付款支票</item>
        ///   <item>年度報表：統計全年支票付款金額</item>
        ///   <item>區間統計：特定期間的支票付款分析</item>
        ///   <item>會計結帳：確認指定期間的支票付款狀況</item>
        /// </list>
        /// <para><strong>查詢範圍：</strong></para>
        /// <para>包含開始日期和結束日期（閉區間），例如 startDate=20241201, endDate=20241231 會查詢 12/1 到 12/31 的所有記錄。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 查詢 2024 年 12 月的所有已付款記錄
        /// GET /api/PaidFTPRecordDBs/by-date-range?startDate=20241201&amp;endDate=20241231
        /// 
        /// // 回應範例
        /// [
        ///   {
        ///     "id": 1001,
        ///     "checkNo": "12345678",
        ///     "amt": 100000,
        ///     "paidDate": "20241215",
        ///     ...
        ///   },
        ///   {
        ///     "id": 1002,
        ///     "checkNo": "87654321",
        ///     "amt": 50000,
        ///     "paidDate": "20241220",
        ///     ...
        ///   }
        /// ]
        /// </code>
        /// </example>
        [HttpGet("by-date-range")]
        [ProducesResponseType(typeof(IEnumerable<PaidFTPRecord>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetByDateRange(
            [FromQuery] string startDate,
            [FromQuery] string endDate,
            CancellationToken ct = default)
        {
            try
            {
                // 驗證日期格式
                if (string.IsNullOrWhiteSpace(startDate) || startDate.Length != 8 || !startDate.All(char.IsDigit))
                {
                    return BadRequest(new { error = "開始日期格式錯誤，必須為 8 碼數字（yyyyMMdd）", startDate });
                }

                if (string.IsNullOrWhiteSpace(endDate) || endDate.Length != 8 || !endDate.All(char.IsDigit))
                {
                    return BadRequest(new { error = "結束日期格式錯誤，必須為 8 碼數字（yyyyMMdd）", endDate });
                }

                if (string.Compare(startDate, endDate) > 0)
                {
                    return BadRequest(new { error = "結束日期不能早於開始日期", startDate, endDate });
                }

                _logger.LogInformation("查詢付款日期範圍: {StartDate} ~ {EndDate}", startDate, endDate);

                var records = await _context.PaidFTPRecordDBs
                    .Where(r => r.PaidFTPRecordDate != null
                             && string.Compare(r.PaidFTPRecordDate.ToString("yyyyMMdd"), startDate) >= 0
                             && string.Compare(r.PaidFTPRecordDate.ToString("yyyyMMdd"), endDate) <= 0)
                    .OrderBy(r => r.PaidFTPRecordDate)
                    .ToListAsync(ct);

                _logger.LogInformation("找到 {Count} 筆符合日期範圍的記錄", records.Count);

                return Ok(new
                {
                    startDate,
                    endDate,
                    totalCount = records.Count,
                    totalAmount = records.Sum(r => r.amt),
                    records
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "查詢付款日期範圍時發生錯誤");
                return StatusCode(500, new { error = "查詢已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 更新已付款記錄
        /// </summary>
        /// <param name="id">要更新的記錄 ID</param>
        /// <param name="paidRecord">更新後的記錄資料</param>
        /// <returns>無內容（204）表示更新成功</returns>
        /// <response code="204">成功更新記錄</response>
        /// <response code="400">請求資料無效或 ID 不匹配</response>
        /// <response code="404">找不到指定的記錄</response>
        /// <response code="409">並行衝突，記錄已被其他使用者修改</response>
        /// <response code="500">更新過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>更新現有的已付款 FTP 記錄。此操作應謹慎使用，因為這些記錄通常來自票據交換所的正式資料。</para>
        /// <para><strong>⚠️ 重要警告：</strong></para>
        /// <list type="bullet">
        ///   <item>此資料通常由系統自動產生，手動修改可能影響稽核軌跡</item>
        ///   <item>修改金額或付款日期可能導致會計不平衡</item>
        ///   <item>建議只修改備註或狀態等輔助欄位</item>
        ///   <item>重要修改應留存稽核日誌</item>
        /// </list>
        /// <para><strong>並行控制：</strong></para>
        /// <para>使用 RowRevision 欄位進行樂觀鎖定（Optimistic Concurrency）。如果更新時 RowRevision 不匹配，表示記錄已被其他使用者修改，將返回 409 Conflict。</para>
        /// <para><strong>必要條件：</strong></para>
        /// <list type="bullet">
        ///   <item>URL 中的 ID 必須與 body 中的 ID 相同</item>
        ///   <item>必須提供完整的記錄資料（非部分更新）</item>
        ///   <item>RowRevision 必須與資料庫中的版本一致</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // C# 更新範例
        /// var record = await GetPaidRecordAsync(1001);
        /// record.Remark = "已確認付款";  // 修改備註
        /// 
        /// var response = await httpClient.PutAsJsonAsync(
        ///     $"/api/PaidFTPRecordDBs/{record.Id}", 
        ///     record
        /// );
        /// 
        /// if (response.StatusCode == HttpStatusCode.NoContent)
        /// {
        ///     Console.WriteLine("更新成功");
        /// }
        /// else if (response.StatusCode == HttpStatusCode.Conflict)
        /// {
        ///     Console.WriteLine("記錄已被其他使用者修改，請重新載入");
        /// }
        /// </code>
        /// </example>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutPaidFTPRecordDB(int id, PaidFTPRecordDB paidRecord, CancellationToken ct = default)
        {
            if (id != paidRecord.Id)
            {
                _logger.LogWarning("更新失敗：ID 不匹配（URL: {UrlId}, Body: {BodyId}）", id, paidRecord.Id);
                return BadRequest(new { error = "URL 中的 ID 與資料中的 ID 不匹配", urlId = id, bodyId = paidRecord.Id });
            }

            _context.Entry(paidRecord).State = EntityState.Modified;

            try
            {
                _logger.LogInformation("更新已付款記錄，ID: {Id}, 支票號碼: {CheckNo}", id, paidRecord.checkNo);
                await _context.SaveChangesAsync(ct);
                _logger.LogInformation("成功更新已付款記錄，ID: {Id}", id);
                return NoContent();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                if (!await PaidFTPRecordDBExists(id, ct))
                {
                    _logger.LogWarning("更新失敗：找不到記錄，ID: {Id}", id);
                    return NotFound(new { error = "找不到指定的已付款記錄", id });
                }
                else
                {
                    _logger.LogWarning(ex, "更新失敗：並行衝突，ID: {Id}", id);
                    return Conflict(new
                    {
                        error = "記錄已被其他使用者修改，請重新載入後再試",
                        id
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "更新已付款記錄時發生錯誤，ID: {Id}", id);
                return StatusCode(500, new { error = "更新已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 建立新的已付款記錄
        /// </summary>
        /// <param name="paidRecord">要建立的已付款記錄資料</param>
        /// <returns>新建立的記錄，包含自動產生的 ID</returns>
        /// <response code="201">成功建立記錄</response>
        /// <response code="400">請求資料格式錯誤或驗證失敗</response>
        /// <response code="409">記錄重複（違反唯一性約束）</response>
        /// <response code="500">建立過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <para>在資料庫中建立新的已付款 FTP 記錄。通常由 FTP 檔案匯入程序自動呼叫，手動建立需特別謹慎。</para>
        /// <para><strong>必填欄位：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>CheckNo</strong>（支票號碼）：8 碼數字</item>
        ///   <item><strong>Amt</strong>（金額）：1-10 位數字，必須大於 0</item>
        ///   <item><strong>PayingBkCod</strong>（付款銀行代碼）：9 碼（7碼銀行代碼 + 2碼分行代碼）</item>
        ///   <item><strong>PayeeBkCod</strong>（受款銀行代碼）：9 碼</item>
        ///   <item><strong>ExDate</strong>（到期日）：yyyyMMdd 格式</item>
        ///   <item><strong>PaidDate</strong>（付款日期）：yyyyMMdd 格式</item>
        /// </list>
        /// <para><strong>自動處理欄位：</strong></para>
        /// <list type="bullet">
        ///   <item>ID：由資料庫自動產生（IDENTITY）</item>
        ///   <item>RowRevision：自動初始化為 1</item>
        ///   <item>CreatedAt：自動設定為當前時間（如果資料庫有設定預設值）</item>
        /// </list>
        /// <para><strong>⚠️ 注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>此 API 通常由系統自動呼叫，手動建立需確保資料正確性</item>
        ///   <item>建立後的記錄會影響會計對帳，請確保資料來源可靠</item>
        ///   <item>重複建立相同支票的付款記錄可能導致資料錯誤</item>
        /// </list>
        /// <para><strong>資料來源：</strong></para>
        /// <para>正常情況下，這些記錄來自票據交換所透過 FTP 傳送的付款確認檔案，由系統自動解析並寫入。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // C# 建立範例
        /// var newRecord = new PaidFTPRecord
        /// {
        ///     CheckNo = "12345678",
        ///     Amt = 100000,
        ///     PayingBkCod = "004057005",  // 9碼
        ///     PayeeBkCod = "004057105",   // 9碼
        ///     ExDate = "20241225",
        ///     PaidDate = "20241225",
        ///     Remark = "正常付款"
        /// };
        /// 
        /// var response = await httpClient.PostAsJsonAsync("/api/PaidFTPRecordDBs", newRecord);
        /// 
        /// if (response.IsSuccessStatusCode)
        /// {
        ///     var created = await response.Content.ReadFromJsonAsync&lt;PaidFTPRecord&gt;();
        ///     Console.WriteLine($"建立成功，ID: {created.Id}");
        /// }
        /// </code>
        /// </example>
        [HttpPost]
        [ProducesResponseType(typeof(PaidFTPRecord), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PaidFTPRecord>> PostPaidFTPRecordDB(PaidFTPRecordDB paidRecord, CancellationToken ct = default)
        {
            try
            {
                // 驗證資料
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("建立已付款記錄失敗：資料驗證錯誤");
                    return BadRequest(ModelState);
                }

                _logger.LogInformation("建立已付款記錄，支票號碼: {CheckNo}", paidRecord.checkNo);

                _context.PaidFTPRecordDBs.Add(paidRecord);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("成功建立已付款記錄，ID: {Id}, 支票號碼: {CheckNo}",
                    paidRecord.Id, paidRecord.checkNo);

                return CreatedAtAction(
                    nameof(GetPaidFTPRecordDB),
                    new { id = paidRecord.Id },
                    paidRecord);
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate") == true
                                            || ex.InnerException?.Message.Contains("UNIQUE") == true)
            {
                _logger.LogWarning(ex, "建立已付款記錄失敗：記錄重複，支票號碼: {CheckNo}", paidRecord.checkNo);
                return Conflict(new
                {
                    error = "已存在相同的付款記錄",
                    checkNo = paidRecord.checkNo
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "建立已付款記錄時發生錯誤");
                return StatusCode(500, new { error = "建立已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 刪除已付款記錄
        /// </summary>
        /// <param name="id">要刪除的記錄 ID</param>
        /// <returns>無內容（204）表示刪除成功</returns>
        /// <response code="204">成功刪除記錄</response>
        /// <response code="404">找不到指定的記錄</response>
        /// <response code="500">刪除過程發生錯誤</response>
        /// <remarks>
        /// <para><strong>⚠️ 嚴重警告：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>此操作無法復原</strong>，刪除後資料將永久遺失</item>
        ///   <item>刪除已付款記錄可能導致會計資料不一致</item>
        ///   <item>可能影響對帳作業、財務報表等重要業務</item>
        ///   <item>建議使用「軟刪除」（標記為已刪除）而非實際刪除</item>
        /// </list>
        /// <para><strong>適用場景（僅限）：</strong></para>
        /// <list type="bullet">
        ///   <item>測試環境清理測試資料</item>
        ///   <item>誤建立的重複記錄（經主管核准）</item>
        ///   <item>資料匯入錯誤需要重新匯入</item>
        ///   <item>系統維護作業（經授權）</item>
        /// </list>
        /// <para><strong>建議的替代方案：</strong></para>
        /// <para>建議在 PaidFTPRecord 模型中加入 IsDeleted 欄位，使用軟刪除方式標記記錄為已刪除，而非實際從資料庫移除。</para>
        /// <para><strong>權限控制：</strong></para>
        /// <para>此操作應受到嚴格的權限控制，建議僅系統管理員或具有特殊授權的帳號才能執行。</para>
        /// <para><strong>稽核要求：</strong></para>
        /// <para>執行刪除操作時，建議記錄以下資訊到稽核日誌：</para>
        /// <list type="bullet">
        ///   <item>操作人員帳號</item>
        ///   <item>刪除時間</item>
        ///   <item>被刪除的記錄完整內容（JSON 格式）</item>
        ///   <item>刪除原因</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // C# 刪除範例（含確認）
        /// var record = await GetPaidRecordAsync(1001);
        /// 
        /// // 顯示確認對話框
        /// if (MessageBox.Show(
        ///     $"確定要刪除支票 {record.CheckNo} 的付款記錄嗎？\n" +
        ///     $"金額：{record.Amt:N0}\n" +
        ///     $"付款日期：{record.PaidDate}\n\n" +
        ///     "此操作無法復原！",
        ///     "確認刪除",
        ///     MessageBoxButtons.YesNo,
        ///     MessageBoxIcon.Warning) == DialogResult.Yes)
        /// {
        ///     var response = await httpClient.DeleteAsync($"/api/PaidFTPRecordDBs/{record.Id}");
        ///     
        ///     if (response.StatusCode == HttpStatusCode.NoContent)
        ///     {
        ///         // 記錄稽核日誌
        ///         await AuditLog.LogAsync($"刪除已付款記錄：{JsonSerializer.Serialize(record)}");
        ///         Console.WriteLine("刪除成功");
        ///     }
        /// }
        /// </code>
        /// </example>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeletePaidFTPRecordDB(int id, CancellationToken ct = default)
        {
            try
            {
                _logger.LogWarning("嘗試刪除已付款記錄，ID: {Id}", id);

                var paidRecord = await _context.PaidFTPRecordDBs.FindAsync(new object[] { id }, ct);

                if (paidRecord == null)
                {
                    _logger.LogWarning("刪除失敗：找不到記錄，ID: {Id}", id);
                    return NotFound(new { error = "找不到指定的已付款記錄", id });
                }

                // 記錄被刪除的資料（用於稽核）
                var deletedData = System.Text.Json.JsonSerializer.Serialize(paidRecord);
                _logger.LogWarning("刪除已付款記錄，ID: {Id}, 支票號碼: {CheckNo}, 資料: {Data}",
                    id, paidRecord.checkNo, deletedData);

                _context.PaidFTPRecordDBs.Remove(paidRecord);
                await _context.SaveChangesAsync(ct);

                _logger.LogWarning("已成功刪除已付款記錄，ID: {Id}", id);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "刪除已付款記錄時發生錯誤，ID: {Id}", id);
                return StatusCode(500, new { error = "刪除已付款記錄失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 檢查指定 ID 的記錄是否存在
        /// </summary>
        /// <param name="id">記錄 ID</param>
        /// <returns>true 表示存在，false 表示不存在</returns>
        private async Task<bool> PaidFTPRecordDBExists(int id, CancellationToken ct = default)
        {
            return await _context.PaidFTPRecordDBs.AnyAsync(e => e.Id == id, ct);
        }
    }
}