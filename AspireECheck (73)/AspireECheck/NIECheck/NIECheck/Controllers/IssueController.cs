//using AutoMapper;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using Newtonsoft.Json;
//using NIECheckCommon.Common;
//using NIECheckCommon.Models;

//csharp NIECheck\NIECheck\Controllers\IssueController.cs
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
using ECheck.Models.API14x;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json;
using NIECheck.Common;
using NIECheckCommon.Common;
using NIECheckCommon.Common.NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.OutputModels;
using NLog;
using NuGet.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
//using System.Net.FtpClient; // 若使用第三方，可改；此範例使用 System.Net.FtpWebRequest
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Text.RegularExpressions;
using Map = NIECheckCommon.Models.ECheckModelsG;
using MapEx = NIECheckCommon.Models.ECheckModelsG.MapEx;
//using static Google.Protobuf.Collections.MapField<TKey, TValue>;

//using static Google.Protobuf.Collections.MapField<TKey, TValue>;
using SignedDataMultiSignatureDto = NIECheckCommon.Models.ECheckModelsG.SignedDataMultiSignatureDto;

namespace NIECheck.Controllers
{
    /// <summary>
    ///提供用於處理與支票相關的簽署資料交易的 API 端點，例如簽發、背書和存款。此控制器處理傳入的簽章資料訊息，與資料庫交互，並根據需要與遠端服務通訊。
    /// </summary>
    /// <remarks>This controller is designed to handle signed data transactions in a secure and reliable
    /// manner. It supports multiple transaction types, including check issuance, endorsement, and deposit. The
    /// controller ensures that all incoming requests are validated, logged, and processed according to the specified
    /// transaction type. Additionally, it provides mechanisms for updating local database records and communicating
    /// with remote banking services.  The controller relies on dependency injection for its services, including
    /// database context, signed data services, and object mapping. It is decorated with attributes to define its
    /// routing and response format.</remarks>
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]

    public class IssueController : NIController
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly Identity_DbContext _context;
        // Used only by HandleMessageAsync's inbound/outbound message-log write (SignedDataMsgDBs) -
        // see the comment there for why that write needs its own context instead of _context.
        private readonly IDbContextFactory<Identity_DbContext> _dbContextFactory;
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper; // 新增
        private readonly ISignedDataHelper _helper;
        private readonly IYTBConfig _config/*_ytbConfig*/;
        private readonly INIDictionaryService _dictionaryService;
        private readonly CheckDBExsController _checkDBExsController;
        private readonly ISeqNoGenerator _seqNoGenerator;
        // 背景工作佇列：UsrSigndCheck 送出的 P3（MsgECheck／申請訊息通知）靠這個脫離 Response 1 的
        // 送出時間點，不再 await 等它——見 BackgroundTaskQueue.cs／QueuedHostedService.cs 的說明，以及
        // 下面 UsrSigndCheck 內「Send API 5.0 to bank」區塊怎麼用它。
        private readonly IBackgroundTaskQueue _backgroundTaskQueue;
        /// <summary>
        /// Initializes a new instance of the <see cref="IssueController"/> class.
        /// </summary>
        /// <param name="context">The database context used for accessing and managing issue-related data.</param>
        /// <param name="signedDataService">The service for handling operations related to signed data.</param>
        /// <param name="signedDataServiceWithDb">The service for handling signed data operations that require database interaction.</param>
        /// <param name="mapper">The object mapper used for transforming data between models and DTOs.</param>
        public IssueController(Identity_DbContext context, SignedDataService signedDataService,
            SignedDataServiceWithDb signedDataServiceWithDb,
            ISignedDataHelper helper,
            IYTBConfig config,
            Logger logger,
            INIDictionaryService dictionaryService,
            CheckDBExsController checkDBExsController,
            ISeqNoGenerator seqNoGenerator,
            IMapper mapper,
            IDbContextFactory<Identity_DbContext> dbContextFactory,
            IBackgroundTaskQueue backgroundTaskQueue)
        {
            _context = context;
            _dbContextFactory = dbContextFactory;
            _signedDataService = signedDataService;
            _signedDataServiceWithDb = signedDataServiceWithDb;
            _checkDBExsController = checkDBExsController;
            _helper = helper;
            _config = config;
            _logger = logger;
            _dictionaryService = dictionaryService;
            _seqNoGenerator = seqNoGenerator;
            _mapper = mapper;
            _backgroundTaskQueue = backgroundTaskQueue;
        }

        private CheckInfoTrace checkInfoTrace { get; set; } = null;

        // ex.Message alone is useless for a DbUpdateException - EF Core's own message is always the generic
        // "An error occurred while saving the entity changes. See the inner exception for details.", while
        // the actual cause lives in ex.InnerException. Also useful for TransData<T>.ToTxListItem, which now
        // wraps and rethrows instead of silently swallowing (see Request.cs). Walk the whole chain so catch
        // blocks can return something actually diagnosable. Mirrors OutGoingController's own copy.
        private static string FullExceptionMessage(Exception ex)
        {
            var messages = new List<string>();
            for (var e = ex; e != null; e = e.InnerException) messages.Add(e.Message);
            return string.Join(" ---> ", messages);
        }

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
                    signedDataMsgDB.msgCode = "Issue: " + fullClassName;
                    signedDataMsgDB.objectName = message.GetType().Name;

                    // bizDate/rCode/rCodeDesc/checkStatus are NOT NULL columns with no C# default on
                    // SignedDataMsgDBs (see this project's own rev38 migration - defaultValue: "" for all of
                    // them at the DB level, which only applies to rows that existed *before* the migration
                    // ran, not to new inserts, since EF explicitly sends whatever the C# property holds).
                    // rCode/rCodeDesc only exist on ECheckTransferResponseBase (the response side) -
                    // Request<T> (this method's TMsg) has no such properties - and bizDate/checkStatus
                    // currently aren't defined on either Request or ECheckTransferResponseBase at all (both
                    // commented out on the response class). So dbFactory's JsonCloner.DeepClone(message) - a
                    // JSON round-trip keyed by matching [JsonProperty] names - has nothing to copy any of
                    // these four from, leaving them at their C# default (null) on this freshly-constructed
                    // dbEntry, which SQL Server then rejects ("Cannot insert NULL value into column
                    // 'bizDate'..." - hit first via NIBankECheck's OutGoing/InGoingController, which have an
                    // identical duplicate of this method; fixed the same way there). Seeded the same way here
                    // for consistency, even though this specific method hasn't hit the error yet. ??= rather
                    // than a plain assignment in case dbFactory ever does start populating one of these from a
                    // future matching Request field.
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

                    // Same defense used on the update path below (UpdateSignedDataResponseAsync) - applied
                    // here too since this is a separate INSERT into the same fixed-width SignedDataMsgDBs
                    // table. msgJsonRequest in particular serializes the *entire* incoming message (here:
                    // the full TransData including the PKCS#7 userSignedSignature and nested
                    // checkBaseInfo/payeeInfo), easily exceeding its column's max length and hitting SQL
                    // Server's "字串或二進位資料會被截斷" truncation error otherwise.
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB);
                }

                // This just logs the inbound message (SignedDataMsgDB) for audit purposes - it has
                // no relationship to whatever business entities processFunc (below) is about to stage
                // on the shared _context (e.g. EndorseSignedCheck's checkDBExExisted/EndorseSignedInfo
                // graph). Using _context here would mean this innocuous log write actually flushes
                // ANY already-staged, not-yet-saved change on _context too - exactly the SeqNoGenerator
                // bug all over again. This is also the path a nested call (e.g. DepAccount, called from
                // within EndorseSignedCheck to forward the message to another bank) goes through while
                // still sharing the SAME _context as the outer call - so an incomplete entity staged
                // earlier in the outer flow would otherwise surface its NOT NULL violation right here,
                // misattributed to this unrelated log write, instead of at the real caller's own save.
                // A dedicated, factory-created context keeps this write fully independent.
                await using var logDb = await _dbContextFactory.CreateDbContextAsync(ct);
                logDb.Set<TDb>().Add(dbEntry);
                await logDb.SaveChangesAsync(ct);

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
            catch (Exception ex)
            {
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


        private async Task<bool> UpdateSignedDataResponseAsync<TResponse>(string seqNo, TResponse response, CancellationToken ct = default)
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

                    if (checkInfoTrace != null) signedDataMsgDB.txListItem = _mapper.Map<NIECheckCommon.Models.TxListItem>(checkInfoTrace);
                    // Last-resort defense: TxListItem/SignedDataMsgDB have many fixed-width columns
                    // (checkNo/drwrAcctNo/payingBkCod 9 chars, comment 80, memoList 235, ...) and the
                    // mapped/dynamic values above aren't individually length-checked. Clamp everything
                    // to its [StringLength] before SaveChangesAsync so an overlong value gets truncated
                    // instead of throwing SqlException '字串或二進位資料會被截斷' with no indication of
                    // which column caused it.
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB);
                    EntityStringLengthClamp.ClampStringLengths(signedDataMsgDB.txListItem);
                   await _context.SaveChangesAsync(ct);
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
                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value, ct);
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

        private async Task<bool> UpdateSignedDataResponse8Async<TResponse>(string seqNo, TResponse response, CancellationToken ct = default)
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

                    await _context.SaveChangesAsync(ct);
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
                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value, ct);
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

                // seqNo was never copied from the request here, so every TResponse built through
                // this helper (SendPresentOneBank1 and ~15 other call sites in this controller) always came
                // back with a blank seqNo - mirror it the same way destID/sourceID already are.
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
                    .PostToUrlAndLogAsync<T, TRemote>(db, url, requestMsg, null, null, AccessToken, ct)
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
            catch (Exception ex)
            {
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
            catch (Exception ex)
            {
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
            CancellationToken ct = default)
            where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()
            where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()
        {
            var request = new TRequest
            {
                destID = destId ?? "9990000",
                sourceID = "9990000",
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

            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(
            request,
            (req, innerCt) => processFunc(req, innerCt),
            msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),
            msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response, ct);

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
                sourceID = "9990000",
                seqNo = await _seqNoGenerator.GenerateAsync(ct),
                TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<TUserUnsignedData>
                {
                    userUnsignedData = userUnsignedData
                }
            };

            request.GetType().GetProperty("txType")?.SetValue(request, txType);

//.            var txProp = typeof(TRequest).GetProperty("txType");
//            if (txProp != null && txProp.CanWrite)
//            {
//                txProp.SetValue(request, txType);
//            }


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

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(response.seqNo, response, ct);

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
        SignedDataMultiSignatureDto signedDataMultiSignatureDto,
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
            catch (Exception ex)
            {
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

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response, ct);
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

        private async Task<ActionResult<SignedDataMultiSignatureDto>> ProcessActionResultJWT<T_Response>(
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
                return Ok(sdm.ToDto());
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

        #endregion templates

        #region FTP


        private async Task<bool> UploadStringToFtpAsync(string ftpFullPath, string content, string? username = null, string? password = null, string eof = "EOF", bool useBinary = true, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath)) throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = Encoding.UTF8.GetBytes(eof ?? string.Empty);
            var all = new byte[contentBytes.Length + eofBytes.Length];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            Buffer.BlockCopy(eofBytes, 0, all, contentBytes.Length, eofBytes.Length);

            var request = (FtpWebRequest)WebRequest.Create(ftpFullPath);
            request.Method = WebRequestMethods.Ftp.UploadFile;
            request.UseBinary = useBinary;
            request.UsePassive = true;
            request.KeepAlive = false;
            if (!string.IsNullOrEmpty(username))
                request.Credentials = new NetworkCredential(username, password ?? string.Empty);

            // FtpWebRequest APIs don't accept CancellationToken.  Register cancellation to abort the request.
            CancellationTokenRegistration? ctr = null;
            if (ct.CanBeCanceled)
            {
                ctr = ct.Register(() =>
                {
                    try { request.Abort(); } catch { /* ignore */ }
                });
            }

            try
            {
                // GetRequestStreamAsync has no overload taking CancellationToken -> call without ct.
                using (var reqStream = await request.GetRequestStreamAsync().ConfigureAwait(false))
                {
                    // honor cancellation for the write
                    await reqStream.WriteAsync(all, 0, all.Length, ct).ConfigureAwait(false);
                }

                using (var resp = (FtpWebResponse)await request.GetResponseAsync().ConfigureAwait(false))
                {
                    return resp.StatusCode == FtpStatusCode.ClosingData || resp.StatusCode == FtpStatusCode.CommandOK;
                }
            }
            catch (OperationCanceledException)
            {
                // request was cancelled by the token
                return false;
            }
            catch (WebException wex) when (wex.Response is FtpWebResponse ftpResp)
            {
                // 可記 log：ftpResp.StatusDescription
                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                ctr?.Dispose();
            }
        }

        // 新增（放在類別內，其他 helper 方法旁）
        // 使用 HttpClient 上傳字串（會在內容尾加入 EOF 字元或字串）
        private async Task<bool> UploadStringToHttpAsync(string url, string content, string? username = null, string? password = null, string eof = "EOF", CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("url required", nameof(url));

            // 將 EOF 加到內容末端（若不需要改為 eof = ""）
            var payload = (content ?? string.Empty) + eof;

            using var http = new HttpClient(); // 小工具方法：若頻繁呼叫請改為注入 IHttpClientFactory
            using var request = new HttpRequestMessage(HttpMethod.Put, url)
            {
                Content = new StringContent(payload, Encoding.UTF8, "text/plain")
            };

            // 若需要 Basic auth（可選）
            if (!string.IsNullOrEmpty(username))
            {
                var cred = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password ?? string.Empty}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", cred);
            }

            try
            {
                using var resp = await http.SendAsync(request, ct).ConfigureAwait(false);
                return resp.IsSuccessStatusCode;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Place this method inside the IssueController class.
        // Add at top of file: using FluentFTP;
        // 修改：使用 FluentFTP 的正確設定屬性（避免模稜兩可的型別）
        // 放在 IssueController 類別內相同位置，替換原來的 UploadStringWithFluentFtpAsync 實作
        // 改善後：UploadStringWithFluentFtpAsync -> 回傳詳細結果 (Success, ErrorCode, Message)
        // 重點：重試、退避、詳細記錄、明確錯誤代碼
        private async Task<(bool Success, string ErrorCode, string? ErrorMessage)> UploadStringWithFluentFtpAsync(
            string ftpFullPath,
            string content,
            string? username = null,
            string? password = null,
            string eof = "EOF",
            bool acceptAllCerts = false,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath))
                throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            // 定義錯誤代碼（說明）
            // "0000" = success
            // "F001" = invalid uri / auth config
            // "F002" = connect failed
            // "F003" = upload failed (transfer error)
            // "F004" = cancelled
            // "F999" = unknown / final fallback

            Uri uri;
            try
            {
                uri = new Uri(ftpFullPath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Invalid ftpFullPath: {Path}", ftpFullPath);
                return (false, "F001", "Invalid FTP path");
            }

            var host = uri.Host;
            var remotePath = uri.AbsolutePath;
            var port = uri.IsDefaultPort ? 21 : uri.Port;

            // prepare bytes with EOF once
            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = Encoding.UTF8.GetBytes(eof ?? string.Empty);
            var all = new byte[contentBytes.Length + eofBytes.Length];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            Buffer.BlockCopy(eofBytes, 0, all, contentBytes.Length, eofBytes.Length);

            const int maxAttempts = 3;
            int attempt = 0;
            var delayMs = 500;

            while (attempt < maxAttempts)
            {
                attempt++;
                var client = new FluentFTP.FtpClient(host, port);
                try
                {
                    if (!string.IsNullOrEmpty(username))
                    {
                        client.Credentials = new NetworkCredential(username, password ?? string.Empty);
                    }

                    if (uri.Scheme.Equals("ftps", StringComparison.OrdinalIgnoreCase))
                    {
                        client.Config.EncryptionMode = FluentFTP.FtpEncryptionMode.Explicit;
                        client.Config.DataConnectionEncryption = true;
                    }

                    if (acceptAllCerts)
                    {
                        client.Config.ValidateAnyCertificate = true;
                    }

                    _logger.Info("FTP upload attempt {Attempt}/{Max} to {Host}{Path}", attempt, maxAttempts, host, remotePath);

                    // FluentFTP 版本差異：使用同步呼叫包在 Task.Run 以支援 CancellationToken；若有 ConnectAsync，可改用。
                    await Task.Run(() => client.Connect(), ct).ConfigureAwait(false);

                    // 建立遠端目錄（若需要）
                    var dir = System.IO.Path.GetDirectoryName(remotePath)?.Replace('\\', '/');
                    if (!string.IsNullOrEmpty(dir))
                    {
                        // CreateDirectory 可能會拋例外，包在 Task.Run
                        await Task.Run(() => client.CreateDirectory(dir, true), ct).ConfigureAwait(false);
                    }

                    // 上傳資料
                    var status = await Task.Run(() => client.UploadBytes(all, remotePath, FluentFTP.FtpRemoteExists.Overwrite, true), ct).ConfigureAwait(false);

                    await Task.Run(() => client.Disconnect(), CancellationToken.None).ConfigureAwait(false);

                    if (status == FluentFTP.FtpStatus.Success)
                    {
                        _logger.Info("FTP upload succeeded to {Host}{Path} (attempt {Attempt})", host, remotePath, attempt);
                        return (true, "0000", null);
                    }
                    else
                    {
                        _logger.Warn("FTP upload returned status {Status} to {Host}{Path} (attempt {Attempt})", status, host, remotePath, attempt);
                        // 若還有重試次數，繼續
                        if (attempt < maxAttempts)
                            await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        else
                            return (false, "F003", $"Upload failed: {status}");
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.Warn("FTP upload cancelled to {Host}{Path} (attempt {Attempt})", host, remotePath, attempt);
                    try { client.Disconnect(); } catch { }
                    client.Dispose();
                    return (false, "F004", "Operation cancelled");
                }
                //catch (FluentFTP. fauth )
                //{
                //    _logger.Error(fauth, "FTP auth failed to {Host}", host);
                //    try { client.Disconnect(); } catch { }
                //    client.Dispose();
                //    return (false, "F001", "Authentication failed");
                //}
                catch (Exception ex)
                {
                    _logger.Error(ex, "FTP upload exception to {Host}{Path} (attempt {Attempt})", host, remotePath, attempt);
                    try { client.Disconnect(); } catch { }
                    client.Dispose();
                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(delayMs * attempt, CancellationToken.None).ConfigureAwait(false);
                        continue;
                    }
                    return (false, "F002", ex.Message);
                }
                finally
                {
                    // 確保 Dispose（如果尚未）
                    try { client.Dispose(); } catch { }
                }
            }

            return (false, "F999", "Unknown error");
        }

        // 新增：使用 FluentFTP 從 FTP/FTPS 讀取整個文字檔為字串（放在 IssueController 類別內）
        private async Task<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)> ReadStringFromFtpAsync(
            string ftpFullPath,
            string? username = null,
            string? password = null,
            bool acceptAllCerts = false,
            Encoding? encoding = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath))
                throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            encoding ??= Encoding.UTF8;

            Uri uri;
            try
            {
                uri = new Uri(ftpFullPath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Invalid ftpFullPath: {0}", ftpFullPath);
                return (false, null, "F001", "Invalid FTP path");
            }

            var host = uri.Host;
            var remotePath = uri.AbsolutePath;
            var port = uri.IsDefaultPort ? 21 : uri.Port;

            var client = new FluentFTP.FtpClient(host, port);
            try
            {
                if (!string.IsNullOrEmpty(username))
                    client.Credentials = new System.Net.NetworkCredential(username, password ?? string.Empty);

                if (uri.Scheme.Equals("ftps", StringComparison.OrdinalIgnoreCase))
                {
                    client.Config.EncryptionMode = FluentFTP.FtpEncryptionMode.Explicit;
                    client.Config.DataConnectionEncryption = true;
                }

                if (acceptAllCerts)
                    client.Config.ValidateAnyCertificate = true;

                _logger.Info("FTP download connecting to {0}{1}", host, remotePath);

                // 部分 FluentFTP 版本無 async API，使用 Task.Run 包同步呼叫以支援 CancellationToken
                await Task.Run(() => client.Connect(), ct).ConfigureAwait(false);

                // 下載為 bytes（同步 API 包在 Task.Run）
                //var bytes = await Task.Run(() => client.DownloadBytes(remotePath), ct).ConfigureAwait(false);
                var bytes = await Task.Run(() =>
                {
                    // 使用 FluentFTP.OpenRead 來取得資料流，然後讀入 MemoryStream
                    using var rs = client.OpenRead(remotePath);
                    if (rs == null) return Array.Empty<byte>();
                    using var ms = new System.IO.MemoryStream();
                    rs.CopyTo(ms);
                    return ms.ToArray();
                }, ct).ConfigureAwait(false);



                if (bytes == null || bytes.Length == 0)
                {
                    _logger.Warn("FTP download returned empty for {0}", ftpFullPath);
                    return (true, string.Empty, "0000", null);
                }

                var content = encoding.GetString(bytes);
                _logger.Info("FTP download succeeded: {0} (bytes={1})", ftpFullPath, bytes.Length);

                await Task.Run(() => client.Disconnect(), CancellationToken.None).ConfigureAwait(false);

                return (true, content, "0000", null);
            }
            catch (OperationCanceledException)
            {
                try { client.Disconnect(); } catch { }
                client.Dispose();
                _logger.Warn("FTP download cancelled: {0}", ftpFullPath);
                return (false, null, "F004", "Operation cancelled");
            }
            catch (Exception ex)
            {
                try { client.Disconnect(); } catch { }
                client.Dispose();
                _logger.Error(ex, "FTP download error: {0}", ftpFullPath);
                return (false, null, "F002", ex.Message);
            }
            finally
            {
                try { client.Dispose(); } catch { }
            }
        }

        #endregion FTP

        #region bankcredential
        /// <summary>
        /// 儲存指定的銀行憑證訊息。
        /// </summary>
        /// <param name="bankCredential">The bank credential details to be stored. Cannot be null.</param>
        /// <returns>An ActionResult containing a Result_Model that indicates the outcome of the operation.</returns>

        [HttpPost]
        //[HttpPost("/api000/OutGoing/SendCheck")]
        public async Task<ActionResult<Result_Model>> SetBankCredential(BankCredential bankCredential, CancellationToken ct = default)
        {
            string str = JsonConvert.SerializeObject(bankCredential);
            var res = await _dictionaryService.HSET(/*_contextIn,*/ "BankCredential", "_ExchangeCenter", str);
            return Ok(res);
        }
        /// <summary>
        /// 取得目前用於支付處理的銀行憑證。
        /// </summary>
        /// <returns>An <see cref="ActionResult{BankCredential}"/> containing the bank credential if found; otherwise, an
        /// appropriate error response.</returns>

        [HttpGet]
        public async Task<ActionResult<BankCredential>> GetBankCredential(CancellationToken ct = default)
        {
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_ExchangeCenter");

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
        /// 支付銀行指定的受保護標頭資訊。
        /// </summary>
        /// <param name="protectedHeader">The protected header data to be stored. Cannot be null.</param>
        /// <returns>An asynchronous operation that returns an <see cref="ActionResult{Result_Model}"/> containing the result of
        /// the storage operation.</returns>

        [HttpPost]
        public async Task<ActionResult<Result_Model>> SetBankProtectedHeader(NIECheckCommon.Models.ProtectedHeader protectedHeader, CancellationToken ct = default)
        {
            string str = JsonConvert.SerializeObject(protectedHeader);
            var res = await _dictionaryService.HSET(/*_contextIn,*/ "ProtectedHeader", "_ExchangeCenter", str);
            return Ok(res);
        }
        /// <summary>
        /// 取得付款銀行的受保護標頭資訊。
        /// </summary>
        /// <returns>An <see cref="ActionResult{ProtectedHeader}"/> containing the protected header for the paying bank. Returns
        /// a 200 OK response with the header data if found; otherwise, returns a 404 Not Found response.</returns>
        [HttpGet]
        public async Task<ActionResult<NIECheckCommon.Models.ProtectedHeader>> GetBankProtectedHeader(CancellationToken ct = default)
        {
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_ExchangeCenter");
            
            // HGET returns null/empty when nothing has ever been set for this key+field.
            // JsonConvert.DeserializeObject throws ArgumentNullException on a null/empty input (it does NOT
            // return null the way one might expect) - guard explicitly so a fresh/never-configured credential
            // returns a clean 200 OK with a null body instead of an unhandled 500.
            if (string.IsNullOrEmpty(res))
            {
                return Ok(null);
            }

            NIECheckCommon.Models.ProtectedHeader protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res);

            return Ok(protectedHeader);
        }
        #endregion bankcredential


        #region 1.0 API  簽發申請/背書轉讓 銀行=> 電子支票平台
        /// <summary>
        /// (來自銀行) 1.0 API 接收支票相關交易的簽章資料，依據交易類型（簽發、背書、轉存）進行處理，並回傳處理結果。
        /// </summary>
        /// <param name="signedDataMsg">包含簽章資料的請求物件。</param>
        /// <returns>處理結果的 <see cref="SignedDataResponseMsg"/>。</returns>


        [HttpPost("/ECHECK_API/V1/transfer/depECheck")]
        public async Task<ActionResult</*ECheckTransferResponse*/SignedDataMultiSignatureDto>> DepECheck(
        NIECheckCommon.Models.ECheckModelsG.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                ECheckTransferResponse,
                ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>,
                ECheck.Models.API01.UserUnsignedData>(
                signedDataMultiSignatureDto,
                DepECheck1, ct);
            return await ProcessActionResultJWT<ECheckTransferResponse>(outgoingResult);
        }

        private async Task<ActionResult<ECheckTransferResponse>> DepECheck1(
         ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)
        {
            return request.txType switch
            {
                "01" => await UsrSigndCheck(request, ct),
                "02" => await EndorseSignedCheck(request, ct),
                "03" => await DepositSignedCheck(request, ct),
                _ => await Task.FromResult<ActionResult<ECheckTransferResponse>>(
                    Ok(new ECheckTransferResponse
                    {
                        rCode = "9999",
                        rCodeDesc = "Unknown txType"
                    }))
            };
        }
        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> UsrSigndCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)
        {
            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            var signedDataResponseMsg = CreateResponseFromRequest</*SignedDataResponseMsg*/ECheck.Models.API01.ECheckTransferResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "簽發存入託收");

            signedDataResponseMsg.txDateTime = request.txDateTime;
            signedDataResponseMsg.seqNo = request.seqNo;
            signedDataResponseMsg.rCode = "0000";
            signedDataResponseMsg.rCodeDesc = "簽發存入託收";

            //var txListItem = request.ToTxListItem(request,_mapper);

            // Unlike the try block right below, this wasn't wrapped at all - any exception out of
            // ToTxListItem (which now throws instead of silently returning null - see Request.cs) would
            // otherwise crash this action with an unhandled 500 instead of the JSON error response every
            // other failure path in this method returns.
            try
            {
                var mmm = request.ToTxListItem(request, _mapper);
                checkInfoTrace = _mapper.Map<CheckInfoTrace>(/*request.ToTxListItem(request, _mapper)*/mmm);
                //checkInfoTrace = request.ToTxListItem(request, _mapper);
                checkInfoTrace.issueTxResult = "簽發存入託收";
                checkInfoTrace.acceptTxResult = "簽發失敗";
                checkInfoTrace.txTransType = "001";
            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0368";
                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
                signedDataResponseMsg.checkStatus = "簽發失敗";
                return BadRequest(signedDataResponseMsg);
            }

            try
            {
                int duplicateCount = 0;
                int duplicateCountOK = 0;
                if (request.TransData.userSignedSignature == null)
                /* if (false)*/  // disable temparary for debogging
                {
                    signedDataResponseMsg.rCode = "0154";
                    signedDataResponseMsg.rCodeDesc = "發票人簽章值格式不符或不可為空白 ";
                    signedDataResponseMsg.checkStatus = "簽發失敗";
                    return BadRequest(signedDataResponseMsg);
                }
                if (request?.txType != "01")
                {
                    signedDataResponseMsg.rCode = "A036";
                    signedDataResponseMsg.rCodeDesc = "交易類別(txType)缺失或格式不符";
                    signedDataResponseMsg.checkStatus = "簽發失敗";
                    return BadRequest(signedDataResponseMsg);
                }

                // 依規格 肆-三-1.2/1.3：userSignedSignature 為 PKCS#7 簽章封包的 Base64 編碼，
                // 而非 JWS-style {payload, signatures[]} 的 JSON envelope（該格式僅適用於整個 HTTP
                // 訊息本體的 JWS 簽章，參-四）。此處僅驗證 PKCS#7 封包能否正確解析並內嵌 Payload；
                // 實際內容轉換於下方透過 ToUserSignedInfo / ToCheckBaseInfoForUserSigned 完成。
                try
                {
                    var extractedCheck = NIECheckCommon.Common.Pkcs7ContentExtractor.Extract(request.TransData.userSignedSignature);
                    if (extractedCheck.ContentJson == null)
                        throw new InvalidOperationException("PKCS#7 封包未內嵌 Payload。");


                }
                catch (Exception)
                {
                    signedDataResponseMsg.rCode = "A104";
                    signedDataResponseMsg.rCodeDesc = "userSignedSignature 之 PKCS#7 封包解碼或內容還原失敗";
                    signedDataResponseMsg.checkStatus = "簽發失敗";
                    return BadRequest(signedDataResponseMsg);
                }

                CheckDBEx checkDBEx = new();
                {
                    NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned checkBaseInfoForUserSigned = request.TransData.ToCheckBaseInfoForUserSigned(_mapper);

                    #region handle retry request.flagType == true
                    duplicateCountOK = await _context.CheckDBExs
                       .CountAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                                    && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                                    && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                                    , ct);
                    if (duplicateCountOK == 1 && request.flagType == true)
                    {
                        var checkNow = await _context.CheckDBExs
                       .FirstOrDefaultAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                                    && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                                    && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                                    , ct);
                        if (checkNow != null && checkNow.checkStatus.EndsWith("託收"))
                        {
                            signedDataResponseMsg.rCode = "0000";
                            signedDataResponseMsg.rCodeDesc = "交易成功 ";
                            signedDataResponseMsg.checkStatus = checkNow.checkStatus;
                            return Ok(signedDataResponseMsg);
                        }
                        else
                        {
                            signedDataResponseMsg.rCode = " 0017";
                            signedDataResponseMsg.rCodeDesc = "交易結果查詢查無原交易 ";
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            return BadRequest(signedDataResponseMsg);
                        }
                    }
                    else if (duplicateCountOK == 1 && request.flagType == false)
                    {
                        signedDataResponseMsg.rCode = "1074";
                        signedDataResponseMsg.rCodeDesc = "該支票已存在，無法重複開票 ";
                        signedDataResponseMsg.checkStatus = "簽發失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    #endregion  handle retry request.flagType == true


                    duplicateCount = await _context.CheckDBExs
                      .CountAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                                   && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                                   && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                                   && c.checkStatus == "簽發存入託收等待確認"
                                   , ct);

                    checkDBEx.userSignedInfo = _mapper.Map<MapEx.UserSignedInfo>(request.TransData.ToUserSignedInfo(_mapper));
                    checkDBEx.userUnsignedData = _mapper.Map<MapEx.UserUnsignedData>(request.TransData.userUnsignedData);
                    checkDBEx.userUnsignedData.proofs = _mapper.Map<List<MapEx.Proof>>(request.TransData.userUnsignedData.proofs);


                    //checkInfoTrace.checkD = checkDBEx.userSignedInfo.signedPayload.checkBaseInfo.checkD;

                    // Same NOT-NULL-but-optional landmine as NIBankECheck's OutGoingController/InGoingController:
                    // memoList/comment/client_ip are optional at the API level but NOT NULL nvarchar columns on
                    // UserUnsignedData with no default - a caller that omits them (the common case) leaves them
                    // null after the map above, and PostCheckDBEx's SaveChangesAsync below throws "無法插入 NULL
                    // 值到資料行 'memoList'/'comment'/'client_ip'". Default to a single space (matches
                    // CheckInfoDB.comment's existing convention in XChangeDBModels.cs).
                    if (checkDBEx.userUnsignedData != null)
                    {
                        checkDBEx.userUnsignedData.memoList ??= " ";
                        checkDBEx.userUnsignedData.comment ??= " ";
                        checkDBEx.userUnsignedData.client_ip ??= " ";

                        // The wholesale Map<MapEx.UserUnsignedData>(...) above can leave a stray non-null
                        // bankCheck/bonds child object on the destination even when the client's request
                        // didn't include one (a plain check submission has no "bankCheck"/"bonds" key at
                        // all). This is the exact same landmine EndorseSignedCheck/DepositSignedCheck already
                        // guard against further down with an explicit "if (source.bankCheck == null)" check
                        // before mapping field-by-field - this path just does the whole object in one Map(...)
                        // call, so it never got that guard. EF Core then tries to INSERT that stray child row
                        // and fails on its NOT NULL columns (BankCheck.applicationID/applicationName, ...;
                        // Bonds.tender/tenderingCode/... - both [Required] with no default) that a plain
                        // check never populates. Null both out to match what the client actually sent.
                        // (proofs is a List<Proof> - a stray empty list inserts nothing, so it's not at risk
                        // the same way; discntInfo has no client-DTO counterpart to map from at all.)
                        if (request.TransData.userUnsignedData.bankCheck == null)
                        {
                            checkDBEx.userUnsignedData.bankCheck = null;
                        }
                        if (request.TransData.userUnsignedData.bonds == null)
                        {
                            checkDBEx.userUnsignedData.bonds = null;
                        }
                    }
                    _mapper.Map<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned, CheckDBEx>(checkBaseInfoForUserSigned, checkDBEx);
                    checkDBEx.checkStatus = "簽發存入託收等待確認"; // pending confirm

                    if (duplicateCount > 0 && request.flagType == false)
                    {
                        signedDataResponseMsg.rCode = "1074";
                        signedDataResponseMsg.rCodeDesc = "該支票已存在，無法重複開票 ";
                        signedDataResponseMsg.checkStatus = "簽發失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                }

                DepAccountResponse depAccountResponseAPI20 = new();
                var userSignedInfo = request.TransData.ToUserSignedInfo(_mapper);
                #region Send API 2.0 to bank
                {
                    ECheck.Models.API02.UserUnsignedData userUnsignedData = new();
                    // Was mapping request.TransData.userUnsignedData (API01.UserUnsignedData - the whole
                    // envelope: checkInfo/bonds/proofs/bankCheck/comment/client_ip) straight into
                    // API02.CheckInfo - a type with no configured (or sensible) map, since the two shapes
                    // don't correspond. Needs the nested .checkInfo (API01.CheckInfo), which does have a
                    // CreateMap<API01.CheckInfo, API02.CheckInfo> configured above.
                    userUnsignedData.checkInfo = _mapper.Map<ECheck.Models.API02.CheckInfo>(request.TransData.userUnsignedData.checkInfo);

                    userUnsignedData.proofs = _mapper.Map<List<ECheck.Models.API02.Proof>>(request.TransData.userUnsignedData.proofs);
                    userUnsignedData.endorsement = null;
                    userUnsignedData.memoList = null;
                    userUnsignedData.client_ip = null;


                    ECheck.Models.API02.TransData transData = new();
                    transData.userUnsignedData = userUnsignedData;
                    transData.userSignedInfo = _mapper.Map<ECheck.Models.API02.UserSignedInfoDepAccount>(userSignedInfo); // BUGFIX: was a direct assignment from the shared API02.UserSignedInfo (userSignedInfo local, from request.TransData.ToUserSignedInfo) into what transData.userSignedInfo now is (UserSignedInfoDepAccount, since transData's declared type was fixed to the depAccount-specific ECheck.Models.API02.TransData just above) - needs the mapper, not a direct assignment.

                    checkDBEx.checkStatus = "簽發存入託收等待確認";
                    //DepAccountResponse depAccountResponse = new();
                    //var v = request.TransData.ToUserSignedInfo(_mapper);
                    var outgoingResult = await DepAccount(transData, userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7), request.txType, ct);
                    depAccountResponseAPI20 = ProcessActionResult<DepAccountResponse>(
                    outgoingResult, depAccountResponseAPI20);


                    if (depAccountResponseAPI20.rCode == "0000")
                    {
                        checkDBEx.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                        var responseSave = await _checkDBExsController.PostCheckDBEx(checkDBEx, ct);
                        if (responseSave.Result is CreatedAtActionResult Saved && Saved.Value is MapEx.CheckDBEx SavedData) { }
                        else if (responseSave.Result is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData) { }
                        else if (responseSave.Value is MapEx.CheckDBEx directData) { }
                        else if (responseSave.Result is BadRequestObjectResult bad)
                        {
                            // 失敗：400
                            var error = bad.Value;
                            signedDataResponseMsg.rCode = "0367";
                            signedDataResponseMsg.rCodeDesc = "發生資料存取錯誤，請洽詢相關單位";
                            signedDataResponseMsg.checkStatus = "資料庫保存失敗";
                            //return BadRequest(signedDataResponseMsg);
                        }
                        else if (responseSave.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                        {
                            // 其他 2xx 成功碼
                            var data = obj.Value;
                        }
                        else
                        {
                            signedDataResponseMsg.rCode = "0368";
                            signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            //return BadRequest(signedDataResponseMsg);
                        }

                        #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking （改用背景任務送出，不再 await、不再阻擋 Response 1）
                        {
                            // P3（MsgECheck／申請訊息通知）依規格應該在「平台回覆 Response 1 給發動銀行後」才開始計時，
                            // 不能像之前那樣在回 Response 1 之前用 await 卡住等它——它自己最長可能重試到當日 16:00
                            // （要30秒逾時》5分鐘重送 x2》改為每小時整點重試，見 SignedDataHelper.SendPayloadAPI05Save1Async）。
                            // 這裡只先把發 API 5.0 所需的純資料算好/Map 好（不包含任何 Scoped 的 _context/_mapper
                            // 等物件，都在 enqueue 之前就做完），包成一個工作項目丟進 IBackgroundTaskQueue，實際發送
                            // 交給 QueuedHostedService 用它自己全新的 DI scope 執行，與這次 HTTP 請求的 scope 完全脫鉤。

                            var v1 = request.TransData.ToUserSignedInfo(_mapper);
                            var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                            {
                                orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                {
                                    orgSourceID = "9990000",
                                    orgSeqNo = depAccountResponseAPI20?.seqNo,
                                    orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                },
                                checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
                                txResult = signedDataResponseMsg.rCode
                            };
                            var destBankCode05 = v1.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7);
                            var checkDbExIdForNotify = checkDBEx.Id;

                            await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                            {
                                var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                try
                                {
                                    // 用全新 scope 建一個全新的 IssueController 實例來呼叫 MsgECheck——不能沿用
                                    // this，原本這個 Controller 實例綁定的是這次 HTTP 請求的 scope，Response 1
                                    // 送出後它的 _context/_mapper 等 Scoped 依賴隨時可能已被 dispose。
                                    var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                    var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                    var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                    if (msgECheckResponseAPI50.rCode == "0000")
                                    {
                                        bgLogger.LogInformation(
                                            "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）成功。",
                                            checkDbExIdForNotify);
                                    }
                                    else
                                    {
                                        // 目前 checkDBEx/Response 1 都已經樂觀地標成「簽發存入託收」，不會因為
                                        // 這裡失敗而回頭改——沿用呼叫端原本的行為，這裡先只記警告，讓之後要補
                                        // 「P3 失敗要不要回頭修正 checkStatus」的邏輯有記錄可查。
                                        bgLogger.LogWarning(
                                            "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                            checkDbExIdForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    bgLogger.LogError(ex, "IssueController（背景）：checkDBEx.Id={CheckDBExId} 執行 P3 通知時發生例外。", checkDbExIdForNotify);
                                }
                            });
                        }
                        #endregion
                        if (signedDataResponseMsg.rCode == "0000")
                        {
                            checkInfoTrace.issueTxResult = "簽發存入託收";
                            checkDBEx.checkStatus = "簽發存入託收";
                            var resPut = await _checkDBExsController.PutCheckDBEx(checkDBEx.Id, checkDBEx, ct);

                            signedDataResponseMsg.checkStatus = "簽發存入託收";
                            checkInfoTrace.issueTxResult = signedDataResponseMsg.checkStatus;
                            return Ok(signedDataResponseMsg);
                        }
                        else
                        {
                            signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                            signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            return BadRequest(signedDataResponseMsg);
                        }
                    }
                    else if (depAccountResponseAPI20.rCode == "A304")
                    {
                        #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking（改用背景任務送出，不再 await、不再阻擋 Response 1）
                        {
                            // 跟上面「0000」分支一樣改成背景佇列送出——這裡更單純：MsgECheck 的結果本來就
                            // 沒有被用來決定要回什麼（下面一律回 BadRequest／「簽發失敗」），純粹是通知收受
                            // 銀行用，不需要等它、也不該卡住 Response 1。
                            // 另外：這個分支本來就沒有呼叫 PostCheckDBEx，checkDBEx.Id 這時還是預設值，
                            // 所以下面 log 用 checkDBEx.checkNo 識別交易，不用 Id。

                            var v1 = request.TransData.ToUserSignedInfo(_mapper);
                            var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                            {
                                orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                {
                                    orgSourceID = "9990000",
                                    orgSeqNo = depAccountResponseAPI20?.seqNo,
                                    orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                },
                                checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
                                txResult = depAccountResponseAPI20?.rCode
                            };
                            var destBankCode05 = v1.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7);
                            var checkNoForNotify = checkDBEx.checkNo;

                            await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                            {
                                var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                try
                                {
                                    var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                    var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                    var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                    if (msgECheckResponseAPI50.rCode == "0000")
                                    {
                                        bgLogger.LogInformation(
                                            "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）成功。",
                                            checkNoForNotify);
                                    }
                                    else
                                    {
                                        bgLogger.LogWarning(
                                            "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                            checkNoForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    bgLogger.LogError(ex, "IssueController（背景）：checkNo={CheckNo} 的 A304 分支執行 P3 通知時發生例外。", checkNoForNotify);
                                }
                            });
                        }
                        #endregion
                        signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                        signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                        signedDataResponseMsg.checkStatus = "簽發失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    else
                    {
                        signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                        signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                        signedDataResponseMsg.checkStatus = "簽發失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                }
                #endregion Send API 2.0 to bank
            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0368";
                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
                signedDataResponseMsg.checkStatus = "簽發失敗";
                return BadRequest(signedDataResponseMsg);
            }

        }
            



            //if (depAccountResponseAPI20.rCode == "A304") goto overtimeSuccess;

            //if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is DepAccountResponse createdData0)
            //{
            //    depAccountResponseAPI20 = createdData0;
            //}
            //else if (outgoingResult.Result is OkObjectResult ok && ok.Value is DepAccountResponse okData)
            //{
            //    depAccountResponseAPI20 = okData;
            //}
            //else if (outgoingResult.Value is DepAccountResponse directData)
            //{
            //    depAccountResponseAPI20 = directData;
            //}
            //else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse error)
            //{
            //    // 失敗：400
            //    //var error = bad.Value;
            //    if (error.rCode == "A304") goto overtimeSuccess; // 允許背書轉讓存入託收，若銀行回覆 A304
            //    signedDataResponseMsg.rCode = error.rCode;
            //    signedDataResponseMsg.rCodeDesc = error.rCodeDesc;
            //    return BadRequest(signedDataResponseMsg);
            //}
            //else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
            //{
            //    // 其他 2xx 成功碼
            //    var data = obj.Value;
            //}
            //else
            //{
            //    // 其他失敗情況（404/500...）
            //    // 失敗：400
            //    //var error = bad.Value;
            //    signedDataResponseMsg.rCode = "0368";
            //    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
            //    signedDataResponseMsg.checkStatus = "背書轉讓失敗";
            //    return BadRequest(signedDataResponseMsg);
            //}

            // 簽發存入託收
            //    if (depAccountResponseAPI20.rCode == "0000")
            //        checkDBEx.checkStatus = "簽發存入託收等待確認"; //"03"; // confirmed normal

            //    //}
            //    #endregion  Send API 2.0 to bank
            //    #region Save check to DB
            //overtimeSuccess:
            //    checkDBEx.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
            //    var res = await _checkDBExsController.PostCheckDBEx(checkDBEx);
            //             // 成功：201 Created（最常見於 POST）
            //    if (res.Result is CreatedAtActionResult created && created.Value is MapEx.CheckDBEx createdData)
            //    {
            //        // createdData 就是回傳物件
            //        // created.StatusCode == 201
            //    }
            //    else if (res.Result is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData)
            //    {
            //        // 另一種成功情況：200 OK
            //    }
            //    else if (res.Value is MapEx.CheckDBEx directData)
            //    {
            //        // 若 controller 直接回傳 Value（無包裝 ObjectResult）
            //    }
            //    else if (res.Result is BadRequestObjectResult bad)
            //    {
            //        // 失敗：400
            //        var error = bad.Value;
            //        signedDataResponseMsg.rCode = "0367";
            //        signedDataResponseMsg.rCodeDesc = "發生資料存取錯誤，請洽詢相關單位";
            //        signedDataResponseMsg.checkStatus = "資料庫保存失敗";
            //        return BadRequest(signedDataResponseMsg);
            //    }
            //    else if (res.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
            //    {
            //        // 其他 2xx 成功碼
            //        var data = obj.Value;
            //    }
            //    else
            //    {
            //        // 其他失敗情況（404/500...）
            //        // 失敗：400
            //        //var error = bad.Value;
            //        signedDataResponseMsg.rCode = "0368";
            //        signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
            //        signedDataResponseMsg.checkStatus = "簽發失敗";
            //        return BadRequest(signedDataResponseMsg);
            //    }
            //    #endregion Save check to DB

            //    #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking 
            //    { 
            //        MsgECheckResponse msgECheckResponseAPI50 = new();
            //        if (depAccountResponseAPI20?.rCode == "0000" || depAccountResponseAPI20?.rCode == "A304")
            //        {

            //            //var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
            //            var v1 = request.TransData.ToUserSignedInfo(_mapper);
            //            ECheck.Models.API05.UserUnsignedData userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
            //            {
            //                orgTxInfo = new ECheck.Models.API05.OrgTxInfo
            //                {
            //                    orgSourceID = "9990000",
            //                    orgSeqNo = depAccountResponseAPI20?.seqNo,
            //                    orgTxDateTime = depAccountResponseAPI20?.txDateTime
            //                },
            //                checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
            //                txResult = /*"簽發存入託收"*/depAccountResponseAPI20?.rCode
            //            };
            //            var res_API05 = await MsgECheck(userUnsignedData_API05, v1.signedPayload.payeeInfo.payeeBkCod.Substring(2,7) , "06");

            //            msgECheckResponseAPI50 = ProcessActionResult<MsgECheckResponse>(res_API05, msgECheckResponseAPI50);
            //            //if (res_API05.Result is CreatedAtActionResult created0 && created0.Value is MsgECheckResponse createdData0)
            //            //{
            //            //    msgECheckResponseAPI50 = createdData0;
            //            //}
            //            //else if (res_API05.Result is OkObjectResult ok && ok.Value is MsgECheckResponse okData)
            //            //{
            //            //    msgECheckResponseAPI50 = okData;
            //            //}
            //            //else if (res_API05.Value is MsgECheckResponse directData)
            //            //{
            //            //    msgECheckResponseAPI50 = directData;
            //            //}
            //            //else if (res_API05.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
            //            //{
            //            //    // 失敗：400
            //            //    //var error = bad.Value;
            //            //    checkInfoTrace.issueTxResult = "簽發存入託收";
            //            //    signedDataResponseMsg.rCode = error.rCode;
            //            //    signedDataResponseMsg.rCodeDesc = error.rCodeDesc;
            //            //    checkInfoTrace.acceptTxResult = "簽發存入託收失敗";
            //            //    return BadRequest(signedDataResponseMsg);
            //            //}
            //            //else if (res_API05.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
            //            //{
            //            //    // 其他 2xx 成功碼
            //            //    var data = obj.Value;
            //            //}
            //            //else
            //            //{
            //            //    // 其他失敗情況（404/500...）
            //            //    // 失敗：400
            //            //    //var error = bad.Value;
            //            //    checkInfoTrace.issueTxResult = "簽發存入託收";
            //            //    checkInfoTrace.acceptTxResult = "簽發存入託收失敗";
            //            //    signedDataResponseMsg.rCode = "0368";
            //            //    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
            //            //    //signedDataResponseMsg.checkStatus = "簽發存入失敗";
            //            //    return BadRequest(signedDataResponseMsg);
            //            //}

            //            //if (msgECheckResponseAPI50.rCode == "0000")
            //            //{
            //            //    checkInfoTrace.issueTxResult = "簽發存入託收";
            //            //    checkDBEx.checkStatus = "簽發存入託收";
            //            //    var resPut = await _checkDBExsController.PutCheckDBEx(checkDBEx.Id, checkDBEx);
            //            //}
            //            //else
            //            //{
            //            //    checkInfoTrace.issueTxResult = "簽發存入託收";
            //            //    checkInfoTrace.acceptTxResult = "簽發存入託收失敗";
            //            //    signedDataResponseMsg.rCode = msgECheckResponseAPI50.rCode;
            //            //    signedDataResponseMsg.rCodeDesc = msgECheckResponseAPI50.rCodeDesc;
            //            //    return BadRequest(signedDataResponseMsg); 
            //            //}
            //        }
            //    }

            //    #endregion 「申請訊息通知」API 訊息規格  handshaking 

            //    //signedDataResponseMsg.checkStatus = "簽發存入託收";
            //    //checkInfoTrace.issueTxResult = signedDataResponseMsg.checkStatus;
            //    //return Ok(signedDataResponseMsg);

            //    if (depAccountResponseAPI20?.rCode == "0000")
            //    {
            //        checkInfoTrace.issueTxResult = "簽發存入託收";
            //        checkDBEx.checkStatus = "簽發存入託收";
            //        var resPut = await _checkDBExsController.PutCheckDBEx(checkDBEx.Id, checkDBEx);

            //        signedDataResponseMsg.checkStatus = "簽發存入託收";
            //        checkInfoTrace.issueTxResult = signedDataResponseMsg.checkStatus;
            //        Ok(signedDataResponseMsg);
            //    } else /*if(depAccountResponseAPI20?.rCode == "A304")*/
            //    {
            //        signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
            //        signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20 ?.rCodeDesc;
            //        signedDataResponseMsg.checkStatus = "簽發失敗";
            //        return BadRequest(signedDataResponseMsg);
            //    }

            //}
            //catch (DbUpdateConcurrencyException ex)
            //{
            //    signedDataResponseMsg.rCode = "0368";
            //    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
            //    return BadRequest(signedDataResponseMsg);

            //}
            //catch (Exception ex)
            //{
            //    // Was plain ex.Message - for a DbUpdateException (e.g. from PostCheckDBEx's
            //    // SaveChangesAsync, which has no try/catch of its own) that's always EF Core's generic
            //    // "An error occurred while saving the entity changes. See the inner exception for details."
            //    // wrapper text, hiding the actual SQL/constraint error in ex.InnerException.
            //    signedDataResponseMsg.rCode = "0368";
            //    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
            //    return BadRequest(signedDataResponseMsg);
            //}
            //finally
            //{
            //    //if(signedDataResponseMsg.rCode !="0000")
            //    //await UpdateSignedDataResponseAsync<ECheck.Models.API01.ECheckTransferResponse>(request.seqNo, signedDataResponseMsg);

            //}

      
        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> EndorseSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)
        {
            //SignedDataResponseMsg signedDataResponseMsg = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            var signedDataResponseMsg = CreateResponseFromRequest</*SignedDataResponseMsg*/ECheck.Models.API01.ECheckTransferResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "背書轉讓存入託收");

            //var signedDataResponseMsg = JsonCloner.DeepClone<Request<SignedDataPayload>, SignedDataResponseMsg>(request);
            signedDataResponseMsg.txDateTime = request.txDateTime;
            signedDataResponseMsg.seqNo = request.seqNo;
            signedDataResponseMsg.rCode = "0000";
            signedDataResponseMsg.rCodeDesc = "背書轉讓存入託收";

            checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
            checkInfoTrace.issueTxResult = "背書轉讓存入託收";
            checkInfoTrace.acceptTxResult = "背書轉讓失敗";
            checkInfoTrace.txTransType = "002";
            try
            {
                if (request?.TransData.endorserSignedSignature == null)
                {
                    signedDataResponseMsg.rCode = "0155 ";
                    signedDataResponseMsg.rCodeDesc = "背書人資訊格式不符或不可為空白 ";
                    return BadRequest(signedDataResponseMsg);
                }

                if (request?.txType != "02")
                {
                    signedDataResponseMsg.rCode = "A036";
                    signedDataResponseMsg.rCodeDesc = "交易類別(txType)缺失或格式不符";
                    signedDataResponseMsg.checkStatus = "背書轉讓存入託收失敗";
                    return BadRequest(signedDataResponseMsg);
                }

                // 依規格 肆-三-1.2/1.4：endorserSignedSignature 為 PKCS#7 簽章封包的 Base64 編碼，
                // 而非 JWS-style {payload, signatures[]} 的 JSON envelope。此處僅驗證 PKCS#7 封包
                // 能否正確解析並內嵌 Payload；實際內容轉換於下方透過 ToCheckBaseInfoForEndorser 完成。
                try
                {
                    var extractedCheck = NIECheckCommon.Common.Pkcs7ContentExtractor.Extract(request?.TransData?.endorserSignedSignature);
                    if (extractedCheck.ContentJson == null)
                        throw new InvalidOperationException("PKCS#7 封包未內嵌 Payload。");
                }
                catch (Exception)
                {
                    signedDataResponseMsg.rCode = "A104";
                    signedDataResponseMsg.rCodeDesc = "endorserSignedSignature 之 PKCS#7 封包解碼或內容還原失敗";
                    signedDataResponseMsg.checkStatus = "背書轉讓存入託收失敗";
                    return BadRequest(signedDataResponseMsg);
                }

                MapEx.CheckDBEx checkDBEx = new();
                try
                {
                    int duplicateCount = 0;
                    int duplicateCountOK = 0;
                    MapEx.CheckBaseInfoForEndorser checkBaseInfoForUserSigned = request.TransData.ToCheckBaseInfoForEndorser(_mapper);

                    #region handle retry request.flagType == true
                    duplicateCountOK = await _context.CheckDBExs
                       .CountAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                                    && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                                    && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                                    , ct);
                    if (duplicateCountOK == 1 && request.flagType == true)
                    {
                        var checkNow = await _context.CheckDBExs
                       .FirstOrDefaultAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                                    && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                                    && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                                    , ct);
                        if (checkNow != null && checkNow.checkStatus.EndsWith("託收"))
                        {
                            signedDataResponseMsg.rCode = "0000";
                            signedDataResponseMsg.rCodeDesc = "交易成功 ";
                            signedDataResponseMsg.checkStatus = checkNow.checkStatus;
                            return Ok(signedDataResponseMsg);
                        }
                        else
                        {
                            signedDataResponseMsg.rCode = " 0017";
                            signedDataResponseMsg.rCodeDesc = "交易結果查詢查無原交易 ";
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            return BadRequest(signedDataResponseMsg);
                        }
                    }
                    //else if (duplicateCountOK == 1 && request.flagType == false)
                    //{
                    //    signedDataResponseMsg.rCode = "1074";
                    //    signedDataResponseMsg.rCodeDesc = "該支票已存在，無法重複開票 ";
                    //    signedDataResponseMsg.checkStatus = "簽發失敗";
                    //    return BadRequest(signedDataResponseMsg);
                    //}
                    #endregion  handle retry request.flagType == true
                    duplicateCount = await _context.CheckDBExs
                    .CountAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                               && checkBaseInfoForUserSigned.checkD == c.checkD
                               && checkBaseInfoForUserSigned.currCod == c.currCod
                               && checkBaseInfoForUserSigned.amt == c.amt
                               && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                               && checkBaseInfoForUserSigned.checkType == c.checkType
                               && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo, ct);
                    if (duplicateCount > 1)
                    {
                        signedDataResponseMsg.rCode = "0366";
                        signedDataResponseMsg.rCodeDesc = "資料無法正確判讀";
                        signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    var checkDBExExisted = await _context.CheckDBExs.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.checkNo == checkBaseInfoForUserSigned.checkNo
                               && checkBaseInfoForUserSigned.checkD == c.checkD
                               && checkBaseInfoForUserSigned.currCod == c.currCod
                               && checkBaseInfoForUserSigned.amt == c.amt
                               && checkBaseInfoForUserSigned.payingBkCod == c.payingBkCod
                               && checkBaseInfoForUserSigned.checkType == c.checkType
                               && checkBaseInfoForUserSigned.drwrAcctNo == c.drwrAcctNo
                               );
                    if (checkDBExExisted == null)
                    {
                        signedDataResponseMsg.rCode = "0361";
                        signedDataResponseMsg.rCodeDesc = "交易支票不在資料庫中，請您確認輸入資料無誤";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    var res = await _checkDBExsController.GetCheckDBEx(checkDBExExisted.Id);

                   

                    // 成功：201 Created（最常見於 POST）
                    if (res.Result is CreatedAtActionResult created && created.Value is MapEx.CheckDBEx createdData)
                    {
                        checkDBExExisted = createdData;
                    }
                    else if (res.Result is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData)
                    {
                        checkDBExExisted = okData;
                    }
                    else if (res.Value is MapEx.CheckDBEx directData)
                    {
                        checkDBExExisted = directData;
                    }
                    else if (res.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        signedDataResponseMsg.rCode = error.rCode;
                        signedDataResponseMsg.rCodeDesc = error.rCodeDesc;
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    else if (res.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        signedDataResponseMsg.rCode = "0368";
                        signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    if (checkDBExExisted.userUnsignedData.checkInfo.payeeOnly)
                    {
                        signedDataResponseMsg.rCode = "1078";
                        signedDataResponseMsg.rCodeDesc = "支票禁止背書轉讓";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    // V4 Phase 3 R3（P.65）：經平台註記為押標金用途的電子本行支票不得背書轉讓
                    // （招標機關仍可對其作廢、退回、提示——那些走其他 API/case，不受這裡影響）。
                    // 押標註記的判斷依據是 userUnsignedData.bonds 是否非 null（簽發時 txType="01" 且
                    // checkType="62" 才會帶入 bonds，見 API1.cs 的 Bonds 類別與 BondDTO.cs/API13.cs
                    // 既有的押標金查詢基礎設施）。沿用既有的 1078（支票禁止背書轉讓）錯誤碼，因為
                    // 這本質上也是「禁止背書轉讓」的一種情形，只是觸發原因不同，rCodeDesc 另外說明
                    // 原因以便銀行端區分。
                    if (checkDBExExisted.userUnsignedData.bonds != null)
                    {
                        signedDataResponseMsg.rCode = "1078";
                        signedDataResponseMsg.rCodeDesc = "押標金用途電子本行支票不得背書轉讓";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    if (checkDBExExisted.userUnsignedData.endorsement?.Count > 10)
                    {
                        signedDataResponseMsg.rCode = "1085";
                        signedDataResponseMsg.rCodeDesc = "轉讓已超過10 次，不得背書轉讓";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    #region unsigneddata


                    checkDBExExisted.endorseSignedInfo = _mapper.Map<MapEx.EndorseSignedInfo>(request.TransData.ToEndorseSignedInfo(_mapper));

                    ECheck.Models.API02.UserUnsignedData API02userUnsignedData = new();
                    var DBuserUnsignedData = checkDBExExisted.userUnsignedData;
                    API02userUnsignedData.checkInfo = _mapper.Map<ECheck.Models.API02.CheckInfo>(request.TransData.userUnsignedData.checkInfo);

                    #region EndorsementHistory
                    ECheck.Models.API02.EndorseSignedInfo endorseSignedInfo = request.TransData.ToEndorseSignedInfo(_mapper);
                    ECheck.Models.API02.EndorsementHistory endorseHistory = new();
                    if (DateTime.TryParseExact(
                            endorseSignedInfo?.signedPayload?.endorserInfo?.trnsfDate,
                            "yyyyMMdd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out var trnsfDate) &&
                        trnsfDate.Date > DateTime.Today)
                    {
                        signedDataResponseMsg.rCode = "1075";
                        signedDataResponseMsg.rCodeDesc = "轉讓日期不可大於當日";
                        signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                        return BadRequest(signedDataResponseMsg);
                    }
                    // endorseHistory.trnsfDate (the EF entity's own [Required] string column) was
                    // never populated here - only the local `trnsfDate` DateTime above (used solely
                    // for the "not in the future" validation) was ever assigned, so this row always
                    // saved with a NULL trnsfDate and failed the NOT NULL constraint on every attempt,
                    // which is why SeqNoGenerator's retry loop (sharing this SaveChangesAsync call)
                    // exhausted all 3 retries identically instead of succeeding on a retry.
                    endorseHistory.trnsfDate = endorseSignedInfo.signedPayload.endorserInfo.trnsfDate;
                    // endorseHistory.userSigValue (another [Required] string column, "發票人的簽章值")
                    // was likewise never populated - same NOT NULL failure, just surfaced one column
                    // later once trnsfDate was fixed. Per Pkcs7ContentExtractor.ExtractedContent's own
                    // doc comment, SignatureValueBase64 is exactly the value the spec calls userSigndValue,
                    // extracted from the 發票人 PKCS#7 packet (userSignedSignature).
                    endorseHistory.userSigValue = NIECheckCommon.Common.Pkcs7ContentExtractor
                        .Extract(endorseSignedInfo.endorserSignedSignature)?.SignatureValueBase64;

                    endorseHistory.endorserInfo = new ECheck.Models.API02.HistoryEndorserInfo
                    {
                        endorserName = endorseSignedInfo.signedPayload.endorserInfo.endorserName,
                        endorserBank = endorseSignedInfo.signedPayload.endorserInfo.endorserBank,
                        endorserAcct = endorseSignedInfo.signedPayload.endorserInfo.endorserAcct
                    };
                    endorseHistory.endorseeInfo = new ECheck.Models.API02.HistoryEndorseeInfo
                    {
                        endorseeBkCod = endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod,
                        endorseeAcctInfo = endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo,
                        maskName = endorseSignedInfo.signedPayload.endorseeInfo.endorseeNo == "03" ? "" : request.TransData.userUnsignedData.checkInfo.maskName
                    };
                    // V4 Phase 0 第 6 項／Phase 3 R4：逐筆記載這一手背書當時的 payeeOnly 快照
                    // （見 API2.cs EndorsementHistory.payeeOnly 的完整說明與已知限制）。
                    endorseHistory.payeeOnly = checkDBExExisted.userUnsignedData.checkInfo.payeeOnly;

                    List<ECheck.Models.API02.EndorsementHistory> endorsements = new();
                    if (checkDBExExisted.userUnsignedData.endorsement != null)
                    {
                        endorsements = _mapper.Map<List<ECheck.Models.API02.EndorsementHistory>>(checkDBExExisted.userUnsignedData.endorsement);
                    }
                    endorsements.Add(endorseHistory);

                    if (checkDBExExisted.userUnsignedData.endorsement == null)
                    {
                        checkDBExExisted.userUnsignedData.endorsement = new();
                    }

                    checkDBExExisted.userUnsignedData.endorsement.Add(_mapper.Map<MapEx.EndorsementHistory>(endorseHistory));
                    API02userUnsignedData.endorsement = endorsements;

                    #endregion EndorsementHistory

                    #region proof
                    if (request.TransData.userUnsignedData.proofs == null
                        || request.TransData.userUnsignedData.proofs.Count == 0)
                    { }
                    else
                    {
                        if (checkDBExExisted.userUnsignedData.proofs == null)
                        {
                            checkDBExExisted.userUnsignedData.proofs = new();
                        }
                        checkDBExExisted.userUnsignedData.proofs.AddRange(_mapper.Map<List<MapEx.Proof>>(request.TransData.userUnsignedData.proofs));


                        // API02.UserUnsignedData's own parameterless constructor ("new()" a few
                        // lines above) leaves proofs null - no field initializer, unlike
                        // checkDBExExisted.userUnsignedData.proofs which gets the "??= new()" guard
                        // just above. Calling .AddRange(...) straight on that null reference threw
                        // NullReferenceException the first time this request actually carried a
                        // non-empty proofs array (the surrounding if/else above only runs this block
                        // when it's non-empty).
                        API02userUnsignedData.proofs ??= new();
                        API02userUnsignedData.proofs.AddRange(_mapper.Map<List<ECheck.Models.API02.Proof>>(checkDBExExisted.userUnsignedData.proofs));


                    }

                    #endregion proof

                    #region bonds
                    if (request.TransData.userUnsignedData.bonds == null)
                    { }
                    else
                    {
                        checkDBExExisted.userUnsignedData.bonds = _mapper.Map<MapEx.Bonds>(request.TransData.userUnsignedData.bonds);

                        API02userUnsignedData.bonds = _mapper.Map<ECheck.Models.API02.Bonds>(checkDBExExisted.userUnsignedData.bonds);
                    }
                    #endregion bonds

                    #region bankCheck
                    if (request.TransData.userUnsignedData.bankCheck == null)
                    {
                    }
                    else
                    {
                        checkDBExExisted.userUnsignedData.bankCheck = _mapper.Map<MapEx.BankCheck>(request.TransData.userUnsignedData.bankCheck);

                        API02userUnsignedData.bankCheck = _mapper.Map<ECheck.Models.API02.BankCheck>(checkDBExExisted.userUnsignedData.bankCheck);
                    }
                    #endregion bankCheck

                    #region others
                    API02userUnsignedData.comment = request.TransData.userUnsignedData.comment;
                    API02userUnsignedData.client_ip = request.TransData.userUnsignedData.client_ip;
                    API02userUnsignedData.memoList = "";

                    checkDBExExisted.userUnsignedData.comment = request.TransData.userUnsignedData.comment;
                    checkDBExExisted.userUnsignedData.client_ip = request.TransData.userUnsignedData.client_ip;
                    #endregion others
                    #endregion unsigneddata
                    #region Send API 2.0 to bank
                    // 準備要送出的訊息（Send API 2.0） to bank

                  
                    DepAccountResponse depAccountResponseAPI20 = new();
                  
                    {
                       
                        ECheck.Models.API02.TransData transData = new();
                        transData.userSignedInfo = _mapper.Map<ECheck.Models.API02.UserSignedInfoDepAccount>(checkDBExExisted.userSignedInfo);
                        transData.userUnsignedData = API02userUnsignedData;
                        transData.endorserSignedInfo = _mapper.Map<ECheck.Models.API02.EndorseSignedInfoDepAccount>(checkDBExExisted.endorseSignedInfo);
                        transData.userSignedSignature = "na";
                      

                        checkDBExExisted.checkStatus = "背書轉讓存入託收等待確認";
                        var outgoingResult = await DepAccount(/*API02userUnsignedData*/transData,/* userSignedInfo.signedPayload.payeeInfo.payeeBkCod*/request.sourceID, request.txType);
                        depAccountResponseAPI20 = ProcessActionResult<DepAccountResponse>(
                        outgoingResult, depAccountResponseAPI20);


                        #region p3
                        if (depAccountResponseAPI20.rCode == "0000")
                        {
                            checkDBEx.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                            var res2 = await _checkDBExsController.PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted /*checkDBEx*/, ct);
                            if (res2 is NoContentResult){}
                            else if (res2 is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData) { }
                            else if (res2 is BadRequestObjectResult bad)
                            {
                                var error = bad.Value;
                                signedDataResponseMsg.rCode = "0367";
                                signedDataResponseMsg.rCodeDesc = " 發生資料存取錯誤，請洽詢相關單位";
                                signedDataResponseMsg.checkStatus = "資料庫保存失敗";
                                //return BadRequest(signedDataResponseMsg);
                            }
                            else if (res2 is NotFoundResult)
                            {
                                signedDataResponseMsg.rCode = "0367";
                                signedDataResponseMsg.rCodeDesc = "發生資料存取錯誤，請洽詢相關單位 ";
                                signedDataResponseMsg.checkStatus = "資料庫保存失敗";
                                //return BadRequest(signedDataResponseMsg);
                            }
                            else if (res2 is ObjectResult obj && obj.StatusCode is >= 200 and < 300) { }
                            else
                            {
                                signedDataResponseMsg.rCode = "0368";
                                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                                signedDataResponseMsg.checkStatus = "其他失敗情況";
                                //return BadRequest(signedDataResponseMsg);
                            }
                            #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking （改用背景任務送出，不再 await、不再阻擋 Response 1）
                            {
                                // P3（MsgECheck／申請訊息通知）依規格應該在「平台回覆 Response 1 給發動銀行後」才開始計時，
                                // 不能像之前那樣在回 Response 1 之前用 await 卡住等它——它自己最長可能重試到當日 16:00
                                // （要30秒逾時》5分鐘重送 x2》改為每小時整點重試，見 SignedDataHelper.SendPayloadAPI05Save1Async）。
                                // 這裡只先把發 API 5.0 所需的純資料算好/Map 好（不包含任何 Scoped 的 _context/_mapper
                                // 等物件，都在 enqueue 之前就做完），包成一個工作項目丟進 IBackgroundTaskQueue，實際發送
                                // 交給 QueuedHostedService 用它自己全新的 DI scope 執行，與這次 HTTP 請求的 scope 完全脫鉤。

                                var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
                                var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                {
                                    orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                    {
                                        orgSourceID = "9990000",
                                        orgSeqNo = depAccountResponseAPI20?.seqNo,
                                        orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                    },
                                    //checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
                                    checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.signedPayload.checkBaseInfo),
                                    txResult = signedDataResponseMsg.rCode
                                };
                                var destBankCode05 = v1.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7);
                                var checkDbExIdForNotify = checkDBEx.Id;

                                await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                {
                                    var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                    try
                                    {
                                        // 用全新 scope 建一個全新的 IssueController 實例來呼叫 MsgECheck——不能沿用
                                        // this，原本這個 Controller 實例綁定的是這次 HTTP 請求的 scope，Response 1
                                        // 送出後它的 _context/_mapper 等 Scoped 依賴隨時可能已被 dispose。
                                        var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                        var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                        var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                        if (msgECheckResponseAPI50.rCode == "0000")
                                        {
                                            bgLogger.LogInformation(
                                                "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）成功。",
                                                checkDbExIdForNotify);
                                        }
                                        else
                                        {
                                            // 目前 checkDBEx/Response 1 都已經樂觀地標成「簽發存入託收」，不會因為
                                            // 這裡失敗而回頭改——沿用呼叫端原本的行為，這裡先只記警告，讓之後要補
                                            // 「P3 失敗要不要回頭修正 checkStatus」的邏輯有記錄可查。
                                            bgLogger.LogWarning(
                                                "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                checkDbExIdForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        bgLogger.LogError(ex, "IssueController（背景）：checkDBEx.Id={CheckDBExId} 執行 P3 通知時發生例外。", checkDbExIdForNotify);
                                    }
                                });
                            }
                            #endregion Send API 5.0 to bank
                            if (signedDataResponseMsg.rCode == "0000")
                            {
                                checkInfoTrace.issueTxResult = "背書轉讓存入託收";
                                checkDBEx.checkStatus = "背書轉讓存入託收";
                                var resPut = await _checkDBExsController.PutCheckDBEx(checkDBEx.Id, checkDBEx, ct);

                                signedDataResponseMsg.checkStatus = "背書轉讓存入託收";
                                checkInfoTrace.issueTxResult = signedDataResponseMsg.checkStatus;
                                return Ok(signedDataResponseMsg);
                            }
                            else
                            {
                                signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                                signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                                return BadRequest(signedDataResponseMsg);
                            }
                        }
                        else if (depAccountResponseAPI20.rCode == "A304")
                        {
                            #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking（改用背景任務送出，不再 await、不再阻擋 Response 1）
                            {
                                // 跟上面「0000」分支一樣改成背景佇列送出——這裡更單純：MsgECheck 的結果本來就
                                // 沒有被用來決定要回什麼（下面一律回 BadRequest／「簽發失敗」），純粹是通知收受
                                // 銀行用，不需要等它、也不該卡住 Response 1。
                                // 另外：這個分支本來就沒有呼叫 PostCheckDBEx，checkDBEx.Id 這時還是預設值，
                                // 所以下面 log 用 checkDBEx.checkNo 識別交易，不用 Id。

                                var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
                                var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                {
                                    orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                    {
                                        orgSourceID = "9990000",
                                        orgSeqNo = depAccountResponseAPI20?.seqNo,
                                        orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                    },
                                    checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.signedPayload.checkBaseInfo),
                                    txResult = depAccountResponseAPI20?.rCode
                                };
                                var destBankCode05 = v1.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7);
                                var checkNoForNotify = checkDBEx.checkNo;

                                await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                {
                                    var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                    try
                                    {
                                        var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                        var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                        var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                        if (msgECheckResponseAPI50.rCode == "0000")
                                        {
                                            bgLogger.LogInformation(
                                                "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）成功。",
                                                checkNoForNotify);
                                        }
                                        else
                                        {
                                            bgLogger.LogWarning(
                                                "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                checkNoForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        bgLogger.LogError(ex, "IssueController（背景）：checkNo={CheckNo} 的 A304 分支執行 P3 通知時發生例外。", checkNoForNotify);
                                    }
                                });
                            }
                            #endregion
                            signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                            signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            return BadRequest(signedDataResponseMsg);
                        }
                        else
                        {
                            signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                            signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                            signedDataResponseMsg.checkStatus = "簽發失敗";
                            return BadRequest(signedDataResponseMsg);
                        }

                        #endregion p3


                    }
                    #endregion  Send API 2.0 to bank
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    signedDataResponseMsg.rCode = "0368";
                    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位: " + ex.Message;
                    return BadRequest(signedDataResponseMsg);
                }
                catch (Exception ex)
                {
                    signedDataResponseMsg.rCode = "0368";
                    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位: " + ex.Message;
                    return BadRequest(signedDataResponseMsg);
                }
            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0368";
                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位: " + ex.Message;
                return BadRequest(signedDataResponseMsg);
            }

        }

        /// <summary>
        /// EndorseSignedCheck 在改用背景佇列解耦 P3（MsgECheck／Request 3）之前的原始同步版本（2026-10-20 停用），
        /// 保留作為備份／對照，目前沒有任何地方呼叫這個方法。這段舊邏輯有「P3 時序架構問題」一節
        /// 所述的既有 bug：MsgECheck（Request 3，通知收受銀行）的結果被直接拿來決定要不要讓這裡的
        /// Response 1（背書轉讓本身）回 BadRequest——即使背書轉讓本身（Request 2／DB 存檔）早就已經
        /// 成功，只是單純通知收受銀行失敗，就把整個交易回報成失敗。現行版本（EndorseSignedCheck
        /// 本體裡的同一個 #region）已改用背景佇列解除這個耦合，這裡只保留舊版做對照，不應再被呼叫。
        /// </summary>
        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> EndorseSignedCheck_SendApi50AndFinalize_Legacy(
            ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request,
            ECheck.Models.API01.ECheckTransferResponse signedDataResponseMsg,
            MapEx.CheckDBEx checkDBEx,
            MapEx.CheckDBEx checkDBExExisted,
            DepAccountResponse depAccountResponseAPI20)
        {
                    #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking 
                    {
                        MsgECheckResponse msgECheckResponseAPI50 = new();
                        if (depAccountResponseAPI20?.rCode == "0000" || depAccountResponseAPI20?.rCode == "A304")
                        {
                            var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
                            ECheck.Models.API05.UserUnsignedData userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                            {
                                orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                {
                                    orgSourceID = "9990000",
                                    orgSeqNo = depAccountResponseAPI20?.seqNo,
                                    orgTxDateTime = depAccountResponseAPI20.txDateTime
                                },
                                checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.signedPayload.checkBaseInfo),
                                txResult = "背書轉讓存入託收"
                            };
                            var res_API05 = await MsgECheck(userUnsignedData_API05, v1.signedPayload.endorseeInfo.endorseeBkCod.Substring(2,7),"06");
                            if (res_API05.Result is CreatedAtActionResult created0 && created0.Value is MsgECheckResponse createdData0)
                            {
                                msgECheckResponseAPI50 = createdData0;
                            }
                            else if (res_API05.Result is OkObjectResult ok && ok.Value is MsgECheckResponse okData)
                            {
                                msgECheckResponseAPI50 = okData;
                            }
                            else if (res_API05.Value is MsgECheckResponse directData)
                            {
                                msgECheckResponseAPI50 = directData;
                            }
                            else if (res_API05.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                            {
                                // 失敗：400
                                //var error = bad.Value;

                                signedDataResponseMsg.rCode = error.rCode;
                                signedDataResponseMsg.rCodeDesc = error.rCodeDesc;
                                return BadRequest(signedDataResponseMsg);
                            }
                            else if (res_API05.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                            {
                                // 其他 2xx 成功碼
                                var data = obj.Value;
                            }
                            else
                            {
                                // 其他失敗情況（404/500...）
                                // 失敗：400
                                //var error = bad.Value;
                                signedDataResponseMsg.rCode = "0368";
                                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                                signedDataResponseMsg.checkStatus = "背書轉讓失敗";
                                return BadRequest(signedDataResponseMsg);
                            }

                            {
                                checkDBEx.checkStatus = "背書轉讓存入託收";
                                checkDBExExisted.checkStatus = "背書轉讓存入託收";
                                checkDBEx.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                                var res2 = await _checkDBExsController.PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted /*checkDBEx*/);
                                if (res2 is NoContentResult)
                                {
                                    signedDataResponseMsg.checkStatus = "背書轉讓存入託收";
                                    return Ok(signedDataResponseMsg);
                                    // 成功：204
                                }
                            }
                        }

                    }

                    #endregion 「申請訊息通知」API 訊息規格  handshaking 
                    signedDataResponseMsg.checkStatus = "背書轉讓存入託收";
                    return Ok(signedDataResponseMsg);
        }
        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> DepositSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)
        {
            //SignedDataResponseMsg signedDataResponseMsg = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            var signedDataResponseMsg = CreateResponseFromRequest</*SignedDataResponseMsg*/ECheck.Models.API01.ECheckTransferResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "改存存入託收");

            //var signedDataResponseMsg = JsonCloner.DeepClone<Request<SignedDataPayload>, SignedDataResponseMsg>(request);
            signedDataResponseMsg.txDateTime = request.txDateTime;
            signedDataResponseMsg.seqNo = request.seqNo;
            signedDataResponseMsg.rCode = "0000";
            signedDataResponseMsg.rCodeDesc = "改存存入託收";

            checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
            checkInfoTrace.issueTxResult = "改存存入託收";
            checkInfoTrace.acceptTxResult = "改存失敗";
            checkInfoTrace.txTransType = "003";
            try
            {
                if (request?.TransData.depositCheckInfo == null)
                {
                    signedDataResponseMsg.rCode = "0167";
                    signedDataResponseMsg.rCodeDesc = "改存後執票人資訊格式不符或不可為空白";
                    return BadRequest(signedDataResponseMsg);
                }

                if (request?.txType != "03")
                {
                    signedDataResponseMsg.rCode = "A036";
                    signedDataResponseMsg.rCodeDesc = "交易類別(txType)缺失或格式不符";
                    signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                    return BadRequest(signedDataResponseMsg);
                }

                MapEx.CheckDBEx checkDBEx = new();
                try
                {
                    MapEx.CheckBaseInfoForDeposit checkBaseInfoForDeposit = request.TransData.ToCheckBaseInfoForDeposit(_mapper);

                    var duplicateCount = await _context.CheckDBExs
                     .CountAsync(c => c.checkNo == checkBaseInfoForDeposit.checkNo
                                && checkBaseInfoForDeposit.checkD == c.checkD
                                && checkBaseInfoForDeposit.currCod == c.currCod
                                && checkBaseInfoForDeposit.amt == c.amt
                                && checkBaseInfoForDeposit.payingBkCod == c.payingBkCod
                                && checkBaseInfoForDeposit.checkType == c.checkType
                                && checkBaseInfoForDeposit.drwrAcctNo == c.drwrAcctNo, ct);
                    if (duplicateCount <= 0 || duplicateCount > 1)
                    {
                        signedDataResponseMsg.rCode = "0366";
                        signedDataResponseMsg.rCodeDesc = "資料無法正確判讀";
                        signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    var checkDBExExisted = await _context.CheckDBExs
                     .FirstOrDefaultAsync(c => c.checkNo == checkBaseInfoForDeposit.checkNo
                                && checkBaseInfoForDeposit.checkD == c.checkD
                                && checkBaseInfoForDeposit.currCod == c.currCod
                                && checkBaseInfoForDeposit.amt == c.amt
                                && checkBaseInfoForDeposit.payingBkCod == c.payingBkCod
                                && checkBaseInfoForDeposit.checkType == c.checkType
                                && checkBaseInfoForDeposit.drwrAcctNo == c.drwrAcctNo
                                );
                    if (checkDBExExisted == null)
                    {
                        signedDataResponseMsg.rCode = "0361";
                        signedDataResponseMsg.rCodeDesc = "交易支票不在資料庫中，請您確認輸入資料無誤";
                        signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    var res = await _checkDBExsController.GetCheckDBEx(checkDBExExisted.Id);
                    // 成功：201 Created（最常見於 POST）
                    if (res.Result is CreatedAtActionResult created && created.Value is MapEx.CheckDBEx createdData)
                    {
                        checkDBExExisted = createdData;
                    }
                    else if (res.Result is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData)
                    {
                        checkDBExExisted = okData;
                    }
                    else if (res.Value is MapEx.CheckDBEx directData)
                    {
                        checkDBExExisted = directData;
                    }
                    else if (res.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;

                        signedDataResponseMsg.rCode = error.rCode;
                        signedDataResponseMsg.rCodeDesc = error.rCodeDesc;
                        return BadRequest(signedDataResponseMsg);
                    }
                    else if (res.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        signedDataResponseMsg.rCode = "0368";
                        signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    #region check holderName  tang 20261203

                    var depositCheckInfo = _mapper.Map<ECheck.Models.API02.DepositCheckInfoDepAccount>(request.TransData.depositCheckInfo);
                    var name = depositCheckInfo.holderInfo.holderName;
                    var ID = depositCheckInfo.holderInfo.holderNo;
                    var t =  checkDBExExisted.comparePayeeNo(name,ID);

                    if (t == false)
                    {
                        signedDataResponseMsg.rCode = "0369";
                        signedDataResponseMsg.rCodeDesc = "改存後執票人資訊與原交易支票不符，請您確認輸入資料無誤";
                        signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                        return BadRequest(signedDataResponseMsg);
                    }

                    #endregion check holderName
                    //checkDBExExisted.userSignedInfo.signedPayload.payeeInfo.payeeIdNo

                    #region unsigneddata

                    ECheck.Models.API02.UserUnsignedData API02userUnsignedData = new();
                    var DBuserUnsignedData = checkDBExExisted.userUnsignedData;
                    API02userUnsignedData.checkInfo = _mapper.Map<ECheck.Models.API02.CheckInfo>(request.TransData.userUnsignedData.checkInfo);

                    #region EndorsementHistory
                    ECheck.Models.API02.EndorseSignedInfo endorseSignedInfo = request.TransData.ToEndorseSignedInfo(_mapper);
                    if (endorseSignedInfo != null)
                    {
                        ECheck.Models.API02.EndorsementHistory endorseHistory = new();
                        // trnsfDate is a [Required] string column on the EF entity - must be set
                        // explicitly or the save fails NOT NULL, same as the block above.
                        endorseHistory.trnsfDate = endorseSignedInfo.signedPayload.endorserInfo.trnsfDate;
                        // Same fix as the block above: userSigValue is [Required] too. Extracted
                        // from endorserSignedSignature, not userSignedSignature - the latter is now
                        // nullable (EndorseSignedCheck never collects it for an endorsement, and
                        // Pkcs7ContentExtractor.Extract throws ArgumentNullException on a null input),
                        // and endorserSignedSignature is the one actually guaranteed present here.
                        endorseHistory.userSigValue = NIECheckCommon.Common.Pkcs7ContentExtractor
                            .Extract(endorseSignedInfo.endorserSignedSignature)?.SignatureValueBase64;
                        endorseHistory.endorserInfo = new ECheck.Models.API02.HistoryEndorserInfo
                        {
                            endorserName = endorseSignedInfo.signedPayload.endorserInfo.endorserName,
                            endorserBank = endorseSignedInfo.signedPayload.endorserInfo.endorserBank,
                            endorserAcct = endorseSignedInfo.signedPayload.endorserInfo.endorserAcct
                        };
                        endorseHistory.endorseeInfo = new ECheck.Models.API02.HistoryEndorseeInfo
                        {
                            endorseeBkCod = endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod,
                            endorseeAcctInfo = endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo,
                            maskName = endorseSignedInfo.signedPayload.endorseeInfo.endorseeNo == "03" ? "" : request.TransData.userUnsignedData.checkInfo.maskName
                        };
                        // V4 Phase 0 第 6 項／Phase 3 R4：逐筆記載這一手背書當時的 payeeOnly 快照
                        // （見 API2.cs EndorsementHistory.payeeOnly 的完整說明與已知限制）。
                        endorseHistory.payeeOnly = checkDBExExisted.userUnsignedData.checkInfo.payeeOnly;

                        List<ECheck.Models.API02.EndorsementHistory> endorsements = new();
                        if (checkDBExExisted.userUnsignedData.endorsement != null)
                        {
                            endorsements = _mapper.Map<List<ECheck.Models.API02.EndorsementHistory>>(checkDBExExisted.userUnsignedData.endorsement);
                        }
                        endorsements.Add(endorseHistory);

                        if (checkDBExExisted.userUnsignedData.endorsement == null)
                        {
                            checkDBExExisted.userUnsignedData.endorsement = new();
                        }

                        checkDBExExisted.userUnsignedData.endorsement.Add(_mapper.Map<MapEx.EndorsementHistory>(endorseHistory));
                        API02userUnsignedData.endorsement = endorsements;
                    }

                    #endregion EndorsementHistory

                    #region proof
                    if (request.TransData.userUnsignedData.proofs == null
                        || request.TransData.userUnsignedData.proofs.Count == 0)
                    {

                    }
                    else
                    {
                        if (checkDBExExisted.userUnsignedData.proofs == null)
                        {
                            checkDBExExisted.userUnsignedData.proofs = new();
                        }
                        checkDBExExisted.userUnsignedData.proofs.AddRange(_mapper.Map<List<MapEx.Proof>>(request.TransData.userUnsignedData.proofs));


                        // API02.UserUnsignedData's own parameterless constructor ("new()" a few
                        // lines above) leaves proofs null - no field initializer, unlike
                        // checkDBExExisted.userUnsignedData.proofs which gets the "??= new()" guard
                        // just above. Calling .AddRange(...) straight on that null reference threw
                        // NullReferenceException the first time this request actually carried a
                        // non-empty proofs array (the surrounding if/else above only runs this block
                        // when it's non-empty).
                        API02userUnsignedData.proofs ??= new();
                        API02userUnsignedData.proofs.AddRange(_mapper.Map<List<ECheck.Models.API02.Proof>>(checkDBExExisted.userUnsignedData.proofs));


                    }

                    #endregion proof

                    #region bonds


                    if (request.TransData.userUnsignedData.bonds == null)
                    {
                    }
                    else
                    {
                        checkDBExExisted.userUnsignedData.bonds = _mapper.Map<MapEx.Bonds>(request.TransData.userUnsignedData.bonds);

                        API02userUnsignedData.bonds = _mapper.Map<ECheck.Models.API02.Bonds>(checkDBExExisted.userUnsignedData.bonds);
                    }
                    #endregion bonds

                    #region bankCheck
                    if (request.TransData.userUnsignedData.bankCheck == null)
                    {
                    }
                    else
                    {
                        checkDBExExisted.userUnsignedData.bankCheck = _mapper.Map<MapEx.BankCheck>(request.TransData.userUnsignedData.bankCheck);

                        API02userUnsignedData.bankCheck = _mapper.Map<ECheck.Models.API02.BankCheck>(checkDBExExisted.userUnsignedData.bankCheck);
                    }
                    #endregion bankCheck

                    #region others
                    API02userUnsignedData.comment = request.TransData.userUnsignedData.comment;
                    API02userUnsignedData.client_ip = request.TransData.userUnsignedData.client_ip;
                    API02userUnsignedData.memoList = "";

                    checkDBExExisted.userUnsignedData.comment = request.TransData.userUnsignedData.comment;
                    checkDBExExisted.userUnsignedData.client_ip = request.TransData.userUnsignedData.client_ip;
                    #endregion others
                    #endregion unsigneddata


                    #region Send API 2.0 to bank
                    // 準備要送出的訊息（Send API 2.0） to bank

                    //var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();
                    DepAccountResponse depAccountResponseAPI20 = new();
                    {

                        //var userSignedInfo = request.TransData.ToUserSignedInfo(_mapper);
                       
                        {
                            ECheck.Models.API02.UserUnsignedData userUnsignedData = new();
                            // Same fix as UsrSigndCheck above: needs the nested .checkInfo, not the whole
                            // API01.UserUnsignedData envelope, which has no (and shouldn't have a) map into
                            // API02.CheckInfo.
                            userUnsignedData.checkInfo = _mapper.Map<ECheck.Models.API02.CheckInfo>(request.TransData.userUnsignedData.checkInfo);
                            userUnsignedData.endorsement = null;
                            userUnsignedData.memoList = null;
                            userUnsignedData.client_ip = null;


                            ECheck.Models.API02.TransData transData = new();
                            transData.userUnsignedData = /*userUnsignedData*/API02userUnsignedData;
                            //transData.userSignedInfo = userSignedInfo;
                            transData.depositCheckInfo = _mapper.Map<ECheck.Models.API02.DepositCheckInfoDepAccount>(request.TransData.depositCheckInfo); // BUGFIX: was a direct assignment from request.TransData.depositCheckInfo (depECheck's API01.DepositCheckInfo) into transData.depositCheckInfo (DepositCheckInfoDepAccount, since transData is the depAccount-specific ECheck.Models.API02.TransData) - unrelated classes, needs the mapper (see AutoMapperProfile.cs for the new API01.DepositCheckInfo -> DepositCheckInfoDepAccount map this relies on).

                            if (transData.depositCheckInfo.holderInfo.holderBkCod != checkDBExExisted.getPayeeBankCod())
                            {
                                transData.userSignedInfo = _mapper.Map<ECheck.Models.API02.UserSignedInfoDepAccount>(checkDBExExisted.userSignedInfo);
                                transData.endorserSignedInfo = _mapper.Map<ECheck.Models.API02.EndorseSignedInfoDepAccount>(checkDBExExisted.endorseSignedInfo);
                            }

                            checkDBExExisted.checkStatus = "改存存入託收等待確認";
                            //DepAccountResponse depAccountResponse = new();
                            //var v = request.TransData.ToUserSignedInfo(_mapper);
                            //var outgoingResult = await DepAccount(transData, userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2,7), request.txType);
                            var outgoingResult = await DepAccount(transData, transData.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7), request.txType, ct);
                            depAccountResponseAPI20 = ProcessActionResult<DepAccountResponse>(
                            outgoingResult, depAccountResponseAPI20);

                            //----------------------------------------------------------------------------------------------------
                            #region p3
                            if (depAccountResponseAPI20.rCode == "0000")
                            {
                                checkDBEx.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                                var res2 = await _checkDBExsController.PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted /*checkDBEx*/, ct);
                                if (res2 is NoContentResult) { }
                                else if (res2 is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData) { }
                                else if (res2 is BadRequestObjectResult bad)
                                {
                                    var error = bad.Value;
                                    signedDataResponseMsg.rCode = "0367";
                                    signedDataResponseMsg.rCodeDesc = " 發生資料存取錯誤，請洽詢相關單位";
                                    signedDataResponseMsg.checkStatus = "資料庫保存失敗";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                else if (res2 is NotFoundResult)
                                {
                                    signedDataResponseMsg.rCode = "0367";
                                    signedDataResponseMsg.rCodeDesc = "發生資料存取錯誤，請洽詢相關單位 ";
                                    signedDataResponseMsg.checkStatus = "資料庫保存失敗";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                else if (res2 is ObjectResult obj && obj.StatusCode is >= 200 and < 300) { }
                                else
                                {
                                    signedDataResponseMsg.rCode = "0368";
                                    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                                    signedDataResponseMsg.checkStatus = "其他失敗情況";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking （改用背景任務送出，不再 await、不再阻擋 Response 1）
                                {
                                    // P3（MsgECheck／申請訊息通知）依規格應該在「平台回覆 Response 1 給發動銀行後」才開始計時，
                                    // 不能像之前那樣在回 Response 1 之前用 await 卡住等它——它自己最長可能重試到當日 16:00
                                    // （要30秒逾時》5分鐘重送 x2》改為每小時整點重試，見 SignedDataHelper.SendPayloadAPI05Save1Async）。
                                    // 這裡只先把發 API 5.0 所需的純資料算好/Map 好（不包含任何 Scoped 的 _context/_mapper
                                    // 等物件，都在 enqueue 之前就做完），包成一個工作項目丟進 IBackgroundTaskQueue，實際發送
                                    // 交給 QueuedHostedService 用它自己全新的 DI scope 執行，與這次 HTTP 請求的 scope 完全脫鉤。

                                    
                                    var v1 = request.TransData.ToCheckBaseInfoForDeposit(_mapper);
                                    var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                    {
                                        orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                        {
                                            orgSourceID = "9990000",
                                            orgSeqNo = depAccountResponseAPI20?.seqNo,
                                            orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                        },
                                        //checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
                                        checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.depositCheckInfo.checkBaseInfo),
                                        txResult = signedDataResponseMsg.rCode
                                    };
                                    var destBankCode05 = v1.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7);
                                    var checkDbExIdForNotify = checkDBEx.Id;

                                    await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                    {
                                        var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                        try
                                        {
                                            // 用全新 scope 建一個全新的 IssueController 實例來呼叫 MsgECheck——不能沿用
                                            // this，原本這個 Controller 實例綁定的是這次 HTTP 請求的 scope，Response 1
                                            // 送出後它的 _context/_mapper 等 Scoped 依賴隨時可能已被 dispose。
                                            var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                            var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                            var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                            if (msgECheckResponseAPI50.rCode == "0000")
                                            {
                                                bgLogger.LogInformation(
                                                    "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）成功。",
                                                    checkDbExIdForNotify);
                                            }
                                            else
                                            {
                                                // 目前 checkDBEx/Response 1 都已經樂觀地標成「簽發存入託收」，不會因為
                                                // 這裡失敗而回頭改——沿用呼叫端原本的行為，這裡先只記警告，讓之後要補
                                                // 「P3 失敗要不要回頭修正 checkStatus」的邏輯有記錄可查。
                                                bgLogger.LogWarning(
                                                    "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                    checkDbExIdForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            bgLogger.LogError(ex, "IssueController（背景）：checkDBEx.Id={CheckDBExId} 執行 P3 通知時發生例外。", checkDbExIdForNotify);
                                        }
                                    });
                                }
                                #endregion Send API 5.0 to bank
                                if (signedDataResponseMsg.rCode == "0000")
                                {
                                    checkInfoTrace.issueTxResult = "改存存入託收";
                                    checkDBEx.checkStatus = "改存存入託收";
                                    var resPut = await _checkDBExsController.PutCheckDBEx(checkDBEx.Id, checkDBEx, ct);

                                    signedDataResponseMsg.checkStatus = "改存存入託收";
                                    checkInfoTrace.issueTxResult = signedDataResponseMsg.checkStatus;
                                    return Ok(signedDataResponseMsg);
                                }
                                else
                                {
                                    signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                                    signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                    signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                                    return BadRequest(signedDataResponseMsg);
                                }
                            }
                            else if (depAccountResponseAPI20.rCode == "A304")
                            {
                                #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking（改用背景任務送出，不再 await、不再阻擋 Response 1）
                                {
                                    // 跟上面「0000」分支一樣改成背景佇列送出——這裡更單純：MsgECheck 的結果本來就
                                    // 沒有被用來決定要回什麼（下面一律回 BadRequest／「簽發失敗」），純粹是通知收受
                                    // 銀行用，不需要等它、也不該卡住 Response 1。
                                    // 另外：這個分支本來就沒有呼叫 PostCheckDBEx，checkDBEx.Id 這時還是預設值，
                                    // 所以下面 log 用 checkDBEx.checkNo 識別交易，不用 Id。

                                    //var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
                                    var v1 = request.TransData.ToCheckBaseInfoForDeposit(_mapper);
                                    var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                    {
                                        orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                        {
                                            orgSourceID = "9990000",
                                            orgSeqNo = depAccountResponseAPI20?.seqNo,
                                            orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                        },
                                        checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.depositCheckInfo.checkBaseInfo),
                                        txResult = depAccountResponseAPI20?.rCode
                                    };
                                    //var destBankCode05 = v1.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7);
                                    var destBankCode05 = v1.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7);
                                    var checkNoForNotify = checkDBEx.checkNo;

                                    await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                    {
                                        var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                        try
                                        {
                                            var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                            var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                            var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                            if (msgECheckResponseAPI50.rCode == "0000")
                                            {
                                                bgLogger.LogInformation(
                                                    "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）成功。",
                                                    checkNoForNotify);
                                            }
                                            else
                                            {
                                                bgLogger.LogWarning(
                                                    "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                    checkNoForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            bgLogger.LogError(ex, "IssueController（背景）：checkNo={CheckNo} 的 A304 分支執行 P3 通知時發生例外。", checkNoForNotify);
                                        }
                                    });
                                }
                                #endregion
                                signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                                signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                                return BadRequest(signedDataResponseMsg);
                            }
                            else
                            {
                                signedDataResponseMsg.rCode = depAccountResponseAPI20?.rCode;
                                signedDataResponseMsg.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                signedDataResponseMsg.checkStatus = "改存存入託收失敗";
                                return BadRequest(signedDataResponseMsg);
                            }

                            #endregion p3
                            //----------------------------------------------------------------------------------------------------


                        }
                    }
                    #endregion  Send API 2.0 to bank
;
                }
                catch (ArgumentNullException ex)
                {
                    signedDataResponseMsg.rCode = "0368";
                    signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                    return BadRequest(signedDataResponseMsg);
                }

            }
            catch (DbUpdateConcurrencyException ex)
            {
                signedDataResponseMsg.rCode = "0368";
                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(signedDataResponseMsg);
            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0368";
                signedDataResponseMsg.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(signedDataResponseMsg);
            }
        }



        #endregion 1.0 API

        #region API 2.0  (二) 「帳號確認及存入託收」 電子支票平台  => 銀行  ECheck.Models.API02
        /// <summary>
        /// 帳號確認及存入託收
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="destId"></param>
        /// <param name="txType"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        //public async Task<ActionResult<DepAccountResponse>> DepAccount([FromBody] ECheck.Models.API02.UserUnsignedData userUnsignedData, string destId, string? txType = null)
        public async Task<ActionResult<DepAccountResponse>> DepAccount([FromBody] ECheck.Models.API02.TransData transData, string destId, string? txType = null, CancellationToken ct = default)
        {
            //return await SendMessageWrapperAsync<
            //      DepAccountResponse,
            //      DepAccountRequest<ECheck.Models.API02.UserUnsignedData>,
            //      ECheck.Models.API02.UserUnsignedData>(
            //      userUnsignedData,
            //      destId,
            //      txType,
            //      DepAccount1);

            DepAccountRequest<ECheck.Models.API02.UserUnsignedData> request = new();
            request.destID = destId;
            request.sourceID = "9990000";
            request.txType = txType ?? "01";
            request.seqNo = await _seqNoGenerator.GenerateAsync(ct);
            request.TransData.userUnsignedData = transData.userUnsignedData;
            request.TransData.endorserSignedSignature = null;
            request.TransData.userSignedSignature = null;
            if (txType == "01") request.TransData.userSignedInfo = transData.userSignedInfo;
            if(txType == "02") request.TransData.endorserSignedInfo  = transData.endorserSignedInfo;
            if (txType == "03")
            {
                request.TransData.depositCheckInfo = transData.depositCheckInfo;
                if(transData.endorserSignedInfo != null) request.TransData.endorserSignedInfo = transData.endorserSignedInfo;
                if (transData.userSignedInfo != null) request.TransData.userSignedInfo = transData.userSignedInfo;
            }
            //request.TransData.depositCheckInfo = transData.depositCheckInfo;
            //request.TransData.endorserSignedSignature = null;
            //request.TransData.userSignedSignature= null;

            //Response.Headers.Add("X-sourceID", request?.destID);
            //Response.Headers.Add("X-seqNo", request?.seqNo);


            Func<DepAccountRequest<ECheck.Models.API02.UserUnsignedData>, CancellationToken, Task<ActionResult<DepAccountResponse>>> processFunc = async (SignedDataPayload, innerCt) =>
            {
                return await DepAccount1(request, innerCt);
            };
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                      
            var (success, response) = await HandleMessageAsync<DepAccountRequest<ECheck.Models.API02.UserUnsignedData>, DepAccountResponse, SignedDataMsgDB>(
           request,
            processFunc,
            msg => JsonCloner.DeepClone<DepAccountRequest<ECheck.Models.API02.UserUnsignedData>, DepAccountResponse>(msg),
            msg => JsonCloner.DeepClone<DepAccountRequest<ECheck.Models.API02.UserUnsignedData>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);
            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            if (!success) return BadRequest(response);

            bool updateSuccess = await UpdateSignedDataResponseAsync<DepAccountResponse>(request.seqNo, response, ct);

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

        private async Task<ActionResult<DepAccountResponse>> DepAccount1(DepAccountRequest<ECheck.Models.API02.UserUnsignedData> request, CancellationToken ct = default)
        {
            DepAccountResponse depAccountResponse = CreateResponseFromRequest<DepAccountResponse>(request,
             "0000", "帳號確認及存入託收");

            try
            {
                checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, _mapper));
                checkInfoTrace.issueTxResult = "帳號確認及存入託收";
                checkInfoTrace.acceptTxResult = "帳號確認及存入託收失敗";
            }
            catch (Exception ex)
            {
                depAccountResponse.rCode = "0368";
                depAccountResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
                return BadRequest(depAccountResponse);
            }

            try
            {
                //MsgECheckRequest<ECheck.Models.API05.UserUnsignedData>
                //request3 = new MsgECheckRequest<ECheck.Models.API05.UserUnsignedData>
                //{
                //    sourceID = "9990000",
                //    destID = request.destID, //checkInfoDB.payeeBkCod,//request.destID,
                //    txType = "06", //交易結果通知
                //    bizDate = DateTimeOffset.Now.ToString("yyyyMMdd"),
                //    seqNo = await _seqNoGenerator.GenerateAsync(),
                //    flagType = false,
                //};
                //var v = request.TransData.ToUserSignedInfo(_mapper);
                //ECheck.Models.API05.UserUnsignedData userUnsignedData05 = new ECheck.Models.API05.UserUnsignedData
                //{
                //    orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                //    {
                //        orgSourceID = request2.sourceID,
                //        orgSeqNo = request2.seqNo,
                //        orgTxDateTime = request2.txDateTime
                //    },
                //    checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v.signedPayload.checkBaseInfo),
                //    txResult = "簽發存入託收"
                //};

                var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                if (bank0 == default)
                {
                    depAccountResponse.rCode = "0362";
                    depAccountResponse.rCodeDesc = "提示行代號不存在 ";
                    return BadRequest(depAccountResponse);
                }


                string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                fullUrlOrRelativePath += "/ECHECK_API/V1/transfer/depAccount";
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                             // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API02.UserUnsignedData, Identity_DbContext, DepAccountResponse>
                        (fullUrlOrRelativePath,
                        _context,
                        /*unsignedDataPayload2_1*/request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: /*CancellationToken.None*/cts.Token);

                    // handshaking, ignore response
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is DepAccountResponse createdData0)
                    {
                        depAccountResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is DepAccountResponse okData)
                    {
                        depAccountResponse       = okData;
                    }
                    else if (outgoingResult.Value is DepAccountResponse directData)
                    {
                        depAccountResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult badstring && badstring.Value is string badDatastring)
                    {
                        if(badDatastring == "Operation cancelled.")
                        {
                            depAccountResponse.rCode = "A304";
                            depAccountResponse.rCodeDesc = "交易收受單位回應逾時";
                            return BadRequest(depAccountResponse);
                        }
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        depAccountResponse.rCode = badData.rCode;
                        depAccountResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(depAccountResponse);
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

                        depAccountResponse.rCode = "A306";
                        depAccountResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(depAccountResponse);
                    }

                }
                else
                {
                    depAccountResponse.rCode = "A206";
                    depAccountResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(depAccountResponse);
                }
            }
            catch (OperationCanceledException)
            {
                depAccountResponse.rCode = "A304";
                depAccountResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(depAccountResponse);
            }
            catch (Exception ex)
            {
                depAccountResponse.rCode = "A206";
                depAccountResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(depAccountResponse);
            }
            return Ok(depAccountResponse);
        }
        #endregion API 2.0

        #region  API 3.0 (三) 「請求交易結果」銀行=> 電子支票平台

        #region receiving
        /// <summary>
        /// API 3.0  請求交易結果 (for網頁)(bank -> center)
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/qryTxResult")]
        //public async Task<ActionResult<SignedData2_1ResponseMsg>> ConfirmCheck(SignedDataMultiSignatureDto<Request<UnsignedDataPayload2_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult</*QryTxResultResponse*/SignedDataMultiSignatureDto>> ReceiveQryTxResult(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                QryTxResultResponse,
                QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>,
                ECheck.Models.API03.UserUnsignedData>(
                signedDataMultiSignatureDto,
               ReceiveQryTxResult1, ct);
            return await ProcessActionResultJWT<QryTxResultResponse>(outgoingResult);
        }

        private async Task<ActionResult<QryTxResultResponse>> ReceiveQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request, CancellationToken ct = default)
        {
            QryTxResultResponse qryTxResultResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            qryTxResultResponse = CreateResponseFromRequest<QryTxResultResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            try
            {
                var one = await _context.SignedDataMsgDBs.Include(s => s.txListItem).FirstOrDefaultAsync(s => (s.seqNo == request.TransData.userUnsignedData.orgSeqNo)
                    && (s.sourceID == request.TransData.userUnsignedData.orgSourceID)
                    && (s.txDateTime == request.TransData.userUnsignedData.orgTxDateTime));
                
                if(one.txListItem!= null) 
                {
                    var check =await _context.CheckDBExs.FirstOrDefaultAsync(
                        c => c.payingBkCod == one.txListItem.payingBkCod
                    && c.drwrAcctNo == one.txListItem.drwrAcctNo        
                    && c.checkNo == one.txListItem.checkNo
                    && c.checkD == one.txListItem.checkD
                    );
                    if(check != null)
                    {
                        //if(check.checkStatus.StartsWith("託收"))
                        //if (check.checkStatus.EndsWith("託收"))
                            {
                            qryTxResultResponse.txDateTime = request.txDateTime;
                            qryTxResultResponse.seqNo = request.seqNo;
                            qryTxResultResponse.rCode = "0000";
                            qryTxResultResponse.rCodeDesc = "查詢交易結果";
                            qryTxResultResponse.txResult = check.checkStatus;
                            const string suffix = "等待確認";
                            if (check.checkStatus.EndsWith(suffix))
                            {
                                check.checkStatus = check.checkStatus[..^suffix.Length];
                                check.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                                await _context.SaveChangesAsync();
                            }
                            return Ok(qryTxResultResponse);
                        }
                        //else{
                        //    throw new Exception("查詢交易結果發生錯誤: 查無交易結果");
                        //}
                    }
                    else throw new Exception("查詢交易結果發生錯誤: 查無交易結果");
                } else throw new Exception("查詢交易結果發生錯誤: 查無交易結果");
                
            }
            catch (Exception ex)
            {
                qryTxResultResponse.txDateTime = request.txDateTime;
                qryTxResultResponse.seqNo = request.seqNo;
                qryTxResultResponse.rCode = "0132";
                qryTxResultResponse.rCodeDesc = "查詢交易結果發生錯誤: " + ex.Message;
                qryTxResultResponse.txResult = "查詢交易結果發生錯誤: " + ex.Message;
                return BadRequest(qryTxResultResponse);
            }
            
        }
        #endregion receiving
        #region sending
        /// <summary>
        /// API 3.0  請求交易結果 (for網頁)(bank -> center)
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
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
                SendQryTxResult1, ct);
        }

        private Task<ActionResult<QryTxResultResponse>> SendQryTxResult1__(
            QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request)
        {
            return Task.FromResult<ActionResult<QryTxResultResponse>>(
                Ok(new QryTxResultResponse
                {
                    rCode = "0000",
                    rCodeDesc = "Success"
                }));
        }

        private async Task<ActionResult<QryTxResultResponse>> SendQryTxResult1__([FromBody] ECheck.Models.API03.UserUnsignedData userUnsignedData, [FromQuery] string destId)
        {
            return await SendMessageWrapperAsync<
                QryTxResultResponse,
                QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>,
                ECheck.Models.API03.UserUnsignedData>(
                userUnsignedData,
                destId,
                null,
                SendQryTxResult1);
        }

        /// <summary>
        /// API 3.0  請求交易結果 (for網頁)(bank -> center)
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        private async Task<ActionResult<QryTxResultResponse>> SendQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request, CancellationToken ct = default)
        {
            var qryTxResultResponse = CreateResponseFromRequest<QryTxResultResponse>(request,
               "0000", "簽發");
            try
            {
                //var signedDataMsgDB = await _context.SignedDataMsgDBs.FirstOrDefaultAsync(s => (s.seqNo == request.TransData.userUnsignedData.orgSeqNo)
                //&& (s.sourceID == request.TransData.userUnsignedData.orgSourceID)
                //&& (s.txDateTime == request.TransData.userUnsignedData.orgTxDateTime));

                //var qryTxResultResponse = CreateResponseFromRequest<QryTxResultResponse>(request,
                ///*string rCode =*/ "0000", /*string rCodeDesc =*/ "請求交易結果");
                //if(signedDataMsgDB != null)
                //{
                //    qryTxResultResponse.txDateTime = request.txDateTime;
                //    qryTxResultResponse.seqNo = request.seqNo;
                //    qryTxResultResponse.rCode = "0000";
                //    qryTxResultResponse.rCodeDesc = "請求交易結果";
                //    qryTxResultResponse.txResult = signedDataMsgDB.checkStatus;
                //}
                //else
                //{
                //    qryTxResultResponse.txDateTime = request.txDateTime;
                //    qryTxResultResponse.seqNo = request.seqNo;
                //    qryTxResultResponse.rCode = "0131";
                //    qryTxResultResponse.rCodeDesc = "查無交易結果";
                //    qryTxResultResponse.txResult = "查無交易結果";
                //}
                //return Ok(qryTxResultResponse);

                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/holdersCheck";


                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {

                    // TPayload must be the raw unsigned-data type, not QryTxResultRequest<...> itself - see
                    // the matching fix/comment on NIBankECheck's InGoingController.SendQryTxResult1 for why
                    // this wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload" expect
                    // a doubly-wrapped Request<QryTxResultRequest<UserUnsignedData>> that `request` could
                    // never satisfy (CS1503).
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API03.UserUnsignedData, Identity_DbContext, QryTxResultResponse>
                            (
                            fullUrlOrRelativePath,
                            _context,
                            request/*unsignedDataPayload7_1*/,
                            userSignedSignature: null,
                            endrserSignature: null,
                            ct: CancellationToken.None);


                    qryTxResultResponse = ProcessActionResult<QryTxResultResponse>(
                    outgoingResult, qryTxResultResponse);

                    return Ok(qryTxResultResponse);
                }
                else
                {
                    qryTxResultResponse.rCode = "A206";
                    qryTxResultResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(qryTxResultResponse);
                }

            }
            catch (OperationCanceledException)
            {
                qryTxResultResponse.rCode = "A304";
                qryTxResultResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(qryTxResultResponse);
            }
            catch (Exception ex)
            {
                qryTxResultResponse.rCode = "A306";
                qryTxResultResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                return BadRequest(qryTxResultResponse);
            }
        }
        #endregion sending

        #endregion API 3.0  (三) 「請求交易結果」

        #region API4.0 (四) 「電子支票申請作業」銀行=> 電子支票平台
        /// <summary>
        /// (來自銀行)3.0 API 電子支票申請作業 API 請求訊息內容:提供執票人/發票人透過銀行企網銀/行網銀，以電子支票功能安全機制表規範之身份核驗安全設計向銀行發送電子支票申請作業至電子支票平台。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <remarks>01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示)  </remarks>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/apply/operECheck")]
        public async Task<ActionResult</*OperECheckResponse*/SignedDataMultiSignatureDto>> AlterCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                OperECheckResponse,
                OperECheckRequest<ECheck.Models.API04.UserUnsignedData>,
                ECheck.Models.API04.UserUnsignedData>(
                signedDataMultiSignatureDto,
               AlterCheck01, ct);

            return await ProcessActionResultJWT<OperECheckResponse>(outgoingResult);
        }
  
        /// <summary>
        /// 退回
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        //[HttpPost]
        private async Task<ActionResult<OperECheckResponse>> AlterCheck01(OperECheckRequest<ECheck.Models.API04.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            OperECheckResponse operECheckResponse = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            operECheckResponse = CreateResponseFromRequest<OperECheckResponse>(request,
            /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            operECheckResponse.seqNo = request?.seqNo;

            try
            {
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                ECheck.Models.API04.CheckBaseInfo checkBaseInfo = payloadObj.checkBaseInfo;

                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckDBExs
                    .CountAsync(c => checkBaseInfo.checkNo == c.checkNo
                                    && checkBaseInfo.payingBkCod == c.payingBkCod
                                    && checkBaseInfo.drwrAcctNo == c.drwrAcctNo, ct);

                if (duplicateCount <= 0 || duplicateCount > 1)
                {
                    operECheckResponse.rCode = "0366";
                    operECheckResponse.rCodeDesc = "資料無法正確判讀";
                    return BadRequest(operECheckResponse);
                }
                var proofDBs = _mapper.Map<List<MapEx.Proof>>(payloadObj.proofs);
                //var proofattachs = _mapper.Map<List<ProofAttachDB>>(payloadObj.proofattach);

                // get existing check info

                var checkInfoDBNew0 = await _context.CheckDBExs
                    .AsNoTracking()
                    //.Include(c => c.userSignedInfo)
                    //.Include(c => c.endorseSignedInfo)
                    //.Include(c => c.userUnsignedData).ThenInclude(y => y.proofs)
                    .FirstAsync(c => c.checkNo == checkBaseInfo.checkNo
                                    && checkBaseInfo.checkD == c.checkD
                                    && checkBaseInfo.payingBkCod == c.payingBkCod
                                    && checkBaseInfo.checkType == c.checkType
                                    && checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                if (checkInfoDBNew0 == null)
                {
                    operECheckResponse.rCode = "0361";
                    operECheckResponse.rCodeDesc = "交易支票不在資料庫中，請您確認輸入資料無誤";
                    operECheckResponse.checkStatus = "申請作業失敗";
                    return BadRequest(operECheckResponse);
                }


                var checkInfoDBNew = (await _checkDBExsController.GetCheckDBEx(checkInfoDBNew0.Id)).Value;
               


                checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(request, checkInfoDBNew, _mapper));
                if (checkInfoTrace == null)
                {
                    // ToTxListItem() swallows its own exceptions and returns null on failure (see its own
                    // catch block in API4.cs) - guard against that here instead of dereferencing null below,
                    // same "0367" rCode this controller already uses for other 資料存取/建立失敗 cases.
                    operECheckResponse.rCode = "0367";
                    operECheckResponse.rCodeDesc = "交易明細建立失敗，請洽詢相關單位";
                    operECheckResponse.checkStatus = "申請作業失敗";
                    return BadRequest(operECheckResponse);
                }
                checkInfoTrace.issueTxResult = checkInfoDBNew.checkStatus;
                //checkInfoTrace.acceptTxResult = "簽發失敗";

                //CheckDBEx checkInfoDBNew = JsonCloner.DeepCopy<CheckDBEx>(checkInfoDBExisted);

                //checkInfoDBNew.userUnsignedData.proofs.AddRange(proofDBs);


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
                    checkInfoDBNew.userUnsignedData.proofs.AddRange(_mapper.Map<List<MapEx.Proof>>(request.TransData.userUnsignedData.proofs));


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
                    checkInfoDBNew.userUnsignedData.discntInfo = _mapper.Map<MapEx.DiscntInfo>(request.TransData.userUnsignedData.discntInfo);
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

                //checkInfoDBNew.listProofAttachDB.AddRange(proofattachs);
                string API05txTypeIssue = null;
                string API05txTypePresent = null;
                string API05txTypeRollback   = null;
                string API05txTypeRollbackBankCod = null;
                string txTypePresent= null;
                string txTypeIssue = null;
                operECheckResponse.prsnClrgD = checkInfoDBNew.prsnClrgD;

                //string destId = "";
                //01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示，"08":退票假處份，"09": 撤銷假處份
                switch (request.txType)
                {
                    case "00": // 
                        break;
                    case "01": // 已退回
                        {
                            checkInfoTrace.txTransType = "005";
                            var one = JsonCloner.DeepCopyCheckDBEx(checkInfoDBNew);
                            var rollBack = checkInfoDBNew.rollback(_mapper);
                            switch(rollBack)
                            {
                                case "00":
                                    //checkInfoDBNew.checkStatus = "本所代為操作退回"; //"退回";  //"本所代為操作退回";
                                    txTypePresent = "11";
                                    API05txTypePresent = "本所代為操作退回";
                                    API05txTypeRollback = "本所代為操作退回";
                                    API05txTypeRollbackBankCod = checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorserInfo?.endorserBank.Substring(2, 7);
                                    break;
                                case "01":
                                    checkInfoDBNew.checkStatus = "贖回";
                                    API05txTypeIssue = "贖回";
                                    break;
                                case "02":
                                    txTypePresent = "12";
                                    checkInfoDBNew.checkStatus = "作廢";
                                    API05txTypeIssue = "作廢";
                                    API05txTypePresent = "本所代為操作作廢";
                                    break;
                            }
                        }
                        break;

                    case "02": // 已作廢
                        checkInfoTrace.txTransType = "006";
                        txTypePresent = "12";
                        txTypeIssue = "01";
                        checkInfoDBNew.checkStatus = "作廢";
                        API05txTypeIssue = "作廢";
                        API05txTypePresent = "本所代為操作作廢";
                        //destId = checkInfoDBNew.payingBkCod.Substring(2, 7);
                        break;
                    case "03": //融資註記
                        checkInfoTrace.txTransType = "007";
                        txTypePresent = "14";
                        checkInfoDBNew.checkStatus = $"融資註記_{checkInfoDBNew.checkStatus}";
                        API05txTypePresent = "本所代為操作融資註記";
                        //destId = checkInfoDBNew.payingBkCod.Substring(2, 7);
                        break;
                    case "04": //取消融資註記
                        checkInfoTrace.txTransType = "008";
                        txTypePresent = "15";
                        if (checkInfoDBNew.checkStatus.StartsWith("融資註記_"))
                        {
                            checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(5);
                            API05txTypePresent = checkInfoDBNew.checkStatus;
                        }
                        //destId = checkInfoDBNew.payingBkCod.Substring(2, 7);
                        break;
                    case "05": //撤銷付款委託
                        checkInfoTrace.txTransType = "009";
                        txTypePresent = "02";
                        API05txTypePresent = "撤銷付款委託";
                        checkInfoDBNew.checkStatus = $"撤銷付款委託_{checkInfoDBNew.checkStatus}";
                        break;
                    case "06": //取消撤銷付款委託
                        checkInfoTrace.txTransType = "010";
                        txTypePresent = "03";
                        if(checkInfoDBNew.checkStatus.StartsWith("撤銷付款委託_"))
                        {
                            checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(7);
                            API05txTypePresent = checkInfoDBNew.checkStatus;
                        }
                        break;
                    case "07": //當日提示(含重行提示)
                        checkInfoTrace.txTransType = "011";
                        txTypePresent = "10";
                        API05txTypePresent = "本所代為操作重行提示";
                        //destId = checkInfoDBNew.payingBkCod.Substring(2, 7);

                        // V4 Phase 3 R1：15:30 前（平台保留 10 分鐘彈性，實際以 15:40 為界）申請，
                        // 提示交換日為當日；15:40 後申請，提示交換日順延為次一營業日（見
                        // PresentmentTimeLimitHelper 的 remarks：目前只跳過週六/週日，未排除國定假日）。
                        checkInfoDBNew.prsnClrgD = PresentmentTimeLimitHelper.ResolvePresentmentClearingDate(DateTimeOffset.Now);
                        operECheckResponse.prsnClrgD = checkInfoDBNew.prsnClrgD;
                        break;
                    case "08": //退票假處份
                        checkInfoTrace.txTransType = "012";
                        txTypePresent = "04";
                        txTypeIssue = "16";
                        API05txTypePresent = "假處分退票通知";
                        API05txTypeIssue = "本所代為操作假處分退票";
                        checkInfoDBNew.checkStatus = $"退票假處份_{checkInfoDBNew.checkStatus}";
                        break;
                    case "09": //撤銷假處份
                        checkInfoTrace.txTransType = "013";
                        txTypePresent = "17";
                        txTypeIssue = "05";
                        if (checkInfoDBNew.checkStatus.StartsWith("退票假處份_"))
                        {
                            checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(6);
                            API05txTypeIssue = checkInfoDBNew.checkStatus;
                            API05txTypePresent = checkInfoDBNew.checkStatus;
                        }
                        //API05txTypeIssue = "撤銷假處分";
                        //API05txTypePresent = "本所代為操作撤銷假處分";
                        //checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(0, checkInfoDBNew.checkStatus.IndexOf("_") + 1);
                        break;
                    case "10": // 利益償還
                        {
                            checkInfoTrace.txTransType = "023";

                            var payeeInfo = request.TransData.userUnsignedData.payeeInfo;
                            if (payeeInfo == null)
                            {
                                operECheckResponse.rCode = "0366";
                                operECheckResponse.rCodeDesc = "資料無法正確判讀";
                                return BadRequest(operECheckResponse);
                            }

                            // 0092: 執票行與支票執票行不符
                            if (payeeInfo.payeeBkCod != checkInfoDBNew.getPayeeBankCod())
                            {
                                operECheckResponse.rCode = "0092";
                                operECheckResponse.rCodeDesc = "執票行與支票執票行不符";
                                return BadRequest(operECheckResponse);
                            }

                            // 0093: 執票人帳號與支票執票人帳號不符
                            if (payeeInfo.payeeAcctInfo != checkInfoDBNew.getPayeeAccount())
                            {
                                operECheckResponse.rCode = "0093";
                                operECheckResponse.rCodeDesc = "執票人帳號與支票執票人帳號不符";
                                return BadRequest(operECheckResponse);
                            }

                            checkInfoDBNew.checkStatus = "利益償還";
                            txTypeIssue = "18";
                            API05txTypeIssue = "本所代為操作利益償還";
                            txTypePresent = "07";
                            API05txTypePresent = "利益償還通知";
                        }
                        break;
                    default:

                        break;
                }
                operECheckResponse.checkStatus = checkInfoDBNew.checkStatus;
                checkInfoTrace.acceptTxResult = checkInfoDBNew.checkStatus;

                // API05txTypeIssue 
                if (!string.IsNullOrEmpty(API05txTypeIssue))
                {
                    MsgECheckResponse msgECheckResponse = new MsgECheckResponse();
                    ECheck.Models.API05.UserUnsignedData userUnsignedData =
                                _mapper.Map<ECheck.Models.API05.UserUnsignedData>(request.TransData.userUnsignedData);
                    userUnsignedData.txResult = API05txTypeIssue;
                    string destId = checkInfoDBNew.payingBkCod.Substring(2, 7);
                    var res_API05 = await MsgECheck(userUnsignedData, destId, txTypeIssue);
                    if (res_API05.Result is CreatedAtActionResult created0 && created0.Value is MsgECheckResponse createdData0)
                    {
                        msgECheckResponse = createdData0;
                    }
                    else if (res_API05.Result is OkObjectResult ok && ok.Value is MsgECheckResponse okData)
                    {
                        msgECheckResponse = okData;
                    }
                    else if (res_API05.Value is MsgECheckResponse directData)
                    {
                        msgECheckResponse = directData;
                    }
                    else if (res_API05.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        operECheckResponse.rCode = error.rCode;
                        operECheckResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(operECheckResponse);
                    }
                    else if (res_API05.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        operECheckResponse.rCode = "0368";
                        operECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        operECheckResponse.checkStatus = "改存存入失敗";
                        return BadRequest(operECheckResponse);
                    }
                }
                //API05txTypePresent
                if (!string.IsNullOrEmpty(API05txTypePresent))
                {
                    MsgECheckResponse msgECheckResponse = new MsgECheckResponse();

                    ECheck.Models.API05.UserUnsignedData userUnsignedData =
                             _mapper.Map<ECheck.Models.API05.UserUnsignedData>(request.TransData.userUnsignedData);
                    userUnsignedData.txResult = API05txTypePresent;
                    // Null-safe now (was: X != null ? X.a.b.c : Y.a.b.c, which still threw NRE whenever
                    // endorseSignedInfo was null AND userSignedInfo (or its nested signedPayload/payeeInfo)
                    // was also null/incomplete - e.g. a freshly-issued, never-endorsed-or-accepted check
                    // being 作廢'd, same failure shape as the acceptBkCod-family fix in API4.cs's
                    // ToTxListItem). If destId ends up null/empty here, the MsgECheck(...) call below
                    // already has a BadRequestObjectResult handling branch that surfaces the resulting
                    // "destID 缺失或格式不符"-type validation error properly instead of crashing.
                    // NOTE: the userSignedInfo fallback reads .payeeAcctInfo (an account number) into a
                    // variable named destId that's supposed to be a bank code - the endorseSignedInfo
                    // branch above it reads .endorseeBkCod for the same purpose, so this looks like a
                    // pre-existing copy/paste bug (probably meant .payeeBkCod). Left unchanged here since
                    // that's a behavior change beyond the reported crash - flagging for a follow-up.
                    //string destId = checkInfoDBNew.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeBkCod
                    //    ?? checkInfoDBNew.userSignedInfo?.signedPayload?.payeeInfo?.payeeAcctInfo;

                    string destId = checkInfoDBNew.getPayeeBankCod().Substring(2,7);


                    var res_API05 = await MsgECheck(userUnsignedData, destId, txTypePresent);
                    if (res_API05.Result is CreatedAtActionResult created0 && created0.Value is MsgECheckResponse createdData0)
                    {
                        msgECheckResponse = createdData0;
                    }
                    else if (res_API05.Result is OkObjectResult ok && ok.Value is MsgECheckResponse okData)
                    {
                        msgECheckResponse = okData;
                    }
                    else if (res_API05.Value is MsgECheckResponse directData)
                    {
                        msgECheckResponse = directData;
                    }
                    else if (res_API05.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        operECheckResponse.rCode = error.rCode;
                        operECheckResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(operECheckResponse);
                    }
                    else if (res_API05.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）
                        // 失敗：400
                        //var error = bad.Value;
                        operECheckResponse.rCode = "0368";
                        operECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        operECheckResponse.checkStatus = "改存存入失敗";
                        return BadRequest(operECheckResponse);
                    }
                }

                //   退回  API05txTypeRollback
                if (!string.IsNullOrEmpty(API05txTypeRollback))
                {
                    #region Send API 2.0 to bank  退回only
                    {
                        DepAccountResponse depAccountResponseAPI20 = new DepAccountResponse();
                        {
                            ECheck.Models.API02.UserUnsignedData userUnsignedDataAPI02 = new();
                            // Same fix as UsrSigndCheck above: needs the nested .checkInfo (here a
                            // MapEx.CheckInfo, from the persisted CheckDBEx.userUnsignedData), not the whole
                            // MapEx.UserUnsignedData envelope.
                            userUnsignedDataAPI02.checkInfo = _mapper.Map<ECheck.Models.API02.CheckInfo>(checkInfoDBNew.userUnsignedData.checkInfo);
                            //userUnsignedDataAPI02.endorsement = null;
                            userUnsignedDataAPI02.memoList = null;
                            userUnsignedDataAPI02.client_ip = null;

                            DepAccountRequest<ECheck.Models.API02.UserUnsignedData> requestAPI02 = new DepAccountRequest<ECheck.Models.API02.UserUnsignedData>();
                            requestAPI02.sourceID = request.sourceID;
                            requestAPI02.destID = API05txTypeRollbackBankCod;
                            requestAPI02.txType = "04"; //退回
                            requestAPI02.seqNo = await _seqNoGenerator.GenerateAsync();
                            requestAPI02.TransData = new ECheck.Models.API02.TransData();
                            requestAPI02.TransData.userUnsignedData = userUnsignedDataAPI02;
                            if(checkInfoDBNew.userSignedInfo != null) requestAPI02.TransData.userSignedInfo = _mapper.Map<ECheck.Models.API02.UserSignedInfoDepAccount>(checkInfoDBNew.userSignedInfo);
                            if (checkInfoDBNew.endorseSignedInfo != null) requestAPI02.TransData.endorserSignedInfo = _mapper.Map<ECheck.Models.API02.EndorseSignedInfoDepAccount>(checkInfoDBNew.endorseSignedInfo);
                            if (checkInfoDBNew.depositCheckInfo != null) requestAPI02.TransData.depositCheckInfo = _mapper.Map<ECheck.Models.API02.DepositCheckInfoDepAccount>(checkInfoDBNew.depositCheckInfo);
                            //DepAccountResponse depAccountResponse = new();
                            //var v = request.TransData.ToUserSignedInfo(_mapper);
                            var outgoingResult = await DepAccount1(requestAPI02);
                            depAccountResponseAPI20 = ProcessActionResult<DepAccountResponse>(
                            outgoingResult, depAccountResponseAPI20);
                            var checkDbExIdForNotify = checkInfoDBNew.Id;

                            #region p3
                            if (depAccountResponseAPI20.rCode == "0000")
                            {
                                checkInfoDBNew.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                                var res2 = await _checkDBExsController.DeleteCheckDBEx(checkInfoDBNew.Id);
                                if (res2 is NoContentResult) { }
                                else if (res2 is OkObjectResult ok && ok.Value is MapEx.CheckDBEx okData) { }
                                else if (res2 is BadRequestObjectResult bad)
                                {
                                    var error = bad.Value;
                                    operECheckResponse.rCode = "0367";
                                    operECheckResponse.rCodeDesc = " 發生資料存取錯誤，請洽詢相關單位";
                                    operECheckResponse.checkStatus = "資料庫保存失敗";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                else if (res2 is NotFoundResult)
                                {
                                    operECheckResponse.rCode = "0367";
                                    operECheckResponse.rCodeDesc = "發生資料存取錯誤，請洽詢相關單位 ";
                                    operECheckResponse.checkStatus = "資料庫保存失敗";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                else if (res2 is ObjectResult obj && obj.StatusCode is >= 200 and < 300) { }
                                else
                                {
                                    operECheckResponse.rCode = "0368";
                                    operECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                                    operECheckResponse.checkStatus = "其他失敗情況";
                                    //return BadRequest(signedDataResponseMsg);
                                }
                                #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking （改用背景任務送出，不再 await、不再阻擋 Response 1）
                                {
                                    // P3（MsgECheck／申請訊息通知）依規格應該在「平台回覆 Response 1 給發動銀行後」才開始計時，
                                    // 不能像之前那樣在回 Response 1 之前用 await 卡住等它——它自己最長可能重試到當日 16:00
                                    // （要30秒逾時》5分鐘重送 x2》改為每小時整點重試，見 SignedDataHelper.SendPayloadAPI05Save1Async）。
                                    // 這裡只先把發 API 5.0 所需的純資料算好/Map 好（不包含任何 Scoped 的 _context/_mapper
                                    // 等物件，都在 enqueue 之前就做完），包成一個工作項目丟進 IBackgroundTaskQueue，實際發送
                                    // 交給 QueuedHostedService 用它自己全新的 DI scope 執行，與這次 HTTP 請求的 scope 完全脫鉤。

                                    //var v1 = /*request.TransData.(_mapper)*/checkInfoDBNew.getPayeeBankCod();
                                    var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                    {
                                        orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                        {
                                            orgSourceID = "9990000",
                                            orgSeqNo = depAccountResponseAPI20?.seqNo,
                                            orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                        },
                                        //checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(userSignedInfo.signedPayload.checkBaseInfo),
                                        //checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(v1.signedPayload.checkBaseInfo),
                                        checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(checkInfoDBNew.userSignedInfo.signedPayload.checkBaseInfo),  
                                        txResult = operECheckResponse.rCode
                                    };
                                    var destBankCode05 = checkInfoDBNew.getPayeeBankCod().Substring(2,7);
                                    //var checkDbExIdForNotify = operECheckResponse.Id;

                                    await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                    {
                                        var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                        try
                                        {
                                            // 用全新 scope 建一個全新的 IssueController 實例來呼叫 MsgECheck——不能沿用
                                            // this，原本這個 Controller 實例綁定的是這次 HTTP 請求的 scope，Response 1
                                            // 送出後它的 _context/_mapper 等 Scoped 依賴隨時可能已被 dispose。
                                            var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                            var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                            var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                            if (msgECheckResponseAPI50.rCode == "0000")
                                            {
                                                bgLogger.LogInformation(
                                                    "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）成功。");
                                            }
                                            else
                                            {
                                                // 目前 checkDBEx/Response 1 都已經樂觀地標成「簽發存入託收」，不會因為
                                                // 這裡失敗而回頭改——沿用呼叫端原本的行為，這裡先只記警告，讓之後要補
                                                // 「P3 失敗要不要回頭修正 checkStatus」的邏輯有記錄可查。
                                                bgLogger.LogWarning(
                                                    "IssueController（背景）：checkDBEx.Id={CheckDBExId} 的 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                    checkDbExIdForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            bgLogger.LogError(ex, "IssueController（背景）：checkDBEx.Id={CheckDBExId} 執行 P3 通知時發生例外。", checkDbExIdForNotify);
                                        }
                                    });
                                }
                                #endregion Send API 5.0 to bank
                                if (operECheckResponse.rCode == "0000")
                                {
                                    checkInfoTrace.issueTxResult = "背書轉讓存入託收";
                                    checkInfoDBNew.checkStatus = "背書轉讓存入託收";
                                    var resPut = await _checkDBExsController.PutCheckDBEx(checkInfoDBNew.Id, checkInfoDBNew, ct);

                                    operECheckResponse.checkStatus = "背書轉讓存入託收";
                                    checkInfoTrace.issueTxResult = operECheckResponse.checkStatus;
                                    return Ok(operECheckResponse);
                                }
                                else
                                {
                                    operECheckResponse.rCode = depAccountResponseAPI20?.rCode;
                                    operECheckResponse.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                    operECheckResponse.checkStatus = "背書轉讓失敗";
                                    return BadRequest(operECheckResponse);
                                }
                            }
                            else if (depAccountResponseAPI20.rCode == "A304")
                            {
                                #region  Send API 5.0 to bank「申請訊息通知」API 訊息規格  handshaking（改用背景任務送出，不再 await、不再阻擋 Response 1）
                                {
                                    // 跟上面「0000」分支一樣改成背景佇列送出——這裡更單純：MsgECheck 的結果本來就
                                    // 沒有被用來決定要回什麼（下面一律回 BadRequest／「簽發失敗」），純粹是通知收受
                                    // 銀行用，不需要等它、也不該卡住 Response 1。
                                    // 另外：這個分支本來就沒有呼叫 PostCheckDBEx，checkDBEx.Id 這時還是預設值，
                                    // 所以下面 log 用 checkDBEx.checkNo 識別交易，不用 Id。

                                    var v1 = request.TransData.ToEndorseSignedInfo(_mapper);
                                    var userUnsignedData_API05 = new ECheck.Models.API05.UserUnsignedData
                                    {
                                        orgTxInfo = new ECheck.Models.API05.OrgTxInfo
                                        {
                                            orgSourceID = "9990000",
                                            orgSeqNo = depAccountResponseAPI20?.seqNo,
                                            orgTxDateTime = depAccountResponseAPI20?.txDateTime
                                        },
                                        checkBaseInfo = _mapper.Map<ECheck.Models.API05.CheckBaseInfo>(checkInfoDBNew.userSignedInfo.signedPayload.checkBaseInfo),
                                        txResult = depAccountResponseAPI20?.rCode
                                    };
                                    var destBankCode05 = v1.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7);
                                    var checkNoForNotify = checkInfoDBNew.checkNo;

                                    await _backgroundTaskQueue.QueueBackgroundWorkItemAsync(async (sp, bgCt) =>
                                    {
                                        var bgLogger = sp.GetRequiredService<ILogger<IssueController>>();
                                        try
                                        {
                                            var bgController = ActivatorUtilities.CreateInstance<IssueController>(sp);
                                            var res_API05 = await bgController.MsgECheck(userUnsignedData_API05, destBankCode05, "06", bgCt);
                                            var msgECheckResponseAPI50 = bgController.ProcessActionResult<MsgECheckResponse>(res_API05, new MsgECheckResponse());

                                            if (msgECheckResponseAPI50.rCode == "0000")
                                            {
                                                bgLogger.LogInformation(
                                                    "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）成功。",
                                                    checkNoForNotify);
                                            }
                                            else
                                            {
                                                bgLogger.LogWarning(
                                                    "IssueController（背景）：checkNo={CheckNo} 的 A304 分支 P3 通知（MsgECheck）未成功：{RCode} {RCodeDesc}",
                                                    checkNoForNotify, msgECheckResponseAPI50.rCode, msgECheckResponseAPI50.rCodeDesc);
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            bgLogger.LogError(ex, "IssueController（背景）：checkNo={CheckNo} 的 A304 分支執行 P3 通知時發生例外。", checkNoForNotify);
                                        }
                                    });
                                }
                                #endregion
                                operECheckResponse.rCode = depAccountResponseAPI20?.rCode;
                                operECheckResponse.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                operECheckResponse.checkStatus = "退回失敗";
                                return BadRequest(operECheckResponse);
                            }
                            else
                            {
                                operECheckResponse.rCode = depAccountResponseAPI20?.rCode;
                                operECheckResponse.rCodeDesc = depAccountResponseAPI20?.rCodeDesc;
                                operECheckResponse.checkStatus = "退回失敗";
                                return BadRequest(operECheckResponse);
                            }

                            #endregion p3

                            //if (outgoingResult.Result is CreatedAtActionResult created1 && created1.Value is DepAccountResponse createdData1)
                            //{
                            //    depAccountResponseAPI20 = createdData1;
                            //}
                            //else if (outgoingResult.Result is OkObjectResult ok && ok.Value is DepAccountResponse okData)
                            //{
                            //    depAccountResponseAPI20 = okData;
                            //}
                            //else if (outgoingResult.Value is DepAccountResponse directData)
                            //{
                            //    depAccountResponseAPI20 = directData;
                            //}
                            //else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse error)
                            //{
                            //    // 失敗：400
                            //    //var error = bad.Value;
                            //    if (error.rCode == "A304") goto overtimeSuccess; // 允許背書轉讓存入託收，若銀行回覆 A304
                            //    depAccountResponseAPI20.rCode = error.rCode;
                            //    depAccountResponseAPI20.rCodeDesc = error.rCodeDesc;
                            //    return BadRequest(depAccountResponseAPI20);
                            //}
                            //else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                            //{
                            //    // 其他 2xx 成功碼
                            //    var data = obj.Value;
                            //}
                            //else
                            //{
                            //    // 其他失敗情況（404/500...）
                            //    // 失敗：400
                            //    //var error = bad.Value;
                            //    depAccountResponseAPI20.rCode = "0368";
                            //    depAccountResponseAPI20.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                            //    //depAccountResponseAPI20.checkStatus = "背書轉讓失敗";
                            //    return BadRequest(depAccountResponseAPI20);
                            //}

                            // 簽發存入託收
                            //if (depAccountResponseAPI20.rCode == "0000")
                            //    checkDBEx.checkStatus = "簽發存入託收"; //"03"; // confirmed normal
                        }
                    }
                    #endregion  Send API 2.0 to bank

                }

                //var res3 = _checkDBExsController.PutCheckDBEx(checkInfoDBNew.Id, checkInfoDBNew);

                #region save to db
                else 
                {
                    var res = await _checkDBExsController.PutCheckDBEx(checkInfoDBNew.Id, checkInfoDBNew, ct);
                    operECheckResponse.checkStatus = checkInfoDBNew.checkStatus;
              

                    checkInfoTrace.issueTxResult = operECheckResponse.checkStatus;
                    return Ok(operECheckResponse);
                }

                #endregion save to db

            }
            catch (Exception ex)
            {
                operECheckResponse.rCode = "0131";
                operECheckResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(operECheckResponse);
            }
        }
        #endregion 4.0 API

        #region API (五) 5.0 「申請訊息通知   電子支票平台  => 銀行 
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        public async Task<ActionResult<MsgECheckResponse>> MsgECheck([FromBody] ECheck.Models.API05.UserUnsignedData userUnsignedData, string destId, string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  MsgECheckResponse,
                  MsgECheckRequest<ECheck.Models.API05.UserUnsignedData>,
                  ECheck.Models.API05.UserUnsignedData>(
                  userUnsignedData,
                  destId,
                  txType,
                  MsgECheck1, ct);
        }

        private async Task<ActionResult<MsgECheckResponse>> MsgECheck1(MsgECheckRequest<ECheck.Models.API05.UserUnsignedData> request, CancellationToken ct = default)
        {
            MsgECheckResponse msgECheckResponse = CreateResponseFromRequest<MsgECheckResponse>(request,
                "0000", "申請訊息通知");
            try
            {
                var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                // BUGFIX: this used to build fullUrlOrRelativePath as (bank0?.WebIP ?? "") + the fixed
                // "/ECHECK_API/V1/msg/msgECheck" suffix, THEN check IsNullOrWhiteSpace(fullUrlOrRelativePath)
                // - but the suffix is always appended, so that string is never actually empty/whitespace
                // even when bank0 is null (e.g. destID couldn't be resolved to a valid BankInfoDB row, which
                // happens for a check with no endorseSignedInfo/userSignedInfo to derive a destId from - see
                // the destId fix a few methods up). The check below never actually caught that case, so a
                // bare, host-less relative path ("/ECHECK_API/V1/msg/msgECheck") was handed to
                // SendPayloadAPI05Save1Async, which fails to connect and then retries every 300s/3600s for
                // up to 200 attempts (per its own 肆-二-(一)-1-C-iv retry-cadence comment) instead of failing
                // fast - leaving this request (and this DbContext instance) tied up for a very long time,
                // which is a likely trigger for the caller giving up/retrying and colliding with it
                // ("A second operation was started on this context instance..."). Now checked explicitly
                // and rejected immediately with a clean error instead of ever reaching the retry loop.
                if (bank0 == null || string.IsNullOrWhiteSpace(bank0.WebIP))
                {
                    msgECheckResponse.rCode = "A206";
                    msgECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(msgECheckResponse);
                }
                string fullUrlOrRelativePath = bank0.WebIP + "/ECHECK_API/V1/msg/msgECheck";
                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    ActionResult<MsgECheckResponse> outgoingResult = null;
                    if (/*request.txType == "06"*/true)
                    {
                        outgoingResult = await _helper.SendPayloadAPI05Save1Async<ECheck.Models.API05.UserUnsignedData, Identity_DbContext, MsgECheckResponse>
                         (fullUrlOrRelativePath,
                         _context,
                         /*unsignedDataPayload2_1*/request,
                         userSignedSignature: null,
                         endrserSignature: null,
                         ct: CancellationToken.None);
                    }
                    else
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API05.UserUnsignedData, Identity_DbContext, MsgECheckResponse>
                            (fullUrlOrRelativePath,
                            _context,
                            /*unsignedDataPayload2_1*/request,
                            userSignedSignature: null,
                            endrserSignature: null,
                            ct: cts.Token/*CancellationToken.None*/);
                    }

                    // handshaking, ignore response
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is MsgECheckResponse createdData0)
                    {
                        msgECheckResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is MsgECheckResponse okData)
                    {
                        msgECheckResponse = okData;
                    }
                    else if (outgoingResult.Value is MsgECheckResponse directData)
                    {
                        msgECheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is MsgECheckResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;

                        msgECheckResponse.rCode = error.rCode;
                        msgECheckResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(msgECheckResponse);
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

                        msgECheckResponse.rCode = "0368";
                        msgECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        return BadRequest(msgECheckResponse);
                    }

                }
                else
                {
                    msgECheckResponse.rCode = "A206";
                    msgECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(msgECheckResponse);
                }
            }
            catch (OperationCanceledException)
            {
                msgECheckResponse.rCode = "A304";
                msgECheckResponse.rCodeDesc = "交易收受單位回應逾時.";
                return BadRequest(msgECheckResponse);
            }
            catch (Exception ex)
            {
                msgECheckResponse.rCode = "0368";
                msgECheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                return BadRequest(msgECheckResponse);
            }
            return Ok(msgECheckResponse);
        }
        #endregion API 5.0


        #region 6.0 API 變更提示日申請 銀行=> 電子支票平台
        /// <summary>
        /// (來自銀行)6.0 API 提供執票人透過銀行企網銀/行網銀，以電子支票功能安全機制表規範之安全機制向電子支票平台發送變更提示日申請
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/apply/chgECheckClrD")]
        public async Task<ActionResult</*ChgECheckClrDResponse*/SignedDataMultiSignatureDto>> PresentCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                    ChgECheckClrDResponse,
                    ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData>,
                    ECheck.Models.API06.UserUnsignedData>(
                    signedDataMultiSignatureDto,
                   PresentCheck01, ct);
            return await ProcessActionResultJWT<ChgECheckClrDResponse>(outgoingResult);
        }

        //[HttpPost]
        private async Task<ActionResult<ChgECheckClrDResponse>> PresentCheck01(ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            ChgECheckClrDResponse response = new();

            response = CreateResponseFromRequest<ChgECheckClrDResponse>(request,
              /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            //response.txNo = request?.txNo;
            response.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
            try
            {
                var userUnsignedData = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                var checkinfo = userUnsignedData.checkBaseInfo;

                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckDBExs
                    .CountAsync(c => checkinfo.checkNo == c.checkNo
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);
                if (duplicateCount <= 0 || duplicateCount > 1)
                {
                    response.rCode = "0366";
                    response.rCodeDesc = "資料無法正確判讀";
                    return BadRequest(response);
                }

                // get existing check info

                var checkDBExExisted = await _context.CheckDBExs
                   .FirstAsync(c => c.checkNo == checkinfo.checkNo
                                 && checkinfo.checkD == c.checkD
                                 && checkinfo.currCod == c.currCod
                                 && checkinfo.amt == c.amt
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.checkType == c.checkType
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo);
                if (checkDBExExisted == null)
                {
                    response.rCode = "0361";
                    response.rCodeDesc = "交易支票不在資料庫中，請您確認輸入資料無誤";
                    return BadRequest(response);
                }

                // V4 Phase 3 R2「變更提示日」時限規則（P.103 ⑧）：
                // i. 已到票載發票日（checkD）或已到（現有）提示日（prsnClrgD）的支票：15:30 前（平台保留
                //    10 分鐘彈性，實際以 15:40 為界）申請才會成功，15:40 後申請一律回覆失敗。
                // ii. 未到票載發票日或提示日的支票：不受申請時間限制，一律回覆成功。
                // 注意：這裡要在覆寫 checkDBExExisted.prsnClrgD 之前，用「目前資料庫裡既有的」checkD／
                // prsnClrgD 判斷是否已到期，而不是用這次申請想改成的新日期。
                var nowForClrD = DateTimeOffset.Now;
                var todayStr = nowForClrD.ToString("yyyyMMdd");


                if (string.Compare(userUnsignedData.prsnClrgD, todayStr, StringComparison.Ordinal) == 0)
                {
                    if (PresentmentTimeLimitHelper.IsAfterCutoff(nowForClrD))
                    {
                        response.rCode = "0373";
                        response.rCodeDesc = "已逾本日變更提示日申請時限（15:40），請於次一營業日重新申請";
                        return BadRequest(response);
                    }
                }
                if (checkDBExExisted.prsnClrgD == "99999999")  // not set yet
                {
                    checkDBExExisted.prsnClrgD = userUnsignedData.prsnClrgD;

                    //if (string.Compare(userUnsignedData.prsnClrgD, todayStr, StringComparison.Ordinal) <0)
                    //{
                    //    response.rCode = "0373";
                    //    response.rCodeDesc = "已逾本日變更提示日申請時限（15:40），請於次一營業日重新申請";
                    //    return BadRequest(response);
                    //}
                    //else if(string.Compare(userUnsignedData.prsnClrgD, todayStr, StringComparison.Ordinal) ==0)
                    //{
                    //    if (PresentmentTimeLimitHelper.IsAfterCutoff(nowForClrD))
                    //    {
                    //        response.rCode = "0373";
                    //        response.rCodeDesc = "已逾本日變更提示日申請時限（15:40），請於次一營業日重新申請";
                    //        return BadRequest(response);
                    //    }
                    //    else
                    //    {
                    //        checkDBExExisted.prsnClrgD = userUnsignedData.prsnClrgD;
                    //    }
                    //}
                    //else
                    //{
                    //    checkDBExExisted.prsnClrgD = userUnsignedData.prsnClrgD;
                    //}
                }
                else
                {
                    //bool alreadyDue = string.Compare(checkDBExExisted.checkD, todayStr, StringComparison.Ordinal) <= 0
                    //    || (!string.IsNullOrEmpty(checkDBExExisted.prsnClrgD)
                    //        && string.Compare(userUnsignedData.prsnClrgD, todayStr, StringComparison.Ordinal) > 0);
                    bool alreadyDue = string.Compare(checkDBExExisted.checkD, todayStr, StringComparison.Ordinal) <= 0
                    || (!string.IsNullOrEmpty(checkDBExExisted.prsnClrgD)
                        && string.Compare(checkDBExExisted.prsnClrgD, todayStr, StringComparison.Ordinal) <= 0);
                    if (alreadyDue && PresentmentTimeLimitHelper.IsAfterCutoff(nowForClrD))
                    {
                        // 0373：V4 規格原文（P.103）僅說明「平台均會回覆失敗」，並未指定確切錯誤碼，
                        // 此為本次新增、延續既有「以字面常數擴充錯誤碼」慣例（同 Phase 1 的 0091-0093、
                        // Phase 4 的 0372）自行選用的號碼，尚未經票交所/本所確認，待確認後如需調整
                        // 碼別，只需改這裡。
                        response.rCode = "0373";
                        response.rCodeDesc = "已逾本日變更提示日申請時限（15:40），請於次一營業日重新申請";
                        return BadRequest(response);
                    }

                    checkDBExExisted.prsnClrgD = userUnsignedData.prsnClrgD;
                }

                await _context.SaveChangesAsync();

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.rCode = "0368";
                response.rCodeDesc = "不明錯誤發生，請洽詢相關單位: " + ex.Message;
                return BadRequest(response);
            }
        }
        #endregion 6.0 API


        #region 7.0 API 「查詢申請」銀行=> 電子支票平台

        /// <summary>
        /// (來自銀行) 7.0 API 提供發票人/執票人/背書人/被背書人透過銀行向電子支票平台發送查詢申請，查詢過往電子支票之生命週期紀錄。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/txnECheck")]
        public async Task<ActionResult</*TxnECheckResponse*/SignedDataMultiSignatureDto>> QueryCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                TxnECheckResponse,
                TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData>,
                ECheck.Models.API07.ReqUserUnsignedData>(
                signedDataMultiSignatureDto,
               QueryCheck01, ct);
            return await ProcessActionResultJWT<TxnECheckResponse>(outgoingResult);
        }


        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheck(SignedDataMultiSignatureDto<Request<UnsignedDataPayload6_1>> signedDataMultiSignatureDto)

        //[HttpPost]
        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            return request.txType switch
            {
                "01" => await QueryCheck01txType01(request, ct),
                "02" => await QueryCheck01txType02(request, ct),

            };
        }

        /// <summary>
        /// (01:電子支票資訊查詢
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            TxnECheckResponse txnECheckResponse = CreateResponseFromRequest<TxnECheckResponse>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "查詢申請");
            IQueryable<CheckDBEx>? query = _context.CheckDBExs
                             .Include(c => c.userUnsignedData)
                             .Include(c => c.userSignedInfo)
                             .Include(c => c.endorseSignedInfo);
            {
                query = _context.CheckDBExs
                        //.Include(c => c.userUnsignedData)
                        //.Include(c => c.userSignedInfo)
                        //.Include(c => c.endorseSignedInfo)
                        // ── userUnsignedData ──────────────────────────────────────────
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.checkInfo)
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.bonds)
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.bankCheck)
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.proofs)
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.endorsement!)
                                .ThenInclude(e => e.endorserInfo)
                        .Include(x => x.userUnsignedData)
                            .ThenInclude(u => u.endorsement!)
                                .ThenInclude(e => e.endorseeInfo)
                        .Include(x => x.userUnsignedData)
                            // BUGFIX: this eager-load graph never included discntInfo, so
                            // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                            // even when a DiscntInfo row already existed in the DB for this
                            // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                            // "create a new one" path (nothing tracked to map onto instead), so re-applying
                            // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                            // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                            // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                            // here lets SendAlter1 find and update the existing tracked entity instead.
                            .ThenInclude(u => u.discntInfo)
                        // ── userSignedInfo ────────────────────────────────────────────
                        .Include(x => x.userSignedInfo)
                            .ThenInclude(u => u.signedPayload)
                                .ThenInclude(p => p.checkBaseInfo)
                        .Include(x => x.userSignedInfo)
                            .ThenInclude(u => u.signedPayload)
                                .ThenInclude(p => p.payeeInfo)

                        // ── endorseSignedInfo ─────────────────────────────────────────
                        .Include(x => x.endorseSignedInfo)
                            .ThenInclude(u => u.signedPayload)
                                .ThenInclude(p => p.checkBaseInfo)
                        .Include(x => x.endorseSignedInfo)
                            .ThenInclude(u => u.signedPayload)
                                .ThenInclude(p => p.endorserInfo)
                        .Include(x => x.endorseSignedInfo)
                            .ThenInclude(u => u.signedPayload)
                                .ThenInclude(p => p.endorseeInfo)

                        // ── depositCheckInfo ──────────────────────────────────────────
                        .Include(x => x.depositCheckInfo)
                            .ThenInclude(u => u.checkBaseInfo)
                        .Include(x => x.depositCheckInfo)
                            .ThenInclude(u => u.holderInfo)

                        // ── returnCheckInfo ───────────────────────────────────────────
                        .Include(x => x.returnCheckInfo)
                            .ThenInclude(u => u.checkBaseInfo)
                        .Include(x => x.returnCheckInfo)
                            .ThenInclude(u => u.returnInfo);


                     //.Where(c => c.payingBkCod == request.TransData.userUnsignedData.qryBkCod
                     //    && c.drwrAcctNo == request.TransData.userUnsignedData.qryAcctNo.TrimStart('0')
                     //   );
                if (request.TransData.userUnsignedData.checkInfo != null)
                {
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.checkNo))
                    {
                        query = query.Where(c => c.checkNo == request.TransData.userUnsignedData.checkInfo.checkNo);
                    }
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.payingBkCod))
                    {
                        query = query.Where(c => c.payingBkCod == request.TransData.userUnsignedData.checkInfo.payingBkCod);
                    }
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.drwrAcctNo))
                    {
                        query = query.Where(c => c.drwrAcctNo == request.TransData.userUnsignedData.checkInfo.drwrAcctNo);
                    }

                    query = query.Where(c => c.checkD == request.TransData.userUnsignedData.checkInfo.checkD);
                    query = query.Where(c => c.checkType == request.TransData.userUnsignedData.checkInfo.checkType);
                }
                var inquBegD = request?.TransData?.userUnsignedData?.inquBegD ?? "REDACTED_CONFIGURE_LOCALLY";
                var inquEndD = request?.TransData?.userUnsignedData?.inquEndD ?? "99999999";
                switch (request.TransData.userUnsignedData.qryDateType)
                {
                    case "01": // 依支票日期查詢
                        query = query.Where(c => c.checkD.CompareTo(inquBegD) >= 0 && c.checkD.CompareTo(inquEndD) <= 0);
                        break;
                    case "02": // 依提示日期查詢
                        query = query.Where(c => c.prsnClrgD.CompareTo(inquBegD) >= 0 && c.prsnClrgD.CompareTo(inquEndD) <= 0);
                        break;
                    default:
                        txnECheckResponse.rCode = "0366";
                        txnECheckResponse.rCodeDesc = "資料無法正確判讀";
                        return BadRequest(txnECheckResponse);
                }
            }
            var qryBkCod = request?.TransData?.userUnsignedData?.qryBkCod;
            var qryAcctNo = request?.TransData?.userUnsignedData?.qryAcctNo.TrimStart('0');
            // EF Core can only translate the parameterless Trim()/TrimStart()/TrimEnd() overloads to SQL
            // (TRIM/LTRIM/RTRIM) - TrimStart('0') on a navigation-property column inside an IQueryable
            // .Where() throws "Translation of method 'string.TrimStart' failed" at query execution time.
            // The role == "02" branch below used to apply its TrimStart('0') account match as a second
            // query.Where(...) (still part of the translated expression tree); it now materializes the
            // bank-code-matched rows first via ToListAsync(), then applies the TrimStart('0') match with
            // plain LINQ-to-Objects, which has no such restriction.
            bool needsClientSideAccountTrim = request.TransData.userUnsignedData.qryRole == "02" || request.TransData.userUnsignedData.qryRole == "03" || request.TransData.userUnsignedData.qryRole == "04";
            switch (request.TransData.userUnsignedData.qryRole)
            {
                case "01": // 發票人
                    query = query.Where(c => c.payingBkCod == qryBkCod
                                 && c.drwrAcctNo == qryAcctNo
                                );
                    break;
                case "02": // 執票人
                    query = query.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderBkCod == qryBkCod)
                            || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod == qryBkCod)
                            || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod == qryBkCod)
                            );
                    break;
                case "03": // 背書人
                    query = query.Where(c => 
                            (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorserInfo.endorserBank == qryBkCod)
                            );
                    break;
                case "04": // 被背書人
                    query = query.Where(c =>
                            (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod == qryBkCod)
                            );
                    break;
            }
            txnECheckResponse.qryCheckResult = new();
            txnECheckResponse.qryCheckResult.checkList = new List<ECheck.Models.API07.QryCheckListItem>();

            var checkList = await query.ToListAsync();
            if (needsClientSideAccountTrim)
            {
                switch (request.TransData.userUnsignedData.qryRole)
                {
                    case "02":
                        // Do NOT pad qryAcctNo back out to a fixed width here - the stored
                        // holderAcctNo/endorseeAcctInfo/payeeAcctInfo columns are NOT uniformly
                        // zero-padded to 16 chars (each gets written by a different flow - deposit,
                        // endorsement, user-signed - at whatever width was submitted at the time), so
                        // comparing against a fixed-width padded value matched 0 of the 57
                        // bank-code-matched rows. Trimming leading zeros off BOTH sides (already done
                        // for qryAcctNo above) is the width-agnostic comparison that actually matches.
                        checkList = checkList.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderAcctNo.TrimStart('0') == qryAcctNo)
                        || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo.TrimStart('0') == qryAcctNo)
                        || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo.TrimStart('0') == qryAcctNo)
                        )
                    .ToList();
                        break;
                    case "03":
                        // Do NOT pad qryAcctNo back out to a fixed width here - the stored
                        // holderAcctNo/endorseeAcctInfo/payeeAcctInfo columns are NOT uniformly
                        // zero-padded to 16 chars (each gets written by a different flow - deposit,
                        // endorsement, user-signed - at whatever width was submitted at the time), so
                        // comparing against a fixed-width padded value matched 0 of the 57
                        // bank-code-matched rows. Trimming leading zeros off BOTH sides (already done
                        // for qryAcctNo above) is the width-agnostic comparison that actually matches.
                        checkList = checkList.Where(c =>
                          (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorserInfo.endorserAcct.TrimStart('0') == qryAcctNo)

                        )
                        .ToList();
                        break;
                    case "04":
                        // Do NOT pad qryAcctNo back out to a fixed width here - the stored
                        // holderAcctNo/endorseeAcctInfo/payeeAcctInfo columns are NOT uniformly
                        // zero-padded to 16 chars (each gets written by a different flow - deposit,
                        // endorsement, user-signed - at whatever width was submitted at the time), so
                        // comparing against a fixed-width padded value matched 0 of the 57
                        // bank-code-matched rows. Trimming leading zeros off BOTH sides (already done
                        // for qryAcctNo above) is the width-agnostic comparison that actually matches.
                        checkList = checkList.Where(c =>
                         (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo.TrimStart('0') == qryAcctNo)

                        )
                        .ToList();
                        break;
                }
            }
            if (checkList.Count > 0)
            {
                foreach (var check in checkList)
                {
                    var qryCheckListItem = await _checkDBExsController.ToQryCheckListItem(check);
                    txnECheckResponse.qryCheckResult.checkList.Add(qryCheckListItem);
                }
            }
            txnECheckResponse.qryCheckResult.recordNum = txnECheckResponse.qryCheckResult.checkList.Count;
            return Ok(txnECheckResponse);
        }


        private async Task<CheckDBEx?> ToCheck(NIECheckCommon.Models.TxListItem txListItem, CancellationToken ct = default)
        {
            if (txListItem == null) return null;

            var check0 = await _context.CheckDBExs.AsNoTracking().FirstOrDefaultAsync(
                      e => (e.checkNo == txListItem.checkNo)
                      && (e.checkD == txListItem.checkD)
                      && (e.payingBkCod == txListItem.payingBkCod)
                      && (e.drwrAcctNo == txListItem.drwrAcctNo)
                      && (e.checkType == txListItem.checkType)
                      );
            // BUGFIX: check0 used to be dereferenced (check0.Id) unconditionally - if no CheckDBEx
            // matched (shouldn't normally happen since txListItem came from a SignedDataMsgDB row
            // that's supposed to have a corresponding CheckDBEx, but defensively guard it anyway),
            // this threw NullReferenceException instead of returning null like the rest of this
            // method's callers expect (CheckDBEx? / `check is null` checks everywhere).
            if (check0 == null) return null;

            var check = (await _checkDBExsController.GetCheckDBEx(check0.Id)).Value;
            return check;
        }
        /// <summary>
        /// 02:單一電子支票交易歷程查詢
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType02(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            // BUGFIX: this used to default to the FAILURE placeholder ("0001"/"查詢申請失敗") and
            // nothing on the success path below ever overwrote it (every failure branch sets its own
            // rCode explicitly before returning BadRequest, but the final `return Ok(txnECheckResponse)`
            // did not) - so a genuinely successful query, with checkTxResult.txList fully populated,
            // still went out with rCode="0001". The WPF client (NIBankECheckPane.xaml.cs) checks
            // `result.rCode != "0000"` and bails out before ever touching the grid, showing
            // "查詢失敗：0001 查詢申請失敗" - this is why the grid stayed empty even though the server-side
            // txList was correct. QueryCheck01txType01 (the sibling txType="01" method) already
            // defaults to "0000" the same way; matching that here, since every failure branch in this
            // method already sets its own rCode before returning.
            TxnECheckResponse txnECheckResponse = CreateResponseFromRequest<TxnECheckResponse>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "查詢成功");
            txnECheckResponse.checkTxResult = new ECheck.Models.API07.CheckTxResult();
            txnECheckResponse.qryCheckResult = null;
            IQueryable<SignedDataMsgDB>? query = _context.SignedDataMsgDBs.Include(c => c.txListItem)   
                          .AsNoTracking();
            CheckDBEx? check = null;
            {
                var inquBegD = request?.TransData?.userUnsignedData?.inquBegD ?? "REDACTED_CONFIGURE_LOCALLY";
                var inquEndD = request?.TransData?.userUnsignedData?.inquEndD ?? "99999999";

                var checkD = request?.TransData?.userUnsignedData?.checkInfo.checkD;
                if (request.TransData.userUnsignedData.qryDateType == null) request.TransData.userUnsignedData.qryDateType = "01";
                switch (request.TransData.userUnsignedData.qryDateType)
                {
                    case "01": // 依支票日期查詢
                        query = query.Where(c => c.txListItem.checkD == checkD);
                        break;
                    case "02": // 依提示日期查詢
                        query = query.Where(c => c.txListItem.prsnClrgD == checkD);
                        break;
                    default:
                        txnECheckResponse.rCode = "0366";
                        txnECheckResponse.rCodeDesc = "資料無法正確判讀";
                        return BadRequest(txnECheckResponse);
                }
               
                if (request.TransData.userUnsignedData.checkInfo != null)
                {
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.checkNo))
                    {
                        query = query.Where(c => c.txListItem.checkNo == request.TransData.userUnsignedData.checkInfo.checkNo);
                    }
                    else return BadRequest(txnECheckResponse);

                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.payingBkCod))
                    {
                        query = query.Where(c => c.txListItem.payingBkCod == request.TransData.userUnsignedData.checkInfo.payingBkCod);
                    }
                    else return BadRequest(txnECheckResponse);
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.drwrAcctNo))
                    {
                        query = query.Where(c => c.txListItem.drwrAcctNo == request.TransData.userUnsignedData.checkInfo.drwrAcctNo);
                    }
                    else return BadRequest(txnECheckResponse);
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.checkD))
                    {
                        query = query.Where(c => c.txListItem.checkD == request.TransData.userUnsignedData.checkInfo.checkD);
                    }
                    else return BadRequest(txnECheckResponse);
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.checkD))
                    {
                        query = query.Where(c => c.txListItem.checkD == request.TransData.userUnsignedData.checkInfo.checkD);
                    }
                    else return BadRequest(txnECheckResponse);
                    if (!string.IsNullOrEmpty(request.TransData.userUnsignedData.checkInfo.checkType))
                    {
                        query = query.Where(c => c.txListItem.checkType == request.TransData.userUnsignedData.checkInfo.checkType);
                    }
                    else return BadRequest(txnECheckResponse);
                }
            }
            var qryBkCod = request?.TransData?.userUnsignedData?.qryBkCod;
            var qryAcctNo = request?.TransData?.userUnsignedData?.qryAcctNo;

            // ToCheck(txListItem) issues its own DbContext query(ies) - EF Core can't translate a
            // call to an arbitrary C# method into SQL inside a query.Where() lambda (the "could not
            // be translated" InvalidOperationException this fixes), so the checkInfo/qryDateType
            // filter stays a normal IQueryable above and is materialized (ToListAsync) first; the
            // qryRole filter then runs as LINQ-to-Objects below, resolving the (single, shared - see
            // the comment further down) check via ToCheck(...) exactly once.
            var rows = await query.ToListAsync();

            // PERF/BUGFIX: `rows` above is already scoped to ONE single check - the query that
            // produced it fixes checkNo/checkD/payingBkCod/drwrAcctNo/checkType to one value each
            // (see the Where() chain building `query`) - so ToCheck(...) resolves to the exact same
            // CheckDBEx no matter which row's txListItem is passed in. Calling it once PER ROW (the
            // previous foreach below) reissued ToCheck's own lookup query plus
            // CheckDBExsController.GetCheckDBEx's full multi-branch AsSplitQuery Include/ThenInclude
            // graph N times for N transaction-history rows - and a second time more at
            // `list.FirstOrDefault()` further down. For a check with any meaningful history this
            // multiplied into dozens of redundant round trips, which under DB load stretched this
            // endpoint from a couple of seconds to several minutes. NIBankECheck's proxy
            // (InGoingController.QueryCheck1) only retries for ~90s total before giving up and
            // returning a stale/"A304" response to the WPF client - so the client could receive and
            // display a timeout/error well before this method (still chugging through the redundant
            // lookups) actually finished and populated checkTxResult.txList - exactly the "txList is
            // non-empty server-side but the client grid is empty" symptom. Resolving the check once
            // and reusing it fixes both the correctness (every row already shared one check) and the
            // N-times-redundant-query slowdown.
            check = await ToCheck(rows.FirstOrDefault()?.txListItem);

            List<SignedDataMsgDB> filteredRows;
            switch (request.TransData.userUnsignedData.qryRole)
            {
                case "01": // 發票人
                    filteredRows = (check != null && qryBkCod == check.payingBkCod && qryAcctNo == check.drwrAcctNo)
                        ? rows : new List<SignedDataMsgDB>();
                    break;
                case "02": // 執票人
                    {
                        var bankMatches = check != null && (
                               (check.depositCheckInfo != null && check.depositCheckInfo.holderInfo.holderBkCod == qryBkCod)
                            || (check.endorseSignedInfo != null && check.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod == qryBkCod)
                            || (check.userSignedInfo != null && check.userSignedInfo.signedPayload.payeeInfo.payeeBkCod == qryBkCod));
                        var acctMatches = check != null && (
                               (check.depositCheckInfo != null && check.depositCheckInfo.holderInfo.holderAcctNo.EndsWith(qryAcctNo))
                            || (check.endorseSignedInfo != null && check.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo.EndsWith(qryAcctNo))
                            || (check.userSignedInfo != null && check.userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo.EndsWith(qryAcctNo)));
                        filteredRows = (bankMatches && acctMatches) ? rows : new List<SignedDataMsgDB>();
                    }
                    break;
                case "03": // 背書人
                    filteredRows = (check?.endorseSignedInfo != null
                        && qryBkCod == check.endorseSignedInfo.signedPayload.endorserInfo.endorserBank
                        && check.endorseSignedInfo.signedPayload.endorserInfo.endorserAcct.EndsWith(qryAcctNo))
                        ? rows : new List<SignedDataMsgDB>();
                    break;
                case "04": // 被背書人
                    filteredRows = (check?.endorseSignedInfo != null
                        && qryBkCod == check.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod
                        && check.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo.EndsWith(qryAcctNo))
                        ? rows : new List<SignedDataMsgDB>();
                    break;
                default:
                    txnECheckResponse.rCode = "0366";
                    txnECheckResponse.rCodeDesc = "資料無法正確判讀";
                    return BadRequest(txnECheckResponse);
            }

            var list = filteredRows.OrderBy(c => c.txListItem.checkD).ThenBy(c => c.txListItem.issueBkCod)
                .ThenBy(c => c.txListItem.issueAcctInfo).ToList();

            if (txnECheckResponse.checkTxResult.txList == null) txnECheckResponse.checkTxResult.txList = new();

            foreach (var item in list)
            {
                txnECheckResponse.checkTxResult.txList.Add(item.txListItem);
            }
            // `check` already IS the same CheckDBEx every row in `list` belongs to (see the comment
            // above) - no need to hit ToCheck/GetCheckDBEx a second time for just the first row.
            var firstCheck = check;
            txnECheckResponse.checkTxResult.checkBaseInfo = 
                _mapper.Map<ECheck.Models.API07.TxCheckBaseInfo>(firstCheck);
            // AutoMapperProfile's CreateMap<TxCheckBaseInfo, MapEx.CheckDBEx>().ReverseMap() covers
            // every other field by naming convention, but not drwrName/drwrPlace (they live nested at
            // checkDBEx.userUnsignedData.checkInfo.drwr/.drwrPlace, not as flat CheckDBEx members) -
            // same gap the profile's own comment calls out, hand-patched here exactly the way
            // CheckDBExsController.ToQryCheckBaseInfo already does for the sibling QryCheckBaseInfo.
            if (firstCheck != null)
            {
                txnECheckResponse.checkTxResult.checkBaseInfo.drwrName = firstCheck.userUnsignedData.checkInfo.drwr;
                txnECheckResponse.checkTxResult.checkBaseInfo.drwrPlace = firstCheck.userUnsignedData.checkInfo.drwrPlace;
            }
            txnECheckResponse.checkTxResult.endorsementList =
                _mapper.Map<List<ECheck.Models.API07.EndorsementHistory>>
                (firstCheck?.userUnsignedData.endorsement);

            return Ok(txnECheckResponse);
        }

        #endregion 7.0 API


        #region 8.0 API  帳號戶名查詢 銀行=> 電子支票平台

        #region API 8.0 SendEnquery  電子支票平台 => 銀行 

        /// <summary>
        /// API 8.0  帳號戶名查詢 (for網頁)(bank -> center)
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        public async Task<ActionResult<HoldersCheckResponse>> SendEnquery([FromBody] ECheck.Models.API08.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  HoldersCheckResponse,
                  HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData>,
                  ECheck.Models.API08.UserUnsignedData>(
                  userUnsignedData,
                  destId,
                  "01",
                  SendEnquery1, ct);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userSignedPayload"></param>
        /// <param name="unsignedDataPayload"></param>
        /// <param name="sig"></param>
        /// <returns></returns>
        private async Task<ActionResult<HoldersCheckResponse>> SendEnquery1(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default)
        {
            try
            {
                HoldersCheckResponse holdersCheckResponse = new();

                //signedData6_1ResponseMsg = CreateResponse<SignedData6_1ResponseMsg, SignedData6_1Msg>(signedDataMsg,
                //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
                holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse>(request,
                  /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.TransData.userUnsignedData.payeeBkCod);
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7320";

                fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/holdersCheck";


                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    // TPayload must be the raw unsigned-data type, not HoldersCheckRequest<...> itself - see
                    // the matching fix/comment on NIBankECheck's OutGoingController.SendEnquery1 for why this
                    // wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload" expect a
                    // doubly-wrapped Request<HoldersCheckRequest<UserUnsignedData>> that `request` could
                    // never satisfy (CS1503).
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API08.UserUnsignedData, Identity_DbContext, HoldersCheckResponse>
                           (
                           fullUrlOrRelativePath,
                           _context,
                           request/*unsignedDataPayload7_1*/,
                           userSignedSignature: null,
                           endrserSignature: null,
                           maxAttempts:1,
                           ct: /*CancellationToken.None*/cts.Token);
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is HoldersCheckResponse createdData0)
                    {
                        holdersCheckResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is HoldersCheckResponse okData)
                    {
                        holdersCheckResponse = okData;
                    }
                    else if (outgoingResult.Value is HoldersCheckResponse directData)
                    {
                        holdersCheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        //if (error.rCode == "A304") goto overtimeSuccess; // 允許背書轉讓存入託收，若銀行回覆 A304
                        holdersCheckResponse.rCode = error.rCode;
                        holdersCheckResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(holdersCheckResponse);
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
                        holdersCheckResponse.rCode = "0368";
                        holdersCheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        return BadRequest(holdersCheckResponse);
                    }
                    return Ok(holdersCheckResponse);
                }
                else
                {
                    holdersCheckResponse.rCode = "0368";
                    holdersCheckResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位: ";
                    return BadRequest(holdersCheckResponse);
                }

            }
            catch (Exception ex)
            {
                return BadRequest(CreateResponseFromRequest<HoldersCheckResponse>(request,
                 "0368", "不明錯誤發生，請洽詢相關單位"));
            }
        }

        #endregion API 8.0 SendEnquery

        #region API 8.0 ReceiveEnquery  銀行=> 電子支票平台
        /// <summary>
        /// (來自銀行) API 7.0  帳號戶名查 
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/holdersCheck")]
        [CaptureRawJson]

        public async Task<ActionResult</*HoldersCheckResponse*/SignedDataMultiSignatureDto>> EnqueryPayee(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            //        HoldersCheckResponse,
            //        HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData>,
            //        ECheck.Models.API08.UserUnsignedData>(
            //        signedDataMultiSignatureDto,
            //       EnqueryPayee01);
            var outgoingResult =  await ReceiveMessageWrapperAsync<
                    HoldersCheckResponse,
                    HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData>,
                    ECheck.Models.API08.UserUnsignedData>(
                    signedDataMultiSignatureDto,
                   EnqueryPayee01, ct);

            return await ProcessActionResultJWT<HoldersCheckResponse>(outgoingResult);
        }
        
        
        //public async Task<ActionResult<SignedDataResponseMsg7_1>> EnqueryPayee(SignedDataMultiSignatureDto<Request<UnsignedDataPayload7_1>> signedDataMultiSignatureDto)
        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default)
        {
            HoldersCheckResponse holdersCheckResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/TransactionStatusCodes.GetDescription("0000") /*"Success"*/);

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.TransData ?? throw new ArgumentException("Missing payload");
                var outgoingResult = await SendEnquery(payloadObj.userUnsignedData, payloadObj.userUnsignedData.payeeBkCod);


                if (outgoingResult != null)
                {
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is HoldersCheckResponse createdData0)
                    {
                        holdersCheckResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is HoldersCheckResponse okData)
                    {
                        holdersCheckResponse = okData;
                    }
                    else if (outgoingResult.Value is HoldersCheckResponse directData)
                    {
                        holdersCheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad)
                    {
                        // 失敗：400。"Invalid payload,userSignedPayload = null." 是這裡固定寫死的文字，不是
                        // 真正的失敗原因（對照下面 else 分支也是同一段文字，代表這其實是兩種不同情況共用的
                        // 制式訊息）- 先記下 bad.Value 實際內容，下次真的失敗時才看得出來是哪個環節壞的，而
                        // 不是每次都只看到一樣看不出所以然的 "0121"。
                        var error = bad.Value;
                        _logger.Warn("EnqueryPayee01: inner SendEnquery returned BadRequest - actual payload: {0}",
                            error is null ? "(null)" : Newtonsoft.Json.JsonConvert.SerializeObject(error));
                        holdersCheckResponse.rCode = "0121";
                        holdersCheckResponse.rCodeDesc = "Invalid payload,userSignedPayload = null.";
                        return BadRequest(holdersCheckResponse);
                    }
                    else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                    {
                        // 其他 2xx 成功碼
                        var data = obj.Value;
                    }
                    else
                    {
                        // 其他失敗情況（404/500...）。同上，"0121 Invalid payload,userSignedPayload = null." 只
                        // 是制式訊息，不是真正原因 - 記下 outgoingResult.Result 實際的型別與內容（ObjectResult
                        // 會額外記 StatusCode／Value；其餘型別只記型別名稱，至少知道是哪一種非預期結果）。
                        string actualResultDesc = outgoingResult.Result switch
                        {
                            ObjectResult objResult => $"ObjectResult StatusCode={objResult.StatusCode} Value={Newtonsoft.Json.JsonConvert.SerializeObject(objResult.Value)}",
                            null => "(ActionResult.Result is null - value may be in outgoingResult.Value instead)",
                            var r => r.GetType().FullName ?? "(unknown)",
                        };
                        _logger.Warn("EnqueryPayee01: inner SendEnquery returned an unexpected result shape - {0}", actualResultDesc);

                        holdersCheckResponse.rCode = "0121";
                        holdersCheckResponse.rCodeDesc = "Invalid payload,userSignedPayload = null.";
                        return BadRequest(holdersCheckResponse);
                    }
                }
                return Ok(holdersCheckResponse);
            }
            catch (Exception ex)
            {
                holdersCheckResponse.rCode = "0363";
                holdersCheckResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0136") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                return BadRequest(holdersCheckResponse);
            }
        }

        #endregion API 8.0 ReceiveEnquery
        #endregion 8.0 API

        #region 9.0 API   電子支票平台  => 銀行 
        /// <summary>
        /// 創建提出媒體檔 提示通知 UnsignedDataPayload8_1,產生 sftp 文件
        /// </summary>
        /// <param name="payeeBkCod">提示銀行(7位數)</param>
        /// <param name="nextDay">yyyyMMdd</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBank(string payeeBkCod, string nextDay, CancellationToken ct = default)
        {
            ECheck.Models.API09.UserUnsignedData unsignedDataPayloadAPI09 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計

            if (string.IsNullOrWhiteSpace(payeeBkCod) || payeeBkCod.Length != 7)
            {
                _logger.Warn("PresentOneBank: payeeBkCod is null or empty");
                return BadRequest("PresentOneBank: payeeBkCod is null or empty or wrong length");
            }

            var bankInfoDB = await _context.BankInfoDBs.Where(e => e.Code.Equals(payeeBkCod)).ToListAsync();
            if (bankInfoDB == null || bankInfoDB.Count == 0)
            {
                _logger.Warn("PresentOneBankList: No bank info found for code {PayeeBkCod}", payeeBkCod);
                unsignedDataPayloadAPI09.comment = $"SFTP upload failed: PresentOneBankList: No bank info found for code {payeeBkCod}";
                return BadRequest(unsignedDataPayloadAPI09);
            }
            var payeeBkCod8 = BankCodeConverter.ConvertPayeeBKCod7To8(bankInfoDB?[0].bankPlace, payeeBkCod, "REDACTED_CONFIGURE_LOCALLY");

            // â Eagerly load the navigation chains the Where predicate below filters on, AND the
            // chains ResolveCheckDBExPayeeBkCod8 (AutoMapperProfile.cs) later reads when mapping to
            // PresentFTPRecord/PaidFTPRecord. Without these Include/ThenInclude calls, EF Core can still
            // translate the Where predicate into a SQL JOIN for filtering, but the materialized CheckDBEx
            // entities come back with depositCheckInfo/endorseSignedInfo/userSignedInfo/userUnsignedData
            // (and everything under them) left null - which is exactly what was throwing
            // CheckDBExPayeeBankCodeMissingException for every record, even ones that matched the filter.
            var baseQuery = _context.CheckDBExs
                .AsNoTracking()
                .Include(c => c.depositCheckInfo).ThenInclude(d => d.holderInfo)
                .Include(c => c.endorseSignedInfo).ThenInclude(e => e.signedPayload).ThenInclude(p => p.endorseeInfo)
                .Include(c => c.userSignedInfo).ThenInclude(u => u.signedPayload).ThenInclude(p => p.payeeInfo)
                .Include(c => c.userUnsignedData).ThenInclude(u => u.checkInfo)
                .Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderBkCod.Substring(2,7) == payeeBkCod)
                || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7) == payeeBkCod)
                || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7) == payeeBkCod)
                )
                .Where(
                c => (c.checkStatus.EndsWith("託收"))
                && (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01")
                && c.prsnClrgD != null
                );

            var checkInfoDBList = await baseQuery
                .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0) // 對 yyyyMMdd 字串進行字典序比較   99999999 is larger
                .ToListAsync();

            // 針對指定的 nextDay 在 DB 端做彙總（避免把所有資料都拉回再計算）
            //var stats = await baseQuery
            //     //.Where(c => c.prsnClrgD == nextDay)
            //    .Where(c => (c.checkStatus.EndsWith("託收"))
            //    && (string.IsNullOrEmpty(c.paidstatus) ||c.paidstatus == "01")
            //    && /*c.prsnClrgD != null*/string.Compare(c.prsnClrgD, nextDay) <= 0)// 對 yyyyMMdd 字串進行字典序比較
            //    .GroupBy(_ => 1) // ⭐ 將所有資料分到「同一個群組」
            //    .Select(g => new
            //    {
            //        Count = g.Count(),
            //        SumAmt = g.Sum(x => (long)x.amt)
            //    })
            //    .FirstOrDefaultAsync();


            var stats = await baseQuery
            .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                SumAmt = g.Sum(x => (long)x.amt)
            })
            .FirstOrDefaultAsync();

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            var errors = new List<string>();

            unsignedDataPayloadAPI09 = new();
            unsignedDataPayloadAPI09.payeeBkCod = payeeBkCod/*payeeBkCod8*/;  // 7
            unsignedDataPayloadAPI09.prsnClrgD = nextDay;
            unsignedDataPayloadAPI09.prsnClrgN = count.ToString();
            unsignedDataPayloadAPI09.prsnClrgTotal = totalAmt.ToString();
            //unsignedDataPayloadAPI09.prsnClrgFile = $"EC_b+7{payeeBkCod}_FILE002";
            //unsignedDataPayloadAPI09.prsnClrgFile = $"EC_{BankCodeConverter.ConvertPayeeBKCod7To6(payeeBkCod)}_FILE002";
            unsignedDataPayloadAPI09.prsnClrgFile = $"{payeeBkCod}_AVP002";
            unsignedDataPayloadAPI09.prsnClrgFTP = _config["CenterSFTPServer"];
            unsignedDataPayloadAPI09.comment = "提示交換明細檔";
            //unsignedDataPayloadAPI09.prsnClrgFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-ddTHH:mm:sszzz");
            unsignedDataPayloadAPI09.prsnClrgFileTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss");
            var ftpFullPath = $"{unsignedDataPayloadAPI09.prsnClrgFTP}/{unsignedDataPayloadAPI09.prsnClrgFile}";

            var sb = new StringBuilder();
            int recordNum = 0;
            long totalAmtInt = 0;
            foreach (var checkInfoDB in checkInfoDBList)
            {
                try
                {
                    var presentFTPRecord = _mapper.Map<PresentFTPRecord>(checkInfoDB);
                    var strPresentFTPRecord = FixedWidthSerializerLeftPad.Serialize<PresentFTPRecord>(presentFTPRecord);

                    // ✅ 檢查序列化結果
                    if (string.IsNullOrEmpty(strPresentFTPRecord))
                    {
                        _logger.Warn("Serialization returned empty string for checkNo: {CheckNo}", checkInfoDB.checkNo);
                        errors.Add($"Empty serialization for {checkInfoDB.checkNo}");
                        continue;
                    }

                    sb.Append(strPresentFTPRecord);
                    recordNum++;
                    totalAmtInt += checkInfoDB.amt;

                    // ✅ 可選：記錄進度（每 100 筆）
                    if (recordNum % 100 == 0)
                    {
                        _logger.Info("Processed {Count} records, StringBuilder length: {Length}",
                            recordNum, sb.Length);
                    }
                }
                catch (Exception ex)
                {
                    // ✅ 記錄詳細錯誤
                    _logger.Error(ex, "Failed to serialize record for checkNo: {CheckNo}", checkInfoDB.checkNo);
                    errors.Add($"Serialization failed for {checkInfoDB.checkNo} - {ex.Message}");
                    continue; // 跳過此筆，繼續處理
                }
            }


            // ✅ 檢查是否有錯誤
            if (errors.Any())
            {
                _logger.Warn("Completed with {ErrorCount} errors out of {Total} records",
                    errors.Count, checkInfoDBList.Count);
            }

            _logger.Info("Final StringBuilder length: {Length}, records processed: {Count}",
              sb.Length, recordNum);

            // totalN/totalAmt are pre-padded here to the *field* width declared on
            // PresentFTPLastRecord ([StringLength(6)] / [StringLength(14)] - see
            // NIECheckCommon/Models/ExchangeModels.cs), not some other width. This used to be
            // PadLeft(10, '0') / PadLeft(15, '0') - 4/1 characters too wide. Because totalN/totalAmt
            // are declared as plain `string` (not a numeric type), FixedWidthSerializerLeftPad.Serialize
            // treats an over-length value as free text and truncates it with Substring(0, width) - i.e.
            // it keeps the *leftmost* characters and drops the rest, which for a zero-padded number
            // means losing the least-significant (rightmost) digits instead of the leading zeros. That
            // silently corrupted every 合計筆數/合計金額 trailer record ever produced here: e.g. 2 records
            // -> "2".PadLeft(10,'0')="0000000002" -> Substring(0,6)="000000" (reads back as 0, not 2);
            // amount 20180 -> PadLeft(15,'0')="000000000020180" -> Substring(0,14)="00000000002018"
            // (reads back as 2018, not 20180 - the trailing 0 is silently dropped). Padding to the
            // correct width (6/14) means the value never exceeds the field width, so the truncation
            // path in Serialize is never hit and the real value round-trips correctly.
            var presentFTPLastRecord = new PresentFTPLastRecord
            {
                totalN = recordNum.ToString().PadLeft(6, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(14, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>(presentFTPLastRecord));
            unsignedDataPayloadAPI09.prsnClrgN = recordNum.ToString();
            unsignedDataPayloadAPI09.prsnClrgTotal = totalAmtInt.ToString();
            var payload = sb.ToString();

            if (errors.Count() > 0)
            {
                unsignedDataPayloadAPI09.comment = string.Join("<br/>", errors);
                unsignedDataPayloadAPI09.comment.Substring(0, 80);
            }
            else
            {
                unsignedDataPayloadAPI09.comment = "no error --- 提示交換明細檔";
            }

            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: unsignedDataPayloadAPI09.prsnClrgFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: unsignedDataPayloadAPI09.prsnClrgFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger,
                    // PresentFTPLastRecord already embeds the spec-required literal "EOF" marker
                    // as part of the 23-byte trailer record serialized into `payload` just above
                    // (FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord> includes every
                    // [StringLength] property, eof included) - so eof: "" is passed here, or this
                    // call's own default eof="EOF" parameter would append a SECOND, redundant "EOF"
                    // after it, leaving the file ending in a literal "...totalNtotalAmtEOFEOF". The
                    // only place this file's content gets parsed back apart - UnsignedData8DBRow.
                    // EnsureParsed in ApiTestClient - only ever expects ONE trailing "EOF" (see its
                    // 2026-10-22 fix note); a doubled one throws its record-count arithmetic off by
                    // 3 characters, the same class of bug as the mismatched trailer width that fix
                    // corrected on the parsing side.
                    eof: ""
                );

            if (success)
            {
                logger.Info("SFTP 上傳成功");
                unsignedDataPayloadAPI09.comment += " SFTP 上傳成功";

               if (errors.Count() <= 0)
                {
                    unsignedDataPayloadAPI09.comment += " API Sent";
                    var response = await SendPresentOneBank(unsignedDataPayloadAPI09, unsignedDataPayloadAPI09.payeeBkCod);
                    PrsnClrgReqResponse prsnClrgReqResponse = new();
                    prsnClrgReqResponse = ProcessActionResult<PrsnClrgReqResponse>(
                       response, prsnClrgReqResponse);
                    //if (prsnClrgReqResponse.rCode == "0000")
                    //{
                    //    prsnClrgReqResponse. += " SFTP 上傳成功";
                    //}
                    //else
                    //{
                    //    prsnClrgReqResponse.comment += $" API Failed {response.Value.rCode} - {response.Value.rCodeDesc}";
                    //}
                }


            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);
                unsignedDataPayloadAPI09.comment = $"SFTP upload failed: {errorCode} - {errorMsg}";
            }
            //_logger.Info("PresentOneBank: FTP upload succeeded. Path={0} Bank={1} Records={2} TotalAmt={3}", ftpFullPath, payeeBkCod, recordNum, totalAmtInt);
            return Ok(unsignedDataPayloadAPI09);
        }

        /// <summary>
        /// 創建提出媒體檔 Group by payeeBkCod , 提示通知 UnsignedDataPayloadAPI09,產生 sftp 文件
        /// </summary>
        /// <param name="nextDay"></param>
        /// <returns>A dictionar of failed group (bankcode)</returns>
        //[HttpGet]
        private async Task<ActionResult<Dictionary<string, ECheck.Models.API09.UserUnsignedData>>> PresentAllGroupByBankcode(string nextDay, CancellationToken ct = default)
        {
            Dictionary<string, ECheck.Models.API09.UserUnsignedData> dic = new();

            var baseQuery = _context.CheckDBExs
                .AsNoTracking()
                .Where(c =>
                    //!string.IsNullOrEmpty(c.payeeBkCod)
                    //&& (c.checkstatus.EndsWith("託收"))
                    (c.checkStatus.EndsWith("託收"))
                    && (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01") &&
                    string.Compare(c.prsnClrgD, nextDay) <= 0);

            var groupedQuery0 = baseQuery.GroupBy(c => (c.depositCheckInfo != null ? c.depositCheckInfo.holderInfo.holderBkCod :
                c.endorseSignedInfo != null ? c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod
                : (c.userSignedInfo != null ? c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod : null))
                )
                .Select(g => new
                {
                    PayeeBkCod = g.Key,
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .ToList();


            var groupedQuery = await _context.CheckDBExs
                .AsNoTracking()
                .Where(c =>
                    c.checkStatus != null &&
                    c.checkStatus.EndsWith("託收") &&
                    (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01") &&
                    c.prsnClrgD != null &&
                    string.Compare(c.prsnClrgD, nextDay) <= 0)
                .GroupBy(c =>
                    c.depositCheckInfo != null ? c.depositCheckInfo.holderInfo.holderBkCod :
                    c.endorseSignedInfo != null ? c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod :
                    c.userSignedInfo != null ? c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod : null)
                .Select(g => new
                {
                    PayeeBkCod = g.Key,
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .ToListAsync();

            foreach (var group in groupedQuery)
            {
                var one = await PresentOneBank(group.PayeeBkCod, nextDay);
                var r = one.Value;
                if (r != null && r.comment.Contains("SFTP 上傳成功"))
                {
                    dic["#" + group.PayeeBkCod] = r;
                }
                else
                {
                    dic[group.PayeeBkCod] = r;
                }
            }
            return Ok(dic);
        }

        /// <summary>
        /// 處理支票資訊列表，為指定的收款銀行產生格式化的清算文件，
        /// 將檔案上傳到 SFTP 伺服器，並將結果作為未簽署的資料有效負載傳回。
        /// </summary>
        /// <remarks>This method serializes the provided check records into a fixed-width format, uploads
        /// the resulting file to a configured SFTP server, and optionally triggers an API call if the upload succeeds.
        /// Any errors encountered during processing or upload are included in the returned payload's comments. The
        /// method is intended for use in scenarios where a single bank's clearing file must be generated and
        /// exchanged.</remarks>
        /// <param name="checkInfoDBList">A list of check information records to be included in the clearing file. Each record should contain all
        /// necessary details for serialization and aggregation. Cannot be null.</param>
        /// <param name="payeeBkCod">The bank code of the payee institution. Used to determine the output file name and identify the recipient
        /// bank. Cannot be null or empty.</param>
        /// <param name="nextDay">The clearing date to be used for the transaction, typically representing the next business day. Must be a
        /// valid date string.</param>
        /// <returns>An ActionResult containing an UnsignedDataPayload8_1 object with details of the operation, including the
        /// number of records processed, total amount, file information, and any comments or errors encountered.</returns>
        [HttpPost("{payeeBkCod}/{nextDay}")]
        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBankList([FromBody] List<CheckInfoDB> checkInfoDBList, string payeeBkCod, string nextDay, CancellationToken ct = default)
        {
            ECheck.Models.API09.UserUnsignedData unsignedDataPayloadAPI09 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計

            var bankInfoDB = await _context.BankInfoDBs.Where(e => e.Code.Equals(payeeBkCod)).ToListAsync();
            if (bankInfoDB == null || bankInfoDB.Count == 0)
            {
                _logger.Warn("PresentOneBankList: No bank info found for code {PayeeBkCod}", payeeBkCod);
                unsignedDataPayloadAPI09.comment = $"SFTP upload failed: PresentOneBankList: No bank info found for code {payeeBkCod}";
                return BadRequest(unsignedDataPayloadAPI09);
            }
            var payeeBkCod8 = BankCodeConverter.ConvertPayeeBKCod7To8(bankInfoDB?[0].bankPlace, payeeBkCod, "REDACTED_CONFIGURE_LOCALLY");


            var stats = checkInfoDBList
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), SumAmt = g.Sum(x => (long)x.amt) })
            .FirstOrDefault();  // ✅ 正確（同步版本）

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            var errors = new List<string>();

            unsignedDataPayloadAPI09 = new();
            unsignedDataPayloadAPI09.payeeBkCod = /*payeeBkCod*/payeeBkCod8;
            unsignedDataPayloadAPI09.prsnClrgD = nextDay;
            unsignedDataPayloadAPI09.prsnClrgN = count.ToString();
            unsignedDataPayloadAPI09.prsnClrgTotal = totalAmt.ToString();
            //unsignedDataPayloadAPI09.prsnClrgFile = $"EC_b+7{payeeBkCod}_FILE002";
            unsignedDataPayloadAPI09.prsnClrgFile = $"EC_{BankCodeConverter.ConvertPayeeBKCod7To6(payeeBkCod)}_FILE002";
            unsignedDataPayloadAPI09.prsnClrgFTP = _config["CenterSFTPServer"];
            unsignedDataPayloadAPI09.comment = "提示交換明細檔";
            unsignedDataPayloadAPI09.prsnClrgFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-ddTHH:mm:sszzz");

            var ftpFullPath = $"{unsignedDataPayloadAPI09.prsnClrgFTP}/{unsignedDataPayloadAPI09.prsnClrgFile}";

            var sb = new StringBuilder();
            int recordNum = 0;
            long totalAmtInt = 0;
            foreach (var checkInfoDB in checkInfoDBList)
            {
                try
                {
                    var presentFTPRecord = _mapper.Map<PresentFTPRecord>(checkInfoDB);
                    var strPresentFTPRecord = FixedWidthSerializerLeftPad.Serialize<PresentFTPRecord>(presentFTPRecord);

                    //unsignedDataPayload8_1.payeeBkCod = presentFTPRecord.payeeBkCod;

                    // ✅ 檢查序列化結果
                    if (string.IsNullOrEmpty(strPresentFTPRecord))
                    {
                        _logger.Warn("Serialization returned empty string for checkNo: {CheckNo}", checkInfoDB.checkNo);
                        errors.Add($"Empty serialization for {checkInfoDB.checkNo}");
                        continue;
                    }

                    sb.Append(strPresentFTPRecord);
                    recordNum++;
                    totalAmtInt += checkInfoDB.amt;

                    // ✅ 可選：記錄進度（每 100 筆）
                    if (recordNum % 100 == 0)
                    {
                        _logger.Info("Processed {Count} records, StringBuilder length: {Length}",
                            recordNum, sb.Length);
                    }
                }
                catch (Exception ex)
                {
                    // ✅ 記錄詳細錯誤
                    _logger.Error(ex, "Failed to serialize record for checkNo: {CheckNo}", checkInfoDB.checkNo);
                    errors.Add($"Serialization failed for {checkInfoDB.checkNo} - {ex.Message}");
                    continue; // 跳過此筆，繼續處理
                }
            }


            // ✅ 檢查是否有錯誤
            if (errors.Any())
            {
                _logger.Warn("Completed with {ErrorCount} errors out of {Total} records",
                    errors.Count, checkInfoDBList.Count);
            }

            _logger.Info("Final StringBuilder length: {Length}, records processed: {Count}",
              sb.Length, recordNum);

            // totalN/totalAmt are pre-padded here to the *field* width declared on
            // PresentFTPLastRecord ([StringLength(6)] / [StringLength(14)] - see
            // NIECheckCommon/Models/ExchangeModels.cs), not some other width. This used to be
            // PadLeft(10, '0') / PadLeft(15, '0') - 4/1 characters too wide. Because totalN/totalAmt
            // are declared as plain `string` (not a numeric type), FixedWidthSerializerLeftPad.Serialize
            // treats an over-length value as free text and truncates it with Substring(0, width) - i.e.
            // it keeps the *leftmost* characters and drops the rest, which for a zero-padded number
            // means losing the least-significant (rightmost) digits instead of the leading zeros. That
            // silently corrupted every 合計筆數/合計金額 trailer record ever produced here: e.g. 2 records
            // -> "2".PadLeft(10,'0')="0000000002" -> Substring(0,6)="000000" (reads back as 0, not 2);
            // amount 20180 -> PadLeft(15,'0')="000000000020180" -> Substring(0,14)="00000000002018"
            // (reads back as 2018, not 20180 - the trailing 0 is silently dropped). Padding to the
            // correct width (6/14) means the value never exceeds the field width, so the truncation
            // path in Serialize is never hit and the real value round-trips correctly.
            var presentFTPLastRecord = new PresentFTPLastRecord
            {
                totalN = recordNum.ToString().PadLeft(6, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(14, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>(presentFTPLastRecord));
            unsignedDataPayloadAPI09.prsnClrgN = recordNum.ToString();
            unsignedDataPayloadAPI09.prsnClrgTotal = totalAmtInt.ToString();
            var payload = sb.ToString();

            if (errors.Count() > 0)
            {
                unsignedDataPayloadAPI09.comment = string.Join("<br/>", errors);
                unsignedDataPayloadAPI09.comment.Substring(0, 80);
            }
            else
            {
                unsignedDataPayloadAPI09.comment = "no error --- 提示交換明細檔";
            }

            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: unsignedDataPayloadAPI09.prsnClrgFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: unsignedDataPayloadAPI09.prsnClrgFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger,
                    // PresentFTPLastRecord already embeds the spec-required literal "EOF" marker
                    // as part of the 23-byte trailer record serialized into `payload` just above
                    // (FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord> includes every
                    // [StringLength] property, eof included) - so eof: "" is passed here, or this
                    // call's own default eof="EOF" parameter would append a SECOND, redundant "EOF"
                    // after it, leaving the file ending in a literal "...totalNtotalAmtEOFEOF". The
                    // only place this file's content gets parsed back apart - UnsignedData8DBRow.
                    // EnsureParsed in ApiTestClient - only ever expects ONE trailing "EOF" (see its
                    // 2026-10-22 fix note); a doubled one throws its record-count arithmetic off by
                    // 3 characters, the same class of bug as the mismatched trailer width that fix
                    // corrected on the parsing side.
                    eof: ""
                );

            if (success)
            {
                logger.Info("SFTP 上傳成功");
                unsignedDataPayloadAPI09.comment += " SFTP 上傳成功";

                if (errors.Count() <= 0)
                {
                    unsignedDataPayloadAPI09.comment += " API Sent";
                    //var response = await SendPresentOneBank(unsignedDataPayloadAPI09);

                    try
                    {
                        _logger.Info("呼叫 SendPresentOneBank API，銀行代碼：{BankCode}",
                            unsignedDataPayloadAPI09.payeeBkCod);

                        var apiResponse = await SendPresentOneBank(unsignedDataPayloadAPI09, "");

                        // ===== 方法 A: ActionResult<T> 型別 =====
                        if (apiResponse.Value != null)
                        {
                            var rCode = apiResponse.Value.rCode;
                            var rCodeDesc = apiResponse.Value.rCodeDesc;
                            string seqNo = apiResponse.Value.seqNo;
                            //var rMsg = apiResponse.Value.rMsg;
                            //var txNo = apiResponse.Value.txNo;

                            //_logger.Info("API 回應：代碼={RCode}, 描述={RCodeDesc}, 訊息={RMsg}, 交易序號={TxNo}",
                            //    rCode, rCodeDesc, rMsg, txNo);

                            // 判斷成功或失敗
                            if (rCode == "0000")
                            {
                                _logger.Info("✅ 提示通知成功，交易序號：{seqNo}", seqNo);
                                unsignedDataPayloadAPI09.comment += $" | API 通知成功（交易序號：{seqNo}）";
                            }
                            else
                            {
                                _logger.Error("❌ 提示通知失敗：{RCode} - {RCodeDesc}", rCode, rCodeDesc);
                                unsignedDataPayloadAPI09.comment += $" | API 失敗：{rCode} - {rCodeDesc}";
                            }

                            // 記錄到資料庫（可選）
                            //await LogApiResponse(new ApiResponseLog
                            //{
                            //    TxNo = txNo,
                            //    RCode = rCode,
                            //    RCodeDesc = rCodeDesc,
                            //    RequestPayload = JsonSerializer.Serialize(unsignedDataPayloadAPI09),
                            //    ResponsePayload = JsonSerializer.Serialize(apiResponse.Value),
                            //    Timestamp = DateTime.UtcNow
                            //});
                        }
                        else
                        {
                            // 檢查是否為其他類型的 ActionResult
                            if (apiResponse.Result is BadRequestObjectResult badRequest)
                            {
                                _logger.Error("❌ API 請求錯誤：{Error}", badRequest.Value);
                                unsignedDataPayloadAPI09.comment += $" | API 請求錯誤：{badRequest.Value}";
                            }
                            else if (apiResponse.Result is NotFoundResult)
                            {
                                _logger.Error("❌ API 端點找不到");
                                unsignedDataPayloadAPI09.comment += " | API 端點找不到";
                            }
                            else
                            {
                                _logger.Error("❌ API 呼叫失敗，未知錯誤");
                                unsignedDataPayloadAPI09.comment += " | API 呼叫失敗";
                            }
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        _logger.Error(ex, "❌ HTTP 請求失敗");
                        unsignedDataPayloadAPI09.comment += $" | HTTP 錯誤：{ex.Message}";
                    }
                    catch (TaskCanceledException ex)
                    {
                        _logger.Error(ex, "❌ 請求逾時");
                        unsignedDataPayloadAPI09.comment += " | 請求逾時";
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "❌ API 呼叫發生未預期錯誤");
                        unsignedDataPayloadAPI09.comment += $" | 錯誤：{ex.Message}";
                    }

                    //if (response.Value.rCode == "0000")
                    //{
                    //    unsignedDataPayloadAPI09.comment += " API OK";
                    //}
                    //else
                    //{
                    //    unsignedDataPayloadAPI09.comment += $" API Failed {response.Value.rCode} - {response.Value.rCodeDesc}";
                    //}
                }
            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);
                unsignedDataPayloadAPI09.comment = $"SFTP upload failed: {errorCode} - {errorMsg}";
            }
            //_logger.Info("PresentOneBank: FTP upload succeeded. Path={0} Bank={1} Records={2} TotalAmt={3}", ftpFullPath, payeeBkCod, recordNum, totalAmtInt);
            return Ok(unsignedDataPayloadAPI09);
        }


        /// <summary>
        /// 預覽提示銀行的電子支票資料
        /// </summary>
        /// <param name="payeeBkCod"></param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<List<CheckDBEx>>> PresentOneBankPreview(string payeeBkCod, string nextDay, CancellationToken ct = default)
        {
            UnsignedDataPayload8_1 unsignedDataPayload8_1 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計
                                                                              //var baseQuery = _context.CheckDBExs
                                                                              //    .AsNoTracking()
                                                                              //    .Where(
                                                                              //    c => (string.IsNullOrEmpty(payeeBkCod) || string.IsNullOrEmpty(c.payeeBkCod) ? false : c.payeeBkCod.Contains(payeeBkCod))
                                                                              //    && (c.checkstatus == "03" /*|| c.checkstatus == "02"*/)
                                                                              //    && c.txType3_1 == "00"
                                                                              //    && (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01")
                                                                              //    && c.prsnClrgD != null
                                                                              //    );

            //var checkInfoDBList = await baseQuery
            //    .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0) // 對 yyyyMMdd 字串進行字典序比較
            //    .ToListAsync();


            var baseQuery = _context.CheckDBExs
              .AsNoTracking()
              .Include(c => c.depositCheckInfo)
                  .ThenInclude(d => d.holderInfo)
              .Include(c => c.endorseSignedInfo)
                  .ThenInclude(e => e.signedPayload)
                      .ThenInclude(p => p.endorseeInfo)
              .Include(c => c.userSignedInfo)
                  .ThenInclude(u => u.signedPayload)
                      .ThenInclude(p => p.payeeInfo)
              .AsSplitQuery()
              .Where(c =>
                  (c.depositCheckInfo != null &&
                   c.depositCheckInfo.holderInfo != null &&
                   c.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7) == payeeBkCod)
                  ||
                  (c.endorseSignedInfo != null &&
                   c.endorseSignedInfo.signedPayload != null &&
                   c.endorseSignedInfo.signedPayload.endorseeInfo != null &&
                   c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7) == payeeBkCod)
                  ||
                  (c.userSignedInfo != null &&
                   c.userSignedInfo.signedPayload != null &&
                   c.userSignedInfo.signedPayload.payeeInfo != null &&
                   c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7) == payeeBkCod)
              )
              .Where(c =>
                  c.checkStatus != null &&
                  c.checkStatus.EndsWith("託收") &&
                  (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01") &&
                  c.prsnClrgD != null
              );
            var checkInfoDBList = await baseQuery
                .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0) // 對 yyyyMMdd 字串進行字典序比較   99999999 is larger
                .ToListAsync();

            return Ok(checkInfoDBList);
        }

        /// <summary>
        /// (來自網頁) 9.0 API 提示通知 API 由「電子支票平台」發送到「提示銀行」
        /// </summary>
        /// <param name="unsignedDataPayload8_1"></param>
        /// <returns></returns>
        /// 
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        public async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank([FromBody] ECheck.Models.API09.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  PrsnClrgReqResponse,
                  PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData>,
                  ECheck.Models.API09.UserUnsignedData>(
                  userUnsignedData,
                  destId,
                  "01",
                  SendPresentOneBank1, ct);
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        private async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank1(PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData> request, CancellationToken ct = default)
        {
            try
            {
                PrsnClrgReqResponse prsnClrgReqResponse = new();

                //signedData6_1ResponseMsg = CreateResponse<SignedData6_1ResponseMsg, SignedData6_1Msg>(signedDataMsg,
                //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
                prsnClrgReqResponse = CreateResponseFromRequest<PrsnClrgReqResponse>(request,
                  /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


                // 取得目標銀行 URL（若有）
                if(request.TransData.userUnsignedData.payeeBkCod.Length == 8)
                {
                    var payeeBkCod7 = BankCodeConverter.ConvertPayeeBKCod8To7(request.TransData.userUnsignedData.payeeBkCod);
                    request.TransData.userUnsignedData.payeeBkCod = payeeBkCod7;
                }
                

                request.destID = request.TransData.userUnsignedData.payeeBkCod;

                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);

                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7320";

                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/prsnClrgReq";

                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //var outgoingResult = await _helper.OutGoingSendPayloadXXSave1Async < UnsignedDataPayload0, SignedDataResponseMsg0>

                    //Request<UnsignedDataPayload7_1> request = new();
                    //request.destID = "9990000";
                    //request.sourceID = sourceID;
                    //request.userUnsignedData = unsignedDataPayload7_1;

                    // TPayload must be the raw unsigned-data type, not PrsnClrgReqRequest<...> itself - see
                    // the matching fix/comment on NIBankECheck's OutGoingController.SendEnquery1 for why this
                    // wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload" expect a
                    // doubly-wrapped Request<PrsnClrgReqRequest<UserUnsignedData>> that `request` could
                    // never satisfy (CS1503).
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var outgoingResult = await _helper.SendPayloadAPI05Save1Async<ECheck.Models.API09.UserUnsignedData, Identity_DbContext, PrsnClrgReqResponse>
                           (
                           fullUrlOrRelativePath,
                           _context,
                           request,
                           userSignedSignature: null,
                           endrserSignature: null,
                           maxAttempts:1,
                           ct: /*CancellationToken.None*/cts.Token);

                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is PrsnClrgReqResponse createdData0)
                    {
                        prsnClrgReqResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is PrsnClrgReqResponse okData)
                    {
                        prsnClrgReqResponse = okData;
                    }
                    else if (outgoingResult.Value is PrsnClrgReqResponse directData)
                    {
                        prsnClrgReqResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        //if (error.rCode == "A304") goto overtimeSuccess; // 允許背書轉讓存入託收，若銀行回覆 A304
                        prsnClrgReqResponse.rCode = error.rCode;
                        prsnClrgReqResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(prsnClrgReqResponse);
                    }
                    // ✅ SendPayloadXXSave1Async's own "no response from remote / exhausted retries" fallback
                    // is Activator.CreateInstance<PrsnClrgReqResponse>() with only rCode/rCodeDesc set (e.g.
                    // "A304"/the timeout message) returned as BadRequestObjectResult - the branch above only
                    // matched DepAccountResponse, so this shape fell through to the generic "0368" branch
                    // below and silently discarded that more specific error message. Preserve it instead.
                    else if (outgoingResult.Result is BadRequestObjectResult badPrsnClrg && badPrsnClrg.Value is PrsnClrgReqResponse prsnClrgError)
                    {
                        prsnClrgReqResponse.rCode = prsnClrgError.rCode;
                        prsnClrgReqResponse.rCodeDesc = prsnClrgError.rCodeDesc;
                        return BadRequest(prsnClrgReqResponse);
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
                        prsnClrgReqResponse.rCode = "0368";
                        prsnClrgReqResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        return BadRequest(prsnClrgReqResponse);
                    }
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };

                    var strDebug = JsonConvert.SerializeObject(prsnClrgReqResponse, Formatting.None, settings);

                    return Ok(prsnClrgReqResponse);

                }
                else
                {
                    prsnClrgReqResponse.rCode = "0368";
                    prsnClrgReqResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位: ";
                    return BadRequest(prsnClrgReqResponse);
                }

            }
            catch (Exception ex)
            {
                return BadRequest(CreateResponseFromRequest<PrsnClrgReqResponse>(request,
                "0368", "不明錯誤發生，請洽詢相關單位"));
            }
        }



        #endregion 9.0 API

        #region 10.0 API 「確認回覆」API 訊息規格 銀行 => 電子支票平台 
        /// <summary>
        /// (來自銀行) 10.0 API 提供提示銀行於票據處理日 16:30~18:00 以「確認回覆」API 回覆提示交換明細檔予電子支票平台。回覆提示交換明細檔:參考附錄二之提出交換票據資料檔。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/prsnClrgConf")]
        public async Task<ActionResult</*PrsnClrgConfResponse*/SignedDataMultiSignatureDto>> ConfirmPresent(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {

            var outgoingResult = await ReceiveMessageWrapperAsync<
                    PrsnClrgConfResponse,
                    PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData>,
                    ECheck.Models.API10.UserUnsignedData>(
                    signedDataMultiSignatureDto,
                   ConfirmPresent01, ct);

            return await ProcessActionResultJWT<PrsnClrgConfResponse>(outgoingResult);
        }
        //public async Task<ActionResult<SignedData9_1ResponseMsg>> ConfirmPresent(SignedDataMultiSignatureDtest<UnsignedDataPayload9_1>> signedDataMultiSignatureDto)
        private async Task<ActionResult<PrsnClrgConfResponse>> ConfirmPresent01(PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            PrsnClrgConfResponse prsnClrgConfResponse = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            prsnClrgConfResponse = CreateResponseFromRequest<PrsnClrgConfResponse>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            //prsnClrgConfResponse.txNo = request?.txNo;

            // mock for the time being
            //if (DateTimeHelpers.TryParseSignedTime(request.txDateTime, out var msgTime0))
            //{
            //    if (!DateTimeHelpers.IsBetween16_30And18_00(msgTime0))
            //    {
            //        prsnClrgConfResponse.rCode = "0144";
            //        prsnClrgConfResponse.rCodeDesc = "Time window violation: only 16:30~18:00 allowed.";
            //        return Ok(prsnClrgConfResponse);
            //    }
            //}
            //else
            //{
            //    prsnClrgConfResponse.rCode = "0144";
            //    prsnClrgConfResponse.rCodeDesc = "Time window violation: only 16:30~18:00 allowed.";
            //    return Ok(prsnClrgConfResponse);
            //}


            try
            {

                var payloadObj = request?.TransData?.userUnsignedData ?? throw new ArgumentException("Missing payload");
                ECheck.Models.API10.UserUnsignedData userUnsignedDataAPI10 = payloadObj;

                var isBankCodeMatch = request.sourceID.Substring(0, 3) == userUnsignedDataAPI10.prsnClrgBkCod.Substring(0, 3);
                if (!isBankCodeMatch)
                {
                    prsnClrgConfResponse.rCode = "0142";
                    prsnClrgConfResponse.rCodeDesc = "BankCode Mismatch.";
                    return Ok(prsnClrgConfResponse);
                }

                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++=

                var logger = _logger/*LogManager.GetCurrentClassLogger()*/;
                var (success, fileContent, errorCode, errorMessage) =
                await IssueControllerFtpHelpers.ReadStringFromSftpAsync(
                _config["CenterSFTPServer"],
                22, //int port,
                _config["CenterSFTPUsername"], //string username,
                _config["CenterSFTPPassword"], //string password,
                payloadObj.prsnClrgConfR, //string remotePath,
                logger, //Logger logger,
                Encoding.UTF8//Encoding ? encoding = null,
                /*CancellationToken ct = default*/);

                //string fileContent = readResult.Content ?? string.Empty;


                // 2026-10-22 修正：這裡原本直接把整份 fileContent（N 筆 PresentFTPRecordToPay +
                // 23 bytes 合計列）丟給 DeserializeList<PresentFTPRecordToPay>(fileContent,
                // allowIncompleteLast: false) 解析，但 DeserializeList 要求輸入長度剛好是單筆寬度
                // (132 = 52 給 PresentFTPRecord 自己的欄位 + 80 給 result) 的整數倍 - 合計列的 23
                // bytes 混進去就會讓總長度對不上，拋出「輸入長度 ... 不是單筆記錄寬度 132 的整數倍」
                // 的 FormatException（例如 3 筆記錄 + 23 bytes 合計列 = 419，419 不是 132 的整數倍，
                // 即使拆開來看 3*132=396 本身是對的）。下面這段改成跟 ApiTestClient 的
                // UnsignedData8DBRow.EnsureParsed() 同一套「先扣掉合計列寬度、剩下的再整除單筆寬度」
                // 做法 - 這份結果檔本來就是同一套「整段無分隔字元流＋單一合計列」慣例（跟
                // PresentFTPRecord/PaidFTPRecord 系列一致），不是逐行、逐筆帶分隔字元的格式。
                var cleanedFileContent = (fileContent ?? string.Empty).Replace("\r", "").Replace("\n", "").TrimEnd('\x1A');
                int presentWidth = GetRecordWidth<PresentFTPRecordToPay>();
                int lastWidth = GetRecordWidth<PresentFTPLastRecord>();
                if (cleanedFileContent.Length < lastWidth)
                {
                    throw new FormatException($"內容長度 {cleanedFileContent.Length} 小於合計列寬度 {lastWidth}。");
                }

                int presentPortionLength = cleanedFileContent.Length - lastWidth;
                if (presentPortionLength % presentWidth != 0)
                {
                    throw new FormatException(
                        $"內容長度（扣除合計列 {lastWidth} 字元後）為 {presentPortionLength}，不是單筆提出交換票據資料結果檔記錄寬度 {presentWidth} 的整數倍，可能是內容截斷或格式不符。");
                }

                var presentPortion = cleanedFileContent.Substring(0, presentPortionLength);
                // 若為固定寬度多筆紀錄，可用 FixedWidthSerializer.DeserializeList<T> 解析
                var records = FixedWidthSerializer.DeserializeList</*PresentFTPRecord*/PresentFTPRecordToPay>(presentPortion, allowIncompleteLast: false);
                foreach (var rec in records)
                {
                    var result = await ProcessOnePresentFTPRecord10_1(rec);
                }
                // 合計列已經在上面被切掉、沒有混進 records 裡，所以這裡不再需要「跳過最後一筆」的
                // 寫法（原本那個 if (rec != records.Last()) 其實也沒有真的把合計列排除在長度檢查之外，
                // 只是湊巧跳過了 DeserializeList 解析結果裡的最後一個「record」，而且那個「record」
                // 本來就不應該存在 - 這裡索性解析出合計列 PresentFTPLastRecord，供之後要用時參考，
                // 目前尚未對 totalN/totalAmt 做任何核對，仍是「to do」。
                var lastSeg = cleanedFileContent.Substring(presentPortionLength, lastWidth);
                var lastRecord = FixedWidthSerializer.Deserialize<PresentFTPLastRecord>(lastSeg);
                // to do : 核對 lastRecord.totalN/totalAmt 跟實際解析出的筆數/金額是否一致
                return Ok(prsnClrgConfResponse);

            }
            catch (Exception ex)
            {
                prsnClrgConfResponse.rCode = "0131";
                prsnClrgConfResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(prsnClrgConfResponse);
            }
        }

        /// <summary>
        /// 用反射加總型別 T 上每個標了 [StringLength] 屬性的 MaximumLength，取得這個型別的固定寬度
        /// 總長度 - 2026-10-22 新增，供 ConfirmPresent01 解析「提出交換票據資料結果檔」(FILE002) 用，
        /// 跟 ApiTestClient/Models/UnsignedData8DBRow.cs 裡同名、同寫法的私有方法是同一套邏輯（那邊
        /// 用於解析方向相反的「提出交換票據資料檔」），這裡沒有共用同一份程式碼，是各自獨立的副本。
        /// </summary>
        private static int GetRecordWidth<T>()
        {
            return typeof(T).GetProperties()
                .Select(p => p.GetCustomAttribute<StringLengthAttribute>())
                .Where(sl => sl != null)
                .Sum(sl => sl!.MaximumLength);
        }

        private async Task<ActionResult<bool>> ProcessOnePresentFTPRecord10_1(/*PresentFTPRecord*/ PresentFTPRecordToPay presentFTPRecord, CancellationToken ct = default)
        {
            // BUG FIX (2026-10-28): this method makes up to 4 separate SaveChangesAsync() calls
            // (checkStatus update, PaidFTPRecordDBs remove+add, SignedDataMsgDBs add) with no
            // transaction wrapping them - if a later save in the same call threw (e.g. a constraint
            // violation on the final SignedDataMsgDBs insert), the earlier saves in this same record
            // were already committed and stayed committed, leaving this one record's own writes
            // half-applied (e.g. checkInfoDBExisted.checkStatus already flipped and saved, but the
            // SignedDataMsgDB audit row that's supposed to accompany that status change never written).
            // Wrapping the whole method body in one transaction makes a single record's writes atomic:
            // either everything below commits together, or (on exception) everything rolls back
            // together. Declared here (outside try) rather than inside it so the catch block below can
            // still reach it to roll back - a 'using var' declared inside try is out of scope in catch.
            // This covers only per-record atomicity, not the batch as a whole - the caller's foreach
            // loop (ConfirmPresent01) still processes/commits each record independently and does not
            // stop or roll back other records if one record fails.
            //
            // BUG FIX (2026-10-30): this DbContext is configured with SQL Server's retry-on-failure
            // execution strategy (SqlServerRetryingExecutionStrategy), which EF Core requires because a
            // transient failure needs retrying the WHOLE unit of work atomically - including the
            // BeginTransactionAsync call itself, not just the SaveChangesAsync calls inside it. Calling
            // BeginTransactionAsync directly (as this did) throws "The configured execution strategy
            // 'SqlServerRetryingExecutionStrategy' does not support user-initiated transactions" the
            // moment it runs, because EF Core can't safely retry a transaction it didn't create and
            // wrap itself. Fix: run the whole transaction (begin/commit/rollback and everything in
            // between) inside the delegate passed to strategy.ExecuteAsync, so EF Core owns retrying the
            // entire delegate as one atomic unit on a transient failure. The explicit <ActionResult<bool>>
            // type argument is required, not optional - without it, the compiler can't infer a common
            // type for this lambda's mixed return statements (Ok(true)/Ok(false) vs plain false) the way
            // it could when they were return statements directly inside a method already declared to
            // return Task<ActionResult<bool>>. Indentation of the method body below is left as it was
            // before this fix (not reflowed one level deeper for the new nesting) to keep this diff
            // reviewable - Visual Studio's auto-format (Ctrl+K, Ctrl+D) will fix it cosmetically if wanted.
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<ActionResult<bool>>(async () =>
            {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {

                CheckDBEx checkInfoDBNew = _mapper.Map<CheckDBEx>(_mapper.Map<PaidFTPRecord>(presentFTPRecord));

                // BUG FIX (2026-10-28): the record-matching comparisons below used to reconstruct a
                // 7-digit code from the FTP file's 8-digit payingBkCod/payeeBkCod by hardcoding the branch
                // code's lost leading digit to '0' (ConvertPayeeBKCod8To7's own "⚠️ 資訊損失警告" doc
                // comment in BankCodeConverter.cs) - the 8-digit FTP format never carries that digit in the
                // first place (ConvertPayingBKCod9To8 keeps only the branch's LAST 3 digits when building
                // the 8-digit form), so there was nothing to "reconstruct": the old payingBkCod7/
                // payeeBkCod7-based comparisons only matched c.payingBkCod/c.getPayeeBankCod()'s true
                // (undegraded) 9-digit value when that branch's real leading digit happened to be '0'.
                // Fixed the matching below to compare both sides at the FTP file's actual precision
                // (bank3 + the branch's last 3 digits) instead. payeeBkCod7 itself is kept (still lossy,
                // unchanged) because it's also used further down as SignedDataMsgDB.sourceID - a plain
                // nvarchar(7) storage field, not a comparison key, so the lossy-but-valid-format 7-digit
                // value is fine there. payingBkCod7 had no other use in this method and is removed.
                var payeeBkCod7 = BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(presentFTPRecord.payeeBkCod);
                var payingBkCodBank3 = presentFTPRecord.payingBkCod.Substring(2, 3);
                var payingBkCodBranch3 = presentFTPRecord.payingBkCod.Substring(5, 3);
                var payeeBkCodBank3 = presentFTPRecord.payeeBkCod.Substring(2, 3);
                var payeeBkCodBranch3 = presentFTPRecord.payeeBkCod.Substring(5, 3);

                //var checkInfoDBExisted = await _context.CheckDBExs.FirstOrDefaultAsync(c=>
                //(   c.payingBkCod == payingBkCod7 &&
                //    c.checkNo.Substring(2,7) == checkInfoDBNew.checkNo
                //    &&   c.getPayeeBankCod() == payeeBkCod7
                //)
                //);

                //var DBExisted = await _context.CheckDBExs.Where(c =>
                //(c.payingBkCod == payingBkCod7 &&
                //    c.checkNo.Substring(2, 7) == checkInfoDBNew.checkNo

                //)).ToListAsync();
                //var checkInfoDBExisted = DBExisted.FirstOrDefault(c=>c.getPayeeBankCod() == payeeBkCod7);

                var checkInfoDBCandidates0 = await _context.CheckDBExs.Where(c =>
                (c.payingBkCod.Substring(2, 3) == payingBkCodBank3 &&
                    c.payingBkCod.Substring(6, 3) == payingBkCodBranch3 &&
                    c.checkNo.Substring(2, 7) == checkInfoDBNew.checkNo
                )
                ).ToListAsync();

                List<CheckDBEx> checkInfoDBCandidates = new();
                foreach (var check in checkInfoDBCandidates0)
                {
                    var check00 = (await _checkDBExsController.GetCheckDBEx(check.Id)).Value;
                    checkInfoDBCandidates.Add(check00);
                }
                var checkInfoDBExisted = checkInfoDBCandidates.FirstOrDefault(c =>
                    c.getPayeeBankCod().Substring(2, 3) == payeeBkCodBank3 &&
                    c.getPayeeBankCod().Substring(6, 3) == payeeBkCodBranch3);

                if (checkInfoDBExisted != null && presentFTPRecord.result.EndsWith("ok"))
                {
                    // BUG FIX (2026-10-26): txListItem.Id was never reset after mapping from
                    // checkInfoDBExisted (CheckDBEx) - CheckDBEx has its own EF-generated identity Id, and
                    // AutoMapper's convention-based mapping copies same-named properties, so txListItem.Id
                    // came out holding that CheckDBEx row's own Id instead of staying 0. TxListItem.Id is
                    // itself an identity column (SignedDataMsgDB.txListItem is a newly-Added navigation, so
                    // EF tries to INSERT a new TxListItem row), so SQL Server rejects the explicit non-zero
                    // value: "當 IDENTITY_INSERT 設為 OFF 時，無法將外顯值插入資料表 'TxListItem' 的識別欄位中"。
                    // Same class of bug, same fix, as paidFTPRecordDB.Id = 0 a few lines below in this same
                    // method (and record.Id = 0 in ProcessOneRetrieveReturnedRecord14_1) - this call site
                    // just never got the same treatment. _mapper.Map<TxListItem>(checkInfoTrace) elsewhere
                    // in this file (line ~337) is unaffected: CheckInfoTrace has no Id property of its own,
                    // so there is nothing for AutoMapper to copy there.
                    NIECheckCommon.Models.TxListItem txListItem = _mapper.Map<NIECheckCommon.Models.TxListItem>(checkInfoDBExisted);
                    txListItem.Id = 0;
                    txListItem.issueTxResult = checkInfoDBExisted.checkStatus;
                    checkInfoDBExisted.checkStatus = "提示交換成功";
                    await _context.SaveChangesAsync();

                    var listExisted = await _context.PaidFTPRecordDBs.Where(e => e.payeeBkCod == presentFTPRecord.payeeBkCod
                    && e.payingBkCod == presentFTPRecord.payingBkCod
                    && e.checkNo == presentFTPRecord.checkNo).ToListAsync();
                    if (listExisted != null && listExisted.Count > 0)
                    {
                        foreach (var item in listExisted)
                        {
                            _context.PaidFTPRecordDBs.Remove(item);
                        }
                        await _context.SaveChangesAsync();
                    }

                    PaidFTPRecord paidFTPRecord = _mapper.Map<PaidFTPRecord>(presentFTPRecord);
                    PaidFTPRecordDB paidFTPRecordDB = _mapper.Map<PaidFTPRecordDB>(paidFTPRecord);
                    paidFTPRecordDB.PaidFTPRecordDate = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
                    paidFTPRecordDB.Id = 0;
                    await _context.PaidFTPRecordDBs.AddAsync(paidFTPRecordDB);
                    await _context.SaveChangesAsync();

                    txListItem.acceptTxResult = "提示交換";
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };

                    // BUG FIX (2026-10-26): sourceID was set from presentFTPRecord.payeeBkCod directly -
                    // that's 8 characters ([StringLength(8, MinimumLength = 8)] on PresentFTPRecord.payeeBkCod),
                    // but SignedDataMsgDB.sourceID is only [StringLength(7)] (nvarchar(7) in the DB, confirmed
                    // in the latest EF migration snapshot) - every single call here overflowed it by exactly 1
                    // character, which is exactly what "字串或二進位資料會被截斷" means. The correctly-converted
                    // 7-digit value was already sitting right there as payeeBkCod7 (computed at the top of this
                    // method via BankCodeConverter.ConvertPayeeBKCod8To7_ForMap) - just wasn't used here. This
                    // bug was previously masked by the 'backup'-is-null bug fixed earlier (that one failed the
                    // same SaveChangesAsync batch first), so it only surfaced once that one was fixed.
                    // Also stopped re-appending onto checkInfoDBExisted.checkStatus a second time here: it was
                    // already updated once (+= "成功") a few lines above and saved; appending "失敗" again on
                    // this - the SUCCESS path - was wrong (copy/paste from the failure branch below), and doing
                    // it via "+=" meant every reprocessing of the same row made checkStatus permanently longer,
                    // risking the same truncation error again later against checkStatus's own nvarchar(20)
                    // column once enough "成功"/"失敗" text has piled up. Now it just reads the value already
                    // set above, unchanged.
                    SignedDataMsgDB signedDataMsgDB = new SignedDataMsgDB
                    {
                        Id = 0,
                        seqNo = await _seqNoGenerator.GenerateAsync(),
                        txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss"),
                        sourceID = payeeBkCod7,
                        destID = "9990000",
                        msgJsonRequest = JsonConvert.SerializeObject(presentFTPRecord, Formatting.None, settings),
                        msgJsonReply = JsonConvert.SerializeObject(paidFTPRecord, Formatting.None, settings),
                        bizDate = DateTimeOffset.Now.ToString("yyyyMMdd"),
                        checkStatus = checkInfoDBExisted.checkStatus,
                        time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                        rCode = string.Empty,
                        rCodeDesc = string.Empty,
                        msgCode = "ConfirmPresent:ProcessOnePresentFTPRecord10_1",
                        objectName = " ",
                        txListItem = txListItem
                    };
                   
                    await _context.SignedDataMsgDBs.AddAsync(signedDataMsgDB);

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return Ok(true);
                }
                else {
                    // BUG FIX (2026-10-26): txListItem.Id was never reset after mapping from
                    // checkInfoDBExisted (CheckDBEx) - CheckDBEx has its own EF-generated identity Id, and
                    // AutoMapper's convention-based mapping copies same-named properties, so txListItem.Id
                    // came out holding that CheckDBEx row's own Id instead of staying 0. TxListItem.Id is
                    // itself an identity column (SignedDataMsgDB.txListItem is a newly-Added navigation, so
                    // EF tries to INSERT a new TxListItem row), so SQL Server rejects the explicit non-zero
                    // value: "當 IDENTITY_INSERT 設為 OFF 時，無法將外顯值插入資料表 'TxListItem' 的識別欄位中"。
                    // Same class of bug, same fix, as paidFTPRecordDB.Id = 0 a few lines below in this same
                    // method (and record.Id = 0 in ProcessOneRetrieveReturnedRecord14_1) - this call site
                    // just never got the same treatment. _mapper.Map<TxListItem>(checkInfoTrace) elsewhere
                    // in this file (line ~337) is unaffected: CheckInfoTrace has no Id property of its own,
                    // so there is nothing for AutoMapper to copy there.
                    NIECheckCommon.Models.TxListItem txListItem = _mapper.Map<NIECheckCommon.Models.TxListItem>(checkInfoDBExisted);
                    txListItem.Id = 0;
                    txListItem.issueTxResult = checkInfoDBExisted.checkStatus;
                    checkInfoDBExisted.checkStatus = "提示交換失敗";
                    await _context.SaveChangesAsync();
                    
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };
                    PaidFTPRecord paidFTPRecord = _mapper.Map<PaidFTPRecord>(presentFTPRecord);
                    // BUG FIX (2026-10-26): same sourceID width bug as the "ok" branch above (see that
                    // branch's own comment for the full explanation) - presentFTPRecord.payeeBkCod is 8 chars,
                    // SignedDataMsgDB.sourceID is nvarchar(7); fixed the same way, using the already-converted
                    // payeeBkCod7. Also stopped double-appending "失敗" onto checkInfoDBExisted.checkStatus: it
                    // was already appended once a few lines above and saved - appending it again here just
                    // double-counted "失敗" for a single failure (and, same as the "ok" branch, kept growing
                    // checkStatus without bound on every reprocessing of the same row, which could eventually
                    // overflow checkStatus's own nvarchar(20) column too). Now it just reads the value already
                    // set above, unchanged.
                    SignedDataMsgDB signedDataMsgDB = new SignedDataMsgDB
                    {
                        Id = 0,
                        seqNo = await _seqNoGenerator.GenerateAsync(),
                        txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss"),
                        sourceID = payeeBkCod7,
                        destID = "9990000",
                        msgJsonRequest = JsonConvert.SerializeObject(presentFTPRecord, Formatting.None, settings),
                        msgJsonReply = JsonConvert.SerializeObject(paidFTPRecord, Formatting.None, settings),
                        bizDate = DateTimeOffset.Now.ToString("yyyyMMdd"),
                        checkStatus = checkInfoDBExisted.checkStatus,
                        time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                        rCode = string.Empty,
                        rCodeDesc= string.Empty,
                        msgCode = "ConfirmPresent:ProcessOnePresentFTPRecord10_1",
                        objectName = " ",
                        txListItem = txListItem
                    };
                   
                    await _context.SignedDataMsgDBs.AddAsync(signedDataMsgDB);
                    await _context.SaveChangesAsync();

                    //return Ok(true);

                    await transaction.CommitAsync();

                    return Ok(false);
                }
                //return false;
            }
            catch (Exception ex)
            {
                // BUG FIX (2026-10-28): roll back whatever this record's own SaveChangesAsync() calls
                // already committed above before this exception, so a mid-record failure doesn't leave
                // a half-updated row (see the transaction-begin comment at the top of this method).
                // transaction is always assigned by the time this catch runs - if BeginTransactionAsync
                // itself had thrown, that happens before try is entered, so this catch is never reached
                // for that case (it propagates straight to this method's own caller instead). The nested
                // try/catch here is only to guard against RollbackAsync itself throwing (e.g. connection
                // already lost) so that failure doesn't stop ex below from being logged.
                try
                {
                    await transaction.RollbackAsync();
                }
                catch (Exception rollbackEx)
                {
                    _logger.Error("ProcessOnePresentFTPRecord10_1: Rollback failed. Message={0}", rollbackEx.Message);
                }
                _logger.Error("ProcessOnePayload9_1: Exception occurred. Message={0}", ex.Message);
                return false;
            }
            });
        }


        #endregion 10.0 API . 「確認回覆」API 訊息規格  bank---> center

        private static string DecodeBase64UrlToString(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            var s = input.Trim();
            // URL-safe -> standard Base64
            s = s.Replace('-', '+').Replace('_', '/');
            // 補上 padding
            var pad = s.Length % 4;
            if (pad == 2) s += "==";
            else if (pad == 3) s += "=";
            else if (pad == 1) s += "===";

            try
            {
                var bytes = Convert.FromBase64String(s);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                // 不是有效 Base64 則直接回傳原始字串（保持相容）
                return input;
            }
        }


        #region 11.0 API 「提回通知」API 訊息規格   電子支票平台 =>  銀行 
        /// <summary>
        /// 提回票據  11.0 API  提回通知 (POST銀行指定之 host/ECHECK_API/V1/msg/paidInfoReq)
        /// </summary>
        /// <param name="paidBkCod">提回銀行</param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<PaidInfoReqResponse>> PaidOneBank(string paidBkCod, string nextDay, CancellationToken ct = default)
        {
            ECheck.Models.API11.UserUnsignedData payload = null;
            var outgoingResult = await PaidOneBank0(paidBkCod, nextDay);  //Processes payment information for a specified bank and date, aggregates the results, and uploads the data to
            if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is ECheck.Models.API11.UserUnsignedData createdData0)
            {
                payload = createdData0;
            }
            else if (outgoingResult.Result is OkObjectResult ok && ok.Value is ECheck.Models.API11.UserUnsignedData okData)
            {
                payload = okData;
            }
            else if (outgoingResult.Value is ECheck.Models.API11.UserUnsignedData directData)
            {
                payload = directData;
            }
            else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300 && obj.Value is ECheck.Models.API11.UserUnsignedData objData)
            {
                payload = objData;
            }
            else
            {
                
            }
            // V4 Phase 4：0372「提回銀行代號不存在」，見 PaidOneBank0 開頭新增的檢查。這裡要在
            // 既有的「非 no error 就丟例外」判斷之前先攔截，因為那個 throw 在 try/catch 區塊外面，
            // 丟出去就直接變成未處理例外（既有行為，這裡不去動它），沒辦法在下面的 catch 裡回
            // 乾淨的 BadRequest，所以這個新情形改成直接回應，不走那條路徑。
            if (payload != null && payload.comment == "提回銀行代號不存在")
            {
                SignedData9_1ResponseMsg bankNotFoundResponse = new SignedData9_1ResponseMsg
                {
                    rCode = "0372",
                    rCodeDesc = "提回銀行代號不存在"
                };
                return BadRequest(bankNotFoundResponse);
            }
            if (payload != null && !payload.comment.Contains("no error"))
            {
                throw new Exception("Error occurred during PaidOneBank0 processing: " + payload.comment);
            }
            try
            {
                //PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request2 = new PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>
                //{
                //    sourceID = "9990000",
                //    destID = paidBkCod,//request.destID,
                //    seqNo = await _seqNoGenerator.GenerateAsync(),
                //    TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<ECheck.Models.API11.UserUnsignedData>
                //    {
                //        userUnsignedData = payload
                //    }
                //    //txNo = null,
                //    //txType = null,
                //    //flagType = null,

                //}; //
                //request2.TransData.userUnsignedData = payload;
                var res = await SendPaidOneBank(/*request2*/payload, paidBkCod);  // send request to bank and get response
                return res;
            }
            catch (Exception ex)
            {
                // BUG FIX (2026-10-27): this label was hardcoded to "Destination bank URL not found."
                // for ANY exception thrown anywhere inside SendPaidOneBank (which calls
                // SendMessageWrapperAsync -> _seqNoGenerator.GenerateAsync / HandleMessageAsync's own
                // SignedDataMsgDB save / UpdateSignedDataResponseAsync, none of which have anything to do
                // with looking up a destination bank URL - that lookup, inside SendPaidOneBank01, already
                // has its own non-throwing fallback to "https://localhost:7320" when a bank's WebIP is
                // empty, so this catch could never legitimately be reached BY that specific condition in
                // the first place). Confirmed misleading by a real case: a SqlException from
                // SeqNoGenerator.GenerateAsync (SQL Server's transaction log for the database being full)
                // came back to the caller as "System Error: Destination bank URL not found.資料庫
                // 'NICheck.Data' 的交易記錄已滿..." - a database-capacity problem that reads like a
                // bank-configuration problem, actively pointing troubleshooting in the wrong direction.
                // Report what actually happened instead: the exception's own type and message, with no
                // assumption about which step inside SendPaidOneBank failed.
                SignedData9_1ResponseMsg errorResponse = new SignedData9_1ResponseMsg
                {
                    rCode = "0125",
                    rCodeDesc = $"System Error during SendPaidOneBank ({ex.GetType().Name}): {ex.Message}"
                };
                return BadRequest(errorResponse);
            }
        }


        [HttpGet]
        private async Task<ActionResult<Dictionary<string, PaidInfoReqResponse?>?>>  PaidAllGroupByBankcode(string nextDay, CancellationToken ct = default)
        {
            //DateTimeOffset nextDayDate = new DateTimeOffset(DateTime.Parse(nextDay));
            if (!DateTimeOffset.TryParseExact(
                nextDay,
                "yyyyMMdd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeLocal,
                out var nextDayDate))
            {
                return null;
            }


            Dictionary<string, PaidInfoReqResponse?> dic = new();

            var baseQuery = _context.PaidFTPRecordDBs
                .AsNoTracking()
                .Where(c =>
                    !string.IsNullOrEmpty(c.payeeBkCod) &&
                    DateTimeHelpers.IsSameLocalDay(c.PaidFTPRecordDate, nextDayDate))
                    ;

            var groupedQuery = baseQuery.GroupBy(c => c.payingBkCod)
                .Select(g => new
                {
                    PayingBkCod = g.Key,
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .ToList();

            foreach (var group in groupedQuery)
            {
                var one = await PaidOneBank(group.PayingBkCod, nextDay);
                var r = one.Value;
                if (r?.rCode == "0000")
                {
                    dic["#" + group.PayingBkCod] = r;
                }
                else
                {
                    dic[group.PayingBkCod] = r;
                }
            }
            return Ok(dic);
        }




        /// <summary>
        /// 處理指定銀行和日期的支付信息，匯總結果，並將數據上傳到
        /// SFTP 伺服器。
        /// </summary>
        /// <remarks>This method retrieves check records for the specified bank and date, serializes the
        /// payment data, and attempts to upload the resulting file to a configured SFTP server. Any errors encountered
        /// during processing or upload are included in the response comment. The method is asynchronous and intended
        /// for use in scenarios where payment data must be aggregated and transferred securely.</remarks>
        /// <param name="paidBkCod">The code that identifies the bank for which payment information is being processed. Cannot be null or empty.</param>
        /// <param name="nextDay">The date for which payment information is to be processed, formatted as a string. Must match the expected
        /// date format used in the database.</param>
        /// <returns>An ActionResult containing an UnsignedDataPayload10_1 object with details about the processed payment
        /// information, including summary statistics and upload status.</returns>
        private async Task<ActionResult<ECheck.Models.API11.UserUnsignedData>> PaidOneBank0(string paidBkCod, string nextDay, CancellationToken ct = default)
        {
            ECheck.Models.API11.UserUnsignedData userUnsignedData = new();

            // V4 Phase 4：新增錯誤碼 0372「提回銀行代號不存在」，用於提回通知(11.0 API)非成功回覆。
            // 這個方法原本完全沒有檢查 paidBkCod 是否為已登記的參加銀行（9.0 API 的 PresentOneBank
            // 已有同類檢查，這裡補上對應版本）。沿用這個方法既有的「用 comment 文字signal錯誤，
            // 由呼叫端 PaidOneBank 判斷 comment 是否包含 "no error" 再決定要不要丟例外」的既有慣例，
            // 而不是改變回傳型態——PaidOneBank 目前用 ex.Message 內容特判這個情形並回 0372
            // （見 PaidOneBank 的 catch 區塊），其餘例外仍回舊有的 0125。
            var paidBankExists = await _context.BankInfoDBs.AnyAsync(e => e.Code == paidBkCod);
            if (!paidBankExists)
            {
                userUnsignedData.paidBkCod = paidBkCod;
                userUnsignedData.comment = "提回銀行代號不存在";
                return Ok(userUnsignedData);
            }

            //var checkInfoDBList = await _context.CheckInfoDBs
            //    .Where(c => c.payingBkCod == paidBkCod && c.prsnClrgD == nextDay && c.checkstatus == "03")
            //    .ToListAsync();

            // BUG FIX (2026-10-26): EF Core (SQL Server provider) cannot translate a call to a plain
            // C# static method (BankCodeConverter.ConvertBKCod8To7) into SQL when it is applied to a
            // column inside a LINQ-to-Entities Where() - there is no way for EF to know what SQL that
            // method body corresponds to, so it throws InvalidOperationException ("could not be
            // translated") at the first query that tries this, rather than silently falling back to
            // client evaluation (EF Core 3.0+ removed automatic client evaluation for this exact reason).
            // c.payingBkCod/c.payeeBkCod are both [StringLength(8, MinimumLength = 8)] (ExchangeModels.cs,
            // PaidFTPRecord base class): 2-char exchange code + 3-char bank code + 3-char branch code.
            // ConvertBKCod8To7's own logic (BankCodeConverter.cs) is exactly
            // Substring(2,3) + "0" + Substring(5,3) (drop the 2-char exchange prefix, keep the 3-char
            // bank code, zero-pad the 3-char branch code to 4 digits) - both Substring and string
            // concatenation ARE translatable by the SQL Server EF Core provider, so inlining that same
            // logic directly in the Where() (instead of calling the helper method) keeps this a single
            // SQL query instead of needing AsEnumerable()/ToListAsync()-then-filter client-side evaluation.
            var paidFTPRecordDBList = await _context.PaidFTPRecordDBs
               .Where(c => (c.payingBkCod.Substring(2, 3) + "0" + c.payingBkCod.Substring(5, 3)) == paidBkCod)
               .ToListAsync();

            var stats = await _context.PaidFTPRecordDBs
                .Where(c => (c.payeeBkCod.Substring(2, 3) + "0" + c.payeeBkCod.Substring(5, 3)) == paidBkCod)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .FirstOrDefaultAsync();

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            //unsignedDataPayload10_1 = new();
            userUnsignedData.paidBkCod = paidBkCod;
            userUnsignedData.paidInfoD = nextDay;
            userUnsignedData.paidInfoN = count.ToString();
            userUnsignedData.paidInfoTotal = totalAmt.ToString();
            userUnsignedData.paidInfoFile = $"{paidBkCod}_RET001"; /*$"{paidBkCod}";*/
            userUnsignedData.paidInfoFTP = _config["CenterSFTPServer"];
            userUnsignedData.comment = "提回交換明細檔";
            userUnsignedData.paidInfoFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyyMMddHHmmss");

            // var ftpFullPath = $"{unsignedDataPayload10_1.paidInfoFTP}/EC_b+7{paidBkCod}_FILE001.txt";

            var sb = new StringBuilder();
            int recordNum = 0;
            long totalAmtInt = 0;
            var errors = new List<string>();
            foreach (var checkInfoDB in paidFTPRecordDBList)
            {
                //var paidFTPRecord = _mapper.Map<PaidFTPRecord>(checkInfoDB);
                //var strPaidFTPRecord = FixedWidthSerializerLeftPad.Serialize<PaidFTPRecord>(paidFTPRecord);
                //sb.Append(strPaidFTPRecord);
                //recordNum++;
                //totalAmtInt += checkInfoDB.amt;

                try
                {
                    PaidFTPRecord paidFTPRecord = _mapper.Map<PaidFTPRecord>(checkInfoDB);
                    var strPaidFTPRecord = FixedWidthSerializerLeftPad.Serialize<PaidFTPRecord>(paidFTPRecord);
                    // ✅ 檢查序列化結果
                    if (string.IsNullOrEmpty(strPaidFTPRecord))
                    {
                        _logger.Warn("Serialization returned empty string for checkNo: {CheckNo}", checkInfoDB.checkNo);
                        errors.Add($"Empty serialization for {checkInfoDB.checkNo}");
                        continue;
                    }

                    sb.Append(strPaidFTPRecord);
                    recordNum++;
                    totalAmtInt += checkInfoDB.amt;

                    // ✅ 可選：記錄進度（每 100 筆）
                    if (recordNum % 100 == 0)
                    {
                        _logger.Info("Processed {Count} records, StringBuilder length: {Length}",
                            recordNum, sb.Length);
                    }
                }
                catch (Exception ex)
                {
                    // ✅ 記錄詳細錯誤
                    _logger.Error(ex, "Failed to serialize record for checkNo: {CheckNo}", checkInfoDB.checkNo);
                    errors.Add($"Serialization failed for {checkInfoDB.checkNo} - {ex.Message}");
                    continue; // 跳過此筆，繼續處理
                }

            }

            // totalN/totalAmt are pre-padded here to the *field* width declared on
            // PaidFTPRecordLastRecord ([StringLength(6)] / [StringLength(14)] - see
            // NIECheckCommon/Models/ExchangeModels.cs), not some other width. This used to be
            // PadLeft(10, '0') / PadLeft(15, '0') - 4/1 characters too wide. Because totalN/totalAmt
            // are declared as plain `string` (not a numeric type), FixedWidthSerializerLeftPad.Serialize
            // treats an over-length value as free text and truncates it with Substring(0, width) - i.e.
            // it keeps the *leftmost* characters and drops the rest, which for a zero-padded number
            // means losing the least-significant (rightmost) digits instead of the leading zeros. That
            // silently corrupted every 合計筆數/合計金額 trailer record ever produced here: e.g. 2 records
            // -> "2".PadLeft(10,'0')="0000000002" -> Substring(0,6)="000000" (reads back as 0, not 2);
            // amount 20180 -> PadLeft(15,'0')="000000000020180" -> Substring(0,14)="00000000002018"
            // (reads back as 2018, not 20180 - the trailing 0 is silently dropped). Padding to the
            // correct width (6/14) means the value never exceeds the field width, so the truncation
            // path in Serialize is never hit and the real value round-trips correctly.
            //
            // BUG FIX (2026-10-27): this used to build a PresentFTPLastRecord - the WRONG trailer type.
            // PresentFTPLastRecord is the 提示 (presentment) direction's own trailer (built by
            // PresentOneBank/PresentOneBankList for the 9.0 API file); this method (PaidOneBank0) builds
            // the 提回 (paid-back) direction's file (11.0 API), whose trailer type is
            // PaidFTPRecordLastRecord - a separate type that happens to be structurally identical right
            // now (totalN(6)+totalAmt(14)+eof(3)=23 bytes each, after PaidFTPRecordLastRecord's own
            // missing-eof-field fix, same date), but is not guaranteed to stay that way, and using the
            // wrong type here was silently relying on that coincidence rather than being semantically
            // correct. Caught while tracing why ApiTestClient's UnsignedData10DBRow detail panel
            // (「提回交換處理(S4)」) was decoding this same file's trailer wrong ("合計金額：00000060540EOF"
            // / a 3-byte-short width-mismatch error) - that symptom was ultimately caused by
            // PaidFTPRecordLastRecord missing its own eof field (fixed separately, same date, in
            // ExchangeModels.cs), but this method building the trailer with the wrong type entirely was
            // a second, independent bug found along the way.
            var paidFTPRecordLastRecord = new PaidFTPRecordLastRecord
            {
                totalN = recordNum.ToString().PadLeft(6, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(14, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PaidFTPRecordLastRecord>(paidFTPRecordLastRecord));


            if (errors.Count() > 0)
            {
                userUnsignedData.comment = string.Join("<br/>", errors);
                userUnsignedData.comment = userUnsignedData.comment.Substring(0, 80);
            }
            else
            {
                userUnsignedData.comment = "no error --- 提示交換明細檔";
            }

            var payload = sb.ToString();


            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: userUnsignedData.paidInfoFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: userUnsignedData.paidInfoFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger,
                    // PresentFTPLastRecord already embeds the spec-required literal "EOF" marker
                    // as part of the 23-byte trailer record serialized into `payload` just above
                    // (FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord> includes every
                    // [StringLength] property, eof included) - so eof: "" is passed here, or this
                    // call's own default eof="EOF" parameter would append a SECOND, redundant "EOF"
                    // after it, leaving the file ending in a literal "...totalNtotalAmtEOFEOF". The
                    // only place this file's content gets parsed back apart - UnsignedData8DBRow.
                    // EnsureParsed in ApiTestClient - only ever expects ONE trailing "EOF" (see its
                    // 2026-10-22 fix note); a doubled one throws its record-count arithmetic off by
                    // 3 characters, the same class of bug as the mismatched trailer width that fix
                    // corrected on the parsing side.
                    eof: ""
                );
            if (success)
            {
                logger.Info("SFTP 上傳成功");
            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);

            }
            return Ok(userUnsignedData);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedDataResponseMsg7_1))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        public async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank([FromBody] ECheck.Models.API11.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  PaidInfoReqResponse,
                  PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>,
                  ECheck.Models.API11.UserUnsignedData>(
                  userUnsignedData,
                  destId,
                  "01",
                  SendPaidOneBank01, ct);
        }

        private async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank01(PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request, CancellationToken ct = default)
        {
            try
            {
                PaidInfoReqResponse paidInfoReqResponse = new();

                //signedData6_1ResponseMsg = CreateResponse<SignedData6_1ResponseMsg, SignedData6_1Msg>(signedDataMsg,
                //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
                paidInfoReqResponse = CreateResponseFromRequest<PaidInfoReqResponse>(request,
                  /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


                // 取得目標銀行 URL（若有）
                //if (request.TransData.userUnsignedData.paidBkCod.Length == 8)
                //{
                //    var payeeBkCod7 = BankCodeConverter.ConvertPayeeBKCod8To7(request.TransData.userUnsignedData.payeeBkCod);
                //    request.TransData.userUnsignedData.payeeBkCod = payeeBkCod7;
                //}


                request.destID = request.TransData.userUnsignedData.paidBkCod;

                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);

                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7320";

                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/paidInfoReq";

                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //var outgoingResult = await _helper.OutGoingSendPayloadXXSave1Async < UnsignedDataPayload0, SignedDataResponseMsg0>

                    //Request<UnsignedDataPayload7_1> request = new();
                    //request.destID = "9990000";
                    //request.sourceID = sourceID;
                    //request.userUnsignedData = unsignedDataPayload7_1;

                    // TPayload must be the raw unsigned-data type, not PrsnClrgReqRequest<...> itself - see
                    // the matching fix/comment on NIBankECheck's OutGoingController.SendEnquery1 for why this
                    // wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload" expect a
                    // doubly-wrapped Request<PrsnClrgReqRequest<UserUnsignedData>> that `request` could
                    // never satisfy (CS1503).
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var outgoingResult = await _helper.SendPayloadAPI05Save1Async<ECheck.Models.API11.UserUnsignedData, Identity_DbContext, PaidInfoReqResponse>
                           (
                           fullUrlOrRelativePath,
                           _context,
                           request,
                           userSignedSignature: null,
                           endrserSignature: null,
                           maxAttempts: 1,
                           ct: /*CancellationToken.None*/cts.Token);

                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is PaidInfoReqResponse createdData0)
                    {
                        paidInfoReqResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is PaidInfoReqResponse okData)
                    {
                        paidInfoReqResponse = okData;
                    }
                    else if (outgoingResult.Value is PaidInfoReqResponse directData)
                    {
                        paidInfoReqResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is DepAccountResponse error)
                    {
                        // 失敗：400
                        //var error = bad.Value;
                        //if (error.rCode == "A304") goto overtimeSuccess; // 允許背書轉讓存入託收，若銀行回覆 A304
                        paidInfoReqResponse.rCode = error.rCode;
                        paidInfoReqResponse.rCodeDesc = error.rCodeDesc;
                        return BadRequest(paidInfoReqResponse);
                    }
                    // ✅ SendPayloadXXSave1Async's own "no response from remote / exhausted retries" fallback
                    // is Activator.CreateInstance<PrsnClrgReqResponse>() with only rCode/rCodeDesc set (e.g.
                    // "A304"/the timeout message) returned as BadRequestObjectResult - the branch above only
                    // matched DepAccountResponse, so this shape fell through to the generic "0368" branch
                    // below and silently discarded that more specific error message. Preserve it instead.
                    else if (outgoingResult.Result is BadRequestObjectResult badPrsnClrg && badPrsnClrg.Value is PrsnClrgReqResponse prsnClrgError)
                    {
                        paidInfoReqResponse.rCode = prsnClrgError.rCode;
                        paidInfoReqResponse.rCodeDesc = prsnClrgError.rCodeDesc;
                        return BadRequest(paidInfoReqResponse);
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
                        paidInfoReqResponse.rCode = "0368";
                        paidInfoReqResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位";
                        return BadRequest(paidInfoReqResponse);
                    }
                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };

                    var strDebug = JsonConvert.SerializeObject(paidInfoReqResponse, Formatting.None, settings);

                    return Ok(paidInfoReqResponse);

                }
                else
                {
                    paidInfoReqResponse.rCode = "0368";
                    paidInfoReqResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位: ";
                    return BadRequest(paidInfoReqResponse);
                }
            }
            catch (Exception ex)
            {
                return BadRequest(CreateResponseFromRequest<PaidInfoReqResponse>(request,
                "0368", "不明錯誤發生，請洽詢相關單位"));
            }
        }




        private async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank01__(PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request) // 退回
        {
            PaidInfoReqResponse paidInfoReqResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            paidInfoReqResponse = CreateResponseFromRequest<PaidInfoReqResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "交易成功");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                // 透過 AutoMapper 取得需要的型別（若 profile 有設定），或直接存取 payloadObj.checkInfo
                var checkinfo = payloadObj; // _mapper.Map<CheckInfo2_1>(payloadObj.checkInfo);

                // pass to InGoing controller
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();
                try
                {
                    PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request2 = new PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>
                    {
                        sourceID = "9990000",
                        destID = request.TransData.userUnsignedData.paidBkCod,//request.destID,
                        //txNo = request.txNo,
                        //txType = /*request.txType*/"01",
                        //flagType = request.flagType,
                    };
                    request2.TransData.userUnsignedData = request.TransData.userUnsignedData;

                    Map.SignedDataMultiSignatureDto<PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>> signedDataMultiSignatureDto = new();
                    signedDataMultiSignatureDto.payload = request2;

                  
                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.TransData.userUnsignedData.paidBkCod);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                        fullUrlOrRelativePath = "https://localhost:7321";

                    fullUrlOrRelativePath += "/ECHECK_API/V1/msg/paidInfoReq";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        // TPayload must be the raw unsigned-data type, not PaidInfoReqRequest<...> itself -
                        // see the matching fix/comment on NIBankECheck's OutGoingController.SendEnquery1 for
                        // why this wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload"
                        // expect a doubly-wrapped Request<PaidInfoReqRequest<UserUnsignedData>> that `request`
                        // could never satisfy (CS1503).
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API11.UserUnsignedData, Identity_DbContext, PaidInfoReqResponse>
                            (fullUrlOrRelativePath,
                            _context,
                            request2,
                            userSignedSignature: null,
                            endrserSignature: null,
                            maxAttempts:1,
                            ct: /*CancellationToken.None*/cts.Token);
                        paidInfoReqResponse = ProcessActionResult<PaidInfoReqResponse>(outgoingResult, paidInfoReqResponse);
                        //paidInfoReqResponse = outgoingResult.Value;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            paidInfoReqResponse.rCode = "0136";
                            paidInfoReqResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0136");
                            return BadRequest(paidInfoReqResponse);
                        }

                    }
                    else
                    {
                        paidInfoReqResponse.rCode = "0124";
                        paidInfoReqResponse.rCodeDesc = "System Error: Destination bank URL not found.";
                        return BadRequest(paidInfoReqResponse);
                    }

                }
                catch (Exception ex)
                {
                    //PaidInfoReqResponse errorResponse = new PaidInfoReqResponse { rCode = ex.Message };         
                    //{
                    //    rCode = "0125",
                    //    rCodeDesc = "System Error: Destination bank URL not found."
                    //};

                    paidInfoReqResponse.rCode = "0125";
                    paidInfoReqResponse.rCodeDesc = "System Error: Destination bank URL not found.";
                    return BadRequest(paidInfoReqResponse);
                    //return BadRequest(errorResponse);
                }

                return Ok(paidInfoReqResponse);
            }
            catch (Exception ex)
            {
                paidInfoReqResponse.rCode = "0131";
                paidInfoReqResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(paidInfoReqResponse);
            }
        }


        #endregion 11.0 API 「確認回覆」API 訊息規格  bank---> center


        #region API 12.1 電子支票平台 =>  銀行
        #region send notice to bank  電子支票平台 =>  銀行
        /// <summary>
        /// (來自網頁) 12.1 API 提示通知 API 由「電子支票平台」發送到「提示銀行」
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="destId"></param>
        /// <param name="txType"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(NoticeResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        public async Task<ActionResult<NoticeResponse>> CenterClose(
            ECheck.Models.API12.UserUnsignedData userUnsignedData,
            string destId, string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                NoticeResponse,
                NoticeRequest<ECheck.Models.API12.UserUnsignedData>,
                ECheck.Models.API12.UserUnsignedData>(
                userUnsignedData,
                destId,
                txType,  // 01:通知
                CenterClose1, ct);
        }


        //private async Task<ActionResult<NoticeResponse>> BankClose1(ECheck.Models.API12.UserUnsignedData userUnsignedData, string bankCode)
        private async Task<ActionResult<NoticeResponse>> CenterClose1(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct = default)
        {
            NoticeResponse noticeResponse = new();
            noticeResponse = CreateResponseFromRequest<NoticeResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ TransactionStatusCodes.GetDescription("0000"));
            try
            {

                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                if (bank == default)
                {
                    noticeResponse.rCode = "0362";
                    noticeResponse.rCodeDesc = "提示行代號不存在 ";
                    return BadRequest(noticeResponse);
                }

                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;
                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/notice";
                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //if (sig == null) sig = await _signedDataServiceWithDb.GetSignatureAsync(userSignedPayload, (await GetBankCredential()).Value, (await GetBankProtectedHeader()).Value);
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API12.UserUnsignedData, Identity_DbContext,
                        NoticeResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts:1,
                        ct: /*CancellationToken.None*/cts.Token);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    //if (outgoingResult.Result is BadRequestObjectResult badReq)
                    //{
                    //    SignedDataResponseMsg7_1 errorResponse = new SignedDataResponseMsg7_1
                    //    {
                    //        rCode = "0176",
                    //        rCodeDesc = TransactionStatusCodes.GetDescription("0176") //"交易傳送資料有誤"
                    //    };
                    //    return BadRequest(errorResponse);
                    //}
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is NoticeResponse createdData0)
                    {
                        noticeResponse = createdData0;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is NoticeResponse okData)
                    {
                        noticeResponse = okData;
                    }
                    else if (outgoingResult.Value is NoticeResponse directData)
                    {
                        noticeResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is NoticeResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        noticeResponse.rCode = badData.rCode;
                        noticeResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(noticeResponse);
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

                        noticeResponse.rCode = "A306";
                        noticeResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(noticeResponse);
                    }
                    return outgoingResult;
                }
                else
                {
                    noticeResponse.rCode = "A206";
                    noticeResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(noticeResponse);
                }

            }
            catch (Exception ex)
            {
                noticeResponse.rCode = "A206";
                noticeResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(noticeResponse);
            }
        }

        #endregion send notice to bank
        #endregion API 12.1

        #region API 12.3   銀行  => 電子支票平台
        /// <summary>
        /// API 11.3 (來自銀行) 銀行開關機通知
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/notice")]
        public async Task<ActionResult</*NoticeResponse*/SignedDataMultiSignatureDto>> ReceiveBankClose(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                NoticeResponse,
                NoticeRequest<ECheck.Models.API12.UserUnsignedData>,
                ECheck.Models.API12.UserUnsignedData>(
                signedDataMultiSignatureDto,
               ReceiveQryTxResult01, ct);

            return await ProcessActionResultJWT<NoticeResponse>(outgoingResult);
        }


        //public async Task<ActionResult<SignedData11_3ResponseMsg>> CenterClose(SignedDataMultiSignatureDto<Request<UnsignedDataPayload11_3>> signedDataMultiSignatureDto)
        private async Task<ActionResult<NoticeResponse>> ReceiveQryTxResult01(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            //SignedData4_1ResponseMsg signedData4_1ResponseMsg = new();

            //signedData4_1ResponseMsg = CreateResponse<SignedData4_1ResponseMsg, SignedData4_1Msg>(signedDataMsg,
            //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


            NoticeResponse noticeResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            noticeResponse = CreateResponseFromRequest<NoticeResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ TransactionStatusCodes.GetDescription("0000"));
            //signedData2_1ResponseMsg.txNo = signedDataMsg.txNo;
            try
            {
                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                // extract the check info
                var checkinfo = payloadObj/*.checkInfo10_1*/;

                // Do your processing with checkinfo here
                if (checkinfo.type == "01")  //01:通知
                {
                    var result = await _dictionaryService.HSET("Bank:" + request.TransData.userUnsignedData.unitCod, "IsClose", request.TransData.userUnsignedData.type);

                    if (result?.errorCode != "0")
                    {
                        if (checkinfo.type == "01") // 01:開機
                        {
                            noticeResponse.rCode = "4003";
                            noticeResponse.rCodeDesc = "開機失敗";
                        }
                        if (checkinfo.type == "02") // 02:關機
                        {
                            noticeResponse.rCode = "4004";
                            noticeResponse.rCodeDesc = "關機失敗";
                        }
                    }
                    else
                    {
                        if (checkinfo.type == "01") // 01:開機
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

                }
                if (checkinfo.type == "02")  //02:查詢
                {
                    var result = await _dictionaryService.HGET("Bank:" + request.TransData.userUnsignedData.unitCod, "IsClose");
                    if(result == "01")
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
                return Ok(noticeResponse);
            }
            catch (Exception ex)
            {
                noticeResponse.rCode = "0131";
                noticeResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(noticeResponse);


                //SignedData11_1ResponseMsg errorResponse = new SignedData11_1ResponseMsg
                //{
                //    rCode = "0363",
                //    rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message//"不明錯誤發生，請洽詢相關單位。"
                //};
                //return BadRequest(errorResponse);
            }

        }
        #endregion API 12.3


        #region 14.0x API 提回退票電子資料檔 訊息規格 銀行 => 電子支票平台 
        [HttpPost("/ECHECK_API/V1/msg/retrieveReturned")]
        public async Task<ActionResult<SignedDataMultiSignatureDto>> RetrieveReturned(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
                    RetrieveReturnedResponse,
                    RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData>,
                    ECheck.Models.API14x.UserUnsignedData>(
                    signedDataMultiSignatureDto,
                   RetrieveReturned01, ct);

            return await ProcessActionResultJWT<RetrieveReturnedResponse>(outgoingResult);
        }

        private async Task<ActionResult<RetrieveReturnedResponse>> RetrieveReturned01(RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData> request, CancellationToken ct = default) // 退回
        {
            RetrieveReturnedResponse retrieveReturnedResponse = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            retrieveReturnedResponse = CreateResponseFromRequest<RetrieveReturnedResponse>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            //retrieveReturnedResponse.txNo = request?.txNo;


            try
            {

                var payloadObj = request?.TransData?.userUnsignedData ?? throw new ArgumentException("Missing payload");
                ECheck.Models.API14x.UserUnsignedData userUnsignedDataAPI14 = payloadObj;

                //var isBankCodeMatch = request.sourceID.Substring(0, 3) == userUnsignedDataAPI14.paidBkCod.Substring(0, 3);
                //if (!isBankCodeMatch)
                //{
                //    retrieveReturnedResponse.rCode = "0142";
                //    retrieveReturnedResponse.rCodeDesc = "BankCode Mismatch.";
                //    return Ok(retrieveReturnedResponse);
                //}

                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++=

                var logger = _logger/*LogManager.GetCurrentClassLogger()*/;
                var (success, fileContent, errorCode, errorMessage) =
                await IssueControllerFtpHelpers.ReadStringFromSftpAsync(
                _config["CenterSFTPServer"],
                22, //int port,
                _config["CenterSFTPUsername"], //string username,
                _config["CenterSFTPPassword"], //string password,
                payloadObj.paidInfoFTP, //string remotePath,
                logger, //Logger logger,
                Encoding.UTF8//Encoding ? encoding = null,
                /*CancellationToken ct = default*/);
                var cleanedFileContent = (fileContent ?? string.Empty).Replace("\r", "").Replace("\n", "").TrimEnd('\x1A');
                //string fileContent = readResult.Content ?? string.Empty;
                var headerWidth =   GetRecordWidth<RetrieveReturnedCheckControlHeaderRecord>();
                int presentWidth = GetRecordWidth<RetrieveReturnedCheckDetailRecord>();
                int lastWidth = GetRecordWidth<RetrieveReturnedCheckControlTrailerRecord>();
                if (cleanedFileContent.Length < (lastWidth+headerWidth))
                {
                    throw new FormatException($"內容長度 {cleanedFileContent.Length} 小於合計列寬度 {lastWidth}。");
                }

                int presentPortionLength = cleanedFileContent.Length - (lastWidth + headerWidth);
                if (presentPortionLength % presentWidth != 0)
                {
                    throw new FormatException(
                        $"內容長度（扣除合計列 {lastWidth} 字元後）為 {presentPortionLength}，不是單筆提出交換票據資料結果檔記錄寬度 {presentWidth} 的整數倍，可能是內容截斷或格式不符。");
                }

                var presentPortion = cleanedFileContent.Substring(headerWidth, presentPortionLength);
                // 若為固定寬度多筆紀錄，可用 FixedWidthSerializer.DeserializeList<T> 解析
                var records = FixedWidthSerializer.DeserializeList<RetrieveReturnedCheckDetailRecord>(presentPortion, allowIncompleteLast: false);
                foreach (var rec in records)
                {
                    var result = await ProcessOneRetrieveReturnedRecord14_1(rec);
                }
                // 合計列已經在上面被切掉、沒有混進 records 裡，所以這裡不再需要「跳過最後一筆」的
                // 寫法（原本那個 if (rec != records.Last()) 其實也沒有真的把合計列排除在長度檢查之外，
                // 只是湊巧跳過了 DeserializeList 解析結果裡的最後一個「record」，而且那個「record」
                // 本來就不應該存在 - 這裡索性解析出合計列 PresentFTPLastRecord，供之後要用時參考，
                // 目前尚未對 totalN/totalAmt 做任何核對，仍是「to do」。
                var lastSeg = cleanedFileContent.Substring(presentPortionLength, lastWidth);
                var lastRecord = FixedWidthSerializer.Deserialize<PresentFTPLastRecord>(lastSeg);
                // to do : 核對 lastRecord.totalN/totalAmt 跟實際解析出的筆數/金額是否一致
                return Ok(retrieveReturnedResponse);

            }
            catch (Exception ex)
            {
                retrieveReturnedResponse.rCode = "0131";
                retrieveReturnedResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(retrieveReturnedResponse);
            }
            return retrieveReturnedResponse;
        }

        private async Task<bool> ProcessOneRetrieveReturnedRecord14_1(RetrieveReturnedCheckDetailRecord RetrieveReturnedRecord, CancellationToken ct = default)
        {
            try
            {

                var payingBkCod7 = RetrieveReturnedRecord.rrRbank.Substring(2,7);
                var payeeBkCod7 = RetrieveReturnedRecord.rrPbank.Substring(2,7);
              
                var checkInfoDBCandidates = await _context.CheckDBExs.Where(c =>
                (c.payingBkCod == payingBkCod7 &&
                    c.checkNo.Substring(2, 7) == RetrieveReturnedRecord.rrCkno
                )
                ).ToListAsync();
                var checkInfoDBExisted = checkInfoDBCandidates.FirstOrDefault(c => c.getPayeeBankCod() == payeeBkCod7);

                if (checkInfoDBExisted != null)
                {
                    // BUG FIX (2026-10-26): txListItem was being built and had issueTxResult set, but was
                    // then discarded - nothing was ever done with it, so this 退票(bounced-check) event
                    // never got logged anywhere. The structurally parallel ProcessOnePresentFTPRecord10_1
                    // (10.1 API, same "process one record from an ingested batch file" shape) completes the
                    // same txListItem it builds by wrapping it in a SignedDataMsgDB row and saving that -
                    // that's what actually makes the transaction show up in 簽發訊息查詢/IssueMsgQueryPanel.
                    // This method was missing that whole second half. Restored it here, following that same
                    // pattern: sourceID is the bank that originated this record (ProcessOnePresentFTPRecord10_1
                    // uses the bank on its own incoming record, presentFTPRecord.payeeBkCod - the parallel
                    // here is payingBkCod7, derived from RetrieveReturnedRecord.rrRbank/退票行代號, since this
                    // is the bank reporting the bounce), destID is the platform's own fixed code "9990000",
                    // msgJsonRequest is the raw incoming record, msgJsonReply is the row actually persisted
                    // (there is no real outbound reply in this ingest-only flow, same as paidFTPRecord in the
                    // 10.1 sibling - "reply" here just means "what this produced", not a wire response).
                    NIECheckCommon.Models.TxListItem txListItem = _mapper.Map<NIECheckCommon.Models.TxListItem>(checkInfoDBExisted);
                    // BUG FIX (2026-10-26): same txListItem.Id identity-column bug as
                    // ProcessOnePresentFTPRecord10_1 (see that method's own comment for the full
                    // explanation) - checkInfoDBExisted.Id was getting copied onto txListItem.Id by
                    // AutoMapper's convention mapping, which SQL Server then rejects as an explicit
                    // identity-column value on INSERT.
                    txListItem.Id = 0;
                    txListItem.issueTxResult = "退票";
                    checkInfoDBExisted.checkStatus = "退票";
                    await _context.SaveChangesAsync();

                    var listExisted = await _context.RetrieveReturnedCheckDetailRecordDBs.Where(
                        e => e.rrRbank.Substring(2, 7) == payingBkCod7
                    && e.rrPbank.Substring(2, 7) == payeeBkCod7
                    && e.rrCkno == RetrieveReturnedRecord.rrCkno).ToListAsync();

                    if (listExisted != null && listExisted.Count > 0)
                    {
                        foreach (var item in listExisted)
                        {
                            _context.RetrieveReturnedCheckDetailRecordDBs.Remove(item);
                        }
                        await _context.SaveChangesAsync();
                    }

                    RetrieveReturnedCheckDetailRecordDB record = _mapper.Map<RetrieveReturnedCheckDetailRecordDB>(RetrieveReturnedRecord);
                    record.Id = 0;

                    //PaidFTPRecordDB paidFTPRecordDB = _mapper.Map<PaidFTPRecordDB>(paidFTPRecord);
                    //paidFTPRecordDB.PaidFTPRecordDate = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
                    //paidFTPRecordDB.Id = 0;
                    await _context.RetrieveReturnedCheckDetailRecordDBs.AddAsync(record);

                    JsonSerializerSettings settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    };
                    SignedDataMsgDB signedDataMsgDB = new SignedDataMsgDB
                    {
                        Id = 0,
                        seqNo = await _seqNoGenerator.GenerateAsync(),
                        txDateTime = DateTimeOffset.Now.ToString("yyyyMMddHHmmss"),
                        sourceID = payingBkCod7,
                        destID = "9990000",
                        msgJsonRequest = JsonConvert.SerializeObject(RetrieveReturnedRecord, Formatting.None, settings),
                        msgJsonReply = JsonConvert.SerializeObject(record, Formatting.None, settings),
                        txListItem = txListItem
                    };
                    await _context.SignedDataMsgDBs.AddAsync(signedDataMsgDB);

                    await _context.SaveChangesAsync();

                    return true;
                }
                else
                {
                   return false;
                }
                //return false;
            }
            catch (Exception ex)
            {
                _logger.Error("ProcessOneRetrieveReturnedRecord14_1: Exception occurred. Message={0}", ex.Message);
                return false;
            }
        }


        #endregion 14.0 API 提回退票電子資料檔 訊息規格 銀行 => 電子支票平台 

    }

}