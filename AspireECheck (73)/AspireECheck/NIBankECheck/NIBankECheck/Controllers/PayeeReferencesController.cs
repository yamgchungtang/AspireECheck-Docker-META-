using FeelSharp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModels;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Telerik.DataSource.Extensions;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 提供用於管理與查詢受款人參考資料 (PayeeReference) 的 API 端點。
    /// </summary>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class PayeeReferencesController : NIController
    {
        private readonly Identity_DbContextOut _context;
        private readonly ILogger<PayeeReferencesController> _logger;

        /// <summary>
        /// 初始化 <see cref="PayeeReferencesController"/> 類別的新實例。
        /// </summary>
        /// <param name="context">資料庫操作所需的內容上下文 (Identity_DbContextOut)。</param>
        /// <param name="logger">記錄器，用於記錄錯誤與診斷資訊。</param>
        public PayeeReferencesController(Identity_DbContextOut context, ILogger<PayeeReferencesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有的受款人參考資料記錄。
        /// </summary>
        /// <returns>受款人參考資料的完整清單。</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PayeeReference>>> GetPayeeReferences(CancellationToken ct = default)
        {
            return await _context.PayeeReferences.ToListAsync(ct);
        }

        /// <summary>
        /// 根據唯一識別碼 (ID) 取得特定的受款人參考資料。
        /// </summary>
        /// <param name="id">記錄的唯一識別碼。</param>
        /// <returns>若找到則返回受款人資料；否則返回 NotFound。</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<PayeeReference>> GetPayeeReference(long id, CancellationToken ct = default)
        {
            var payeeReference = await _context.PayeeReferences.FindAsync(new object[] { id }, ct);

            if (payeeReference == null)
            {
                return NotFound();
            }

            return payeeReference;
        }

        /// <summary>
        /// 更新現有的受款人參考資料。
        /// </summary>
        /// <param name="id">要更新的記錄 ID。</param>
        /// <param name="payeeReference">包含更新內容的受款人參考物件。</param>
        /// <returns>執行成功返回 NoContent；若 ID 不符則返回 BadRequest。</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutPayeeReference(long id, PayeeReference payeeReference, CancellationToken ct = default)
        {
            if (id != payeeReference.Id)
            {
                return BadRequest();
            }

            _context.Entry(payeeReference).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PayeeReferenceExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        /// <summary>
        /// 新增一筆受款人參考資料。
        /// </summary>
        /// <param name="payeeReference">要建立的受款人參考物件。</param>
        /// <returns>新建立的記錄物件及存取路徑。</returns>
        [HttpPost]
        public async Task<ActionResult<PayeeReference>> PostPayeeReference(PayeeReference payeeReference, CancellationToken ct = default)
        {
            _context.PayeeReferences.Add(payeeReference);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetPayeeReference), new { id = payeeReference.Id }, payeeReference);
        }


        //[HttpPost]
        //public async Task<ActionResult<PayeeReference>>AddPayeeReference(PayeeReference payeeReference, CancellationToken ct = default)
        //{
        //    try
        //    {
        //        var query = await _context.PayeeReferences.Where(
        //            e => e.holderName == payeeReference.holderName &&
        //            e.payeeAcctInfo == payeeReference.payeeAcctInfo &&
        //            e.payeeNo == payeeReference.payeeNo &&
        //            e.payeeIdNo == payeeReference.payeeIdNo &&
        //            e.payeeBkCod == payeeReference.payeeBkCod &&
        //            e.drwrAcctNo == payeeReference.drwrAcctNo &&
        //            e.payingBkCod == payeeReference.payingBkCod
        //        ).ToListAsync(ct);
        //        if (query.Count <= 0)
        //        {
        //            _context.PayeeReferences.Add(payeeReference);
        //            await _context.SaveChangesAsync(ct);

        //            return CreatedAtAction(nameof(GetPayeeReference), new { id = payeeReference.Id }, payeeReference);
        //        }
        //        else
        //        {
        //            query[0].refCount = query[0].refCount + 1;
        //            query[0].lastRef = DateTimeOffset.Now;
        //            _context.Entry(query[0]).State = EntityState.Modified;
        //            await _context.SaveChangesAsync(ct);
        //            return query[0];
        //        }
        //    }
        //    catch(Exception ex)
        //    {
        //        return Ok();
        //    }
        //}


        /// <summary>
        /// 新增的收款人參考訊息，或如果參考資訊已存在，則增加參考資訊計數。
        /// </summary>
        /// <param name="payeeReference">The payee reference details to process.</param>
        /// <returns>The created or updated PayeeReference object.</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PayeeReference>> AddPayeeReference([FromBody] PayeeReference payeeReference, CancellationToken ct = default)
        {
            if (payeeReference == null)
            {
                return BadRequest("Payee data is required.");
            }

            try
            {
                // Search for an existing record matching the unique business key
                var existingRecord = await _context.PayeeReferences
                    .FirstOrDefaultAsync(e =>
                        e.holderName == payeeReference.holderName &&
                        e.payeeAcctInfo == payeeReference.payeeAcctInfo &&
                        e.payeeNo == payeeReference.payeeNo &&
                        e.payeeIdNo == payeeReference.payeeIdNo &&
                        e.payeeBkCod == payeeReference.payeeBkCod &&
                        e.drwrAcctNo == payeeReference.drwrAcctNo &&
                        e.payingBkCod == payeeReference.payingBkCod, ct);

                if (existingRecord == null)
                {
                    // Case 1: Insert new record
                    // Initialize defaults if not set by the client
                    payeeReference.refCount = 1;
                    payeeReference.lastRef = DateTimeOffset.Now;

                    _context.PayeeReferences.Add(payeeReference);
                    await _context.SaveChangesAsync(ct);

                    return CreatedAtAction(nameof(GetPayeeReference), new { id = payeeReference.Id }, payeeReference);
                }
                else
                {
                    // Case 2: Update existing record
                    existingRecord.refCount += 1;
                    existingRecord.lastRef = DateTimeOffset.Now;

                    // Entity Framework tracks 'existingRecord', so setting State to Modified 
                    // is often redundant but safe.
                    _context.Entry(existingRecord).State = EntityState.Modified;
                    await _context.SaveChangesAsync(ct);

                    return Ok(existingRecord);
                }
            }
            catch (DbUpdateException dbEx)
            {
                // Log database-specific errors (e.g., constraint violations)
                // _logger.LogError(dbEx, "Database error occurred while adding payee reference.");
                return StatusCode(500, "A database error occurred while processing your request.");
            }
            catch (Exception ex)
            {
                // Log general exceptions
                // _logger.LogError(ex, "Unexpected error in AddPayeeReference.");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        /// <summary>
        /// 根據 ID 刪除特定的受款人參考資料。
        /// </summary>
        /// <param name="id">要刪除的記錄 ID。</param>
        /// <returns>執行成功返回 NoContent。</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePayeeReference(long id, CancellationToken ct = default)
        {
            var payeeReference = await _context.PayeeReferences.FindAsync(new object[] { id }, ct);
            if (payeeReference == null)
            {
                return NotFound();
            }

            _context.PayeeReferences.Remove(payeeReference);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }

        /// <summary>
        /// 根據多項篩選條件（日期、戶名、帳號、銀行代碼等）查詢受款人參考資料。
        /// </summary>
        /// <param name="queryParams">包含查詢條件（如 lastRef 範圍、帳號等）的物件。</param>
        /// <returns>篩選後的受款人參考資料清單。</returns>
        [HttpPost]
        public async Task<ActionResult<List<PayeeReference>>> QueryPayeeReference(PayeeReferenceQuery queryParams, CancellationToken ct = default)
        {
            try
            {
                var query = _context.PayeeReferences.AsQueryable();

                // 最後參考時間範圍篩選
                if (queryParams.lastRefBegin != null)
                    query = query.Where(c => c.lastRef >= queryParams.lastRefBegin);

                if (queryParams.lastRefEnd != null)
                    query = query.Where(c => c.lastRef <= queryParams.lastRefEnd);

                // 戶名與付款人帳號篩選 (StartsWith)
                if (!string.IsNullOrEmpty(queryParams.holderName))
                    query = query.Where(c => c.holderName.StartsWith(queryParams.holderName));

                if (!string.IsNullOrEmpty(queryParams.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo.StartsWith(queryParams.drwrAcctNo));

                // 銀行代碼與帳戶資訊篩選
                if (!string.IsNullOrEmpty(queryParams.payingBkCod))
                    query = query.Where(c => c.payingBkCod.StartsWith(queryParams.payingBkCod));

                if (!string.IsNullOrEmpty(queryParams.payeeBkCod))
                    query = query.Where(c => c.payeeBkCod.StartsWith(queryParams.payeeBkCod));

                if (!string.IsNullOrEmpty(queryParams.payeeAcctInfo))
                    query = query.Where(c => c.payeeAcctInfo.StartsWith(queryParams.payeeAcctInfo));

                // 受款人編號與身分證號篩選
                if (!string.IsNullOrEmpty(queryParams.payeeNo))
                    query = query.Where(c => c.payeeNo.StartsWith(queryParams.payeeNo));

                if (!string.IsNullOrEmpty(queryParams.payeeIdNo))
                    query = query.Where(c => c.payeeIdNo.StartsWith(queryParams.payeeIdNo));

                var results = await query.ToListAsync(ct);
                return Ok(results);
            }
            catch (Exception)
            {
                return BadRequest("處理查詢時發生錯誤。");
            }
        }

        /// <summary>
        /// 根據多項篩選條件（日期、戶名、帳號、銀行代碼等）查詢受款人參考資料，分頁後再用 FEEL
        /// (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="queryParams">包含查詢條件（如 lastRef 範圍、帳號等）與分頁參數（Page、PageSize）的物件。</param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝PayeeReference 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <returns>篩選後的受款人參考資料清單。</returns>
        [HttpPost]
        public async Task<ActionResult<List<PayeeReference>>> QueryPayeeReferenceThenFeel(PayeeReferenceQueryEx queryParams, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (queryParams == null)
            {
                _logger.LogWarning("QueryPayeeReferenceThenFeel called with null request body");
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = queryParams.PageSize < 1 ? 50 : Math.Min(queryParams.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = queryParams.Page < 1 ? 1 : Math.Min(queryParams.Page, maxPage);

            try
            {
                var query = _context.PayeeReferences.AsQueryable();

                // 最後參考時間範圍篩選
                if (queryParams.lastRefBegin != null)
                    query = query.Where(c => c.lastRef >= queryParams.lastRefBegin);

                if (queryParams.lastRefEnd != null)
                    query = query.Where(c => c.lastRef <= queryParams.lastRefEnd);

                // 戶名與付款人帳號篩選 (StartsWith)
                if (!string.IsNullOrEmpty(queryParams.holderName))
                    query = query.Where(c => c.holderName.StartsWith(queryParams.holderName));

                if (!string.IsNullOrEmpty(queryParams.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo.StartsWith(queryParams.drwrAcctNo));

                // 銀行代碼與帳戶資訊篩選
                if (!string.IsNullOrEmpty(queryParams.payingBkCod))
                    query = query.Where(c => c.payingBkCod.StartsWith(queryParams.payingBkCod));

                if (!string.IsNullOrEmpty(queryParams.payeeBkCod))
                    query = query.Where(c => c.payeeBkCod.StartsWith(queryParams.payeeBkCod));

                if (!string.IsNullOrEmpty(queryParams.payeeAcctInfo))
                    query = query.Where(c => c.payeeAcctInfo.StartsWith(queryParams.payeeAcctInfo));

                // 受款人編號與身分證號篩選
                if (!string.IsNullOrEmpty(queryParams.payeeNo))
                    query = query.Where(c => c.payeeNo.StartsWith(queryParams.payeeNo));

                if (!string.IsNullOrEmpty(queryParams.payeeIdNo))
                    query = query.Where(c => c.payeeIdNo.StartsWith(queryParams.payeeIdNo));

                List<PayeeReference> allRows = await query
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
                var matched = new List<PayeeReference>();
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
                _logger.LogError(ex, "Error in QueryPayeeReferenceThenFeel with criteria {@QueryParams}", queryParams);
                return StatusCode(500, new { error = "An error occurred while querying payee reference information." });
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

        [HttpDelete]
        public async Task<IActionResult> CleanupStalePayees([FromQuery] int monthsOld = 24, CancellationToken ct = default)
        {
            var thresholdDate = DateTimeOffset.Now.AddMonths(-monthsOld);

            // Identify records that are old AND haven't been reused much
            var staleRecords = _context.PayeeReferences
                .Where(p => p.lastRef < thresholdDate && p.refCount <= 1);

            int deletedCount = 0;

            try
            {
                _context.PayeeReferences.RemoveRange(staleRecords);
                deletedCount = await _context.SaveChangesAsync(ct);

                return Ok(new
                {
                    Message = "Cleanup successful",
                    RecordsRemoved = deletedCount,
                    ThresholdDate = thresholdDate
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error during data maintenance.");
            }
        }
        /// <summary>
        /// 檢查指定 ID 的受款人參考資料是否存在。
        /// </summary>
        /// <param name="id">記錄 ID。</param>
        /// <returns>若存在返回 true，否則為 false。</returns>
        private bool PayeeReferenceExists(long id)
        {
            return _context.PayeeReferences.Any(e => e.Id == id);
        }
    }
}