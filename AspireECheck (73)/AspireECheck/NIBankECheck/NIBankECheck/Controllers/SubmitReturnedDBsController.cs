using FeelSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 提出退票電子資料檔（SubmitReturnedDB）管理 API 控制器。
    /// 提供完整 CRUD 操作，以及依處理日期/收件日期查詢的篩選功能。
    /// </summary>
    /// <remarks>
    /// 跟 <see cref="UnsignedData8DBsController"/> 同屬「API9-API11」這組、同一個 <see cref="Identity_DbContext"/>
    /// （見 Identity_DbContext.cs 的 OnModelCreating：SubmitReturnedDB 跟 UnsignedData8DB 用的是同一套
    /// HasMany/WithOne/HasForeignKey/OnDelete(Cascade) 設定），所以這個 controller 直接比照
    /// UnsignedData8DBsController 的寫法與慣例（路由樣式、ValidationHelper、CollectionSyncHelper）。
    /// <para><strong>API 路由：</strong>所有端點使用 <c>/api/SubmitReturnedDBs/{action}</c> 格式的路由。</para>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class SubmitReturnedDBsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<SubmitReturnedDBsController> _logger;

        public SubmitReturnedDBsController(Identity_DbContext context, ILogger<SubmitReturnedDBsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有提出退票電子資料檔記錄（不含子集合 ListSubmitReturnedDBProcesseds，列表用途不需要）。
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<SubmitReturnedDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<SubmitReturnedDB>>> GetSubmitReturnedDBs(CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving all SubmitReturnedDB records");
            return Ok(await _context.SubmitReturnedDBs.ToListAsync(ct));
        }

        /// <summary>
        /// 依 ID 取得單筆提出退票電子資料檔，含子集合 ListSubmitReturnedDBProcesseds。
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(SubmitReturnedDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SubmitReturnedDB>> GetSubmitReturnedDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving SubmitReturnedDB with ID: {Id}", id);

            var submitReturnedDB = await _context.SubmitReturnedDBs
                .Include(x => x.ListSubmitReturnedDBProcesseds)
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (submitReturnedDB == null)
            {
                _logger.LogWarning("SubmitReturnedDB with ID {Id} not found", id);
                return NotFound(new { error = "SubmitReturnedDB not found", id });
            }

            return Ok(submitReturnedDB);
        }

        /// <summary>
        /// 更新指定 ID 的提出退票電子資料檔（含子集合 ListSubmitReturnedDBProcesseds 自動同步）。
        /// </summary>
        /// <remarks>
        /// 載入 existing 時刻意加上 <c>.Include(x =&gt; x.ListSubmitReturnedDBProcesseds)</c>——
        /// <see cref="UnsignedData8DBsController.PutUnsignedData8DB"/> 沒有加這個 Include，雖然它自己的註解說
        /// 「這裡呼叫對這個型別是 no-op」，但 UnsignedData8DB 其實也有 ListUnsignedData8DBProcesseds 子集合，
        /// CollectionSyncHelper.SyncChildCollections 比對屬性名稱用的是 StartsWith(..., OrdinalIgnoreCase)，
        /// 「List」前綴一樣會比對到，並不是真的 no-op；沒有 Include 的結果是 existingList 永遠是 null、
        /// existingById 永遠是空的，所以每次 PUT 都會把 incoming 的子項目當成「新增」直接 Add 進去——
        /// 同一筆資料重複 PUT 幾次，子表就會被插入幾次重複的列。這裡補上 Include 避免同樣的問題。
        /// </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutSubmitReturnedDB(long id, SubmitReturnedDB submitReturnedDB, CancellationToken ct = default)
        {
            if (id != submitReturnedDB.Id)
            {
                _logger.LogWarning("ID mismatch: URL ID {UrlId} != Body ID {BodyId}", id, submitReturnedDB.Id);
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = submitReturnedDB.Id });
            }

            var existing = await _context.SubmitReturnedDBs
                .Include(x => x.ListSubmitReturnedDBProcesseds)
                .FirstOrDefaultAsync(b => b.Id == id, ct);

            if (existing == null)
            {
                _logger.LogWarning("SubmitReturnedDB with ID {Id} not found", id);
                return NotFound(new { error = "SubmitReturnedDB not found", id });
            }

            try
            {
                var (success, error) = ValidationHelper.ValidateModelRecursive<SubmitReturnedDB>(submitReturnedDB);
                if (!success)
                {
                    _logger.LogWarning("Invalid model state for SubmitReturnedDB ID {Id}", id);
                    return BadRequest(ModelState);
                }

                _context.Entry(existing).CurrentValues.SetValues(submitReturnedDB);

                _context.SyncChildCollections(existing, submitReturnedDB);

                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully updated SubmitReturnedDB {Id}", id);

                return Ok(new
                {
                    message = "SubmitReturnedDB updated successfully",
                    data = existing
                });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(ex, "Concurrency conflict while updating SubmitReturnedDB {Id}", id);

                if (!SubmitReturnedDBExists(id))
                {
                    return NotFound(new { error = "SubmitReturnedDB was deleted by another user", id });
                }
                else
                {
                    return Conflict(new
                    {
                        error = "Concurrency conflict",
                        message = "The record was modified by another user. Please reload and try again.",
                        id
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating SubmitReturnedDB {Id}", id);

                return StatusCode(500, new
                {
                    error = "An error occurred while updating the SubmitReturnedDB",
                    details = ex.Message
                });
            }
        }

        /// <summary>
        /// 新增提出退票電子資料檔記錄。
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(SubmitReturnedDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<SubmitReturnedDB>> PostSubmitReturnedDB(SubmitReturnedDB submitReturnedDB, CancellationToken ct = default)
        {
            var (success, error) = ValidationHelper.ValidateModelRecursive<SubmitReturnedDB>(submitReturnedDB);
            if (!success)
            {
                _logger.LogWarning("Invalid model state for SubmitReturnedDB");
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Creating new SubmitReturnedDB");

            _context.SubmitReturnedDBs.Add(submitReturnedDB);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully created SubmitReturnedDB with ID {Id}", submitReturnedDB.Id);

            return CreatedAtAction(nameof(GetSubmitReturnedDB), new { id = submitReturnedDB.Id }, submitReturnedDB);
        }

        /// <summary>
        /// 刪除指定 ID 的提出退票電子資料檔記錄（子集合 ListSubmitReturnedDBProcesseds 會因
        /// Identity_DbContext 設定的 OnDelete(Cascade) 一併刪除）。
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteSubmitReturnedDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Attempting to delete SubmitReturnedDB with ID {Id}", id);

            var submitReturnedDB = await _context.SubmitReturnedDBs.FindAsync(id, ct);
            if (submitReturnedDB == null)
            {
                _logger.LogWarning("SubmitReturnedDB with ID {Id} not found for deletion", id);
                return NotFound(new { error = "SubmitReturnedDB not found", id });
            }

            _context.SubmitReturnedDBs.Remove(submitReturnedDB);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully deleted SubmitReturnedDB with ID {Id}", id);

            return Ok(new { message = "SubmitReturnedDB deleted successfully", id });
        }

        /// <summary>
        /// 依 <see cref="SubmitReturnedDBQuery"/>（處理日期／收件日期）查詢提出退票電子資料檔。
        /// 兩個欄位都是可選的精確比對（null 時不加入該條件），不是日期範圍查詢——
        /// 跟 SubmitReturnedDBQuery 本身目前只定義 ProcessDate/ReceiveDate 兩個單值欄位（不是
        /// ProcessDateBegin/End 這種範圍組）一致；若之後要支援範圍查詢，要先在 SubmitReturnedDBQuery
        /// （XChangeDBModels.cs）加上對應的 Begin/End 欄位。
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<List<SubmitReturnedDB>>> QuerySubmitReturnedDB(SubmitReturnedDBQuery submitReturnedDBQuery, CancellationToken ct = default)
        {
            List<SubmitReturnedDB> listSubmitReturnedDB = new();
            try
            {
                var query = _context.SubmitReturnedDBs
                    .Include(x => x.ListSubmitReturnedDBProcesseds)
                    .AsQueryable();

                if (submitReturnedDBQuery.ProcessDate != null)
                    query = query.Where(c => c.ProcessDate == submitReturnedDBQuery.ProcessDate);

                if (submitReturnedDBQuery.ReceiveDate != null)
                    query = query.Where(c => c.ReceiveDate == submitReturnedDBQuery.ReceiveDate);

                listSubmitReturnedDB = await query.ToListAsync(ct);

                return Ok(listSubmitReturnedDB);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying SubmitReturnedDB");
                return BadRequest(listSubmitReturnedDB);
            }
        }

        /// <summary>
        /// 依 <see cref="SubmitReturnedDBQueryEx"/>（處理日期／收件日期＋分頁參數）查詢提出退票電子資料檔，
        /// 分頁後再用 FEEL (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。
        /// 未提供 strFeel 時，直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="submitReturnedDBQuery">包含查詢條件與分頁參數（Page、PageSize）的物件。</param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝SubmitReturnedDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        [HttpPost]
        public async Task<ActionResult<List<SubmitReturnedDB>>> QuerySubmitReturnedDBThenFeel(SubmitReturnedDBQueryEx submitReturnedDBQuery, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (submitReturnedDBQuery == null)
            {
                _logger.LogWarning("QuerySubmitReturnedDBThenFeel called with null request body");
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = submitReturnedDBQuery.PageSize < 1 ? 50 : Math.Min(submitReturnedDBQuery.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = submitReturnedDBQuery.Page < 1 ? 1 : Math.Min(submitReturnedDBQuery.Page, maxPage);

            try
            {
                var query = _context.SubmitReturnedDBs
                    .Include(x => x.ListSubmitReturnedDBProcesseds)
                    .AsQueryable();

                if (submitReturnedDBQuery.ProcessDate != null)
                    query = query.Where(c => c.ProcessDate == submitReturnedDBQuery.ProcessDate);

                if (submitReturnedDBQuery.ReceiveDate != null)
                    query = query.Where(c => c.ReceiveDate == submitReturnedDBQuery.ReceiveDate);

                List<SubmitReturnedDB> allRows = await query
                    .OrderBy(c => c.Id)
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
                var matched = new List<SubmitReturnedDB>();
                string? firstError = null;
                int successCount = 0;

                foreach (var row in allRows)
                {
                    try
                    {
                        var feelContext = System.Text.Json.JsonSerializer.SerializeToElement(row, jsonOptions);
                        var result = engine.EvaluateExpression(strFeel, feelContext);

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
                _logger.LogError(ex, "Error in QuerySubmitReturnedDBThenFeel");
                return StatusCode(500, new { error = "An error occurred while querying SubmitReturnedDB information." });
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

        private bool SubmitReturnedDBExists(long id)
        {
            return _context.SubmitReturnedDBs.Any(e => e.Id == id);
        }
    }
}
