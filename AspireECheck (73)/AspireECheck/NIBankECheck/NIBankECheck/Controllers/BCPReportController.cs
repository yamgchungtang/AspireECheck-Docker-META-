using FeelSharp;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using NIGateV3._1.SignModels;
using NLog;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code
namespace NIGateV3._1.Controllers
{
    /// <summary>
    /// 提供用於查詢 使用者登入和登出報告詳細資訊的 API 端點。
    /// </summary>
    /// <remarks>This controller is intended for use within the BCP reporting system and exposes actions for
    /// retrieving user authentication activity. All responses are formatted as JSON. The controller requires dependency
    /// injection of user, role, and sign-in managers, configuration, database context, Redis helper, and dictionary
    /// service.</remarks>
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class BCPReportController : NIController/*ControllerBase*/
    {
        #region initial
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _dictionary;

        public BCPReportController(UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<Custom_IdentityUser> signInManager,
            IConfiguration config,
            Identity_DbContext context,
            IRedisHelper redis,
            INIDictionaryService niDic)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _config = config;
            _context = context;
            _Redis = redis;
            _dictionary = niDic;
        }
        #endregion initial

        /// <summary>
        /// 報表查詢 - 使用者登出/入明細表
        /// </summary>
        /// <param name="bCPQueryInput3"></param>
        /// <returns></returns>
        /// <remarks>輸入欄位: 分行別代號, 操作者 ID, 日期區域類別, 登入/登出日期(西元)(起/迄), 查詢類別.   輸出欄位: 序號, 操作者姓名, 查詢類別, 登出/登出日期, Client IP Address</remarks>
        [HttpPost]
        public async Task<List<BCPLogReport3>> BCPQueryLogin([FromBody] BCPQueryInput3 bCPQueryInput3, CancellationToken ct = default)
        {
            List<BCPLogReport3> outList = new();


            try
            {
                var query = _context.ControllerTraces.Where(e => 1 == 1);


                query = query.Include(e => e.Req_ParamList);
                query = query.Where(e => (e.ControllerName == "Login" && (e.ActionName == "Login" || e.ActionName == "Logout")));
                if (bCPQueryInput3.p_ID != null) //使用者 ID(20231215_David_補上缺的查詢條件)
                {
                    query = query.Where(e => e.Index1 == bCPQueryInput3.p_ID);
                    //query = query.Where(e => e.Index1.Contains(bCPQueryInput3.p_ID)); //20231215_David_模糊查詢(LIKE)
                }
                //if (bCPQueryInput3.p_Name != null) //使用者姓名
                //{
                //query = query.Where(e => e.P_Name == bCPQueryInput3.p_Name);
                ////query = query.Where(e => e.P_Name.Contains(bCPQueryInput3.p_Name)); //20231215_David_模糊查詢(LIKE)
                //}
                if (bCPQueryInput3.LogType != null) //日期區域類別(20231215_David_補上缺的查詢條件)
                    query = query.Where(e => e.ActionName == bCPQueryInput3.LogType);
                if (bCPQueryInput3.p_DateStart != null) //登入/登出日期(西元年)(起)
                    query = query.Where(e => e.Req_Timestamp >= bCPQueryInput3.p_DateStart);
                if (bCPQueryInput3.p_DateEnd != null) //登入/登出日期(西元年)(迄)
                    query = query.Where(e => e.Req_Timestamp <= bCPQueryInput3.p_DateEnd);
                //if (InData.LogIP != null)
                //query = query.Where(e => e.Req_RemoteIP == InData.LogIP);
                //----------//----------//----------//----------//----------//
                var list = await query.ToListAsync(ct);
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    BCPLogReport3 lg = new()
                    {
                        seqNum = seq++, //序號
                        //----------
                        Id = trace.ControllerTraceId,
                        //----------
                        p_Name = trace.P_Name == null ? trace.Index1 : trace.P_Name, //使用者姓名
                        LogType = trace.ActionName == null ? "Login" : trace.ActionName, //查詢類別
                        LogTime = (trace.Req_Timestamp) ?? DateTimeOffset.Now, //登入/登出時間
                        LogIP = trace.Req_RemoteIP, //Client IP Address
                    };


                    outList.Add(lg);
                }

                SaveTrace(int.Parse("0"), "成功");


                return outList;
            }
            catch //(Exception ex)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return outList;
            }
            return outList;
        }

        /// <summary>
        /// Queries controller trace records based on the provided filter criteria.
        /// </summary>
        /// <param name="checkinfo">The query filter containing optional criteria for filtering controller traces.</param>
        /// <returns>A list of controller trace records matching the specified criteria, or an empty list if an error occurs.</returns>
        [HttpPost]
        public async Task<ActionResult<List<ControllerTrace>>> QueryControllerTrace(ControllerTraceQuery checkinfo, CancellationToken ct = default)
        {
            List<ControllerTrace> listCheckInfoDB = new();
            try
            {
                var query = _context.ControllerTraces
                    .Include(c => c.Req_ParamList)
                    .AsQueryable();

                if (checkinfo.Req_TimestampBegin != null)
                    query = query.Where(e => e.Req_Timestamp >= checkinfo.Req_TimestampBegin);

                if (checkinfo.Req_TimestampEnd != null)
                    query = query.Where(e => e.Req_Timestamp <= checkinfo.Req_TimestampEnd);

                if (!string.IsNullOrEmpty(checkinfo.ActionName))
                    query = query.Where(c => c.ActionName.StartsWith(checkinfo.ActionName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Query))
                    query = query.Where(c => c.Req_Query.StartsWith(checkinfo.Req_Query));

                if (!string.IsNullOrEmpty(checkinfo.ControllerName))
                    query = query.Where(c => c.ControllerName.StartsWith(checkinfo.ControllerName));

                if (!string.IsNullOrEmpty(checkinfo.P_Name))          // ✅ 只保留一次
                    query = query.Where(c => c.P_Name.StartsWith(checkinfo.P_Name));

                if (!string.IsNullOrEmpty(checkinfo.Index1))
                    query = query.Where(c => c.Index1.StartsWith(checkinfo.Index1));

                if (!string.IsNullOrEmpty(checkinfo.Index2))
                    query = query.Where(c => c.Index2.StartsWith(checkinfo.Index2));

                if (checkinfo.P_IsAuthenticated != null)
                    query = query.Where(c => c.P_IsAuthenticated == checkinfo.P_IsAuthenticated);

                if (!string.IsNullOrEmpty(checkinfo.Req_ContentType))
                    query = query.Where(c => c.Req_ContentType.Equals(checkinfo.Req_ContentType));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalIP))
                    query = query.Where(c => c.Req_LocalIP.StartsWith(checkinfo.Req_LocalIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalPort))
                    query = query.Where(c => c.Req_LocalPort.StartsWith(checkinfo.Req_LocalPort));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemoteIP))
                    query = query.Where(c => c.Req_RemoteIP.StartsWith(checkinfo.Req_RemoteIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemotePort))
                    query = query.Where(c => c.Req_RemotePort.StartsWith(checkinfo.Req_RemotePort));

                if (!string.IsNullOrEmpty(checkinfo.Res_Code))
                    query = query.Where(c => c.Res_Code.StartsWith(checkinfo.Res_Code));

                if (!string.IsNullOrEmpty(checkinfo.Res_Note))
                    query = query.Where(c => c.Res_Note.StartsWith(checkinfo.Res_Note));

                if (!string.IsNullOrEmpty(checkinfo.RouteName))
                    query = query.Where(c => c.RouteName.StartsWith(checkinfo.RouteName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Scheme))
                    query = query.Where(c => c.Req_Scheme.StartsWith(checkinfo.Req_Scheme));


                if (checkinfo.Req_ParamList != null)
                {
                    foreach (var param in checkinfo.Req_ParamList)
                    {
                        if (!string.IsNullOrEmpty(param.Key) && !string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key) && d.value.StartsWith(param.Value)));
                        }
                        else if (!string.IsNullOrEmpty(param.Key))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key)));
                        }
                        else if (!string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.value.StartsWith(param.Value)));
                        }
                    }
                }

                //query = query.Where(c => c.Req_ParamList != null && (c.Req_ParamList.Where(d=>d.tag)));


                listCheckInfoDB = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                                    .ToListAsync(query, ct);
                return Ok(listCheckInfoDB);
            }
            catch (Exception ex)
            {
                return Ok(listCheckInfoDB);
            }
        }

        /// <summary>
        /// 依條件查詢 Controller 追蹤記錄，分頁後再用 FEEL (Friendly Enough Expression Language)
        /// 布林運算式對這一頁的結果做進一步篩選。依 ControllerTraceId 由新到舊排序。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="checkinfo">包含查詢條件與分頁參數（Page、PageSize）的物件。</param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝ControllerTrace 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        [HttpPost]
        public async Task<ActionResult<List<ControllerTrace>>> QueryControllerTraceThenFeel(ControllerTraceQueryEx checkinfo, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (checkinfo == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = checkinfo.PageSize < 1 ? 50 : Math.Min(checkinfo.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = checkinfo.Page < 1 ? 1 : Math.Min(checkinfo.Page, maxPage);

            try
            {
                var query = _context.ControllerTraces
                    .Include(c => c.Req_ParamList)
                    .AsQueryable();

                if (checkinfo.Req_TimestampBegin != null)
                    query = query.Where(e => e.Req_Timestamp >= checkinfo.Req_TimestampBegin);

                if (checkinfo.Req_TimestampEnd != null)
                    query = query.Where(e => e.Req_Timestamp <= checkinfo.Req_TimestampEnd);

                if (!string.IsNullOrEmpty(checkinfo.ActionName))
                    query = query.Where(c => c.ActionName.StartsWith(checkinfo.ActionName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Query))
                    query = query.Where(c => c.Req_Query.StartsWith(checkinfo.Req_Query));

                if (!string.IsNullOrEmpty(checkinfo.ControllerName))
                    query = query.Where(c => c.ControllerName.StartsWith(checkinfo.ControllerName));

                if (!string.IsNullOrEmpty(checkinfo.P_Name))
                    query = query.Where(c => c.P_Name.StartsWith(checkinfo.P_Name));

                if (!string.IsNullOrEmpty(checkinfo.Index1))
                    query = query.Where(c => c.Index1.StartsWith(checkinfo.Index1));

                if (!string.IsNullOrEmpty(checkinfo.Index2))
                    query = query.Where(c => c.Index2.StartsWith(checkinfo.Index2));

                if (checkinfo.P_IsAuthenticated != null)
                    query = query.Where(c => c.P_IsAuthenticated == checkinfo.P_IsAuthenticated);

                if (!string.IsNullOrEmpty(checkinfo.Req_ContentType))
                    query = query.Where(c => c.Req_ContentType.Equals(checkinfo.Req_ContentType));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalIP))
                    query = query.Where(c => c.Req_LocalIP.StartsWith(checkinfo.Req_LocalIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalPort))
                    query = query.Where(c => c.Req_LocalPort.StartsWith(checkinfo.Req_LocalPort));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemoteIP))
                    query = query.Where(c => c.Req_RemoteIP.StartsWith(checkinfo.Req_RemoteIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemotePort))
                    query = query.Where(c => c.Req_RemotePort.StartsWith(checkinfo.Req_RemotePort));

                if (!string.IsNullOrEmpty(checkinfo.Res_Code))
                    query = query.Where(c => c.Res_Code.StartsWith(checkinfo.Res_Code));

                if (!string.IsNullOrEmpty(checkinfo.Res_Note))
                    query = query.Where(c => c.Res_Note.StartsWith(checkinfo.Res_Note));

                if (!string.IsNullOrEmpty(checkinfo.RouteName))
                    query = query.Where(c => c.RouteName.StartsWith(checkinfo.RouteName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Scheme))
                    query = query.Where(c => c.Req_Scheme.StartsWith(checkinfo.Req_Scheme));

                if (checkinfo.Req_ParamList != null)
                {
                    foreach (var param in checkinfo.Req_ParamList)
                    {
                        if (!string.IsNullOrEmpty(param.Key) && !string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key) && d.value.StartsWith(param.Value)));
                        }
                        else if (!string.IsNullOrEmpty(param.Key))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key)));
                        }
                        else if (!string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.value.StartsWith(param.Value)));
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
                _logger.Error(ex, "Error in QueryControllerTraceThenFeel");
                return StatusCode(500, new { error = "An error occurred while querying controller trace information." });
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


    }


}
