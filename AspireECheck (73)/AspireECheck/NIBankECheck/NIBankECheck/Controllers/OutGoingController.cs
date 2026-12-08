extern alias twPDF;

using AutoMapper;
using Azure;
using Azure.Core;
using ECheck.Models.API01;
using ECheck.Models.API02;
using ECheck.Models.API03;
using ECheck.Models.API04;
using ECheck.Models.API05;
using ECheck.Models.API06;
using ECheck.Models.API07;
using ECheck.Models.API08;
using ECheck.Models.API10;
using ECheck.Models.API11;
using ECheck.Models.API12;
using ECheck.Models.API13;
using ECheck.Models.API14x;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIBankECheck.Common;
using NIBankECheck.Filters;
using NIBankECheck.MyHub;
using NIECheck;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
//using NIGateV3._1.Common.Spire.pdf;
using NIGateV3._1.Identity;
using NIGateV3._1.OutputModels;
using NLog;
using Org.BouncyCastle.Asn1.Ocsp;
using QRCoder;
using System.ComponentModel.Design;
using System.Formats.Asn1;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Telerik.SvgIcons;
using Telerik.Windows.Documents.Spreadsheet.Expressions.Functions;
using twPDF::twService;
using static Telerik.Blazor.ThemeConstants;

// Removed: unused, and ambiguous with twPDF's vendored Org.BouncyCastle.Math.EC.ECCurve once the twPDF
// ProjectReference was added (CS0433 - same type/namespace exists in both BouncyCastle.Cryptography and
// twPDFV20241029). NIECheck hit and fixed the identical dead import the same way in AdministrationExController.cs.
//using static Org.BouncyCastle.Math.EC.ECCurve;
using Convert = System.Convert;
using Map = NIECheckCommon.Models.ECheckModelsG;
using MapEx = NIECheckCommon.Models.ECheckModelsG.MapEx;
namespace NIBankECheck.Controllers
{
    /// <summary>
    /// OutGoingController - 付款行對外發送
    /// </summary>
    //[Route("/api")]
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    [Authorize]
    public class OutGoingController : NIController
    {
        private readonly ITwPdfService _twPdfService;
        private readonly TwPdfRasterService _twPdfRasterService;
        private readonly Identity_DbContextOut _context;
        private readonly Identity_DbContext _contextIn;
        private readonly ISignedDataHelper _helper;
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper;
        private readonly INIDictionaryService _dictionaryService;
        private readonly TokenRefreshService _tokenRefreshService;
        //private readonly ISpireService _spireService;
        private readonly IHttpContextAccessor _accessor;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAccountService _accountService;
        private readonly IYTBConfig _config/*_ytbConfig*/;
        private readonly ISeqNoGenerator _seqNoGenerator;
        private readonly IFidoRequestReplyService _replyService;
        private readonly NIBankECheck.Services.IUserConnectionRegistry _userConnectionRegistry;
        private readonly HttpClient _bankApiClient;

        private readonly InCheckDBExsController _inCheckDBExsController;
        private readonly OutCheckDBExsController _outCheckDBExsController;

        private CheckDBEx __checkDbExTemp = null;

        public OutGoingController(Identity_DbContextOut context, Identity_DbContext contextIn, ISignedDataHelper helper,
            SignedDataService signedDataService,
            SignedDataServiceWithDb signedDataServiceWithDb,
            IHttpContextAccessor accessor,
            INIDictionaryService dictionaryService,
            TokenRefreshService tokenRefreshService,
            //ISpireService spireService,
            IHttpClientFactory httpClientFactory,
            IAccountService accountService,
            IYTBConfig config,
            ISeqNoGenerator seqNoGenerator,
            IFidoRequestReplyService replyService,
            NIBankECheck.Services.IUserConnectionRegistry userConnectionRegistry,
            TwPdfRasterService twPdfRasterService,
            ITwPdfService twPdfService,
            InCheckDBExsController inCheckDBExsController,
            OutCheckDBExsController outCheckDBExsController,
            IMapper mapper)
        {
            _context = context;
            _contextIn = contextIn;
            _helper = helper;
            _seqNoGenerator = seqNoGenerator;
            _signedDataService = signedDataService;
            _signedDataServiceWithDb = signedDataServiceWithDb;
            _mapper = mapper;
            _dictionaryService = dictionaryService;
            _tokenRefreshService = tokenRefreshService;
            _httpClientFactory = httpClientFactory;
            
            _twPdfRasterService = twPdfRasterService;
            _twPdfService = twPdfService;

            _accountService = accountService;
            _accessor = accessor;
            _replyService = replyService;
            _userConnectionRegistry = userConnectionRegistry;   
            _config = config;
            _bankApiClient = _httpClientFactory.CreateClient("BankApiClient");

            _inCheckDBExsController = inCheckDBExsController;
            _outCheckDBExsController = outCheckDBExsController;
        }

        private CheckInfoTrace checkInfoTrace { get; set; } = null;

        // ex.Message alone is useless for a DbUpdateException - EF Core's own message is always the generic
        // "An error occurred while saving the entity changes. See the inner exception for details.", while
        // the actual cause (FK violation, truncation, null constraint, etc. - the SQL provider's own
        // exception) lives in ex.InnerException. Also useful for any wrapped exception in general (e.g.
        // TransData<T>.ToTxListItem now wraps and rethrows instead of swallowing - see Request.cs). Walk
        // the whole chain so catch blocks can return something actually diagnosable instead of a generic
        // wrapper message. Used by both SendCheck and SendCheck1.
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
                    signedDataMsgDB.msgCode = "OutGoing: " + fullClassName;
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
                    // leaving them at their C# default (null) on this freshly-constructed dbEntry. Since this
                    // row logs the *outbound request* itself, before any response exists, rCode/rCodeDesc/
                    // checkStatus genuinely aren't known yet here - seeded with the same "" placeholder the
                    // migration itself uses, so a later reader can tell "not yet known" apart from an actual
                    // empty response code. bizDate gets today's real business date instead of "" so 對帳/
                    // reconciliation queries keyed on it still work. (SendMessageWrapperAsync_'s trailing-
                    // underscore variant later calls UpdateSignedDataResponseAsync to fill in the real
                    // rCode/rCodeDesc once the response is known; this method - SendMessageWrapperAsync,
                    // used by SendEnquery and friends - has no such follow-up, so these stay as placeholders
                    // for that whole flow either way.) ??= rather than a plain assignment in case dbFactory
                    // ever does start populating one of these from a future matching Request field.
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
                    // SignedDataMsgDBs table. msgJsonRequest in particular serializes the *entire* incoming
                    // message (e.g. for SendCheck: the full TransData including the PKCS#7
                    // userSignedSignature and nested checkBaseInfo/payeeInfo), easily exceeding its column's
                    // max length and hitting SQL Server's "字串或二進位資料會被截斷" truncation error otherwise
                    // (hit via NIECheck's identical copy of this method first - fixed the same way there).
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
                    signedDataMsgDB.payerTxID = response.txId; // JUST FOR TRACEABILITY - omit from JSON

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

        /// <summary>
        /// Passed as SendHttpRequestAsync's refreshTokenAsync delegate (via PostToUrlAndLogAsync) in
        /// SendRemoteAndUpdateLocalResponseAsync below: on a 401 from NIECheck, calls NIECheck's
        /// /api/Login/RefreshToken (via TokenRefreshService, same one AdministrationController.RefreshToken
        /// uses) and returns the freshly-issued AccessToken so the retry can use it. TokenRefreshService
        /// already persists the new Token/RefreshToken back into NIDictionary("NIECheckIP", ...) on success.
        /// Mirrors SignedDataHelper.RefreshNIECheckTokenAsync - duplicated here (and in InGoingController)
        /// rather than shared, same as SendRemoteAndUpdateLocalResponseAsync itself already is.
        /// </summary>
        private async Task<string?> RefreshNIECheckTokenAsync(CancellationToken ct)
        {
            var result = await _tokenRefreshService.RefreshTokenAsync().ConfigureAwait(false);
            return result?.errorCode == "0" ? result.token : null;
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

            //var txCheckStatus = response.GetType().GetProperty("checkStatus");
            //if (response.rCode == "0000" && txCheckStatus != null)
            //{

            //}
            //if (response.rCode == "0000" && __checkDbExTemp != null)
            //{
            //    var check = (await _inCheckDBExsController.GetCheckDBEx(__checkDbExTemp.Id)).Value;

            //    if (check.checkStatus.StartsWith("本所代為操作"))
            //    {
            //        var resPut = await _inCheckDBExsController.PutCheckDBEx(__checkDbExTemp.Id, __checkDbExTemp);
            //        __checkDbExTemp = null;
            //    }
            //}
            if (response.rCode == "0000" && __checkDbExTemp != null)
            {
                var check = (await _inCheckDBExsController.GetCheckDBEx(__checkDbExTemp.Id)).Value;

                if (check.checkStatus.StartsWith("本所代為操作"))
                {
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
                            var resPut = await _outCheckDBExsController.PutCheckDBEx(__checkDbExTemp.Id, __checkDbExTemp);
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

            var txProp = typeof(TRequest).GetProperty("txType");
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

            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(response.seqNo, response);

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


        ///// <summary>
        ///// API 12.1 停用舊版的查詢承接作業 (V1)
        ///// </summary>
        ///// <param name="signedData"></param>
        ///// <returns></returns>
        //[HttpPost]
        //public async Task<ActionResult<string>> GetBase64ForTransData(Map.SignedDataMultiSignatureDto signedData)
        //{
        //    // 依規格 肆-三-1.2「TransData」格式：userSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼，
        //    // 而非 JWS-style 的 {payload, signatures[]} JSON envelope。signatures[].signature 在
        //    // GenerateSignature/GenerateSignaturePost 產生時已經是原始 PKCS#7 Base64，直接回傳即可。
        //    var sig = signedData?.signatures?.LastOrDefault();
        //    if (sig == null || string.IsNullOrWhiteSpace(sig.signature))
        //        return BadRequest("尚未包含任何簽章 (signatures 為空)。");
        //    return sig.signature;
        //}

        ///// <summary>
        ///// Helper: SendCheck(4)(5)。  結合 SendCheck (4) and SendCheck (5)  建立要在 TransData.userSignedSignature 中使用的簽名字串
        ///// </summary>
        ///// <param name="addSignature"></param>
        ///// <returns></returns>
        //[HttpPost]
        //public async Task<ActionResult<string>> GetBase64ForTransDataEx(Map.AddSignature addSignature)
        //{
        //    // 依規格：userSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼；
        //    // addSignature.signature.signature 已經是原始 PKCS#7 Base64，直接回傳即可，
        //    // 不再包成 {payload, signatures[]} 的 JSON envelope。
        //    if (addSignature?.signature == null || string.IsNullOrWhiteSpace(addSignature.signature.signature))
        //        return BadRequest("缺少簽章內容 (signature)。");
        //    return addSignature.signature.signature;
        //}
       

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
        #endregion templates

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
        private async Task<NIGateV3._1.OutputModels.Result_Model> callPluginEx<T_class>(int port, string urlString, T_class request)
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
                    result = await Plugin_SignalR<T_class>(urlString, request);
                    break;

                default:
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        var options = new JsonSerializerOptions
                        {
                            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                        };

                        result = await Plugin_HTTPEx<T_class>(port,
                            urlString,
                            request,
                            options,
                            cts.Token);

                        break;
                    }
            }
            _trace.Add("FireEvent", $"ErrorCode: {result.errorCode} Message: {result.message}");
            return result;
        }
        #endregion call plug in 


        #endregion call plugin

        #region bankcredential
        /// <summary>
        /// 儲存銀行指定的銀行憑證資訊。
        /// </summary>
        /// <param name="bankCredential">The bank credential details to be stored. Cannot be null.</param>
        /// <returns>An ActionResult containing a Result_Model that indicates the outcome of the operation.</returns>
        [HttpPost]
        public async Task<ActionResult<Result_Model>> SetBankCredential(BankCredential bankCredential)
        {
            string str = JsonConvert.SerializeObject(bankCredential);
            // "_PayingBank" (not "_PayeeBank" - that's InGoingController's own slot, see its own copy of
            // this method): OutGoing handles checks where this bank is the payer (付款行), so its credential
            // slot must be distinct from InGoing's payee-side one. Both controllers previously wrote the
            // same "_PayingBank" field, silently clobbering each other's credential - this restores
            // OutGoingController's own copy of this whole "call plugin"/"bankcredential" subsystem, which
            // was found missing entirely (2026-10-27) while tracking down a large cascade of "name does
            // not exist" build errors - SendCheck/ConfirmAlterV1/PaidCheck (and others) already called
            // into callPlugin/ProcessActionResultJWT assuming this existed, but it had been lost at some
            // point (not in this session's own edits - confirmed absent before today's other changes
            // too). Restored verbatim from InGoingController.cs's own copy, with only the "_PayeeBank"
            // -> "_PayingBank" key swap this comment itself documents as the intended difference.
            var res = await _dictionaryService.HSET(/*_context,*/ "BankCredential", "_PayingBank", str);
            return Ok(res);
        }

        /// <summary>
        /// 取得目前用於支付處理的銀行憑證。
        /// </summary>
        /// <returns>An <see cref="ActionResult{BankCredential}"/> containing the bank credential if found; otherwise, a result
        /// indicating that the credential is not available.</returns>
        [HttpGet]
        public async Task<ActionResult<BankCredential>> GetBankCredential()
        {
            var res = await _dictionaryService.HGET(/*_context,*/ "BankCredential", "_PayingBank");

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
        public async Task<ActionResult<Result_Model>> SetBankProtectedHeader(NIECheckCommon.Models.ProtectedHeader protectedHeader)
        {
            string str = JsonConvert.SerializeObject(protectedHeader);
            var res = await _dictionaryService.HSET(/*_context,*/ "ProtectedHeader", "_PayingBank", str);
            return Ok(res);
        }

        /// <summary>
        /// 取得銀行的受保護標頭資訊。
        /// </summary>
        /// <returns>An <see cref="ActionResult{ProtectedHeader}"/> containing the protected header for the paying bank. Returns
        /// a 200 OK response with the header if found; otherwise, returns a 404 Not Found response.</returns>
        [HttpGet]
        public async Task<ActionResult<NIECheckCommon.Models.ProtectedHeader>> GetBankProtectedHeader()
        {
            var res = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");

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
        public async Task<ActionResult<Result_Model>> SetAutoPresent(string PayeeBKCod, string PayeeAccount, bool autoPresent=true)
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
        public async Task<ActionResult<Result_Model>> GetAutoPresent(string PayeeBKCod, string PayeeAccount)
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


        // BUG FIX (2026-10-27): the #region here was missing - #endregion API 1.0  簽發申請
        // 銀行=> 電子支票平台 (further down, before AddSignatureFromStore) had no matching #region,
        // which is a real C# compile error (unexpected/unmatched preprocessor directive), not just an
        // IDE-folding cosmetic issue - csc rejects a #endregion with no open #region. Found while
        // investigating a large cascade of unrelated "name does not exist" errors reported after a
        // rebuild; confirmed pre-existing (present before this session's own edits to this file) by
        // reconstructing the file without today's additions and finding the same mismatch. This exact
        // spot (right after the SendCheck helpers region, right before the SendCheck method itself,
        // which the orphaned #endregion's own label "API 1.0 簽發申請" matches) is where the missing
        // #region belongs.
        #region API 1.0  簽發申請 銀行=> 電子支票平台

        #region helpers   for SendCheck   
        /// <summary>
        /// Helper: SendCheck (1)。 將 UserSignedPayload 序列化為 JSON 並轉換為 base64 字串
        /// </summary>
        /// <param name="userSignedPayload">UserSignedPayload</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<string>> GetBase64ToSign(ECheck.Models.API01.UserSignedSignaturePayload userSignedPayload)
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

                string jsonString = JsonConvert.SerializeObject(userSignedPayload, jsonSettings);

                // 轉換為 Base64URL（規格 肆-四「JWS 訊息簽章」要求 payload 採用 BASE64URL 編碼）
                byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonString);
                return NIECheckCommon.Common.Base64UrlHelper.Encode(jsonBytes);
            }
            catch (Exception ex)
            {
                throw new Newtonsoft.Json.JsonException($"序列化為 Base64 失敗 / Failed to serialize to Base64: {ex.Message}", ex);
                //return null;
            }

            //return userSignedPayload.ToBase64();
        }

        /// <summary>
        /// Helper:  SendCheck(2)。 建立初始的 SignedDataMultiSignature_UserSignedPayload，不含簽名。 
        /// </summary>
        /// <param name="userSignedPayload"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<Map.SignedDataMultiSignatureDto>> GetInitSignedData(ECheck.Models.API01.UserSignedSignaturePayload userSignedPayload)
        {
            Map.SignedDataMultiSignature<ECheck.Models.API01.UserSignedSignaturePayload> signedData = new Map.SignedDataMultiSignature<ECheck.Models.API01.UserSignedSignaturePayload>();
            signedData.AddPayload(userSignedPayload);
            if (signedData.signatures.Count == 0)
            {
                signedData.signatures = null;
            }
            var tt = signedData.ToDto();
            return signedData.ToDto();
        }

        /// <summary>
        /// Helper: SendCheck (3)。 產生要新增至由 GetInitSignedData 建立的 SignedDataMultiSignature_UserSignedPayload 中的簽名
        /// </summary>
        /// <param name="pkcs7Base64">the pkcs7 signed base64 sting; Uri.EscapeDataString()must be applied. </param>
        /// <param name="strkid"></param>
        /// <param name="alg"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<Map.SignatureDto>> GenerateSignature(string pkcs7Base64, string strkid = "EC-9910000-01", string alg = "PS512")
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
        public async Task<ActionResult<Map.SignatureDto>> GenerateSignaturePost([FromBody] string pkcs7Base64, string strkid = "EC-9910000-01", string alg = "PS512")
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
        public async Task<ActionResult<Map.SignedDataMultiSignatureDto>> AddSignatureTo([FromBody] Map.AddSignature addSignature)
        {
            var v = addSignature.signedDataMultiSignature;
            var signedData = v.ToGeneric<UserSignedPayload>();
            signedData.signatures.Add(addSignature.signature.ToSignature());
            return signedData.ToDto();

        }



        /// <summary>
        /// Helper: SendCheck(5)。  建立要在 TransData.userSignedSignature 中使用的簽名字串
        /// </summary>
        /// <param name="signedData"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<string>> GetBase64ForTransData(Map.SignedDataMultiSignatureDto signedData)
        {
            // 依規格 肆-三-1.2「TransData」格式：userSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼，
            // 而非 JWS-style 的 {payload, signatures[]} JSON envelope。signatures[].signature 在
            // GenerateSignature/GenerateSignaturePost 產生時已經是原始 PKCS#7 Base64，直接回傳即可。
            var sig = signedData?.signatures?.LastOrDefault();
            if (sig == null || string.IsNullOrWhiteSpace(sig.signature))
                return BadRequest("尚未包含任何簽章 (signatures 為空)。");
            return sig.signature;
        }

        ///// <summary>
        ///// Helper: SendCheck(4)(5)。  結合 SendCheck (4) and SendCheck (5)  建立要在 TransData.userSignedSignature 中使用的簽名字串
        ///// </summary>
        ///// <param name="addSignature"></param>
        ///// <returns></returns>
        //[HttpPost]
        //public async Task<ActionResult<string>> GetBase64ForTransDataEx(Map.AddSignature addSignature)
        //{
        //    依規格：userSignedSignature 為單一 PKCS#7 簽章封包的 Base64 編碼；
        //     addSignature.signature.signature 已經是原始 PKCS#7 Base64，直接回傳即可，
        //     不再包成 { payload, signatures[]}
        //    的 JSON envelope。
        //    if (addSignature?.signature == null || string.IsNullOrWhiteSpace(addSignature.signature.signature))
        //        return BadRequest("缺少簽章內容 (signature)。");
        //    return addSignature.signature.signature;
        //}
        #endregion helpers   for SendCheck  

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
        public async Task<ActionResult<ECheckTransferResponse>> SendCheck(Map.TransData<ECheck.Models.API01.UserUnsignedData> transData, bool flagType = false, CancellationToken ct = default)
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
            //string sourceID = null;
            //if (string.IsNullOrEmpty(username))
            //{
            //    username = (await _accountService.GetUserName()) ?? "9999999";
            //}
            //if (username == "9999999") sourceID = "9999999";
            //else
            //{
            //    var account = await _contextIn.CheckAccountInfoDBs.FirstOrDefaultAsync(c => c.drwrAcctNo == username);
            //    sourceID = account.payeeBkCod;
            //    sourceID = sourceID.Substring(0, 7);
            //}
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request = new();
            request.destID = "9990000";
            request.sourceID = _config["SourceID"]/*"9999999"*/;
            request.txType = "01";
            request.seqNo = await _seqNoGenerator.GenerateAsync();
            request.TransData.userUnsignedData = transData.userUnsignedData;
            request.TransData.userSignedSignature = transData.userSignedSignature;
            request.flagType = flagType;
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++


            Func<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, CancellationToken, Task<ActionResult<ECheckTransferResponse>>> 
                processFunc = async (SignedDataPayload, token) =>
            {
                return await SendCheck1(request, token);
            };
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

            transData.endorserSignedSignature = null;
            // save check info to local db
            Map.MapEx.CheckDBEx checkInfoDB = null;
            try
            {
                // Was: checkInfoDB = _mapper.Map<Map.MapEx.CheckDBEx>(transData.userUnsignedData);  wholesale-
                // mapping API01.UserUnsignedData straight onto MapEx.CheckDBEx relies on CreateMap<API01.
                // UserUnsignedData, MapEx.CheckDBEx> (AutoMapperProfile.cs) to also populate the *nested*
                // checkInfoDB.userUnsignedData member - but that map has no ForMember for it (there's no
                // property on UserUnsignedData named "userUnsignedData" for convention-based matching to
                // find), so it was silently left null on every save. Everything living under it - bonds/
                // proofs/bankCheck (the non-scalar fields) and comment/client_ip/memoList too - never made it
                // to the DB. IssueController.UsrSigndCheck (NIECheck's sibling of this exact SendCheck flow)
                // already uses the correct two-step pattern: `new()` the aggregate, then a dedicated
                // `_mapper.Map<MapEx.UserUnsignedData>(...)` straight into the nested member. Matching that
                // here instead of the wholesale Map<CheckDBEx>(...) call.
                checkInfoDB = new Map.MapEx.CheckDBEx();
                checkInfoDB.userUnsignedData = _mapper.Map<Map.MapEx.UserUnsignedData>(transData.userUnsignedData);
                checkInfoDB.userUnsignedData.proofs = _mapper.Map<List<MapEx.Proof>>(transData.userUnsignedData.proofs);

                //var phBytes = System.Convert.FromBase64String(transData.userSignedSignature);
                //var phJson = Encoding.UTF8.GetString(phBytes);
                //Map.SignedDataMultiSignatureDto dto = JsonConvert.DeserializeObject<Map.SignedDataMultiSignatureDto>(phJson);
                //var dtoSDM = dto.ToGeneric<UserSignedPayload1_1>();
                //UserSignedPayload1_1 userSignedPayload1_1 = dtoSDM.payload;

                ECheck.Models.API02.UserSignedInfo userSignedInfo = transData.ToUserSignedInfo(_mapper);

                checkInfoDB.userSignedInfo = _mapper.Map<MapEx.UserSignedInfo>(userSignedInfo); 
                


                // memoList/comment/client_ip are all optional at the API level (no [Required], and per
                // their doc comments memoList/client_ip are explicitly "non-required") but the EF migration
                // generated all three as NOT NULL nvarchar columns with no default - a caller that omits
                // them (the common case) leaves them null after the map above, and SaveChangesAsync throws
                // "無法插入 NULL 值到資料行 'memoList'/'comment'/'client_ip'". Defaulting to a single space
                // matches the existing convention for this exact situation (see CheckInfoDB.comment's
                // `= " "` default in XChangeDBModels.cs).
                if (checkInfoDB.userUnsignedData != null)
                {
                    checkInfoDB.userUnsignedData.memoList ??= " ";
                    checkInfoDB.userUnsignedData.comment ??= " ";
                    checkInfoDB.userUnsignedData.client_ip ??= " ";

                    // Now that userUnsignedData is actually populated (the null-mapping bug fixed just
                    // above), the same stray-object landmine already fixed in IssueController.UsrSigndCheck/
                    // EndorseSignedCheck/DepositSignedCheck applies here too and would otherwise surface for
                    // the first time: the wholesale Map<MapEx.UserUnsignedData>(...) above can leave a stray
                    // non-null bankCheck/bonds child object even when the client's request didn't include
                    // one, and EF Core then fails inserting that child row's own [Required] NOT NULL columns.
                    if (transData.userUnsignedData.bankCheck == null)
                    {
                        checkInfoDB.userUnsignedData.bankCheck = null;
                    }
                    if (transData.userUnsignedData.bonds == null)
                    {
                        checkInfoDB.userUnsignedData.bonds = null;
                    }
                }
                // CheckDBExEx flattens checkBaseInfo (checkNo/checkD/currCod/amt/checkType/payingBkCod/
                // drwrAcctNo) into top-level, [Required] scalar columns on CheckDBEx - separate from the
                // nested checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo just populated above.
                // transData.userUnsignedData (mapped into checkInfoDB up top) never carries checkBaseInfo -
                // only the *signed* payload does - so without this those columns are left at their default
                // (checkD/checkNo/etc. null), and SaveChangesAsync fails with "無法插入 NULL 值到資料行 'checkD'".
                // ToCheckBaseInfoForUserSigned() re-extracts checkBaseInfo from userSignedSignature (same
                // PKCS#7 payload ToUserSignedInfo already unpacked above) as a MapEx.CheckBaseInfoForUserSigned,
                // and Map(source, destination) - not Map<T>(source), which would allocate a new object -
                // merges its fields onto the existing checkInfoDB instance in place.
                var checkBaseInfoForUserSigned = transData.ToCheckBaseInfoForUserSigned(_mapper);
                _mapper.Map(checkBaseInfoForUserSigned, checkInfoDB);

                //checkInfoDB.IssueDate = DateTimeOffset.Now;
                //checkInfoDB.txType1_1 = "01";
                //checkInfoDB.txType3_1 = "00";
                checkInfoDB.checkStatus = "簽發中";

                checkInfoDB.userSignedInfo.userSignedSignature = transData.userSignedSignature;

                // Last-resort defense (same doctrine as EntityStringLengthClamp's other call sites in
                // this file): checkInfoDB is built from several _mapper.Map calls off the caller-supplied
                // request body (userSignedInfo/userUnsignedData/checkBaseInfoForUserSigned), and unlike a
                // normal [ApiController] action parameter this object is assembled and saved manually, so
                // none of its [StringLength] attributes get enforced by model-binding validation before
                // reaching here. An overlong value on any fixed-width column throws SqlException
                // '字串或二進位資料會被截斷' with no column name attached - clamp first so this insert
                // can't be the source of that ambiguous error.
                EntityStringLengthClamp.ClampStringLengths(checkInfoDB);
                _context.CheckDBExs.Add(checkInfoDB);
                await _context.SaveChangesAsync();
                Add("payingBkCod", checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo.payingBkCod);
                Add("drwrAcctNo", checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo.drwrAcctNo);
                Add("checkNo", checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo.checkNo);
                Add("checkD", checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo.checkD);
                Add("amt", $"{checkInfoDB.userSignedInfo.signedPayload.checkBaseInfo.amt}");
                Add("payeeBkCod", $"{checkInfoDB.userSignedInfo.signedPayload.payeeInfo.payeeBkCod}");
                Add("payeeAcctInfo", $"{checkInfoDB.userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo}");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendCheck failed");
                SignedDataResponseMsg response0 = new SignedDataResponseMsg();
                response0.rCode = "0132";
                response0.rCodeDesc = "Fail in writing to local db. System Error: " + FullExceptionMessage(ex);
                return BadRequest(response0);

            }
            var (success, response) = await HandleMessageAsync<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse, SignedDataMsgDB>(
           request,
            processFunc,
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, ECheckTransferResponse>(msg),
            msg => JsonCloner.DeepClone<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs,
            ct);
            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            if (!success) return BadRequest(response);

            bool updateSuccess = await UpdateSignedDataResponseAsync<ECheckTransferResponse>(response.seqNo, response);
            //if (!updateSuccess)
            if (false)
                {
                try
                {
                    _context.CheckDBExs.Remove(checkInfoDB);
                    await _context.SaveChangesAsync();
                    response.rCode = "0131";
                    response.rCodeDesc = "System Error: Failed to update response in checkInfoDB.";
                    return BadRequest(response);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    LogManager.GetCurrentClassLogger().Error(ex, "SendCheck failed");
                    response.rCode = "0368";
                    response.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
                    return BadRequest(response);
                }
            }
            else 
            {
                if (response.rCode == "0000") checkInfoDB.checkStatus = "簽發存入託收";
                else if(response.rCode == "A304") checkInfoDB.checkStatus = "簽發存入超時";
                else checkInfoDB.checkStatus = $"簽發{response.rCode}";
                try
                {
                    //  var check = await _context.CheckInfoDBs.FirstOrDefaultAsync(e => (e.drwrAcctNo == checkInfoDB.drwrAcctNo) && (e =>e.payingBkCod == checkInfoDB.payingBkCod));
                    var check = await _context.CheckInfoDBs.FirstOrDefaultAsync(e =>
                        e.drwrAcctNo == checkInfoDB.drwrAcctNo &&
                        e.payingBkCod != null &&
                        e.payingBkCod == checkInfoDB.payingBkCod);
                    //checkInfoDB.checkStatus = "簽發存入託收";
                    _context.Entry(checkInfoDB).State = EntityState.Modified;
                    await _context.SaveChangesAsync();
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
                        checkInfoDB?.checkNo);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    LogManager.GetCurrentClassLogger().Error(ex, "SendCheck failed");
                    response.rCode = "0368";
                    response.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
                    return BadRequest(response);
                }

            }
            Add("checkStatus", checkInfoDB.checkStatus);
            return Ok(response);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <param name="sig"></param>
        /// <returns></returns>
        private async Task<ActionResult<ECheckTransferResponse>> SendCheck1(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)
        {
            var eCheckTransferResponse = CreateResponseFromRequest<ECheckTransferResponse>(request,
                "0000", "簽發");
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
                checkInfoTrace.acceptTxResult = "簽發";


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
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API01.UserUnsignedData, Identity_DbContextOut, ECheckTransferResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: request.TransData.userSignedSignature,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: linkedCts.Token);  // 50 sec, or sooner if the caller's own request is cancelled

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
                        eCheckTransferResponse.rCode = "A306";
                        eCheckTransferResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(eCheckTransferResponse);
                    }
                    checkInfoTrace.acceptTxResult = eCheckTransferResponse.checkStatus ?? " "; // acceptTxResult is nvarchar(10) NOT NULL, but checkStatus is null on a rejection response (only success responses set it) - defaulting avoids a second, masking DbUpdateException on TxListItem when relaying a real rCode/rCodeDesc rejection from the fixed PostToUrlAndLogAsync path.
                    
                    var result = await callPlugin<ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData>>("api/PlugIn/SendCheck", request, ct);


                    return Ok(eCheckTransferResponse);
                }
                else
                {
               
                    eCheckTransferResponse.rCode = "A206";
                    eCheckTransferResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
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
                eCheckTransferResponse.rCodeDesc = "不明錯誤發生，請洽詢相關單位. " + FullExceptionMessage(ex);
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
        public async Task<ActionResult<ECheckTransferResponse>> SendCheckFull(Map.TransData<ECheck.Models.API01.UserUnsignedData> transData, bool flagType = false, CancellationToken ct = default)
        {
            ECheckTransferResponse eCheckTransferResponse = new ECheckTransferResponse();
            var response = await SendCheck(transData, flagType, ct);

            await Task.Delay(TimeSpan.FromSeconds(5));

            // BUGFIX: ProcessActionResult<T_Response> (defined a few hundred lines above, ~line 1106)
            // is a plain synchronous method returning T_Response, not Task<T_Response> - it has no
            // GetAwaiter(), so `await`-ing its result doesn't compile. Every other call site in this
            // file (e.g. the Request<T> overloads that build their own responses) calls it without
            // await; this was presumably copy-pasted from a nearby async helper (ProcessActionResultJWT,
            // which *is* async and returns a different type) and the await carried over by mistake.
            eCheckTransferResponse = ProcessActionResult<ECheckTransferResponse>(response, eCheckTransferResponse);

            if (eCheckTransferResponse.rCode == "A304")  // time out: 送出時逾時不代表對方沒收到，用查詢支票歷程重新確認真正的結果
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

                 
                    var qryResult = await SendQryTxResult(reqUserUnsignedData, "01");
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
                        var outgoingResult = await _outCheckDBExsController.QueryCheckLocal(checkinfo);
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
                            if (!string.IsNullOrWhiteSpace(eCheckTransferResponse.checkStatus))
                            {
                                checkInfoDB.checkStatus = eCheckTransferResponse.checkStatus;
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
                    LogManager.GetCurrentClassLogger().Error(ex, "SendCheckFull failed");
                    // BUGFIX: this whole block is a best-effort recovery for an already-timed-out call;
                    // the draft had no try/catch at all, so a failure in the recovery attempt itself
                    // (e.g. the query call throwing) would have thrown out of SendCheckFull entirely,
                    // turning a graceful A304 response into an unhandled 500 - worse than doing nothing.
                    NLog.LogManager.GetCurrentClassLogger().Warn(ex,
                        "SendCheckFull: A304 回查 (SendQryTxResult) 失敗，保留原始 A304 回應。");
                }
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
        [Trace]
        public Task<ActionResult<Map.SignedDataMultiSignatureDto>> AddSignatureFromStore(
            [FromBody] AddSignatureRequestOut request)
        {
            var v = request.SignedDataMultiSignature.ToGeneric<ECheck.Models.API01.UserSignedSignaturePayload>();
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

        #endregion API 1.0  簽發申請 銀行=> 電子支票平台

        #region API 1.0-M 多重簽署 (PendingIssuance / Option A：單一 CMS、嚴格順序)
        /// <summary>
        /// PendingIssuance 工作流程共用的 Newtonsoft 設定 - 與 GetBase64ToSign 自身的設定完全
        /// 一致（camelCase、Formatting.None、忽略 null 值），同時用於建立時計算
        /// UnsignedPayloadBase64，以及序列化/還原 UserUnsignedDataJson。
        /// </summary>
        private static readonly JsonSerializerSettings _pendingIssuanceJsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Ignore,
            ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
        };

        /// <summary>
        /// 建立一筆新的 PendingIssuance，等待簽署人依序完成聯合簽署
        /// （Option A：嚴格順序、單一持續增長的 CMS），簽署對象為 GetBase64ToSign
        /// 針對 request.SignedPayload 所會回傳的那組位元組。若省略 request.RequiredSigners
        /// （或為空），改採該帳號目前生效的 AccountRequiredSignerDB 名冊（依 Order
        /// 排序）作為預設簽署順序；兩者皆無則回傳 BadRequest。此處尚未
        /// 進行任何簽署 - 每位必要簽署人須自行從回傳的 UnsignedPayloadBase64 取得
        /// 相同的位元組（或自行以相同 payload 呼叫 GetBase64ToSign），將其簽署為
        /// 內嵌式（非分離式）PKCS#7 封包，再依序呼叫 SubmitSignature。
        /// </summary>
        [HttpPost]
        [Trace]
        public async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>> CreatePendingIssuance(
            [FromBody] NIGateV3._1.SignModels.CreatePendingIssuanceRequest request)
        {
            List<NIGateV3._1.SignModels.RequiredSignerRequest> requiredSigners = request.RequiredSigners;
            if (requiredSigners == null || requiredSigners.Count == 0)
            {
                requiredSigners = await _context.AccountRequiredSignerDBs
                    .Where(r => r.AccountId == request.AccountId && r.IsActive)
                    .OrderBy(r => r.Order)
                    .Select(r => new NIGateV3._1.SignModels.RequiredSignerRequest { Kid = r.Kid, RoleLabel = r.RoleLabel })
                    .ToListAsync();
            }
            if (requiredSigners == null || requiredSigners.Count == 0)
                return BadRequest("RequiredSigners 至少需要一位簽署人，且找不到此帳號的預設簽署名冊，請於 SetAccountRequiredSigners 設定後再試。");

            string jsonString = JsonConvert.SerializeObject(request.SignedPayload, _pendingIssuanceJsonSettings);
            string unsignedPayloadBase64 = NIECheckCommon.Common.Base64UrlHelper.Encode(Encoding.UTF8.GetBytes(jsonString));

            var pending = new Map.PendingIssuanceDB
            {
                AccountId = request.AccountId,
                CreatedByKid = request.CreatedByKid,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = request.ExpiresAt ?? DateTimeOffset.UtcNow.AddDays(7),
                Status = Map.PendingIssuanceStatus.AwaitingSignatures,
                UnsignedPayloadBase64 = unsignedPayloadBase64,
                UserUnsignedDataJson = JsonConvert.SerializeObject(request.UserUnsignedData, _pendingIssuanceJsonSettings),
                NextSignerIndex = 0,
                // checkNo is chosen up-front by whoever built SignedPayload.checkBaseInfo, not
                // generated later by SendCheck - safe to record now rather than waiting for Complete.
                FinalCheckNo = request.SignedPayload?.checkBaseInfo?.checkNo,
            };

            for (int i = 0; i < requiredSigners.Count; i++)
            {
                pending.listPendingIssuanceSignerDB.Add(new Map.PendingIssuanceSignerDB
                {
                    Order = i,
                    Kid = requiredSigners[i].Kid,
                    RoleLabel = requiredSigners[i].RoleLabel,
                    Status = Map.SignerSlotStatus.Pending,
                });
            }
            pending.CheckStatusDisplay = $"待簽署(0/{requiredSigners.Count})";
            pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
            {
                At = DateTimeOffset.UtcNow,
                ActorKid = request.CreatedByKid,
                Action = "Created",
            });

            _context.PendingIssuanceDBs.Add(pending);
            await _context.SaveChangesAsync();

            return Ok(ToPendingIssuanceStatusDto(pending));
        }

        /// <summary> 依 id 查詢單筆 PendingIssuance 的狀態／進度檢視。 </summary>
        [HttpGet]
        [Trace]
        public async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>> GetPendingIssuance(Int64 id)
        {
            var pending = await _context.PendingIssuanceDBs
                .Include(p => p.listPendingIssuanceSignerDB)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (pending == null) return NotFound();
            return Ok(ToPendingIssuanceStatusDto(pending));
        }

        /// <summary>
        /// 列出與 kid 相關的 PendingIssuance。預設（onlyActionable=true）只列出目前輪到
        /// kid 簽署的那些（Status 仍為 AwaitingSignatures，且 kid 的欄位正好位於
        /// NextSignerIndex）- 也就是簽署人自己的待辦收件匣應該顯示的內容。傳入
        /// onlyActionable=false 則改為列出 kid 出現過的所有 PendingIssuance，不論其
        /// 位置與狀態為何。
        /// </summary>
        [HttpGet]
        [Trace]
        public async Task<ActionResult<List<NIGateV3._1.SignModels.PendingIssuanceStatusDto>>> MyPendingIssuances(string kid, bool onlyActionable = true)
        {
            var all = await _context.PendingIssuanceDBs
                .Include(p => p.listPendingIssuanceSignerDB)
                .Where(p => p.listPendingIssuanceSignerDB.Any(s => s.Kid == kid))
                .ToListAsync();

            IEnumerable<Map.PendingIssuanceDB> filtered = onlyActionable
                ? all.Where(p => p.Status == Map.PendingIssuanceStatus.AwaitingSignatures
                    && p.listPendingIssuanceSignerDB.Any(s => s.Order == p.NextSignerIndex && s.Kid == kid))
                : all;

            return Ok(filtered.Select(ToPendingIssuanceStatusDto).ToList());
        }

        /// <summary>
        /// 提交下一位必要簽署人的簽章 - 呼叫端的 kid 必須符合 NextSignerIndex 所指向的
        /// 簽署人欄位（嚴格順序）。會驗證簽章是否有效，且其內嵌內容是否與此筆
        /// PendingIssuance 自身的 UnsignedPayloadBase64 完全相符，再透過
        /// BouncyCastlePkcs7Signer.MergeSignedData 合併進 PartialSignedCmsBase64，
        /// 並將 NextSignerIndex 往前推進 - 一旦所有必要簽署人都已簽署完成，便直接
        /// 交由既有的 SendCheck 動作處理（同一個 controller 實例，不需跨 controller
        /// 傳遞 HttpContext）。
        /// </summary>
        [HttpPost]
        [Trace]
        public async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>> SubmitSignature(
            [FromBody] NIGateV3._1.SignModels.SubmitSignatureRequest request)
        {
            var pending = await _context.PendingIssuanceDBs
                .Include(p => p.listPendingIssuanceSignerDB)
                .Include(p => p.listPendingIssuanceEventDB)
                .FirstOrDefaultAsync(p => p.Id == request.PendingIssuanceId);
            if (pending == null) return NotFound();

            if (pending.Status != Map.PendingIssuanceStatus.AwaitingSignatures)
                return BadRequest($"此簽發申請目前狀態為 {pending.Status}，無法再簽署。");

            if (DateTimeOffset.UtcNow > pending.ExpiresAt)
            {
                pending.Status = Map.PendingIssuanceStatus.Expired;
                pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
                {
                    At = DateTimeOffset.UtcNow,
                    Action = "Expired",
                });
                var conflict0 = await TrySavePendingIssuanceChangesAsync(nameof(SubmitSignature));
                if (conflict0 != null) return conflict0;
                return BadRequest("此簽發申請已逾期。");
            }

            var slot = pending.listPendingIssuanceSignerDB.FirstOrDefault(s => s.Order == pending.NextSignerIndex);
            if (slot == null) return StatusCode(500, "找不到下一位簽署人的欄位 (資料不一致)。");
            if (slot.Kid != request.Kid)
                return StatusCode(403, $"目前輪到 {slot.Kid} 簽署，非 {request.Kid}。");

            byte[] expectedContent;
            try
            {
                expectedContent = NIECheckCommon.Common.Base64UrlHelper.Decode(pending.UnsignedPayloadBase64);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "UnsignedPayloadBase64 解碼失敗: " + ex.Message);
            }

            if (!NIECheckCommon.Common.BouncyCastlePkcs7Signer.TryVerifyEncapsulatedContent(request.Pkcs7Base64, expectedContent, out string verifyError))
                return BadRequest("簽章驗證失敗: " + verifyError);

            var blobsToMerge = new List<string>();
            if (!string.IsNullOrEmpty(pending.PartialSignedCmsBase64))
                blobsToMerge.Add(pending.PartialSignedCmsBase64);
            blobsToMerge.Add(request.Pkcs7Base64);

            string mergedBase64;
            try
            {
                mergedBase64 = NIECheckCommon.Common.BouncyCastlePkcs7Signer.MergeSignedData(blobsToMerge);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "合併簽章失敗: " + ex.Message);
            }

            pending.PartialSignedCmsBase64 = mergedBase64;
            slot.Status = Map.SignerSlotStatus.Signed;
            slot.ActedAt = DateTimeOffset.UtcNow;
            pending.NextSignerIndex++;
            pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
            {
                At = DateTimeOffset.UtcNow,
                ActorKid = request.Kid,
                Action = "Signed",
            });

            int totalSigners = pending.listPendingIssuanceSignerDB.Count;
            if (pending.NextSignerIndex >= totalSigners)
            {
                pending.CheckStatusDisplay = $"待簽署({totalSigners}/{totalSigners})";
                var conflict1 = await TrySavePendingIssuanceChangesAsync(nameof(SubmitSignature));
                if (conflict1 != null) return conflict1;
                return await FinalizePendingIssuance(pending);
            }

            pending.CheckStatusDisplay = $"待簽署({pending.NextSignerIndex}/{totalSigners})";
            var conflict2 = await TrySavePendingIssuanceChangesAsync(nameof(SubmitSignature));
            if (conflict2 != null) return conflict2;
            return Ok(ToPendingIssuanceStatusDto(pending));
        }

        /// <summary>
        /// 某位必要簽署人拒絕簽署 - 將終止整筆 PendingIssuance（Option A 為嚴格順序，
        /// 因此沒有部分完成或跳過的結果）。只要簽署人自己的欄位狀態仍為 Pending，
        /// 即可拒絕，不限於目前輪到的那一位。
        /// </summary>
        [HttpPost]
        [Trace]
        public async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>> DeclinePendingIssuance(
            [FromBody] NIGateV3._1.SignModels.DeclinePendingIssuanceRequest request)
        {
            var pending = await _context.PendingIssuanceDBs
                .Include(p => p.listPendingIssuanceSignerDB)
                .Include(p => p.listPendingIssuanceEventDB)
                .FirstOrDefaultAsync(p => p.Id == request.PendingIssuanceId);
            if (pending == null) return NotFound();

            if (pending.Status != Map.PendingIssuanceStatus.AwaitingSignatures)
                return BadRequest($"此簽發申請目前狀態為 {pending.Status}，無法變更。");

            var slot = pending.listPendingIssuanceSignerDB
                .FirstOrDefault(s => s.Kid == request.Kid && s.Status == Map.SignerSlotStatus.Pending);
            if (slot == null) return BadRequest($"{request.Kid} 不是尚待簽署的簽署人。");

            slot.Status = Map.SignerSlotStatus.Declined;
            slot.ActedAt = DateTimeOffset.UtcNow;
            pending.Status = Map.PendingIssuanceStatus.Rejected;
            pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
            {
                At = DateTimeOffset.UtcNow,
                ActorKid = request.Kid,
                Action = "Declined",
                Detail = request.Reason,
            });

            var conflict = await TrySavePendingIssuanceChangesAsync(nameof(DeclinePendingIssuance));
            if (conflict != null) return conflict;
            return Ok(ToPendingIssuanceStatusDto(pending));
        }

        /// <summary>
        /// 當所有必要簽署人都已完成簽署（Signed）時：從 UserUnsignedDataJson 還原出
        /// UserUnsignedData，建立一個 Map.TransData，帶入該資料並將完整合併後的
        /// PartialSignedCmsBase64 作為 userSignedSignature，然後直接交給既有的
        /// SendCheck 動作處理（同一個 controller 實例 - 而非另一次 HTTP 呼叫）。
        /// 若 SendCheck 拒絕此次提交，最後一位簽署人的欄位會被還原為 Pending
        /// （並將 NextSignerIndex 減一），以便重新提交同一筆最後簽章，而不會讓
        /// 此筆 PendingIssuance 無聲地卡住。
        /// </summary>
        private async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>> FinalizePendingIssuance(Map.PendingIssuanceDB pending)
        {
            ECheck.Models.API01.UserUnsignedData userUnsignedData;
            try
            {
                userUnsignedData = JsonConvert.DeserializeObject<ECheck.Models.API01.UserUnsignedData>(
                    pending.UserUnsignedDataJson, _pendingIssuanceJsonSettings);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "UserUnsignedDataJson 反序列化失敗: " + ex.Message);
            }

            var transData = new Map.TransData<ECheck.Models.API01.UserUnsignedData>
            {
                userUnsignedData = userUnsignedData,
                userSignedSignature = pending.PartialSignedCmsBase64,
            };

            ActionResult<ECheckTransferResponse> sendResult;
            try
            {
                sendResult = await SendCheck(transData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "呼叫 SendCheck 失敗: " + FullExceptionMessage(ex));
            }

            if (sendResult.Result is OkObjectResult)
            {
                pending.Status = Map.PendingIssuanceStatus.Complete;
                pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
                {
                    At = DateTimeOffset.UtcNow,
                    Action = "Completed",
                });
                var conflict3 = await TrySavePendingIssuanceChangesAsync(nameof(FinalizePendingIssuance));
                if (conflict3 != null) return conflict3;
                return Ok(ToPendingIssuanceStatusDto(pending));
            }

            // SendCheck rejected it - the last signer's own slot/merge already succeeded, only the
            // final handoff failed, so roll back just that slot rather than the whole issuance.
            var lastSlot = pending.listPendingIssuanceSignerDB.OrderByDescending(s => s.Order).First();
            lastSlot.Status = Map.SignerSlotStatus.Pending;
            lastSlot.ActedAt = null;
            pending.NextSignerIndex--;
            pending.CheckStatusDisplay = $"待簽署({pending.NextSignerIndex}/{pending.listPendingIssuanceSignerDB.Count})";
            pending.listPendingIssuanceEventDB.Add(new Map.PendingIssuanceEventDB
            {
                At = DateTimeOffset.UtcNow,
                Action = "SendCheckFailed",
            });
            var conflict4 = await TrySavePendingIssuanceChangesAsync(nameof(FinalizePendingIssuance));
            if (conflict4 != null) return conflict4;

            if (sendResult.Result is ObjectResult objResult)
                return StatusCode(objResult.StatusCode ?? 500, objResult.Value);
            return StatusCode(500, "SendCheck 未回傳預期結果。");
        }

        /// <summary>
        /// 包裝 _context.SaveChangesAsync() - 若抛出 DbUpdateConcurrencyException（另一個請求－
        /// 另一位簽署人、拒絕、或 CheckStatusMonitorService.SweepExpiredPendingIssuancesAsync
        /// 的定期逾期掃描－在 RowRevision 上先贏），將其轉為一個清楚的
        /// 409，而非讓它以未處理的 500 冒出。不同於 CheckDBEx 的 P3/P4 競變
        /// （ConfirmAlter01 case "06"），這裡不在原地重試並重新套用異動 - 上方的
        /// 檢查（Status/NextSignerIndex/slot.Kid、簽章驗證、CMS 合併）都需重新對最新
        /// 資料驗證，盲目重套用一個只驗證一半的異動有可能造成重複
        /// 簽署或重複稽核事件。改讓呼叫端重試整個請求即可 - 失敗的
        /// SaveChangesAsync 不會寫入資料庫，所以這裡不需要任何手動 rollback。
        /// </summary>
        /// <returns> null 代表儲存成功；非 null 則是要直接 return 給呼叫端的 409 回應。 </returns>
        private async Task<ActionResult<NIGateV3._1.SignModels.PendingIssuanceStatusDto>?> TrySavePendingIssuanceChangesAsync(string context)
        {
            try
            {
                await _context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, $"{context}: concurrency conflict saving PendingIssuanceDB.");
                return Conflict("此筆簽發申請已被其他請求同時異動（例如另一位簽署人、系統逾期掃描），請重新查詢最新狀態後再試一次。");
            }
        }

        private static NIGateV3._1.SignModels.PendingIssuanceStatusDto ToPendingIssuanceStatusDto(Map.PendingIssuanceDB pending)
        {
            return new NIGateV3._1.SignModels.PendingIssuanceStatusDto
            {
                Id = pending.Id,
                AccountId = pending.AccountId,
                CreatedByKid = pending.CreatedByKid,
                CreatedAt = pending.CreatedAt,
                ExpiresAt = pending.ExpiresAt,
                Status = pending.Status.ToString(),
                CheckStatusDisplay = pending.CheckStatusDisplay,
                NextSignerIndex = pending.NextSignerIndex,
                FinalCheckNo = pending.FinalCheckNo,
                Signers = pending.listPendingIssuanceSignerDB
                    .OrderBy(s => s.Order)
                    .Select(s => new NIGateV3._1.SignModels.PendingIssuanceSignerStatusDto
                    {
                        Order = s.Order,
                        Kid = s.Kid,
                        RoleLabel = s.RoleLabel,
                        Status = s.Status.ToString(),
                        ActedAt = s.ActedAt,
                    }).ToList(),
            };
        }
        #endregion API 1.0-M 多重簽署 (PendingIssuance / Option A：單一 CMS、嚴格順序)

        #region API 1.0-M-R 帳戶／角色簽署人名冊 (AccountRequiredSigner Roster)
        /// <summary>
        /// 查詢某帳戶目前生效的簽署人名冊（依 Order 排序）- 即 CreatePendingIssuance
        /// 在未指定 request.RequiredSigners 時會使用的預設順序。
        /// </summary>
        [HttpGet]
        [Trace]
        public async Task<ActionResult<List<NIGateV3._1.SignModels.AccountRequiredSignerDto>>> GetAccountRequiredSigners(string accountId)
        {
            var list = await _context.AccountRequiredSignerDBs
                .Where(r => r.AccountId == accountId && r.IsActive)
                .OrderBy(r => r.Order)
                .Select(r => new NIGateV3._1.SignModels.AccountRequiredSignerDto
                {
                    Order = r.Order,
                    Kid = r.Kid,
                    RoleLabel = r.RoleLabel,
                    UpdatedByKid = r.UpdatedByKid,
                    CreatedAt = r.CreatedAt,
                })
                .ToListAsync();
            return Ok(list);
        }

        /// <summary>
        /// 整筆取代某帳戶目前生效的簽署人名冊 - 比照逐項 add/remove/reorder，名冊
        /// 改以一份完整有序清單重新定義，符合嚴格順序的設計。該帳戶舊有的
        /// 生效項目會被停用（IsActive=false）而非刪除，保留歷史紀錄；
        /// request.RequiredSigners[i] 會成為新的 Order=i。
        /// </summary>
        [HttpPost]
        [Trace]
        public async Task<ActionResult<List<NIGateV3._1.SignModels.AccountRequiredSignerDto>>> SetAccountRequiredSigners(
            [FromBody] NIGateV3._1.SignModels.SetAccountRequiredSignersRequest request)
        {
            if (request.RequiredSigners == null || request.RequiredSigners.Count == 0)
                return BadRequest("RequiredSigners 至少需要一位簽署人。");

            var existingActive = await _context.AccountRequiredSignerDBs
                .Where(r => r.AccountId == request.AccountId && r.IsActive)
                .ToListAsync();
            foreach (var old in existingActive)
                old.IsActive = false;

            var newRows = new List<Map.AccountRequiredSignerDB>();
            for (int i = 0; i < request.RequiredSigners.Count; i++)
            {
                var row = new Map.AccountRequiredSignerDB
                {
                    AccountId = request.AccountId,
                    Order = i,
                    Kid = request.RequiredSigners[i].Kid,
                    RoleLabel = request.RequiredSigners[i].RoleLabel,
                    IsActive = true,
                    UpdatedByKid = request.UpdatedByKid,
                };
                newRows.Add(row);
                _context.AccountRequiredSignerDBs.Add(row);
            }

            await _context.SaveChangesAsync();

            return Ok(newRows.Select(r => new NIGateV3._1.SignModels.AccountRequiredSignerDto
            {
                Order = r.Order,
                Kid = r.Kid,
                RoleLabel = r.RoleLabel,
                UpdatedByKid = r.UpdatedByKid,
                CreatedAt = r.CreatedAt,
            }).ToList());
        }
        #endregion API 1.0-M-R 帳戶／角色簽署人名冊 (AccountRequiredSigner Roster)

        #region API 4.0  電子支票申請作業  銀行=> 電子支票平台
        /// <summary>
        /// API 4.0  交易流程-退回/作廢 撤銷付款委託/取消撤銷付款委託 (for網頁)
        /// 05:撤銷付款委託06:取消撤銷付款委託，08:假處份退票，09:撤銷假處份, 10: 利益償還
        /// 假處份退票: 並於API 中之「補充 記載資訊」欄位記載「假處分－禁止○○○提示付款」（○○○即為經發票行查證為法院假處分裁定禁止提示付款人之姓名）
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="txType">  05:撤銷付款委託06:取消撤銷付款委託，08:假處份退票，09:撤銷假處份</param>
        /// <returns></returns>
        /// 
        //using var response = await _client.PostAsJsonAsync("api/OutGoing/SendAlter?txType=09&flag=true", userUnsignedData);
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SignedData3_1ResponseMsg))]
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
        private async Task<ActionResult<OperECheckResponse>> SendAlter1(OperECheckRequest<ECheck.Models.API04.UserUnsignedData> request, CancellationToken ct/*UnsignedDataPayload3_1 unsignedDataPayload3_1, string txType, bool flagType = false*/)
        {
            var operECheckResponse = CreateResponseFromRequest<OperECheckResponse>(request,
               "0000", "申請作業失敗");
            CheckDBEx? checkInfoDBNewOriginal = new();
            try
            {
                var checkInfoDBNew0 = await _context.CheckDBExs
                    //.Include(c => c.userSignedInfo)
                    //.Include(c => c.endorseSignedInfo)
                    //.Include(c => c.userUnsignedData).ThenInclude(y => y.proofs)
                    .FirstAsync(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                    && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                    && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                    && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                    && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);

                var checkInfoDBNew = (await _outCheckDBExsController.GetCheckDBEx(checkInfoDBNew0.Id)).Value;
                checkInfoDBNewOriginal = checkInfoDBNew;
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
                if (checkInfoDBNew != null)
                {
                    checkInfoTrace = _mapper.Map<CheckInfoTrace>(checkInfoDBNew);
                    checkInfoTrace.issueTxResult = checkInfoDBNew.checkStatus;
                    checkInfoTrace.acceptTxResult = "簽發";
                }
                #region save to db
                if (checkInfoDBNew != null)
                {//05:撤銷付款委託06:取消撤銷付款委託，08:假處份退票，09:撤銷假處份
                    switch (request.txType)
                    {
                        case "05":
                            checkInfoDBNew.checkStatus = $"撤銷付款委託_{checkInfoDBNew.checkStatus}等待確認";
                            break;
                            //case "06":
                            //    if (checkInfoDBNew.checkStatus.StartsWith("撤銷付款委託_"))
                            //    {
                            //        checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(0, checkInfoDBNew.checkStatus.Length - "等待確認".Length);
                            //        checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring("撤銷付款委託_".Length)+ "等待確認";
                            //    }
                            //    break;
                        case "06":
                            // FIX (2026-11-05)：原本不論結尾有沒有「等待確認」都直接砍掉最後 4 個字；平台通知已先去掉
                            // 「等待確認」時，會砍掉真正的狀態文字。改為有才去除。
                            if (checkInfoDBNew.checkStatus.StartsWith("撤銷付款委託_"))
                            {
                                checkInfoDBNew.checkStatus = StripPrefix(StripSuffix(checkInfoDBNew.checkStatus, "等待確認"), "撤銷付款委託_") + "等待確認";
                            }
                            break;
                        case "08":
                            checkInfoDBNew.checkStatus = $"假處份退票_{checkInfoDBNew.checkStatus}等待確認";
                            break;
                        //case "09":
                        //    //if (checkInfoDBNew.checkStatus.EndsWith("等待確認"))
                        //    if (checkInfoDBNew.checkStatus.StartsWith("假處份退票_"))
                        //    {
                        //        checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring(0, checkInfoDBNew.checkStatus.Length - "等待確認".Length);
                        //        checkInfoDBNew.checkStatus = checkInfoDBNew.checkStatus.Substring("假處份退票_".Length)+ "等待確認";
                        //    }
                        //    break;
                        case "09":
                            //if (checkInfoDBNew.checkStatus.EndsWith("等待確認"))
                            // FIX (2026-11-05)：假處份退票後收到平台通知（txType 16）時「等待確認」已被去掉，原本仍直接砍掉
                            // 最後 4 個字，「假處份退票_簽發存入託收」會變成「簽發等待確認」，之後收到撤銷假處份通知
                            // （txType 05）再砍前 6 個字就變成空白。改為有才去除。
                            if (checkInfoDBNew.checkStatus.StartsWith("假處份退票_"))
                            {
                                checkInfoDBNew.checkStatus = StripPrefix(StripSuffix(checkInfoDBNew.checkStatus, "等待確認"), "假處份退票_") + "等待確認";
                            }
                            break;
                        case "10":
                            checkInfoDBNew.checkStatus = "利益償還等待確認";
                            break;
                        default:
                            operECheckResponse.rCode = "A309";
                            operECheckResponse.rCodeDesc = $"txType {request.txType} is not supported.";
                            return BadRequest(operECheckResponse);
                    }
                    //if (true)
                    {

                        const int maxAttempts = 3;
                        for (int attempt = 1; attempt <= maxAttempts; attempt++)
                        {
                            try
                            {
                                var resPut = await _outCheckDBExsController.PutCheckDBEx(checkInfoDBNew.Id, checkInfoDBNew);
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
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API04.UserUnsignedData, Identity_DbContextOut, OperECheckResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: /*CancellationToken.None*/linkedCts.Token);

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
                    error1:
                        //checkInfoDBNew.checkStatus = checkInfoDBNewOriginal;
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
                            // 失敗：400
                        var error = bad.Value;
                        operECheckResponse.rCode = badData.rCode;
                        operECheckResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(operECheckResponse );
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
                    //// 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    //if (outgoingResult.Result is BadRequestObjectResult badReq)
                    //{
                    //    SignedData3_1ResponseMsg errorResponse = new SignedData3_1ResponseMsg
                    //    {
                    //        rCode = "0176",
                    //        rCodeDesc = TransactionStatusCodes.GetDescription("0176") //"交易傳送資料有誤"
                    //    };
                    //    return BadRequest(errorResponse);
                    //}
                    //try
                    //{
                    //    checkInfoDBNew.checkStatus = operECheckResponse.checkStatus;
                    //    //await _context.SaveChangesAsync();
                    //}
                    //catch (DbUpdateConcurrencyException)
                    //{
                    //    // Same race as InGoingController.SendAlter1's own identical save (see its comment
                    //    // for the full explanation): checkInfoDBNew was loaded above, BEFORE the outbound
                    //    // SendPayloadXXSave1Async call, which itself logs the attempt via this SAME
                    //    // _context and can retry - so by the time control gets back here, checkInfoDBNew's
                    //    // [Timestamp] RowRevision concurrency token can legitimately no longer match what's
                    //    // in the database. The exchange itself already succeeded - that's why we're in this
                    //    // branch at all (operECheckResponse was already populated from a successful
                    //    // outgoingResult above) - so losing a race on this local checkStatus touch-up is not
                    //    // a reason to turn a successful 申請作業 into a 400 error for the caller.
                    //    NLog.LogManager.GetCurrentClassLogger().Warn(
                    //        "SendAlter: checkInfoDBNew (checkNo={0}, txType={1}) lost an optimistic-concurrency " +
                    //        "race on the post-exchange checkStatus touch-up; another writer already updated this " +
                    //        "row, so the local save was skipped and the (already-successful) response is " +
                    //        "returned as-is.",
                    //        checkInfoDBNew?.checkNo, request.txType);
                    //}
                    checkInfoDBNew.checkStatus = operECheckResponse.checkStatus;
                    //__checkDbExTemp = checkInfoDBNew;
                    return Ok(operECheckResponse);
                }
                else
                {
                    operECheckResponse.rCode = "A206";
                    operECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                    return BadRequest(operECheckResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendAlter1 failed");
                operECheckResponse.rCode = "A206";
                operECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(operECheckResponse);
            }
        }

        #endregion API 4.0


        #region API 5.0  申請訊息通知  電子支票平台 => 銀行 


        /// <summary>字串以 prefix 開頭時才去除（支票狀態字首處理用）。</summary>
        private static string StripPrefix(string? s, string prefix)
            => s != null && s.StartsWith(prefix) ? s.Substring(prefix.Length) : (s ?? string.Empty);
        /// <summary>字串以 suffix 結尾時才去除（「等待確認」等字尾處理用）。</summary>
        private static string StripSuffix(string? s, string suffix)
            => s != null && s.EndsWith(suffix) ? s.Substring(0, s.Length - suffix.Length) : (s ?? string.Empty);

        /// <summary>
        /// API 5.0  申請訊息通知  電子支票平台 => 銀行
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <remarks></remarks>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/msgECheck")]
        [Trace]
        public async Task<ActionResult</*MsgECheckResponse*/Map.SignedDataMultiSignatureDto>> ConfirmAlterV1(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            _trace.Index1 = "電子支票平台";
            // BUG FIX (2026-10-27): was ECheck.Models.API12.UserUnsignedData (3 occurrences) - that type
            // is API 12.3's 開關機通知 payload (fields: unitCod/type/time/apID/comment only), not this API
            // 5.0 申請訊息通知 payload. It has neither checkBaseInfo nor txResult, which this method's own
            // body (just below) reads - that mismatch is what produced the "UserUnsignedData 未包含
            // checkBaseInfo/txResult 的定義" build errors. Confirmed the correct type by cross-checking
            // NIECheck/IssueController.cs's own MsgECheck1 (the sender of this exact API 5.0 message,
            // opposite direction) - it uses ECheck.Models.API05.UserUnsignedData, which does declare both
            // checkBaseInfo and txResult (NIECheckCommon/Models/ECheckModelsG/API5.cs). Swapped to match.
            var outgoingResult = await ReceiveMessageWrapperAsync<
             MsgECheckResponse,
             MsgECheckRequest<ECheck.Models.API05.UserUnsignedData>,
             ECheck.Models.API05.UserUnsignedData>(
             signedDataMultiSignatureDto,
            ConfirmAlter01V1,
            ct);
            return await ProcessActionResultJWT<MsgECheckResponse>(outgoingResult);
        }
        private async Task<ActionResult<MsgECheckResponse>> ConfirmAlter01V1(MsgECheckRequest<ECheck.Models.API05.UserUnsignedData> request, CancellationToken ct/*UnsignedDataPayload3_1 unsignedDataPayload3_1, string txType, bool flagType = false*/)
        {
            var msgECheckResponse = CreateResponseFromRequest<MsgECheckResponse>(request,
               "0001", "申請作業失敗");

            var check0 = _context.CheckDBExs
            .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
            && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
            && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
            && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
            && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);

            string txType = request.txType;
            switch (request.TransData.userUnsignedData.txResult)
            {
                case "本所代為操作退回": txType="11"; break; 
                case "本所代為操作作廢": txType="12"; break;
                case "作廢": txType = "101"; break;
                case "贖回": txType = "102"; break;

            }


            try {
                switch (txType)
                {
                    case "01": // 退回  Issue Identity_DbContextOut _context
                        {
                            //var check = _context.CheckDBExs
                            //        .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                            //       && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                            //       && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                            //       && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                            //       && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            //var check = (await _outCheckDBExsController.GetCheckDBEx(check0.Id)).Value

                            var check = _contextIn.CheckDBExs
                                  .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                 && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                 && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                 && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                 && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                 && c.checkStatus.EndsWith("等待確認")
                                 );
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;

                            //if (check != null)
                            //{
                            //    check.checkStatus = "作廢";
                            //    await _context.SaveChangesAsync();
                            //} else return BadRequest(msgECheckResponse);
                            //break;
                        }

                    case "02": // 撤銷付款委託 Present Identity_DbContext _contextIn
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                  && c.checkStatus.EndsWith("等待確認"));
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    //case "03": // 取消撤銷付款委託 Present
                    //    {
                    //        var check = _contextIn.CheckDBExs
                    //               .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                    //              && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                    //              && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                    //              && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                    //              && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                    //              && c.checkStatus.EndsWith("等待確認"));

                    //        if (check != null && check.checkStatus.EndsWith("等待確認"))
                    //        {
                    //            check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                    //            check.checkStatus = check.checkStatus.Substring("撤銷付款委託_".Length);
                    //            await _contextIn.SaveChangesAsync();
                    //        }
                    //        else return BadRequest(msgECheckResponse);
                    //        break;
                    //    }
                    case "03": // 取消撤銷付款委託 Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                  && c.checkStatus.EndsWith("等待確認"));

                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                // FIX (2026-11-05)：字首「撤銷付款委託_」有才去除（原本直接 Substring，字首不符會切壞狀態）。
                                check.checkStatus = StripPrefix(StripSuffix(check.checkStatus, "等待確認"), "撤銷付款委託_");
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "04": // 假處份退票 Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                  && c.checkStatus.EndsWith("等待確認"));
                            if (check != null)
                            {
                                check.checkStatus = $"{check.checkStatus}.假處份退票";
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    //case "05": // 撤銷假處份 Issue
                    //    {
                    //        var check = _context.CheckDBExs
                    //               .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                    //              && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                    //              && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                    //              && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                    //              && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                    //        if (check != null/* && check.checkStatus.EndsWith("等待確認")*/)
                    //        //if (check != null)
                    //        {
                    //            //check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                    //            check.checkStatus = check.checkStatus.Substring("假處份退票_".Length);
                    //            //check.checkStatus = $"撤銷假處份{check.checkStatus}等待確認";
                    //            await _contextIn.SaveChangesAsync();
                    //        }
                    //        else return BadRequest(msgECheckResponse);

                    //        break;
                    //    }
                    case "05": // 撤銷假處份 Issue
                        {
                            var check = _context.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            // FIX (2026-11-05)：原本不檢查字首就直接 Substring(6)，狀態已是「簽發等待確認」等時會被切成空白；
                            // 且查詢用 _context（Out）卻以 _contextIn 存檔，修改不會寫入。改為有才去除字首／字尾，並以
                            // 同一個 _context 存檔。
                            if (check != null && (check.checkStatus.StartsWith("假處份退票_") || check.checkStatus.EndsWith("等待確認")))
                            {
                                check.checkStatus = StripSuffix(StripPrefix(check.checkStatus, "假處份退票_"), "等待確認");
                                await _context.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);

                            break;
                        }
                    case "06": // 交易結果通知 Present   from api2.0
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null)
                            {
                                if (request.TransData.userUnsignedData.txResult == "0000")
                                {
                                    const string suffix = "等待確認";

                                    // This record's checkStatus/p3PendingSince/lastP4QueryAt are also written by
                                    // CheckStatusMonitorService's P4 sweep (Services/CheckStatusMonitorService.cs),
                                    // which can race with this inbound P3 notification for the same check (e.g. P3
                                    // arrives right around the 30s cutoff where the sweep just marked lastP4QueryAt).
                                    // CheckDBEx.RowRevision is a [Timestamp] optimistic-concurrency token, so when
                                    // that happens EF Core throws DbUpdateConcurrencyException instead of silently
                                    // losing one writer's update. Retry with a fresh reload instead of letting it
                                    // fall into the generic catch below, which previously mislabeled this as a
                                    // "destination unit code" error (A206) - a concurrency conflict here has
                                    // nothing to do with that.
                                    const int maxAttempts = 3;
                                    for (int attempt = 1; attempt <= maxAttempts; attempt++)
                                    {
                                        if (attempt > 1)
                                        {
                                            await _contextIn.Entry(check).ReloadAsync();
                                        }

                                        if (check.checkStatus.EndsWith(suffix))
                                        {
                                            check.checkStatus = check.checkStatus[..^suffix.Length];
                                            // P3 arrived normally - stop PendingConfirmationScheduler's P4 sweep
                                            // from picking this record up (it would otherwise still match until
                                            // the next sweep tick notices the suffix is gone).
                                            check.p3PendingSince = null;
                                            check.lastP4QueryAt = null;
                                        }

                                        try
                                        {
                                            await _contextIn.SaveChangesAsync();
                                            break;
                                        }
                                        catch (DbUpdateConcurrencyException) when (attempt < maxAttempts)
                                        {
                                            // Another writer (the P4 sweep) updated RowRevision between our read
                                            // and save - reload the latest row and retry the same logic above.
                                            continue;
                                        }
                                    }
                                }
                                if (request.TransData.userUnsignedData.txResult != "0000")
                                {
                                    _context.CheckDBExs.Remove(check);
                                    await _context.SaveChangesAsync();
                                }
                            }
                            else return BadRequest(msgECheckResponse);
                            break;

                        }
                    case "10": // 本所代為操作重行提示 Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                  && c.checkStatus.EndsWith("等待確認")
                                  );
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "11": // 本所代為操作退回
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo
                                  && c.checkStatus.EndsWith("等待確認"));
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "12": // 本所代為操作作廢 Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "13": // 本所代為操作變更提示日 / 暫不停示
                    case "14": // 本所代為操作融資註記  Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                //check.checkStatus = "本所代為操作取消融資註記委託";
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);

                            break;
                        }
                    case "15": // 本所代為操作取消融資註記  Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                //check.checkStatus = check.checkStatus.Substring("融資註記存入託收_".Length);
                                //check.checkStatus = "本所代為操作取消融資註記委託";
                                await _contextIn.SaveChangesAsync();

                            }
                            else return BadRequest(msgECheckResponse);
                        }
                        break;
                    case "16": // 本所代為操作假處分退票 Issue
                        {
                            var check = _context.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                await _context.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "17": // 本所代為操作撤銷假處分 Present
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                //check.checkStatus = check.checkStatus.Substring(0, check.checkStatus.Length - "等待確認".Length);
                                //check.checkStatus = check.checkStatus.Substring("假處份退票_".Length);
                                //check.checkStatus = "本所代為操作取消融資註記委託";
                                await _contextIn.SaveChangesAsync();

                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                        break;
                    case "101": // 作廢 issue
                        {
                            var check = _context.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null)
                            {
                                check.checkStatus = "作廢";
                                await _context.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "102": // 贖回 issue
                        {
                            var check = _context.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null)
                            {
                                check.checkStatus = "贖回";
                                await _context.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "07": // 利益償還通知 (Present - 存款行/提示行收到)
                        {
                            var check = _contextIn.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            if (check != null)
                            {
                                check.checkStatus = "利益償還";
                                await _contextIn.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    case "18": // 本所代為操作利益償還 (Issue - 付款行收到)
                        {
                            var check = _context.CheckDBExs
                                   .FirstOrDefault(c => c.checkNo == request.TransData.userUnsignedData.checkBaseInfo.checkNo
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkD == c.checkD
                                  && request.TransData.userUnsignedData.checkBaseInfo.payingBkCod == c.payingBkCod
                                  && request.TransData.userUnsignedData.checkBaseInfo.checkType == c.checkType
                                  && request.TransData.userUnsignedData.checkBaseInfo.drwrAcctNo == c.drwrAcctNo);
                            //if (check != null)
                            if (check != null && check.checkStatus.EndsWith("等待確認"))
                            {
                                check.checkStatus = "利益償還";
                                await _context.SaveChangesAsync();
                            }
                            else return BadRequest(msgECheckResponse);
                            break;
                        }
                    default: break;
                }
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // A concurrent writer (e.g. CheckStatusMonitorService's P4 sweep) kept winning the race on
                // this CheckDBEx row's RowRevision even after the retry loop above (case "06"), or a
                // concurrency conflict happened in one of the other cases that don't retry. This is NOT a
                // "destination unit code" problem, so it must not fall into the generic catch below and get
                // mislabeled as A206 - that previously hid this exact exception behind a meaningless message.
                NLog.LogManager.GetCurrentClassLogger().Error(ex, $"ConfirmAlter01: concurrency conflict updating CheckDBEx (txType={request.txType}): {ex.Message}");
                msgECheckResponse.rCode = "A207";
                msgECheckResponse.rCodeDesc = "資料異動衝突，請重新查詢後再試";
                return BadRequest(msgECheckResponse);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "ConfirmAlter01V1 failed");
                msgECheckResponse.rCode = "A206";
                msgECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(msgECheckResponse);
            }
            msgECheckResponse = CreateResponseFromRequest<MsgECheckResponse>(request,
              "0000", "申請作業成功");
            // BUG FIX (2026-10-27): same API12->API05 type mismatch as this method's own parameter
            // (see the comment above ReceiveMessageWrapperAsync at the top of this method) - this call
            // passes `request` itself as the generic argument, so it must match request's own (now-fixed)
            // type or this line would fail to compile against the corrected parameter above.
            var result = await callPlugin<MsgECheckRequest<ECheck.Models.API05.UserUnsignedData>>("api/PlugIn/PaidInfoReq", request);
            return Ok(msgECheckResponse);
        }

        #endregion API 5.0

        ///// <summary>
        ///// not applicable
        ///// </summary>
        ///// <param name="endrserSignedPayload"></param>
        ///// <returns></returns>
        ////[HttpPost]
        //private async Task<ActionResult<SignedDataResponseMsg>> EndorseCheck(EndrserSignedPayload endrserSignedPayload)
        //{
        //    return await _helper.SendSignedPayloadAsync<EndrserSignedPayload>(
        //        _context,
        //        endrserSignedPayload,
        //        destBankCode: "9990000",
        //        txType: "02",
        //        toSignedDataPayload: p => new SignedDataPayload
        //        {
        //            userSignedPayload = null,
        //            endrserSignedPayload = p,
        //            unsignedDataPayload = null
        //        },
        //        ct: CancellationToken.None);
        //}


        //private async Task<ActionResult<SignedDataResponseMsg>> SendCheck1(UserSignedPayload userSignedPayload, UnsignedDataPayload unsignedDataPayload, string payloadSignature)
        //{
        //    try
        //    {


        //        return await _helper.SendSignedPayloadSaveAsync<UserSignedPayload>(
        //            _context,
        //            userSignedPayload,
        //            destBankCode: "9990000",
        //            txType: "01",
        //            toSignedDataPayload: p => new SignedDataPayload
        //            {
        //                userSignedPayload = p,
        //                endrserSignedPayload = null,
        //                unsignedDataPayload = unsignedDataPayload
        //            },
        //            ct: CancellationToken.None);
        //    }
        //    catch (Exception ex)
        //    {
        //        SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
        //        {
        //            rCode = "0131",
        //            rCodeDesc = "System Error: " + ex.Message
        //        };
        //        return BadRequest(errorResponse);
        //    }
        //}

        #region API 7.0  查詢支票資料內容 銀行=> 電子支票平台

        /// <summary>
        /// API 7.0 向目標銀行發送查詢條件查詢支票資料內容。付款銀行網頁的請求
        /// </summary>
        /// <param name="reqUserUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(TxnECheckResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<TxnECheckResponse>> SendQryTxResult(ReqUserUnsignedData reqUserUnsignedData, string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                  TxnECheckResponse,
                  TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData>,
                  ECheck.Models.API07.ReqUserUnsignedData>(
                  reqUserUnsignedData,
                  "9990000",
                  txType,
                  SendQryTxResult1,
                  ct: ct);
        }
        private async Task<ActionResult<TxnECheckResponse>> SendQryTxResult1(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct)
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
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API07.ReqUserUnsignedData, Identity_DbContextOut, TxnECheckResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        /*unsignedDataPayload6_1*/request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: /*CancellationToken.None*/linkedCts.Token);
                     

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
                LogManager.GetCurrentClassLogger().Error(ex, "SendQryTxResult1 failed");
                txnECheckResponse.rCode = "A206";
                txnECheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(txnECheckResponse);
            }
        }

        #endregion API 7.0  查詢支票資料內容 銀行=> 電子支票平台
        #region API 8.0 帳號戶名查詢  銀行=> 電子支票平台
        /// <summary>
        /// API 8.0  帳號戶名查詢 (for網頁)(bank -> center)
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(HoldersCheckResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<HoldersCheckResponse>> SendEnquery([FromBody] ECheck.Models.API08.UserUnsignedData userUnsignedData, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                HoldersCheckResponse,
                HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData>,
                ECheck.Models.API08.UserUnsignedData>(
                userUnsignedData,
                "9990000",
                null,
                SendEnquery1,
                ct: ct);
        }

      /// <summary>
        /// 
        /// </summary>
        /// <param name="userSignedPayload"></param>
        /// <param name="unsignedDataPayload"></param>
        /// <param name="sig"></param>
        /// <returns></returns>
        private async Task<ActionResult<HoldersCheckResponse>> SendEnquery1(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct)
        {
            var holdersCheckResponse = CreateResponseFromRequest<HoldersCheckResponse>(request,
                "0000", "帳號戶名查詢");


            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/holdersCheck";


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
                    // TPayload must be the raw unsigned-data type (ECheck.Models.API08.UserUnsignedData), not
                    // HoldersCheckRequest<...> itself - SendPayloadXXSave1Async's "Request<T> overload" (the
                    // one this 4-arg-plus-named-args shape resolves to, since `request` here is already a
                    // pre-built Request<T> subtype) takes `Request<TPayload> request` as its 3rd parameter, so
                    // passing HoldersCheckRequest<UserUnsignedData> as TPayload made the compiler expect
                    // Request<HoldersCheckRequest<UserUnsignedData>> - a doubly-wrapped type `request` could
                    // never satisfy (CS1503). Every other call site in this file (API01/04/07/12/13) already
                    // uses the raw UserUnsignedData type here; this one just didn't match the convention.
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API08.UserUnsignedData,
                       Identity_DbContextOut, HoldersCheckResponse>
                          (
                          fullUrlOrRelativePath,
                          _context,
                          request/*unsignedDataPayload7_1*/,
                          userSignedSignature: null,
                          endrserSignature: null,
                          maxAttempts: 1,
                          ct: /*CancellationToken.None*/linkedCts.Token);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is HoldersCheckResponse createdData0)
                    {
                        holdersCheckResponse = createdData0;
                        //checkInfoTrace.acceptTxResult = holdersCheckResponse.checkStatus;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is HoldersCheckResponse okData)
                    {
                        holdersCheckResponse = okData;
                    }
                    else if (outgoingResult.Value is HoldersCheckResponse directData)
                    {
                        holdersCheckResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is HoldersCheckResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        holdersCheckResponse.rCode = badData.rCode;
                        holdersCheckResponse.rCodeDesc = badData.rCodeDesc;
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
                        holdersCheckResponse.rCode = "A306";
                        holdersCheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(holdersCheckResponse);
                    }
                    //checkInfoTrace.acceptTxResult = holdersCheckResponse.checkStatus;
                    return Ok(holdersCheckResponse);
                }
                else
                {
                    holdersCheckResponse.rCode = "A306";
                    holdersCheckResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(holdersCheckResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "SendEnquery1 failed");
                holdersCheckResponse.rCode = "A206";
                holdersCheckResponse.rCodeDesc = "訊息接收單位代號不存在或未啟用";
                return BadRequest(holdersCheckResponse);
               
            }
        }

        #endregion API 8.0

        #region API 11.0  提回通知  電子支票平台 => 銀行
        /// <summary>
        /// API 11.0 (來自票交所) 提回通知
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <remarks></remarks>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/paidInfoReq")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaidInfoReqResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult</*PaidInfoReqResponse*/Map.SignedDataMultiSignatureDto>> PaidCheck(Map.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            var outgoingResult = await ReceiveMessageWrapperAsync<
             PaidInfoReqResponse,
             PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>,
             ECheck.Models.API11.UserUnsignedData>(
             signedDataMultiSignatureDto,
            PaidCheck01,
            ct);
            return await ProcessActionResultJWT<PaidInfoReqResponse>(outgoingResult);

        }

        private async Task<ActionResult<PaidInfoReqResponse>> PaidCheck01(PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request, CancellationToken ct) // 退回
        {
            PaidInfoReqResponse paidInfoReqResponse = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            paidInfoReqResponse = CreateResponseFromRequest<PaidInfoReqResponse>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                // process the signedDataMsg
                //var sidnedData = signedDataMsg.signedData;
                //var payload = sidnedata?.payload ?? "";
                //payload = DecodeBase64UrlToString(payload);
                //SignedDataPayload7_1 payloadObj = JsonConvert.DeserializeObject<SignedDataPayload7_1>(payload);
                // extract the check info

                var payloadObj = request?.TransData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                ECheck.Models.API11.UserUnsignedData checkinfo = payloadObj/*.checkInfo9_1*/;

                // Do your processing with checkinfo here
                {
                        // read sftp data and save to DB

                        //public static async Task<(bool Success, string? Content, string ErrorCode, string? ErrorMessage)>
                        var logger = LogManager.GetCurrentClassLogger();
                        var (success, content, errorCode, errorMessage) =
                        await IssueControllerFtpHelpers.ReadStringFromSftpAsync(
                        payloadObj.paidInfoFTP, //_config["CenterSFTPServer"], //string host,
                        22, //int port,
                        _config["CenterSFTPUsername"], //string username,
                        _config["CenterSFTPPassword"], //string password,
                        payloadObj.paidInfoFile, //string remotePath,
                        logger, //Logger logger,
                        Encoding.UTF8,//Encoding ? encoding = null,
                        ct);


                        if (success)
                        {
                            logger.Info("下載成功，內容長度：{0}", content?.Length ?? 0);
                            //await ProcessContent(content);
                            try
                            {
                                var unsignedData10DB = _mapper.Map<UnsignedData10DB>(payloadObj);
                                unsignedData10DB.Id = 0;
                                unsignedData10DB.ReceiveDate = DateTimeOffset.UtcNow;
                                unsignedData10DB.content = content;
                                unsignedData10DB.ProcessStatus = "00"; // "Received";
                                _context.UnsignedData10DBs.Add(unsignedData10DB);
                                await _context.SaveChangesAsync(ct);

                                logger.Info("Successfully created bank information with ID {Id}", unsignedData10DB.Id);

                            }
                            catch (OperationCanceledException) when (ct.IsCancellationRequested)
                            {
                                throw;
                            }
                            catch (Exception ex)
                            {
                                LogManager.GetCurrentClassLogger().Error(ex, "PaidCheck01 failed");
                                logger.Error(ex, "處理下載內容時發生錯誤。");
                                paidInfoReqResponse.rCode = "0176";
                                paidInfoReqResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176") + ": Error processing content.";
                                return BadRequest(paidInfoReqResponse);
                            }
                        }
                        else
                        {
                            logger.Error("下載失敗：{0}", errorMessage);
                            paidInfoReqResponse.rCode = "0176";
                            paidInfoReqResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176") + ": " + errorMessage;
                            return BadRequest(paidInfoReqResponse);
                        }
                }
                var result = await callPlugin<PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData>> ("api/PlugIn/PaidInfoReq", request, ct);
                return Ok(paidInfoReqResponse);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "PaidCheck01 failed");
                paidInfoReqResponse.rCode = "0131";
                paidInfoReqResponse.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(paidInfoReqResponse);
            }

        }
        #endregion API 11.0  提回通知

        #region API 12.3  (銀行）開關機通知 銀行=> 電子支票平台
        /// <summary>
        /// 
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <param name="txType">01:通知，02:查詢 </param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(NoticeResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<NoticeResponse>> BankClose(ECheck.Models.API12.UserUnsignedData userUnsignedData,string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                NoticeResponse,
                NoticeRequest<ECheck.Models.API12.UserUnsignedData>,
                ECheck.Models.API12.UserUnsignedData>(
                userUnsignedData,
                "9990000",
                txType,
                BankClose1,
                ct: ct);
        }

        private async Task<ActionResult<NoticeResponse>> BankClose1(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct)
        {
            var noticeResponse = CreateResponseFromRequest<NoticeResponse>(request,
              "0000", "開關機通知");
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;
                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/notice";
                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //if (sig == null) sig = await _signedDataServiceWithDb.GetSignatureAsync(userSignedPayload, (await GetBankCredential()).Value, (await GetBankProtectedHeader()).Value);

                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, cts.Token);
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API12.UserUnsignedData, Identity_DbContextOut, NoticeResponse>(
                        fullUrlOrRelativePath,
                        _context,
                        request,
                        userSignedSignature: null,
                        endrserSignature: null,
                        maxAttempts: 1,
                        ct: /*CancellationToken.None*/linkedCts.Token);
                  

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is NoticeResponse createdData0)
                    {
                        noticeResponse = createdData0;
                        //checkInfoTrace.acceptTxResult = noticeResponse.checkStatus;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is NoticeResponse    okData)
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
                    //checkInfoTrace.acceptTxResult = noticeResponse.checkStatus;
                    return Ok(noticeResponse);
                }
                else
                {
                    noticeResponse.rCode = "A306";
                    noticeResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(noticeResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "BankClose1 failed");
                noticeResponse.rCode = "0363";
                noticeResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"    

                return BadRequest(noticeResponse);
            }
        }
        #endregion API 12.3


        #region API 13.0 查詢招標機關銀行代號及帳號  銀行 => 電子支票平台 
        /// <summary>
        /// API 13.0  查詢招標機關銀行代號及帳號 API 請求訊息內容  (bank to center)
        /// </summary>
        /// <param name="userUnsignedData"></param>
        /// <returns></returns>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GetPccUnitInfoResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        [HttpPost]
        public async Task<ActionResult<GetPccUnitInfoResponse>> GetPccUnitInfo([FromBody] ECheck.Models.API13.UserUnsignedData userUnsignedData, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                GetPccUnitInfoResponse,
                GetPccUnitInfoRequest<ECheck.Models.API13.UserUnsignedData>,
                ECheck.Models.API13.UserUnsignedData>(
                userUnsignedData,
                "9990000",
                null,
                GetPccUnitInfo1,
                ct: ct);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="userSignedPayload"></param>
        /// <param name="unsignedDataPayload"></param>
        /// <param name="sig"></param>
        /// <returns></returns>
        private async Task<ActionResult<GetPccUnitInfoResponse>> GetPccUnitInfo1(GetPccUnitInfoRequest<ECheck.Models.API13.UserUnsignedData> request, CancellationToken ct)
        {
            var getPccUnitInfoResponse = CreateResponseFromRequest<GetPccUnitInfoResponse>(request,
            "0000", "查詢招標機關銀行代號及帳號");
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == "9990000");
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7321";

                fullUrlOrRelativePath += "/ECHECK_API/V1/deposit/getPccUnitInfo";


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
                    var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API13.UserUnsignedData, Identity_DbContext, GetPccUnitInfoResponse>
                           (
                           fullUrlOrRelativePath,
                           _contextIn,
                           request/*unsignedDataPayload7_1*/,
                           userSignedSignature: null,
                           endrserSignature: null,
                           maxAttempts: 1,
                           ct: /*CancellationToken.None*/linkedCts.Token);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is GetPccUnitInfoResponse createdData0)
                    {
                        getPccUnitInfoResponse = createdData0;
                        //checkInfoTrace.acceptTxResult = getPccUnitInfoResponse.checkStatus;
                    }
                    else if (outgoingResult.Result is OkObjectResult ok && ok.Value is GetPccUnitInfoResponse okData)
                    {
                        getPccUnitInfoResponse = okData;
                    }
                    else if (outgoingResult.Value is GetPccUnitInfoResponse directData)
                    {
                        getPccUnitInfoResponse = directData;
                    }
                    else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is GetPccUnitInfoResponse badData)
                    {
                        // 失敗：400
                        var error = bad.Value;
                        getPccUnitInfoResponse.rCode = badData.rCode;
                        getPccUnitInfoResponse.rCodeDesc = badData.rCodeDesc;
                        return BadRequest(getPccUnitInfoResponse);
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
                        getPccUnitInfoResponse.rCode = "A306";
                        getPccUnitInfoResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                        return BadRequest(getPccUnitInfoResponse);
                    }
                    //checkInfoTrace.acceptTxResult = getPccUnitInfoResponse.checkStatus;
                    return Ok(getPccUnitInfoResponse);
                }
                else
                {
                    getPccUnitInfoResponse.rCode = "A306";
                    getPccUnitInfoResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                    return BadRequest(getPccUnitInfoResponse);
                }

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogManager.GetCurrentClassLogger().Error(ex, "GetPccUnitInfo1 failed");
                getPccUnitInfoResponse.rCode = "0363";
                getPccUnitInfoResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"    

                return BadRequest(getPccUnitInfoResponse);
            }
        }

        #endregion API 13.0


        #region 14.0x API 提回退票電子資料檔 訊息規格 銀行 => 電子支票平台 
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(NoticeResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // ⬅️ 加上這個
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Trace]
        public async Task<ActionResult<RetrieveReturnedResponse>> RetrieveReturned(ECheck.Models.API14x.UserUnsignedData userUnsignedData, string txType, CancellationToken ct = default)
        {
            return await SendMessageWrapperAsync<
                RetrieveReturnedResponse,
                RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData>,
                ECheck.Models.API14x.UserUnsignedData>(
                userUnsignedData,
                "9990000",
                txType,
                RetrieveReturned01,
                ct: ct);
        }


        private async Task<ActionResult<RetrieveReturnedResponse>> RetrieveReturned01(RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData> request, CancellationToken ct)
        {
            var retrieveReturnedResponse = CreateResponseFromRequest<RetrieveReturnedResponse>(request,
              "0000", "開關機通知");
            try
            {
            } catch (Exception ex)
            {

            }
            return retrieveReturnedResponse;
        }

        #endregion 14.0x API 提回退票電子資料檔 訊息規格 銀行 => 電子支票平台 

        #region API 14.0 八、提回退票電子資料檔 建檔與 SFTP 上傳（銀行自行組裝檔案內容後上傳）
        // 與上面 14.0x 的 RetrieveReturned/RetrieveReturned01（呼叫 SendMessageWrapperAsync 轉送「通知」訊息
        // 給電子支票平台）是兩個獨立步驟：這個端點只負責「依本行『退票』清單（ApiTestClient 畫面上
        // NIBankECheckPane 的「退票（ReturnedDetailRecords）」grid）組出八、提回退票電子資料檔內容，並上傳
        // 到 SFTP」；至於之後要不要接著呼叫 RetrieveReturned 去通知平台「檔案已經放好了，可以來讀」，是另一
        // 個還沒動的待辦（RetrieveReturned01 目前仍是 placeholder，見上面那個 region），不在這次改動範圍內 -
        // 這裡回應裡的 PaidInfoFTP/PaidInfoFile/PaidInfoFileTime/PaidInfoN/PaidInfoTotal 欄位刻意對應
        // ECheck.Models.API14x.UserUnsignedData 的同名欄位，方便銜接那個後續步驟時直接套用這裡算好的值。
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BuildRetrieveReturnedFileResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Trace]
        public async Task<ActionResult<BuildRetrieveReturnedFileResponse>> BuildRetrieveReturnedFile(
            [FromBody] BuildRetrieveReturnedFileRequest request)
        {
            var response = new BuildRetrieveReturnedFileResponse();
            try
            {
                if (request?.DetailRecords == null || request.DetailRecords.Count == 0)
                {
                    response.Success = false;
                    response.ErrorMessage = "退票明細筆數不可為 0。";
                    return BadRequest(response);
                }
                if (string.IsNullOrWhiteSpace(request.PaidBkCod) || request.PaidBkCod.Trim().Length != 7)
                {
                    response.Success = false;
                    response.ErrorMessage = "PaidBkCod（提回行代號）須為 7 碼。";
                    return BadRequest(response);
                }
                if (string.IsNullOrWhiteSpace(request.RhRorg) || request.RhRorg.Trim().Length != 9)
                {
                    response.Success = false;
                    response.ErrorMessage = "RhRorg（接收單位代號）須為 9 碼。";
                    return BadRequest(response);
                }

                var now = DateTime.Now;
                var tdate = now.ToString("yyyyMMdd");
                var ttime = now.ToString("HHmmss");

                var header = new RetrieveReturnedCheckControlHeaderRecord
                {
                    rhTdate = tdate,
                    rhTtime = ttime,
                    rhRorg = request.RhRorg.Trim(),
                    rhFiller = new string(' ', 41),
                };

                var sb = new StringBuilder();
                sb.Append(FixedWidthSerializer.Serialize<RetrieveReturnedCheckControlHeaderRecord>(header));

                long totalAmt = 0;
                foreach (var detail in request.DetailRecords)
                {
                    // rrFiller (1 碼) 沒有 [Required] - 保留 null 的話 FixedWidthSerializer 仍會用
                    // StringPadChar 補到該寬度，但明確填一個空白字元比較不會讓人誤以為漏填。
                    detail.rrFiller ??= " ";
                    sb.Append(FixedWidthSerializer.Serialize<RetrieveReturnedCheckDetailRecord>(detail));
                    totalAmt += detail.rrAmt;
                }

                var trailer = new RetrieveReturnedCheckControlTrailerRecord
                {
                    rtTdate = tdate,
                    rtRorg = request.RhRorg.Trim(),
                    rtTamount = request.DetailRecords.Count,
                    rtTamt = totalAmt,
                    rtFiller = new string(' ', 24),
                };
                sb.Append(FixedWidthSerializer.Serialize<RetrieveReturnedCheckControlTrailerRecord>(trailer));

                var payload = sb.ToString();

                // BUG FIX (2026-10-27): the caller (UD10AddProcessedButton_Click) now records this
                // payload into UnsignedData10DBProcessed.content as its own processing-history snapshot
                // (same convention as the sibling UD8AddProcessedButton_Click/
                // UnsignedData8DBRow.BuildPrsnClrgConfFileContent - content holds the actual assembled
                // file text, not just its filename), so it needs the real payload back, not only the
                // summary fields below.
                response.Content = payload;

                // 7 碼銀行代碼_RET001 - 跟 ECheck.Models.API14x.UserUnsignedData.paidInfoFile 的
                // [StringLength(14, 14)] 對得上（7 碼代號 + "_" + "RET001" = 14 碼），也跟
                // IssueController.PaidOneBank0 上傳「提回交換明細檔」（11.0 API）時用的
                // "{paidBkCod}_RET001" 命名慣例一致，這裡沿用同一套命名。
                var remoteFileName = $"{request.PaidBkCod.Trim()}_RET001";

                var logger = LogManager.GetCurrentClassLogger();
                var (success, errorCode, errorMsg) = await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: _config["CenterSFTPServer"],
                    port: 22,
                    username: _config["CenterSFTPUsername"],
                    password: _config["CenterSFTPPassword"],
                    remotePath: remoteFileName,
                    content: payload,
                    logger: logger,
                    // RetrieveReturnedCheckControlTrailerRecord.rtEof 已經是規格要求的字面 "EOF"，是控制
                    // 尾錄本身的一部分，已經序列化進上面的 payload 裡了 - 跟 IssueController.PaidOneBank0
                    // 上傳提回交換明細檔時同一道理，這裡傳 eof: ""，否則 UploadStringToSftpAsync 預設的
                    // eof="EOF" 會在檔案尾端多貼一個重複的 "EOF"。
                    eof: ""
                );

                response.Success = success;
                response.PaidInfoFile = remoteFileName;
                response.PaidInfoFTP = _config["CenterSFTPServer"];
                response.PaidInfoFileTime = now.ToString("yyyyMMddHHmmss");
                response.PaidInfoN = request.DetailRecords.Count.ToString();
                response.PaidInfoTotal = totalAmt.ToString();

                if (!success)
                {
                    response.ErrorMessage = $"SFTP 上傳失敗：{errorCode} {errorMsg}";
                    return StatusCode(StatusCodes.Status500InternalServerError, response);
                }

                logger.Info("八、提回退票電子資料檔上傳成功：{0}（{1} 筆，合計 {2}）", remoteFileName, request.DetailRecords.Count, totalAmt);
                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.ErrorMessage = "系統錯誤：" + ex.Message;
                return StatusCode(StatusCodes.Status500InternalServerError, response);
            }
        }
        #endregion API 14.0 八、提回退票電子資料檔 建檔與 SFTP 上傳
            }
    public class AddSignatureRequestOut
    {
        //public SignedDataMultiSignature<UserSignedPayload> SignedDataMultiSignature { get; set; }
        public Map.SignedDataMultiSignatureDto SignedDataMultiSignature { get; set; }
        public string CertThumbprint { get; set; }
        public System.Security.Cryptography.X509Certificates.StoreName StoreName { get; set; } = System.Security.Cryptography.X509Certificates.StoreName.My;
        public System.Security.Cryptography.X509Certificates.StoreLocation StoreLocation { get; set; } = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser;
        public bool Detached { get; set; } = true;
        public string DigestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
        public NIECheckCommon.Models.ProtectedHeader? ProtectedHeader0 { get; set; }
    }

    /// <summary>OutGoingController.BuildRetrieveReturnedFile 的請求 - 由呼叫端（ApiTestClient 的
    /// NIBankECheckPane.xaml.cs，UD10AddProcessedButton_Click）帶著單一 UnsignedData10DBRow 列的
    /// ReturnedDetailRecords（畫面上「退票」grid 裡累積的 RetrieveReturnedCheckDetailRecord 清單）呼叫。
    /// 刻意不經過 ECheck.Models.API14x.UserUnsignedData - 那個型別是給 RetrieveReturned/RetrieveReturned01
    /// 的跨服務「通知」訊息用的，欄位語意是整批匯總後的統計值，不是這裡要組裝進檔案的逐筆明細。</summary>
    public class BuildRetrieveReturnedFileRequest
    {
        /// <summary>提回行代號（7 碼）- 同時決定 SFTP 檔名（{PaidBkCod}_RET001）。</summary>
        public string PaidBkCod { get; set; } = string.Empty;

        /// <summary>控制首錄/尾錄的接收單位代號（RH-RORG / RT-RORG，9 碼）。
        /// RetrieveReturnedCheckControlHeaderRecord.rhRorg 的既有欄位說明寫的是「收件銀行自己的代碼」，
        /// 但那段文字看起來是從方向相反的檔案（電子支票平台 => 銀行）沿用過來的 - 這份「八、提回退票
        /// 電子資料檔」方向是銀行 => 電子支票平台，接收方應該是平台本身而不是某家銀行，實際語意待跟規格書
        /// 核對；這裡不代為猜測，維持「由呼叫端填入」。</summary>
        public string RhRorg { get; set; } = string.Empty;

        /// <summary>要寫入檔案的明細錄 - 每筆對應畫面上「退票」grid 裡的一筆
        /// RetrieveReturnedCheckDetailRecord（V4 規格書 P.206-207）。</summary>
        public List<RetrieveReturnedCheckDetailRecord> DetailRecords { get; set; } = new();
    }

    /// <summary>OutGoingController.BuildRetrieveReturnedFile 的回應。PaidInfoFTP/PaidInfoFile/
    /// PaidInfoFileTime/PaidInfoN/PaidInfoTotal 刻意對應 ECheck.Models.API14x.UserUnsignedData 的同名欄位，
    /// 方便之後要接著呼叫 RetrieveReturned 去通知平台「檔案已經放好了」時直接套用這裡算好的值 - 那個通知
    /// 呼叫本身還是待辦（RetrieveReturned01 目前仍是 placeholder），不在這次改動範圍內。</summary>
    public class BuildRetrieveReturnedFileResponse
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string PaidInfoFTP { get; set; } = string.Empty;
        public string PaidInfoFile { get; set; } = string.Empty;
        public string PaidInfoFileTime { get; set; } = string.Empty;
        public string PaidInfoN { get; set; } = string.Empty;
        public string PaidInfoTotal { get; set; } = string.Empty;

        // BUG FIX (2026-10-27): the actual assembled file text (control header + every detail record +
        // control trailer), set unconditionally once BuildRetrieveReturnedFile successfully builds it -
        // even when the SFTP upload itself then fails, so the caller can see what would have been sent.
        // Callers that want to record this as "the content that was actually written to SFTP" (e.g.
        // UD10AddProcessedButton_Click's UnsignedData10DBProcessed.content) must still check Success
        // first - this field alone does not mean the upload landed.
        public string? Content { get; set; }
    }

    
}

