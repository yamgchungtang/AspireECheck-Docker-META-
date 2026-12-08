using FeelSharp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 提供用於管理資料庫中「簽署資料訊息 (SignedDataMsg)」進向記錄的 API 端點。
    /// </summary>
    /// <remarks>
    /// 此控制器允許客戶端對簽署資料訊息記錄執行 CRUD 操作，包括檢索、建立、更新與刪除。
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class SignedDataMsgDBsInController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<SignedDataMsgDBsInController> _logger;

        /// <summary>
        /// 初始化 <see cref="SignedDataMsgDBsInController"/> 類別的新實例。
        /// </summary>
        /// <param name="context">資料庫上下文實例。</param>
        /// <param name="logger">記錄器實例。</param>
        public SignedDataMsgDBsInController(Identity_DbContext context, ILogger<SignedDataMsgDBsInController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有的簽署資料訊息記錄。
        /// </summary>
        /// <returns>所有簽署資料訊息的列表。</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SignedDataMsgDB>>> GetSignedDataMsgDBs(CancellationToken ct = default)
        {
            try
            {
                return await _context.SignedDataMsgDBs.ToListAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting SignedDataMsgDB list");
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 根據 ID 取得特定的簽署資料訊息記錄。
        /// </summary>
        /// <param name="id">記錄的唯一識別碼。</param>
        /// <returns>指定的簽署資料訊息記錄；若不存在則回傳 NotFound。</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<SignedDataMsgDB>> GetSignedDataMsgDB(long id, CancellationToken ct = default)
        {
            try
            {
                // BUGFIX: FindAsync(id, ct) resolves to the params object?[] overload with keyValues
                // = { id, ct }, i.e. a two-value composite key lookup that can never match this
                // entity's single long Id key. Must pass the key values as an explicit array.
                var signedDataMsgDB = await _context.SignedDataMsgDBs.FindAsync(new object[] { id }, ct);

                if (signedDataMsgDB == null)
                {
                    return NotFound();
                }

                return signedDataMsgDB;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting SignedDataMsgDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 更新現有的簽署資料訊息記錄。
        /// </summary>
        /// <param name="id">要更新的記錄 ID。</param>
        /// <param name="signedDataMsgDB">包含更新資訊的訊息物件。</param>
        /// <returns>更新成功回傳 NoContent，否則回傳錯誤狀態。</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutSignedDataMsgDB(long id, SignedDataMsgDB signedDataMsgDB, CancellationToken ct = default)
        {
            if (id != signedDataMsgDB.Id)
            {
                return BadRequest();
            }

            try
            {
                _context.Entry(signedDataMsgDB).State = EntityState.Modified;

                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SignedDataMsgDBExists(id))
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
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating SignedDataMsgDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the data.");
            }
        }

        /// <summary>
        /// 建立新的簽署資料訊息記錄。
        /// </summary>
        /// <param name="signedDataMsgDB">要建立的簽署資料訊息物件。</param>
        /// <returns>新建立的記錄及其導向路徑。</returns>
        [HttpPost]
        public async Task<ActionResult<SignedDataMsgDB>> PostSignedDataMsgDB(SignedDataMsgDB signedDataMsgDB, CancellationToken ct = default)
        {
            try
            {
                _context.SignedDataMsgDBs.Add(signedDataMsgDB);
                await _context.SaveChangesAsync(ct);

                return CreatedAtAction(nameof(GetSignedDataMsgDB), new { id = signedDataMsgDB.Id }, signedDataMsgDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating SignedDataMsgDB");
                return BadRequest("Error creating entity.");
            }
        }

        /// <summary>
        /// 刪除指定的簽署資料訊息記錄。
        /// </summary>
        /// <param name="id">要刪除的記錄 ID。</param>
        /// <returns>刪除成功回傳 NoContent。</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBankInfoDB(long id, CancellationToken ct = default)
        {
            try
            {
                // BUGFIX: FindAsync(id, ct) resolves to the params object?[] overload with keyValues
                // = { id, ct }, i.e. a two-value composite key lookup that can never match this
                // entity's single long Id key. Must pass the key values as an explicit array.
                var signedDataMsgDB = await _context.SignedDataMsgDBs.FindAsync(new object[] { id }, ct);
                if (signedDataMsgDB == null)
                {
                    return NotFound();
                }

                _context.SignedDataMsgDBs.Remove(signedDataMsgDB);
                await _context.SaveChangesAsync(ct);

                return NoContent();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting SignedDataMsgDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while deleting the data.");
            }
        }

        /// <summary>
        /// 根據多項選擇性條件查詢簽署資料訊息。
        /// </summary>
        /// <param name="queryParams">包含查詢參數（如日期範圍、ID、訊息代碼等）的物件。</param>
        /// <returns>篩選後的簽署資料訊息記錄清單。</returns>
        [HttpPost]
        public async Task<ActionResult<List<SignedDataMsgDB>>> QuerySignedDataMsgDB(SignedDataMsgDBQuery queryParams, CancellationToken ct = default)
        {
            try
            {
                var query = _context.SignedDataMsgDBs.AsQueryable();

                // 請求時間範圍篩選
                if (queryParams.RequestDateTimeBegin != null)
                    query = query.Where(c => c.RequestDateTime >= queryParams.RequestDateTimeBegin);

                if (queryParams.RequestDateTimeEnd != null)
                    query = query.Where(c => c.RequestDateTime <= queryParams.RequestDateTimeEnd);

                // 回覆時間範圍篩選
                if (queryParams.ReplyDateTimeBegin != null)
                    query = query.Where(c => c.ReplyDateTime >= queryParams.ReplyDateTimeBegin);

                if (queryParams.ReplyDateTimeEnd != null)
                    query = query.Where(c => c.ReplyDateTime <= queryParams.ReplyDateTimeEnd);

                // 來源與目的端 ID 篩選
                if (!string.IsNullOrEmpty(queryParams.sourceID))
                    query = query.Where(c => c.sourceID.StartsWith(queryParams.sourceID));

                if (!string.IsNullOrEmpty(queryParams.destID))
                    query = query.Where(c => c.destID.StartsWith(queryParams.destID));

                if (!string.IsNullOrEmpty(queryParams.seqNo))
                    query = query.Where(c => c.seqNo.StartsWith(queryParams.seqNo));


                // 訊息代碼與交易序號篩選
                if (!string.IsNullOrEmpty(queryParams.msgCode))
                    query = query.Where(c => c.msgCode.Contains(queryParams.msgCode));

                //if (!string.IsNullOrEmpty(queryParams.txNo))
                //    query = query.Where(c => c.txNo == queryParams.txNo);


                // 傳送的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonRequest))
                    query = query.Where(c => c.msgJsonRequest.Contains(queryParams.msgJsonRequest));

                // 回覆的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonReply))
                    query = query.Where(c => c.msgJsonReply.Contains(queryParams.msgJsonReply));

                var results = await query.ToListAsync(ct);
                return Ok(results);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying SignedDataMsgDB");
                return BadRequest("處理查詢時發生錯誤。");
            }
        }

        /// <summary>
        /// 根據多項選擇性條件查詢簽署資料訊息，分頁後再用 FEEL (Friendly Enough Expression Language)
        /// 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="queryParams">包含查詢參數（如日期範圍、ID、訊息代碼等）與分頁參數（Page、PageSize）的物件。</param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝SignedDataMsgDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <returns>篩選後的簽署資料訊息記錄清單。</returns>
        [HttpPost]
        public async Task<ActionResult<List<SignedDataMsgDB>>> QuerySignedDataMsgDBThenFeel(SignedDataMsgDBQueryEx queryParams, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (queryParams == null)
            {
                _logger.LogWarning("QuerySignedDataMsgDBThenFeel called with null request body");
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
                var query = _context.SignedDataMsgDBs.AsQueryable();

                // 請求時間範圍篩選
                if (queryParams.RequestDateTimeBegin != null)
                    query = query.Where(c => c.RequestDateTime >= queryParams.RequestDateTimeBegin);

                if (queryParams.RequestDateTimeEnd != null)
                    query = query.Where(c => c.RequestDateTime <= queryParams.RequestDateTimeEnd);

                // 回覆時間範圍篩選
                if (queryParams.ReplyDateTimeBegin != null)
                    query = query.Where(c => c.ReplyDateTime >= queryParams.ReplyDateTimeBegin);

                if (queryParams.ReplyDateTimeEnd != null)
                    query = query.Where(c => c.ReplyDateTime <= queryParams.ReplyDateTimeEnd);

                // 來源與目的端 ID 篩選
                if (!string.IsNullOrEmpty(queryParams.sourceID))
                    query = query.Where(c => c.sourceID.StartsWith(queryParams.sourceID));

                if (!string.IsNullOrEmpty(queryParams.destID))
                    query = query.Where(c => c.destID.StartsWith(queryParams.destID));

                if (!string.IsNullOrEmpty(queryParams.seqNo))
                    query = query.Where(c => c.seqNo.StartsWith(queryParams.seqNo));

                // 訊息代碼篩選
                if (!string.IsNullOrEmpty(queryParams.msgCode))
                    query = query.Where(c => c.msgCode.Contains(queryParams.msgCode));

                // 傳送的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonRequest))
                    query = query.Where(c => c.msgJsonRequest.Contains(queryParams.msgJsonRequest));

                // 回覆的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonReply))
                    query = query.Where(c => c.msgJsonReply.Contains(queryParams.msgJsonReply));

                List<SignedDataMsgDB> allRows = await query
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
                var matched = new List<SignedDataMsgDB>();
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
                _logger.LogError(ex, "Error in QuerySignedDataMsgDBThenFeel");
                return StatusCode(500, new { error = "An error occurred while querying SignedDataMsgDB information." });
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

        private bool SignedDataMsgDBExists(long id)
        {
            return _context.SignedDataMsgDBs.Any(e => e.Id == id);
        }
    }
}