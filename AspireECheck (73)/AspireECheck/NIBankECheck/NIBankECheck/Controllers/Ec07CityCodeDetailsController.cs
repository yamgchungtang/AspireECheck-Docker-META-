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
    /// EC07（縣市代碼檔 citycode.txt）明細的 CRUD／查詢 API。對應 DB 版本 <see cref="Ec07CityCodeDetailDB"/>
    /// （繼承自 NIECheckCommon.Common.Ec07CityCodeDetail，原始類別仍只用於
    /// EcCommonDataGenerators 產生正式批次檔，兩者互不影響 —— 詳見
    /// NIECheckCommon/Models/EcCommonDataDBModels.cs 的說明）。
    /// </summary>
    /// <remarks>
    /// 自然鍵：CityCode（唯一索引設定在本專案 Identity_DbContext.OnModelCreating）。
    /// Create／Update 皆會檢查自然鍵不可重複。
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class Ec07CityCodeDetailsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<Ec07CityCodeDetailsController> _logger;

        public Ec07CityCodeDetailsController(Identity_DbContext context, ILogger<Ec07CityCodeDetailsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary> 取得所有 EC07（縣市代碼檔 citycode.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec07CityCodeDetails/GetAll </remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Ec07CityCodeDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec07CityCodeDetailDB>>> GetAll(CancellationToken ct = default)
        {
            var list = await _context.Ec07CityCodeDetails.OrderBy(e => e.CityCode).ToListAsync(ct);
            return Ok(list);
        }

        /// <summary> 依 Id 取得單筆 EC07（縣市代碼檔 citycode.txt） 明細。 </summary>
        /// <remarks> GET: api/Ec07CityCodeDetails/GetById/5 </remarks>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Ec07CityCodeDetailDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Ec07CityCodeDetailDB>> GetById(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec07CityCodeDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec07CityCodeDetailDB not found", id });
            }
            return Ok(entity);
        }

        /// <summary> 依條件查詢 EC07（縣市代碼檔 citycode.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾）。 </summary>
        /// <remarks> POST: api/Ec07CityCodeDetails/Query </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(IEnumerable<Ec07CityCodeDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Ec07CityCodeDetailDB>>> Query([FromBody] Ec07CityCodeDetailDBQueryFilter filter, CancellationToken ct = default)
        {
            if (filter == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            try
            {
                var query = _context.Ec07CityCodeDetails.AsQueryable();

                if (filter.CityCode != null)
                    query = query.Where(e => e.CityCode == filter.CityCode);
                if (!string.IsNullOrWhiteSpace(filter.CityName))
                    query = query.Where(e => e.CityName.Contains(filter.CityName));

                var result = await query.OrderBy(e => e.CityCode).ToListAsync(ct);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying Ec07CityCodeDetailDB");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件查詢 EC07（縣市代碼檔 citycode.txt） 明細（所有欄位皆為可選，未指定的欄位不參與過濾），分頁後再用 FEEL
        /// (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝Ec07CityCodeDetailDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <remarks> POST: api/Ec07CityCodeDetails/QueryThenFeel </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(List<Ec07CityCodeDetailDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<Ec07CityCodeDetailDB>>> QueryThenFeel([FromBody] Ec07CityCodeDetailDBQueryFilterEx filter, [FromQuery] string? strFeel = null, CancellationToken ct = default)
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
                var query = _context.Ec07CityCodeDetails.AsQueryable();

                if (filter.CityCode != null)
                    query = query.Where(e => e.CityCode == filter.CityCode);
                if (!string.IsNullOrWhiteSpace(filter.CityName))
                    query = query.Where(e => e.CityName.Contains(filter.CityName));

                List<Ec07CityCodeDetailDB> allRows = await query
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
                var matched = new List<Ec07CityCodeDetailDB>();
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

        /// <summary> 新增一筆 EC07（縣市代碼檔 citycode.txt） 明細。自然鍵（CityCode）重複時回傳 400。 </summary>
        /// <remarks> POST: api/Ec07CityCodeDetails/Create </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(Ec07CityCodeDetailDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Ec07CityCodeDetailDB>> Create([FromBody] Ec07CityCodeDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            var duplicate = await _context.Ec07CityCodeDetails.AnyAsync(e => e.CityCode == incoming.CityCode, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（CityCode）已存在，請改用 Update。" });
            }

            incoming.Id = 0; // Id 由資料庫產生，忽略呼叫端傳入的值。
            _context.Ec07CityCodeDetails.Add(incoming);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = incoming.Id }, incoming);
        }

        /// <summary> 更新指定 Id 的 EC07（縣市代碼檔 citycode.txt） 明細。 </summary>
        /// <remarks> PUT: api/Ec07CityCodeDetails/Update/5 </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(long id, [FromBody] Ec07CityCodeDetailDB incoming, CancellationToken ct = default)
        {
            if (incoming == null || id != incoming.Id)
            {
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = incoming?.Id });
            }

            var existing = await _context.Ec07CityCodeDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (existing == null)
            {
                return NotFound(new { error = "Ec07CityCodeDetailDB not found", id });
            }

            var duplicate = await _context.Ec07CityCodeDetails.AnyAsync(e => e.Id != id && e.CityCode == incoming.CityCode, ct);
            if (duplicate)
            {
                return BadRequest(new { error = "自然鍵（CityCode）已被其他記錄使用。" });
            }

            _context.Entry(existing).CurrentValues.SetValues(incoming);

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Ec07CityCodeDetails.AnyAsync(e => e.Id == id, ct))
                {
                    return NotFound(new { error = "Ec07CityCodeDetailDB was deleted by another request", id });
                }
                return Conflict(new { error = "Concurrency conflict, please reload and try again.", id });
            }

            return Ok(existing);
        }

        /// <summary> 刪除指定 Id 的 EC07（縣市代碼檔 citycode.txt） 明細。 </summary>
        /// <remarks> DELETE: api/Ec07CityCodeDetails/Delete/5 </remarks>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
        {
            var entity = await _context.Ec07CityCodeDetails.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entity == null)
            {
                return NotFound(new { error = "Ec07CityCodeDetailDB not found", id });
            }

            _context.Ec07CityCodeDetails.Remove(entity);
            await _context.SaveChangesAsync(ct);

            return Ok(new { message = "Ec07CityCodeDetailDB deleted successfully", id });
        }
    }

    /// <summary> <see cref="Ec07CityCodeDetailsController.Query"/> 的過濾條件；所有欄位皆可選，未指定（null／空白）者不參與過濾。 </summary>
    public class Ec07CityCodeDetailDBQueryFilter
    {
        public long? CityCode { get; set; }
        public string? CityName { get; set; }
    }
    /// <summary> <see cref="Ec07CityCodeDetailsController.QueryThenFeel"/> 的過濾條件；繼承 <see cref="Ec07CityCodeDetailDBQueryFilter"/> 並加上分頁參數。 </summary>
    public class Ec07CityCodeDetailDBQueryFilterEx : Ec07CityCodeDetailDBQueryFilter
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}