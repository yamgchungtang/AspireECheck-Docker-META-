using FeelSharp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NIBankECheck.MyHub;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using NuGet.Protocol.Plugins;
using System;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Telerik.Windows.Documents.Spreadsheet.Expressions.Functions;
using Convert = System.Convert;

namespace NIBankECheck.Controllers
{

    public record AddCheckData(string code, int nCount);
    public record ReadCheckRequest(string drwrAcctNo, string payingBkCod);
    /// <summary>EnsureCheckAccountInfoDB 的請求：drwrAcctNo（帳號）為必填；payingBkCod（9 碼：2 碼交換區碼+
    /// 3 碼銀行代碼+4 碼分行代碼）與 payeeBkCod（7 碼：3 碼銀行代碼+4 碼分行代碼）至少須提供一項 - 依
    /// CheckAccountInfoDBs 的資料不變式：payingBkCod 為 null/空值代表該筆不可作為付款(發票人)帳戶使用，
    /// payeeBkCod 為 null/空值代表該筆不可作為提示(執票人)帳戶使用，兩者都有值時則須符合
    /// payeeBkCod = payingBkCod 末 7 碼（兩者皆提供但不一致會回傳 400）。drwr（發票人戶名）與 drwrPlace
    /// （發票人登記地碼，5 碼縣市代碼）僅在該帳號尚不存在、需要新建立時才為必填 - 若帳號已存在則會被忽略。
    /// </summary>
    public record EnsureCheckAccountInfoRequest(string? payingBkCod, string drwrAcctNo, string? drwr = null, string? drwrPlace = null, string? payeeBkCod = null);
    /// <summary>EnsureCheckAccountInfoDB 的回應：Account 為既有或新建立的資料，Created 表示本次呼叫是否為新建立。</summary>
    public record EnsureCheckAccountInfoResult(CheckAccountInfoDB Account, bool Created);
    /// <summary>
    /// 支票戶的基本資料 CRUD（CheckAccountInfoDB）
    /// </summary>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class CheckAccountInfoDBsController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly INIDictionaryService _dictionary;
        private readonly IYTBConfig _config/*_ytbConfig*/;
        private readonly NIBankECheck.Services.IUserConnectionRegistry _userConnectionRegistry;
        private readonly IFidoRequestReplyService _replyService;
        private readonly HttpClient _bankApiClient;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CheckAccountInfoDBsController> _logger;

        public CheckAccountInfoDBsController(UserManager<Custom_IdentityUser> userManager, 
            Identity_DbContext context,
            IYTBConfig config,
            NIBankECheck.Services.IUserConnectionRegistry userConnectionRegistry,
            INIDictionaryService dictionary,
            IHttpClientFactory httpClientFactory,
            IFidoRequestReplyService replyService,
            ILogger<CheckAccountInfoDBsController> logger)
        {
            _context = context;
            _userManager = userManager;
            _config = config;
            _httpClientFactory = httpClientFactory;
            _bankApiClient = httpClientFactory.CreateClient("BankApiClient");
            _userConnectionRegistry = userConnectionRegistry;
            _dictionary = dictionary;
            _replyService = replyService;
            _logger = logger;
        }


        #region call plugin
        private async Task<NIGateV3._1.OutputModels.Result_Model> Plugin_SignalR<T_class>(string externalSignalRClientName, T_class request, CancellationToken ct = default)
            where T_class : class
        {
            Result_Model result = new();

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                //var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                var targetUsername = externalSignalRClientName; // 你實際的接收者欄位
                var connections = _userConnectionRegistry.GetConnections(targetUsername);

                if (connections.Count == 0)
                {
                    result.errorCode = "001";
                    result.message = $"User '{targetUsername}' is offline.";
                    return result;
                }

                var targetConnectionId = connections.FirstOrDefault(); // 或選最後一個/全部廣播

                var reply = await _replyService.SendAndWaitReplyAsync(
                requesterConnectionId: "server",
                targetConnectionId: targetConnectionId,
                msg: request,
                timeoutMs: 15000,
                ct: ct);

                // 若 client 回的是「被再包一層字串」的 JSON，可先解一層
                if (!string.IsNullOrWhiteSpace(reply) && reply.StartsWith("\"{"))
                {
                    reply = JsonConvert.DeserializeObject<string>(reply) ?? reply;
                }
                result.message = reply;
                return result;

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Plugin_SignalR calling client {ClientName}", externalSignalRClientName);
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        private async Task<NIGateV3._1.OutputModels.Result_Model> Plugin_HTTP<T_class>(string urlString, T_class request,
            System.Text.Json.JsonSerializerOptions options, CancellationToken ct = default) // 退回
            where T_class : class
        {
            Result_Model result = new();

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                //var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                var response = await _bankApiClient.PostAsJsonAsync<T_class>(urlString, request, options, ct);
                //CancellationToken ct = default;
                var raw = await response.Content.ReadAsStringAsync(ct);
                result.message = raw;
                return result;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Plugin_HTTP calling {Url}", urlString);
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        private async Task<NIGateV3._1.OutputModels.Result_Model> Plugin_HTTPEx<T_class>(int port, string urlString, T_class request,
           System.Text.Json.JsonSerializerOptions options, CancellationToken ct = default) // 退回
           where T_class : class
        {
            Result_Model result = new();

            try
            {
                // 保留 _bankApiClient.BaseAddress 的 host，只換 port
                var baseUri = _bankApiClient.BaseAddress!;
                var builder = new UriBuilder(baseUri)
                {
                    Port = port,
                    Path = urlString.TrimStart('/')
                };
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                //var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                var response = await _bankApiClient.PostAsJsonAsync<T_class>(builder.Uri.ToString(), request, options, ct);
                //CancellationToken ct = default;
                var raw = await response.Content.ReadAsStringAsync(ct);
                result.message = raw;
                return result;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Plugin_HTTPEx calling {Url} on port {Port}", urlString, port);
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        #region call plug in 
        // check if the payee is ok  call plug in
        private async Task<NIGateV3._1.OutputModels.Result_Model> callPlugin<T_class>(string urlString, T_class request, CancellationToken ct = default)
            where T_class : class
        {
            NIGateV3._1.OutputModels.Result_Model result = new();
            string st = _config["ExternalPlugInMode_CheckAccountInfoDBsController"];
            switch (st)
            {
                case "Simulated":
                    // 依你的模擬邏輯回傳
                    result = new NIGateV3._1.OutputModels.Result_Model();
                    break;

                case "SignalR":
                    // 確認此方法回傳型別可指派給 result
                    //result = await EnqueryPayee01_SignalR(request);
                    result = await Plugin_SignalR<T_class>(urlString, request, ct);
                    break;

                default:
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                        var options = new JsonSerializerOptions
                        {
                            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                        };

                        result = await Plugin_HTTP<T_class>(
                            urlString,
                            request,
                            options,
                            linkedCts.Token);

                        break;
                    }
            }
            _trace.Add("FireEvent", $"ErrorCode: {result.errorCode} Message: {result.message}");
            return result;
        }
        private async Task<NIGateV3._1.OutputModels.Result_Model> callPluginEx<T_class>(int port, string urlString, T_class request, CancellationToken ct = default)
           where T_class : class
                {
                    NIGateV3._1.OutputModels.Result_Model result = new();
                    string st = _config["ExternalPlugInMode_CheckAccountInfoDBsController"];
                    switch (st)
                    {
                        case "Simulated":
                            // 依你的模擬邏輯回傳
                            result = new NIGateV3._1.OutputModels.Result_Model();
                            break;

                        case "SignalR":
                            // 確認此方法回傳型別可指派給 result
                            //result = await EnqueryPayee01_SignalR(request);
                            result = await Plugin_SignalR<T_class>(urlString, request, ct);
                            break;

                        default:
                            {
                                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                                var options = new JsonSerializerOptions
                                {
                                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                                };

                                result = await Plugin_HTTPEx<T_class>(port,
                                    urlString,
                                    request,
                                    options,
                                    linkedCts.Token);

                                break;
                            }
                    }
                    _trace.Add("FireEvent", $"ErrorCode: {result.errorCode} Message: {result.message}");
                    return result;
        }
        #endregion call plug in 


        #endregion call plugin



        /// <summary>
        /// 讀取所有支票帳號資訊。
        /// </summary>
        /// <returns>支票帳號資訊清單。</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CheckAccountInfoDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<CheckAccountInfoDB>>> GetCheckAccountInfoDBs(CancellationToken ct = default)
        {
            try
            {
                var list = await _context.CheckAccountInfoDBs.AsNoTracking().ToListAsync(ct);
                return Ok(list);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CheckAccountInfoDBs list");
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 藉由資料庫 Id 讀取帳號資料。
        /// </summary>
        /// <param name="id">資料庫 Id。</param>
        /// <returns>對應的 CheckAccountInfoDB 或 404。</returns>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(CheckAccountInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CheckAccountInfoDB>> GetCheckAccountInfoDB(long id, CancellationToken ct = default)
        {
            try
            {
                var entity = await _context.CheckAccountInfoDBs.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
                if (entity == null) return NotFound();
                return Ok(entity);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CheckAccountInfoDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 藉由帳號 (drwrAcctNo) 讀取帳號資料。
        /// </summary>
        /// <param name="drwrAcctNo">發票人帳號 (drwrAcctNo)。</param>
        /// <param name="payingBkCod">銀行代碼 (payingBkCod)。</param>
        /// <returns>對應的 CheckAccountInfoDB 或 404。</returns>
        [HttpGet("{drwrAcctNo}/{payingBkCod}")]
        [ProducesResponseType(typeof(CheckAccountInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CheckAccountInfoDB>> GetCheckAccountInfoByAccountCode(string drwrAcctNo, string payingBkCod, CancellationToken ct = default)
        {
            try
            {
                string st = _config["ExternalPlugInMode_CheckAccountInfoDBsController"];
                switch (st)
                {
                    case "Simulated":
                        if (string.IsNullOrWhiteSpace(drwrAcctNo)) return BadRequest("Account code required.");
                        var entity = await _context.CheckAccountInfoDBs.AsNoTracking().FirstOrDefaultAsync(e => e.drwrAcctNo == drwrAcctNo
                        && string.IsNullOrEmpty(e.payingBkCod) ? true : e.payingBkCod == payingBkCod, ct);
                        if (entity == null) return NotFound();
                        return Ok(entity);
                    default:
                        var pluginResult = await callPluginEx<ReadCheckRequest>(
                         8081,
                         "api/PlugIn/GetCheckAccountInfo",
                         new ReadCheckRequest(drwrAcctNo, payingBkCod), ct);
                        return Ok(pluginResult.message);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CheckAccountInfo for account {AcctNo}", drwrAcctNo);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 取得指定帳號代碼的下一個可用支票號碼（不保留）。
        /// </summary>
        /// <param name="drwrAcctNo">發票人帳號 (drwrAcctNo)。</param>
        /// <param name="payingBkCod">銀行代碼 (payingBkCod)。</param>
        /// <returns>下一個可用支票號碼字串或適當的錯誤回應。</returns>
        [HttpGet("{drwrAcctNo}/{payingBkCod}")]
        [ProducesResponseType(typeof(CheckAccountInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<string>> ReadNext(string drwrAcctNo, string payingBkCod, CancellationToken ct = default)
        {
            try
            {
                string st = _config["ExternalPlugInMode_CheckAccountInfoDBsController"];
                switch (st)
                {
                    case "Simulated":
                        if (string.IsNullOrWhiteSpace(drwrAcctNo)) return BadRequest("Account code required.");
                        var entity = await _context.CheckAccountInfoDBs.AsNoTracking().FirstOrDefaultAsync(e => e.drwrAcctNo == drwrAcctNo
                        && string.IsNullOrEmpty(e.payingBkCod) ? true : e.payingBkCod == payingBkCod, ct);
                        if (entity == null) return NotFound();
                        return Ok(entity.checkNoNow ?? "1");
                    default:
                        var pluginResult = await callPluginEx<ReadCheckRequest>(
                          8081,
                          "api/PlugIn/ReadNextCheckNo",
                          new ReadCheckRequest(drwrAcctNo, payingBkCod), ct);
                        return Ok(pluginResult.message);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading next check number for account {AcctNo}", drwrAcctNo);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 取得指定帳號代碼的下一個可用支票號碼並保留（reserve）該號碼。
        /// </summary>
        /// <remarks>
        /// - 帳戶不存在 -> 404 Not Found。
        /// - 無可用支票 -> 400 Bad Request。
        /// - 成功時回傳完整支票號碼（前綴 + 號碼），並更新下一個號碼與剩餘數量。
        /// </remarks>
        /// <param name="drwrAcctNo">用於識別帳戶的帳戶代碼（drwrAcctNo）。</param>
        /// <param name="payingBkCod">用於識別帳戶的銀行代碼（payingBkCod）。</param>
        /// <returns>完整支票號碼字串（前綴 + 號碼）或適當的錯誤回應。</returns>
        [HttpGet("{drwrAcctNo}/{payingBkCod}")] // BUGFIX: was "{code}", which does not match either action parameter name
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<string?>> PullOneByAccountCode(string drwrAcctNo, string payingBkCod, CancellationToken ct = default)
        {
            string st = _config["ExternalPlugInMode_CheckAccountInfoDBsController"]; // BUGFIX: was reading a different, unrelated config key ("ExternalPlugInMode")
            switch (st)
            {
                case "Simulated":

                    {
                        if (string.IsNullOrWhiteSpace(drwrAcctNo)) return BadRequest("Account code is required.");

                        // 以 transaction 保護讀/寫操作（視 DB provider 支援）
                        //await using var transaction = await _context.Database.BeginTransactionAsync();
                        try
                        {
                            // 不使用 AsNoTracking 以便更新
                            var acct = await _context.CheckAccountInfoDBs.FirstOrDefaultAsync(e => e.drwrAcctNo == drwrAcctNo 
                            && string.IsNullOrEmpty(e.payingBkCod)?true: e.payingBkCod == payingBkCod, ct);
                            if (acct == null) return NotFound();

                            if (acct.availCheckCount <= 0) return BadRequest("No Available Check Number");

                            // 組成完整支票號碼
                            var prefix = acct.checkNoPrefix ?? string.Empty;
                            var nowStr = acct.checkNoNow ?? "1";
                            if (string.IsNullOrEmpty(nowStr))
                                return BadRequest("Current check number is not set.");

                            if (!int.TryParse(nowStr, out var currentNum))
                                return BadRequest("Invalid current check number format.");

                            var fullCheckNo = prefix + nowStr;

                            // 計算並更新下一號（保留格式長度）
                            var nextNum = currentNum + 1;
                            acct.checkNoNow = nextNum.ToString().PadLeft(nowStr.Length, '0');

                            // 更新可用數量（避免負數）
                            acct.availCheckCount = Math.Max(0, acct.availCheckCount - 1);

                            _context.Entry(acct).State = EntityState.Modified;
                            await _context.SaveChangesAsync(ct);

                            //await transaction.CommitAsync();
                            //return fullCheckNo;
                            return Ok(fullCheckNo);
                        }
                        catch (DbUpdateConcurrencyException ex)
                        {
                            // 若有並發衝突，回傳簡短提示（不曝光內部例外）
                            return Conflict("Concurrency error while reserving check number. Please retry.");
                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error reserving check number for account {AcctNo}", drwrAcctNo);
                            return BadRequest("System error while reserving check number.");
                        }
                    }
                    break;
                default:
                    {
                        var pluginResult = await callPluginEx<ReadCheckRequest>(
                          8081,
                          "api/PlugIn/PullOneCheck",
                          new ReadCheckRequest(drwrAcctNo, payingBkCod), ct);
                        if (pluginResult.errorCode != "0")
                        {
                            return BadRequest(pluginResult.message);
                        }
                        return Ok(pluginResult.message);
                    }
            }
        }

        /// <summary>
        /// 將指定數量的支票新增到給定帳戶的可用支票總數中，待批准。
        /// </summary>
        /// <remarks>The method serializes the input data and stores it as a pending entry. The result is
        /// encoded in Base64 format. If the operation fails, an empty string is returned. The method also updates trace
        /// information based on the current user context.</remarks>
        /// <param name="userData">The user data to be added as a pending entry. Must contain the necessary information for the pending
        /// operation.</param>
        /// <returns>A Base64-encoded JSON string representing the result of the pending operation if successful; otherwise, an
        /// empty string.</returns>
        [HttpPost]
        [Trace]
        public async Task<string> AddMoreByAccountCodePending([FromBody] AddCheckData userData)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }
            string strResult = "";

            try
            {
                Pending_Result_Model result = new();
                result.errorCode = "0";
                result.Action = /*listAction[nMode]*/"AddMoreByAccountCodePending"; //"AddUserPending";
                result.json = JsonConvert.SerializeObject(userData);


                strResult = JsonConvert.SerializeObject(result);
                // convert strResult to radix64
                var bytes = Encoding.UTF8.GetBytes(strResult);
                var encodedString = Convert.ToBase64String(bytes);
                // convert strResult to radix64 end
                strResult = encodedString;

                List<string> ll = new List<string>() { strResult };
                var rr = await _dictionary.SADD(/*_context,*/ "Pending" + /*listAction[nMode]*/"AddMoreByAccountCodePending", ll);

                Add("Action", /*listAction[nMode]*/"AddMoreByAccountCodePending");
                if (rr.errorCode == "0")
                {
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return strResult;
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "error";
                    result.Action = /*listAction[nMode]*/"AddMoreByAccountCodePending";  // "AddUserPending";
                    result.json = "";
                    strResult = JsonConvert.SerializeObject(result);
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return "";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating AddMoreByAccountCodePending entry");
                return "";
            }
        }

        /// <summary>
        /// 批准待處理的「將指定數量的支票新增到給定帳戶的可用支票總數中，待批准。」請求。
        /// </summary>
        /// <remarks>This method checks if the specified pending item exists in the approval list before
        /// processing. The pending result data is expected to be encoded in Base64 and contain valid JSON. The method
        /// requires the user to be authenticated and uses the current user's information for tracing purposes.</remarks>
        /// <param name="strPendingResult">A Base64-encoded string representing the pending result data to be approved. The string must be a valid
        /// encoding of a JSON object containing the necessary approval information.</param>
        /// <returns>An IActionResult indicating the outcome of the approval operation. Returns a bad request result if the
        /// pending item is not found in the approval list; otherwise, returns the result of the approval process.</returns>
        [HttpPost]
        [Trace]
        public async Task<IActionResult> ApproveAddMoreByAccountCodePending([FromBody] string strPendingResult, CancellationToken ct = default)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            // BUGFIX: this called SISMEMBER twice with identical arguments; reuse the first result.
            bool bret = _dictionary.SISMEMBER("Pending" + "AddMoreByAccountCodePending", strPendingResult);
            if (!bret)
                return BadRequest("不在待核可列表中");

            try
            {
                // convert radix64 to normal
                var bytes = Convert.FromBase64String(strPendingResult);
                var decodedString = Encoding.UTF8.GetString(bytes);
                // convert radix64 to normal end

                Pending_Result_Model? pendModel = JsonConvert.DeserializeObject<Pending_Result_Model>(decodedString);
                if (pendModel == null || string.IsNullOrEmpty(pendModel.json))
                    return BadRequest("待核可內容格式錯誤。");

                var userData = JsonConvert.DeserializeObject<AddCheckData>(pendModel.json);
                if (userData == null)
                    return BadRequest("待核可內容格式錯誤。");

                // BUGFIX: ct was declared but not threaded into this call.
                var rr = await AddMoreByAccountCode(userData.code, userData.nCount, ct);
                //InputUserDt inputuser = JsonConvert.DeserializeObject<InputUserDt>(pendModel.json);
                _dictionary.SREM(/*_context,*/ "Pending" + "AddMoreByAccountCodePending", strPendingResult);
                return rr;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving AddMoreByAccountCodePending item");
                return BadRequest("核可待處理項目時發生錯誤，請確認內容格式是否正確。");
            }
        }
        /// <summary>
        /// 廢棄'將指定數量的支票新增到給定帳戶的可用支票總數中。
        /// </summary>
        /// <remarks>此方法旨在通過 HTTP POST 調用。操作會被追蹤，並與當前已驗證的用戶相關聯（如果可用）。</remarks>
        /// <param name="strPendingResult">包含要放棄的待處理結果數據的字符串。不能為 null。</param>
        /// <returns>一個 Result_Model 對象，指示放棄操作的結果，包括任何錯誤代碼或訊息。</returns>
        /// messages.</returns>
        [HttpPost]
        [Trace]
        public async Task<Result_Model> DiscardAddMoreByAccountCodePending([FromBody] string strPendingResult)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            try
            {
                Result_Model result = _dictionary.SREM(/*_context,*/ "Pending" + "AddMoreByAccountCodePending", strPendingResult);
                Add("Action", "AddMoreByAccountCodePending");
                SaveTrace(int.Parse(result.errorCode), result.message);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error discarding AddMoreByAccountCodePending item");
                return new Result_Model { errorCode = "1", message = "放棄待核可項目時發生錯誤。" };
            }
        }

        /// <summary>
        /// 檢索指定日期範圍待批准清單。
        /// </summary>
        /// <param name="dtRange">The date and time range used to filter the pending account codes.</param>
        /// <returns>A StringList_Result_Model containing the list of pending account codes and related result information.</returns>
        [HttpPost]
        [Trace]
        public async Task<StringList_Result_Model> GetAddMoreByAccountCodePending(DateTimeRange? dtRange)
        {
            string? currentUerName = User?.Identity.Name;
            if (currentUerName != null)
            {
                var user1 = await _userManager.FindByNameAsync(currentUerName);
                if (user1 != null)
                {
                    _trace.Index1 = user1.Uname;
                    _trace.Index2 = user1.Companycode;
                }
            }

            StringList_Result_Model result = new();
            try
            {
                var list = _dictionary.SMEMBERS("Pending" + "AddMoreByAccountCodePending");

                if (dtRange != null)
                { 
                    List<string> filteredList = new List<string>();
                    foreach (var item in list)
                    {
                        // convert radix64 to normal
                        var bytes = Convert.FromBase64String(item);
                        var decodedString = Encoding.UTF8.GetString(bytes);
                        // convert radix64 to normal end
                        try
                        {
                            Pending_Result_Model pendModel = JsonConvert.DeserializeObject<Pending_Result_Model>(decodedString);
                            if (pendModel != null)
                            {
                                if ((dtRange.Begin == null ? true : pendModel.CreateTime >= dtRange.Begin) && (dtRange.End == null ? true : pendModel.CreateTime <= dtRange.End))
                                {
                                    filteredList.Add(item);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // 如果解碼或反序列化失敗，則跳過該項目
                            continue;
                        }
                    }
                    result.strList = filteredList;
                    Add("Action", "AddMoreByAccountCodePending");
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
                else
                {
                    result.strList = list;
                    Add("Action", "AddMoreByAccountCodePending");
                    SaveTrace(int.Parse(result.errorCode), result.message);
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting AddMoreByAccountCodePending list");
                result.errorCode = "1";
                result.message = "查詢待核可清單時發生錯誤。";
                return result;
            }
        }

        /// <summary>
        /// 將指定數量的支票新增到給定帳戶的可用支票總數中。
        /// </summary>
        /// <remarks>
        /// - 帳戶不存在 -> 404 Not Found。
        /// - nCount 必須為正整數 -> 400 Bad Request。
        /// </remarks>
        /// <param name="code">帳戶代碼（drwrAcctNo）。</param>
        /// <param name="nCount">要新增的支票數量（正整數）。</param>
        /// <returns>操作成功回傳 true，或對應錯誤回應。</returns>
        [HttpPost("{code}/{nCount:int}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AddMoreByAccountCode(string code, int nCount, CancellationToken ct = default)
        {
            // 參數驗證
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Account code is required.");

            if (nCount <= 0)
                return BadRequest("nCount must be greater than zero.");

            // 使用重試策略處理瞬態錯誤
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // 查詢帳戶
                    var acct = await _context.CheckAccountInfoDBs
                        .FirstOrDefaultAsync(e => e.drwrAcctNo == code, ct);

                    if (acct == null)
                        return NotFound($"Account with code '{code}' not found.");

                    // 安全地增加計數（防止溢出）
                    var newCount = acct.availCheckCount + nCount;
                    if (newCount < 0) // 溢出檢查
                        return BadRequest("Resulting count overflowed.");

                    acct.availCheckCount = newCount;
                    acct.AlterDateTime = DateTimeOffset.Now;

                    // 更新並提交
                    _context.Entry(acct).State = EntityState.Modified;
                    await _context.SaveChangesAsync(ct);
                    await transaction.CommitAsync();

                    return Ok(new { success = true, newCount = acct.availCheckCount });
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    // 並發衝突
                    return Conflict("The data was modified by another user. Please try again.");
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error adding {Count} checks to account {Code}", nCount, code);

                    return StatusCode(StatusCodes.Status500InternalServerError,
                        "An error occurred while processing your request.");
                }
            });
        }



        //    await using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        var acct = await _context.CheckAccountInfoDBs.FirstOrDefaultAsync(e => e.drwrAcctNo == code, ct);
        //        if (acct == null) return NotFound();

        //        // 增加可用數量
        //        acct.availCheckCount = checked(acct.availCheckCount + nCount);

        //        _context.Entry(acct).State = EntityState.Modified;
        //        await _context.SaveChangesAsync(ct);

        //        await transaction.CommitAsync();

        //        return Ok(true);
        //    }
        //    catch (OverflowException ex)
        //    {
        //        return BadRequest("Resulting availCheckCount overflowed.");
        //    }
        //    catch (DbUpdateConcurrencyException ex)
        //    {
        //        return Conflict("Concurrency error while updating available check count. Please retry.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest("System error while updating available check count.");
        //    }
        //}

        /// <summary>
        /// 變更資料（以 id 指定的實體）。
        /// </summary>
        /// <param name="id">實體 Id。</param>
        /// <param name="checkAccountInfoDB">要更新的資料。</param>
        /// <returns>200 OK 或相應錯誤。</returns>
        [HttpPut("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PutCheckAccountInfoDB(long id, CheckAccountInfoDB checkAccountInfoDB, CancellationToken ct = default)
        {
            if (id != checkAccountInfoDB.Id) return BadRequest("Id mismatch.");

            try
            {
                checkAccountInfoDB.AlterDateTime = DateTimeOffset.Now;
                _context.Entry(checkAccountInfoDB).State = EntityState.Modified;

                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CheckAccountInfoDBExists(id)) return NotFound();
                    throw;
                }

                return Ok();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating CheckAccountInfoDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the data.");
            }
        }

        /// <summary>
        /// 新增一筆帳號資料。
        /// </summary>
        /// <param name="checkAccountInfoDB">要新增的資料。</param>
        /// <returns>201 Created 與新資源位置或 400。</returns>
        [HttpPost]
        [ProducesResponseType(typeof(CheckAccountInfoDB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CheckAccountInfoDB>> PostCheckAccountInfoDB(CheckAccountInfoDB checkAccountInfoDB, CancellationToken ct = default)
        {
            if (checkAccountInfoDB == null) return BadRequest("Body required.");

            try
            {
                checkAccountInfoDB.AlterDateTime = DateTimeOffset.Now;
                _context.CheckAccountInfoDBs.Add(checkAccountInfoDB);
                await _context.SaveChangesAsync(ct);

                return CreatedAtAction(nameof(GetCheckAccountInfoDB), new { id = checkAccountInfoDB.Id }, checkAccountInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating CheckAccountInfoDB");
                return BadRequest("Error creating entity.");
            }
        }

        /// <summary>
        /// 刪除指定 Id 的帳號資料。
        /// </summary>
        /// <param name="id">實體 Id。</param>
        /// <returns>200 OK 或 404。</returns>
        [HttpDelete("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteCheckAccountInfoDB(long id, CancellationToken ct = default)
        {
            try
            {
                // BUGFIX: FindAsync(id, ct) resolves to the params object?[] overload with keyValues
                // = { id, ct }, i.e. a two-value composite key lookup that can never match this
                // entity's single long Id key. Must pass the key values as an explicit array.
                var entity = await _context.CheckAccountInfoDBs.FindAsync(new object[] { id }, ct);
                if (entity == null) return NotFound();

                _context.CheckAccountInfoDBs.Remove(entity);
                await _context.SaveChangesAsync(ct);

                return Ok();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting CheckAccountInfoDB {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while deleting the data.");
            }
        }


        /// <summary>
        /// 查詢本地資料庫中符合指定條件的支票帳戶資訊清單。
        /// </summary>
        /// <remarks>如果查詢過程中發生例外，仍會傳回空清單而非錯誤回應。此方法僅查詢本地資料庫，不會存取外部資源。</remarks>
        /// <param name="checkinfo">用於指定查詢條件的支票帳戶資訊查詢參數。各屬性為可選，僅在提供時作為查詢過濾依據。</param>
        /// <returns>傳回包含所有符合查詢條件之支票帳戶資訊的清單。若無符合條件的資料，則傳回空清單。</returns>
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpPost]
        public async Task<ActionResult<List<CheckAccountInfoDB>>> QueryCheckLocal(CheckAccountInfoQuery checkinfo, CancellationToken ct = default)
        {
           
            SignedData6_1ResponseMsg signedData6_1ResponseMsg = new();

            List<CheckAccountInfoDB> listCheckInfoDB = new();
            try
            {
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version
                var query = _context.CheckAccountInfoDBs
                          .AsQueryable();
                // 可選條件：AlterDateTimeBegin（查詢開始日），只有在傳入非空時才比對
                if (checkinfo.AlterDateTimeBegin!=null)
                {
                    query = query.Where(c =>
                    c.AlterDateTime == null ||
                    checkinfo.AlterDateTimeBegin == null ||
                    c.AlterDateTime >= checkinfo.AlterDateTimeBegin);   

                }
                if (checkinfo.AlterDateTimeEnd != null)
                {
                    //query = query.Where(c => c.AlterDateTime == null || c.AlterDateTime <=checkinfo.AlterDateTimeEnd);
                    query = query.Where(c =>
                    c.AlterDateTime == null ||
                    checkinfo.AlterDateTimeEnd == null ||
                    c.AlterDateTime <= checkinfo.AlterDateTimeEnd); // BUGFIX: was comparing against AlterDateTimeBegin

                }

                if (!string.IsNullOrEmpty(checkinfo.checkNoNow))
                    query = query.Where(c => c.checkNoNow == checkinfo.checkNoNow);
                // 其餘可選條件：只在來源欄位非空時才加到查詢中（避免原本錯誤的邏輯）

                if (!string.IsNullOrEmpty(checkinfo.payingPlace))
                    query = query.Where(c => c.payingPlace == checkinfo.payingPlace);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                if (checkinfo.availCheckCount != null)
                    query = query.Where(c => c.availCheckCount == checkinfo.availCheckCount);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo.StartsWith(checkinfo.drwrAcctNo));

                
                if (!string.IsNullOrEmpty(checkinfo.payingBkName))
                    query = query.Where(c => c.payingBkName == checkinfo.payingBkName);

                if (!string.IsNullOrEmpty(checkinfo.checkNoNow))
                    query = query.Where(c => c.checkNoNow == checkinfo.checkNoNow);

                if (!string.IsNullOrEmpty(checkinfo.checkNoPrefix))
                    query = query.Where(c => c.checkNoPrefix.StartsWith(checkinfo.checkNoPrefix));

                if (!string.IsNullOrEmpty(checkinfo.drwr))
                    query = query.Where(c => c.drwr.StartsWith(checkinfo.drwr));

                if (!string.IsNullOrEmpty(checkinfo.drwrPlace))
                    query = query.Where(c => c.drwrPlace == checkinfo.drwrPlace);

                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.payeeBkCod))
                    query = query.Where(c => c.payeeBkCod == checkinfo.payeeBkCod);

                
                // 最後 materialize 查詢（取第一筆或 null）
                /* var checkInfoDBList*/
                listCheckInfoDB = await query.ToListAsync(ct);

                ////++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                return Ok(listCheckInfoDB);
                //return Ok(signedData6_1ResponseMsg);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying CheckAccountInfoDBs locally");
                //signedData6_1ResponseMsg.rCode = "0131";
                //signedData6_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                //return BadRequest(listCheckInfoDB);
                return Ok(listCheckInfoDB);
            }
        }

        /// <summary>
        /// 依條件分頁查詢本地資料庫中符合指定條件的支票帳戶資訊清單，再用 FEEL (Friendly Enough
        /// Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，直接回傳這一頁
        /// 未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="checkinfo"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝CheckAccountInfoDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        [ProducesResponseType(StatusCodes.Status200OK)]
        [HttpPost]
        public async Task<ActionResult<List<CheckAccountInfoDB>>> QueryCheckLocalThenFeel([FromBody] CheckAccountInfoQueryEx checkinfo, [FromQuery] string? strFeel = null, CancellationToken ct = default)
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
                var query = _context.CheckAccountInfoDBs
                          .AsQueryable();

                if (checkinfo.AlterDateTimeBegin != null)
                {
                    query = query.Where(c =>
                    c.AlterDateTime == null ||
                    checkinfo.AlterDateTimeBegin == null ||
                    c.AlterDateTime >= checkinfo.AlterDateTimeBegin);
                }
                if (checkinfo.AlterDateTimeEnd != null)
                {
                    query = query.Where(c =>
                    c.AlterDateTime == null ||
                    checkinfo.AlterDateTimeEnd == null ||
                    c.AlterDateTime <= checkinfo.AlterDateTimeEnd);
                }

                if (!string.IsNullOrEmpty(checkinfo.checkNoNow))
                    query = query.Where(c => c.checkNoNow == checkinfo.checkNoNow);

                if (!string.IsNullOrEmpty(checkinfo.payingPlace))
                    query = query.Where(c => c.payingPlace == checkinfo.payingPlace);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                if (checkinfo.availCheckCount != null)
                    query = query.Where(c => c.availCheckCount == checkinfo.availCheckCount);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo.StartsWith(checkinfo.drwrAcctNo));

                if (!string.IsNullOrEmpty(checkinfo.payingBkName))
                    query = query.Where(c => c.payingBkName == checkinfo.payingBkName);

                if (!string.IsNullOrEmpty(checkinfo.checkNoPrefix))
                    query = query.Where(c => c.checkNoPrefix.StartsWith(checkinfo.checkNoPrefix));

                if (!string.IsNullOrEmpty(checkinfo.drwr))
                    query = query.Where(c => c.drwr.StartsWith(checkinfo.drwr));

                if (!string.IsNullOrEmpty(checkinfo.drwrPlace))
                    query = query.Where(c => c.drwrPlace == checkinfo.drwrPlace);

                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.payeeBkCod))
                    query = query.Where(c => c.payeeBkCod == checkinfo.payeeBkCod);

                List<CheckAccountInfoDB> allRows = await query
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
                var matched = new List<CheckAccountInfoDB>();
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
                _logger.LogError(ex, "Error in QueryCheckLocalThenFeel");
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while querying.");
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

        /// <summary>
        /// 確保指定 drwrAcctNo（帳號）在本地 CheckAccountInfoDBs 中已有對應資料；若尚不存在，則依可用的
        /// 銀行代碼（優先取 payeeBkCod，否則取 payingBkCod 的後 7 碼：3 碼銀行代碼+4 碼分行代碼，對應
        /// BankInfoDB.Code 的格式）查詢 BankInfoDBs，並以查到的銀行資料（名稱/電話/所在地）搭配呼叫端提供的
        /// drwr/drwrPlace 建立一筆新的 CheckAccountInfoDB。僅存取本地資料庫，不呼叫外部 Plugin（與
        /// GetCheckAccountInfoByAccountCode 不同，此方法行為固定、不受
        /// ExternalPlugInMode_CheckAccountInfoDBsController 設定影響）。
        /// </summary>
        /// <remarks>
        /// <para>依 CheckAccountInfoDBs 的資料不變式：payingBkCod 為 null/空值代表該筆不可作為付款(發票人)
        /// 帳戶使用；payeeBkCod 為 null/空值代表該筆不可作為提示(執票人)帳戶使用。因此呼叫端可以只提供
        /// payingBkCod（一般的付款/發票人帳戶登記），只提供 payeeBkCod（僅供提示/執票人用途、不可作為付款
        /// 帳戶的登記，此時新建立的資料 payingBkCod 會是 null），或兩者都提供（此時兩者須彼此一致，即
        /// payeeBkCod 必須等於 payingBkCod 的末 7 碼，否則回傳 400）。</para>
        /// <para>drwr（發票人戶名）與 drwrPlace（發票人登記地碼）是帳號本身的身分資料，無法從 payingBkCod/
        /// payeeBkCod 或 BankInfoDBs 推導 - 兩者皆不得以佔位值填入。僅在帳號確實不存在、需要新建立時才要求
        /// 提供；若帳號已存在，這兩個參數會被忽略。</para>
        /// </remarks>
        /// <param name="request">
        /// drwrAcctNo 為必填；payingBkCod 與 payeeBkCod 至少需提供一項；drwr 與 drwrPlace 僅在該帳號尚不存在時
        /// 才為必填（drwrPlace 須為 5 碼縣市代碼，例如 63000=臺北市）。
        /// </param>
        /// <returns>既有或新建立的 CheckAccountInfoDB（含 Created 旗標），或 400（缺少必要參數、兩個銀行代碼不一致，或找不到對應的 BankInfoDB）。</returns>
        [HttpPost]
        [ProducesResponseType(typeof(EnsureCheckAccountInfoResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<EnsureCheckAccountInfoResult>> EnsureCheckAccountInfoDB(EnsureCheckAccountInfoRequest request, CancellationToken ct = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.drwrAcctNo))
                return BadRequest("drwrAcctNo 為必填。");

            bool hasPayingBkCod = !string.IsNullOrWhiteSpace(request.payingBkCod);
            bool hasPayeeBkCod = !string.IsNullOrWhiteSpace(request.payeeBkCod);
            if (!hasPayingBkCod && !hasPayeeBkCod)
                return BadRequest("payingBkCod 與 payeeBkCod 至少需提供一項。");

            // CheckAccountInfoDBs.payingBkCod 只存 7 碼（3 碼銀行代碼+4 碼分行代碼，對應 BankInfoDB.Code 的格式），
            // 取輸入值最右 7 碼 - 輸入值本身可能是較長的 2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼（9 碼）格式。
            string? payingBankCode = hasPayingBkCod
                ? (request.payingBkCod!.Length >= 7 ? request.payingBkCod!.Substring(request.payingBkCod!.Length - 7) : request.payingBkCod)
                : null;

            string? payeeBankCode = hasPayeeBkCod ? request.payeeBkCod!.Trim() : null;
            if (hasPayeeBkCod && (payeeBankCode!.Length != 7 || !payeeBankCode.All(char.IsDigit)))
                return BadRequest("payeeBkCod 須為 7 碼數字銀行代碼。");

            if (hasPayingBkCod && hasPayeeBkCod && payingBankCode != payeeBankCode)
                return BadRequest($"payingBkCod 的末 7 碼（{payingBankCode}）與 payeeBkCod（{payeeBankCode}）不一致。");

            // 兩者只需有一個即可推得另一個（依資料不變式 payeeBkCod = payingBkCod 末 7 碼）；查詢 BankInfoDBs 與
            // 新建立時一律使用這個正規化後的 7 碼銀行代碼。
            string bankCode = payeeBankCode ?? payingBankCode!;

            // 存在與否的判斷：提供了 payingBkCod 時（原有的一般情境），沿用原本只比對 payingBkCod+drwrAcctNo
            // 的行為 - 不可比對 payeeBkCod 是否相等，因為既有資料的 payeeBkCod 一律是非 null 欄位
            // （預設值 "9990001" 或已依不變式填入的值），若在這裡要求 e.payeeBkCod == payeeBankCode 且
            // payeeBankCode 在未提供時為 null，將永遠比對不到任何既有資料（EF 轉譯為 SQL 的
            // payeeBkCod IS NULL），導致每次呼叫都誤判為「尚不存在」而重複嘗試新建立。僅在未提供
            // payingBkCod（僅供提示用途的新情境）時，才以 payingBkCod IS NULL 搭配 payeeBkCod 比對。
            var existing = hasPayingBkCod
                ? await _context.CheckAccountInfoDBs
                    .FirstOrDefaultAsync(e => e.payingBkCod == payingBankCode && e.drwrAcctNo == request.drwrAcctNo, ct)
                : await _context.CheckAccountInfoDBs
                    .FirstOrDefaultAsync(e => e.payingBkCod == null && e.payeeBkCod == payeeBankCode && e.drwrAcctNo == request.drwrAcctNo, ct);
            if (existing != null)
                return Ok(new EnsureCheckAccountInfoResult(existing, false));

            // 帳號不存在，即將新建立 - drwr/drwrPlace 是帳號本身的身分資料，這裡才真正需要，且不可用佔位值代替。
            if (string.IsNullOrWhiteSpace(request.drwr) || string.IsNullOrWhiteSpace(request.drwrPlace))
                return BadRequest("找不到對應的 CheckAccountInfoDB，且建立新資料需要 drwr（發票人戶名）與 drwrPlace（發票人登記地碼）。");

            if (request.drwrPlace.Length != 5 || !request.drwrPlace.All(char.IsDigit))
                return BadRequest("drwrPlace（發票人登記地碼）須為 5 碼數字縣市代碼，例如 63000=臺北市。");

            var bank = await _context.BankInfoDBs.AsNoTracking().FirstOrDefaultAsync(b => b.Code == bankCode, ct);
            if (bank == null)
                return BadRequest($"找不到銀行代碼 {bankCode} 對應的 BankInfoDBs 資料，請先建立銀行資料。");

            var newEntity = new CheckAccountInfoDB
            {
                payingBkCod = payingBankCode,
                payeeBkCod = payeeBankCode ?? bankCode,
                drwrAcctNo = request.drwrAcctNo,
                payingPlace = string.IsNullOrWhiteSpace(bank.bankPlace) ? "63000" : bank.bankPlace,
                payingBkName = bank.Name,
                payingBkTel = string.IsNullOrWhiteSpace(bank.bankTel) ? "00-00000000" : bank.bankTel,
                drwr = request.drwr,
                drwrPlace = request.drwrPlace,
                AlterDateTime = DateTimeOffset.Now,
            };

            try
            {
                _context.CheckAccountInfoDBs.Add(newEntity);
                await _context.SaveChangesAsync(ct);
                return Ok(new EnsureCheckAccountInfoResult(newEntity, true));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating CheckAccountInfoDB for account {AcctNo}", request.drwrAcctNo);
                return BadRequest("建立帳號資料失敗，請稍後再試或聯絡相關單位。");
            }
        }

        private bool CheckAccountInfoDBExists(long id)
        {
            return _context.CheckAccountInfoDBs.Any(e => e.Id == id);
        }
    }
}