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
    /// EC06（交換區碼檔 exchcode.txt）明細的 CRUD／查詢 API。對應 DB 版本 <see cref="Ec06ExchangeZoneDetailDB"/>
    /// （繼承自 NIECheckCommon.Common.Ec06ExchangeZoneDetail，原始類別仍只用於
    /// EcCommonDataGenerators 產生正式批次檔，兩者互不影響 —— 詳見
    /// NIECheckCommon/Models/EcCommonDataDBModels.cs 的說明）。
    /// </summary>
    /// <remarks>
    /// CHANGED (2026-10-29): natural key widened from ExchangeZoneCode alone to the composite
    /// (ExchangeZoneCode, ExchangeZoneName) - EcZoneAndCitySeedData.ExchangeZones was restructured
    /// to one row PER CITY (see NIECheckCommon/Common/EcCommonDataSeed.cs), so the same
    /// ExchangeZoneCode now legitimately repeats across several rows, one per city in that zone;
    /// only the (code, name) pair together identifies a single row. Identity_DbContext's
    /// OnModelCreating index for this entity was changed the same way (HasIndex over both columns),
    /// so Create/Update's own duplicate checks below now match the index exactly.
    /// 自然鍵：(ExchangeZoneCode, ExchangeZoneName) 複合鍵（唯一索引設定在本專案
    /// Identity_DbContext.OnModelCreating）。Create／Update 皆會檢查自然鍵不可重複。
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class Ec06ExchangeZoneDetailsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<Ec06ExchangeZoneDetailsController> _logger;

        public Ec06ExchangeZoneDetailsController(Identity_DbContext context, ILogger<Ec06ExchangeZoneDetailsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary> 取得所有 EC06（交換區碼檔 exchcode.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec06ExchangeZoneDetails/GetAll </remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Ec06ExchangeZoneDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec06ExchangeZoneDetailDB>>> GetAll(CancellationToken ct = default)
        {
            var list = await _context.Ec06ExchangeZoneDetails.OrderBy(e => e.ExchangeZoneCode).ToListAsync(ct);
            return Ok(list);
        }

        /// <summary> 依 Id 取得單筆 EC06（交換區碼檔 exchcode.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec06ExchangeZoneDetails/GetById/5 </remarks>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Ec06ExchangeZoneDetailDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Ec06ExchangeZoneDetailDB>> GetById(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec06ExchangeZoneDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec06ExchangeZoneDetailDB not found", id });
            }
            return Ok(entity);
        }

        /// <summary> 依條件查詢 EC06（交換區碼檔 exchcode.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾）。 </summary>
        /// <remarks> POST: api/Ec06ExchangeZoneDetails/Query </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(IEnumerable<Ec06ExchangeZoneDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec06ExchangeZoneDetailDB>>> Query([FromBody] Ec06ExchangeZoneDetailDBQueryFilter filter, CancellationToken ct = default)
        {
            if (filter == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            try
            {
                var query = _context.Ec06ExchangeZoneDetails.AsQueryable();

                if (filter.ExchangeZoneCode != null)
                    query = query.Where(e => e.ExchangeZoneCode == filter.ExchangeZoneCode);
                if (!string.IsNullOrWhiteSpace(filter.ExchangeZoneName))
                    query = query.Where(e => e.ExchangeZoneName.Contains(filter.ExchangeZoneName));

                var result = await query.OrderBy(e => e.ExchangeZoneCode).ToListAsync(ct);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying Ec06ExchangeZoneDetailDB");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件查詢 EC06（交換區碼檔 exchcode.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾），分頁後再用 FEEL
        /// (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝Ec06ExchangeZoneDetailDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <remarks> POST: api/Ec06ExchangeZoneDetails/QueryThenFeel </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(List<Ec06ExchangeZoneDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<Ec06ExchangeZoneDetailDB>>> QueryThenFeel([FromBody] Ec06ExchangeZoneDetailDBQueryFilterEx filter, [FromQuery] string? strFeel = null, CancellationToken ct = default)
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
                var query = _context.Ec06ExchangeZoneDetails.AsQueryable();

                if (filter.ExchangeZoneCode != null)
                    query = query.Where(e => e.ExchangeZoneCode == filter.ExchangeZoneCode);
                if (!string.IsNullOrWhiteSpace(filter.ExchangeZoneName))
                    query = query.Where(e => e.ExchangeZoneName.Contains(filter.ExchangeZoneName));

                List<Ec06ExchangeZoneDetailDB> allRows = await query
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
                var matched = new List<Ec06ExchangeZoneDetailDB>();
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

        /// <summary> 新增一筆 EC06（交換區碼檔 exchcode.txt） 明細。自然鍵（ExchangeZoneCode + ExchangeZoneName）重複時回傳 400。 </summary>
        /// <remarks> POST: api/Ec06ExchangeZoneDetails/Create </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(Ec06ExchangeZoneDetailDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Ec06ExchangeZoneDetailDB>> Create([FromBody] Ec06ExchangeZoneDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            // CHANGED (2026-10-29): natural key is now the composite (ExchangeZoneCode, ExchangeZoneName) -
            // see this controller's class-level remarks. A second city sharing the same zone code is
            // now expected and must be allowed; only an exact (code, name) repeat is a true duplicate.
            var duplicate = await _context.Ec06ExchangeZoneDetails.AnyAsync(e =>
                e.ExchangeZoneCode == incoming.ExchangeZoneCode && e.ExchangeZoneName == incoming.ExchangeZoneName, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（ExchangeZoneCode + ExchangeZoneName）已存在，請改用 Update。" });
            }

            incoming.Id = 0; // Id 由資料庫產生，忽略呼叫端傳入的值。
            _context.Ec06ExchangeZoneDetails.Add(incoming);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = incoming.Id }, incoming);
        }

        /// <summary> 更新指定 Id 的 EC06（交換區碼檔 exchcode.txt） 明細。 </summary>
        /// <remarks> PUT: api/Ec06ExchangeZoneDetails/Update/5 </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(long id, [FromBody] Ec06ExchangeZoneDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null || id != incoming.Id)
            {
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = incoming?.Id });
            }

            var existing = await _context.Ec06ExchangeZoneDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (existing == null)
            {
                return NotFound(new { error = "Ec06ExchangeZoneDetailDB not found", id });
            }

            // CHANGED (2026-10-29): same composite-key widening as Create above.
            var duplicate = await _context.Ec06ExchangeZoneDetails.AnyAsync(e =>
                e.Id != id && e.ExchangeZoneCode == incoming.ExchangeZoneCode && e.ExchangeZoneName == incoming.ExchangeZoneName, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（ExchangeZoneCode + ExchangeZoneName）已被其他記錄使用。" });
            }

            _context.Entry(existing).CurrentValues.SetValues(incoming);

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Ec06ExchangeZoneDetails.AnyAsync(e => e.Id == id, ct))
                {
                    return NotFound(new { error = "Ec06ExchangeZoneDetailDB was deleted by another request", id });
                }
                return Conflict(new { error = "Concurrency conflict, please reload and try again.", id });
            }

            return Ok(existing);
        }

        /// <summary> 刪除指定 Id 的 EC06（交換區碼檔 exchcode.txt） 明細。 </summary>
        /// <remarks> DELETE: api/Ec06ExchangeZoneDetails/Delete/5 </remarks>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec06ExchangeZoneDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec06ExchangeZoneDetailDB not found", id });
            }

            _context.Ec06ExchangeZoneDetails.Remove(entity);
            await _context.SaveChangesAsync(ct);

            return Ok(new { message = "Ec06ExchangeZoneDetailDB deleted successfully", id });
        }
    }

    /// <summary> <see cref="Ec06ExchangeZoneDetailsController.Query"/> 的過濾條件；所有欄位皆可選，未指定（null／空白）者不參與過濾。 </summary>
    public class Ec06ExchangeZoneDetailDBQueryFilter
    {
        // CHANGE (2026-10-29): long? -> string?, to match Ec06ExchangeZoneDetailDB.ExchangeZoneCode's
        // own type change (see EcCommonDataModels.cs; same fix already applied to the identically-named
        // class in NIECheck's own Ec06ExchangeZoneDetailsController.cs). The query.Where(e =>
        // e.ExchangeZoneCode == filter.ExchangeZoneCode) comparison below works unchanged either way -
        // EF Core translates a string == string comparison to SQL just as it did for long == long.
        public string? ExchangeZoneCode { get; set; }
        public string? ExchangeZoneName { get; set; }
    }
    /// <summary> <see cref="Ec06ExchangeZoneDetailsController.QueryThenFeel"/> 的過濾條件；繼承 <see cref="Ec06ExchangeZoneDetailDBQueryFilter"/> 並加上分頁參數。 </summary>
    public class Ec06ExchangeZoneDetailDBQueryFilterEx : Ec06ExchangeZoneDetailDBQueryFilter
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}