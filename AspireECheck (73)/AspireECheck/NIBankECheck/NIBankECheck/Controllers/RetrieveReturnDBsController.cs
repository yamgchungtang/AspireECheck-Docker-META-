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
    /// 提回退票電子資料檔（RetrieveReturnDB）管理 API 控制器。
    /// 提供完整 CRUD 操作，以及依處理日期/收件日期查詢的篩選功能。
    /// </summary>
    /// <remarks>
    /// 跟 <see cref="SubmitReturnedDBsController"/> 是同一組「提出/提回退票」檔案的另一側，差別只在
    /// RetrieveReturnDB 掛在 <see cref="Identity_DbContextOut"/>（見 Identity_DbContextOut.cs 的
    /// OnModelCreating：RetrieveReturnDB 的 HasMany/WithOne/HasForeignKey/OnDelete(Cascade) 設定），
    /// 不是 SubmitReturnedDB 用的 Identity_DbContext。寫法與慣例完全比照
    /// <see cref="SubmitReturnedDBsController"/>／<see cref="UnsignedData8DBsController"/>。
    /// <para><strong>API 路由：</strong>所有端點使用 <c>/api/RetrieveReturnDBs/{action}</c> 格式的路由。</para>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RetrieveReturnDBsController : ControllerBase
    {
        private readonly Identity_DbContextOut _context;
        private readonly ILogger<RetrieveReturnDBsController> _logger;

        public RetrieveReturnDBsController(Identity_DbContextOut context, ILogger<RetrieveReturnDBsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有提回退票電子資料檔記錄（不含子集合 ListRetrieveReturnDBProcesseds，列表用途不需要）。
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<RetrieveReturnDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<RetrieveReturnDB>>> GetRetrieveReturnDBs(CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving all RetrieveReturnDB records");
            return Ok(await _context.RetrieveReturnDBs.ToListAsync(ct));
        }

        /// <summary>
        /// 依 ID 取得單筆提回退票電子資料檔，含子集合 ListRetrieveReturnDBProcesseds。
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(RetrieveReturnDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RetrieveReturnDB>> GetRetrieveReturnDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving RetrieveReturnDB with ID: {Id}", id);

            var retrieveReturnDB = await _context.RetrieveReturnDBs
                .Include(x => x.ListRetrieveReturnDBProcesseds)
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (retrieveReturnDB == null)
            {
                _logger.LogWarning("RetrieveReturnDB with ID {Id} not found", id);
                return NotFound(new { error = "RetrieveReturnDB not found", id });
            }

            return Ok(retrieveReturnDB);
        }

        /// <summary>
        /// 更新指定 ID 的提回退票電子資料檔（含子集合 ListRetrieveReturnDBProcesseds 自動同步）。
        /// </summary>
        /// <remarks>
        /// 載入 existing 時刻意加上 <c>.Include(x =&gt; x.ListRetrieveReturnDBProcesseds)</c>，理由跟
        /// <see cref="SubmitReturnedDBsController.PutSubmitReturnedDB"/> 的備註一致：沒有這個 Include，
        /// CollectionSyncHelper.SyncChildCollections 會把 existingList 當成 null、existingById 當成空的，
        /// 導致每次 PUT 都把 incoming 的子項目當「新增」插入，同一筆資料重複 PUT 會不斷堆積重複的子表列。
        /// </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutRetrieveReturnDB(long id, RetrieveReturnDB retrieveReturnDB, CancellationToken ct = default)
        {
            if (id != retrieveReturnDB.Id)
            {
                _logger.LogWarning("ID mismatch: URL ID {UrlId} != Body ID {BodyId}", id, retrieveReturnDB.Id);
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = retrieveReturnDB.Id });
            }

            var existing = await _context.RetrieveReturnDBs
                .Include(x => x.ListRetrieveReturnDBProcesseds)
                .FirstOrDefaultAsync(b => b.Id == id, ct);

            if (existing == null)
            {
                _logger.LogWarning("RetrieveReturnDB with ID {Id} not found", id);
                return NotFound(new { error = "RetrieveReturnDB not found", id });
            }

            try
            {
                var (success, error) = ValidationHelper.ValidateModelRecursive<RetrieveReturnDB>(retrieveReturnDB);
                if (!success)
                {
                    _logger.LogWarning("Invalid model state for RetrieveReturnDB ID {Id}", id);
                    return BadRequest(ModelState);
                }

                _context.Entry(existing).CurrentValues.SetValues(retrieveReturnDB);

                _context.SyncChildCollections(existing, retrieveReturnDB);

                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully updated RetrieveReturnDB {Id}", id);

                return Ok(new
                {
                    message = "RetrieveReturnDB updated successfully",
                    data = existing
                });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(ex, "Concurrency conflict while updating RetrieveReturnDB {Id}", id);

                if (!RetrieveReturnDBExists(id))
                {
                    return NotFound(new { error = "RetrieveReturnDB was deleted by another user", id });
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
                _logger.LogError(ex, "Error updating RetrieveReturnDB {Id}", id);

                return StatusCode(500, new
                {
                    error = "An error occurred while updating the RetrieveReturnDB",
                    details = ex.Message
                });
            }
        }

        /// <summary>
        /// 新增提回退票電子資料檔記錄。
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(RetrieveReturnDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<RetrieveReturnDB>> PostRetrieveReturnDB(RetrieveReturnDB retrieveReturnDB, CancellationToken ct = default)
        {
            var (success, error) = ValidationHelper.ValidateModelRecursive<RetrieveReturnDB>(retrieveReturnDB);
            if (!success)
            {
                _logger.LogWarning("Invalid model state for RetrieveReturnDB");
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Creating new RetrieveReturnDB");

            _context.RetrieveReturnDBs.Add(retrieveReturnDB);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully created RetrieveReturnDB with ID {Id}", retrieveReturnDB.Id);

            return CreatedAtAction(nameof(GetRetrieveReturnDB), new { id = retrieveReturnDB.Id }, retrieveReturnDB);
        }

        /// <summary>
        /// 刪除指定 ID 的提回退票電子資料檔記錄（子集合 ListRetrieveReturnDBProcesseds 會因
        /// Identity_DbContextOut 設定的 OnDelete(Cascade) 一併刪除）。
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteRetrieveReturnDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Attempting to delete RetrieveReturnDB with ID {Id}", id);

            var retrieveReturnDB = await _context.RetrieveReturnDBs.FindAsync(id, ct);
            if (retrieveReturnDB == null)
            {
                _logger.LogWarning("RetrieveReturnDB with ID {Id} not found for deletion", id);
                return NotFound(new { error = "RetrieveReturnDB not found", id });
            }

            _context.RetrieveReturnDBs.Remove(retrieveReturnDB);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully deleted RetrieveReturnDB with ID {Id}", id);

            return Ok(new { message = "RetrieveReturnDB deleted successfully", id });
        }

        /// <summary>
        /// 依 <see cref="RetrieveReturnDBQuery"/>（處理日期／收件日期）查詢提回退票電子資料檔。
        /// 兩個欄位都是可選的精確比對（null 時不加入該條件），不是日期範圍查詢——理由跟
        /// <see cref="SubmitReturnedDBsController.QuerySubmitReturnedDB"/> 一致。
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<List<RetrieveReturnDB>>> QueryRetrieveReturnDB(RetrieveReturnDBQuery retrieveReturnDBQuery, CancellationToken ct = default)
        {
            List<RetrieveReturnDB> listRetrieveReturnDB = new();
            try
            {
                var query = _context.RetrieveReturnDBs
                    .Include(x => x.ListRetrieveReturnDBProcesseds)
                    .AsQueryable();

                if (retrieveReturnDBQuery.ProcessDate != null)
                    query = query.Where(c => c.ProcessDate == retrieveReturnDBQuery.ProcessDate);

                if (retrieveReturnDBQuery.ReceiveDate != null)
                    query = query.Where(c => c.ReceiveDate == retrieveReturnDBQuery.ReceiveDate);

                listRetrieveReturnDB = await query.ToListAsync(ct);

                return Ok(listRetrieveReturnDB);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying RetrieveReturnDB");
                return BadRequest(listRetrieveReturnDB);
            }
        }

        /// <summary>
        /// 依 <see cref="RetrieveReturnDBQueryEx"/>（處理日期／收件日期＋分頁參數）查詢提回退票電子資料檔，
        /// 分頁後再用 FEEL (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。
        /// 未提供 strFeel 時，直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="retrieveReturnDBQuery">包含查詢條件與分頁參數（Page、PageSize）的物件。</param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝RetrieveReturnDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        [HttpPost]
        public async Task<ActionResult<List<RetrieveReturnDB>>> QueryRetrieveReturnDBThenFeel(RetrieveReturnDBQueryEx retrieveReturnDBQuery, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (retrieveReturnDBQuery == null)
            {
                _logger.LogWarning("QueryRetrieveReturnDBThenFeel called with null request body");
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = retrieveReturnDBQuery.PageSize < 1 ? 50 : Math.Min(retrieveReturnDBQuery.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = retrieveReturnDBQuery.Page < 1 ? 1 : Math.Min(retrieveReturnDBQuery.Page, maxPage);

            try
            {
                var query = _context.RetrieveReturnDBs
                    .Include(x => x.ListRetrieveReturnDBProcesseds)
                    .AsQueryable();

                if (retrieveReturnDBQuery.ProcessDate != null)
                    query = query.Where(c => c.ProcessDate == retrieveReturnDBQuery.ProcessDate);

                if (retrieveReturnDBQuery.ReceiveDate != null)
                    query = query.Where(c => c.ReceiveDate == retrieveReturnDBQuery.ReceiveDate);

                List<RetrieveReturnDB> allRows = await query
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
                var matched = new List<RetrieveReturnDB>();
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
                _logger.LogError(ex, "Error in QueryRetrieveReturnDBThenFeel");
                return StatusCode(500, new { error = "An error occurred while querying RetrieveReturnDB information." });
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

        private bool RetrieveReturnDBExists(long id)
        {
            return _context.RetrieveReturnDBs.Any(e => e.Id == id);
        }
    }
}
