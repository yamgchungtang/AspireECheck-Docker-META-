using FeelSharp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// EC02（參加銀行分行代碼檔 bkbr.txt）明細的 CRUD／查詢 API。對應 DB 版本 <see cref="Ec02BranchDetailDB"/>
    /// （繼承自 NIECheckCommon.Common.Ec02BranchDetail，原始類別仍只用於
    /// EcCommonDataGenerators 產生正式批次檔，兩者互不影響 —— 詳見
    /// NIECheckCommon/Models/EcCommonDataDBModels.cs 的說明）。
    /// </summary>
    /// <remarks>
    /// 自然鍵：BranchCode（唯一索引設定在本專案 Identity_DbContext.OnModelCreating）。
    /// Create／Update 皆會檢查自然鍵不可重複。
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class Ec02BranchDetailsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<Ec02BranchDetailsController> _logger;

        public Ec02BranchDetailsController(Identity_DbContext context, ILogger<Ec02BranchDetailsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary> 取得所有 EC02（參加銀行分行代碼檔 bkbr.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec02BranchDetails/GetAll </remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Ec02BranchDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec02BranchDetailDB>>> GetAll(CancellationToken ct = default)
        {
            var list = await _context.Ec02BranchDetails.OrderBy(e => e.BranchCode).ToListAsync(ct);
            return Ok(list);
        }

        /// <summary> 依 Id 取得單筆 EC02（參加銀行分行代碼檔 bkbr.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec02BranchDetails/GetById/5 </remarks>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Ec02BranchDetailDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Ec02BranchDetailDB>> GetById(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec02BranchDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec02BranchDetailDB not found", id });
            }
            return Ok(entity);
        }

        /// <summary> 依條件查詢 EC02（參加銀行分行代碼檔 bkbr.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾）。 </summary>
        /// <remarks> POST: api/Ec02BranchDetails/Query </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(IEnumerable<Ec02BranchDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec02BranchDetailDB>>> Query([FromBody] Ec02BranchDetailDBQueryFilter filter, CancellationToken ct = default)
        {
            if (filter == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            try
            {
                var query = _context.Ec02BranchDetails.AsQueryable();

                if (filter.BranchCode != null)
                    query = query.Where(e => e.BranchCode == filter.BranchCode);
                if (filter.HeadBankCode != null)
                    query = query.Where(e => e.HeadBankCode == filter.HeadBankCode);
                if (!string.IsNullOrWhiteSpace(filter.BranchShortName))
                    query = query.Where(e => e.BranchShortName.Contains(filter.BranchShortName));
                if (filter.ActivateDate != null)
                    query = query.Where(e => e.ActivateDate == filter.ActivateDate);
                if (filter.DeactivateDate != null)
                    query = query.Where(e => e.DeactivateDate == filter.DeactivateDate);
                if (filter.ExchangeZoneCode != null)
                    query = query.Where(e => e.ExchangeZoneCode == filter.ExchangeZoneCode);
                if (filter.CityCode != null)
                    query = query.Where(e => e.CityCode == filter.CityCode);
                if (!string.IsNullOrWhiteSpace(filter.SyncWithHeadBank))
                    query = query.Where(e => e.SyncWithHeadBank == filter.SyncWithHeadBank);

                var result = await query.OrderBy(e => e.BranchCode).ToListAsync(ct);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying Ec02BranchDetailDB");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件查詢 EC02（參加銀行分行代碼檔 bkbr.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾），分頁後再用 FEEL
        /// (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝Ec02BranchDetailDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <remarks> POST: api/Ec02BranchDetails/QueryThenFeel </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(List<Ec02BranchDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<Ec02BranchDetailDB>>> QueryThenFeel([FromBody] Ec02BranchDetailDBQueryFilterEx filter, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (filter == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = filter.PageSize < 1 ? 50 : Math.Min(filter.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = filter.Page < 1 ? 1 : Math.Min(filter.Page, maxPage);

            try
            {
                var query = _context.Ec02BranchDetails.AsQueryable();

                if (filter.BranchCode != null)
                    query = query.Where(e => e.BranchCode == filter.BranchCode);
                if (filter.HeadBankCode != null)
                    query = query.Where(e => e.HeadBankCode == filter.HeadBankCode);
                if (!string.IsNullOrWhiteSpace(filter.BranchShortName))
                    query = query.Where(e => e.BranchShortName.Contains(filter.BranchShortName));
                if (filter.ActivateDate != null)
                    query = query.Where(e => e.ActivateDate == filter.ActivateDate);
                if (filter.DeactivateDate != null)
                    query = query.Where(e => e.DeactivateDate == filter.DeactivateDate);
                if (filter.ExchangeZoneCode != null)
                    query = query.Where(e => e.ExchangeZoneCode == filter.ExchangeZoneCode);
                if (filter.CityCode != null)
                    query = query.Where(e => e.CityCode == filter.CityCode);
                if (!string.IsNullOrWhiteSpace(filter.SyncWithHeadBank))
                    query = query.Where(e => e.SyncWithHeadBank == filter.SyncWithHeadBank);

                List<Ec02BranchDetailDB> allRows = await query
                    .OrderBy(e => e.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                // 未提供 strFeel：直接回傳這一頁未經 FEEL 篩選的結果，不呼叫 FEEL 引擎。
                if (string.IsNullOrEmpty(strFeel))
                {
                    return allRows;
                }

                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                };

                var engine = FeelEngine.Create();
                var matched = new List<Ec02BranchDetailDB>();
                string? firstError = null;
                int successCount = 0;

                foreach (var row in allRows)
                {
                    try
                    {
                        var context = System.Text.Json.JsonSerializer.SerializeToElement(row, jsonOptions);
                        var result = engine.EvaluateExpression(strFeel, context);

                        if (result.IsSuccess)
                        {
                            successCount++;
                            if (IsFeelTrue(result.Value))
                            {
                                matched.Add(row);
                            }
                        }
                        else if (firstError == null)
                        {
                            firstError = "FeelSharp 回報 IsSuccess=false（運算式語法或引用的屬性名稱可能有誤，請檢查 strFeel）。";
                        }
                    }
                    catch (Exception ex) when (firstError == null)
                    {
                        firstError = ex.Message;
                    }
                }

                return Ok(matched);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in QueryThenFeel");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>把 FeelSharp <c>EvaluateExpression</c> 回傳結果的 <c>Value</c>（型別是 object，依運算結果
        /// 可能是 bool、JsonElement（true/false）、或字串 "true"/"false"）轉成布林值。</summary>
        private static bool IsFeelTrue(object? value)
        {
            return value switch
            {
                bool b => b,
                System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.False => false,
                string s when bool.TryParse(s, out var b) => b,
                // FeelSharp wraps results in its own value types (e.g. FeelSharp.BooleanValue), whose
                // ToString() renders "true"/"false" - fall back to that instead of always returning false.
                _ => value != null && bool.TryParse(value.ToString(), out var parsed) && parsed,
            };
        }

        /// <summary> 新增一筆 EC02（參加銀行分行代碼檔 bkbr.txt） 明細。自然鍵（BranchCode）重複時回傳 400。 </summary>
        /// <remarks> POST: api/Ec02BranchDetails/Create </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(Ec02BranchDetailDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Ec02BranchDetailDB>> Create([FromBody] Ec02BranchDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            var duplicate = await _context.Ec02BranchDetails.AnyAsync(e => e.BranchCode == incoming.BranchCode, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（BranchCode）已存在，請改用 Update。" });
            }

            incoming.Id = 0; // Id 由資料庫產生，忽略呼叫端傳入的值。
            _context.Ec02BranchDetails.Add(incoming);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = incoming.Id }, incoming);
        }

        /// <summary> 更新指定 Id 的 EC02（參加銀行分行代碼檔 bkbr.txt） 明細。 </summary>
        /// <remarks> PUT: api/Ec02BranchDetails/Update/5 </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(long id, [FromBody] Ec02BranchDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null || id != incoming.Id)
            {
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = incoming?.Id });
            }

            var existing = await _context.Ec02BranchDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (existing == null)
            {
                return NotFound(new { error = "Ec02BranchDetailDB not found", id });
            }

            var duplicate = await _context.Ec02BranchDetails.AnyAsync(e => e.Id != id && e.BranchCode == incoming.BranchCode, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（BranchCode）已被其他記錄使用。" });
            }

            _context.Entry(existing).CurrentValues.SetValues(incoming);

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Ec02BranchDetails.AnyAsync(e => e.Id == id, ct))
                {
                    return NotFound(new { error = "Ec02BranchDetailDB was deleted by another request", id });
                }
                return Conflict(new { error = "Concurrency conflict, please reload and try again.", id });
            }

            return Ok(existing);
        }

        /// <summary> 刪除指定 Id 的 EC02（參加銀行分行代碼檔 bkbr.txt） 明細。 </summary>
        /// <remarks> DELETE: api/Ec02BranchDetails/Delete/5 </remarks>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec02BranchDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec02BranchDetailDB not found", id });
            }

            _context.Ec02BranchDetails.Remove(entity);
            await _context.SaveChangesAsync(ct);

            return Ok(new { message = "Ec02BranchDetailDB deleted successfully", id });
        }
    }

    /// <summary> <see cref="Ec02BranchDetailsController.Query"/> 的過濾條件；所有欄位皆可選，未指定（null／空白）者不參與過濾。 </summary>
    public class Ec02BranchDetailDBQueryFilter
    {
        public long? BranchCode { get; set; }
        public long? HeadBankCode { get; set; }
        public string? BranchShortName { get; set; }
        public long? ActivateDate { get; set; }
        public long? DeactivateDate { get; set; }
        public long? ExchangeZoneCode { get; set; }
        public long? CityCode { get; set; }
        public string? SyncWithHeadBank { get; set; }
    }
    /// <summary> <see cref="Ec02BranchDetailsController.QueryThenFeel"/> 的過濾條件；繼承 <see cref="Ec02BranchDetailDBQueryFilter"/> 並加上分頁參數。 </summary>
    public class Ec02BranchDetailDBQueryFilterEx : Ec02BranchDetailDBQueryFilter
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}