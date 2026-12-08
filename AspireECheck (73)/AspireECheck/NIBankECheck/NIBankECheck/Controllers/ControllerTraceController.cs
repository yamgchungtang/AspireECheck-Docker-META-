using FeelSharp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// ControllerTrace（Common/ActionFilter.cs 的 TraceAttribute 寫入的請求追蹤紀錄表）的 CRUD／查詢 API。
    /// </summary>
    /// <remarks>
    /// 這張表是由全站 [Trace] attribute 自動寫入的稽核紀錄（見 Common/ActionFilter.cs），資料量可能很大，
    /// 所以這裡刻意不提供無分頁的「取得全部」端點 —— Query 一律要求分頁（Page／PageSize，PageSize 上限
    /// 500），依 ControllerTraceId 由新到舊排序。Create／Update／Delete 單純依 Id 操作，沒有自然鍵需要檢查
    /// 重複（這張表本身就是逐筆附加的紀錄，不是參照資料）。
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class ControllerTraceController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<ControllerTraceController> _logger;

        public ControllerTraceController(Identity_DbContext context, ILogger<ControllerTraceController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary> 依 Id 取得單筆 ControllerTrace 紀錄（含 Req_ParamList）。 </summary>
        /// <remarks> GET: api/ControllerTrace/GetById/5 </remarks>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ControllerTrace), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize]
        public async Task<ActionResult<ControllerTrace>> GetById(long id, CancellationToken ct = default)
        {
            try
            {
                var entity = await _context.ControllerTraces
                    .Include(e => e.Req_ParamList)
                    .FirstOrDefaultAsync(e => e.ControllerTraceId == id, ct);
                if (entity == null)
                {
                    return NotFound(new { error = "ControllerTrace not found", id });
                }
                return Ok(entity);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ControllerTrace {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while retrieving the record.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件分頁查詢 ControllerTrace 紀錄（所有欄位皆為可選，未指定的欄位不參與過濾）。依
        /// ControllerTraceId 由新到舊排序。
        /// </summary>
        /// <remarks> POST: api/ControllerTrace/Query </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(ControllerTraceQueryResult), StatusCodes.Status200OK)]
        [Authorize]
        public async Task<ActionResult<ControllerTraceQueryResult>> Query([FromBody] ControllerTraceQueryFilter filter, CancellationToken ct = default)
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
                var query = _context.ControllerTraces.Include(e=>e.Req_ParamList).AsQueryable();
                if (!string.IsNullOrWhiteSpace(filter.ControllerName))
                    query = query.Where(e => e.ControllerName == filter.ControllerName);
                if (!string.IsNullOrWhiteSpace(filter.ActionName))
                    query = query.Where(e => e.ActionName == filter.ActionName);
                if (!string.IsNullOrWhiteSpace(filter.RouteName))
                    query = query.Where(e => e.RouteName == filter.RouteName);
                if (!string.IsNullOrWhiteSpace(filter.P_Name))
                    query = query.Where(e => e.P_Name == filter.P_Name);
                if (!string.IsNullOrWhiteSpace(filter.Index1))
                    query = query.Where(e => e.Index1 == filter.Index1);
                if (!string.IsNullOrWhiteSpace(filter.Index2))
                    query = query.Where(e => e.Index2 == filter.Index2);
                if (!string.IsNullOrWhiteSpace(filter.Req_Path))
                    query = query.Where(e => e.Req_Path != null && e.Req_Path.Contains(filter.Req_Path));
                if (!string.IsNullOrWhiteSpace(filter.Req_Method))
                    query = query.Where(e => e.Req_Method == filter.Req_Method);
                if (!string.IsNullOrWhiteSpace(filter.Req_LocalIP))
                    query = query.Where(e => e.Req_LocalIP == filter.Req_LocalIP);
                if (!string.IsNullOrWhiteSpace(filter.Req_RemoteIP))
                    query = query.Where(e => e.Req_RemoteIP == filter.Req_RemoteIP);
                if (!string.IsNullOrWhiteSpace(filter.Res_Code))
                    query = query.Where(e => e.Res_Code == filter.Res_Code);
                if (filter.ReqTimestampFrom != null)
                    query = query.Where(e => e.Req_Timestamp >= filter.ReqTimestampFrom);
                if (filter.ReqTimestampTo != null)
                    query = query.Where(e => e.Req_Timestamp <= filter.ReqTimestampTo);

                int totalCount = await query.CountAsync(ct);

                var items = await query
                    .OrderByDescending(e => e.ControllerTraceId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                return Ok(new ControllerTraceQueryResult
                {
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                    Items = items
                });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying ControllerTrace");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件查詢符合條件的 ControllerTrace 紀錄，回傳這些紀錄的 Req_ParamList 中所有 tag 的聯集
        /// （去重、排除 null／空字串），不回傳紀錄本身。
        /// </summary>
        /// <remarks> POST: api/ControllerTrace/QueryTags </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
        [Authorize]
        public async Task<ActionResult<List<string>>> QueryTags([FromBody] ControllerTraceQueryFilter filter, CancellationToken ct = default)
        {
            if (filter == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            try
            {
                var query = _context.ControllerTraces.AsQueryable();
                if (!string.IsNullOrWhiteSpace(filter.ControllerName))
                    query = query.Where(e => e.ControllerName.StartsWith(filter.ControllerName));
                if (!string.IsNullOrWhiteSpace(filter.ActionName))
                    query = query.Where(e => e.ActionName.StartsWith(filter.ActionName));
                if (!string.IsNullOrWhiteSpace(filter.RouteName))
                    query = query.Where(e => e.RouteName.StartsWith(filter.RouteName));
                if (!string.IsNullOrWhiteSpace(filter.P_Name))
                    query = query.Where(e => e.P_Name.StartsWith(filter.P_Name));
                if (!string.IsNullOrWhiteSpace(filter.Index1))
                    query = query.Where(e => e.Index1.StartsWith(filter.Index1));
                if (!string.IsNullOrWhiteSpace(filter.Index2))
                    query = query.Where(e => e.Index2.StartsWith(filter.Index2));
                if (!string.IsNullOrWhiteSpace(filter.Req_Path))
                    query = query.Where(e => e.Req_Path != null && e.Req_Path.Contains(filter.Req_Path));
                if (!string.IsNullOrWhiteSpace(filter.Req_Method))
                    query = query.Where(e => e.Req_Method == filter.Req_Method);
                if (!string.IsNullOrWhiteSpace(filter.Req_LocalIP))
                    query = query.Where(e => e.Req_LocalIP == filter.Req_LocalIP);
                if (!string.IsNullOrWhiteSpace(filter.Req_RemoteIP))
                    query = query.Where(e => e.Req_RemoteIP == filter.Req_RemoteIP);
                if (!string.IsNullOrWhiteSpace(filter.Res_Code))
                    query = query.Where(e => e.Res_Code == filter.Res_Code);
                if (filter.ReqTimestampFrom != null)
                    query = query.Where(e => e.Req_Timestamp >= filter.ReqTimestampFrom);
                if (filter.ReqTimestampTo != null)
                    query = query.Where(e => e.Req_Timestamp <= filter.ReqTimestampTo);

                var tags = await query
                    .SelectMany(e => e.Req_ParamList)
                    .Select(p => p.tag)
                    .Where(t => !string.IsNullOrEmpty(t))
                    .Select(t => t!)
                    .Distinct()
                    .ToListAsync(ct);

                return Ok(tags);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying ControllerTrace tags");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }




        /// <summary>
        /// 依條件分頁查詢 ControllerTrace 紀錄（所有欄位皆為可選，未指定的欄位不參與過濾）。依
        /// ControllerTraceId 由新到舊排序。
        /// </summary>
        /// <remarks> POST: api/ControllerTrace/Query </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(ControllerTraceQueryResult), StatusCodes.Status200OK)]
        [Authorize]
        public async Task<ActionResult<ControllerTraceQueryResult>> QueryEx([FromBody] ControllerTraceQueryFilterEx filter, CancellationToken ct = default)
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
                var query = _context.ControllerTraces.Include(e => e.Req_ParamList).AsQueryable();

                if (!string.IsNullOrWhiteSpace(filter.ControllerName))
                    query = query.Where(e => e.ControllerName.StartsWith(filter.ControllerName));
                if (!string.IsNullOrWhiteSpace(filter.ActionName))
                    query = query.Where(e => e.ActionName.StartsWith(filter.ActionName));
                if (!string.IsNullOrWhiteSpace(filter.RouteName))
                    query = query.Where(e => e.RouteName.StartsWith(filter.RouteName));
                if (!string.IsNullOrWhiteSpace(filter.P_Name))
                    query = query.Where(e => e.P_Name.StartsWith(filter.P_Name));
                if (!string.IsNullOrWhiteSpace(filter.Index1))
                    query = query.Where(e => e.Index1.StartsWith(filter.Index1));
                if (!string.IsNullOrWhiteSpace(filter.Index2))
                    query = query.Where(e => e.Index2.StartsWith(filter.Index2));
                if (!string.IsNullOrWhiteSpace(filter.Req_Path))
                    query = query.Where(e => e.Req_Path != null && e.Req_Path.Contains(filter.Req_Path));
                if (!string.IsNullOrWhiteSpace(filter.Req_Method))
                    query = query.Where(e => e.Req_Method == filter.Req_Method);
                if (!string.IsNullOrWhiteSpace(filter.Req_LocalIP))
                    query = query.Where(e => e.Req_LocalIP == filter.Req_LocalIP);
                if (!string.IsNullOrWhiteSpace(filter.Req_RemoteIP))
                    query = query.Where(e => e.Req_RemoteIP == filter.Req_RemoteIP);
                if (!string.IsNullOrWhiteSpace(filter.Res_Code))
                    query = query.Where(e => e.Res_Code == filter.Res_Code);
                if (filter.ReqTimestampFrom != null)
                    query = query.Where(e => e.Req_Timestamp >= filter.ReqTimestampFrom);
                if (filter.ReqTimestampTo != null)
                    query = query.Where(e => e.Req_Timestamp <= filter.ReqTimestampTo);


                if (filter.Req_ParamList != null)
                {
                    foreach (var one in filter.Req_ParamList)
                    {
                        if (!string.IsNullOrEmpty(one.tag))
                        {
                            query = query.Where(e => e.Req_ParamList.Any(x =>
                                x.tag == one.tag &&
                                x.value != null && one.value != null &&
                                x.value.StartsWith(one.value)));
                        }
                    }
                }


                //if(filter.Req_ParamList!=null)
                //{
                //    foreach(var one in filter.Req_ParamList)
                //    {
                //        if(string.IsNullOrEmpty(one.tag ))
                //            query = query.Where(e => e.Req_ParamList.FirstOrDefault(x=>x.tag==one.tag && x.value.StartsWith(one.value)));
                //    }
                //}

                int totalCount = await query.CountAsync(ct);

                var items = await query
                    .OrderByDescending(e => e.ControllerTraceId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                return Ok(new ControllerTraceQueryResult
                {
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                    Items = items
                });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying ControllerTrace");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while querying.", details = ex.Message });
            }
        }

        /// <summary>
        /// 依條件分頁查詢 ControllerTrace 紀錄（所有欄位皆為可選，未指定的欄位不參與過濾，含 QueryEx 的
        /// Req_ParamList tag/value 比對），再用 FEEL (Friendly Enough Expression Language) 布林運算式對
        /// 這一頁的結果做進一步篩選。依 ControllerTraceId 由新到舊排序。未提供 strFeel 時，直接回傳這一頁
        /// 未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝ControllerTrace 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <remarks> POST: api/ControllerTrace/QueryCheckLocalThenFeel </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(List<ControllerTrace>), StatusCodes.Status200OK)]
        [Authorize]
        public async Task<ActionResult<List<ControllerTrace>>> QueryCheckLocalThenFeel([FromBody] ControllerTraceQueryFilterEx filter, [FromQuery] string? strFeel = null, CancellationToken ct = default)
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
                var query = _context.ControllerTraces.Include(e => e.Req_ParamList).AsQueryable();

                if (!string.IsNullOrWhiteSpace(filter.ControllerName))
                    query = query.Where(e => e.ControllerName.StartsWith(filter.ControllerName));
                if (!string.IsNullOrWhiteSpace(filter.ActionName))
                    query = query.Where(e => e.ActionName.StartsWith(filter.ActionName));
                if (!string.IsNullOrWhiteSpace(filter.RouteName))
                    query = query.Where(e => e.RouteName.StartsWith(filter.RouteName));
                if (!string.IsNullOrWhiteSpace(filter.P_Name))
                    query = query.Where(e => e.P_Name.StartsWith(filter.P_Name));
                if (!string.IsNullOrWhiteSpace(filter.Index1))
                    query = query.Where(e => e.Index1.StartsWith(filter.Index1));
                if (!string.IsNullOrWhiteSpace(filter.Index2))
                    query = query.Where(e => e.Index2.StartsWith(filter.Index2));
                if (!string.IsNullOrWhiteSpace(filter.Req_Path))
                    query = query.Where(e => e.Req_Path != null && e.Req_Path.Contains(filter.Req_Path));
                if (!string.IsNullOrWhiteSpace(filter.Req_Method))
                    query = query.Where(e => e.Req_Method == filter.Req_Method);
                if (!string.IsNullOrWhiteSpace(filter.Req_LocalIP))
                    query = query.Where(e => e.Req_LocalIP == filter.Req_LocalIP);
                if (!string.IsNullOrWhiteSpace(filter.Req_RemoteIP))
                    query = query.Where(e => e.Req_RemoteIP == filter.Req_RemoteIP);
                if (!string.IsNullOrWhiteSpace(filter.Res_Code))
                    query = query.Where(e => e.Res_Code == filter.Res_Code);
                if (filter.ReqTimestampFrom != null)
                    query = query.Where(e => e.Req_Timestamp >= filter.ReqTimestampFrom);
                if (filter.ReqTimestampTo != null)
                    query = query.Where(e => e.Req_Timestamp <= filter.ReqTimestampTo);

                if (filter.Req_ParamList != null)
                {
                    foreach (var one in filter.Req_ParamList)
                    {
                        if (!string.IsNullOrEmpty(one.tag))
                        {
                            query = query.Where(e => e.Req_ParamList.Any(x =>
                                x.tag == one.tag &&
                                x.value != null && one.value != null &&
                                x.value.StartsWith(one.value)));
                        }
                    }
                }

                List<ControllerTrace> allRows = await query
                    .OrderByDescending(e => e.ControllerTraceId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                // 未提供 strFeel：直接回傳這一頁未經 FEEL 篩選的結果，不呼叫 FEEL 引擎。
                if (string.IsNullOrEmpty(strFeel))
                {
                    return allRows;
                }

                // IgnoreCycles 是保險：ControllerTrace 的巢狀導覽屬性目前看起來是單向樹狀結構（沒有反向參照），
                // 但序列化整棵樹交給 FEEL 引擎用，萬一哪天加了反向導覽屬性，這裡不會直接丟例外。
                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                };

                var engine = FeelEngine.Create();
                var matched = new List<ControllerTrace>();
                string? firstError = null;
                int successCount = 0;

                foreach (var row in allRows)
                {
                    try
                    {
                        //var context = System.Text.Json.JsonSerializer.SerializeToElement(row, jsonOptions);
                        //var result = engine.EvaluateExpression(strFeel, context);

                        var result = engine.EvaluateExpression(strFeel, row);

                        _logger.LogWarning("FEEL result: type={Type} value={Value}", result.Value?.GetType().FullName, result.Value);
                        string sss = $"FEEL result: type={result.Value?.GetType().FullName} value={result.Value}";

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
                _logger.LogError(ex, "Error in QueryCheckLocalThenFeel");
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

        /// <summary> 新增一筆 ControllerTrace 紀錄。一般情況下這張表只由 TraceAttribute 自動寫入，此端點主要供維運／測試手動補登使用。 </summary>
        /// <remarks> POST: api/ControllerTrace/Create </remarks>
        [HttpPost]
        [ProducesResponseType(typeof(ControllerTrace), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Authorize(Roles = "uu")]
        public async Task<ActionResult<ControllerTrace>> Create([FromBody] ControllerTrace incoming, CancellationToken ct = default)
        {
            try
            {
                if (incoming == null)
                {
                    return BadRequest(new { error = "Request body is required" });
                }

                incoming.ControllerTraceId = 0; // Id 由資料庫產生，忽略呼叫端傳入的值。
                _context.ControllerTraces.Add(incoming);
                await _context.SaveChangesAsync(ct);

                return CreatedAtAction(nameof(GetById), new { id = incoming.ControllerTraceId }, incoming);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating ControllerTrace");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while creating the record.", details = ex.Message });
            }
        }

        /// <summary> 更新指定 Id 的 ControllerTrace 紀錄。 </summary>
        /// <remarks> PUT: api/ControllerTrace/Update/5 </remarks>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "uu")]
        public async Task<IActionResult> Update(long id, [FromBody] ControllerTrace incoming, CancellationToken ct = default)
        {
            try
            {
                if (incoming == null || id != incoming.ControllerTraceId)
                {
                    return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = incoming?.ControllerTraceId });
                }

                var existing = await _context.ControllerTraces.Include(e=>e.Req_ParamList).FirstOrDefaultAsync(e => e.ControllerTraceId == id, ct);
                if (existing == null)
                {
                    return NotFound(new { error = "ControllerTrace not found", id });
                }

                _context.Entry(existing).CurrentValues.SetValues(incoming);
                // SetValues only copies scalar properties - it never touches navigation properties, so
                // Req_ParamList has to be synced separately (add/update/remove child URLParam rows to
                // match what the caller sent).
                SyncReqParamList(existing, incoming.Req_ParamList);

                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.ControllerTraces.AnyAsync(e => e.ControllerTraceId == id, ct))
                    {
                        return NotFound(new { error = "ControllerTrace was deleted by another request", id });
                    }
                    return Conflict(new { error = "Concurrency conflict, please reload and try again.", id });
                }

                return Ok(existing);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating ControllerTrace {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while updating the record.", details = ex.Message });
            }
        }

        /// <summary>
        /// 局部更新指定 Id 的 ControllerTrace 紀錄：Body 中「有提供值（非 null）」的欄位才會被更新，其餘
        /// 欄位（未提供或為 null）維持原值不變 - 跟 Update（PUT）不同，PUT 會用整個 Body 覆寫所有欄位，
        /// 包含把沒提供的欄位覆寫成 null（見 Update 方法上方的 SetValues 說明）。
        /// </summary>
        /// <remarks>
        /// PATCH: api/ControllerTrace/Patch/5
        ///
        /// 限制：Body 用的是一般 POCO（<see cref="ControllerTracePatch"/>），不是正式的 JSON Patch
        /// （RFC 6902），所以「欄位沒提供」跟「欄位明確傳 null」在這裡無法區分 - 兩者都當作「不更動」。
        /// 也就是說這個端點沒辦法把某個欄位明確清成 null；真的要清空某欄位，請改用 Update（PUT），帶上
        /// 完整物件（該欄位設為 null，其他欄位照原值填回去）。
        /// </remarks>
        [HttpPatch("{id}")]
        [ProducesResponseType(typeof(ControllerTrace), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [Authorize(Roles = "uu")]
        public async Task<ActionResult<ControllerTrace>> Patch(long id, [FromBody] ControllerTracePatch patch, CancellationToken ct = default)
        {
            try
            {
                if (patch == null)
                {
                    return BadRequest(new { error = "Request body is required" });
                }

                var existing = await _context.ControllerTraces.Include(e => e.Req_ParamList).FirstOrDefaultAsync(e => e.ControllerTraceId == id, ct);
                if (existing == null)
                {
                    return NotFound(new { error = "ControllerTrace not found", id });
                }

                if (patch.ControllerName != null) existing.ControllerName = patch.ControllerName;
                if (patch.ActionName != null) existing.ActionName = patch.ActionName;
                if (patch.RouteName != null) existing.RouteName = patch.RouteName;
                if (patch.P_Name != null) existing.P_Name = patch.P_Name;
                if (patch.P_IsAuthenticated != null) existing.P_IsAuthenticated = patch.P_IsAuthenticated;
                if (patch.Index1 != null) existing.Index1 = patch.Index1;
                if (patch.Index2 != null) existing.Index2 = patch.Index2;
                if (patch.Req_Path != null) existing.Req_Path = patch.Req_Path;
                if (patch.Req_Query != null) existing.Req_Query = patch.Req_Query;
                if (patch.Req_Protocal != null) existing.Req_Protocal = patch.Req_Protocal;
                if (patch.Req_Timestamp != null) existing.Req_Timestamp = patch.Req_Timestamp;
                if (patch.Req_LocalIP != null) existing.Req_LocalIP = patch.Req_LocalIP;
                if (patch.Req_LocalPort != null) existing.Req_LocalPort = patch.Req_LocalPort;
                if (patch.Req_RemoteIP != null) existing.Req_RemoteIP = patch.Req_RemoteIP;
                if (patch.Req_RemotePort != null) existing.Req_RemotePort = patch.Req_RemotePort;
                if (patch.Req_Method != null) existing.Req_Method = patch.Req_Method;
                if (patch.Req_Scheme != null) existing.Req_Scheme = patch.Req_Scheme;
                if (patch.Req_ContentType != null) existing.Req_ContentType = patch.Req_ContentType;
                if (patch.Res_Code != null) existing.Res_Code = patch.Res_Code;
                if (patch.Res_Note != null) existing.Res_Note = patch.Res_Note;
                // Only sync Req_ParamList if the caller actually included it - same "omitted = don't
                // touch" rule as every other field here. An explicit empty array still means "clear it",
                // since that is a provided value, just an empty one.
                if (patch.Req_ParamList != null) SyncReqParamList(existing, patch.Req_ParamList);

                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.ControllerTraces.AnyAsync(e => e.ControllerTraceId == id, ct))
                    {
                        return NotFound(new { error = "ControllerTrace was deleted by another request", id });
                    }
                    return Conflict(new { error = "Concurrency conflict, please reload and try again.", id });
                }

                return Ok(existing);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error patching ControllerTrace {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while patching the record.", details = ex.Message });
            }
        }

        /// <summary>
        /// 把 <paramref name="existing"/>（已被追蹤、且已 Include 過 Req_ParamList）的子項目同步成
        /// <paramref name="incomingList"/> 的內容：依 URLParamId 比對 - 相符的更新 tag／value，
        /// incomingList 中沒有對應既有項目的視為新增，existing 中沒有出現在 incomingList 的則刪除。
        /// 刪除時特別用 _context.URLParams.Remove(...) 明確標記成 Deleted，而不是只把它從
        /// existing.Req_ParamList 這個集合中移除 - 因為 URLParam.ControllerTraceId 這個外鍵是
        /// nullable、且沒有設定 cascade delete，單純從集合移除在 EF 預設的 ClientSetNull 行為下只會把
        /// 外鍵設成 null（變成孤兒資料列），不會真的刪除那一筆 URLParam。
        /// </summary>
        private void SyncReqParamList(ControllerTrace existing, List<URLParam>? incomingList)
        {
            incomingList ??= new List<URLParam>();

            var incomingIds = incomingList.Where(p => p.URLParamId != 0).Select(p => p.URLParamId).ToHashSet();
            var toRemove = existing.Req_ParamList.Where(p => !incomingIds.Contains(p.URLParamId)).ToList();
            foreach (var orphan in toRemove)
            {
                existing.Req_ParamList.Remove(orphan);
                _context.URLParams.Remove(orphan);
            }

            foreach (var incomingParam in incomingList)
            {
                if (incomingParam.URLParamId != 0)
                {
                    var match = existing.Req_ParamList.FirstOrDefault(p => p.URLParamId == incomingParam.URLParamId);
                    if (match != null)
                    {
                        match.tag = incomingParam.tag;
                        match.value = incomingParam.value;
                        continue;
                    }
                }

                // 沒有 Id，或 Id 對不到任何既有子項目 - 視為新增，而不是默默丟掉。
                existing.Req_ParamList.Add(new URLParam
                {
                    tag = incomingParam.tag,
                    value = incomingParam.value
                });
            }
        }

        /// <summary> 刪除指定 Id 的 ControllerTrace 紀錄。 </summary>
        /// <remarks> DELETE: api/ControllerTrace/Delete/5 </remarks>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
        {
            try
            {
                var entity = await _context.ControllerTraces.Include(e => e.Req_ParamList).FirstOrDefaultAsync(e => e.ControllerTraceId == id, ct);
                if (entity == null)
                {
                    return NotFound(new { error = "ControllerTrace not found", id });
                }

                _context.ControllerTraces.Remove(entity);
                await _context.SaveChangesAsync(ct);

                return Ok(new { message = "ControllerTrace deleted successfully", id });

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting ControllerTrace {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while deleting the record.", details = ex.Message });
            }
        }
    }

    /// <summary> <see cref="ControllerTraceController.Query"/> 的過濾條件；所有欄位皆可選，未指定（null／空白）者不參與過濾。 </summary>
    public class ControllerTraceQueryFilter
    {
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        /// <summary> 模糊比對（Contains）。 </summary>
        public string? Req_Path { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Res_Code { get; set; }
        public DateTimeOffset? ReqTimestampFrom { get; set; }
        public DateTimeOffset? ReqTimestampTo { get; set; }

        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }



    /// <summary> <see cref="ControllerTraceController.Query"/> 的過濾條件；所有欄位皆可選，未指定（null／空白）者不參與過濾。 </summary>
    public class ControllerTraceQueryFilterEx
    {
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        /// <summary> 模糊比對（Contains）。 </summary>
        public string? Req_Path { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Res_Code { get; set; }
        public DateTimeOffset? ReqTimestampFrom { get; set; }
        public DateTimeOffset? ReqTimestampTo { get; set; }

        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;

        /// <summary>
        /// 提供時（即使是空陣列）會把 Req_ParamList 同步成這個陣列的內容（新增／更新／刪除子項目）；
        /// 不提供（null）則維持原狀不變。
        /// </summary>
        public List<URLParam>? Req_ParamList { get; set; }
    }

    /// <summary> <see cref="ControllerTraceController.Query"/> 的分頁查詢結果。 </summary>
    public class ControllerTraceQueryResult
    {
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<ControllerTrace> Items { get; set; } = new();
    }

    /// <summary>
    /// <see cref="ControllerTraceController.Patch"/> 的局部更新內容；所有欄位皆可選，未提供（null）的欄位
    /// 不會被更動。注意：因此這裡沒辦法把欄位「明確清成 null」 - 那種情況請改用 Update（PUT）。
    /// </summary>
    public class ControllerTracePatch
    {
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public bool? P_IsAuthenticated { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        public string? Req_Path { get; set; }
        public string? Req_Query { get; set; }
        public string? Req_Protocal { get; set; }
        public DateTimeOffset? Req_Timestamp { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_LocalPort { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Req_RemotePort { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_Scheme { get; set; }
        public string? Req_ContentType { get; set; }
        public string? Res_Code { get; set; }
        public string? Res_Note { get; set; }
        /// <summary>
        /// 提供時（即使是空陣列）會把 Req_ParamList 同步成這個陣列的內容（新增／更新／刪除子項目）；
        /// 不提供（null）則維持原狀不變。
        /// </summary>
        public List<URLParam>? Req_ParamList { get; set; }
    }
}