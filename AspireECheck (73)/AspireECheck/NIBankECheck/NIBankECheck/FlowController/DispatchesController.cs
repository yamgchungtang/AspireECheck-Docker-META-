using AutoMapper;
using FeelSharp;
using FParsec;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.CodeAnalysis.Elfie.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.FSharp.Core;
using Newtonsoft.Json;
using NIAdminV1.Common;
using NIBankECheck.MyHub;
using NIBankECheck.Services;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using Org.BouncyCastle.Ocsp;
using StackExchange.Redis;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.AccessControl;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using Telerik.SvgIcons;
using static FeelSharp.Core.Exp;

namespace NIBankECheck.Controllers
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class DispatchesController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly Identity_DbContextFlow _contextFlow;
        private readonly IAccountService _accountService;
        private readonly IMapper _mapper;
        // ✅ 強型別 IHubContext
        private readonly IHubContext<FidoHub, IFidoHubClient> _hubContext;
        private readonly IUserConnectionRegistry _registry;

        private readonly HttpClient _httpClient;

        public DispatchesController(
            Identity_DbContext context,
            Identity_DbContextFlow contextFlow,
            IAccountService accountService,
            IMapper mapper,
            IUserConnectionRegistry registry,
            IHttpClientFactory httpClientFactory,
            // ✅ 強型別
            IHubContext<FidoHub, IFidoHubClient> hubContext)
        {
            _context = context;
            _mapper = mapper;
            
            _contextFlow = contextFlow;
            _accountService = accountService;
            _hubContext = hubContext;
            _registry = registry;

            _httpClient = httpClientFactory.CreateClient();
        }

        // ── CRUD ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 取得所有 Dispatch 記錄。
        /// </summary>
        /// <returns>返回 Dispatch 列表。</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DispatchDto>>> GetDispatches(CancellationToken ct = default)
        {
            try
            {
                List<DispatchDto> outList = new();
                var all = await _context.Dispatches
                    .Include(d => d.genericDecision)
                    .AsNoTracking()
                    .ToListAsync(ct);
                foreach (var item in all)
                {
                    DispatchDto newOne = _mapper.Map<DispatchDto>(item);
                    outList.Add(newOne);
                }
                return Ok(outList);
            }
            catch
            {
                return NotFound();
            }
        }

        /// <summary>
        /// 依 ID 取得特定的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <returns>返回 Dispatch 物件，若不存在則回傳 404。</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DispatchDto>> GetDispatch(int id, CancellationToken ct = default)
        {
            var dispatch = await _context.Dispatches
                .Include(d => d.genericDecision)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id, ct);

            if (dispatch == null)
                return NotFound();

            DispatchDto newOne = _mapper.Map<DispatchDto>(dispatch);
            return Ok(newOne);
        }

        /// <summary>
        /// 回傳空白的 DispatchDtoQuery 查詢初始值，供前端初始化查詢條件使用。
        /// </summary>
        /// <returns>空白 DispatchDtoQuery 物件。</returns>
        [HttpGet]
        public async Task<ActionResult<DispatchDtoQuery>> InitialQuery(CancellationToken ct = default)
        {
            return new DispatchDtoQuery();
        }

        /// <summary>
        /// 依查詢條件篩選 Dispatch 記錄。
        /// </summary>
        /// <param name="inData">查詢條件 DTO，支援多欄位篩選。</param>
        /// <returns>符合條件的 Dispatch 列表，若發生錯誤則回傳 404。</returns>
        [HttpPost]
        public async Task<ActionResult<List<DispatchDto>>> QueryDispatch(DispatchDtoQuery inData, CancellationToken ct = default)
        {
            try
            {
                var query = _context.Dispatches
                    .Include(d => d.genericDecision)
                    .Where(e => 1 == 1);

                QueryFilter<DispatchDtoQuery, Dispatch>(inData, ref query);
                var dispatch = await query.ToListAsync(ct);

                List<DispatchDto> outList = new();
                foreach (var item in dispatch)
                {
                    DispatchDto newOne = new();
                    ObjectCloner.DuckCopyDeep(newOne, item);
                    outList.Add(newOne);
                }
                return Ok(outList);
            }
            catch (Exception e)
            {
                return NotFound();
            }
        }

        /// <summary>
        /// 更新現有的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <param name="dispatchDto">包含更新資料的 DTO</param>
        /// <returns>成功則回傳 200，否則回傳錯誤訊息。</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutDispatch(int id, DispatchDto dispatchDto, CancellationToken ct = default)
        {
            if (id != dispatchDto.Id)
                return BadRequest("URL 中的 ID 與傳入的 ID 不符。");

            var dispatch = await _context.Dispatches
                .Include(d => d.genericDecision)
                .FirstOrDefaultAsync(d => d.Id == id, ct);
            if (dispatch == null)
                return NotFound();

            dispatch.Object = dispatchDto.Object;
            dispatch.Node = dispatchDto.Node;
            dispatch.Cn = dispatchDto.Cn;
            dispatch.Ou = dispatchDto.Ou;
            dispatch.Description = dispatchDto.Description;
            dispatch.GenericDecisionId = dispatchDto.GenericDecisionId;
            dispatch.genericDecision = dispatchDto.genericDecision;

            try
            {
                await _context.SaveChangesAsync(ct);
                return Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DispatchExists(id))
                    return NotFound();
                throw;
            }
        }

        /// <summary>
        /// 建立新的 Dispatch 記錄。
        /// </summary>
        /// <param name="dispatchDto">包含新 Dispatch 資料的 DTO。</param>
        /// <returns>返回已建立的 Dispatch 記錄。</returns>
        [HttpPost]
        public async Task<ActionResult<DispatchDto>> PostDispatch(DispatchDto dispatchDto, CancellationToken ct = default)
        {
            try
            {
                var dispatch = new Dispatch
                {
                    Object = dispatchDto.Object,
                    Node = dispatchDto.Node,
                    Cn = dispatchDto.Cn,
                    Ou = dispatchDto.Ou,
                    Description = dispatchDto.Description,
                    GenericDecisionId = dispatchDto.GenericDecisionId,
                    genericDecision = dispatchDto.genericDecision
                };

                _context.Dispatches.Add(dispatch);
                await _context.SaveChangesAsync(ct);

                return Ok(CreatedAtAction(nameof(GetDispatch), new { id = dispatch.Id }, dispatch).Value);
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// 刪除指定 ID 的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <returns>成功則回傳 200，若不存在則回傳 404。</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDispatch(int id, CancellationToken ct = default)
        {
            try
            {
                var dispatch = await _context.Dispatches
                    .Include(d => d.genericDecision)
                    .FirstOrDefaultAsync(d => d.Id == id, ct);
                if (dispatch == null)
                    return NotFound();

                _context.Dispatches.Remove(dispatch);
                await _context.SaveChangesAsync(ct);
                return Ok();
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        #region // ── SignalR 通知 ──────────────────────────────────────────────────────

        /// <summary>
        /// 透過 SignalR 向指定使用者推送無參數命令（0 個訊息參數）。
        /// </summary>
        /// <param name="username">目標使用者帳號。</param>
        /// <param name="cmd">SignalR Hub 方法名稱，預設為 ReceiveUserMessage。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        /// <returns>成功回傳連線數量摘要，使用者離線則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> NotifyUser0(
            string username = "",
            string cmd = "ReceiveUserMessage",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
                return BadRequest("username is required.");
            if (string.IsNullOrWhiteSpace(cmd))
                return BadRequest("cmd is required.");

            var connections = _registry.GetConnections(username.Trim());
            if (connections.Count == 0)
                return NotFound("User not online.");

            var targets = connections.Distinct().ToArray();
            // ✅ 強型別
            await _hubContext.Clients.Clients(targets).ReceiveUserMessage(string.Empty);

            
            return Ok(new { username = username.Trim(), cmd = cmd.Trim(), connections = targets.Length, args = 0 });
        }

        /// <summary>
        /// 透過 SignalR 向指定使用者推送含 1 個字串訊息的命令。
        /// </summary>
        /// <param name="username">目標使用者帳號。</param>
        /// <param name="cmd">SignalR Hub 方法名稱，預設為 ReceiveUserMessage。</param>
        /// <param name="message">要推送的訊息內容。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        /// <returns>成功回傳連線數量摘要，使用者離線則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> NotifyUser(
            string username = "",
            //string cmd = "ReceiveUserMessage",
            string message = "",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
                return BadRequest("username is required.");
            //if (string.IsNullOrWhiteSpace(cmd))
            //    return BadRequest("cmd is required.");

            var connections = _registry.GetConnections(username.Trim());
            if (connections.Count == 0)
                return NotFound("User not online.");

            var targets = connections.Distinct().ToArray();
            // ✅ 強型別
            await _hubContext.Clients.Clients(targets).ReceiveUserMessage(message ?? string.Empty);

            return Ok(new { username = username.Trim(), /*cmd = cmd.Trim(),*/ connections = targets.Length });
        }

        /// <summary>
        /// NotifyUser 的別名端點（功能與 NotifyUser 相同），推送含 1 個字串訊息的命令。
        /// </summary>
        /// <param name="username">目標使用者帳號。</param>
        /// <param name="cmd">SignalR Hub 方法名稱，預設為 ReceiveUserMessage。</param>
        /// <param name="message">要推送的訊息內容。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        /// <returns>成功回傳連線數量摘要，使用者離線則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> NotifyUser1(
            string username = "",
            //string cmd = "ReceiveUserMessage",
            string message = "",
            CancellationToken cancellationToken = default)
        {
            return await NotifyUser(username, /*cmd, */message, cancellationToken);
        }

        /// <summary>
        /// 透過 SignalR 向指定使用者推送含 2 個字串訊息的命令。
        /// </summary>
        /// <param name="username">目標使用者帳號。</param>
        /// <param name="cmd">SignalR Hub 方法名稱，預設為 ReceiveUserMessage。</param>
        /// <param name="message">第一個訊息參數。</param>
        /// <param name="message2">第二個訊息參數。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        /// <returns>成功回傳連線數量摘要，使用者離線則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> NotifyUser2(
            string username = "",
            string cmd = "ReceiveUserMessage",
            string message = "",
            string message2 = "",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
                return BadRequest("username is required.");
            if (string.IsNullOrWhiteSpace(cmd))
                return BadRequest("cmd is required.");

            var connections = _registry.GetConnections(username.Trim());
            if (connections == null || connections.Count == 0)
                return NotFound("User not online.");

            // ✅ 強型別：ReceiveGroupMessage 傳送兩個字串
            await _hubContext.Clients
                .Clients(connections.Distinct())
                .ReceiveGroupMessage(message ?? string.Empty, message2 ?? string.Empty);

            return Ok(new { username = username.Trim(), cmd = cmd.Trim(), connections = connections.Count, args = 2 });
        }

        /// <summary>
        /// 透過 SignalR 向指定使用者推送任意數量參數的命令（底層使用 Notify）。
        /// </summary>
        /// <param name="username">目標使用者帳號。</param>
        /// <param name="cmd">SignalR Hub 方法名稱，預設為 ReceiveUserMessage。</param>
        /// <param name="msgs">要傳送的參數陣列（可為 null）。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        /// <returns>成功回傳連線數量與參數個數摘要，使用者離線則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CoreNotifyUser(
            string username = "",
            object?[]? msgs = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
                return BadRequest("username is required.");
          
            var connections = _registry.GetConnections(username);
            if (connections.Count == 0)
                return NotFound("User not online.");

            var payload = msgs ?? Array.Empty<object?>();
            // ✅ 強型別
            await _hubContext.Clients.Clients(connections).Notify(payload);
            return Ok(new { username, connections = connections.Count,args = payload.Length });
        }

        #endregion // ── SignalR 通知 ──────────────────────────────────────────────────────


        // ── 流程通知 / 流程操作 ───────────────────────────────────────────────
        [Trace]
        /// <summary>
        /// 依流程名稱找到對應的 TaskFlow，對符合 FEEL 條件的使用者發送 SignalR 通知並記錄 TaskRecord。
        /// </summary>
        /// <param name="TaskFlowName">目標流程名稱（唯一識別）。</param>
        /// <param name="claimTag">用於比對使用者 Claim 的標籤，預設為 CheckInfoDB。</param>
        /// <param name="msgs">要推送的 SignalR 訊息參數陣列。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功回傳 200，流程不存在或重複則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Trace]
        public async Task<IActionResult> ProcessNotify(
            [FromQuery] string TaskFlowName,
            [FromQuery] string claimTag = "CheckInfoDB",
            [FromBody] object?[]? msgs = null,
            [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            try
            {
                var engine = FeelEngine.Create();
                var listFlows = await _contextFlow.TaskFlows
                    .Where(t => t.TaskFlowName == TaskFlowName)
                    .ToListAsync(ct);

                if (listFlows == null || !listFlows.Any() || listFlows.Count > 1)
                    return NotFound();

                TaskFlow flow = listFlows.First();

                if (flow.NotifyDateTime != null)
                {
                    var span = flow.NotifyDateTime - flow.CreateDateTime;
                }

                var flowNodes = flow.listDispatches.Where(d => d.Node == flow.CurrentNode).ToList();
                if (flowNodes == null || !flowNodes.Any() || flowNodes.Count > 1)
                    return NotFound();

                var dispatch = flowNodes.First();
                GenericDecision decision = dispatch.genericDecision;

                decision.ActionAcceptRoles.Split(',').ToList().ForEach(async role =>
                {
                    UserSearchData userSearchData = new UserSearchData();
                    userSearchData.role = role;

                    UserGridData da = await _accountService.GetUsersOnRoleEx(userSearchData, flow.ObjectName);
                    foreach (var user in da.rows)
                    {
                        InputUserDt userData = new()
                        {
                            uid = "", upass = "", uname = "",
                            UserName = user.UserName,
                            roles = "", claims = "", branch = "", type = "", value = ""
                        };
                        var claimList = await _accountService.GetUserClaims(userData);
                        var re = claimList.FirstOrDefault(c => c.text == claimTag);
                        var result = engine.EvaluateUnaryTests(re.value, flow.checkInfoDB);
                        if (result.IsSuccess)
                        {
                            var flowMessage = flow.ToTaskFlowMessage();

                            if (msgs == null)
                            {
                                msgs = new object?[] { JsonConvert.SerializeObject(flowMessage) };
                            }
                            else
                            {
                                msgs = msgs.Append(JsonConvert.SerializeObject(flowMessage)).ToArray();
                            }

                            await CoreNotifyUser(user.UserName, msgs, ct);

                            Add("TaskFlowName", flow.TaskFlowName);
                            Add("ObjectName", flow.ObjectName);
                            Add("Operator", Operator);
                            Add("Action", "Notify");
                            Add("ClaimTag", claimTag);
                        


                            TaskRecord taskRecord = new TaskRecord
                            {
                                Action = "Notify",
                                ObjectName = flow.ObjectName,
                                OperatorName = Operator,
                                CurrentNode = flow.CurrentNode,
                                Target = user.UserName,
                                DateTime = DateTimeOffset.Now,
                                Remark = "",
                                strDispatchJson = "",
                                pkcs7Base64 = "",
                                Base64 = flow.Base64,
                            };
                            flow.AppendTaskRecord(taskRecord);
                        }
                    }
                });

                return Ok();
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        [Trace]
        /// <summary>
        /// 對指定流程執行 CheckOut（鎖定流程），驗證操作人員角色與 FEEL 條件後鎖定並記錄 TaskRecord。
        /// </summary>
        /// <param name="TaskFlowName">目標流程名稱（唯一識別）。</param>
        /// <param name="claimTag">用於比對使用者 Claim 的標籤，預設為 CheckInfoDB。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功回傳 200 並附帶流程資料；已鎖定則回傳 400；不存在則回傳 404。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Trace]
        public async Task<ActionResult<TaskFlow>> ProcesCheckOut(
            [FromQuery] string TaskFlowName,
            [FromQuery] string claimTag = "CheckInfoDB",
            [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            try
            {
                var engine = FeelEngine.Create();
                var listFlows = await _contextFlow.TaskFlows
                    .Where(t => t.TaskFlowName == TaskFlowName)
                    .ToListAsync(ct);

                if (listFlows == null || !listFlows.Any() || listFlows.Count > 1)
                    return NotFound();

                TaskFlow flow = listFlows.First();
                if (flow.IsLocked)
                    return BadRequest();

                if (flow.NotifyDateTime != null)
                {
                    var span = flow.NotifyDateTime - flow.CreateDateTime;
                }

                var flowNodes = flow.listDispatches.Where(d => d.Node == flow.CurrentNode).ToList();
                if (flowNodes == null || !flowNodes.Any() || flowNodes.Count > 1)
                    return NotFound();

                var dispatch = flowNodes.First();
                GenericDecision decision = dispatch.genericDecision;
                var roleList = decision.ActionAcceptRoles.Split(',');
                var result = await _accountService.IsInAnyRole(Operator, roleList.ToList());

                if (result != null && result.errorCode == "0")
                {
                    InputUserDt userData = new()
                    {
                        uid = "", upass = "", uname = "",
                        UserName = Operator,
                        roles = "", claims = "", branch = "", type = "", value = ""
                    };
                    var claimList = await _accountService.GetUserClaims(userData);
                    var re = claimList.FirstOrDefault(c => c.text == claimTag);
                    if (re != null)
                    {
                        var result1 = engine.EvaluateUnaryTests(re?.value, flow.checkInfoDB);
                        if (result1.IsSuccess)
                        {
                            flow.IsLocked = true;
                            flow.CheckOutDateTime = DateTime.Now;

                            TaskRecord taskRecord = new TaskRecord
                            {
                                Action = "CheckOut",
                                ObjectName = flow.ObjectName,
                                OperatorName = Operator,
                                CurrentNode = flow.CurrentNode,
                                Target = "",
                                DateTime = DateTimeOffset.Now,
                                Remark = "",
                                strDispatchJson = JsonConvert.SerializeObject(dispatch),
                                pkcs7Base64 = "",
                                Base64 = flow.Base64,
                            };
                            flow.AppendTaskRecord(taskRecord);
                            try
                            {
                                _context.Entry(flow).State = EntityState.Modified;
                                await _context.SaveChangesAsync(ct);

                                Add("TaskFlowName", flow.TaskFlowName);
                                Add("ObjectName", flow.ObjectName);
                                Add("Operator", Operator);
                                Add("Action", "CheckOut");
                                Add("ClaimTag", claimTag);

                                return Ok();
                            }
                            catch (DbUpdateConcurrencyException)
                            {
                                throw;
                            }
                        }
                    }
                    else throw new Exception();
                }

                return Ok(flow);
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        [Trace]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TaskFlow>> ProcessRead(
           [FromQuery] string TaskFlowName,
           [FromQuery] string claimTag = "CheckInfoDB",
           [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            try
            {
                var engine = FeelEngine.Create();
                var listFlows = await _contextFlow.TaskFlows
                    .Where(t => t.TaskFlowName == TaskFlowName)
                    .ToListAsync(ct);

                if (listFlows == null || !listFlows.Any() || listFlows.Count > 1)
                    return NotFound();

                TaskFlow flow = listFlows.First();
                //if (flow.IsLocked)
                //    return BadRequest();

                var flowNodes = flow.listDispatches.Where(d => d.Node == flow.CurrentNode).ToList();
                if (flowNodes == null || !flowNodes.Any() || flowNodes.Count > 1)
                    return NotFound();

                var dispatch = flowNodes.First();
                GenericDecision decision = dispatch.genericDecision;
                var roleList = decision.ActionAcceptRoles.Split(',');
                var result = await _accountService.IsInAnyRole(Operator, roleList.ToList());

                if (result != null && result.errorCode == "0")
                {
                    InputUserDt userData = new()
                    {
                        uid = "",
                        upass = "",
                        uname = "",
                        UserName = Operator,
                        roles = "",
                        claims = "",
                        branch = "",
                        type = "",
                        value = ""
                    };
                    var claimList = await _accountService.GetUserClaims(userData);
                    var re = claimList.FirstOrDefault(c => c.text == claimTag);
                    if (re != null)
                    {
                        var result1 = engine.EvaluateUnaryTests(re?.value, flow.checkInfoDB);
                        if (result1.IsSuccess)
                        {
                            flow.IsLocked = true;
                            flow.CheckOutDateTime = DateTime.Now;

                            TaskRecord taskRecord = new TaskRecord
                            {
                                Action = "Read",
                                ObjectName = flow.ObjectName,
                                OperatorName = Operator,
                                CurrentNode = flow.CurrentNode,
                                Target = "",
                                DateTime = DateTimeOffset.Now,
                                Remark = "",
                                strDispatchJson = JsonConvert.SerializeObject(dispatch),
                                pkcs7Base64 = "",
                                Base64 = flow.Base64,
                            };
                            flow.AppendTaskRecord(taskRecord);
                          
                        }
                    }
                    else throw new Exception();
                }


                return Ok(flow);

            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        [Trace]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TaskFlow>> ProcessDelete(
         [FromQuery] string TaskFlowName,
         [FromQuery] string claimTag = "CheckInfoDB",
         [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            try
            {
                var engine = FeelEngine.Create();
                var listFlows = await _contextFlow.TaskFlows
                    .Where(t => t.TaskFlowName == TaskFlowName)
                    .ToListAsync(ct);

                if (listFlows == null || !listFlows.Any() || listFlows.Count > 1)
                    return NotFound();

                TaskFlow flow = listFlows.First();
                //if (flow.IsLocked)
                //    return BadRequest();

                var flowNodes = flow.listDispatches.Where(d => d.Node == flow.CurrentNode).ToList();
                if (flowNodes == null || !flowNodes.Any() || flowNodes.Count > 1)
                    return NotFound();

                var dispatch = flowNodes.First();
                GenericDecision decision = dispatch.genericDecision;
                var roleList = decision.ActionAcceptRoles.Split(',');
                var result = await _accountService.IsInAnyRole(Operator, roleList.ToList());

                if (result != null && result.errorCode == "0")
                {
                    InputUserDt userData = new()
                    {
                        uid = "",
                        upass = "",
                        uname = "",
                        UserName = Operator,
                        roles = "",
                        claims = "",
                        branch = "",
                        type = "",
                        value = ""
                    };
                    var claimList = await _accountService.GetUserClaims(userData);
                    var re = claimList.FirstOrDefault(c => c.text == claimTag);
                    if (re != null)
                    {
                        var result1 = engine.EvaluateUnaryTests(re?.value, flow.checkInfoDB);
                        if (result1.IsSuccess)
                        {
                            try
                            {
                                _context.Entry(flow).State = EntityState.Deleted;
                                await _context.SaveChangesAsync(ct);
                                return Ok();
                            }
                            catch (DbUpdateConcurrencyException)
                            {
                                throw;
                            }

                        }
                    }
                    else throw new Exception();
                }


                return Ok(flow);

            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// 對指定流程執行 CheckIn（解鎖流程），確認流程已鎖定後解鎖並記錄時間。
        /// </summary>
        /// <param name="flowIn">前端傳入的 TaskFlow 資料。</param>
        /// <param name="TaskFlowName">目標流程名稱（唯一識別）。</param>
        /// <param name="claimTag">用於比對使用者 Claim 的標籤，預設為 CheckInfoDB。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功回傳 true；未鎖定則回傳 400；不存在則回傳 404。</returns>
        [HttpPost]
        [Trace]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<bool>> ProcessCheckIn(
            [FromBody] TaskFlow flowIn,
            [FromQuery] string TaskFlowName,
            [FromQuery] string claimTag = "CheckInfoDB",
            [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            try
            {
                var listFlows = await _contextFlow.TaskFlows
                    .Where(t => t.TaskFlowName == TaskFlowName)
                    .ToListAsync(ct);

                if (listFlows == null || !listFlows.Any() || listFlows.Count > 1)
                    return NotFound();

                TaskFlow flow = listFlows.First();
                if (!flow.IsLocked)
                    return BadRequest();

                flow = flowIn; // 前端傳入的資料覆蓋原有資料（可根據需求選擇性覆蓋特定欄位）

                try
                {
                    flow.CheckInDateTime = DateTime.Now;
                    flow.IsLocked = false;
                  

                    Add("TaskFlowName", flow.TaskFlowName);
                    Add("ObjectName", flow.ObjectName);
                    Add("Operator", Operator);
                    Add("Action", "CheckIn");
                    Add("ClaimTag", claimTag);

                    if (flow.IsCompleted == false)
                    {
                        await ProcessNotify(
                            flow.TaskFlowName,
                            claimTag,
                           /* [FromBody] object?[] ? msgs =*/ null,
                            Operator, ct);

                        _context.Entry(flow).State = EntityState.Modified;
                        await _context.SaveChangesAsync(ct);
                        return Ok(true);
                    }
                    if (flow.IsCompleted == true && flow.CurrentNode == """EndNode""")
                    {
                        _httpClient.BaseAddress = new Uri(flow.baseURL);
                        _httpClient.DefaultRequestHeaders.Authorization =
                             new AuthenticationHeaderValue("Bearer", flow.accessToken);
                        var content = new StringContent(flow.jsonStringBody, Encoding.UTF8, "application/json");
                        HttpResponseMessage response = await _httpClient.PostAsync(flow.apiURL, content, ct);
                        if (response.IsSuccessStatusCode)
                        {
                            // 手動讀取並反序列化回應
                            string responseJson = await response.Content.ReadAsStringAsync(ct);
                            flow.jsonStringResponse = responseJson;
                            Add("ResponseJson ", responseJson);
                            //var result = System.Text.Json.JsonSerializer.Deserialize<LoginResult_Model>(
                            //    responseJson,
                            //    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                            //);

                            //if (result?.errorCode == "0")
                            //    message = "登入成功！";
                            //else
                            //    message = $"登入失敗：{result?.message}";
                        }
                        else
                        {
                            //message = $"HTTP 錯誤：{response.StatusCode}";
                        }
                        _context.Entry(flow).State = EntityState.Modified;
                        await _context.SaveChangesAsync(ct);
                        Add("ClaimTag", claimTag);
                        return Ok(true);
                    }
                    else
                    {
                        return Ok(false);
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    throw;
                }
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }
        #region 建立流程
        // ── 建立流程 ──────────────────────────────────────────────────────────
        /// <summary>
        /// 建立以任意 JsonElement 為情境 的新 TaskFlow，適用於非固定型別的票據情境。
        /// </summary>
        /// <param name="ObjectName">物件名稱（對應公司代碼）。</param>
        /// <param name="StartNode">流程起始節點代碼。</param>
        /// <param name="Base64">原始票據 Base64 內容。</param>
        /// <param name="Context">任意 JSON 情境資料，直接存入 checkInfoDB。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功建立流程回傳 200 and flow.TaskFlowName，否則回傳 400。</returns>
        [HttpPost]
        public async Task<ActionResult<string>> CreateNewTaskFlowContext(
            string ObjectName, string StartNode,
            string Base64, System.Text.Json.JsonElement Context, string Operator = "", CancellationToken ct = default)
        {
            try
            {
                TaskFlow flow = new TaskFlow();
                flow.ObjectName = ObjectName;
                flow.StartNode = StartNode;
                flow.CurrentNode = StartNode;
                _context.Dispatches.Where(d => d.Object == ObjectName).ToList()
                    .ForEach(d => flow.listDispatches.Add(d));
                flow.Base64 = Base64;
                flow.pkcs7Base64 = "";
                flow.TaskFlowName = new Guid().ToString();

                TaskRecord taskRecord = new TaskRecord
                {
                    Action = "Create",
                    ObjectName = ObjectName,
                    OperatorName = Operator,
                    CurrentNode = StartNode,
                    Target = "",
                    DateTime = DateTimeOffset.Now,
                    Remark = "",
                    strDispatchJson = "",
                    pkcs7Base64 = "",
                    Base64 = Base64,
                };
                flow.listTaskRecords.Add(taskRecord);

                flow.checkInfoDB = Context;

                await _contextFlow.TaskFlows.AddAsync(flow, ct);
                await _contextFlow.SaveChangesAsync(ct);
                return Ok(flow.TaskFlowName);
            }
            catch (Exception e)
            {
                return BadRequest(e.Message);
            }
        }

        [Trace]
        [HttpPost]
        public async Task<ActionResult<string>> CreateNewTaskFlow(
          CreateTaskFlowRequest req, CancellationToken ct = default)
        {
            try
            {
                TaskFlow flow = new TaskFlow();
                flow.ObjectName = req.ObjectName;
                flow.StartNode = req.StartNode;
                flow.CurrentNode = req.StartNode;
                _context.Dispatches.Where(d => d.Object == req.ObjectName).ToList()
                    .ForEach(d => flow.listDispatches.Add(d));
                flow.Base64 = req.Base64;
                flow.pkcs7Base64 = "";
                flow.TaskFlowName = new Guid().ToString();
                flow.jsonStringBody = req.jsonStringBody;
                flow.accessToken = req.accessToken;
                flow.baseURL = req.baseURL;
                flow.apiURL = req.apiURL;


                Add("TaskFlowName", flow.TaskFlowName);
                Add("ObjectName", flow.ObjectName);
                Add("Operator", req.Operator);
                Add("Action", "Create");
               
                TaskRecord taskRecord = new TaskRecord
                {
                    Action = "Create",
                    ObjectName = req.ObjectName,
                    OperatorName = req.Operator,
                    CurrentNode = req.StartNode,
                    Target = "",
                    DateTime = DateTimeOffset.Now,
                    Remark = "",
                    strDispatchJson = "",
                    pkcs7Base64 = "",
                    Base64 = req.Base64,
                };
                flow.listTaskRecords.Add(taskRecord);

                using var doc = JsonDocument.Parse(req.Context);
                var contextElement = doc.RootElement.Clone();

                flow.checkInfoDB = contextElement;

                await _contextFlow.TaskFlows.AddAsync(flow, ct);
                await _contextFlow.SaveChangesAsync(ct);
                return Ok(flow.TaskFlowName);
            }
            catch (Exception e)
            {
                return BadRequest(e.Message);
            }
        }

        /// <summary>
        /// 建立一個新的任務流程情境並傳回其序列化的字串表示形式。
        /// </summary>
        /// <param name="ObjectName">若要為其建立任務流程的物件的名稱。</param>
        /// <param name="StartNode">任務流程起始節點的識別碼。.</param>
        /// <param name="Base64">包含任務流程所需附加資料的 Base64 編碼字串。不能為空或為 null。.</param>
        /// <param name="Context">一個 JSON 格式的字串，"{\"key\":\"value\"}"，表示任務流程的初始情境。必須是有效的 JSON 物件。</param>
        /// <param name="Operator">發起任務流程的操作人員的名稱或識別碼。可選；可為空。。</param>
        /// <returns>A表示非同步操作的任務。任務結果包含一個 ActionResult，其中包含：
        /// 如果成功，則傳回TaskFlowName；否則，如果情境不是有效的 JSON，則傳回 BadRequest 結果。</returns>
        public class CreateTaskFlowRequest0
        {
            public string ObjectName { get; set; } = "";
            public string StartNode { get; set; } = "";
            public string Base64 { get; set; } = "";
            public string Context { get; set; } = "{}";  // JSON 字串
            public string Operator { get; set; } = "";
        }

        public class CreateTaskFlowRequest: CreateTaskFlowRequest0
        {
            public string ObjectName { get; set; } = "";
            public string StartNode { get; set; } = "";
            public string Base64 { get; set; } = "";
            public string Context { get; set; } = "{}";  // JSON 字串
            public string Operator { get; set; } = "";

            public string jsonStringBody { get; set; } = "";
            public string baseURL { get; set; } = "";
            public string apiURL { get; set; } = ""; // like "/api/flow/execute" or "/api/flow/notify", etc.
            public string accessToken { get; set; } = "";
        }

      
        /// <summary>
        /// 建立以任意 JsonElement 為情境 的新 TaskFlow，適用於非固定型別的票據情境。
        /// </summary>
        /// <param name="req"></param>
        /// <returns></returns>
        [HttpPost("/api/taskflow/start")]
        public async Task<ActionResult<string>> CreateNewTaskFlowContextString(
            [FromBody] CreateTaskFlowRequest req, CancellationToken ct = default)
        {
            JsonElement contextElement;
            try
            {
                using var doc = JsonDocument.Parse(req.Context);
                contextElement = doc.RootElement.Clone();
                return await CreateNewTaskFlowContext(
                   req.ObjectName, req.StartNode,
                   req.Base64, contextElement, req.Operator, ct);
            }
            catch (System.Text.Json.JsonException e)
            {
                return BadRequest("Context 不是有效的 JSON 格式");
            }

        }

        /// <summary>
        /// 建立一個新的任務流程情境並傳回其序列化的字串表示形式。
        /// </summary>
        /// <param name="ObjectName">若要為其建立任務流程的物件的名稱。</param>
        /// <param name="StartNode">任務流程起始節點的識別碼。.</param>
        /// <param name="Base64">包含任務流程所需附加資料的 Base64 編碼字串。不能為空或為 null。.</param>
        /// <param name="Context">一個 JSON 格式的字串，"{\"key\":\"value\"}"，表示任務流程的初始情境。必須是有效的 JSON 物件。</param>
        /// <param name="Operator">發起任務流程的操作人員的名稱或識別碼。可選；可為空。。</param>
        /// <returns>A表示非同步操作的任務。任務結果包含一個 ActionResult，其中包含：
        /// 如果成功，則傳回TaskFlowName；否則，如果上下文不是有效的 JSON，則傳回 BadRequest 結果。</returns>
        [HttpPost]
        public async Task<ActionResult<string>> CreateNewTaskFlowContextString00(
        [FromQuery] string ObjectName, [FromQuery] string StartNode,
        [FromQuery] string Base64, [FromBody][FromQuery] string Context, [FromQuery] string Operator = "", CancellationToken ct = default)
        {
            JsonElement contextElement;
            try
            {
                using var doc = JsonDocument.Parse(Context ?? "{}");
                contextElement = doc.RootElement.Clone();
                return await CreateNewTaskFlowContext(
                    ObjectName, StartNode,
                    Base64, contextElement, Operator, ct);
            }
            catch (System.Text.Json.JsonException)
            {
                return BadRequest("Context 不是有效的 JSON 格式");
            }
        }
        /// <summary>
        /// 建立以匯票送票（UserSignedPayload1_1）為情境的新 TaskFlow，初始化流程節點與 CheckInfoDB。
        /// </summary>
        /// <param name="ObjectName">物件名稱（對應公司代碼）。</param>
        /// <param name="StartNode">流程起始節點代碼。</param>
        /// <param name="Base64">原始票據 Base64 內容。</param>
        /// <param name="userSignedPayload1_1">送票簽章資料（映射為 CheckInfoDB）。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功建立流程回傳 200，否則回傳 400。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<string>> CreateNewTaskFlowSend(
        string ObjectName, string StartNode,
            string Base64, UserSignedPayload1_1 userSignedPayload1_1, string Operator = "", CancellationToken ct = default)
        {
          
            try
            {
                if(string.IsNullOrEmpty(ObjectName))
                {
                    var res =  await _contextFlow.GenericAccountGroups.FirstOrDefaultAsync(e=>e.payingBkCod.TrimStart() == userSignedPayload1_1.payingBkCod
                    && e.drwrAcctNo.TrimStart() == userSignedPayload1_1.drwrAcctNo, ct);
                    ObjectName = res?.Object ?? "";
                }
                if (string.IsNullOrEmpty(ObjectName))
                {
                    return BadRequest();
                }


                string jsonString = System.Text.Json.JsonSerializer.Serialize(userSignedPayload1_1);
                JsonElement jsonElement;
                using (var doc = JsonDocument.Parse(jsonString))
                {
                    jsonElement = doc.RootElement.Clone();
                }
                return await CreateNewTaskFlowContext(
                    ObjectName, StartNode,
                    Base64, jsonElement, Operator, ct);
            }
            catch (Exception e)
            {
                return BadRequest();
            }

        }



        /// <summary>
        /// 建立以背書（EndrserSignedPayload1_2）為情境的新 TaskFlow，初始化流程節點與 CheckInfoDB。
        /// </summary>
        /// <param name="ObjectName">物件名稱。</param>
        /// <param name="StartNode">流程起始節點代碼。</param>
        /// <param name="Base64">原始票據 Base64 內容。</param>
        /// <param name="endrserSignedPayload1_2">背書簽章資料（映射為 CheckInfoDB）。</param>
        /// <param name="Operator">操作人員帳號。</param>
        /// <returns>成功建立流程回傳 200，否則回傳 400。</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<string>> CreateNewTaskFlowEndorse(
            string ObjectName, string StartNode,
            string Base64, EndrserSignedPayload1_2 endrserSignedPayload1_2, string Operator = "", CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrEmpty(ObjectName))
                {
                    var res = await _contextFlow.GenericAccountGroups.FirstOrDefaultAsync(e => e.payingBkCod.TrimStart() == endrserSignedPayload1_2.payingBkCod
                    && e.drwrAcctNo.TrimStart() == endrserSignedPayload1_2.drwrAcctNo, ct);
                    ObjectName = res?.Object ?? "";
                }
                if (string.IsNullOrEmpty(ObjectName))
                {
                    return BadRequest();
                }

                string jsonString = System.Text.Json.JsonSerializer.Serialize(endrserSignedPayload1_2);
                JsonElement jsonElement;
                using (var doc = JsonDocument.Parse(jsonString))
                {
                    jsonElement = doc.RootElement.Clone();
                }
                return await CreateNewTaskFlowContext(
                   ObjectName, StartNode,
                   Base64, jsonElement, Operator, ct);
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }


        #endregion 建立流程

        // ── 私有輔助方法 ──────────────────────────────────────────────────────

        /// <summary>
        /// 檢查 Dispatch 是否存在。
        /// </summary>
        private bool DispatchExists(int id)
        {
            return _context.Dispatches.Any(e => e.Id == id);
        }

        private Dictionary<string, string> ExtractBranchesFromDictionary(string xml)
        {
            var doc = XDocument.Parse(xml);
            var dictionary = new Dictionary<string, string>();
            var rule = doc.Root.Element("rule");
            foreach (var branch in rule.Elements())
            {
                string qualifier = branch.Element("Qualifier")?.Value.Trim() ?? "";
                string target = branch.Element("Target")?.Value.Trim() ?? "";
                dictionary[qualifier] = target;
            }
            foreach (var pair in dictionary)
                Console.WriteLine($"Qualifier: '{pair.Key}', Target: '{pair.Value}'");
            return dictionary;
        }
    }
}
