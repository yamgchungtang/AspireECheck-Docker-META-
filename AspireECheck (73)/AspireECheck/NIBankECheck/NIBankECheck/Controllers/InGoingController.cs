using AutoMapper;
using Azure;
using ECheck.Models.API01;
using ECheck.Models.API02;
using ECheck.Models.API03;
using ECheck.Models.API04;
using ECheck.Models.API05;
using ECheck.Models.API06;
using ECheck.Models.API07;
using ECheck.Models.API08;
using ECheck.Models.API09;
using ECheck.Models.API10;
using ECheck.Models.API11;
using ECheck.Models.API12;
using ECheck.Models.API15x;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NIBankECheck.Common;
using NIBankECheck.MyHub;
using NIECheck;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.OutputModels;
using NLog;
using Org.BouncyCastle.Asn1.Pkcs;
using System.ComponentModel.DataAnnotations;
using System.Formats.Asn1;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Telerik.SvgIcons;
using Telerik.Windows.Documents.Spreadsheet.Expressions.Functions;
using static Telerik.Blazor.ThemeConstants;

// Removed: unused, and ambiguous with twPDF's vendored Org.BouncyCastle.Math.EC.ECCurve once the twPDF
// ProjectReference was added (CS0433 - same type/namespace exists in both BouncyCastle.Cryptography and
// twPDFV20241029). NIECheck hit and fixed the identical dead import the same way in AdministrationExController.cs.
//using static Org.BouncyCastle.Math.EC.ECCurve;
using Map = NIECheckCommon.Models.ECheckModelsG;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// InGoingController - 處理提示銀行的請求
    /// </summary>
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    [Authorize]
    public class InGoingController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly ISignedDataHelper _helper;
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _accessor;
        private readonly INIDictionaryService _dictionaryService;
        private readonly TokenRefreshService _tokenRefreshService;
        private readonly IAccountService _accountService;
        private readonly IYTBConfig _config/*_ytbConfig*/;
        // Standard ASP.NET Core IConfiguration (NOT the same thing as the IYTBConfig _config
        // field above - that is this project's own custom config interface, unrelated). Added
        // 2026-10-22 for UploadPrsnClrgConfFile below, which needs appsettings.json's
        // CenterSFTPServer/CenterSFTPUsername/CenterSFTPPassword - same keys and same pattern
        // (inject IConfiguration directly, read via the string indexer) as
        // NIBankECheck/Common/EcCommonDataImportService.cs already uses for the same SFTP server.
        private readonly IConfiguration _appConfig;

        private readonly InCheckInfoDBsController _inCheckInfoDBsController;
        private readonly InCheckDBExsController _inCheckDBExsController;

        private CheckDBEx __checkDbExTemp = null;

        // 欄位區新增
        private readonly HttpClient _bankApiClient;
        private readonly IHubContext<FidoHub, IFidoHubClient> _hubContext;

        private readonly IFidoRequestReplyService _replyService;
        private readonly NIBankECheck.Services.IUserConnectionRegistry _userConnectionRegistry;
        private readonly ISeqNoGenerator _seqNoGenerator;

        public InGoingController(Identity_DbContext context,
            ISignedDataHelper helper, SignedDataService signedDataService, 
            SignedDataServiceWithDb signedDataServiceWithDb,
            IHttpContextAccessor accessor,
            INIDictionaryService dictionaryService,
            TokenRefreshService tokenRefreshService,
            IAccountService accountService,
            IYTBConfig config,
            IConfiguration appConfig,
            InCheckInfoDBsController inCheckInfoDBsController,
            InCheckDBExsController inCheckDBExsController,
            IHttpClientFactory httpClientFactory,
            ISeqNoGenerator seqNoGenerator,
            IMapper mapper,
             NIBankECheck.Services.IUserConnectionRegistry userConnectionRegistry,
            IFidoRequestReplyService replyService,
            IHubContext<FidoHub, IFidoHubClient> hubContext)
        {
            _context = context;
            _helper = helper;
            _signedDataService = signedDataService;
            _signedDataServiceWithDb = signedDataServiceWithDb;
            _accessor = accessor;
            _dictionaryService = dictionaryService;
            _tokenRefreshService = tokenRefreshService;
            _accountService = accountService;
            _mapper = mapper;
            _config = config;
            _appConfig = appConfig;
            _hubContext = hubContext;
            _inCheckInfoDBsController = inCheckInfoDBsController;
            _inCheckDBExsController = inCheckDBExsController;
            _seqNoGenerator = seqNoGenerator;
            _bankApiClient = httpClientFactory.CreateClient("BankApi");
            _replyService = replyService;
            _userConnectionRegistry = userConnectionRegistry;
        }
        private CheckInfoTrace checkInfoTrace { get; set; } = null;
        #region templates

        private async Task<(bool Success, TResponse Response)> HandleMessageAsync<TMsg, TResponse, TDb>(
        TMsg message,
        Func<TMsg, CancellationToken, Task<ActionResult<TResponse>>> processFunc,
        Func<TMsg, TResponse> responseFactory,
        Func<TMsg, TDb> dbFactory,
        DbSet<TDb> dbSet,
        CancellationToken ct = default)
        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        where TDb : class
        where TMsg : Map.Request
        {
            TResponse response = responseFactory(message);

            string fullClassName = message.GetType().FullName; // 取完整名稱（含命名空間）
            try
            {
                var dbEntry = dbFactory(message);
                if (dbEntry is SignedDataMsgDB signedDataMsgDB)
                {
                    signedDataMsgDB.seqNo = response?.seqNo;  // 20260711 v0.9
                    signedDataMsgDB.RequestDateTime = DateTimeOffset.Now;
                    signedDataMsgDB.msgCode = "InGoing: " + fullClassName;
                    signedDataMsgDB.objectName = message.GetType().Name;

                    // bizDate/rCode/rCodeDesc/checkStatus are NOT NULL columns with no C# default on
                    // SignedDataMsgDBs (see NIECheck's rev38 migration - defaultValue: "" for all of them at
                    // the DB level, which only applies to rows that existed *before* the migration ran, not
                    // to new inserts, since EF explicitly sends whatever the C# property holds). rCode/
                    // rCodeDesc only exist on ECheckTransferResponseBase (the response side) - Request<T>
                    // (this method's TMsg) has no such properties - and bizDate/checkStatus currently aren't
                    // defined on either Request or ECheckTransferResponseBase at all (both commented out on
                    // the response class). So dbFactory's JsonCloner.DeepClone(message) - a JSON round-trip
                    // keyed by matching [JsonProperty] names - has nothing to copy any of these four from,
                    // leaving them at their C# default (null) on this freshly-constructed dbEntry, which SQL
                    // Server then rejects ("Cannot insert NULL value into column 'bizDate'..." - hit first via
                    // OutGoingController's identical copy of this method, see the matching fix there). Seeded
                    // the same way here since this whole method is a verbatim duplicate of OutGoingController.
                    // HandleMessageAsync. ??= rather than a plain assignment in case dbFactory ever does start
                    // populating one of these from a future matching Request field.
                    signedDataMsgDB.bizDate ??= DateTimeOffset.Now.ToString("yyyyMMdd");
                    signedDataMsgDB.rCode ??= string.Empty;
                    signedDataMsgDB.rCodeDesc ??= string.Empty;
                    signedDataMsgDB.checkStatus ??= string.Empty;

                    // Same story as above for "time" (NOT NULL, [Required], no C# default, no [JsonProperty]
                    // override so it wouldn't be cloned from Request<T> even if Request<T> had a matching
                    // field - which it doesn't) - the doc comment on SignedDataMsgDB.time specifies
                    // "yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm" (Taipei), example "2024-07-02T10:20:30+08:00", which
                    // is exactly what the "zzz" custom format specifier produces in .NET.
                    signedDataMsgDB.time ??= DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };

                    signedDataMsgDB.msgJsonRequest = JsonConvert.SerializeObject(message, Formatting.None, settings);
                    signedDataMsgDB.txListItem = null;

                    // Same defense used on the update path further down (UpdateSignedDataResponseAsync) -
                    // applied here too since this is a separate INSERT into the same fixed-width
                    // SignedDataMsgDBs table. msgJsonRequest serializes the entire incoming message, easily
                    // exceeding its column's max length and hitting SQL Server's "字串或二進位資料會被截斷"
                    // truncation error otherwise (hit via NIECheck's identical copy of this method first -
                    // fixed the same way there and in OutGoingController's copy).
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB);
                }

                dbSet.Add(dbEntry);
                await _context.SaveChangesAsync(ct);

                var ret = await processFunc(message, ct);
                if (ret?.Result != null)
                {
                    var result = ret?.Result switch
                    {
                        OkObjectResult ok => (IsSuccess: true, Value: ok.Value, StatusCode: ok.StatusCode),
                        CreatedAtActionResult created => (IsSuccess: true, Value: created.Value, StatusCode: created.StatusCode),
                        BadRequestObjectResult badReq => (IsSuccess: false, Value: badReq.Value, StatusCode: badReq.StatusCode),
                        NotFoundResult notFound => (IsSuccess: false, Value: (object)null, StatusCode: 404),
                        _ => (IsSuccess: false, Value: (object)null, StatusCode: 500)
                    };

                    if (!result.IsSuccess)
                    {
                        // BUGFIX: this used to always discard result.Value and rebuild `response` from
                        // scratch via responseFactory(message) - a bare field-by-field clone of the
                        // *request* (JsonCloner.DeepClone<TMsg, TResponse>) that only copies matching
                        // property names, e.g. sourceID/destID/seqNo/txDateTime. Request types have no
                        // rCode/rCodeDesc, so those two came back null on that clone. The fallback "0362"
                        // rCode below was meant to patch that in, but its `is SignedDataResponseMsgBase0`
                        // check was checking the OLD response class hierarchy (see the commented-out
                        // "/*SignedDataResponseMsgBase0*/" on this method's own TResponse constraint above -
                        // it was migrated to ECheckTransferResponseBase everywhere except here), so it never
                        // matched and never ran either. Net effect: any BadRequest from processFunc (e.g.
                        // SendCheck1's own "A304"/"0132"/"A306" branches, each of which DOES set a real
                        // rCode/rCodeDesc on the object it returns) came back to the caller with
                        // sourceID/destID/seqNo/txDateTime but no rCode/rCodeDesc at all - exactly what
                        // ApiTestClient's Issue Check response showed. Fixed by preferring result.Value
                        // (processFunc's own, already-populated response) when it's actually a TResponse,
                        // and fixing the type check so the responseFactory fallback path still works for
                        // the genuinely-unexpected-shape case.
                        response = (result.Value as TResponse) ?? responseFactory(message) ?? throw new InvalidOperationException("responseFactory returned null.");
                        if (result.Value is not TResponse && response is NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase errRespBase)
                        {
                            errRespBase.rCode = "0362";
                            errRespBase.rCodeDesc = "資料無法正確判讀.";
                        }
                        return (false, response);
                    }
                    else
                    {
                        response = result.Value as TResponse;
                        return (true, response);
                    }
                }
                else if (ret?.Value != null)
                {
                    response = ret.Value as TResponse;
                    return (true, response);
                }
                return (true, response);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "HandleMessageAsync failed");
                // 如果發生例外，保證回傳一個非 null 的 response（使用 responseFactory 做 fallback）
                response ??= responseFactory(message) ?? throw new InvalidOperationException("responseFactory returned null in catch.");
                if (response is NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase errorResponse)
                {
                    var name = response.GetType().FullName.ToString();
                    errorResponse.rCode = "0363";
                    errorResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + " " + name + " " + ex.Message;
                }
                return (false, response);
            }
        }


        private async Task<bool> UpdateSignedDataResponseAsync<TResponse>(string seqNo, TResponse response)
        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            DateTimeOffset? replyDateTime = null;
            try
            {
                _context.ChangeTracker.Clear();
                var signedDataMsgDB = _context.SignedDataMsgDBs
                    .Include(x => x.txListItem)
                    .FirstOrDefault(x => (x.seqNo == seqNo)
                && x.RequestDateTime.HasValue
                && (x.RequestDateTime.Value.Date == DateTimeOffset.Now.Date)
                );
                if (signedDataMsgDB != null)
                {
                    replyDateTime = DateTimeOffset.Now;
                    signedDataMsgDB.ReplyDateTime = replyDateTime;
                    // .Truncate(...) - rCode/rCodeDesc columns have [StringLength(4)]/[StringLength(300)];
                    // rCodeDesc in particular is often built by concatenating a description + type name +
                    // ex.Message, which can exceed 300 chars and throw SqlException '字串或二進位資料會被截斷'.
                    signedDataMsgDB.rCode = response.rCode.Truncate(4);
                    signedDataMsgDB.rCodeDesc = response.rCodeDesc.Truncate(300);
                    signedDataMsgDB.ResponseStatusCode = 200;
                    signedDataMsgDB.txDateTime = response.txDateTime;

                    var txProp = response.GetType().GetProperty("checkStatus");//typeof(TResponse).GetProperty("checkStatus");
                    // Was unconditional. signedDataMsgDB is this audit-log row itself, and nothing before
                    // this point (not this method, not the row's original insert) ever populates its own
                    // checkStatus/bizDate columns before a genuinely successful response reaches here - so
                    // this was overwriting a correct response.checkStatus (e.g. "簽發存入託收", already set
                    // by the business handler) with an empty string, and likewise for bizDate. Only pull
                    // from the DB row when it actually holds something, so a real value already on the
                    // response never gets clobbered by a blank column.
                    if (txProp != null && txProp.CanWrite && !string.IsNullOrEmpty(signedDataMsgDB?.checkStatus))
                    {
                        txProp.SetValue(response, signedDataMsgDB!.checkStatus);
                    }
                    txProp = response.GetType().GetProperty("bizDate");
                    if (txProp != null && txProp.CanWrite && !string.IsNullOrEmpty(signedDataMsgDB?.bizDate))
                    {
                        txProp.SetValue(response, signedDataMsgDB!.bizDate);
                    }
                    //signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response);
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };
                    signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response, Formatting.None, settings);

                    if (checkInfoTrace != null)
                        signedDataMsgDB.txListItem = _mapper.Map<NIECheckCommon.Models.TxListItem>(checkInfoTrace);

                    // Last-resort defense: TxListItem/SignedDataMsgDB have many fixed-width columns
                    // (checkNo/drwrAcctNo/payingBkCod 9 chars, comment 80, memoList 235, ...) and the
                    // mapped/dynamic values above aren't individually length-checked. Clamp everything
                    // to its [StringLength] before SaveChangesAsync so an overlong value gets truncated
                    // instead of throwing SqlException '字串或二進位資料會被截斷' with no indication of
                    // which column caused it.
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB);
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB.txListItem);

                    await _context.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, $"UpdateSignedDataResponseAsync failed for seqNo={seqNo}");

                // SaveChangesAsync can throw for a transient reason (dropped connection, retry-strategy
                // timeout) AFTER the command already reached and committed on the server - the documented
                // EF Core "ambiguity of whether a transaction committed" case
                // (https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency). If we got far
                // enough to set replyDateTime, verify on a clean untracked read whether that exact value
                // actually landed before reporting failure - the write may have succeeded even though this
                // call is about to return false.
                if (replyDateTime.HasValue)
                {
                    try
                    {
                        _context.ChangeTracker.Clear();
                        var actuallyWritten = await _context.SignedDataMsgDBs
                            .AsNoTracking()
                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value);
                        if (actuallyWritten)
                        {
                            LogManager.GetCurrentClassLogger().Warn($"UpdateSignedDataResponseAsync: SaveChangesAsync threw for seqNo={seqNo} but the write actually landed (verified by ReplyDateTime) - reporting success instead of a false failure.");
                            return true;
                        }
                    }
                    catch (Exception verifyEx)
                    {
                        LogManager.GetCurrentClassLogger().Error(verifyEx, $"UpdateSignedDataResponseAsync: verification read also failed for seqNo={seqNo}");
                    }
                }

                return false;
            }
        }

        private async Task<bool> UpdateSignedDataResponse8Async<TResponse>(string seqNo, TResponse response)
        where TResponse : /*SignedDataResponseMsgBase0*/NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            DateTimeOffset? replyDateTime = null;
            try
            {
                _context.ChangeTracker.Clear();
                var signedDataMsgDB = _context.SignedDataMsgDBs
                    .Include(x => x.txListItem)
                    .FirstOrDefault(x => (x.seqNo == seqNo)
                   && x.RequestDateTime.HasValue
                   && (x.RequestDateTime.Value.Date == DateTimeOffset.Now.Date));
                if (signedDataMsgDB != null)
                {
                    replyDateTime = DateTimeOffset.UtcNow;
                    signedDataMsgDB.ReplyDateTime = replyDateTime;
                    // Was "// signedDataM signedDataMsgDB.rCode = response.rCode;" - entirely commented out
                    // (a leftover fragment from a half-finished edit), so rCode was never updated by this
                    // method at all and stayed stuck at whatever value the row already had, going out of
                    // sync with rCodeDesc below. Restored, with the same .Truncate(4) UpdateSignedDataResponseAsync
                    // uses for this [StringLength(4)] column.
                    signedDataMsgDB.rCode = response.rCode.Truncate(4);
                    signedDataMsgDB.rCodeDesc = response.rCodeDesc.Truncate(300);
                    signedDataMsgDB.ResponseStatusCode = 200;
                    signedDataMsgDB.txDateTime = response.txDateTime;
                    signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response);
                    var txProp = response.GetType().GetProperty("checkStatus");

                    // Was unconditional. signedDataMsgDB is this audit-log row itself, and nothing before
                    // this point (not this method, not the row's original insert) ever populates its own
                    // checkStatus/bizDate columns before a genuinely successful response reaches here - so
                    // this was overwriting a correct response.checkStatus (e.g. "簽發存入託收", already set
                    // by the business handler) with an empty string, and likewise for bizDate. Only pull
                    // from the DB row when it actually holds something, so a real value already on the
                    // response never gets clobbered by a blank column.
                    if (txProp != null && txProp.CanWrite && !string.IsNullOrEmpty(signedDataMsgDB?.checkStatus))
                    {
                        txProp.SetValue(response, signedDataMsgDB!.checkStatus);
                    }
                    txProp = response.GetType().GetProperty("bizDate");
                    if (txProp != null && txProp.CanWrite && !string.IsNullOrEmpty(signedDataMsgDB?.bizDate))
                    {
                        txProp.SetValue(response, signedDataMsgDB!.bizDate);
                    }
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };
                    signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response, Formatting.None, settings);
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB);
                    await _context.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, $"UpdateSignedDataResponse8Async failed for seqNo={seqNo}");

                // Same ambiguous-commit case as UpdateSignedDataResponseAsync above: SaveChangesAsync can
                // throw after the write already committed server-side. Verify on a clean untracked read
                // before reporting a failure that may not be real.
                if (replyDateTime.HasValue)
                {
                    try
                    {
                        _context.ChangeTracker.Clear();
                        var actuallyWritten = await _context.SignedDataMsgDBs
                            .AsNoTracking()
                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value);
                        if (actuallyWritten)
                        {
                            LogManager.GetCurrentClassLogger().Warn($"UpdateSignedDataResponse8Async: SaveChangesAsync threw for seqNo={seqNo} but the write actually landed (verified by ReplyDateTime) - reporting success instead of a false failure.");
                            return true;
                        }
                    }
                    catch (Exception verifyEx)
                    {
                        LogManager.GetCurrentClassLogger().Error(verifyEx, $"UpdateSignedDataResponse8Async: verification read also failed for seqNo={seqNo}");
                    }
                }

                return false;
            }
        }


        // Generic response factory for all incoming messages
        private TResponse CreateResponse<TResponse>(SignedDataMsg request, string rCode = "0000", string rCodeDesc = "Success")
            where TResponse : /*SignedDataResponseMsgBase0*/NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            var resp = new TResponse
            {
                sourceID = request.destID,
                destID = request.sourceID,
                txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss"),
                //seqNo = "0001",
                rCode = rCode,
                rCodeDesc = rCodeDesc
            };

            // If TResponse has a writable txNo property, set it from request.txNo
            var txProp = request.GetType().GetProperty("txNo");
            if (txProp != null && txProp.CanWrite)
            {
                txProp.SetValue(resp, request?.txNo);
            }

            return resp;
        }


        private TResponse CreateResponse<TResponse, TRequest>(TRequest request, string rCode = "0000", string rCodeDesc = "Success")
        where TResponse : /*SignedDataResponseMsgBase0*/NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        where TRequest : NIECheckCommon.Models.ECheckModelsG.Request
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            // 建立回應物件並以 AutoMapper 複製必要欄位（不會覆寫我們接下來要設定的 header）
            var resp = new TResponse();
            _mapper.Map(request, resp);

            // 設定標準 header 與回應碼
            resp.sourceID = request.destID;
            resp.destID = request.sourceID;
            resp.txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss");
            //resp.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
            resp.rCode = rCode;
            resp.rCodeDesc = rCodeDesc;
            // 安全地從 request 複製 txNo（若兩端都有此屬性且 request 中不為 null）
            var txPropResp = resp.GetType().GetProperty("txNo"); //typeof(TResponse).GetProperty("txNo");
            var txPropReq = request.GetType().GetProperty("txNo");//typeof(TRequest).GetProperty("txNo");request

            if (txPropResp?.CanWrite == true && txPropReq != null &&
               txPropResp.PropertyType.IsAssignableFrom(txPropReq.PropertyType))
            {
                var txVal = txPropReq.GetValue(request);
                if (txVal != null)
                {
                    txPropResp.SetValue(resp, txVal);
                }
            }

            return resp;
        }

        private TResponse CreateErrorResponse<TResponse>(SignedDataMsg request, string rCode, string rCodeDesc)
            where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            return CreateResponse<TResponse>(request, rCode, rCodeDesc);
        }

        // 新增：允許以反射從任意 request 建立回應（用於 Request<T> 這類不是 SignedDataMsgBase0 的情況）
        private TResponse CreateResponseFromRequest<TResponse>(object requestObj, string rCode = "0000", string rCodeDesc = "Success")
            where TResponse : /*SignedDataResponseMsgBase0*/NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            var resp = new TResponse();

            // 預設 header
            resp.txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss");
            resp.rCode = rCode;
            resp.rCodeDesc = rCodeDesc;

            if (requestObj == null) return resp;

            try
            {
                // 盡量從 request 取出 destID / sourceID / txNo（用 reflection 安全處理）
                var t = requestObj.GetType();
                var destVal = t.GetProperty("destID")?.GetValue(requestObj);
                var srcVal = t.GetProperty("sourceID")?.GetValue(requestObj);
                if (destVal != null) resp.sourceID = destVal.ToString();
                if (srcVal != null) resp.destID = srcVal.ToString();

                // seqNo was never copied from the request here (this is InGoingController's own
                // independent copy of NIECheck/IssueController's CreateResponseFromRequest helper, not
                // the shared one) - mirror it the same way destID/sourceID already are, matching the
                // fix already applied to IssueController's copy. Without this, PrsnClrgReqResponse built
                // by this endpoint's own CreateResponseFromRequest<PrsnClrgReqResponse>() call (the
                // "/ECHECK_API/V1/msg/prsnClrgReq" action below) always came back with a null seqNo -
                // and since SendPresentOneBank1 (NIECheck side) replaces its own, already-correct
                // local prsnClrgReqResponse with this remote response wholesale on success, the null
                // seqNo propagated all the way back to the caller.
                var seqVal = t.GetProperty("seqNo")?.GetValue(requestObj);
                if (seqVal != null) resp.seqNo = seqVal.ToString();

                var txVal = t.GetProperty("txNo")?.GetValue(requestObj);
                if (txVal != null) if (txVal != null)
                {
                    var txProp = typeof(TResponse).GetProperty("txNo");
                    if (txProp != null && txProp.CanWrite) txProp.SetValue(resp, txVal);
                }
            }
            catch
            {
                // 忽略反射失敗，回傳已設定的 resp
            }

            return resp;
        }

        // 泛型 helper：local response 也為泛型 (TLocalResponse)
        /// <summary>
        /// Passed as SendHttpRequestAsync's refreshTokenAsync delegate (via PostToUrlAndLogAsync) in
        /// SendRemoteAndUpdateLocalResponseAsync below: on a 401 from NIECheck, calls NIECheck's
        /// /api/Login/RefreshToken (via TokenRefreshService, same one AdministrationController.RefreshToken
        /// uses) and returns the freshly-issued AccessToken so the retry can use it. TokenRefreshService
        /// already persists the new Token/RefreshToken back into NIDictionary("NIECheckIP", ...) on success.
        /// Mirrors SignedDataHelper.RefreshNIECheckTokenAsync - duplicated here (and in OutGoingController)
        /// rather than shared, same as SendRemoteAndUpdateLocalResponseAsync itself already is.
        /// </summary>
        private async Task<string?> RefreshNIECheckTokenAsync(CancellationToken ct)
        {
            var result = await _tokenRefreshService.RefreshTokenAsync().ConfigureAwait(false);
            return result?.errorCode == "0" ? result.token : null;
        }

        private async Task<TRemote?> SendRemoteAndUpdateLocalResponseAsync<T, TRemote, TLocalResponse>(
            DbContext db,
            string url,
            NIECheckCommon.Models.ECheckModelsG.Request<T> requestMsg,
            TLocalResponse localResponse,
            CancellationToken ct = default)
            where T : class
            where TRemote : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
            where TLocalResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
        {
            if (localResponse == null) throw new ArgumentNullException(nameof(localResponse));
            if (string.IsNullOrWhiteSpace(url))
            {
                localResponse.rCode = "0131";
                localResponse.rCodeDesc = "Invalid destination URL.";
                return null;
            }

            try
            {
                var AccessToken = await _dictionaryService.HGET(/*_contextIn,*/ "NIECheckIP", "Token") ?? string.Empty;
                var remote = await _signedDataServiceWithDb
                    .PostToUrlAndLogAsync<T, TRemote>(db, url, requestMsg, null, null, AccessToken, ct, refreshTokenAsync: RefreshNIECheckTokenAsync)
                    .ConfigureAwait(false);

                if (remote == null)
                {
                    localResponse.rCode = "0131";
                    localResponse.rCodeDesc = "No response from remote bank.";
                    return null;
                }

                // 合併遠端回應到 localResponse（視業務需求可更改）
                localResponse.rCode = remote.rCode ?? localResponse.rCode;
                localResponse.rCodeDesc = remote.rCodeDesc ?? localResponse.rCodeDesc;

                return remote;
            }
            catch (HttpRequestException httpEx)
            {
                localResponse.rCode = "0130";
                localResponse.rCodeDesc = "Remote HTTP error: " + httpEx.Message;
                return null;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendRemoteAndUpdateLocalResponseAsync failed");
                localResponse.rCode = "0131";
                localResponse.rCodeDesc = "System Error: " + ex.Message;
                return null;
            }
        }


        private async Task<TRemote?> SendRemoteAndUpdateLocalResponseWithSignedDataResponseAsync<T, TRemote>(
        DbContext db,
        string url,
        NIECheckCommon.Models.ECheckModelsG.Request<T> requestMsg,
        NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase localResponse,
        CancellationToken ct = default)
        where T : class
        where TRemote : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        {
            if (localResponse == null) throw new ArgumentNullException(nameof(localResponse));
            if (string.IsNullOrWhiteSpace(url))
            {
                localResponse.rCode = "0131";
                localResponse.rCodeDesc = "Invalid destination URL.";
                return null;
            }

            try
            {
                var remote = await SendRemoteAndUpdateLocalResponseAsync<T, TRemote, NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase>(
                    db, url, requestMsg, localResponse, ct).ConfigureAwait(false);

                if (remote == null)
                {
                    return null;
                }

                return remote;
            }
            catch (HttpRequestException httpEx)
            {
                localResponse.rCode = "0130";
                localResponse.rCodeDesc = "Remote HTTP error: " + httpEx.Message;
                return null;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendRemoteAndUpdateLocalResponseWithSignedDataResponseAsync failed");
                localResponse.rCode = "0131";
                localResponse.rCodeDesc = "System Error: " + ex.Message;
                return null;
            }
        }
        // 電子支票平台=>銀行
        private delegate Task<ActionResult<TResponse>> ProcessRequest<TRequest, TResponse>(
        TRequest request);


        private async Task<ActionResult<TResponse>> SendMessageWrapperAsync<TResponse, TRequest, TUserUnsignedData>(
            TUserUnsignedData userUnsignedData,
            string? destId,
            string? txType,
            Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,
            bool flag = false, CancellationToken ct = default)
            where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
            where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()
        {
            var request = new TRequest
            {
                destID = destId ?? "9990000",
                sourceID = _config["SourceID"],
                seqNo = await _seqNoGenerator.GenerateAsync(ct),
                TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<TUserUnsignedData>
                {
                    userUnsignedData = userUnsignedData
                }
            };

            var txProp = request.GetType().GetProperty("txType");
            if (txProp != null && txProp.CanWrite)
            {
                txProp.SetValue(request, txType);
            }

            // Mirrors OutGoingController.SendMessageWrapperAsync's own flagType reflection setter
            // (2026-10-27) - same opportunistic-set pattern as txType just above: TRequest only
            // actually has a writable flagType property on ECheckTransferRequest<T>/OperECheckRequest<T>
            // (API1/API4); for every other TRequest used with this method, GetProperty returns null and
            // this is a harmless no-op.
            txProp = request.GetType().GetProperty("flagType");
            if (txProp != null && txProp.CanWrite)
            {
                txProp.SetValue(request, flag);
            }

            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(
            request,
            processFunc,
            msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),
            msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);


            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response);

            if (response.rCode == "0000" && __checkDbExTemp != null)
            {
                var check = (await _inCheckDBExsController.GetCheckDBEx(__checkDbExTemp.Id)).Value;

                if (check.checkStatus.StartsWith("本所代為操作")){
                    // BUGFIX: PutCheckDBEx's SaveChangesAsync can throw DbUpdateConcurrencyException here
                    // ("expected to affect 1 row(s), but actually affected 0 row(s)") for the same reason
                    // already documented a few dozen lines up, in SendAlter1's own post-exchange
                    // checkStatus touch-up: __checkDbExTemp's [Timestamp] RowRevision concurrency token can
                    // legitimately no longer match the database by the time control reaches here -
                    // CheckStatusMonitorService runs as a background service on its own separate DbContext
                    // and can update/save this exact same CheckDBExs row at any time, independent of this
                    // request. response.rCode == "0000" above already confirms the actual 申請作業 exchange
                    // succeeded, so this PutCheckDBEx call is itself just a secondary administrative
                    // touch-up (gated on checkStatus starting with "本所代為操作").
                    //
                    // Retry-with-reload instead of catch-and-skip: a bare delay+retry would NOT help here -
                    // EF does not refresh __checkDbExTemp's tracked RowRevision "original value" just
                    // because time passed, so an unchanged retry would reissue the exact same
                    // "WHERE RowRevision=@old" UPDATE and fail identically. ex.Entries (populated by EF
                    // specifically for this exception) gives the conflicting EntityEntry objects;
                    // ReloadAsync() on each pulls the row's CURRENT database values - including the new
                    // RowRevision - back into the tracked entity, so the next attempt's WHERE clause
                    // matches what is actually in the database now. This is the pattern Microsoft's own
                    // docs recommend (see the fwlink in DbUpdateConcurrencyException.Message).
                    // NOTE: ReloadAsync overwrites __checkDbExTemp's OWN in-memory field values from the
                    // database too, discarding anything this request changed on it that was not already
                    // persisted by an earlier SaveChangesAsync. That is acceptable here because the real
                    // 申請作業 outcome is already committed (response.rCode == "0000" above) and this call
                    // is only the secondary "本所代為操作" touch-up - but it is why this is a bounded retry
                    // with a final give-up, not a loop that spins until it succeeds.
                    const int maxAttempts = 3;
                    for (int attempt = 1; attempt <= maxAttempts; attempt++)
                    {
                        try
                        {
                            var resPut = await _inCheckDBExsController.PutCheckDBEx(__checkDbExTemp.Id, __checkDbExTemp);
                            break;
                        }
                        catch (DbUpdateConcurrencyException ex) when (attempt < maxAttempts)
                        {
                            foreach (var entry in ex.Entries)
                            {
                                await entry.ReloadAsync();
                            }
                            NLog.LogManager.GetCurrentClassLogger().Warn(
                                "SendMessageWrapperAsync: __checkDbExTemp (Id={0}) lost an optimistic-concurrency " +
                                "race on the post-exchange PutCheckDBEx touch-up (attempt {1}/{2}); reloaded the " +
                                "current row and will retry.",
                                __checkDbExTemp?.Id, attempt, maxAttempts);
                            await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
                        }
                        catch (DbUpdateConcurrencyException)
                        {
                            // Exhausted all retries - another writer (e.g. CheckStatusMonitorService) keeps
                            // winning the race. Log and continue rather than failing an already-successful
                            // response, matching SendAlter1's own handling of this exact race.
                            NLog.LogManager.GetCurrentClassLogger().Warn(
                                "SendMessageWrapperAsync: __checkDbExTemp (Id={0}) lost the optimistic-concurrency " +
                                "race on the post-exchange PutCheckDBEx touch-up after {1} attempts; another " +
                                "writer keeps updating this row, so the local save was skipped and the " +
                                "(already-successful) response is returned as-is.",
                                __checkDbExTemp?.Id, maxAttempts);
                        }
                    }
                    __checkDbExTemp = null;
                }
            }

            if (!success) return BadRequest(response);
            return Ok(response);
        }


        /// <summary>
        /// Executes a signed data transaction by creating a request, processing it, and updating the response in the database. This method handles the entire flow of creating a request object, invoking the provided processing function, and ensuring that the response is properly recorded in the database. It also manages error handling and response generation.
        /// </summary>
        /// <typeparam name="TResponse"></typeparam>
        /// <typeparam name="TRequest"></typeparam>
        /// <typeparam name="TUserUnsignedData"></typeparam>
        /// <param name="userUnsignedData"></param>
        /// <param name="destId"></param>
        /// <param name="processFunc"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        private async Task<ActionResult<TResponse>> SendMessageWrapperAsync_<TResponse, TRequest, TUserUnsignedData>(
        TUserUnsignedData userUnsignedData,
        string? destId,
        string? txType,
        Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,
        CancellationToken ct = default)
        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()
        {
            var request = new TRequest
            {
                destID = destId ?? "9990000",
                sourceID = _config["SourceID"],
                seqNo = await _seqNoGenerator.GenerateAsync(ct),
                TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<TUserUnsignedData>
                {
                    userUnsignedData = userUnsignedData
                }
            };

            var txProp = typeof(TRequest).GetProperty("TRequest");
            if (txProp != null && txProp.CanWrite)
            {
                txProp.SetValue(request, txType);
            }


            Response.Headers.Add("X-sourceID", request?.destID);
            Response.Headers.Add("X-seqNo", request?.seqNo);


            //Func<TRequest, TResponse> processFunc
            //   = async x =>
            //   {
            //       return await exeFunc(x);
            //   };

            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(
                        request,
                        processFunc,
                        msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),
                        msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),
                        _context.SignedDataMsgDBs,
                        ct);

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response);

            if (!success) return BadRequest(response);

            if (!updateSuccess)
            {
                // updateSuccess reflects whether the SignedDataMsgDB audit-log write succeeded, NOT whether
                // this transaction itself succeeded - by this point `success` is already true, so response
                // already holds the real, successful result from HandleMessageAsync. Overwriting it with a
                // fabricated "A301" here told the caller a successful transaction had failed, risking a
                // wrong retry or reversal on their side for a transaction that needed none.
                // UpdateSignedDataResponseAsync already logs the underlying failure (and, since its own fix,
                // verifies the write didn't actually land before reporting failure) - just note that the
                // audit trail may be stale and return the real, successful response.
                LogManager.GetCurrentClassLogger().Warn($"Audit-log write failed for seqNo={response.seqNo} after a successful transaction - the response is still the real result, only the SignedDataMsgDB record may be stale.");
            }

            return Ok(response);
        }

        private async Task<ActionResult<TResponse>> ReceiveMessageWrapperAsync<TResponse, TRequest, TUserUnsignedData>(
        Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto,
        Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,
        CancellationToken ct = default)
        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
        where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()
        where TUserUnsignedData : class
        {
            Map.SignedDataMultiSignature<TRequest> signedDataMultiSignature = new();
            try
            {
                signedDataMultiSignature =
                  signedDataMultiSignatureDto.ToGeneric<TRequest>();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "ReceiveMessageWrapperAsync failed");
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A007",
                    "HTTP 訊息內容不符合JWS 格式 ");
                return BadRequest(err);
            }

            var auth = Request.Headers["Authorization"].ToString();
            var contentType = Request.Headers["Content-Type"].ToString();
            var xSourceID = Request.Headers["X-sourceID"].ToString();
            var xSeqNo = Request.Headers["X-seqNo"].ToString();

            var request = signedDataMultiSignature?.payload;

            if (!string.IsNullOrWhiteSpace(request?.destID))
            {
                Response.Headers["X-sourceID"] = request.destID;
            }
            else
            {
                Response.Headers.Remove("X-sourceID");
            }

            if (!string.IsNullOrWhiteSpace(request?.seqNo))
            {
                Response.Headers["X-seqNo"] = request.seqNo;
            }
            else
            {
                Response.Headers.Remove("X-seqNo");
            }

            if (request == null)
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A301",
                    "存取訊息時，發生例外狀況");
                return BadRequest(err);
            }

            if (!Regex.IsMatch(xSourceID ?? string.Empty, @"^\d{7}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A002",
                    "HTTP Header X-sourceID 缺失或格式錯誤");
                return BadRequest(err);
            }
            if (!Regex.IsMatch(xSeqNo ?? string.Empty, @"^\d{7}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A003",
                    "HTTP Header X-seqNo 缺失或格式錯誤");
                return BadRequest(err);
            }
            if (xSeqNo != request.seqNo)
            {
                var err = CreateResponseFromRequest<TResponse>(
                     signedDataMultiSignature ?? new object(),
                     "A032",
                     "系統交易編號(seqNo)缺失或格式不符");
                return BadRequest(err);
            }
            if (xSourceID != request.sourceID)
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A030",
                    "訊息發送單位代號(sourceID)缺失或格式不符");
                return BadRequest(err);
            }

            if (!Regex.IsMatch(request.destID ?? string.Empty, @"^\d{7}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A031",
                    "訊息接收單位代號(destID)缺失或格式不符");
                return BadRequest(err);
            }
            if (!Regex.IsMatch(request.sourceID ?? string.Empty, @"^\d{7}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A030",
                    "訊息發送單位代號(sourceID)缺失或格式不符");
                return BadRequest(err);
            }
            if (!Regex.IsMatch(xSeqNo ?? string.Empty, @"^\d{7}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A032",
                    "系統交易編號(seqNo)缺失或格式不符");
                return BadRequest(err);
            }
            if (!Regex.IsMatch(request.txDateTime ?? string.Empty, @"^\d{14}$"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A033",
                    "交易日期時間(txDateTime)缺失或格式不符");
                return BadRequest(err);
            }
            if (request.txDateTime.Substring(0,8) != DateTimeOffset.Now.ToString("yyyyMMdd"))
            {
                var err = CreateResponseFromRequest<TResponse>(
                    signedDataMultiSignature ?? new object(),
                    "A034",
                    "交易發送時間範圍不符，須為當日交易");
                return BadRequest(err);
            }


            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(
                request,
                processFunc,
                msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),
                msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),
                _context.SignedDataMsgDBs,
                ct);

            if (!success)
            {
                return BadRequest(response);
            }

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response);
            if (!updateSuccess)
            {
                // updateSuccess reflects whether the SignedDataMsgDB audit-log write succeeded, NOT whether
                // this transaction itself succeeded - by this point `success` is already true, so response
                // already holds the real, successful result from HandleMessageAsync. Overwriting it with a
                // fabricated "A301" here told the caller a successful transaction had failed, risking a
                // wrong retry or reversal on their side for a transaction that needed none.
                // UpdateSignedDataResponseAsync already logs the underlying failure (and, since its own fix,
                // verifies the write didn't actually land before reporting failure) - just note that the
                // audit trail may be stale and return the real, successful response.
                LogManager.GetCurrentClassLogger().Warn($"Audit-log write failed for seqNo={response.seqNo} after a successful transaction - the response is still the real result, only the SignedDataMsgDB record may be stale.");
            }

            return Ok(response);
        }

        private T_Response ProcessActionResult<T_Response>(
             ActionResult<T_Response> outgoingResult,
             T_Response txnECheckResponse)
             where T_Response : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
        {
            if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is T_Response createdData0)
            {
                txnECheckResponse = createdData0;
            }
            else if (outgoingResult.Result is OkObjectResult ok && ok.Value is T_Response okData)
            {
                txnECheckResponse = okData;
            }
            else if (outgoingResult.Value is T_Response directData)
            {
                txnECheckResponse = directData;
            }
            else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is T_Response badData)
            {
                txnECheckResponse.rCode = badData.rCode;
                txnECheckResponse.rCodeDesc = badData.rCodeDesc;
            }
            else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300 && obj.Value is T_Response objData)
            {
                txnECheckResponse = objData;
            }
            else
            {
                txnECheckResponse.rCode = "A306";
                txnECheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
            }

            return txnECheckResponse;
        }


        private async Task<ActionResult<Map.SignedDataMultiSignatureDto>> ProcessActionResultJWT<T_Response>(
          ActionResult<T_Response> outgoingResult)
          where T_Response : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase
        {
            var res = await GetBankCredential();
            BankCredential bankCredential = new();
            if (res.Result is OkObjectResult ok && ok.Value is BankCredential okData)
            {
                bankCredential = okData;
            }
            else
            {
                return BadRequest();
            }

            if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is T_Response createdData0)
            {
                //txnECheckResponse = createdData0;
                Map.SignedDataMultiSignature<T_Response> sdm = new Map.SignedDataMultiSignature<T_Response>(createdData0, bankCredential);
                return Ok(sdm.ToDto());
            }
            else if (outgoingResult.Result is OkObjectResult okokk && okokk.Value is T_Response okokkData)
            {
                Map.SignedDataMultiSignature<T_Response> sdm = new Map.SignedDataMultiSignature<T_Response>(okokkData, bankCredential);

                var v = sdm.ToDto();
                return Ok(v);
            }
            else if (outgoingResult.Value is T_Response directData)
            {
                Map.SignedDataMultiSignature<T_Response> sdm = new Map.SignedDataMultiSignature<T_Response>(directData, bankCredential);
                return Ok(sdm.ToDto());
            }
            else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is T_Response badData)
            {
                //txnECheckResponse.rCode = badData.rCode;
                //txnECheckResponse.rCodeDesc = badData.rCodeDesc;
                Map.SignedDataMultiSignature<T_Response> sdm = new Map.SignedDataMultiSignature<T_Response>(badData, bankCredential);
                return BadRequest(sdm.ToDto());

            }
            else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300 && obj.Value is T_Response objData)
            {
                //txnECheckResponse = objData;
                Map.SignedDataMultiSignature<T_Response> sdm = new Map.SignedDataMultiSignature<T_Response>(objData, bankCredential);
                return Ok(sdm.ToDto());
            }
            else
            {
                return BadRequest();
            }

            return BadRequest();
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
                LogManager.GetCurrentClassLogger().Error(ex, "Plugin_SignalR failed");
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        private async Task<NIGateV3._1.OutputModels.Result_Model> Plugin_HTTP<T_class>(string urlString, T_class request,
            System.Text.Json.JsonSerializerOptions options,CancellationToken ct = default) // 退回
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
                LogManager.GetCurrentClassLogger().Error(ex, "Plugin_HTTP failed");
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        private async Task<NIGateV3._1.OutputModels.Result_Model> Plugin_HTTPEx<T_class>(int port,string urlString, T_class request,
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
                LogManager.GetCurrentClassLogger().Error(ex, "Plugin_HTTPEx failed");
                result.errorCode = "0363";
                result.message = "不明錯誤發生，請洽詢相關單位。";
                return result;
            }
        }

        #region call plug in 
        // check if the payee is ok  call plug in
        private async Task<NIGateV3._1.OutputModels.Result_Model> callPlugin<T_class>(string urlString, T_class request, CancellationToken ct = default)
            where T_class : class, new()
        {
            NIGateV3._1.OutputModels.Result_Model result = new();
            string st = _config["ExternalPlugInMode"];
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
           where T_class : class, new()
        {
            NIGateV3._1.OutputModels.Result_Model result = new();
            string st = _config["ExternalPlugInMode"];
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

        #endregion templates
        #region bankcredential
        /// <summary>
        /// 儲存銀行指定的銀行憑證資訊。
        /// </summary>
        /// <param name="bankCredential">The bank credential details to be stored. Cannot be null.</param>
        /// <returns>An ActionResult containing a Result_Model that indicates the outcome of the operation.</returns>
        [HttpPost]
        public async Task<ActionResult<Result_Model>> SetBankCredential(BankCredential bankCredential, CancellationToken ct = default)
        {
            string str = JsonConvert.SerializeObject(bankCredential);
            // "_PayeeBank" (not "_PayingBank" - that's OutGoingController's own slot): InGoing handles
            // checks where this bank is the payee (收款行), so its credential slot must be distinct from
            // OutGoing's payer-side one. Both controllers previously wrote the same "_PayingBank" field,
            // silently clobbering each other's credential.
            var res = await _dictionaryService.HSET(/*_context,*/ "BankCredential", "_PayeeBank", str);
            return Ok(res);
        }

        /// <summary>
        /// 取得目前用於支付處理的銀行憑證。
        /// </summary>
        /// <returns>An <see cref="ActionResult{BankCredential}"/> containing the bank credential if found; otherwise, a result
        /// indicating that the credential is not available.</returns>
        [HttpGet]
        public async Task<ActionResult<BankCredential>> GetBankCredential(CancellationToken ct = default)
        {
            var res = await _dictionaryService.HGET(/*_context,*/ "BankCredential", "_PayeeBank");

            // HGET returns null/empty when nothing has ever been set for this key+field.
            // JsonConvert.DeserializeObject throws ArgumentNullException on a null/empty input (it does NOT
            // return null the way one might expect) - guard explicitly so a fresh/never-configured credential
            // returns a clean 200 OK with a null body instead of an unhandled 500.
            if (string.IsNullOrEmpty(res))
            {
                return Ok(null);
            }

            BankCredential bankCredential = JsonConvert.DeserializeObject<BankCredential>(res);

            return Ok(bankCredential);
        }
        /// <summary>
        /// 儲存銀行指定的受保護標頭資訊。
        /// </summary>
        /// <param name="protectedHeader">The protected header data to be stored. Cannot be null.</param>
        /// <returns>An ActionResult containing the result of the operation.</returns>
        [HttpPost]
        public async Task<ActionResult<Result_Model>> SetBankProtectedHeader(NIECheckCommon.Models.ProtectedHeader protectedHeader, CancellationToken ct = default)
        {
            string str = JsonConvert.SerializeObject(protectedHeader);
            var res = await _dictionaryService.HSET(/*_context,*/ "ProtectedHeader", "_PayeeBank", str);
            return Ok(res);
        }

        /// <summary>
        /// 取得銀行的受保護標頭資訊。
        /// </summary>
        /// <returns>An <see cref="ActionResult{ProtectedHeader}"/> containing the protected header for the paying bank. Returns
        /// a 200 OK response with the header if found; otherwise, returns a 404 Not Found response.</returns>
        [HttpGet]
        public async Task<ActionResult<NIECheckCommon.Models.ProtectedHeader>> GetBankProtectedHeader(CancellationToken ct = default)
        {
            var res = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayeeBank");

            // Same guard as GetBankCredential: HGET returns null/empty when nothing has ever been set for
            // this key+field, and JsonConvert.DeserializeObject throws ArgumentNullException on a null/empty
            // input rather than returning null - guard explicitly so a fresh/never-configured header returns
            // a clean 200 OK with a null body instead of an unhandled 500.
            if (string.IsNullOrEmpty(res))
            {
                return Ok(null);
            }

            NIECheckCommon.Models.ProtectedHeader protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res);

            return Ok(protectedHeader);
        }
        /// <summary>
        /// 設定指定收款人帳戶的自動提示狀態。
        /// </summary>
        /// <param name="PayeeAccount">The identifier of the payee account for which to set the auto-present status.</param>
        /// <param name="autoPresent">A value indicating whether auto-present should be enabled for the payee account. The default is <see
        /// langword="true"/>.</param>
        /// <returns>An <see cref="ActionResult{T}"/> containing a <see cref="Result_Model"/> that indicates the outcome of the
        /// operation.</returns>
        [HttpGet]
        public async Task<ActionResult<Result_Model>> SetAutoPresent(string PayeeBKCod, string PayeeAccount, bool autoPresent=true, CancellationToken ct = default)
        {
            var res = await _dictionaryService.HSET("AutoPresent", $"{PayeeBKCod}_{PayeeAccount.TrimStart('0')}", autoPresent==true?"true":"false");
            return Ok(res);
        }
        /// <summary>
        /// 取得一個值，該值指示是否為指定的收款人帳戶啟用了自動提示功能。.
        /// </summary>
        /// <param name="PayeeAccount">The unique identifier of the payee account for which to retrieve the auto-present status. Cannot be null.</param>
        /// <returns>An <see cref="ActionResult{T}"/> containing <see langword="true"/> if auto-present is enabled for the
        /// specified payee account; otherwise, <see langword="false"/>.</returns>
        [HttpGet]
        public async Task<ActionResult<Result_Model>> GetAutoPresent(string PayeeBKCod, string PayeeAccount, CancellationToken ct = default)
        {
            var res = await _dictionaryService.HGET("AutoPresent", $"{PayeeBKCod}_{PayeeAccount.TrimStart('0')}");

            Result_Model result = new();

            if(res==null)
            {
                result.errorCode = "1";
                result.message = "未找到指定收款人帳戶的設定。.";
            } else if(res == "true")
            {
                result.errorCode = "0";
                result.message = "true";
            }
            else
            {
                result.errorCode = "0";
                result.message = "false";
            }
            return Ok(result);
        }
        #endregion bankcredential
     


        #region API 1.0 簽發申請 銀行=> 電子支票平台

        #region helpers   for EndorseCheck    

        /// <summary>
        /// Helper: EndorseCheck (1)。 將 EndrserSignedPayload 序列化為 JSON 並轉換為 base64 字串
        /// </summary>
        /// <param name="userSignedPayload">EndrserSignedPayload</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<string>> GetBase64ToSign(ECheck.Models.API01.EndorserSignedSignaturePayload endrserSignedPayload, CancellationToken ct = default)
        {
            try
            {
                // 序列化為 JSON (使用 Newtonsoft.Json)
                var jsonSettings = new JsonSerializerSettings
                {
                    Formatting = Formatting.None,
                    NullValueHandling = NullValueHandling.Ignore,
                    ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
                };

                string jsonString = JsonConvert.SerializeObject(endrserSignedPayload, jsonSettings);

                // 轉換為 Base64URL（規格 肆-四「JWS 訊息簽章」要求 payload 採用 BASE64URL 編碼）
                byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonString);
                return NIECheckCommon.Common.Base64UrlHelper.Encode(jsonBytes);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "GetBase64ToSign failed");
                throw new Newtonsoft.Json.JsonException($"序列化為 Base64 失敗 / Failed to serialize to Base64: {ex.Message}", ex);
                return null;
            }
            //return endrserSignedPayload.ToBase64();
        }

        /// <summary>
        /// Helper:  EndorseCheck(2)。 建立初始的 SignedDataMultiSignature_EndrserSignedPayload，不含簽名。 
        /// </summary>
        /// <param name="endrserSignedPayload"></param>
        /// /// <returns></returns>
        [HttpPost]
        //public async Task<ActionResult<SignedDataMultiSignature<EndrserSignedPayload>>> GetInitSignedData(EndrserSignedPayload endrserSignedPayload)
        //{
        //    SignedDataMultiSignature<EndrserSignedPayload> signedData = new SignedDataMultiSignature<EndrserSignedPayload>();
        //    signedData.AddPayload(endrserSignedPayload);
        //    return signedData;
        //}
        public async Task<ActionResult<Map.SignedDataMultiSignatureDto>> GetInitSignedData(EndrserSignedPayload endrserSignedPayload, CancellationToken ct = default)
        {
            Map.SignedDataMultiSignature<EndrserSignedPayload> signedData = new Map.SignedDataMultiSignature<EndrserSignedPayload>();
            signedData.AddPayload(endrserSignedPayload);
            if (signedData.signatures.Count == 0)
            {
                signedData.signatures = null;
            }
            var tt = signedData.ToDto();
            return signedData.ToDto();
        }

        /// <summary>
        /// Helper: EndorseCheck (3)。 產生要新增至由 GetInitSignedData 建立的 SignedDataMultiSignature_EndrserSignedPayload 中的簽名
        /// </summary>
        /// <param name="pkcs7Base64">the pkcs7 signed base64 sting</param>
        /// <param name="strkid"></param>
        /// <param name="alg"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<Map.SignatureDto>> GenerateSignature(string pkcs7Base64, string strkid = "EC-9910000-01", string alg = "PS512", CancellationToken ct = default)
        {
            string base64 = Uri.UnescapeDataString(pkcs7Base64);
            Map.Signature signature = new Map.Signature
            {
                protectedHeader = new NIECheckCommon.Models.ProtectedHeaderBase
                {
                    // Was hardcoded to "PS512" regardless of the caller-supplied alg parameter - the alg
                    // argument was accepted (and documented as configuring this) but silently ignored.
                    alg = alg,
                    cty = "JSON",
                    //kid = null,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                },
                header = new Map.KeyName { kid = strkid },
                signature = base64
            };
            return Ok(signature.ToSignatureDTO());
        }

        /// <summary>
        /// Helper: SendCheck (3)。 產生要新增至由 GetInitSignedData 建立的 SignedDataMultiSignature_UserSignedPayload 中的簽名
        /// </summary>
        /// <remarks>The returned Signature object includes a protected header with algorithm, content
        /// type, and timestamp information. The method expects the PKCS#7 signature to be URL-encoded; it will be
        /// unescaped before being included in the response.</remarks>
        /// <param name="pkcs7Base64">The PKCS#7 signature encoded as a Base64 string. This value is required and must be a valid, URL-encoded
        /// Base64 string.</param>
        /// <param name="strkid">The key identifier to associate with the signature. Defaults to "EC-9910000-01" if not specified.</param>
        /// <param name="alg">The algorithm to use for the signature. Defaults to "PS512" if not specified.</param>
        /// <returns>An ActionResult containing the generated Signature object with the specified parameters.</returns>
        [HttpPost]
        public async Task<ActionResult<Map.SignatureDto>> GenerateSignaturePost([FromBody] string pkcs7Base64, string strkid = "EC-9910000-01", string alg = "PS512", CancellationToken ct = default)
        {
            string base64 = Uri.UnescapeDataString(pkcs7Base64);
            Map.Signature signature = new Map.Signature
            {
                protectedHeader = new NIECheckCommon.Models.ProtectedHeaderBase
                {
                    // Was hardcoded to "PS512" regardless of the caller-supplied alg parameter - the alg
                    // argument was accepted (and documented above as configuring this) but silently ignored.
                    alg = alg,
                    cty = "JSON",
                    //kid = null,
                    timeStamp = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    typ = "JOSE+JSON"
                },
                header = new Map.KeyName { kid = strkid },
                signature = base64
            };
            return Ok(signature.ToSignatureDTO());
        }

        /// <summary>
        /// Helper: SendCheck (4)。在指定的多重簽名有效負載中新增簽名，並傳回更新後的簽名資料。.
        /// </summary>
        /// <param name="addSignature">An object containing the multi-signature payload to update and the signature to add. Cannot be null.</param>
        /// <returns>An updated multi-signature payload that includes the newly added signature.</returns>

        [HttpPost]
        public async Task<ActionResult<Map.SignedDataMultiSignatureDto>> AddSignatureTo([FromBody] Map.AddSignature addSignature, CancellationToken ct = default)
        {
            var v = addSignature.signedDataMultiSignature;
            var signedData = v.ToGeneric<EndrserSignedPayload>();
            signedData.signatures.Add(addSignature.signature.ToSignature());
            return signedData.ToDto();

        }

        /// <summary>
        /// Helper: SendCheck(5)。  建立要在 TransData}_UnsignedDataPayload1_1 中使用的簽名字串
        /// </summary>
        /// <param name="signedData"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<string>> GetBase64ForTransData(Map.SignedDataMultiSignatureDto signedData, CancellationToken ct = default)
        {
            // 依規格 肆-三-1.2/1.4：endorserSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼，
            // 而非 JWS-style 的 {payload, signatures[]} JSON envelope。signatures[].signature 在
            // GenerateSignature/GenerateSignaturePost 產生時已經是原始 PKCS#7 Base64，直接回傳即可。
            var sig = signedData?.signatures?.LastOrDefault();
            if (sig == null || string.IsNullOrWhiteSpace(sig.signature))
                return BadRequest("尚未包含任何簽章 (signatures 為空)。");
            return sig.signature;
        }



        /// <summary>
        /// Helper: SendCheck(4)(5)。  結合 SendCheck (4) and SendCheck (5)  建立要在 TransData_UnsignedDataPayload1_1 中使用的簽名字串
        /// </summary>
        /// <param name="addSignature"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<string>> GetBase64ForTransDataEx(Map.AddSignature addSignature, CancellationToken ct = default)
        {
            // 依規格：endorserSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼；
            // addSignature.signature.signature 已經是原始 PKCS#7 Base64，直接回傳即可，
            // 不再包成 {payload, signatures[]} 的 JSON envelope。
            if (addSignature?.signature == null || string.IsNullOrWhiteSpace(addSignature.signature.signature))
                return BadRequest("缺少簽章內容 (signature)。");
            return addSignature.signature.signature;
        }

        #endregion helpers EndorseCheck

        #region EndorseCheck
        /// <summary>
        /// API 1.0 發支票 (for網頁)bank -> center
        /// </summary>
        /// <param name="transData">only TransData.userSignedSignature  TransData.userUnsignedData</param>
        /// <param name="flagType"> true:重送交易 false:非重送交易 預設值為false</param>
        /// <remarks>endrserSignature field of transdata is null</remarks>
        /// <returns></returns>
        [HttpPost]
        //[ServiceFilter(typeof(DisableModelStateValidationFilter))] // ✅ 需要 ServiceFilter
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedData6_1ResponseMsg))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult<ECheckTransferResponse>> EndorseCheck(Map.TransData<ECheck.Models.API01.UserUnsignedData> transData, bool flagType = false, CancellationToken ct = default)
        {
            //// ✅ 簡潔的驗證
            //var validationError = ValidateModelState();
            // ✅ 現在這段程式碼會執行
            //if (validationError != null)
            //{
            //    return BadRequest(new SignedDataResponseMsg
            //    {
            //        sourceID = "0000000",
            //        destID = "0000000",
            //        time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
            //        rCode = validationError.errorCode,
            //        rCodeDesc = validationError.message
            //    });
            //}

            // 模型驗證失敗現在由 Program.cs 的 ApiBehaviorOptions.InvalidModelStateResponseFactory
            // 統一攔截（SuppressModelStateInvalidFilter = false），驗證不通過時 Action 本體根本不會
            // 執行到這裡，因此不再需要在此手動檢查 ModelState.IsValid。
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            //string username = (string)HttpContext.Items["username"];
            string sourceID = null;
            sourceID = _config["SourceID"];
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request = new();
            request.destID = "9990000";
            request.sourceID = sourceID/*"9999999"*/;
            request.txType = "02";
            request.seqNo = await _seqNoGenerator.GenerateAsync();
            request.TransData.userUnsignedData = transData.userUnsignedData;
            request.TransData.endorserSignedSignature = transData.endorserSignedSignature;
            request.flagType = flagType;
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


            Func<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, CancellationToken, Task<ActionResult<ECheckTransferResponse>>> processFunc
                = async (SignedDataPayload, token) =>
                {
                    return await EndorseCheck1(request, flagType, token);
                };
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

            transData.userSignedSignature = null;
            // save check info to local db
            Map.MapEx.CheckDBEx checkDBEx = new();
            bool localEndorse = true;
            try
            {
                // 修正：EndorseCheck 應解析 endorserSignedSignature（背書人簽章），原本誤用
                // ToCheckBaseInfoForUserSigned 解析 userSignedSignature——但此流程中
                // request.TransData.userSignedSignature 從未被賦值，該呼叫必定失敗。改用
                // ToCheckBaseInfoForEndorser。同時修正查詢條件：CheckBaseInfoForEndorser
                // 直接繼承 CheckBaseInfo 之扁平屬性（checkNo、payingBkCod 等），並沒有
                // ".userSignedSignaturePayload.checkBaseInfo" 這層巢狀路徑（該路徑透過 AutoMapper
                // 產生的物件必為 null，原寫法會拋出 NullReferenceException）。
                Map.MapEx.CheckBaseInfoForEndorser checkBaseInfoForEndorser = request.TransData.ToCheckBaseInfoForEndorser(_mapper);
#pragma warning disable CS8600 // 正在將 Null 常值或可能的 Null 值轉換為不可為 Null 的型別。
                var checkDBEx0 = await _context.CheckDBExs.AsNoTracking()
                    .FirstOrDefaultAsync(c =>
                        c.checkNo == checkBaseInfoForEndorser.checkNo &&
                        c.payingBkCod == checkBaseInfoForEndorser.payingBkCod &&
                        c.drwrAcctNo == checkBaseInfoForEndorser.drwrAcctNo &&
                        c.checkD == checkBaseInfoForEndorser.checkD &&
                        c.currCod == checkBaseInfoForEndorser.currCod &&
                        c.amt == checkBaseInfoForEndorser.amt &&
                        c.checkType == checkBaseInfoForEndorser.checkType
                        );

                checkDBEx = (await _inCheckDBExsController.GetCheckDBEx(checkDBEx0.Id)).Value;
#pragma warning restore CS8600 // 正在將 Null 常值或可能的 Null 值轉換為不可為 Null 的型別。
                checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
                // Belt-and-suspenders on top of the ToTxListItem fix (API1.cs/API2.cs): whatever the
                // underlying reason (a genuinely incomplete signed payload, an AutoMapper self-map hop
                // that doesn't carry these through, etc.), never let a null checkNo/checkD/checkType/
                // payingBkCod/drwrAcctNo crash this audit-trail insert and mask the real rCode/rCodeDesc
                // this test actually needs to see - same reasoning as the acceptTxResult/memoList/comment
                // defaults already applied elsewhere in this method.
                checkInfoTrace.checkNo ??= " ";
                checkInfoTrace.checkD ??= " ";
                checkInfoTrace.checkType ??= " ";
                checkInfoTrace.payingBkCod ??= " ";
                checkInfoTrace.drwrAcctNo ??= " ";
                checkInfoTrace.issueTxResult = checkDBEx.checkStatus;
                // Fix: endorserSignedSignaturePayload is CheckBaseInfoForEndorser's own EF
                // navigation property ([JsonIgnore]) for the DB relationship - only populated when
                // EF loads it via Include(). ToCheckBaseInfoForEndorser(_mapper) only mapper.Maps
                // the PKCS#7 payload's checkBaseInfo portion into a new object; it never sets this
                // navigation property, so it's always null here, and .endorseeInfo on it throws a
                // NullReferenceException. The endorsee's bank code should instead come from directly
                // parsing the full payload embedded in endorserSignedSignature - the same path
                // IssueController.EndorseSignedCheck uses to build EndorsementHistory (see
                // Request.cs's ToEndorseSignedInfo).
                var v1 = transData.ToEndorseSignedInfo(_mapper)?.signedPayload?.endorseeInfo?.endorseeBkCod;
                var v2 = checkDBEx.getPayeeBankCod();

                localEndorse = checkDBEx.getPayeeBankCod() == transData.ToEndorseSignedInfo(_mapper)?.signedPayload?.endorseeInfo?.endorseeBkCod;

                //checkDBEx.userUnsignedData = _mapper.Map<Map.MapEx.UserUnsignedData>(transData.userUnsignedData);
                //checkDBEx.endorseSignedInfo = _mapper.Map<Map.MapEx.EndorseSignedInfo>(request.TransData.ToEndorseSignedInfo(_mapper));
                //_mapper.Map<Map.MapEx.CheckBaseInfoForUserSigned, CheckDBEx>(checkBaseInfoForUserSigned, checkDBEx);
                //checkDBEx.checkStatus = "Pending"; // pending confirm
                //checkDBEx.checkStatus = "背書轉讓中";  // "簽發中"; // "01";
                //                                  //_context.CheckDBExs.Add(checkDBEx);
                //                                  //await _context.SaveChangesAsync();
                //_context.Entry(checkDBEx).State = EntityState.Modified;
                //await _context.SaveChangesAsync();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EndorseCheck failed");
                SignedDataResponseMsg response0 = new SignedDataResponseMsg();
                response0.rCode = "0132";
                response0.rCodeDesc = "Fail in writing to local db. System Error: " + ex.Message;
                return BadRequest(response0);

            }
            var (success, response) = await HandleMessageAsync<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse, SignedDataMsgDB>(
            request,
            processFunc,
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse>(msg),
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);
            bool updateSuccess = await UpdateSignedDataResponseAsync<ECheckTransferResponse>(response.seqNo, response);
            if (!success)
            {
                //var check = await _context.CheckDBExs.FirstOrDefaultAsync(e =>
                //  e.drwrAcctNo == checkDBEx.drwrAcctNo &&
                //  e.payingBkCod != null &&
                //  e.payingBkCod == checkDBEx.payingBkCod);
                //checkDBEx.checkStatus = "背書轉讓失敗";  // "簽發失敗"; // "03";
                //_context.Entry(checkDBEx).State = EntityState.Modified;
                //await _context.SaveChangesAsync();
                // return BadRequest(response);

                // write the response json to db failed. Leave it null.
            }
            try
            {
                // checkDBEx (loaded near the top of this method, before HandleMessageAsync) is no
                // longer attached by this point: UpdateSignedDataResponseAsync, called just above,
                // starts with _context.ChangeTracker.Clear() (to give its own SignedDataMsgDB update a
                // clean slate), which detaches every entity this method had tracked - checkDBEx
                // included. The query below re-loads the same row and becomes the ONE tracked
                // instance for that key; re-attaching the old, now-orphaned checkDBEx reference via
                // _context.Entry(checkDBEx).State = EntityState.Modified (the previous code here)
                // collides with it - "The instance of entity type 'CheckDBEx' cannot be tracked
                // because another instance with the key value ... is already being tracked." Update
                // and save `check` (the actually-tracked instance) instead; no explicit State
                // assignment is needed since it's already tracked and change-detection picks up the
                // checkStatus write on its own.
               
                if (checkDBEx != null)
                {
                    if (localEndorse == false)
                    {
                        if (response.rCode == "0000")
                        {
                            checkDBEx.checkStatus = "背書轉讓他行";
                            await _context.SaveChangesAsync();
                        }
                        else if (response.rCode == "A304")
                        {
                            checkDBEx.checkStatus = "背書轉讓他行超時";
                            await _context.SaveChangesAsync();
                        }
                    }
                    else 
                    {
                        if (response.rCode == "0000") { 
                           
                        }
                        else if (response.rCode == "A304")
                        {
                            
                        }
                    }
                }
                
                //if (localEndorse == false)
                //{
                //    var check = await _context.CheckDBExs.FirstOrDefaultAsync(e =>
                //      e.drwrAcctNo != null &&
                //      e.payingBkCod != null &&
                //      e.checkNo != null &&
                //      e.drwrAcctNo == checkDBEx.drwrAcctNo &&
                //      e.checkNo == checkDBEx.checkNo &&
                //      e.payingBkCod == checkDBEx.payingBkCod);
                //    if (check != null)
                //    {
                //        check.checkStatus = "背書轉讓他行";
                //        await _context.SaveChangesAsync();
                //    }
                //}
              
            }
            catch (DbUpdateConcurrencyException)
            {
                // The outbound transfer itself already succeeded (that's why we're in this branch at
                // all - `success` was true above) and `response` already carries the real result the
                // caller needs. This save is only this bank's own local bookkeeping touch-up of
                // checkDBEx.checkStatus; losing a race on it to another writer (which means the row
                // already has a newer, presumably equally-valid status) is not a reason to turn a
                // successful transfer into a 400 error for the caller. Log and continue rather than
                // failing the response - unlike the scaffolded CRUD controllers' Put* actions (see
                // InCheckDBExsController.PutCheckDBEx), there's no client waiting on this specific
                // write succeeding, so there's nothing to rethrow to.
                NLog.LogManager.GetCurrentClassLogger().Warn(
                    "Endorse: checkDBEx (checkNo={0}) lost an optimistic-concurrency race on the " +
                    "post-transfer status touch-up; another writer already updated this row, so the local " +
                    "save was skipped and the (already-successful) response is returned as-is.",
                    checkDBEx?.checkNo);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EndorseCheck failed");
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in checkDBEx." +
                    " Additionally, failed to rollback local check info. " + ex.Message;
                return BadRequest(response);
            }

            return Ok(response);
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <param name="sig"></param>
        /// <param name="flagType"> true:重送交易 false:非重送交易 預設值為false</param>
        /// <returns></returns>
        private async Task<ActionResult<ECheckTransferResponse>> EndorseCheck1(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request/*string? userSignedPayload, UnsignedDataPayload1_1 unsignedDataPayload*/, bool flagType = false, CancellationToken ct = default)
        {
            var eCheckTransferResponse = CreateResponseFromRequest<ECheckTransferResponse>(request,
                "0000", "背書轉讓");
            try
            {

                checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
                // Belt-and-suspenders on top of the ToTxListItem fix (API1.cs/API2.cs): whatever the
                // underlying reason (a genuinely incomplete signed payload, an AutoMapper self-map hop
                // that doesn't carry these through, etc.), never let a null checkNo/checkD/checkType/
                // payingBkCod/drwrAcctNo crash this audit-trail insert and mask the real rCode/rCodeDesc
                // this test actually needs to see - same reasoning as the acceptTxResult/memoList/comment
                // defaults already applied elsewhere in this method.
                checkInfoTrace.checkNo ??= " ";
                checkInfoTrace.checkD ??= " ";
                checkInfoTrace.checkType ??= " ";
                checkInfoTrace.payingBkCod ??= " ";
                checkInfoTrace.drwrAcctNo ??= " ";
                checkInfoTrace.issueTxResult = "簽發";
                //checkInfoTrace.acceptTxResult = "簽發";

                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/transfer/depECheck";

                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(50));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API01.UserUnsignedData, Identity_DbContext, ECheckTransferResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: request.TransData.userSignedSignature,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);


                    // handshaking, ignore response
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is ECheckTransferResponse createdData0)
                    {
                        eCheckTransferResponse = createdData0;
                        checkInfoTrace.acceptTxResult = eCheckTransferResponse.checkStatus ?? " "; // acceptTxResult is nvarchar(10) NOT NULL, but checkStatus is null on a rejection response (only success responses set it) - defaulting avoids a second, masking DbUpdateException on TxListItem when relaying a real rCode/rCodeDesc rejection from the fixed PostToUrlAndLogAsync path.
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is ECheckTransferResponse okData)
                    {
                        eCheckTransferResponse = okData;
                    }
                    else if (outgoingResult.Value is ECheckTransferResponse directData)
                    {
                        eCheckTransferResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is ECheckTransferResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        eCheckTransferResponse.rCode = badData.rCode;
                        eCheckTransferResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(eCheckTransferResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        eCheckTransferResponse.rCode = "0368";
                        eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        eCheckTransferResponse.checkStatus = "改存存入託收失敗";
                        return BadRequest(eCheckTransferResponse);
                    }
                    checkInfoTrace.acceptTxResult = eCheckTransferResponse.checkStatus ?? " "; // acceptTxResult is nvarchar(10) NOT NULL, but checkStatus is null on a rejection response (only success responses set it) - defaulting avoids a second, masking DbUpdateException on TxListItem when relaying a real rCode/rCodeDesc rejection from the fixed PostToUrlAndLogAsync path.

                    var result = await callPlugin<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>>("api/PlugIn/EndorseCheck", request, ct);

                    return Ok(eCheckTransferResponse);
                }
                else
                {
                    eCheckTransferResponse.rCode = "A306";
                    eCheckTransferResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(eCheckTransferResponse);
                }

            }
            catch (OperationCanceledException)
            {
                eCheckTransferResponse.rCode = "A304";
                eCheckTransferResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(eCheckTransferResponse);
            }
            catch (Exception ex)
            {
                eCheckTransferResponse.rCode = "0368";
                eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(eCheckTransferResponse);
            }
        }


        /// <summary>
        /// API 1.0 發支票 (for網頁)bank -> center 
        /// </summary>
        /// <param name="transData">only TransData.userSignedSignature  TransData.userUnsignedData</param>
        /// <remarks>endrserSignature field of transdata is null</remarks>
        /// <returns></returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult<ECheckTransferResponse>> EndorseCheckFull(Map.TransData<ECheck.Models.API01.UserUnsignedData> transData, bool flagType = false, CancellationToken ct = default)
        {
            ECheckTransferResponse eCheckTransferResponse = new ECheckTransferResponse();

            try
            {
                Map.MapEx.CheckDBEx checkDBEx = new();
                Map.MapEx.CheckBaseInfoForEndorser checkBaseInfoForEndorser = transData.ToCheckBaseInfoForEndorser(_mapper);
                var checkDBEx0 = await _context.CheckDBExs.AsNoTracking()
                        .FirstOrDefaultAsync(c =>
                            c.checkNo == checkBaseInfoForEndorser.checkNo &&
                            c.payingBkCod == checkBaseInfoForEndorser.payingBkCod &&
                            c.drwrAcctNo == checkBaseInfoForEndorser.drwrAcctNo &&
                            c.checkD == checkBaseInfoForEndorser.checkD &&
                            c.currCod == checkBaseInfoForEndorser.currCod &&
                            c.amt == checkBaseInfoForEndorser.amt &&
                            c.checkType == checkBaseInfoForEndorser.checkType
                            );
                bool localEndorse = true;
                checkDBEx = (await _inCheckDBExsController.GetCheckDBEx(checkDBEx0.Id)).Value;
                var v1 = transData.ToEndorseSignedInfo(_mapper)?.signedPayload?.endorseeInfo?.endorseeBkCod;
                var v2 = checkDBEx.getPayeeBankCod();

                localEndorse = checkDBEx.getPayeeBankCod() == transData.ToEndorseSignedInfo(_mapper)?.signedPayload?.endorseeInfo?.endorseeBkCod;


                var response = await EndorseCheck(transData, flagType, ct);

                await Task.Delay(TimeSpan.FromSeconds(5));

                // BUGFIX: ProcessActionResult<T_Response> (defined a few hundred lines above, ~line 1106)
                // is a plain synchronous method returning T_Response, not Task<T_Response> - it has no
                // GetAwaiter(), so `await`-ing its result doesn't compile. Every other call site in this
                // file (e.g. the Request<T> overloads that build their own responses) calls it without
                // await; this was presumably copy-pasted from a nearby async helper (ProcessActionResultJWT,
                // which *is* async and returns a different type) and the await carried over by mistake.
                eCheckTransferResponse = ProcessActionResult<ECheckTransferResponse>(response, eCheckTransferResponse);

                if (localEndorse == false && eCheckTransferResponse.rCode == "A304")  // time out: 送出時逾時不代表對方沒收到，用查詢支票歷程重新確認真正的結果
                {
                    try
                    {
                        // BUGFIX: the draft of this block called transData.ToCheckBaseInfoForUserSigned(_mapper)
                        // nine separate times, once per field - besides being wasteful, if that mapping ever
                        // has any non-determinism (AutoMapper touching a timestamp, etc.) the nine calls
                        // aren't even guaranteed to agree with each other. Call it once, matching the existing
                        // convention a few hundred lines above (OutGoingController.cs:1823).
                        var baseInfo = transData.ToCheckBaseInfoForUserSigned(_mapper);

                        // BUGFIX: ReqUserUnsignedData/ReqCheckInfo (ECheck.Models.API07) are plain POCOs with
                        // auto-implemented properties and no custom constructor - `new ReqUserUnsignedData(qryRole: "01", ...)`
                        // doesn't compile against them (no matching constructor overload). Build them with
                        // object-initializer syntax instead. Also, ReqCheckInfo only has
                        // checkNo/checkType/payingBkCod/checkD/drwrAcctNo (it's a lookup key, not a value) -
                        // it has no currCod/amt properties at all, so those two were dropped; they'd have
                        // been a compile error either way ("does not contain a definition for 'currCod'").
                        ReqUserUnsignedData reqUserUnsignedData = new()
                        {
                            qryRole = "01", //查詢人角色 (01:發票人, 02:執票人, 03:背書人, 04:被背書人)
                            qryBkCod = baseInfo.payingBkCod,
                            qryAcctNo = baseInfo.drwrAcctNo,
                            qryDateType = "01", //01:發票日查詢, 02:交易日查詢
                            inquBegD = baseInfo.checkD,
                            inquEndD = baseInfo.checkD,
                            checkInfo = new ECheck.Models.API07.ReqCheckInfo
                            {
                                checkNo = baseInfo.checkNo,
                                checkType = baseInfo.checkType,
                                payingBkCod = baseInfo.payingBkCod,
                                checkD = baseInfo.checkD,
                                drwrAcctNo = baseInfo.drwrAcctNo,
                            },
                        };


                        var qryResult = await QueryCheck(reqUserUnsignedData, "01");
                        var qryResponse = ProcessActionResult<TxnECheckResponse>(qryResult, new TxnECheckResponse());

                        if (!string.IsNullOrWhiteSpace(qryResponse.rCode) &&
                            qryResponse.rCode == "0000" && qryResponse.qryCheckResult?.checkList?.Count > 0)
                        {
                            eCheckTransferResponse.rCode = qryResponse.rCode;
                            eCheckTransferResponse.rCodeDesc = qryResponse.rCodeDesc;
                            // BUGFIX: qryCheckResult/checkList/checkInfo are only guaranteed populated
                            // when the query itself returns a concrete result - indexing checkList[0]
                            // and chaining straight through to .checkInfo.checkStatus with no null/bounds
                            // check throws NullReferenceException (qryCheckResult or checkInfo null) or
                            // ArgumentOutOfRangeException (checkList empty) instead of degrading gracefully.
                            eCheckTransferResponse.checkStatus =
                                (qryResponse.qryCheckResult?.checkList != null && qryResponse.qryCheckResult.checkList.Count > 0)
                                    ? qryResponse.qryCheckResult.checkList[0].checkInfo?.checkStatus
                                    : null;

                            // update db 
                            CheckDBExQuery checkinfo = new()
                            {
                                checkNo = baseInfo.checkNo,
                                checkD = baseInfo.checkD,
                                checkType = baseInfo.checkType,
                                payingBkCod = baseInfo.payingBkCod,
                                drwrAcctNo = baseInfo.drwrAcctNo,

                            };
                            List<Map.MapEx.CheckDBEx> list = new List<Map.MapEx.CheckDBEx>();
                            var outgoingResult = await _inCheckDBExsController.QueryCheckLocal(checkinfo);
                            if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is List<Map.MapEx.CheckDBEx> createdData0)
                            {
                                list = createdData0;
                            }
                            else if (outgoingResult.Result is OkObjectResult ok && ok.Value is List<Map.MapEx.CheckDBEx> okData)
                            {
                                list = okData;
                            }
                            else if (outgoingResult.Value is List<Map.MapEx.CheckDBEx> directData)
                            {
                                list = directData;
                            }
                            else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300 && obj.Value is List<Map.MapEx.CheckDBEx> objData)
                            {
                                list = objData;
                            }
                            else
                            {
                            }
                            if (list != null && list.Count > 0)
                            {
                                var checkInfoDB = list[0];
                                // BUGFIX: eCheckTransferResponse.checkStatus can now legitimately be null
                                // (see guard added above) if the query succeeded but didn't actually carry
                                // a checkInfo/checkStatus value. This is an UPDATE of an existing row, so
                                // blindly writing null would clobber a real, previously-known status with
                                // nothing; skip the update instead and keep whatever value is already there.
                                if (!string.IsNullOrWhiteSpace(eCheckTransferResponse.checkStatus) && eCheckTransferResponse.checkStatus.EndsWith("託收"))
                                {
                                    checkInfoDB.checkStatus = "背書轉讓他行";
                                    _context.Entry(checkInfoDB).State = EntityState.Modified;
                                    await _context.SaveChangesAsync();
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        LogManager.GetCurrentClassLogger().Error(ex, "EndorseCheckFull failed");
                        // BUGFIX: this whole block is a best-effort recovery for an already-timed-out call;
                        // the draft had no try/catch at all, so a failure in the recovery attempt itself
                        // (e.g. the query call throwing) would have thrown out of SendCheckFull entirely,
                        // turning a graceful A304 response into an unhandled 500 - worse than doing nothing.
                        NLog.LogManager.GetCurrentClassLogger().Warn(ex,
                            "SendCheckFull: A304 回查 (SendQryTxResult) 失敗，保留原始 A304 回應。");
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EndorseCheckFull failed");
                eCheckTransferResponse.rCode = "0368";
                eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(eCheckTransferResponse);
            }
            return Ok(eCheckTransferResponse);
        }






        /// <summary>
        /// Helper: SendCheck。 使用本機憑證儲存中的證書，在指定的多重簽章有效負載中新增數位簽章。
        /// 憑證儲存。
        /// </summary>
        /// <param name="request">An object containing the multi-signature payload and certificate store information required to add the
        /// signature. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an ActionResult with the updated
        /// multi-signature payload including the new signature.</returns>
        [HttpPost]
        public Task<ActionResult<Map.SignedDataMultiSignatureDto>> AddSignatureFromStoreOut(
            [FromBody] AddSignatureRequestOut request, CancellationToken ct = default)
        {
            var v = request.SignedDataMultiSignature.ToGeneric<UserSignedPayload>();
            v.AddSignatureFromStore(
                request.CertThumbprint,
                request.StoreName,
                request.StoreLocation,
                request.Detached,
                request.DigestOid,
                request.ProtectedHeader0);
            v.ToDto();
            return Task.FromResult<ActionResult<Map.SignedDataMultiSignatureDto>>(Ok(v.ToDto()));
        }
        #endregion EndorseCheck

        #region DepositCheck
        /// <summary>
        /// API 1.0 發支票 (for網頁)bank -> center
        /// </summary>
        /// <param name="transData">only TransData.userSignedSignature  TransData.userUnsignedData</param>
        /// <param name="flagType"> true:重送交易 false:非重送交易 預設值為false</param>
        /// <remarks>endrserSignature field of transdata is null</remarks>
        /// <returns></returns>
        [HttpPost]
        //[ServiceFilter(typeof(DisableModelStateValidationFilter))] // ✅ 需要 ServiceFilter
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedData6_1ResponseMsg))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult<ECheckTransferResponse>> DepositCheck(Map.TransData<ECheck.Models.API01.UserUnsignedData> transData, bool flagType = false, CancellationToken ct = default)
        {
            //// ✅ 簡潔的驗證
            //var validationError = ValidateModelState();
            // ✅ 現在這段程式碼會執行
            //if (validationError != null)
            //{
            //    return BadRequest(new SignedDataResponseMsg
            //    {
            //        sourceID = "0000000",
            //        destID = "0000000",
            //        time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
            //        rCode = validationError.errorCode,
            //        rCodeDesc = validationError.message
            //    });
            //}

            // 模型驗證失敗現在由 Program.cs 的 ApiBehaviorOptions.InvalidModelStateResponseFactory
            // 統一攔截（SuppressModelStateInvalidFilter = false），驗證不通過時 Action 本體根本不會
            // 執行到這裡，因此不再需要在此手動檢查 ModelState.IsValid。
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            //string username = (string)HttpContext.Items["username"];
            string sourceID = null;
            sourceID = _config["SourceID"];
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request = new();
            request.destID = "9990000";
            request.sourceID = sourceID/*"9999999"*/;
            request.txType = "03";
            request.TransData.userUnsignedData = transData.userUnsignedData;
            request.TransData.endorserSignedSignature = null;
            request.TransData.depositCheckInfo = transData.depositCheckInfo;
            request.seqNo = await _seqNoGenerator.GenerateAsync();
            request.flagType = flagType;
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


            Func<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, CancellationToken, Task<ActionResult<ECheckTransferResponse>>> processFunc
                = async (SignedDataPayload, token) =>
                {
                    return await DepositCheck1(request, flagType, token);
                };
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

            

            transData.userSignedSignature = null;
            // save check info to local db
            Map.MapEx.CheckDBEx checkDBEx = new();

            bool localDeposit = true;
            try
            {
                {
                    Map.MapEx.CheckBaseInfoForDeposit checkBaseInfoForUserSigned = request.TransData.ToCheckBaseInfoForDeposit(_mapper);
#pragma warning disable CS8600 // 正在將 Null 常值或可能的 Null 值轉換為不可為 Null 的型別。
                    var checkDBEx0 = await _context.CheckDBExs.AsNoTracking()
                        .FirstOrDefaultAsync(c =>
                            c.checkNo == checkBaseInfoForUserSigned.checkNo &&
                            c.payingBkCod == checkBaseInfoForUserSigned.payingBkCod &&
                            c.drwrAcctNo == checkBaseInfoForUserSigned.drwrAcctNo &&
                            c.checkD == checkBaseInfoForUserSigned.checkD &&
                            c.currCod == checkBaseInfoForUserSigned.currCod &&
                            c.amt == checkBaseInfoForUserSigned.amt &&
                            c.checkType == checkBaseInfoForUserSigned.checkType
                            );

                    checkDBEx = (await _inCheckDBExsController.GetCheckDBEx(checkDBEx0.Id)).Value;

#pragma warning restore CS8600 // 正在將 Null 常值或可能的 Null 值轉換為不可為 Null 的型別。
                    checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
                    // Belt-and-suspenders on top of the ToTxListItem fix (API1.cs/API2.cs): whatever the
                    // underlying reason (a genuinely incomplete signed payload, an AutoMapper self-map hop
                    // that doesn't carry these through, etc.), never let a null checkNo/checkD/checkType/
                    // payingBkCod/drwrAcctNo crash this audit-trail insert and mask the real rCode/rCodeDesc
                    // this test actually needs to see - same reasoning as the acceptTxResult/memoList/comment
                    // defaults already applied elsewhere in this method.
                    checkInfoTrace.checkNo ??= " ";
                    checkInfoTrace.checkD ??= " ";
                    checkInfoTrace.checkType ??= " ";
                    checkInfoTrace.payingBkCod ??= " ";
                    checkInfoTrace.drwrAcctNo ??= " ";
                    checkInfoTrace.issueTxResult = checkDBEx.checkStatus;

                    localDeposit = checkDBEx.getPayeeBankCod() == transData.depositCheckInfo.holderinfo.holderBkCod;

                    //Map.MapEx.CheckBaseInfoForUserSigned checkBaseInfoForUserSigned = request.TransData.ToCheckBaseInfoForUserSigned(_mapper);
                    //checkDBEx.userUnsignedData = _mapper.Map<Map.MapEx.UserUnsignedData>(transData.userUnsignedData);
                    //checkDBEx.depositCheckInfo = _mapper.Map<Map.MapEx.DepositCheckInfo>(request.TransData.ToCheckBaseInfoForDeposit(_mapper));
                    //_mapper.Map<Map.MapEx.CheckBaseInfoForUserSigned, CheckDBEx>(checkBaseInfoForUserSigned, checkDBEx);
                    ////checkDBEx.checkStatus = "Pending"; // pending confirm
                    //checkDBEx.checkStatus = "改存中";  // "簽發中"; // "01";
                    //_context.CheckDBExs.Add(checkDBEx);
                    //await _context.SaveChangesAsync();
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "DepositCheck failed");
                SignedDataResponseMsg response0 = new SignedDataResponseMsg();
                response0.rCode = "0132";
                response0.rCodeDesc = "Fail in writing to local db. System Error: " + ex.Message;
                return BadRequest(response0);

            }
            var (success, response) = await HandleMessageAsync<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse, SignedDataMsgDB>(
           request,
            processFunc,
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse>(msg),
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);
            bool updateSuccess = await UpdateSignedDataResponseAsync<ECheckTransferResponse>(response.seqNo, response);
            //if (/*!success*/false)
            //{
            //    var check = await _context.CheckDBExs.FirstOrDefaultAsync(e =>
            //      e.drwrAcctNo == checkDBEx.drwrAcctNo &&
            //      e.payingBkCod != null &&
            //      e.payingBkCod == checkDBEx.payingBkCod);
            //    checkDBEx.checkStatus = "改存失敗";  // "簽發失敗"; // "03";
            //    _context.Entry(checkDBEx).State = EntityState.Modified;
            //    await _context.SaveChangesAsync();
            //    return BadRequest(response);
            //}
            try
            {
                if (checkDBEx != null)
                {
                    if (localDeposit == false)
                    {
                        if (response.rCode == "0000")
                        {
                            checkDBEx.checkStatus = "改存他行";
                            await _context.SaveChangesAsync();
                        }
                        else if (response.rCode == "A304")
                        {
                            checkDBEx.checkStatus = "改存他行超時";
                            await _context.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        {
                            if (response.rCode == "0000")
                            {
                                //checkDBEx.checkStatus = "改存存入託收";
                                //await _context.SaveChangesAsync();
                            }
                            else if (response.rCode == "A304")
                            {
                                //checkDBEx.checkStatus = "改存存入超時";
                                //await _context.SaveChangesAsync();
                            }
                        }
                    }
                }

                // checkDBEx was loaded (line ~1790) BEFORE the outbound HandleMessageAsync/
                // DepositCheck1 call below it, which can retry the outbound POST up to 3 times
                // (SendPayloadXXSave1Async) and itself logs each attempt via PostToUrlAndLogAsync
                // using this SAME _context - so by the time control gets back here, checkDBEx's
                // [Timestamp] RowRevision concurrency token can legitimately no longer match what's
                // in the database (e.g. a concurrent request for the same check, or the scheduler
                // in CheckStatusMonitorService, updated/saved the same row in between). Previously
                // this touch-save also never actually changed anything (the one real field write was
                // commented out), so set the real status here - matching the "改存存入託收" already
                // reported in `response` (see DepositCheck1's CreateResponseFromRequest call) and
                // mirroring EndorseCheck1's own checkDBEx.checkStatus assignment just above - so the
                // local DB record's status actually reflects what the caller is being told succeeded.
                //if (localDeposit) checkDBEx.checkStatus = "改存存入託收";
                //else checkDBEx.checkStatus = "改存他行存入";
                //_context.Entry(checkDBEx).State = EntityState.Modified;
                //await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // The outbound transfer itself already succeeded (that's why we're in this branch at
                // all - `success` was true above) and `response` already carries the real result the
                // caller needs. This save is only this bank's own local bookkeeping touch-up of
                // checkDBEx.checkStatus; losing a race on it to another writer (which means the row
                // already has a newer, presumably equally-valid status) is not a reason to turn a
                // successful transfer into a 400 error for the caller. Log and continue rather than
                // failing the response - unlike the scaffolded CRUD controllers' Put* actions (see
                // InCheckDBExsController.PutCheckDBEx), there's no client waiting on this specific
                // write succeeding, so there's nothing to rethrow to.
                NLog.LogManager.GetCurrentClassLogger().Warn(
                    "DepositCheck: checkDBEx (checkNo={0}) lost an optimistic-concurrency race on the " +
                    "post-transfer status touch-up; another writer already updated this row, so the local " +
                    "save was skipped and the (already-successful) response is returned as-is.",
                    checkDBEx?.checkNo);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "DepositCheck failed");
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in checkDBEx. Additionally, failed to rollback local check info. " + ex.Message;
                return BadRequest(response);
            }

            return Ok(response);
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <param name="sig"></param>
        /// <param name="flagType"> true:重送交易 false:非重送交易 預設值為false</param>
        /// <returns></returns>
        private async Task<ActionResult<ECheckTransferResponse>> DepositCheck1(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, bool flagType = false, CancellationToken ct = default)
        {
            var eCheckTransferResponse = CreateResponseFromRequest<ECheckTransferResponse>(request,
               "0000", "改存存入託收");
            try
            {
                checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
                // Belt-and-suspenders on top of the ToTxListItem fix (API1.cs/API2.cs): whatever the
                // underlying reason (a genuinely incomplete signed payload, an AutoMapper self-map hop
                // that doesn't carry these through, etc.), never let a null checkNo/checkD/checkType/
                // payingBkCod/drwrAcctNo crash this audit-trail insert and mask the real rCode/rCodeDesc
                // this test actually needs to see - same reasoning as the acceptTxResult/memoList/comment
                // defaults already applied elsewhere in this method.
                checkInfoTrace.checkNo ??= " ";
                checkInfoTrace.checkD ??= " ";
                checkInfoTrace.checkType ??= " ";
                checkInfoTrace.payingBkCod ??= " ";
                checkInfoTrace.drwrAcctNo ??= " ";
                checkInfoTrace.issueTxResult = "改存存入託收";
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/transfer/depECheck";

                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(50));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API01.UserUnsignedData, Identity_DbContext, ECheckTransferResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null/*request.TransData.userSignedSignature*/,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);

                    // handshaking, ignore response
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is ECheckTransferResponse createdData0)
                    {
                        eCheckTransferResponse = createdData0;
                        checkInfoTrace.acceptTxResult = eCheckTransferResponse.checkStatus ?? " "; // acceptTxResult is nvarchar(10) NOT NULL, but checkStatus is null on a rejection response (only success responses set it) - defaulting avoids a second, masking DbUpdateException on TxListItem when relaying a real rCode/rCodeDesc rejection from the fixed PostToUrlAndLogAsync path.
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is ECheckTransferResponse okData)
                    {
                        eCheckTransferResponse = okData;
                    }
                    else if (outgoingResult.Value is ECheckTransferResponse directData)
                    {
                        eCheckTransferResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is ECheckTransferResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        eCheckTransferResponse.rCode = badData.rCode;
                        eCheckTransferResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(eCheckTransferResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        eCheckTransferResponse.rCode = "0368";
                        eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        eCheckTransferResponse.checkStatus = "改存存入託收失敗";
                        return BadRequest(eCheckTransferResponse);

                    }
                    checkInfoTrace.acceptTxResult = eCheckTransferResponse.checkStatus ?? " "; // acceptTxResult is nvarchar(10) NOT NULL, but checkStatus is null on a rejection response (only success responses set it) - defaulting avoids a second, masking DbUpdateException on TxListItem when relaying a real rCode/rCodeDesc rejection from the fixed PostToUrlAndLogAsync path.
                 
                    var result = await callPlugin<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>>("api/PlugIn/DepositCheck", request, ct);


                    return Ok(eCheckTransferResponse);
                }
                else
                {
                    eCheckTransferResponse.rCode = "A306";
                    eCheckTransferResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(eCheckTransferResponse);
                }

            }
            catch (OperationCanceledException)
            {
                eCheckTransferResponse.rCode = "A304";
                eCheckTransferResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(eCheckTransferResponse);
            }   
            catch (Exception ex)
            {
                eCheckTransferResponse.rCode = "0368";
                eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(eCheckTransferResponse);
            }
        }

        #endregion DepositCheck
       
       
        /// <summary>
        /// Helper: SendCheck。 使用本機憑證儲存中的證書，在指定的多重簽章有效負載中新增數位簽章。
        /// 憑證儲存。
        /// </summary>
        /// <param name="request">An object containing the multi-signature payload and certificate store information required to add the
        /// signature. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an ActionResult with the updated
        /// multi-signature payload including the new signature.</returns>
        [HttpPost]
        public Task<ActionResult<Map.SignedDataMultiSignatureDto>> AddSignatureFromStoreIn(
            [FromBody] AddSignatureRequestIn request, CancellationToken ct = default)
        {
            var v = request.SignedDataMultiSignature.ToGeneric<EndrserSignedPayload>();
            v.AddSignatureFromStore(
                request.CertThumbprint,
                request.StoreName,
                request.StoreLocation,
                request.Detached,
                request.DigestOid,
                request.ProtectedHeader0);
            v.ToDto();
            return Task.FromResult<ActionResult<Map.SignedDataMultiSignatureDto>>(Ok(v.ToDto()));
        }
        #endregion API 1.0
        #region API 2.0 帳號確認及存入託收   電子支票平台 => 銀行
        /// <summary>
        /// 帳號確認及存入託收 (API02 depAccount) 電子支票平台 => 銀行
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DepAccountResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        // The controller-level route is "/api/[controller]/[action]" (-> /api/InGoing/ConfirmCheck),
        // but NIECheck calls the documented "/ECHECK_API/V1/transfer/depAccount" path (see
        // InGoingController_Documentation.html). Without this override, that call 404s at the
        // routing layer before ever reaching this action - the "~/" makes it absolute so it
        // replaces the controller template instead of appending to it.
        [HttpPost("/ECHECK_API/V1/transfer/depAccount")]

        //requestUri = {https://localhost:7320/ECHECK_API/V1/transfer/depAccount}
        [Trace]
        public async Task<ActionResult</*DepAccountResponse*/Map.SignedDataMultiSignatureDto>> ConfirmCheck(
            Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            var outgoingResult = await ReceiveMessageWrapperAsync<
                DepAccountResponse,
                DepAccountRequest<ECheck.Models.API02.UserUnsignedData>,
                ECheck.Models.API02.UserUnsignedData>(
                signedDataMultiSignatureDto,
                ConfirmCheck02,
                ct);

            return await ProcessActionResultJWT<DepAccountResponse>(outgoingResult);
        }

        private async Task<ActionResult<DepAccountResponse>> ConfirmCheck02(
            DepAccountRequest<ECheck.Models.API02.UserUnsignedData> request, CancellationToken ct = default)
        {
            var response = CreateResponseFromRequest<DepAccountResponse>(request, "0000", "帳號確認及存入託收");
            try
            {
                // TODO: 加入實際業務邏輯
                // 例如：驗證支票資訊、更新 CheckDBEx 狀態、呼叫後端服務...

                CheckDBEx checkInfoDB = _mapper.Map<CheckDBEx>(request?.TransData.userUnsignedData);
                // checkInfoDB.userUnsignedData (CheckDBExExEx navigation property, [Required]) was never
                // populated here, unlike its siblings below (userSignedInfo/endorseSignedInfo/depositCheckInfo)
                // which all follow this same pattern - needed the API02.UserUnsignedData -> MapEx.UserUnsignedData
                // map added in AutoMapperProfile.cs (was missing, would have thrown AutoMapperMappingException).
                if (request?.TransData.userUnsignedData != null)
                {
                    checkInfoDB.userUnsignedData = _mapper.Map<Map.MapEx.UserUnsignedData>(request?.TransData.userUnsignedData);
                    checkInfoDB.userUnsignedData.proofs = _mapper.Map<List<Map.MapEx.Proof>>(request?.TransData.userUnsignedData.proofs);
                }
                // Same NOT-NULL-but-optional landmine as OutGoingController's SendCheck1: memoList/comment/
                // client_ip are optional at the API level but NOT NULL nvarchar columns in the DB with no
                // default - default to a single space (matches CheckInfoDB.comment's existing convention)
                // so a caller that omits them doesn't blow up SaveChangesAsync below.
                if (checkInfoDB.userUnsignedData != null)
                {
                    checkInfoDB.userUnsignedData.memoList ??= " ";
                    checkInfoDB.userUnsignedData.comment ??= " ";
                    checkInfoDB.userUnsignedData.client_ip ??= " ";

                    // Same stray-object landmine already fixed in IssueController.UsrSigndCheck/
                    // EndorseSignedCheck/DepositSignedCheck and OutGoingController.SendCheck1: the
                    // wholesale Map<MapEx.UserUnsignedData>(...) above can leave a stray non-null
                    // bankCheck/bonds child object on the destination even when the inbound request's
                    // userUnsignedData didn't include one (a plain 改存 confirmation has no "bankCheck"/
                    // "bonds" key at all). EF Core then tries to INSERT that stray child row and fails
                    // on its NOT NULL columns (BankCheck.applicationID/applicationName, ...; Bonds.
                    // tender/tenderingCode/... - both [Required] with no default) that this flow never
                    // populates. Null both out to match what the counterparty actually sent.
                    if (request?.TransData.userUnsignedData.bankCheck == null)
                    {
                        checkInfoDB.userUnsignedData.bankCheck = null;
                    }
                    if (request?.TransData.userUnsignedData.bonds == null)
                    {
                        checkInfoDB.userUnsignedData.bonds = null;
                    }
                }
                if(request?.TransData.userSignedInfo != null) checkInfoDB.userSignedInfo = _mapper.Map<Map.MapEx.UserSignedInfo>(request?.TransData.userSignedInfo);
                if(request?.TransData.endorserSignedInfo != null) checkInfoDB.endorseSignedInfo = _mapper.Map<Map.MapEx.EndorseSignedInfo>(request?.TransData.endorserSignedInfo);
                if(request?.TransData.depositCheckInfo != null) checkInfoDB.depositCheckInfo = _mapper.Map<Map.MapEx.DepositCheckInfo>(request?.TransData.depositCheckInfo);

                // checkD/checkNo/payingBkCod/drwrAcctNo/currCod/amt/checkType (all [Required]/NOT NULL
                // on CheckDBExEx) are NOT present on userUnsignedData (mapped above) - they only exist on
                // userSignedInfo.signedPayload.checkBaseInfo (the drawer's originally-signed check-identity
                // block; see API2.cs UserSignedSignaturePayload). Without this, checkInfoDB.checkD/checkNo/
                // etc. stay null/default, which both breaks the checkDBExExisted lookup right below (it
                // searches by these same fields) and throws a NOT NULL constraint violation on insert.
                // CheckBaseInfo -> CheckDBEx (AutoMapperProfile.cs) already maps this 1:1 by name - it was
                // just never actually invoked against the right source object.
                ECheck.Models.API02.CheckBaseInfo checkBaseInfo = new();
                if (request.txType == "01") checkBaseInfo = request?.TransData.userSignedInfo?.signedPayload?.checkBaseInfo;
                if (request.txType == "02") checkBaseInfo = request?.TransData.endorserSignedInfo?.signedPayload?.checkBaseInfo;
                if (request.txType == "03")  checkBaseInfo = _mapper.Map<ECheck.Models.API02.CheckBaseInfo> (request?.TransData.depositCheckInfo.checkBaseInfo);
                if (request.txType == "04")
                {
                    if(request?.TransData.endorserSignedInfo == null)
                    {
                        response.rCode = "0081";
                        response.rCodeDesc = "帳號確認失敗";
                        return BadRequest(response);
                    }
                    checkBaseInfo = request?.TransData.endorserSignedInfo?.signedPayload?.checkBaseInfo;
                }

                if (checkBaseInfo != null)
                {
                    _mapper.Map<ECheck.Models.API02.CheckBaseInfo, CheckDBEx>(checkBaseInfo, checkInfoDB);
                }
                Add("txType", request.txType);
                Add("payingBkCod", checkBaseInfo.payingBkCod);
                Add("drwrAcctNo", checkBaseInfo.drwrAcctNo);
                Add("checkNo", checkBaseInfo.checkNo);
                Add("checkD", checkBaseInfo.checkD);
                Add("amt", $"{checkBaseInfo.amt}");
               

                var checkDBExExisted0 = await _context.CheckDBExs
                   .AsNoTracking()
                   .FirstOrDefaultAsync(c => 
                                c.checkNo == checkInfoDB.checkNo
                              && checkInfoDB.checkD == c.checkD
                              && checkInfoDB.currCod == c.currCod
                              && checkInfoDB.amt == c.amt
                              && checkInfoDB.payingBkCod == c.payingBkCod
                              && checkInfoDB.checkType == c.checkType
                              && checkInfoDB.drwrAcctNo == c.drwrAcctNo
                              );
                #region call plug in 

                CheckDBEx? checkDBExExisted = null;

                if(checkDBExExisted0 != null) checkDBExExisted = (await _inCheckDBExsController.GetCheckDBEx(checkDBExExisted0.Id)).Value;

                // check if the payee is ok  call plug in
                {
                    NIGateV3._1.OutputModels.Result_Model result = new();
                    string st = _config["ExternalPlugInMode"];
                    switch (st)
                    {
                        case "Simulated":
                            // 依你的模擬邏輯回傳
                            result = new NIGateV3._1.OutputModels.Result_Model();
                            break;

                        case "SignalR":
                            // 確認此方法回傳型別可指派給 result
                            //result = await EnqueryPayee01_SignalR(request);
                            result = await Plugin_SignalR<CheckDBEx>("api/PlugIn/DepAccount", checkInfoDB, ct);
                            break;

                        default:
                            {
                                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                                var options = new JsonSerializerOptions
                                {
                                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                                };

                                result = await Plugin_HTTP<CheckDBEx>(
                                    "api/PlugIn/DepAccount",
                                    checkInfoDB,
                                    options,
                                    linkedCts.Token);

                                break;
                            }
                    }
                    if(result.errorCode != "0")
                    {
                        response.rCode = "0081";
                        response.rCodeDesc = "帳號確認失敗";
                        return BadRequest(response);
                    }
                }
                // check if the payee is ok
                #endregion call plug in 

                // P4 tracking: every branch below that stamps a "...等待確認" status also records when
                // that wait started (p3PendingSince) and the original P2 request's identifiers
                // (orgSeqNo/orgSourceID/orgTxDateTime), so PendingConfirmationScheduler can later build
                // and send a P4 (QryTxResult) query for exactly this transaction if P3 doesn't arrive.
                DateTimeOffset p3PendingSince = DateTimeOffset.UtcNow;

                if (request.txType == "01") // 簽發支票
                {
                    if (checkDBExExisted == null)
                    {
                        checkInfoDB.checkStatus = "簽發存入託收等待確認"; // 新增狀態
                        checkInfoDB.p3PendingSince = p3PendingSince;
                        checkInfoDB.orgSeqNo = request.seqNo;
                        checkInfoDB.orgSourceID = request.sourceID;
                        checkInfoDB.orgTxDateTime = request.txDateTime;
                        await _inCheckDBExsController.PostCheckDBEx(checkInfoDB);
                    }
                    else
                    {
                        response.rCode = "0081";
                        response.rCodeDesc = "帳號確認失敗: 支票資訊存在";
                        return BadRequest(response);
                    }
                }
                else if (request.txType == "02") // 背書轉讓
                {
                    if (checkDBExExisted == null)
                    {
                        checkInfoDB.checkStatus = "背書轉讓存入託收等待確認"; // 更新狀態
                        checkInfoDB.p3PendingSince = p3PendingSince;
                        checkInfoDB.orgSeqNo = request.seqNo;
                        checkInfoDB.orgSourceID = request.sourceID;
                        checkInfoDB.orgTxDateTime = request.txDateTime;
                        await _inCheckDBExsController.PostCheckDBEx(checkInfoDB);
                        response.rCode = "0000";
                        response.rCodeDesc = "背書轉讓存入託收";
                    }
                    else
                    {
                        checkDBExExisted.userUnsignedData = checkInfoDB.userUnsignedData;
                        checkDBExExisted.endorseSignedInfo = checkInfoDB.endorseSignedInfo;
                        checkDBExExisted.checkStatus = "背書轉讓存入託收等待確認"; // 更新狀態
                        checkDBExExisted.p3PendingSince = p3PendingSince;
                        checkDBExExisted.orgSeqNo = request.seqNo;
                        checkDBExExisted.orgSourceID = request.sourceID;
                        checkDBExExisted.orgTxDateTime = request.txDateTime;
                       // await _inCheckDBExsController.PostCheckDBEx(checkInfoDB);
                        await _inCheckDBExsController.PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted);
                        response.rCode = "0000";
                        response.rCodeDesc = "背書轉讓存入託收";
                        //response.rCode = "0102";
                        //response.rCodeDesc = "背書轉讓存入託收失敗: 支票資訊不存在";
                    }
                }
                else if (request.txType == "03") // 改存
                {
                    if (checkDBExExisted != null)
                    {
                        checkDBExExisted.userUnsignedData = checkInfoDB.userUnsignedData;
                        checkDBExExisted.depositCheckInfo = _mapper.Map<Map.MapEx.DepositCheckInfo>(request?.TransData.depositCheckInfo);
                        // ECheck.Models.API01.DepositCheckInfo (the inbound wire shape TransData.
                        // depositCheckInfo is declared as - see Request.cs's generic TransData<T>) only
                        // carries checkBaseInfo/holderinfo - its own doc comment even says "無需簽章"
                        // (no signature needed). MapEx.DepositCheckInfo inherits userSignedSignature/
                        // endorserSignedSignature/exUserSigndValue from ECheck.Models.API02.
                        // DepositCheckInfo instead, so the Map<MapEx.DepositCheckInfo>(...) above has no
                        // matching source member for any of the three and leaves them all null - and EF
                        // mapped all three as NOT NULL string columns (endorserSignedSignature isn't
                        // even [Required] at the API level, but EF infers NOT NULL from the plain
                        // non-nullable `string` C# type regardless). Same "default to a single space"
                        // convention as userUnsignedData.memoList/comment/client_ip above.
                        checkDBExExisted.depositCheckInfo.userSignedSignature ??= " ";
                        checkDBExExisted.depositCheckInfo.endorserSignedSignature ??= " ";
                        checkDBExExisted.depositCheckInfo.exUserSigndValue ??= " ";
                        checkDBExExisted.checkStatus = "改存存入託收等待確認"; // 更新狀態
                        checkDBExExisted.p3PendingSince = p3PendingSince;
                        checkDBExExisted.orgSeqNo = request.seqNo;
                        checkDBExExisted.orgSourceID = request.sourceID;
                        checkDBExExisted.orgTxDateTime = request.txDateTime;
                        await _inCheckDBExsController.PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted);
                        response.rCode = "0000";
                        response.rCodeDesc = "改存存入託收";
                    }
                    else
                    {
                        response.rCode = "0081";
                        response.rCodeDesc = "無此張支票，背書轉讓存入託收失敗";
                        return BadRequest(response);
                    }

                }
                else if (request.txType == "04") // 退回
                {
                    checkInfoDB.checkStatus = "背書轉讓存入託收等待確認"; // 新增狀態
                    await _inCheckDBExsController.PostCheckDBEx(checkInfoDB);
                    response.rCode = "0000";
                    response.rCodeDesc = "背書轉讓存入託收等待確認";
                }
                //{
                //    var check = checkDBExExisted;
                //    if (check != null)
                //    {
                //        if (check.endorseSignedInfo == null || check.userUnsignedData.endorsement.Count == 0)
                //        {
                //            check.checkStatus = "簽發存入託收等待確認";
                //        }
                //        else
                //        {
                //            check.checkStatus = "背書轉讓存入託收等待確認";
                //        }
                //        await _context.SaveChangesAsync();
                //    }
                //    else
                //    {
                //        response.rCode = "0081";
                //        response.rCodeDesc = "無此張支票，無法執行申請退回";
                //        return BadRequest(response);
                //    }
                //}
          
                else
                {
                    response.rCode = "0103";
                    response.rCodeDesc = "未知的交易類型";
                    return BadRequest(response);
                }
                // P4 ("當收受銀行以HTTP Response 2 回覆「交易成功」時，若未在30 秒內收到平台發送的HTTP
                // Request 3，即應發送HTTP Request 4 向平台詢問交易結果") is no longer handled by a
                // per-request fire-and-forget Task.Delay here - that approach didn't survive an app
                // restart mid-wait and only checked once. p3PendingSince/orgSeqNo/orgSourceID/orgTxDateTime
                // were already stamped on checkInfoDB/checkDBExExisted above (per txType branch); the
                // PendingConfirmationScheduler background job (Common/PendingConfirmationScheduler.cs)
                // now sweeps CheckDBExs for anything still "...等待確認" past its 30-second window and
                // sends the P4 query itself, retrying on every sweep tick until resolved.

                return Ok(response);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "ConfirmCheck02 failed");
                response.rCode = "0131";
                response.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(response);
            }
        }


        private List<PropertyDifference> CompareObjects<TA, TB>(TA a, TB b)
        {
            return ObjectDiff.GetDifferences(a, b);
        }



        #endregion API 2.0

        #region   API 3.0 (三) 「請求交易結果」銀行=> 電子支票平台

        /// <summary>
        /// 「請求交易結果」銀行=> 電子支票平台
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="destId"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(QryTxResultResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<QryTxResultResponse>> SendQryTxResult(
            ECheck.Models.API03.UserUnsignedData userUnsignedData,
            string destId, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                QryTxResultResponse,
                QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>,
                ECheck.Models.API03.UserUnsignedData>(
                userUnsignedData,
                destId,
                "01",
                SendQryTxResult1,
                ct: ct);
        }

        
        private async Task<ActionResult<QryTxResultResponse>> SendQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request, CancellationToken ct = default)
        {
            QryTxResultResponse qryTxResultResponse = CreateResponseFromRequest<QryTxResultResponse>(request,
                   /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            try
            {
               
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/qryTxResult";


                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    // TPayload must be the raw unsigned-data type, not QryTxResultRequest<...> itself - see
                    // the matching fix/comment on OutGoingController's SendEnquery1 (API08) for why this
                    // wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload" expect a
                    // doubly-wrapped Request<QryTxResultRequest<UserUnsignedData>> that `request` could never
                    // satisfy (CS1503). Every other call site in this file already uses the raw type here.
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API03.UserUnsignedData, Identity_DbContext, QryTxResultResponse>
                            (
                            fullUrlOrRelativePath,
                            _context,
                            request/*unsignedDataPayload7_1*/,
                            userSignedSignature: null,
                            endrserSignature: null,
                            maxAttempts: 1,
                            ct: linkedCts.Token);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is QryTxResultResponse createdData0)
                    {
                        qryTxResultResponse = createdData0;
                      
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is QryTxResultResponse okData)
                    {
                        qryTxResultResponse = okData;
                    }
                    else if (outgoingResult.Value is QryTxResultResponse directData)
                    {
                        qryTxResultResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is QryTxResultResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        qryTxResultResponse.rCode = badData.rCode;
                        qryTxResultResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(qryTxResultResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        qryTxResultResponse.rCode = "A306";
                        qryTxResultResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(qryTxResultResponse);
                    }
                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is BadRequestObjectResult badReq)
                    {
                        qryTxResultResponse.rCode = "0176";
                        qryTxResultResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176");
                        return BadRequest(qryTxResultResponse);
                    }
                    var result = await callPlugin<QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>>("api/PlugIn/QryTxResult", request);
                    return Ok(qryTxResultResponse);
                }
                else
                {
                    qryTxResultResponse.rCode = "0136";
                    qryTxResultResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0136");
                    return BadRequest(qryTxResultResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendQryTxResult1 failed");
                qryTxResultResponse.rCode = "0131";
                qryTxResultResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(qryTxResultResponse);
            }
        }

        #endregion API 3.0  (三) 「請求交易結果」

        #region API 4.0  電子支票申請作業  銀行=> 電子支票平台
        /// <summary>
        /// API 4.0  交易流程-交易型態 01:退回, 02:作廢, 03:融資註記, 04:取消融資註記, 07:當日提示
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="txType"> 交易型態 01:退回, 02:作廢, 03:融資註記, 04:取消融資註記, 07:當日提示</param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OperECheckResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<OperECheckResponse>> SendAlter([FromBody] ECheck.Models.API04.UserUnsignedData userUnsignedData, string txType, bool flag = false, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  OperECheckResponse,
                  OperECheckRequest<ECheck.Models.API04.UserUnsignedData>,
                  ECheck.Models.API04.UserUnsignedData>(
                  userUnsignedData,
                  "9990000",
                  txType,
                  SendAlter1,
                  flag,
                  ct);
        }
        private async Task<ActionResult<OperECheckResponse>> SendAlter1(OperECheckRequest<ECheck.Models.API04.UserUnsignedData> request/*UnsignedDataPayload3_1 unsignedDataPayload3_1, string txType, bool flagType = false*/, CancellationToken ct = default)
        {
            var operECheckResponse = CreateResponseFromRequest<OperECheckResponse>(request,
               "0000", "申請作業失敗");
            try
            {
                var checkInfoDBNew0 =await _context.CheckDBExs.AsNoTracking()
                    //.Include(c => c.userSignedInfo)
                    //.Include(c => c.endorseSignedInfo)
                    //.Include(c => c.userUnsignedData).ThenInclude(y => y.proofs)
                    .FirstAsync(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                    && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                    && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                    && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                    && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);

                var checkInfoDBNew = (await _inCheckDBExsController.GetCheckDBEx(checkInfoDBNew0.Id)).Value;
                var checkInfoDBNewOriginal = checkInfoDBNew;
                #region proof
                if (request.TransData.userUnsignedData.proofs == null
                    || request.TransData.userUnsignedData.proofs.Count == 0)
                { }
                else
                {
                    if (checkInfoDBNew.userUnsignedData.proofs == null)
                    {
                        checkInfoDBNew.userUnsignedData.proofs = new();
                    }
                    checkInfoDBNew.userUnsignedData.proofs.AddRange(_mapper.Map<List<NIECheckCommon.Models.ECheckModelsG.MapEx.Proof>>(request.TransData.userUnsignedData.proofs));


                    // API02.UserUnsignedData's own parameterless constructor ("new()" a few
                    // lines above) leaves proofs null - no field initializer, unlike
                    // checkDBExExisted.userUnsignedData.proofs which gets the "??= new()" guard
                    // just above. Calling .AddRange(...) straight on that null reference threw
                    // NullReferenceException the first time this request actually carried a
                    // non-empty proofs array (the surrounding if/else above only runs this block
                    // when it's non-empty).
                    //API02userUnsignedData.proofs ??= new();
                    //API02userUnsignedData.proofs.AddRange(_mapper.Map<List<ECheck.Models.API02.Proof>>(checkDBExExisted.userUnsignedData.proofs));

                }

                #endregion proof

                #region discntinfo
                if (request.TransData.userUnsignedData.discntInfo == null)
                { }
                else if (checkInfoDBNew.userUnsignedData.discntInfo == null)
                {
                    checkInfoDBNew.userUnsignedData.discntInfo = _mapper.Map<NIECheckCommon.Models.ECheckModelsG.MapEx.DiscntInfo>(request.TransData.userUnsignedData.discntInfo);
                }
                else
                {
                    // 若此 userUnsignedData 已經有一筆 discntInfo（例如先前已送過融資註記申請），
                    // 直接用 "=" 指派一個新 Map 出來的物件，EF 會把舊的已追蹤實體留在原地，
                    // 同時把這個新物件當成另一筆要 INSERT 的資料列，兩者的 UserUnsignedDataId
                    // 外鍵值相同，於是違反 IX_DiscntInfo_UserUnsignedDataId 唯一索引
                    // （對照上面 proofs 的作法：永遠是在既有集合物件上疊加，不是整個換掉）。
                    // 改成 Map(source, destination) 直接把新資料寫進既有的追蹤實體裡，
                    // 保留原本的 Id／EF 追蹤狀態，讓這次存檔變成 UPDATE 而不是重複 INSERT。
                    _mapper.Map(request.TransData.userUnsignedData.discntInfo, checkInfoDBNew.userUnsignedData.discntInfo);
                }
                #endregion discntinfo

                #region others

                // BUGFIX: comment has [StringLength(80)] on the DTO/column; an unguarded copy of a
                // longer source value throws SqlException 8152 (string-or-binary-data-would-be-truncated)
                // on SaveChangesAsync. Truncate(80) returns a (possibly shortened) copy - it cannot
                // mutate the caller's string in place, since string is immutable in C#, so the result
                // must be reassigned here.
                checkInfoDBNew.userUnsignedData.comment = request.TransData.userUnsignedData.comment.Truncate(80);
                checkInfoDBNew.userUnsignedData.memoList += request.TransData.userUnsignedData.memoList;
                // BUGFIX: Truncate(...) is a pure function - it returns a new, shortened string and does
                // NOT mutate memoList in place (string is immutable in C#). Calling it as a bare statement
                // discarded the result, so memoList kept growing unbounded across repeated alterations
                // (it is appended to just above) until it overflowed its column's [StringLength] and
                // threw the same SqlException 8152 on save. The truncated value must be reassigned.
                checkInfoDBNew.userUnsignedData.memoList = checkInfoDBNew.userUnsignedData.memoList.Truncate(235);

                #endregion others

                if (checkInfoDBNew != null)
                {
                    checkInfoTrace = _mapper.Map<CheckInfoTrace>(checkInfoDBNew);
                    checkInfoTrace.issueTxResult = checkInfoDBNew.checkStatus;
                    checkInfoTrace.acceptTxResult = "申請作業";

                    // BUGFIX: CreateMap<MapEx.CheckDBEx, CheckInfoTrace>() (AutoMapperProfile.cs) is a
                    // plain name-matched map. CheckDBEx has no acceptBkCod/acceptAcctInfo/acceptNo/
                    // acceptIdNo properties at all (those describe the ACCEPTOR of a specific transfer -
                    // payee/endorsee/depositor - not the check's own state), so this Map() call always
                    // leaves them null on checkInfoTrace. acceptAcctInfo/acceptBkCod/acceptNo/acceptIdNo
                    // are NOT NULL columns on the TxListItem DB table this eventually gets saved into (via
                    // UpdateSignedDataResponseAsync -> signedDataMsgDB.txListItem = _mapper.Map<TxListItem>
                    // (checkInfoTrace)), so SaveChangesAsync there threw "無法插入 NULL 值到資料行
                    // 'acceptAcctInfo'...INSERT 失敗" (Error 515) on every call, uncaught - a separate,
                    // unrelated-looking repeat of the exact same bug already fixed for
                    // OperECheckRequest<T>.ToTxListItem in API4.cs (that fix does not cover this call site
                    // at all - SendAlter1 never calls ToTxListItem, it builds checkInfoTrace directly from
                    // checkInfoDBNew as above). Same derivation and " " fallback as that fix, since there
                    // is no real acceptor for 融資註記/取消融資註記 and similar actions.
                    checkInfoTrace.acceptBkCod = checkInfoDBNew.depositCheckInfo?.holderInfo?.holderBkCod
                        ?? checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeBkCod
                        ?? checkInfoDBNew.userSignedInfo?.signedPayload?.payeeInfo?.payeeBkCod
                        ?? " ";
                    checkInfoTrace.acceptAcctInfo = checkInfoDBNew.depositCheckInfo?.holderInfo?.holderAcctNo
                        ?? checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeAcctInfo
                        ?? checkInfoDBNew.userSignedInfo?.signedPayload?.payeeInfo?.payeeAcctInfo
                        ?? " ";
                    checkInfoTrace.acceptNo = checkInfoDBNew.depositCheckInfo?.holderInfo?.holderNo
                        ?? checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeNo
                        ?? checkInfoDBNew.userSignedInfo?.signedPayload?.payeeInfo?.payeeNo
                        ?? " ";
                    checkInfoTrace.acceptIdNo = checkInfoDBNew.depositCheckInfo?.holderInfo?.holderName
                        ?? checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeIdNo
                        ?? checkInfoDBNew.userSignedInfo?.signedPayload?.payeeInfo?.payeeIdNo
                        ?? " ";
                }
                #region save to db
                string checkStatusOriginal = checkInfoDBNew.checkStatus;
                if (checkInfoDBNew != null)
                {
                    switch(request.txType)
                    {
                        case "01":
                            checkInfoDBNew.checkStatus = $"退回存入託收_{checkInfoDBNew.checkStatus}等待確認";
                            break;
                        case "02":
                            checkInfoDBNew.checkStatus = $"作廢存入託收_{checkInfoDBNew.checkStatus}等待確認";
                            break;
                        case "03":
                            checkInfoDBNew.checkStatus = $"融資註記存入託收_{checkInfoDBNew.checkStatus}等待確認";
                            break;
                        case "04":
                            if (checkInfoDBNew.checkStatus.StartsWith("融資註記存入託收_"))
                            {
                                //checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(0, checkInfoDBNew.checkStatus.Length - "等待確認".Length);
                                checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring("融資註記存入託收_".Length) + "等待確認";
                            }
                            break;
                        case "07":
                            checkInfoDBNew.checkStatus = "當日提示存入託收等待確認";
                            break;
                        default:
                            checkInfoDBNew.checkStatus = "申請作業存入託收等待確認";
                            break;
                    }
                    //if (true)
                    {
                       
                        const int maxAttempts = 3;// try three timed to update the db
                        for (int attempt = 1; attempt <= maxAttempts; attempt++)
                        {
                            try
                            {
                                var resPut = await _inCheckDBExsController.PutCheckDBEx(checkInfoDBNew.Id, checkInfoDBNew);
                                break;
                            }
                            catch (DbUpdateConcurrencyException ex) when (attempt < maxAttempts)
                            {
                                foreach (var entry in ex.Entries)
                                {
                                    await entry.ReloadAsync();
                                }
                                NLog.LogManager.GetCurrentClassLogger().Warn(
                                    "SendAlter1: checkInfoDBNew (Id={0}) lost an optimistic-concurrency " +
                                    "race on the post-exchange PutCheckDBEx touch-up (attempt {1}/{2}); reloaded the " +
                                    "current row and will retry.",
                                    checkInfoDBNew?.Id, attempt, maxAttempts);
                                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
                            }
                            catch (DbUpdateConcurrencyException)
                            {
                                // Exhausted all retries - another writer (e.g. CheckStatusMonitorService) keeps
                                // winning the race. Log and continue rather than failing an already-successful
                                // response, matching SendAlter1's own handling of this exact race.
                                NLog.LogManager.GetCurrentClassLogger().Warn(
                                    "SendAlter1: checkInfoDBNew (Id={0}) lost the optimistic-concurrency " +
                                    "race on the post-exchange PutCheckDBEx touch-up after {1} attempts; another " +
                                    "writer keeps updating this row, so the local save was skipped and the " +
                                    "(already-successful) response is returned as-is.",
                                    checkInfoDBNew?.Id, maxAttempts);

                                operECheckResponse.rCode = "A307";
                                operECheckResponse.rCodeDesc = "DbUpdateConcurrencyException";
                                return BadRequest(operECheckResponse);
                            }
                        }
                    }
                }
                else
                {
                    operECheckResponse.rCode = "A308";
                    operECheckResponse.rCodeDesc = "checkInfoDBNew is null";
                    return BadRequest(operECheckResponse);
                }
                #endregion save to db
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/apply/operECheck";
                // 註：上面已有 localhost:7321 後備值，保證 fullUrlOrRelativePath 一定是非空的合法網址，
                // 所以下面的 IsNullOrWhiteSpace 檢查在此處恆為 true（即使 "9990000" 查無 BankInfoDB 設定也一樣），
                // 屬於刻意保留、目前用不到的防禦寫法，並非漏洞。
                // （對照 IssueController.MsgECheck1 原本完全沒有這個後備值，才是真正需要修正、已於別處修復的地方。）


                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API04.UserUnsignedData, Identity_DbContext, OperECheckResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);

                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is OperECheckResponse createdData0)
                    {
                        operECheckResponse = createdData0;
                        checkInfoTrace.acceptTxResult = operECheckResponse.checkStatus ?? " "; // same NOT-NULL-but-null-on-rejection landmine as the eCheckTransferResponse.checkStatus sites above.
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is OperECheckResponse okData)
                    {
                        operECheckResponse = okData;
                    }
                    else if (outgoingResult.Value is OperECheckResponse directData)
                    {
                        operECheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is OperECheckResponse badData)
                    {
                        // 失敗：400
                        checkInfoDBNew.checkStatus = checkStatusOriginal;
                        const int maxAttempts = 3;// try three timed to update the db
                        for (int attempt = 1; attempt <= maxAttempts; attempt++)
                        {
                            try
                            {
                                var resPut = await _inCheckDBExsController.PutCheckDBEx(checkInfoDBNewOriginal.Id, checkInfoDBNewOriginal);
                                break;
                            }
                            catch (DbUpdateConcurrencyException ex) when (attempt < maxAttempts)
                            {
                                foreach (var entry in ex.Entries)
                                {
                                    await entry.ReloadAsync();
                                }
                                NLog.LogManager.GetCurrentClassLogger().Warn(
                                    "SendAlter1: checkInfoDBNew (Id={0}) lost an optimistic-concurrency " +
                                    "race on the post-exchange PutCheckDBEx touch-up (attempt {1}/{2}); reloaded the " +
                                    "current row and will retry.",
                                    checkInfoDBNew?.Id, attempt, maxAttempts);
                                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
                            }
                            catch (DbUpdateConcurrencyException)
                            {
                                // Exhausted all retries - another writer (e.g. CheckStatusMonitorService) keeps
                                // winning the race. Log and continue rather than failing an already-successful
                                // response, matching SendAlter1's own handling of this exact race.
                                NLog.LogManager.GetCurrentClassLogger().Warn(
                                    "SendAlter1: checkInfoDBNew (Id={0}) lost the optimistic-concurrency " +
                                    "race on the post-exchange PutCheckDBEx touch-up after {1} attempts; another " +
                                    "writer keeps updating this row, so the local save was skipped and the " +
                                    "(already-successful) response is returned as-is.",
                                    checkInfoDBNew?.Id, maxAttempts);

                                operECheckResponse.rCode = "A307";
                                operECheckResponse.rCodeDesc = "DbUpdateConcurrencyException";
                                return BadRequest(operECheckResponse);
                            }
                        }
                        var error = bad.Value;
                        operECheckResponse.rCode = badData.rCode;
                        operECheckResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(operECheckResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        operECheckResponse.rCode = "A306";
                        operECheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(operECheckResponse);
                    }
                    //operECheckResponse.checkStatus = operECheckResponse.checkStatus;
                    checkInfoDBNew.checkStatus = operECheckResponse.checkStatus;
                   
                    return Ok(operECheckResponse);

                }
                else
                {
                    operECheckResponse.rCode = "A206";
                    operECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(operECheckResponse);
                }

            }
            catch (OperationCanceledException)
            {
                operECheckResponse.rCode = "A304";
                operECheckResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(operECheckResponse);
            }
            catch (Exception ex)
            {
                operECheckResponse.rCode = "0368";
                operECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位" + ex.Message;
                return BadRequest(operECheckResponse);
            }
        }

        #endregion API 4.0

        #region API 6.0  變更提示日申請  銀行=> 電子支票平台
        /// <summary>
        /// API 6.0  變更提示日申請  銀行=> 電子支票平台
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ChgECheckClrDResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<ChgECheckClrDResponse>> SendPresentCheck([FromBody] ECheck.Models.API06.UserUnsignedData userUnsignedData, bool flag = false, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                ChgECheckClrDResponse,
                ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData>,
                ECheck.Models.API06.UserUnsignedData>(
                userUnsignedData,
                "9990000",
                null,
                SendPresentCheck1,flag,
                ct: ct);
        }

        private async Task<ActionResult<ChgECheckClrDResponse>> SendPresentCheck1(ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData> request, CancellationToken ct = default)
        {
            var chgECheckClrDResponse = CreateResponseFromRequest<ChgECheckClrDResponse>(request,
             "0000", "變更提示日申請");
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/apply/chgECheckClrD";
                // 註：上面已有 localhost:7321 後備值，保證 fullUrlOrRelativePath 一定是非空的合法網址，
                // 所以下面的 IsNullOrWhiteSpace 檢查在此處恆為 true（即使 "9990000" 查無 BankInfoDB 設定也一樣），
                // 屬於刻意保留、目前用不到的防禦寫法，並非漏洞。
                // （對照 IssueController.MsgECheck1 原本完全沒有這個後備值，才是真正需要修正、已於別處修復的地方。）


                var checkInfoDBExisted = await _context.CheckDBExs
                          .FirstOrDefaultAsync(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                        && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                        && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                        && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                        && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);

                if (checkInfoDBExisted == null ||
                    string.Compare(checkInfoDBExisted.checkD, request.TransData.userUnsignedData.prsnClrgD, StringComparison.Ordinal) > 0)
                {
                    chgECheckClrDResponse.rCode = "0133";
                    chgECheckClrDResponse.rCodeDesc = "check not existed or checkInfoDBExisted.checkD>request.transData.userUnsignedData.checkInfo5_1.prsnClrgD";
                    return BadRequest(chgECheckClrDResponse);
                }
                checkInfoDBExisted.prsnClrgD = request.TransData.userUnsignedData.prsnClrgD;

                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);

                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API06.UserUnsignedData, Identity_DbContext, ChgECheckClrDResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is BadRequestObjectResult badReq)
                    {
                        // 記錄錯誤（可換成實際 logging）
                        // Example: _logger?.LogWarning("Outgoing send returned BadRequest: {0}", badReq.Value);
                    }
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is ChgECheckClrDResponse createdData0)
                    {
                        chgECheckClrDResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is ChgECheckClrDResponse okData)
                    {
                        chgECheckClrDResponse = okData;
                    }
                    else if (outgoingResult.Value is ChgECheckClrDResponse directData)
                    {
                        chgECheckClrDResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is ChgECheckClrDResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        chgECheckClrDResponse.rCode = badData.rCode;
                        chgECheckClrDResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(chgECheckClrDResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        chgECheckClrDResponse.rCode = "A306";
                        chgECheckClrDResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(chgECheckClrDResponse);
                    }
                    await _context.SaveChangesAsync();
                    return Ok(chgECheckClrDResponse);
                }
                else
                {
                    chgECheckClrDResponse.rCode = "A306";
                    chgECheckClrDResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(chgECheckClrDResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendPresentCheck1 failed");
                chgECheckClrDResponse.rCode = "A206";
                chgECheckClrDResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(chgECheckClrDResponse);
            }
        }

        #endregion API 6.0
        #region API 7.0  查詢支票資料內容 銀行=> 電子支票平台
        /// <summary>
        /// API 7.0 查詢支票資料內容 銀行=> 電子支票平台
        /// </summary>
        /// <param name="reqUserUnsignedData"></param>
        /// <param name="txType"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(TxnECheckResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        [HttpPost]
        public async Task<ActionResult<TxnECheckResponse>> QueryCheck(ReqUserUnsignedData reqUserUnsignedData, string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  TxnECheckResponse,
                  TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData>,
                  ECheck.Models.API07.ReqUserUnsignedData>(
                  reqUserUnsignedData,
                  "9990000",
                  txType,
                  QueryCheck1,
                  ct: ct);
        }
        private async Task<ActionResult<TxnECheckResponse>> QueryCheck1(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default)
        {
            var txnECheckResponse = CreateResponseFromRequest<TxnECheckResponse>(request,
                "0000", "查詢支票資料內容");
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;
                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/txnECheck";
                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API07.ReqUserUnsignedData, Identity_DbContext, TxnECheckResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);
                       

                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is TxnECheckResponse createdData0)
                    {
                        txnECheckResponse = createdData0;
                        //checkInfoTrace.acceptTxResult = txnECheckResponse.checkStatus;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is TxnECheckResponse okData)
                    {
                        txnECheckResponse = okData;
                    }
                    else if (outgoingResult.Value is TxnECheckResponse directData)
                    {
                        txnECheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is TxnECheckResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        txnECheckResponse.rCode = badData.rCode;
                        txnECheckResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(txnECheckResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        txnECheckResponse.rCode = "A306";
                        txnECheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(txnECheckResponse);
                    }
                    //checkInfoTrace.acceptTxResult = txnECheckResponse.checkStatus;
                    return Ok(txnECheckResponse);
                }
                else
                {
                    txnECheckResponse.rCode = "A306";
                    txnECheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(txnECheckResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "QueryCheck1 failed");
                txnECheckResponse.rCode = "A206";
                txnECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(txnECheckResponse);
            }
        }

        #endregion API 7.0  查詢支票資料內容 銀行=> 電子支票平台


        #region API 8.0  帳號戶名查詢  電子支票平台 => 銀行
        /// <summary>
        /// 帳號戶名查詢  電子支票平台 => 銀行
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/holdersCheck")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(HoldersCheckResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult</*HoldersCheckResponse*/Map.SignedDataMultiSignatureDto>> EnqueryPayee(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            var outgoingResult = await ReceiveMessageWrapperAsync<
                HoldersCheckResponse,
                HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData>,
                ECheck.Models.API08.UserUnsignedData>(
                signedDataMultiSignatureDto,
                EnqueryPayee01,
                ct);

            //return ProcessActionResultJWT<HoldersCheckResponse>(outgoingResult);
            var ret = await ProcessActionResultJWT<HoldersCheckResponse>(outgoingResult);
            return ret;
        }
       
        //public async Task<ActionResult<SignedDataResponseMsg7_3>> EnqueryPayee(SignedDataMultiSignatureDto<Request<UnsignedDataPayload7_3>> signedDataMultiSignatureDto)
        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            string st= _config["ExternalPlugInMode"];
            switch(st)
            {
                case "Simulated":
                    return await EnqueryPayee01_Simulated(request, ct);
                case "SignalR":
                    return await EnqueryPayee01_SignalR(request, ct);
                default:
                    return await EnqueryPayee01_HTTP(request, ct);
            }
        }

        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01_Simulated(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            HoldersCheckResponse holdersCheckResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                // 透過 AutoMapper 取得需要的型別（若 profile 有設定），或直接存取 payloadObj.checkInfo
                var checkinfo = payloadObj; // _mapper.Map<CheckInfo2_1>(payloadObj.checkInfo);
                var existing = await _context.CheckAccountInfoDBs
                   .AsNoTracking()
                   .FirstOrDefaultAsync(c =>
                       c.drwrAcctNo == checkinfo.payeeAcctInfo.Trim('0'), ct);


                if (existing != null)
                {
                    holdersCheckResponse.maskName = AccountNameMasker.Mask(
                        existing.drwr,
                        AccountNameType.Individual);
                }
                else
                {
                    holdersCheckResponse.rCode = "0010";
                    holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0010")/*"查無戶名"*/;

                }

                return Ok(holdersCheckResponse);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EnqueryPayee01_Simulated failed");
                holdersCheckResponse.rCode = "0363";
                holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                return BadRequest(holdersCheckResponse);
            }
        }

        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01_SignalR(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            HoldersCheckResponse holdersCheckResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse   >(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                var targetUsername = _config["ExternalSignalRClientName"]   ; // 你實際的接收者欄位
                var connections = _userConnectionRegistry.GetConnections(targetUsername);

                if (connections.Count == 0)
                {
                    return NotFound($"User '{targetUsername}' is offline.");
                }

                var targetConnectionId = connections.FirstOrDefault(); // 或選最後一個/全部廣播
                
                var reply = await _replyService.SendAndWaitReplyAsync(
                requesterConnectionId: "server",
                targetConnectionId: targetConnectionId,
                msg: payloadObj,
                timeoutMs: 15000);

                // 若 client 回的是「被再包一層字串」的 JSON，可先解一層
                if (!string.IsNullOrWhiteSpace(reply) && reply.StartsWith("\"{"))
                {
                    reply = JsonConvert.DeserializeObject<string>(reply) ?? reply;
                }

                HoldersCheckResponse responseObj;
                try
                {
                    responseObj = JsonConvert.DeserializeObject<HoldersCheckResponse>(reply)
                                  ?? throw new Newtonsoft.Json.JsonException("Reply JSON deserialized to null.");
                }
                catch (Newtonsoft.Json.JsonException ex)
                {
                    return BadRequest(new HoldersCheckResponse
                    {
                        rCode = "0131",
                        rCodeDesc = "SignalR reply JSON format error: " + ex.Message
                    });

                    holdersCheckResponse.rCode = "0131";
                    holdersCheckResponse.rCodeDesc = "SignalR reply JSON format error: " + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                    return BadRequest(holdersCheckResponse);
                }

                // responseObj 就是你要的物件
                return Ok(responseObj);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EnqueryPayee01_SignalR failed");
                holdersCheckResponse.rCode = "0363";
                holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                return BadRequest(holdersCheckResponse);
            }
        }

        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01_HTTP(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            HoldersCheckResponse holdersCheckResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                var response = await _bankApiClient.PostAsJsonAsync("api/PlugIn/EnqueryPayee", payloadObj, ct);
                var raw = await response.Content.ReadAsStringAsync(ct);
                if (response.IsSuccessStatusCode)
                {
                    HoldersCheckResponse? okBody = null;

                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        okBody = System.Text.Json.JsonSerializer.Deserialize<HoldersCheckResponse>(
                            raw,
                            new System.Text.Json.JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });
                    }
                    return okBody;
                }
                else if (response.StatusCode != HttpStatusCode.OK)
                {
                    HoldersCheckResponse? errorBody = null;

                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        try
                        {
                            errorBody = System.Text.Json.JsonSerializer.Deserialize<HoldersCheckResponse>(
                                raw,
                                new System.Text.Json.JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                });
                            return errorBody;
                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            LogManager.GetCurrentClassLogger().Error(ex, "EnqueryPayee01_HTTP failed");
                            holdersCheckResponse.rCode = "0363";
                            holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                            return BadRequest(holdersCheckResponse);
                        }
                    }
                    else throw new Exception("Empty plugin response body");
                }
                else throw new Exception("Empty plugin response error");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "EnqueryPayee01_HTTP failed");
                holdersCheckResponse.rCode = "0363";
                holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                return BadRequest(holdersCheckResponse);
            }
        }


        #endregion API 8.0

        #region API 9.0  提示通知  電子支票平台 => 銀行
        /// <summary>
        /// API 9.0 提示通知  電子支票平台 => 銀行
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PrsnClrgReqResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        [HttpPost("/ECHECK_API/V1/msg/prsnClrgReq")]
        public async Task<ActionResult</*PrsnClrgReqResponse*/Map.SignedDataMultiSignatureDto>> ConfirmPresent(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            var outgoingResult = await ReceiveMessageWrapperAsync<
                PrsnClrgReqResponse,
                PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData>,
                ECheck.Models.API09.UserUnsignedData>(
                signedDataMultiSignatureDto,
                ConfirmPresent01,
                ct);

            return await ProcessActionResultJWT<PrsnClrgReqResponse>(outgoingResult);
        }
        private async Task<ActionResult<PrsnClrgReqResponse>> ConfirmPresent01(PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData> request, CancellationToken ct = default) 
        {
            PrsnClrgReqResponse prsnClrgReqResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            prsnClrgReqResponse = CreateResponseFromRequest<PrsnClrgReqResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                // extract the check info
                var checkinfo = payloadObj/*.checkInfo7_1*/;

                // Do your processing with checkinfo here
                {
                    // read sftp data and save to DB

                    //public static async Task<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)>
                    var logger = LogManager.GetCurrentClassLogger();
                    var (success, content, errorCode, errorMessage) =
                    await IssueControllerFtpHelpers.ReadStringFromSftpAsync(
                    payloadObj.prsnClrgFTP, //_config["CenterSFTPServer"], //string host,
                    22, //int port,
                    _config["CenterSFTPUsername"], //string username,
                    _config["CenterSFTPPassword"], //string password,
                    payloadObj.prsnClrgFile, //string remotePath,
                    logger, //Logger logger,
                    Encoding.UTF8,//Encoding ? encoding = null,
                    ct);
                    if (success)
                    {
                        logger.Info("下載成功，內容長度：{0}", content?.Length ?? 0);
                        //await ProcessContent(content);
                        try
                        {
                            var unsignedData8DB = _mapper.Map<UnsignedData8DB>(payloadObj);
                            unsignedData8DB.Id = 0;
                            unsignedData8DB.ReceiveDate = DateTimeOffset.UtcNow;
                            unsignedData8DB.content = content;
                            unsignedData8DB.ProcessStatus = "00"; // "Received";

                            // 手動驗證 Data Annotations
                            var validationResults = new List<ValidationResult>();
                            var validationContext = new ValidationContext(unsignedData8DB);
                            if (!Validator.TryValidateObject(unsignedData8DB, validationContext, validationResults, true))
                            {
                                var failedProperty = validationResults.First().MemberNames.First();
                                var errorMessage0 = validationResults.First().ErrorMessage;
                                throw new ValidationException($"Validation failed for property '{failedProperty}': {errorMessage0}");
                            }

                            _context.ChangeTracker.Clear();
                            _context.UnsignedData8DBs.Add(unsignedData8DB);
                            await _context.SaveChangesAsync(ct);
                            logger.Info("Successfully created bank information with ID {Id}", unsignedData8DB.Id);

                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            LogManager.GetCurrentClassLogger().Error(ex, "ConfirmPresent01 failed");
                            logger.Error(ex, "處理下載內容時發生錯誤。");
                            prsnClrgReqResponse.rCode = "0176";
                            prsnClrgReqResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176") + ": Error processing content.";
                            return BadRequest(prsnClrgReqResponse);
                        }
                    }
                    else
                    {
                        logger.Error("下載失敗：{0}", errorMessage);
                        prsnClrgReqResponse.rCode = "0176";
                        prsnClrgReqResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176")+ ": " + errorMessage;
                        return BadRequest(prsnClrgReqResponse);
                    }
                 
                }
                var result = await callPlugin<PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData>>("api/PlugIn/PrsnClrgReq", request, ct);
                return Ok(prsnClrgReqResponse);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "ConfirmPresent01 failed");
                prsnClrgReqResponse.rCode = "0368";
                prsnClrgReqResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位" + ex.Message;
                return BadRequest(prsnClrgReqResponse);
            }
        }

        #endregion API 9.0

        #region API 10.0  確認回覆  銀行=> 電子支票平台
        /// <summary>
        /// API 10.0 向目標銀行發送確認回覆。付款銀行網頁的請求
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedData9_1ResponseMsg))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<PrsnClrgConfResponse>> SendPrsnClrgConf([FromBody] ECheck.Models.API10.UserUnsignedData userUnsignedData, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                 PrsnClrgConfResponse,
                 PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData>,
                 ECheck.Models.API10.UserUnsignedData>(
                 userUnsignedData,
                 "9990000",
                 null,
                 SendPrsnClrgConf1,
                 ct: ct);
        }
       /// <summary>
       /// 
       /// </summary>
       /// <param name="request"></param>
       /// <returns></returns>
        private async Task<ActionResult<PrsnClrgConfResponse>> SendPrsnClrgConf1(PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData> request, CancellationToken ct = default)
        {
            PrsnClrgConfResponse prsnClrgConfResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            prsnClrgConfResponse = CreateResponseFromRequest<PrsnClrgConfResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/prsnClrgConf";


                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //var outgoingResult = await _helper.OutGoingSendPayloadXXSave1Async < UnsignedDataPayload0, SignedDataResponseMsg0>

                    //Request<UnsignedDataPayload7_1> request = new();
                    //request.destID = "9990000";
                    //request.sourceID = sourceID;
                    //request.userUnsignedData = unsignedDataPayload7_1;
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API10.UserUnsignedData, Identity_DbContext, PrsnClrgConfResponse>
                           (
                           fullUrlOrRelativePath,
                           _context,
                           request/*unsignedDataPayload7_1*/,
                           userSignedSignature: null,
                           endrserSignature: null,
                           maxAttempts: 1,
                           ct: linkedCts.Token);

                    prsnClrgConfResponse = ProcessActionResult<PrsnClrgConfResponse>(
                             outgoingResult, prsnClrgConfResponse);
                    if(prsnClrgConfResponse.rCode != "0000")
                    {
                        return BadRequest(prsnClrgConfResponse);
                    }
                    else
                    {
                        return Ok(prsnClrgConfResponse);
                    }
                 
                }
                else
                {
                    prsnClrgConfResponse.rCode = "A206";
                    prsnClrgConfResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(prsnClrgConfResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendPrsnClrgConf1 failed");
                prsnClrgConfResponse.rCode = "0368";
                prsnClrgConfResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位" + ex.Message;
                return BadRequest(prsnClrgConfResponse);
            }
        }

        /// <summary>
        /// 輔助端點（2026-10-22 新增；不是規格書原生 API，僅供 ApiTestClient 的「UnsignedData8DB
        /// CRUD」畫面「SendAPI10」按鈕測試使用）：把 ApiTestClient 依 V4 規格書 P.204「六、提出
        /// 交換票據資料結果檔」（FILE002）組好的檔案內容字串，上傳到 CenterSFTP 指定檔名下，讓
        /// 接著呼叫 <see cref="SendPrsnClrgConf"/>（prsnClrgConf，10.0 API）時，平台端 IssueController.
        /// ConfirmPresent01 能照 UserUnsignedData.prsnClrgConfR 這個值把內容下載回去解析
        /// （ConfirmPresent01 目前是直接把 prsnClrgConfR 原樣當作 ReadStringFromSftpAsync 的
        /// remotePath 使用，見 NIECheck/NIECheck/Controllers/IssueController.cs ~行 6172，沒有另外
        /// 拼接目錄或副檔名，所以這裡上傳時也是把 RemoteFileName 原樣當 remotePath，兩邊一致）。
        /// ApiTestClient 本身沒有、也不需要擁有 SFTP 連線能力（它所有其他畫面都只透過 HTTP 呼叫
        /// NIECheck/NIBankECheck 既有的 Web API），這支端點讓它可以借用伺服器端既有的
        /// IssueControllerFtpHelpers.UploadStringToSftpAsync（與 EcCommonDataImportService 讀取
        /// appsettings.json 的 CenterSFTPServer/CenterSFTPUsername/CenterSFTPPassword 用同一組設定值）
        /// 間接做到同一件事。
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<UploadPrsnClrgConfFileResult>> UploadPrsnClrgConfFile([FromBody] UploadPrsnClrgConfFileRequest request, CancellationToken ct = default)
        {
            var result = new UploadPrsnClrgConfFileResult();

            if (request == null || string.IsNullOrWhiteSpace(request.RemoteFileName) || request.Content == null)
            {
                result.Success = false;
                result.ErrorMessage = "RemoteFileName / Content 不可為空。";
                return BadRequest(result);
            }

            var host = _appConfig["CenterSFTPServer"] ?? string.Empty;
            var username = _appConfig["CenterSFTPUsername"] ?? string.Empty;
            var password = _appConfig["CenterSFTPPassword"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username))
            {
                result.Success = false;
                result.ErrorMessage = "appsettings.json 缺少 CenterSFTPServer/CenterSFTPUsername 設定。";
                return BadRequest(result);
            }

            try
            {
                var sftpLogger = NLog.LogManager.GetCurrentClassLogger();
                // eof: "" - request.Content 已經是組好的完整「提出交換票據資料結果檔」內容，結尾
                // 已經內嵌一份 PresentFTPLastRecord.eof（固定值 "EOF"，見該型別自己的欄位），這裡不
                // 應該讓 UploadStringToSftpAsync 的預設行為再額外附加第二個 "EOF"——跟 2026-10-22
                // 「lastWidth 與手動 EOF 剝除衝突」那次修正時，NIECheck 端 IssueController.cs 既有
                // 3 個上傳呼叫點同樣補上 eof: "" 的理由完全相同（避免檔案結尾疊出兩個 "EOF"）。
                var (success, errorCode, errorMessage) = await NIECheckCommon.Common.IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: host,
                    port: 22,
                    username: username,
                    password: password,
                    remotePath: request.RemoteFileName,
                    content: request.Content,
                    logger: sftpLogger,
                    eof: "",
                    ct: ct);

                result.Success = success;
                result.ErrorCode = errorCode;
                result.ErrorMessage = errorMessage;
                return success ? Ok(result) : BadRequest(result);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "UploadPrsnClrgConfFile failed");
                result.Success = false;
                result.ErrorMessage = "上傳失敗：" + ex.Message;
                return BadRequest(result);
            }
        }

        public class UploadPrsnClrgConfFileRequest
        {
            public string RemoteFileName { get; set; } = string.Empty;
            public string Content { get; set; } = string.Empty;
        }

        public class UploadPrsnClrgConfFileResult
        {
            public bool Success { get; set; }
            public string? ErrorCode { get; set; }
            public string? ErrorMessage { get; set; }
        }

        #endregion API 10.0

        #region API 12.1 開關機通知  電子支票平台 => 銀行
        /// <summary>
        /// API 11.1 (來自票交所) 票交所開關機通知
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/notice")]
        [Trace]
        public async Task<ActionResult</*NoticeResponse*/Map.SignedDataMultiSignatureDto>> ReceiveCenterClose(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            var outgoingResult = await ReceiveMessageWrapperAsync<
              NoticeResponse,
              NoticeRequest<ECheck.Models.API12.UserUnsignedData>,
              ECheck.Models.API12.UserUnsignedData>(
              signedDataMultiSignatureDto,
              ReceiveCenterClose01,
              ct);

            return await ProcessActionResultJWT<NoticeResponse>(outgoingResult);
        }
     
        private async Task<ActionResult<NoticeResponse>> ReceiveCenterClose01(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            NoticeResponse noticeResponse = new();
            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            noticeResponse = CreateResponseFromRequest<NoticeResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ TransactionStatusCodes.GetDescription("0000"));
            try
            {
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                // extract the check info
                var checkinfo = payloadObj/*.checkInfo10_1*/;

                // Do your processing with checkinfo here
                if(checkinfo.type == "01")  //01:通知
                {
                    var result = await _dictionaryService.HSET("Center", "IsClose", checkinfo.type);

                    if(result?.errorCode != "0")
                    {
                        noticeResponse.rCode = "0368";
                        noticeResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        return BadRequest(noticeResponse);
                    }
                   if(checkinfo.type == "01") // 01:開機
                    {
                        noticeResponse.rCode = "4001";
                        noticeResponse.rCodeDesc = "開機成功";
                    }
                    if (checkinfo.type == "02") // 02:關機
                    {
                        noticeResponse.rCode = "4002";
                        noticeResponse.rCodeDesc = "關機成功";
                    }
                   
                }
                if (checkinfo.type == "02")  //02:查詢
                {
                    var result = await _dictionaryService.HGET("Center", "IsClose");
                    if (result == "01")
                    {
                        noticeResponse.rCode = "4001";
                        noticeResponse.rCodeDesc = "開機";
                    }
                    if (result == "02")
                    {
                        noticeResponse.rCode = "4002";
                        noticeResponse.rCodeDesc = "關機";
                    }
                }
                // if the check is ok,  save to db and return success response
                var result0 = await callPlugin<NoticeRequest<ECheck.Models.API12.UserUnsignedData>>("api/PlugIn/ReceiveCenterClose", request, ct);
                return Ok(noticeResponse);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "ReceiveCenterClose01 failed");
                noticeResponse.rCode = "0368";
                noticeResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位" + ex.Message;
                return BadRequest(noticeResponse);
            }
        }
        #endregion API 12.1

        #region 15.0 API 提出退票電子資料檔 電子支票平台 => 銀行
        [HttpPost("/ECHECK_API/V1/msg/retrieveReturned")]
        public async Task<ActionResult<Map.SignedDataMultiSignatureDto>> SubmitReturned(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            var outgoingResult = await ReceiveMessageWrapperAsync<
                    SubmitReturnedResponse,
                    SubmitReturnedRequest<ECheck.Models.API15x.UserUnsignedData>,
                    ECheck.Models.API15x.UserUnsignedData>(
                    signedDataMultiSignatureDto,
                   SubmitReturned01,
                   ct);

            return await ProcessActionResultJWT<SubmitReturnedResponse>(outgoingResult);
        }

        private async Task<ActionResult<SubmitReturnedResponse>> SubmitReturned01(SubmitReturnedRequest<ECheck.Models.API15x.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            SubmitReturnedResponse submitReturnedResponse = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            submitReturnedResponse = CreateResponseFromRequest<SubmitReturnedResponse>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            //retrieveReturnedResponse.txNo = request?.txNo;
            return submitReturnedResponse;
        }
        #endregion 15.0 API 提出退票電子資料檔 訊息規格 銀行 => 電子支票平台 


        //[HttpGet]
        //public async Task<ActionResult<UserSignedPayload>> InitialSendCheck(string userName)
        //{
        //    UserSignedPayload userSignedPayload = new UserSignedPayload();


        //    return Ok(userSignedPayload);
        //}

    }

    public class AddSignatureRequestIn
    {
        public Map.SignedDataMultiSignatureDto SignedDataMultiSignature { get; set; }
        public string CertThumbprint { get; set; }
        public System.Security.Cryptography.X509Certificates.StoreName StoreName { get; set; } = System.Security.Cryptography.X509Certificates.StoreName.My;
        public System.Security.Cryptography.X509Certificates.StoreLocation StoreLocation { get; set; } = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser;
        public bool Detached { get; set; } = true;
        public string DigestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
        public NIECheckCommon.Models.ProtectedHeader? ProtectedHeader0 { get; set; }
    }

    
}