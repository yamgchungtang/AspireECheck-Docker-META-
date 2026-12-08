//using AutoMapper;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using Newtonsoft.Json;
//using NIECheckCommon.Common;
//using NIECheckCommon.Models;

//csharp NIECheck\NIECheck\Controllers\IssueController.cs
using AutoMapper;
using Azure.Core;
using FluentFTP;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Build.Framework;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheck.Common;
using NIECheckCommon.Common;
using NIECheckCommon.Common.NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.OutputModels;
using NLog;
using Org.BouncyCastle.Asn1.Ocsp;
using Spire.Additions.Xps.Schema.Mc;
using System;
using System.ComponentModel.Design;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
//using System.Net.FtpClient; // 若使用第三方，可改；此範例使用 System.Net.FtpWebRequest
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading;
using static Org.BouncyCastle.Crypto.Engines.SM2Engine;
using static System.Runtime.InteropServices.JavaScript.JSType;

//using static Google.Protobuf.Collections.MapField<TKey, TValue>;

//using static Google.Protobuf.Collections.MapField<TKey, TValue>;
using Signature = NIECheckCommon.Models.Signature;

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
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper; // 新增
        private readonly ISignedDataHelper _helper;
        private readonly IYTBConfig _config/*_ytbConfig*/;
        private readonly INIDictionaryService _dictionaryService;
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
            IMapper mapper)
        {
            _context = context;
            _signedDataService = signedDataService;
            _signedDataServiceWithDb = signedDataServiceWithDb;
            _helper = helper;
            _config = config;
            _logger = logger;
            _dictionaryService = dictionaryService;
            _mapper = mapper;
        }

        #region templates

        private async Task<(bool Success, TResponse Response)> HandleMessageAsync<TMsg, TResponse, TDb>(
        TMsg message,
        Func<TMsg, CancellationToken, Task<ActionResult<TResponse>>> processFunc,
        Func<TMsg, TResponse> responseFactory,
        Func<TMsg, TDb> dbFactory,
        DbSet<TDb> dbSet, CancellationToken ct = default)
        where TResponse : SignedDataResponseMsgBase0
        where TDb : class
        {
            TResponse response = responseFactory(message);
            string fullClassName = message.GetType().FullName; // 取完整名稱（含命名空間）
            try
            {
                var dbEntry = dbFactory(message);
                if (dbEntry is SignedDataMsgDB signedDataMsgDB)
                {
                    signedDataMsgDB.RequestDateTime = DateTimeOffset.UtcNow;
                    signedDataMsgDB.msgCode = "Issue: " + fullClassName;
                    signedDataMsgDB.msgJsonRequest = JsonConvert.SerializeObject(message);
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
                        // fallback to a fresh response created by responseFactory
                        response = responseFactory(message) ?? throw new InvalidOperationException("responseFactory returned null.");
                        if (response is SignedDataResponseMsgBase0 errRespBase)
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


                //var result = await processFunc(message);

                //// 對 result.Value 做 null 檢查並使用 responseFactory 當作 fallback，必要時合併錯誤資訊
                ////var resultValue = result?.Value;
                //var resultValue = result?.Result;
                //if (resultValue == null)
                //{
                //    // fallback to a fresh response created by responseFactory
                //    response = responseFactory(message) ?? throw new InvalidOperationException("responseFactory returned null.");
                //    if (response is SignedDataResponseMsgBase0 errRespBase)
                //    {
                //        //errRespBase.rCode = "0131";
                //        //errRespBase.rCodeDesc = "Handler returned null result.Value.";

                //        var name = typeof(TResponse).FullName.ToString();
                //        errRespBase.rCode = "0363";
                //        errRespBase.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + " " + name ;

                //    }
                //}
                //else
                //{
                //    //response = resultValue.GetType().GetProperty("Value").;

                //    //var v1 = resultValue.GetType().GetProperty("Value").GetValue(resultValue);
                //    //if (v1 != null)
                //    //{
                //    //    var name = v1.GetType().GetProperty("name").GetValue(v1);
                //    //    if (name != null)
                //    //    {
                //    //        response.GetType().GetProperty("name").SetValue(response, name);
                //    //    }
                //    //}

                //    var v1 = resultValue.GetType().GetProperty("Value").GetValue(resultValue) as TResponse;
                //    response = JsonCloner.DeepCopy<TResponse>(v1);
                //}

                return (true, response);
            }
            catch (Exception ex)
            {
                // 如果發生例外，保證回傳一個非 null 的 response（使用 responseFactory 做 fallback）
                response ??= responseFactory(message) ?? throw new InvalidOperationException("responseFactory returned null in catch.");
                if (response is SignedDataResponseMsgBase0 errorResponse)
                {
                    var name = typeof(TResponse).FullName.ToString();
                    errorResponse.rCode = "0363";
                    errorResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0363") + " " + name + " " + ex.Message;
                }
                return (false, response);
            }
        }


        private async Task<bool> UpdateSignedDataResponseAsync<TResponse>(string txNo, TResponse response, CancellationToken ct = default)
        where TResponse : SignedDataResponseMsgBase0
        {
            try
            {
                _context.ChangeTracker.Clear();
                var signedDataMsgDB = _context.SignedDataMsgDBs.FirstOrDefault(x => x.txNo == txNo);
                if (signedDataMsgDB != null)
                {
                    signedDataMsgDB.ReplyDateTime = DateTimeOffset.UtcNow;
                    signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response);
                    await _context.SaveChangesAsync(ct);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> UpdateSignedDataResponse8Async<TResponse>(string seqNo, TResponse response, CancellationToken ct = default)
        where TResponse : SignedDataResponseMsgBase
        {
            try
            {
                _context.ChangeTracker.Clear();
                var signedDataMsgDB = _context.SignedDataMsgDBs.FirstOrDefault(x => x.seqNo== seqNo);
                if (signedDataMsgDB != null)
                {
                    signedDataMsgDB.ReplyDateTime = DateTimeOffset.UtcNow;
                    signedDataMsgDB.msgJsonReply = JsonConvert.SerializeObject(response);
                    await _context.SaveChangesAsync(ct);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }


        // Generic response factory for all incoming messages
        private TResponse CreateResponse<TResponse>(SignedDataMsg request, string rCode = "0000", string rCodeDesc = "Success")
            where TResponse : SignedDataResponseMsgBase0, new()
        {
            var resp = new TResponse
            {
                sourceID = request.destID,
                destID = request.sourceID,
                time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                //seqNo = "0001",
                rCode = rCode,
                rCodeDesc = rCodeDesc
            };

            // If TResponse has a writable txNo property, set it from request.txNo
            var txProp = typeof(TResponse).GetProperty("txNo");
            if (txProp != null && txProp.CanWrite)
            {
                txProp.SetValue(resp, request?.txNo);
            }

            return resp;
        }

        //private TResponse CreateResponse<TResponse, TRequest>(TRequest request, string rCode = "0000", string rCodeDesc = "Success")
        //where TResponse : SignedDataResponseMsgBase0, new()
        //where TRequest : SignedDataMsgBase0, new()
        //{
        //    var resp = new TResponse();
        //    //{
        //    //    sourceID = request.destID,
        //    //    destID = request.sourceID,
        //    //    time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
        //    //    //seqNo = "0001",
        //    //    rCode = rCode,
        //    //    rCodeDesc = rCodeDesc
        //    //}
        //    //;

        //    _mapper.Map(request, resp);
        //    resp.sourceID = request.destID;
        //    resp.destID = request.sourceID;
        //    resp.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

        //    // If TResponse has a writable txNo property, set it from request.txNo
        //    var txProp = typeof(TResponse).GetProperty("txNo");
        //    var txPropReq = typeof(TRequest).GetProperty("txNo");
        //    if (txProp != null && txProp.CanWrite && txPropReq != null)
        //    {
        //        txProp.SetValue(resp, /*request?.txNo*/txPropReq.GetValue().ToString());
        //    }

        //    return resp;
        //}
        private TResponse CreateResponse<TResponse, TRequest>(TRequest request, string rCode = "0000", string rCodeDesc = "Success")
        where TResponse : SignedDataResponseMsgBase0, new()
        where TRequest : SignedDataMsgBase0
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            // 建立回應物件並以 AutoMapper 複製必要欄位（不會覆寫我們接下來要設定的 header）
            var resp = new TResponse();
            _mapper.Map(request, resp);

            // 設定標準 header 與回應碼
            resp.sourceID = request.destID;
            resp.destID = request.sourceID;
            resp.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
            resp.rCode = rCode;
            resp.rCodeDesc = rCodeDesc;

            // 安全地從 request 複製 txNo（若兩端都有此屬性且 request 中不為 null）
            var txPropResp = typeof(TResponse).GetProperty("txNo");
            var txPropReq = typeof(TRequest).GetProperty("txNo");
            if (txPropResp != null && txPropResp.CanWrite && txPropReq != null)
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
            where TResponse : SignedDataResponseMsgBase0, new()
        {
            return CreateResponse<TResponse>(request, rCode, rCodeDesc);
        }

        // 新增：允許以反射從任意 request 建立回應（用於 Request<T> 這類不是 SignedDataMsgBase0 的情況）
        private TResponse CreateResponseFromRequest<TResponse>(object requestObj, string rCode = "0000", string rCodeDesc = "Success")
            where TResponse : SignedDataResponseMsgBase0, new()
        {
            var resp = new TResponse();

            // 預設 header
            resp.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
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

        // 泛型 helper：local response 也為泛型 (TLocalResponse)
        private async Task<TRemote?> SendRemoteAndUpdateLocalResponseAsync<T, TRemote, TLocalResponse>(
            DbContext db,
            string url,
            Request<T> requestMsg,
            TLocalResponse localResponse,
            CancellationToken ct = default)
            where T : class
            where TRemote : SignedDataResponseMsgBase0
            where TLocalResponse : SignedDataResponseMsgBase0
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
                    .PostToUrlAndLogAsync<T, TRemote>(db, url, requestMsg,null,null, AccessToken, ct)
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

        // 便利 wrapper：接受 concrete SignedDataResponseMsg，保留向後相容
        //private async Task<TRemote?> SendRemoteAndUpdateLocalResponseWithSignedDataResponseAsync<TRequest, TRemote>(
        //    DbContext db,
        //    string url,
        //    TRequest requestMsg,
        //    SignedDataResponseMsg localResponse,
        //    CancellationToken ct = default)
        //    where TRequest : SignedDataMsgBase0
        //    where TRemote : SignedDataResponseMsgBase0
        //{
        //    return await SendRemoteAndUpdateLocalResponseAsync<TRequest, TRemote, SignedDataResponseMsg>(
        //        db, url, requestMsg, localResponse, ct).ConfigureAwait(false);
        //}

        private async Task<TRemote?> SendRemoteAndUpdateLocalResponseWithSignedDataResponseAsync<T, TRemote>(
        DbContext db,
        string url,
        Request<T> requestMsg,
        SignedDataResponseMsgBase0 localResponse,
        CancellationToken ct = default)
        where T : class
        where TRemote : SignedDataResponseMsgBase0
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
                var remote = await SendRemoteAndUpdateLocalResponseAsync<T, TRemote, SignedDataResponseMsgBase0>(
                    db, url, requestMsg, localResponse, ct).ConfigureAwait(false);

                if (remote == null)
                {
                    // localResponse 已在 helper 中設置錯誤碼/訊息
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

        #endregion templates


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

            NIECheckCommon.Models.ProtectedHeader protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res);

            return Ok(protectedHeader);
        }
        #endregion bankcredential


        #region FTP


        private async Task<bool> UploadStringToFtpAsync(string ftpFullPath, string content, string? username = null, string? password = null, byte eof = 0x1A, bool useBinary = true, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ftpFullPath)) throw new ArgumentException("ftpFullPath required", nameof(ftpFullPath));

            var contentBytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
            var eofBytes = new byte[] { eof };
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
        private async Task<bool> UploadStringToHttpAsync(string url, string content, string? username = null, string? password = null, string eof = "\x1A", CancellationToken ct = default)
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
            byte eof = 0x1A,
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
            var all = new byte[contentBytes.Length + 1];
            Buffer.BlockCopy(contentBytes, 0, all, 0, contentBytes.Length);
            all[contentBytes.Length] = eof;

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

        #region 0.0 API
        /// <summary>
        /// (來自銀行) API 0.0  帳號戶名查 
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/holdersCheck00")]
        [CaptureRawJson]
        //public async Task<ActionResult<SignedDataResponseMsg0>> EnqueryPayee(SignedDataMultiSignatureDto<object> signedDataMultiSignatureDto)
        private async Task<ActionResult<SignedDataResponseMsg0>> EnqueryPayee(SignedDataMultiSignatureDto<Request<UnsignedDataPayload0>> signedDataMultiSignatureDto, CancellationToken ct = default)
        //public async Task<ActionResult<SignedDataResponseMsg0>> EnqueryPayee([FromBody]object signedDataMultiSignatureDto)
        {
            if (!ModelState.IsValid)
            {
                _logger.Error("EnqueryPayee: ModelState invalid. Errors: {0}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                var errorResponse = CreateResponseFromRequest<SignedDataResponseMsg0>(signedDataMultiSignatureDto ?? new object(),
                    "0110", "Invalid model binding");
                return BadRequest(errorResponse);
            }


            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<MyPayload>>>(signedDataMultiSignatureDto);
            var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload0>>>(signedDataMultiSignatureDto);

            // processFunc 接受 Request<UnsignedDataPayload2_1> 並回傳對應的 Task<ActionResult<...>>
            Func<Request<UnsignedDataPayload0>, CancellationToken, Task<ActionResult<SignedDataResponseMsg0>>> processFunc = (req, token) => EnqueryPayee01(req, token);

            // 取得 payload（若 payload 為 null 則回傳 400）
            var request = signedDataMultiSignature?.payload;
            if (request == null)
            {
                var err = CreateResponseFromRequest<SignedData2_1ResponseMsg>(signedDataMultiSignature ?? new object(), "0120", "Missing payload");
                return BadRequest(err);
            }

            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload0>, SignedDataResponseMsg0, SignedDataMsgDB>(
                request,
                processFunc,
                msg => JsonCloner.DeepClone<Request<UnsignedDataPayload0>, SignedDataResponseMsg0>(msg),
                msg => JsonCloner.DeepClone<Request<UnsignedDataPayload0>, SignedDataMsgDB>(msg),
                _context.SignedDataMsgDBs, ct);

           

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedDataResponseMsg0>(request.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }
        private async Task<ActionResult<SignedDataResponseMsg0>> EnqueryPayee01(Request<UnsignedDataPayload0> request, CancellationToken ct = default) // 退回
        {
            SignedDataResponseMsg0 signedDataResponseMsg0 = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            signedDataResponseMsg0 = CreateResponseFromRequest<SignedDataResponseMsg0>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                // 透過 AutoMapper 取得需要的型別（若 profile 有設定），或直接存取 payloadObj.checkInfo
                var checkinfo = payloadObj; // _mapper.Map<CheckInfo2_1>(payloadObj.checkInfo);

                // pass to InGoing controller
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();
                try
                {
                    //Request<UnsignedDataPayload0> request2 = new Request<UnsignedDataPayload0>
                    //{
                    //    sourceID = "9990250",
                    //    destID = request.userUnsignedData.payeeBkCod,//request.destID,
                    //    txNo = request.txNo,
                    //    txType = /*request.txType*/"01",
                    //    flagType = request.flagType,
                    //    userUnsignedData = request.userUnsignedData
                    //}; //
                    //SignedDataMultiSignatureDto<Request<UnsignedDataPayload0>> signedDataMultiSignatureDto = new();
                    //signedDataMultiSignatureDto.payload = request2;


                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.transData.userUnsignedData.payeeBkCod, ct);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/holdersCheck_InGoing";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        //var outgoingResult = await _helper.SendPayloadXXSave1Async<Request<UnsignedDataPayload0>, Identity_DbContext, SignedDataResponseMsg0>
                        //    (fullUrlOrRelativePath,
                        //    _context,
                        //    request2,
                        //    userSignedSignature: null,
                        //    endrserSignature: null,
                        //    ct: ct);

                        var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload0, Identity_DbContext, SignedDataResponseMsg0>
                           (fullUrlOrRelativePath,
                           _context,
                           /*request2*/payloadObj,
                           userSignedSignature: null,
                           endrserSignature: null,
                           ct: ct);


                        var vv = outgoingResult.Result;

                        signedDataResponseMsg0 = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedDataResponseMsg0;



                        //signedDataResponseMsg0 = outgoingResult.Result/*.Value*/;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                            {
                                rCode = "0123",
                                rCodeDesc = "System Error: Call destination bank failed."
                            };
                            return BadRequest(errorResponse);
                        }
                        
                    }
                    else
                    {
                        SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                        {
                            rCode = "0124",
                            rCodeDesc = "System Error: Destination bank URL not found."
                        };
                        return BadRequest(errorResponse);
                    }

                }
                catch (Exception ex)
                {
                    SignedDataResponseMsg0 errorResponse = new SignedDataResponseMsg0
                    {
                        rCode = "0125",
                        rCodeDesc = "System Error: Destination bank URL not found."
                    };
                    return BadRequest(errorResponse);
                }

                return Ok(signedDataResponseMsg0);
            }
            catch (Exception ex)
            {
                signedDataResponseMsg0.rCode = "0131";
                signedDataResponseMsg0.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg0);
            }
        }
        #endregion 0.0 API


        #region 1.0 API
        /// <summary>
        /// (來自銀行) 1.0 API 接收支票相關交易的簽章資料，依據交易類型（簽發、背書、轉存）進行處理，並回傳處理結果。
        /// </summary>
        /// <param name="signedDataMsg">包含簽章資料的請求物件。</param>
        /// <returns>處理結果的 <see cref="SignedDataResponseMsg"/>。</returns>
        [HttpPost("/ECHECK_API/V1/transfer/depECheck")]
        public async Task<ActionResult<SignedDataResponseMsg>> DepECheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload1_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload1_1>>();
            if (signedDataMultiSignature.payload.txType == "01") return await SendCheck(signedDataMultiSignatureDto, ct);
            if (signedDataMultiSignature.payload.txType == "02") return await EndorseCheck(signedDataMultiSignatureDto, ct);
            SignedDataResponseMsg response = new();
            var signedDataResponseMsg = CreateResponseFromRequest<SignedDataResponseMsg>(signedDataMultiSignature.payload,
               /*string rCode =*/"0132", /*string rCodeDesc =*/ TransactionStatusCodes.GetDescription("0132"));
            return signedDataResponseMsg;
        }

       // public async Task<ActionResult<SignedDataResponseMsg>> SendCheck(SignedDataMultiSignatureDto<Request<SignedDataPayload>> signedDataMultiSignatureDto)
        private async Task<ActionResult<SignedDataResponseMsg>> SendCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            SignedDataMultiSignature<Request<UnsignedDataPayload1_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload1_1>>();
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<MyPayload>>>(signedDataMultiSignatureDto);
           // var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload>>>(signedDataMultiSignatureDto);

            string signature = "";

            if(signedDataMultiSignature.signatures.Count() >0)
            {
                signature = signedDataMultiSignature.ToBase64<Signature>(signedDataMultiSignature.signatures[0]);
            }
            Func<Request<UnsignedDataPayload1_1>, CancellationToken, Task<ActionResult<SignedDataResponseMsg>>> processFunc = (signedDataMsg, token) =>
            {
                return signedDataMsg.txType switch
                {
                    "01" => UsrSigndCheck(signedDataMultiSignature.payload, signature, token),
                    //"02" => EndorseSignedCheck(signedDataMultiSignature.payload, signature),
                    "03" => Task.FromResult<ActionResult<SignedDataResponseMsg>>(Ok(new SignedDataResponseMsg
                    {
                        sourceID = signedDataMsg.destID,
                        destID = signedDataMsg.sourceID,
                        txNo = signedDataMsg.txNo,
                        time = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"),
                        seqNo = "0001",
                        rCode = "0000",
                        rCodeDesc = "Success"
                    })),
                    _ => Task.FromResult<ActionResult<SignedDataResponseMsg>>(Ok(new SignedDataResponseMsg
                    {
                        rCode = "9999",
                        rCodeDesc = "Unknown txType"
                    }))
                };
            };

            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload1_1>, SignedDataResponseMsg, SignedDataMsgDB>(
             signedDataMultiSignature.payload,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload1_1>, SignedDataResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload1_1>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);

            //if (!success) return BadRequest(response);

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedDataResponseMsg>(signedDataMultiSignature.payload.txNo, response, ct);
            if (!success) return BadRequest(response);

            //if (!updateSuccess)
            //{
            //    response.rCode = "0131";
            //    response.rCodeDesc = "System Error: Failed to update response in DB.";
            //    return BadRequest(response);
            //}

            return Ok(response);
        }

        //   票據狀態 "01": issue pending confirm  "02": endorse pending confirm "03": confirmed normal  04: to be paid 05: paid  06: alter pending confirm 03_01...

        private async Task<ActionResult<SignedDataResponseMsg>> UsrSigndCheck(Request<UnsignedDataPayload1_1> request, string signature, CancellationToken ct = default)
        {
            //SignedDataResponseMsg signedDataResponseMsg = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            var signedDataResponseMsg = CreateResponseFromRequest<SignedDataResponseMsg>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


            //var signedDataResponseMsg = JsonCloner.DeepClone<Request<SignedDataPayload>, SignedDataResponseMsg>(request);
            signedDataResponseMsg.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
            signedDataResponseMsg.seqNo = "0001";
            signedDataResponseMsg.rCode = "0000";
            signedDataResponseMsg.rCodeDesc = "Success";

            try
            {
                //if (request?.transData.userSignedSignature == null)
                if (false)  // disable temparary for debogging
                {
                    signedDataResponseMsg.rCode = "0120";
                    signedDataResponseMsg.rCodeDesc = "Invalid request: missing signedData.";
                    return BadRequest(signedDataResponseMsg);
                }
                if (request?.txType != "01")
                {
                    signedDataResponseMsg.rCode = "0121";
                    signedDataResponseMsg.rCodeDesc = "txType != 01.";
                    return BadRequest(signedDataResponseMsg);
                }

                //var payload = signedDataMsg.signedData.payload ?? string.Empty;
                //var SignedDataPayload = JsonConvert.DeserializeObject<SignedDataPayload>(payload);
                //var payloadEncoded = signedDataMsg.signedData?.payload ?? string.Empty;
                var payloadJson = DecodeBase64UrlToString(request.transData.userSignedSignature);

                SignedDataMultiSignatureDto signedDataMultiSignatureDto = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(payloadJson);

                SignedDataMultiSignature<UserSignedPayload> signedDataMultiSignature= signedDataMultiSignatureDto.ToGeneric < UserSignedPayload >();


               // SignedDataMultiSignature<UserSignedPayload> signedDataMultiSignature = JsonConvert.DeserializeObject<SignedDataMultiSignature<UserSignedPayload>>(payloadJson);

                if (signedDataMultiSignature == null)
                {
                    signedDataResponseMsg.rCode = "0120";
                    signedDataResponseMsg.rCodeDesc = "Invalid payload, SignedDataPayload=null.";
                    return BadRequest(signedDataResponseMsg);
                }
                if (signedDataMultiSignature.payload == null)
                {
                    signedDataResponseMsg.rCode = "0121";
                    signedDataResponseMsg.rCodeDesc = "Invalid payload,userSignedPayload = null.";
                    return BadRequest(signedDataResponseMsg);
                }

                UserSignedPayload payloadObj = signedDataMultiSignature.payload; //SignedDataPayload.userSignedPayload;
                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckInfoDBs
                    .CountAsync(c => c.checkNo == payloadObj.checkNo
                                 && payloadObj.payingBkCod == c.payingBkCod
                                 && payloadObj.drwrAcctNo == c.drwrAcctNo, ct);

                if (duplicateCount > 0)
                {
                    signedDataResponseMsg.rCode = "0122";
                    signedDataResponseMsg.rCodeDesc = "Duplicate Check No.";
                    return BadRequest(signedDataResponseMsg);
                }


                //// 配置對應
                //CreateMap<UnsignedDataPayload, CheckInfoDB>()
                //    .ForMember(s => s.RowRevision, opt => opt.Ignore())
                //    .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

                //CreateMap<ProofDB, Proof>()
                //    .ReverseMap()
                //    .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));


                CheckInfoDB checkInfoDB = new CheckInfoDB();
                {
                    //checkInfoDB = _mapper.Map<CheckInfoDB>(request.transData.userUnsignedData/*.checkInfo*/);
                    //UserSignedPayload1_1 userSignedPayload1_1 = request.transData.ToSignedLoad();
                    //_mapper.Map<UserSignedPayload1_1, CheckInfoDB>(userSignedPayload1_1, checkInfoDB);

                   
                    //checkInfoDB.bankSigValue = signature.Length > 344 ? signature.Substring(0, 344) : signature; // signedDataMsg.signedData.signature;
                    //checkInfoDB.bankSigValue = checkInfoDB.bankSigValue.Length <= 0 ? checkInfoDB.bankSigValue = "N/A" : checkInfoDB.bankSigValue;
                    //checkInfoDB.IssueDate = DateTimeOffset.Now;

                    //checkInfoDB.userSigValue = request.transData.userSignedSignature;
                    //checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length > 344 ? checkInfoDB.userSigValue.Substring(0, 344) : checkInfoDB.userSigValue;
                    //checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length <= 0 ? checkInfoDB.userSigValue = "N/A" : checkInfoDB.userSigValue;

                    checkInfoDB = _mapper.Map<CheckInfoDB>(request.transData.userUnsignedData/*.checkInfo*/);
                    UserSignedPayload1_1 userSignedPayload1_1 = request.transData.ToSignedLoad();
                    _mapper.Map<UserSignedPayload1_1, CheckInfoDB>(userSignedPayload1_1, checkInfoDB);
                    checkInfoDB.userSigValue = request.transData.userSignedSignature;
                    checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length > 344 ? checkInfoDB.userSigValue.Substring(0, 344) : checkInfoDB.userSigValue;
                    checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length <= 0 ? checkInfoDB.userSigValue = "N/A" : checkInfoDB.userSigValue;


                    checkInfoDB.IssueDate = DateTimeOffset.Now;
                    checkInfoDB.txType1_1 = "01"; //01:簽發支票
                    checkInfoDB.txType3_1 = "00"; //00: n / a
                    checkInfoDB.checkstatus = "N/A";
                    checkInfoDB.checkstatus3 = "01"; //"01" send pending confirm

                }



                // Persist check info, status pending
                /*JsonCloner.DeepClone<UserSignedPayload, CheckInfoDB>(payloadObj);*/

                //_mapper.Map<UserSignedPayload, CheckInfoDB>(payloadObj, checkInfoDB);
                //_mapper.Map<UnsignedDataPayload1DTO, CheckInfoDB>(request.transData.userUnsignedData.checkInfo, checkInfoDB);
                //_mapper.Map<UnsignedDataPayload1_1, CheckInfoDB>(request.transData.userUnsignedData, checkInfoDB);
                // 手動處理 userUnsignedData 的 List
                //if (request.transData.userUnsignedData.Bonds != null)
                //{
                //    checkInfoDB.Bonds = _mapper.Map<List<BondDB>>(
                //        request.transData.userUnsignedData.Bonds);
                //}

                //if (request.transData.userUnsignedData.ProofAttach != null)
                //{
                //    checkInfoDB.ProofAttach = _mapper.Map<List<ProofAttachDB>>(
                //        request.transData.userUnsignedData.ProofAttach);
                //}

                // 或者使用累積對應但指定特定屬性
                //_mapper.Map(request.transData.userUnsignedData, checkInfoDB,
                //    opt => opt.BeforeMap((src, dest) =>
                //    {
                //        // 保留已存在的 Proofs
                //        var existingProofs = dest.listProofDB;
                //        var existingBonds = dest.listBondDB;
                //        // 對應完成後恢復
                //    }));

                checkInfoDB.Id = 0;
                checkInfoDB.RowRevision = null;

                //checkInfoDB.txType1_1 = "01"; // 簽發
                checkInfoDB.bankSigValue = signature.Length> 344? signature.Substring(0,344): signature; // signedDataMsg.signedData.signature;
                checkInfoDB.bankSigValue = checkInfoDB.bankSigValue.Length <= 0 ? checkInfoDB.bankSigValue = "N/A" : checkInfoDB.bankSigValue;
                checkInfoDB.IssueDate = DateTimeOffset.Now;

                //checkInfoDB.checkstatus = "01"; // pending confirm
                //checkInfoDB.comment = request.transData.userUnsignedData.comment;
                //checkInfoDB.userSigValue = request.transData.userSignedSignature;
                //checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length > 344 ? checkInfoDB.userSigValue.Substring(0, 344) : checkInfoDB.userSigValue;
                //checkInfoDB.userSigValue = checkInfoDB.userSigValue.Length <= 0 ? checkInfoDB.userSigValue = "N/A" : checkInfoDB.userSigValue; 
                
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();

                UnsignedDataPayload2_1 unsignedDataPayload2_1 = new();
                unsignedDataPayload2_1.checkInfo = _mapper.Map</*UnsignedDataPayload2_1*/CheckInfo>(checkInfoDB);

                unsignedDataPayload2_1 = _mapper.Map<UnsignedDataPayload2_1>(checkInfoDB);

                //_mapper.Map<CheckInfoDB,UnsignedDataPayload2_1>(checkInfoDB, unsignedDataPayload2_1);


               
                //unsignedDataPayload2_1.checkInfo.endorsement =
                //    _mapper.Map<List<Endorsement>>(checkInfoDB.listEndorsementDB ?? new List<EndorsementDB>());

                //var signedDataPayload2_1 = new SignedDataPayload2_1
                //{
                //    unsignedDataPayload2_1 = unsignedDataPayload2_1
                //};

                SignedData2_1ResponseMsg signedData2_1ResponseMsg;
                try
                {
                    Request<UnsignedDataPayload2_1> request2 = new Request<UnsignedDataPayload2_1>
                    {
                        sourceID = "9990250",
                        destID = checkInfoDB.payeeBkCod,//request.destID,
                        txNo = request.txNo,
                        txType = /*request.txType*/"01",
                        flagType = request.flagType,
                    };

                    unsignedDataPayload2_1.checkInfo.userSigValue = unsignedDataPayload2_1.checkInfo.userSigValue.Substring(0,344);

                    request2.transData.userUnsignedData = unsignedDataPayload2_1;
                    //SignedDataMultiSignatureDto<Request<UnsignedDataPayload2_1>> signedDataMultiSignatureDto = new();
                    //signedDataMultiSignatureDto.payload = request2;


                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDB.payeeBkCod, ct);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    fullUrlOrRelativePath += "/ECHECK_API/V1/transfer/depAccount";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload2_1, Identity_DbContext, SignedData2_1ResponseMsg>
                            (fullUrlOrRelativePath,
                            _context,
                            /*unsignedDataPayload2_1*/request2,
                            userSignedSignature: null,
                            endrserSignature: null,
                            ct: ct);

                        //signedData2_1ResponseMsg = outgoingResult.Value;
                        var vv = outgoingResult.Result;
                        signedData2_1ResponseMsg = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedData2_1ResponseMsg;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                            {
                                rCode = "0123",
                                rCodeDesc = "System Error: Call destination bank failed."
                            };
                            return BadRequest(errorResponse);
                        }

                        if (signedData2_1ResponseMsg != null && signedData2_1ResponseMsg.rCode == "0000")
                        checkInfoDB.checkstatus = "03"; // confirmed normal
                    }
                    else
                    {
                        SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                        {
                            rCode = "0124",
                            rCodeDesc = "System Error: Destination bank URL not found."
                        };
                        return BadRequest(errorResponse);
                    }

                }
                catch (Exception ex)
                {
                    SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                    {
                        rCode = "0125",
                        rCodeDesc = "System Error: Destination bank URL not found."
                    };
                    return BadRequest(errorResponse);
                }

                checkInfoDB.checkstatus3 = "03"; // confirmed normal
                checkInfoDB.checkstatus = "存入託收"; // "03";
                _context.CheckInfoDBs.Add(checkInfoDB);
                await _context.SaveChangesAsync(ct);
                return Ok(signedDataResponseMsg);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                signedDataResponseMsg.rCode = "0126";
                signedDataResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg);

            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0127";
                signedDataResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg);
            }
        }

        private async Task<ActionResult<SignedDataResponseMsg>> EndorseCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            SignedDataMultiSignature<Request<UnsignedDataPayload1_2>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload1_2>>();
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<MyPayload>>>(signedDataMultiSignatureDto);
            // var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload>>>(signedDataMultiSignatureDto);

            string signature = signedDataMultiSignature.ToBase64<Signature>(signedDataMultiSignature.signatures[0]);



            Func<Request<UnsignedDataPayload1_2>, CancellationToken, Task<ActionResult<SignedDataResponseMsg>>> processFunc = (signedDataMsg, token) =>
            {
                return signedDataMsg.txType switch
                {
                    //"01" => UsrSigndCheck(signedDataMultiSignature.payload, signature),
                    "02" => EndorseSignedCheck(signedDataMultiSignature.payload, signature, token),
                    "03" => Task.FromResult<ActionResult<SignedDataResponseMsg>>(Ok(new SignedDataResponseMsg
                    {
                        sourceID = signedDataMsg.destID,
                        destID = signedDataMsg.sourceID,
                        txNo = signedDataMsg.txNo,
                        time = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"),
                        seqNo = "0001",
                        rCode = "0000",
                        rCodeDesc = "Success"
                    })),
                    _ => Task.FromResult<ActionResult<SignedDataResponseMsg>>(Ok(new SignedDataResponseMsg
                    {
                        rCode = "9999",
                        rCodeDesc = "Unknown txType"
                    }))
                };
            };

            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload1_2>, SignedDataResponseMsg, SignedDataMsgDB>(
             signedDataMultiSignature.payload,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload1_2>, SignedDataResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload1_2>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);


            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedDataResponseMsg>(signedDataMultiSignature.payload.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }

        private async Task<ActionResult<SignedDataResponseMsg>> EndorseSignedCheck(Request<UnsignedDataPayload1_2> request, string signature, CancellationToken ct = default)
        {
            //SignedDataResponseMsg signedDataResponseMsg = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            var signedDataResponseMsg = CreateResponseFromRequest<SignedDataResponseMsg>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


            //var signedDataResponseMsg = JsonCloner.DeepClone<Request<SignedDataPayload>, SignedDataResponseMsg>(request);
            signedDataResponseMsg.time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
            signedDataResponseMsg.seqNo = "0001";
            signedDataResponseMsg.rCode = "0000";
            signedDataResponseMsg.rCodeDesc = "Success";

            try
            {
                if (request?.transData.endrserSignature == null)
                {
                    signedDataResponseMsg.rCode = "0120";
                    signedDataResponseMsg.rCodeDesc = "Invalid request: missing signedData.";
                    return BadRequest(signedDataResponseMsg);
                }
                var payloadJson = DecodeBase64UrlToString(request.transData.endrserSignature);
                SignedDataMultiSignature<EndrserSignedPayload> signedDataMultiSignature = JsonConvert.DeserializeObject<SignedDataMultiSignature<EndrserSignedPayload>>(payloadJson);

                if (signedDataMultiSignature == null)
                {
                    signedDataResponseMsg.rCode = "0120";
                    signedDataResponseMsg.rCodeDesc = "Invalid payload, SignedDataPayload=null.";
                    return BadRequest(signedDataResponseMsg);
                }
                if (signedDataMultiSignature.payload == null)
                {
                    signedDataResponseMsg.rCode = "0121";
                    signedDataResponseMsg.rCodeDesc = "Invalid payload,endrserSignedPayload = null.";
                    return BadRequest(signedDataResponseMsg);
                }

                EndrserSignedPayload payloadObj = signedDataMultiSignature.payload; //SignedDataPayload.userSignedPayload;
                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckInfoDBs
                    .CountAsync(c => c.checkNo == payloadObj.checkNo
                                 && payloadObj.payingBkCod == c.payingBkCod
                                 && payloadObj.drwrAcctNo == c.drwrAcctNo, ct);

                if (duplicateCount <= 0)
                {
                    signedDataResponseMsg.rCode = "0122";
                    signedDataResponseMsg.rCodeDesc = "Check No. not existed";
                    return BadRequest(signedDataResponseMsg);
                }


                // get existing check info

                var checkInfoDBExisted = await _context.CheckInfoDBs
                    .Include(c => c.listEndorsementDB)
                    .Include(c => c.listEndorsementExtendedDB)
                    .FirstAsync(c => c.checkNo == payloadObj.checkNo
                                 && payloadObj.checkD == c.checkD
                                 && payloadObj.currCod == c.currCod
                                 && payloadObj.amt == c.amt
                                 && payloadObj.payingBkCod == c.payingBkCod
                                 && payloadObj.checkType == c.checkType
                                 && payloadObj.drwrAcctNo == c.drwrAcctNo
                                 , ct);

                if(checkInfoDBExisted.checkstatus != "01" && checkInfoDBExisted.checkstatus != "02")
                {
                    signedDataResponseMsg.rCode = "0123";
                    signedDataResponseMsg.rCodeDesc = "Check status invalid for endorsement.";
                    return BadRequest(signedDataResponseMsg);
                }



                CheckInfoDB checkInfoDBNew = JsonCloner.DeepCopy<CheckInfoDB>(checkInfoDBExisted);


                if (request?.txType == "02")
                {
                    EndorsementDB endorsementDB = new EndorsementDB();
                    if (checkInfoDBExisted.listEndorsementDB.Count() == 0) endorsementDB.endorser = checkInfoDBExisted.payeeIdNo;
                    else endorsementDB.endorser = checkInfoDBExisted.endorser;

                    if (checkInfoDBExisted.payeeNo == "01")
                        endorsementDB.enendorsID = checkInfoDBExisted.payeeIdNo;
                    else endorsementDB.enendorsID = "";

                    endorsementDB.endorseBank = checkInfoDBExisted.payeeBkCod;

                    endorsementDB.endorseAcct = checkInfoDBExisted.payeeAcctInfo;

                    endorsementDB.EndorseDate = DateTimeOffset.Now;

                    checkInfoDBNew.listEndorsementDB.Add(endorsementDB);


                    EndorsementExtendedDB endorsementExtendedDB = new EndorsementExtendedDB();
                    if (checkInfoDBExisted.listEndorsementExtendedDB.Count() == 0) endorsementExtendedDB.endorser = checkInfoDBExisted.payeeIdNo;
                    else endorsementDB.endorser = checkInfoDBExisted.endorser;

                    if (checkInfoDBExisted.payeeNo == "01")
                        endorsementExtendedDB.enendorsID = checkInfoDBExisted.payeeIdNo;
                    else endorsementExtendedDB.enendorsID = "";

                    endorsementExtendedDB.endorseBank = checkInfoDBExisted.payeeBkCod;
                    endorsementExtendedDB.endorseAcct = checkInfoDBExisted.payeeAcctInfo;
                    endorsementExtendedDB.EndorseExtendedDate = DateTimeOffset.Now;

                    // more
                    //endorsementExtendedDB.endorseDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                    //endorsementExtendedDB.endorseeBkCod = payloadObj.endrseeBkCod;
                    //endorsementExtendedDB.endorseeAcctInfo = payloadObj.endrseeAcctInfo;
                    endorsementExtendedDB.trnsfDate = payloadObj.trnsfDate;
                    checkInfoDBNew.listEndorsementExtendedDB.Add(endorsementExtendedDB);

                }
                else
                {
                    signedDataResponseMsg.rCode = "0123";
                    signedDataResponseMsg.rCodeDesc = "Check status invalid for endorsement.";
                    return BadRequest(signedDataResponseMsg);
                }


                checkInfoDBNew.endorser = checkInfoDBExisted.payeeIdNo;

                checkInfoDBNew.payeeBkCod = payloadObj.endrseeBkCod;
                checkInfoDBNew.payeeAcctInfo = payloadObj.endrseeAcctInfo;
                checkInfoDBNew.payeeNo = payloadObj.endrseeNo;
                checkInfoDBNew.payeeIdNo = payloadObj.endrseIdNo;
                checkInfoDBNew.trnsfDate = payloadObj.trnsfDate;
                //checkInfoDBNew.bankSigValue = signature;

                checkInfoDBNew.bankSigValue = signature.Length > 344 ? signature.Substring(0, 344) : signature;
                checkInfoDBNew.bankSigValue = checkInfoDBNew.bankSigValue.Length <= 0 ? checkInfoDBNew.bankSigValue = "N/A" : checkInfoDBNew.bankSigValue;
                //checkInfoDBNew.endrserSigValue = payloadObj.exuserSignValue.Substring(0,344);

                checkInfoDBNew.endrserSigValue = payloadObj.exuserSignValue.Length > 344 ? payloadObj.exuserSignValue.Substring(0, 344) : payloadObj.exuserSignValue; // signedDataMsg.signedData.signature;
                checkInfoDBNew.endrserSigValue = checkInfoDBNew.endrserSigValue.Length <= 0 ? checkInfoDBNew.endrserSigValue = "N/A" : checkInfoDBNew.endrserSigValue;


                checkInfoDBNew.txType1_1 = "02"; // 背書

                checkInfoDBNew.checkstatus = "02"; // endorse pending

                // Persist check info, status pending

                _mapper.Map<EndrserSignedPayload, CheckInfoDB>(payloadObj, checkInfoDBNew);
                _mapper.Map<UnsignedDataPayload?, CheckInfoDB>(request.transData.userUnsignedData, checkInfoDBNew);
                //checkInfoDB.Id = 0;
                //checkInfoDB.RowRevision = null;


                //checkInfoDBNew.bankSigValue = signature.Substring(0, 344);  // signedDataMsg.signedData.signature;
                checkInfoDBNew.IssueDate = DateTimeOffset.Now;


                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();

                UnsignedDataPayload2_1 unsignedDataPayload2_1 = new();
                unsignedDataPayload2_1 = _mapper.Map<UnsignedDataPayload2_1>(checkInfoDBNew);

                unsignedDataPayload2_1.checkInfo.endorsement =
                    _mapper.Map<List<Endorsement>>(checkInfoDBNew.listEndorsementDB ?? new List<EndorsementDB>());

                var signedDataPayload2_1 = new SignedDataPayload2_1
                {
                    unsignedDataPayload2_1 = unsignedDataPayload2_1
                };

                SignedData2_1ResponseMsg signedData2_1ResponseMsg;
                try
                {
                    Request<UnsignedDataPayload2_1> request2 = new Request<UnsignedDataPayload2_1>
                    {
                        sourceID = "9990250",
                        destID = checkInfoDBNew.payeeBkCod,//request.destID,
                        txNo = request.txNo,
                        txType = /*request.txType*/"02",
                        flagType = request.flagType,
                        
                    };
                    request2.transData.userUnsignedData = unsignedDataPayload2_1;
                    //    SignedDataMultiSignatureDto<Request<UnsignedDataPayload2_1>> signedDataMultiSignatureDto = new();
                    //    signedDataMultiSignatureDto.payload = request2;


                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDBNew.payeeBkCod, ct);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    fullUrlOrRelativePath += "/ECHECK_API/V1/transfer/depAccount";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload2_1, Identity_DbContext, SignedData2_1ResponseMsg>
                            (fullUrlOrRelativePath,
                            _context,
                            unsignedDataPayload2_1,
                            userSignedSignature: null,
                            endrserSignature: null,
                            ct: ct);
                        var vv = outgoingResult.Result;
                        signedData2_1ResponseMsg = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedData2_1ResponseMsg;

                        //signedData2_1ResponseMsg = outgoingResult.Value;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                            {
                                rCode = "0123",
                                rCodeDesc = "System Error: Call destination bank failed."
                            };
                            return BadRequest(errorResponse);
                        }
                        if (signedData2_1ResponseMsg != null && signedData2_1ResponseMsg.rCode == "0000")
                            checkInfoDBNew.checkstatus = "03"; // confirmed normal
                    }
                    else
                    {
                        SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                        {
                            rCode = "0124",
                            rCodeDesc = "System Error: Destination bank URL not found."
                        };
                        return BadRequest(errorResponse);
                    }

                }
                catch (Exception ex)
                {
                    SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                    {
                        rCode = "0125",
                        rCodeDesc = "System Error: Destination bank URL not found."
                    };
                    return BadRequest(errorResponse);
                }

                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                //_context.CheckInfoDBs.Add(checkInfoDB);
                //await _context.SaveChangesAsync();
                _context.Entry(checkInfoDBExisted).CurrentValues.SetValues(checkInfoDBNew);

                if (checkInfoDBNew.RowRevision != null)
                {
                    _context.Entry(checkInfoDBExisted).Property(e => e.RowRevision).OriginalValue = checkInfoDBNew.RowRevision;
                }

                // 確保 incoming 的 list 屬性不是 null（視需求可改為清空 existing）
                checkInfoDBNew.listEndorsementDB ??= new List<EndorsementDB>();
                checkInfoDBNew.listProofDB ??= new List<ProofDB>();
                checkInfoDBNew.listEndorsementExtendedDB ??= new List<EndorsementExtendedDB>();
                checkInfoDBNew.listBondDB ??= new List<BondDB>();
                //checkInfoDBNew.listProofAttachDB ??= new List<ProofAttachDB>();

                // 同步子集合（使用 extension helper）
                CollectionSyncHelper.SyncChildCollections(_context, checkInfoDBExisted, checkInfoDBNew, "list");
                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    signedDataResponseMsg.rCode = "0126";
                    signedDataResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                    return BadRequest(signedDataResponseMsg);
                }
                return Ok(signedDataResponseMsg);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                signedDataResponseMsg.rCode = "0126";
                signedDataResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg);

            }
            catch (Exception ex)
            {
                signedDataResponseMsg.rCode = "0127";
                signedDataResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg);
            }
        }
        # endregion 1.0 API

        #region 3.0 API
        /// <summary>
        /// (來自銀行)3.0 API 電子支票申請作業 API 請求訊息內容:提供執票人/發票人透過銀行企網銀/行網銀，以電子支票功能安全機制表規範之身份核驗安全設計向銀行發送電子支票申請作業至電子支票平台。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <remarks>01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示)  </remarks>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/apply/operECheck")]
        //public async Task<ActionResult<SignedData3_1ResponseMsg>> AlterCheck(SignedDataMultiSignatureDto<Request<UnsignedDataPayload3_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedData3_1ResponseMsg>> AlterCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload3_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload3_1>>();

            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload3_1>>>(signedDataMultiSignatureDto);

            string signature = signedDataMultiSignature.ToBase64<Signature>(signedDataMultiSignature.signatures[0]);


            Func<Request<UnsignedDataPayload3_1>, CancellationToken, Task<ActionResult<SignedData3_1ResponseMsg>>> processFunc = (req, token) => AlterCheck01(req, token);

            var request = signedDataMultiSignature?.payload;
            if (request == null)
            {
                var err = CreateResponseFromRequest<SignedData2_1ResponseMsg>(signedDataMultiSignature ?? new object(), "0120", "Missing payload");
                return BadRequest(err);
            }
            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload3_1>, SignedData3_1ResponseMsg, SignedDataMsgDB>(
             request,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload3_1>, SignedData3_1ResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload3_1>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);


            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData3_1ResponseMsg>(request.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }

        /// <summary>
        /// 退回
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost]
        private async Task<ActionResult<SignedData3_1ResponseMsg>> AlterCheck01(Request<UnsignedDataPayload3_1> request, CancellationToken ct = default) // 退回
        {
            SignedData3_1ResponseMsg signedData3_1ResponseMsg = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData3_1ResponseMsg = CreateResponseFromRequest<SignedData3_1ResponseMsg>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData3_1ResponseMsg.txNo = request?.txNo;

            try
            {
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                CheckInfo3_1 checkinfo = payloadObj.checkInfo3_1;

                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckInfoDBs
                    .CountAsync(c => checkinfo.checkNo == c.checkNo
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);

                if (duplicateCount <= 0 || duplicateCount > 1)
                {
                    signedData3_1ResponseMsg.rCode = "0122";
                    signedData3_1ResponseMsg.rCodeDesc = "Duplicate Check No.";
                    return BadRequest(signedData3_1ResponseMsg);
                }
                var proofDBs = _mapper.Map<List<ProofDB>>(payloadObj.proofs);
                //var proofattachs = _mapper.Map<List<ProofAttachDB>>(payloadObj.proofattach);

                // get existing check info

                var checkInfoDBExisted = await _context.CheckInfoDBs
                    .Include(c => c.listProofDB).ThenInclude(y => y.listAttachFiles)
                    .FirstAsync(c => c.checkNo == checkinfo.checkNo
                                 && checkinfo.checkD == c.checkD
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.checkType == c.checkType
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);

                CheckInfoDB checkInfoDBNew = JsonCloner.DeepCopy<CheckInfoDB>(checkInfoDBExisted);

                checkInfoDBNew.listProofDB.AddRange(proofDBs);
                //checkInfoDBNew.listProofAttachDB.AddRange(proofattachs);

                signedData3_1ResponseMsg.prsnClrgD = checkInfoDBNew.prsnClrgD;
                //01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示
                switch (checkInfoDBExisted.txType3_1)
                {
                    case "00": // 
                       break;
                    case "01": // 已退回
                        if(request.txType!= "01") throw new InvalidOperationException("Check already in '01已退回' status, cannot be altered to other status again.");
                        else throw new InvalidOperationException("Check already in '01已退回' status, cannot be altered to '01已退回' again.");
                        break;

                    case "02": // 已作廢
                        if (request.txType != "02") throw new InvalidOperationException("Check already in '02已作廢' status, cannot be altered to other again.");
                        else throw new InvalidOperationException("Check already in '02已作廢' status, cannot be altered to '01已退回' again.");
                        break;
                    case "03": //融資註記
                        if (request.txType != "04") throw new InvalidOperationException("Check already in '03融資註記' status, cannot be altered to but 04取消融資註記  again.");
                        break;
                    case "04": //取消融資註記
                        if (request.txType != "04") throw new InvalidOperationException("Check already in '04取消融資註記' status, cannot be altered to but 04取消融資註記  again.");
                        break;
                    case "05": //撤銷付款委託
                        if (request.txType != "06") throw new InvalidOperationException("Check already in '05撤銷付款委託' status, cannot be altered to but 06取消撤銷付款委託 again.");
                        else throw new InvalidOperationException("Check already in '02已作廢' status, cannot be altered to '01已退回' again.");
                        break;
                    case "06": //取消撤銷付款委託
                        if (request.txType != "06") throw new InvalidOperationException("Check already in '06取消撤銷付款委託' status, cannot be altered to but 06取消撤銷付款委託  again.");
                        break;
                    case "07": //當日提示(含重行提示)
                        if (request.txType != "07") throw new InvalidOperationException("Check already in '07當日提示(含重行提示)' status, cannot be altered to other again.");
                        else throw new InvalidOperationException("Check already in '07當日提示(含重行提示)' status, cannot be altered to '07當日提示(含重行提示)' again.");
                        break;
                    case "08": //退票假處份
                        break;
                    default:
                        checkInfoDBNew.txType3_1 = request.txType;
                        break;
                }
                checkInfoDBNew.txType3_1 = request.txType;
                // save to DB
                //checkInfoDBNew.txType3_1 = request.txType;
                //checkInfoDBNew.checkstatus = "03_" + checkInfoDBExisted.txType3_1; // 退回中
                if (int.Parse(request.txType) >= 1 && int.Parse(request.txType)<=7) checkInfoDBNew.checkstatus = "06";


                /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
                /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉
                /// 讓成功)、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。

                switch(request.txType)
                {
                    case "00": // 
                        break;
                    case "01": // 已退回
                        checkInfoDBNew.checkstatus3 = "存入託收";  //(退回)
                        break;
                    case "02": // 已作廢
                        checkInfoDBNew.checkstatus3 = "失效";  //(作廢)
                        break;
                    case "03": //融資註記
                        break;
                    case "04": //取消融資註記
                       
                        //if (request.txType == "03") checkInfoDBNew.txType3_1 = request.txType;
                        break;
                    case "05": //撤銷付款委託
                        checkInfoDBNew.checkstatus3 = "無法提示交換";  //(撤銷付款委託)
                        break;
                    case "06": //取消撤銷付款委託
                        checkInfoDBNew.checkstatus3 = "存入託收"; //(取消撤銷付款委託)
                        break;
                    case "07": //當日提示(含重行提示
                        checkInfoDBNew.checkstatus3 = "提示交換";  //(重行提示)
                        break;
                    case "08": //退票假處份
                        break;
                    default:
                        
                        break;
                }


                //await _context.SaveChangesAsync();

                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                // 準備要送出的訊息（SignedData4_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();

                UnsignedDataPayload4_1 unsignedDataPayload4_1 = new();
                unsignedDataPayload4_1 = _mapper.Map<UnsignedDataPayload4_1>(checkInfoDBNew);

                //SignedData3_1ResponseMsg signedData3_1ResponseMsg;
                #region notify payeeBkCod
                var toOut = request?.txType == "01"
                       || request?.txType == "02"
                       || request?.txType == "03"
                       || request?.txType == "04"
                       || request?.txType == "07";
                if (true)
                    try
                    {

//01:退回，02:作廢，
//03:撤銷付款委託通知，
//04:取消撤銷付款委託通知，
//05:退票假處份通知
//06:交易結果通知
//10:本所代為操作重行提示，
//11:本所代為操作退回，
//12:本所代為操作作廢


                        Request<UnsignedDataPayload4_1> request2 = new Request<UnsignedDataPayload4_1>
                        {
                            sourceID = "9990250",
                            destID = checkInfoDBNew.payeeBkCod,//request.destID,
                            txNo = request.txNo,
                            txType = request.txType/*"02"*/,
                            flagType = request.flagType,
                        };
                        request2.transData.userUnsignedData = unsignedDataPayload4_1;
                        //SignedDataMultiSignatureDto<Request<UnsignedDataPayload4_1>> signedDataMultiSignatureDto = new();
                        //signedDataMultiSignatureDto.payload = request2;


                        var bank0 = toOut ? await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDBNew.payingBkCod.Substring(2, 7), ct)
                        : await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDBNew.payeeBkCod, ct);

                        string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                        fullUrlOrRelativePath += "/ECHECK_API/V1/msg/msgECheck";
                        // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                        if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                        {
                            var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload4_1, Identity_DbContext, SignedData4_1ResponseMsg>
                                (fullUrlOrRelativePath,
                                _context,
                                request2,
                                userSignedSignature: null,
                                endrserSignature: null,
                                ct: ct);

                            var vv = outgoingResult.Result;

                            var signedData4_1ResponseMsg = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedData4_1ResponseMsg;
                            /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
                            /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉
                            /// 讓成功)、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。

                            //signedData4_1ResponseMsg = outgoingResult.Value;
                            // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                            if (outgoingResult.Result is BadRequestObjectResult badReq)
                            {
                                SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                                {
                                    rCode = "0123",
                                    rCodeDesc = "System Error: Call destination bank failed."
                                };
                                return BadRequest(errorResponse);
                            }

                        }
                        else
                        {
                            signedData3_1ResponseMsg.rCode = "0124";
                            signedData3_1ResponseMsg.rCodeDesc = "System Error: Destination bank URL not found.";
                            return BadRequest(signedData3_1ResponseMsg);

                        }

                    }
                    catch (Exception ex)
                    {
                        signedData3_1ResponseMsg.rCode = "0125";
                        signedData3_1ResponseMsg.rCodeDesc = "System Error: Destination bank URL not found. " + ex.Message;
                        return BadRequest(signedData3_1ResponseMsg);
                    }
                #endregion  notify payeeBkCod
                #region notify payingBkCod
                else
                    try
                    {
                        //Request<UnsignedDataPayload4_1> request2 = new Request<UnsignedDataPayload4_1>
                        //{
                        //    sourceID = "9990250",
                        //    destID = checkInfoDBNew.payingBkCod,//request.destID,
                        //    txNo = request.txNo,
                        //    txType = /*request.txType*/"02",
                        //    flagType = request.flagType,
                        //    userUnsignedData = unsignedDataPayload4_1
                        //}; //
                        //SignedDataMultiSignatureDto<Request<UnsignedDataPayload4_1>> signedDataMultiSignatureDto = new();
                        //signedDataMultiSignatureDto.payload = request2;


                        var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDBNew.payingBkCod, ct);
                        string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                        fullUrlOrRelativePath += "/ECHECK_API/V1/msg/noticeInfo";

                        var request0 = new Request<UnsignedDataPayload4_1>
                        {
                            sourceID = "9990250",
                            destID = checkInfoDBNew.payingBkCod.Substring(2, 7),//request.destID,
                            txNo = request.txNo,
                            txType = request.txType/*"02"*/,
                            flagType = request.flagType,
                            
                        };
                        request0.transData.userUnsignedData = unsignedDataPayload4_1;

                        var bank1 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == checkInfoDBNew.payeeBkCod, ct);
                        string fullUrlOrRelativePath1 = bank1?.WebIP ?? string.Empty;

                        // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                        if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                        {
                            var outgoingResult = await _helper.SendPayloadXXSave1Async<Request<UnsignedDataPayload4_1>, Identity_DbContext, SignedData3_1ResponseMsg>
                                (fullUrlOrRelativePath,
                                _context,
                                request0,
                                userSignedSignature: null,
                                endrserSignature: null,
                                ct: ct);

                            var vv = outgoingResult.Result;

                            var signedData4_1ResponseMsg = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedData4_1ResponseMsg;

                            // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                            if (outgoingResult.Result is BadRequestObjectResult badReq)
                            {
                                SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                                {
                                    rCode = "0123",
                                    rCodeDesc = "System Error: Call destination bank failed."
                                };
                                return BadRequest(errorResponse);
                            }

                        }
                        else
                        {
                            signedData3_1ResponseMsg.rCode = "0124";
                            signedData3_1ResponseMsg.rCodeDesc = "System Error: Destination bank URL not found.";
                            return BadRequest(signedData3_1ResponseMsg);

                        }

                    }
                    catch (Exception ex)
                    {
                        signedData3_1ResponseMsg.rCode = "0125";
                        signedData3_1ResponseMsg.rCodeDesc = "System Error: Destination bank URL not found. " + ex.Message;
                        return BadRequest(signedData3_1ResponseMsg);
                    }
                #endregion  notify payingBkCod

                //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

                #region save to db
                _context.Entry(checkInfoDBExisted).CurrentValues.SetValues(checkInfoDBNew);

                if (checkInfoDBNew.RowRevision != null)
                {
                    _context.Entry(checkInfoDBExisted).Property(e => e.RowRevision).OriginalValue = checkInfoDBNew.RowRevision;
                }
                checkInfoDBNew.listEndorsementDB ??= new List<EndorsementDB>();
                checkInfoDBNew.listProofDB ??= new List<ProofDB>();
                checkInfoDBNew.listEndorsementExtendedDB ??= new List<EndorsementExtendedDB>();
                checkInfoDBNew.listBondDB ??= new List<BondDB>();
                //checkInfoDBNew.listProofAttachDB ??= new List<ProofAttachDB>();
                // 同步子集合（使用 extension helper）
                CollectionSyncHelper.SyncChildCollections(_context, checkInfoDBExisted, checkInfoDBNew, "list");
                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    signedData3_1ResponseMsg.rCode = "0125";
                    signedData3_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                    return BadRequest(signedData3_1ResponseMsg);
                }
                #endregion save to db
                return Ok(signedData3_1ResponseMsg);


            }
            catch (Exception ex)
            {
                signedData3_1ResponseMsg.rCode = "0131";
                signedData3_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedData3_1ResponseMsg);
            }
        }
        #endregion 3.0 API

        #region 5.0 API
        /// <summary>
        /// (來自銀行)5.0 API 提供執票人透過銀行企網銀/行網銀，以電子支票功能安全機制表規範之安全機制向電子支票平台發送變更提示日申請
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/apply/chgECheckClrD")]
        //public async Task<ActionResult<SignedData5_1ResponseMsg>> PresentCheck(SignedDataMultiSignatureDto<Request<UnsignedDataPayload5_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedData5_1ResponseMsg>> PresentCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload5_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload5_1>>();
        
            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload5_1>>>(signedDataMultiSignatureDto);

            //string signature = signedDataMultiSignature.ToBase64<NIECheckCommon.Models.Signature>(signedDataMultiSignature.signatures[0]);

            Func<Request<UnsignedDataPayload5_1>, CancellationToken, Task<ActionResult<SignedData5_1ResponseMsg>>> processFunc = (req, token) => PresentCheck01(req, token);


            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload5_1>, SignedData5_1ResponseMsg, SignedDataMsgDB>(
             signedDataMultiSignature.payload,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload5_1>, SignedData5_1ResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload5_1>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);


            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData5_1ResponseMsg>(signedDataMultiSignature.payload.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }
        [HttpPost]
        private async Task<ActionResult<SignedData5_1ResponseMsg>> PresentCheck01(Request<UnsignedDataPayload5_1> request, CancellationToken ct = default) // 退回
        {
            SignedData5_1ResponseMsg signedData5_1ResponseMsg = new();

            signedData5_1ResponseMsg = CreateResponseFromRequest<SignedData5_1ResponseMsg>(request,
              /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData5_1ResponseMsg.txNo = request?.txNo;
            try
            {
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                CheckInfo5_1 checkinfo = payloadObj.checkInfo5_1;

                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckInfoDBs
                    .CountAsync(c => checkinfo.checkNo == c.checkNo
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);



                if (duplicateCount <= 0 || duplicateCount > 1)
                {
                    signedData5_1ResponseMsg.rCode = "0122";
                    signedData5_1ResponseMsg.rCodeDesc = "Duplicate Check No.";
                    return BadRequest(signedData5_1ResponseMsg);
                }

                // get existing check info

                var checkInfoDBExisted = await _context.CheckInfoDBs
                    //.Include(c => c.listProofDB).Include(c => c.listProofAttachDB)
                    .FirstAsync(c => c.checkNo == checkinfo.checkNo
                                 && checkinfo.checkD == c.checkD
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.checkType == c.checkType
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);

                checkInfoDBExisted.prsnClrgD = checkinfo.prsnClrgD;

                await _context.SaveChangesAsync(ct);

                return Ok(signedData5_1ResponseMsg);
            }
            catch (Exception ex)
            {
                signedData5_1ResponseMsg.rCode = "0131";
                signedData5_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedData5_1ResponseMsg);
            }
        }
        #endregion 5.0 API


        #region 6.0 API
        /// <summary>
        /// 查詢條件,查詢付款行支票資料庫
        /// </summary>
        /// <param name="checkinfo"></param>
        /// <remarks></remarks>
        /// <returns></returns>
        [HttpPost]
        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheckLocal(CheckInfo6_1 checkinfo)
        public async Task<ActionResult<List<CheckInfoDB>>> QueryCheckLocal(CheckInfo6_1_In checkinfo, CancellationToken ct = default)
        {
            SignedData6_1ResponseMsg signedData6_1ResponseMsg = new();

            List<CheckInfoDB> listCheckInfoDB = new();
            try
            {
                
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version
                var query = _context.CheckInfoDBs
                    .Include(c => c.listProofDB).ThenInclude(y => y.listAttachFiles)
                    .Include(c => c.listBondDB)
                    .Include(c => c.listEndorsementDB)
                    .Include(c => c.listEndorsementExtendedDB)
                    .Include(c => c.refundInfoDB)
                    .AsQueryable();
                // 可選條件：inquBegD（查詢開始日），只有在傳入非空時才比對
                if (!string.IsNullOrEmpty(checkinfo.inquBegD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqBegStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquBegD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqBegDt1))
                    {
                        inqBegStr = inqBegDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquBegD, out var inqBegDt2))
                    {
                        inqBegStr = inqBegDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqBegStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqBegStr) >= 0);
                    }
                }


                if (!string.IsNullOrEmpty(checkinfo.inquEndD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqEndStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquEndD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqEndDt1))
                    {
                        inqEndStr = inqEndDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquEndD, out var inqEndDt2))
                    {
                        inqEndStr = inqEndDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqEndStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqEndStr) <= 0);
                    }
                }
                // 其餘可選條件：只在來源欄位非空時才加到查詢中（避免原本錯誤的邏輯）

                if (!string.IsNullOrEmpty(checkinfo.checkNo))
                    query = query.Where(c => c.checkNo == checkinfo.checkNo);
                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.checkType))
                    query = query.Where(c => c.checkType == checkinfo.checkType);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                if (!string.IsNullOrEmpty(checkinfo.payeeBkCod))
                    query = query.Where(c => c.payeeBkCod == checkinfo.payeeBkCod);

                if (!string.IsNullOrEmpty(checkinfo.payeeAcctInfo))
                    query = query.Where(c => c.payeeAcctInfo == checkinfo.payeeAcctInfo);

                if (!string.IsNullOrEmpty(checkinfo.prsnClrgD))
                    query = query.Where(c => c.prsnClrgD == checkinfo.prsnClrgD);

                if (!string.IsNullOrEmpty(checkinfo.txType4_1))
                    query = query.Where(c => c.txType4_1.StartsWith(checkinfo.txType4_1));

                if (!string.IsNullOrEmpty(checkinfo.txType3_1))
                    query = query.Where(c => c.txType3_1 == checkinfo.txType3_1);

                if (!string.IsNullOrEmpty(checkinfo.txType1_1))
                    query = query.Where(c => c.txType1_1 == checkinfo.txType1_1);

                if(!string.IsNullOrEmpty(checkinfo.checkstatus))
                    query = query.Where(c => c.checkstatus == checkinfo.checkstatus);

                if (!string.IsNullOrEmpty(checkinfo.paidstatus))
                    query = query.Where(c => c.paidstatus == checkinfo.paidstatus);


                // 最後 materialize 查詢（取第一筆或 null）
                /* var checkInfoDBList*/
                listCheckInfoDB = await query.ToListAsync(ct);

                //signedData6_1ResponseMsg.listCheckInfo = _mapper.Map<List<CheckInfo6_2>>(checkInfoDBList);

                //signedData6_1ResponseMsg.recordNum = signedData6_1ResponseMsg.listCheckInfo.Count.ToString();
                ////++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                return Ok(listCheckInfoDB);
                //return Ok(signedData6_1ResponseMsg);
            }
            catch (Exception ex)
            {
                //signedData6_1ResponseMsg.rCode = "0131";
                //signedData6_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                //return BadRequest(listCheckInfoDB);
                return Ok(listCheckInfoDB);
            }
        }




        /// <summary>
        /// (來自銀行) 6.0 API 提供發票人/執票人/背書人/被背書人透過銀行向電子支票平台發送查詢申請，查詢過往電子支票之生命週期紀錄。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/txnECheck")]
        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheck(SignedDataMultiSignatureDto<Request<UnsignedDataPayload6_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload6_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload6_1>>();

            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload6_1>>>(signedDataMultiSignatureDto);


            Func<Request<UnsignedDataPayload6_1>, CancellationToken, Task<ActionResult<SignedData6_1ResponseMsg>>> processFunc = (req, token) => QueryCheck01(req, token);
            var request = signedDataMultiSignature?.payload;

            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload6_1>, SignedData6_1ResponseMsg, SignedDataMsgDB>(
             signedDataMultiSignature.payload,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload6_1>, SignedData6_1ResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload6_1>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);


            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData6_1ResponseMsg>(request.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }

        //[HttpPost]
        private async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheck01(Request<UnsignedDataPayload6_1> request, CancellationToken ct = default) // 退回
        {
            SignedData6_1ResponseMsg signedData6_1ResponseMsg = new();

            //signedData6_1ResponseMsg = CreateResponse<SignedData6_1ResponseMsg, SignedData6_1Msg>(signedDataMsg,
            //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData6_1ResponseMsg = CreateResponseFromRequest<SignedData6_1ResponseMsg>(request,
              /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData6_1ResponseMsg.txNo = request?.txNo;
            try
            {
                // process the signedDataMsg
                //var sidnedData = signedDataMsg.signedData;
                //var payload = sidnedData?.payload ?? "";
                //payload = DecodeBase64UrlToString(payload);
                //SignedDataPayload6_1 payloadObj = JsonConvert.DeserializeObject<SignedDataPayload6_1>(payload);
                //// extract the check info
                //CheckInfo6_1 checkinfo = payloadObj.unsignedDataPayload6_1.checkInfo;

                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                CheckInfo6_1 checkinfo = payloadObj.checkInfo6_1;

                // 重複檢查（非同步）
                var duplicateCount = await _context.CheckInfoDBs
                    .CountAsync(c => checkinfo.checkNo == c.checkNo
                                 && checkinfo.payingBkCod == c.payingBkCod
                                 && checkinfo.drwrAcctNo == c.drwrAcctNo, ct);
                if (duplicateCount <= 0 || duplicateCount > 1)
                {
                    signedData6_1ResponseMsg.rCode = "0122";
                    signedData6_1ResponseMsg.rCodeDesc = "Duplicate Check No.";
                    return BadRequest(signedData6_1ResponseMsg);
                }

                // get existing check info

                //var checkInfoDBExisted = await _context.CheckInfoDBs
                //    .Include(c => c.listProofDB).Include(c => c.listProofAttachDB)
                //    .Where(c => (string.IsNullOrEmpty(c.payingBkCod) && c.checkNo == checkinfo.checkNo)
                //    && (string.IsNullOrEmpty(checkinfo.inquBegD) && checkinfo.inquBegD <= c.checkD)
                //    && (string.IsNullOrEmpty(checkinfo.payingBkCod) && checkinfo.payingBkCod == c.payingBkCod)
                //    && (string.IsNullOrEmpty(checkinfo.checkType) && checkinfo.checkType == c.checkType)
                //    && (string.IsNullOrEmpty(checkinfo.drwrAcctNo) && checkinfo.drwrAcctNo == c.drwrAcctNo);

                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version
                //var query = _context.CheckInfoDBs
                //    .Include(c => c.listProofDB)
                //    //.Include(c => c.listProofAttachDB)
                //    .AsQueryable();

                var query = _context.CheckInfoDBs
                   .Include(c => c.listProofDB).ThenInclude(y => y.listAttachFiles)
                   .Include(c => c.listBondDB)
                   .Include(c => c.listEndorsementDB)
                   .Include(c => c.listEndorsementExtendedDB)
                   .Include(c => c.refundInfoDB)
                   .AsQueryable();

                // 可選條件：inquBegD（查詢開始日），只有在傳入非空時才比對
                if (!string.IsNullOrEmpty(checkinfo.inquBegD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqBegStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquBegD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqBegDt1))
                    {
                        inqBegStr = inqBegDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquBegD, out var inqBegDt2))
                    {
                        inqBegStr = inqBegDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqBegStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqBegStr) >= 0);
                    }
                }


                if (!string.IsNullOrEmpty(checkinfo.inquEndD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqEndStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquEndD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqEndDt1))
                    {
                        inqEndStr = inqEndDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquEndD, out var inqEndDt2))
                    {
                        inqEndStr = inqEndDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqEndStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqEndStr) <= 0);
                    }
                }
                // 其餘可選條件：只在來源欄位非空時才加到查詢中（避免原本錯誤的邏輯）

                if (!string.IsNullOrEmpty(checkinfo.checkNo))
                    query = query.Where(c => c.checkNo == checkinfo.checkNo);
                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.checkType))
                    query = query.Where(c => c.checkType == checkinfo.checkType);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                // 最後 materialize 查詢（取第一筆或 null）
                var checkInfoDBList = await query.ToListAsync(ct);

                signedData6_1ResponseMsg.listCheckInfo = _mapper.Map<List<CheckInfo6_2>>(checkInfoDBList);

                signedData6_1ResponseMsg.recordNum = signedData6_1ResponseMsg.listCheckInfo.Count.ToString();
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

                return Ok(signedData6_1ResponseMsg);
            }
            catch (Exception ex)
            {
                signedData6_1ResponseMsg.rCode = "0131";
                signedData6_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedData6_1ResponseMsg);
            }
        }
        #endregion 6.0 API


        #region 7.0 API
        /// <summary>
        /// (來自銀行) API 7.0  帳號戶名查 
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/inquiry/holdersCheck")]
        [CaptureRawJson]
        //public async Task<ActionResult<SignedDataResponseMsg7_1>> EnqueryPayee(SignedDataMultiSignatureDto<Request<UnsignedDataPayload7_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedDataResponseMsg7_1>> EnqueryPayee(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                _logger.Error("EnqueryPayee: ModelState invalid. Errors: {0}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                var errorResponse = CreateResponseFromRequest<SignedDataResponseMsg0>(signedDataMultiSignatureDto ?? new object(),
                    "0132", TransactionStatusCodes.GetDescription("0132")/*"傳送資料格式不符"*/);
                return BadRequest(errorResponse);
            }

            SignedDataMultiSignature<Request<UnsignedDataPayload7_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload7_1>>();

            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<MyPayload>>>(signedDataMultiSignatureDto);
            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload7_1>>>(signedDataMultiSignatureDto);

            // processFunc 接受 Request<UnsignedDataPayload2_1> 並回傳對應的 Task<ActionResult<...>>
            Func<Request<UnsignedDataPayload7_1>, CancellationToken, Task<ActionResult<SignedDataResponseMsg7_1>>> processFunc = (req, token) => EnqueryPayee01(req, token);

            // 取得 payload（若 payload 為 null 則回傳 400）
            var request = signedDataMultiSignature?.payload;
            if (request == null)
            {
                var err = CreateResponseFromRequest<SignedData2_1ResponseMsg>(signedDataMultiSignature ?? new object(), "0182", TransactionStatusCodes.GetDescription("0182") /*"交易訊息不明"*/);
                return BadRequest(err);
            }

            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload7_1>, SignedDataResponseMsg7_1, SignedDataMsgDB>(
                request,
                processFunc,
                msg => JsonCloner.DeepClone<Request<UnsignedDataPayload7_1>, SignedDataResponseMsg7_1>(msg),
                msg => JsonCloner.DeepClone<Request<UnsignedDataPayload7_1>, SignedDataMsgDB>(msg),
                _context.SignedDataMsgDBs, ct);

            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedDataResponseMsg7_1>(request.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0363";
                response.rCodeDesc = TransactionStatusCodes.GetDescription("0132");  //"不明錯誤發生，請洽詢相關單位。";
                return BadRequest(response);
            }

            return Ok(response);
        }
        private async Task<ActionResult<SignedDataResponseMsg7_1>> EnqueryPayee01(Request<UnsignedDataPayload7_1> request, CancellationToken ct = default) 
        {
            SignedDataResponseMsg7_1 signedDataResponseMsg7_1 = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            signedDataResponseMsg7_1 = CreateResponseFromRequest<SignedDataResponseMsg7_1>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/TransactionStatusCodes.GetDescription("0000") /*"Success"*/);

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                // 透過 AutoMapper 取得需要的型別（若 profile 有設定），或直接存取 payloadObj.checkInfo
                var checkinfo = payloadObj; // _mapper.Map<CheckInfo2_1>(payloadObj.checkInfo);

                // pass to InGoing controller
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();
                try
                {
                    
                    //SignedDataMultiSignatureDto<Request<UnsignedDataPayload0>> signedDataMultiSignatureDto = new();
                    //signedDataMultiSignatureDto.payload = request2;


                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.transData.userUnsignedData.payeeBkCod, ct);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/holdersCheck";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        //var outgoingResult = await _helper.SendPayloadXXSave1Async<Request<UnsignedDataPayload0>, Identity_DbContext, SignedDataResponseMsg0>
                        //    (fullUrlOrRelativePath,
                        //    _context,
                        //    request2,
                        //    userSignedSignature: null,
                        //    endrserSignature: null,
                        //    ct: ct);


                        UnsignedDataPayload7_3 unsignedDataPayload7_3 = JsonCloner.DeepClone<UnsignedDataPayload7_1, UnsignedDataPayload7_3>(payloadObj);

                        Request<UnsignedDataPayload7_3> request7_3 = new Request<UnsignedDataPayload7_3>
                        {
                            sourceID = "9990250",
                            destID = request.transData.userUnsignedData.payeeBkCod,//request.destID,
                            txNo = request.txNo,
                            txType = /*request.txType*/"01",
                            flagType = request.flagType,
                        };
                        request7_3.transData.userUnsignedData = unsignedDataPayload7_3;

                        var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload7_3, Identity_DbContext, SignedDataResponseMsg7_3>
                           (fullUrlOrRelativePath,
                           _context,
                           request7_3,
                           userSignedSignature: null,
                           endrserSignature: null,
                           ct: ct);
                        var vv = outgoingResult.Result;

                        var signedDataResponseMsg7_3 = vv.GetType().GetProperty("Value")?.GetValue(vv) as SignedDataResponseMsg7_3;

                        //signedDataResponseMsg0 = outgoingResult.Result/*.Value*/;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            SignedDataResponseMsg7_1 errorResponse = new SignedDataResponseMsg7_1
                            {
                                rCode = "0176",
                                rCodeDesc = TransactionStatusCodes.GetDescription("0176") //"交易傳送資料有誤"
                            };
                            return BadRequest(errorResponse);
                        }
                        //JsonCloner.DeepClone<UnsignedDataPayload7_3, UnsignedDataPayload7_1>(signedDataResponseMsg7_3);

                        signedDataResponseMsg7_1.holderName = signedDataResponseMsg7_3.holderName;
                       
                    }
                    else
                    {
                        SignedDataResponseMsg7_1 errorResponse = new SignedDataResponseMsg7_1
                        {
                            rCode = "0136",
                            rCodeDesc = TransactionStatusCodes.GetDescription("0136")//"銀行代號格式不符或不可為空白"
                        };
                        return BadRequest(errorResponse);
                    }

                }
                catch (Exception ex)
                {
                    SignedDataResponseMsg7_1 errorResponse = new SignedDataResponseMsg7_1
                    {
                        rCode = "0363",
                        rCodeDesc = TransactionStatusCodes.GetDescription("0136") + "->"+ ex.Message//"不明錯誤發生，請洽詢相關單位。"
                    };
                    return BadRequest(errorResponse);
                }

                return Ok(signedDataResponseMsg7_1);
            }
            catch (Exception ex)
            {
                signedDataResponseMsg7_1.rCode = "0363";
                signedDataResponseMsg7_1.rCodeDesc = TransactionStatusCodes.GetDescription("0136") + "->" + ex.Message;//"不明錯誤發生，請洽詢相關單位。"
                return BadRequest(signedDataResponseMsg7_1);
            }
        }
        #endregion 7.0 API

        #region 8.0 API
        /// <summary>
        /// 創建提出媒體檔 提示通知 UnsignedDataPayload8_1,產生 sftp 文件
        /// </summary>
        /// <param name="payeeBkCod">提示銀行</param>
        /// <param name="nextDay">yyyyMMdd</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<UnsignedDataPayload8_1>> PresentOneBank(string payeeBkCod, string nextDay, CancellationToken ct = default)
        {
            UnsignedDataPayload8_1 unsignedDataPayload8_1 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計

            if (string.IsNullOrWhiteSpace(payeeBkCod) || payeeBkCod.Length !=7)
            {
                _logger.Warn("PresentOneBank: payeeBkCod is null or empty");
                return BadRequest("PresentOneBank: payeeBkCod is null or empty or wrong length");
            }

            var bankInfoDB = await _context.BankInfoDBs.Where(e => e.Code.Equals(payeeBkCod)).ToListAsync(ct);
            if (bankInfoDB == null || bankInfoDB.Count == 0)
            {
                _logger.Warn("PresentOneBankList: No bank info found for code {PayeeBkCod}", payeeBkCod);
                unsignedDataPayload8_1.comment = $"SFTP upload failed: PresentOneBankList: No bank info found for code {payeeBkCod}";
                return BadRequest(unsignedDataPayload8_1);
            }
            var payeeBkCod8 = BankCodeConverter.ConvertPayeeBKCod7To8(bankInfoDB?[0].bankPlace, payeeBkCod, "REDACTED_CONFIGURE_LOCALLY");

            var baseQuery = _context.CheckInfoDBs
                .AsNoTracking()
                //.Where(c => c.payeeBkCod == payeeBkCod
                .Where(
                c => (string.IsNullOrEmpty(payeeBkCod) || string.IsNullOrEmpty(c.payeeBkCod)?false: c.payeeBkCod.Contains(payeeBkCod))
                && (c.checkstatus == "01" || c.checkstatus == "02")
                && c.txType3_1 == "00"
                && (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01")
                && c.prsnClrgD != null
                );

            var checkInfoDBList = await baseQuery
                .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0) // 對 yyyyMMdd 字串進行字典序比較
                .ToListAsync(ct);

            // 針對指定的 nextDay 在 DB 端做彙總（避免把所有資料都拉回再計算）
            var stats = await baseQuery
                 //.Where(c => c.prsnClrgD == nextDay)
                .Where(c => c.payeeBkCod.Contains(payeeBkCod)
                && (c.checkstatus == "03"/* || c.checkstatus == "02"*/)
                && c.txType3_1 == "00"
                && (string.IsNullOrEmpty(c.paidstatus) ||c.paidstatus == "01")
                && /*c.prsnClrgD != null*/string.Compare(c.prsnClrgD, nextDay) <= 0)// 對 yyyyMMdd 字串進行字典序比較
                .GroupBy(_ => 1) // ⭐ 將所有資料分到「同一個群組」
                .Select(g => new
                {
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .FirstOrDefaultAsync(ct);

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            var errors = new List<string>();

            unsignedDataPayload8_1 = new();
            unsignedDataPayload8_1.payeeBkCod = /*payeeBkCod*/payeeBkCod8;
            unsignedDataPayload8_1.prsnClrgD = nextDay;
            unsignedDataPayload8_1.prsnClrgN = count.ToString();
            unsignedDataPayload8_1.prsnClrgTotal = totalAmt.ToString();
            //unsignedDataPayload8_1.prsnClrgFile = $"EC_b+7{payeeBkCod}_FILE002";
            unsignedDataPayload8_1.prsnClrgFile = $"EC_{BankCodeConverter.ConvertPayeeBKCod7To6(payeeBkCod)}_FILE002";
            unsignedDataPayload8_1.prsnClrgFTP = _config["CenterSFTPServer"];
            unsignedDataPayload8_1.comment = "提示交換明細檔";
            unsignedDataPayload8_1.prsnClrgFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-ddTHH:mm:sszzz");

            var ftpFullPath = $"{unsignedDataPayload8_1.prsnClrgFTP}/{unsignedDataPayload8_1.prsnClrgFile}";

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

            var presentFTPLastRecord = new PresentFTPLastRecord
            {
                totalN = recordNum.ToString().PadLeft(10, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(15, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>(presentFTPLastRecord));
            unsignedDataPayload8_1.prsnClrgN = recordNum.ToString();
            unsignedDataPayload8_1.prsnClrgTotal = totalAmtInt.ToString();
            var payload = sb.ToString();

            if(errors.Count() > 0)
            {
                unsignedDataPayload8_1.comment = string.Join("<br/>", errors);
                unsignedDataPayload8_1.comment.Substring(0,80);
            }
            else
            {
                unsignedDataPayload8_1.comment = "no error --- 提示交換明細檔";
            }

            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: unsignedDataPayload8_1.prsnClrgFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: unsignedDataPayload8_1.prsnClrgFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger
                );

            if (success)
            {
                logger.Info("SFTP 上傳成功");
                unsignedDataPayload8_1.comment += " SFTP 上傳成功";

                if (errors.Count() <= 0)
                {
                    unsignedDataPayload8_1.comment += " API Sent";
                    var response = await SendPresentOneBank(unsignedDataPayload8_1, ct);
                    if(response.Value.rCode == "0000")
                    {
                        unsignedDataPayload8_1.comment += " SFTP 上傳成功";
                    }
                    else
                    {
                        unsignedDataPayload8_1.comment += $" API Failed {response.Value.rCode} - {response.Value.rCodeDesc}";
                    }
                }


            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);
                unsignedDataPayload8_1.comment = $"SFTP upload failed: {errorCode} - {errorMsg}";
            }
            //_logger.Info("PresentOneBank: FTP upload succeeded. Path={0} Bank={1} Records={2} TotalAmt={3}", ftpFullPath, payeeBkCod, recordNum, totalAmtInt);
            return Ok(unsignedDataPayload8_1);
        }

        /// <summary>
        /// 創建提出媒體檔 Group by payeeBkCod , 提示通知 UnsignedDataPayload8_1,產生 sftp 文件
        /// </summary>
        /// <param name="nextDay"></param>
        /// <returns>A dictionar of failed group (bankcode)</returns>
        [HttpGet]
        private async Task<ActionResult<Dictionary<string, UnsignedDataPayload8_1>>> PresentAllGroupByBankcode(string nextDay, CancellationToken ct = default)
        {
            Dictionary<string, UnsignedDataPayload8_1> dic = new();

            var baseQuery = _context.CheckInfoDBs
                .AsNoTracking()
                .Where(c =>
                    !string.IsNullOrEmpty(c.payeeBkCod) &&
                    (c.checkstatus == "01" || c.checkstatus == "02") &&
                    c.txType3_1 == "00" &&
                    (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01") &&
                    string.Compare(c.prsnClrgD, nextDay) <= 0);

            var groupedQuery = baseQuery.GroupBy(c => c.payeeBkCod)
                .Select(g => new
                {
                    PayeeBkCod = g.Key,
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .ToList();

            foreach (var group in groupedQuery)
            {
                var one = await PresentOneBank(group.PayeeBkCod, nextDay, ct);
                var r = one.Value;
                if (r != null && r.comment.Contains("SFTP 上傳成功"))
                {
                    dic["#"+group.PayeeBkCod] = r;
                }
                else {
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
        public async Task<ActionResult<UnsignedDataPayload8_1>> PresentOneBankList([FromBody]List<CheckInfoDB> checkInfoDBList, string payeeBkCod,string nextDay, CancellationToken ct = default)
        {
            UnsignedDataPayload8_1 unsignedDataPayload8_1 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計

            var bankInfoDB = await _context.BankInfoDBs.Where(e => e.Code.Equals(payeeBkCod)).ToListAsync(ct);
            if(bankInfoDB == null || bankInfoDB.Count == 0)
            {
                _logger.Warn("PresentOneBankList: No bank info found for code {PayeeBkCod}", payeeBkCod);
                unsignedDataPayload8_1.comment = $"SFTP upload failed: PresentOneBankList: No bank info found for code {payeeBkCod}";
                return BadRequest(unsignedDataPayload8_1);
            }
            var payeeBkCod8 = BankCodeConverter.ConvertPayeeBKCod7To8(bankInfoDB?[0].bankPlace, payeeBkCod, "REDACTED_CONFIGURE_LOCALLY");


            var stats = checkInfoDBList
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), SumAmt = g.Sum(x => (long)x.amt) })
            .FirstOrDefault();  // ✅ 正確（同步版本）

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            var errors = new List<string>();

            unsignedDataPayload8_1 = new();
            unsignedDataPayload8_1.payeeBkCod = /*payeeBkCod*/payeeBkCod8;
            unsignedDataPayload8_1.prsnClrgD = nextDay;
            unsignedDataPayload8_1.prsnClrgN = count.ToString();
            unsignedDataPayload8_1.prsnClrgTotal = totalAmt.ToString();
            //unsignedDataPayload8_1.prsnClrgFile = $"EC_b+7{payeeBkCod}_FILE002";
            unsignedDataPayload8_1.prsnClrgFile = $"EC_{BankCodeConverter.ConvertPayeeBKCod7To6(payeeBkCod)}_FILE002";
            unsignedDataPayload8_1.prsnClrgFTP = _config["CenterSFTPServer"];
            unsignedDataPayload8_1.comment = "提示交換明細檔";
            unsignedDataPayload8_1.prsnClrgFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-ddTHH:mm:sszzz");

            var ftpFullPath = $"{unsignedDataPayload8_1.prsnClrgFTP}/{unsignedDataPayload8_1.prsnClrgFile}";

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

            var presentFTPLastRecord = new PresentFTPLastRecord
            {
                totalN = recordNum.ToString().PadLeft(10, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(15, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>(presentFTPLastRecord));
            unsignedDataPayload8_1.prsnClrgN = recordNum.ToString();
            unsignedDataPayload8_1.prsnClrgTotal = totalAmtInt.ToString();
            var payload = sb.ToString();

            if (errors.Count() > 0)
            {
                unsignedDataPayload8_1.comment = string.Join("<br/>", errors);
                unsignedDataPayload8_1.comment.Substring(0, 80);
            }
            else
            {
                unsignedDataPayload8_1.comment = "no error --- 提示交換明細檔";
            }

            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: unsignedDataPayload8_1.prsnClrgFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: unsignedDataPayload8_1.prsnClrgFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger
                );

            if (success)
            {
                logger.Info("SFTP 上傳成功");
                unsignedDataPayload8_1.comment += " SFTP 上傳成功";

                if (errors.Count() <= 0)
                {
                    unsignedDataPayload8_1.comment += " API Sent";
                    //var response = await SendPresentOneBank(unsignedDataPayload8_1, ct);

                    try
                    {
                        _logger.Info("呼叫 SendPresentOneBank API，銀行代碼：{BankCode}",
                            unsignedDataPayload8_1.payeeBkCod);

                        var apiResponse = await SendPresentOneBank(unsignedDataPayload8_1, ct);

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
                                unsignedDataPayload8_1.comment += $" | API 通知成功（交易序號：{seqNo}）";
                            }
                            else
                            {
                                _logger.Error("❌ 提示通知失敗：{RCode} - {RCodeDesc}", rCode, rCodeDesc);
                                unsignedDataPayload8_1.comment += $" | API 失敗：{rCode} - {rCodeDesc}";
                            }

                            // 記錄到資料庫（可選）
                            //await LogApiResponse(new ApiResponseLog
                            //{
                            //    TxNo = txNo,
                            //    RCode = rCode,
                            //    RCodeDesc = rCodeDesc,
                            //    RequestPayload = JsonSerializer.Serialize(unsignedDataPayload8_1),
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
                                unsignedDataPayload8_1.comment += $" | API 請求錯誤：{badRequest.Value}";
                            }
                            else if (apiResponse.Result is NotFoundResult)
                            {
                                _logger.Error("❌ API 端點找不到");
                                unsignedDataPayload8_1.comment += " | API 端點找不到";
                            }
                            else
                            {
                                _logger.Error("❌ API 呼叫失敗，未知錯誤");
                                unsignedDataPayload8_1.comment += " | API 呼叫失敗";
                            }
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        _logger.Error(ex, "❌ HTTP 請求失敗");
                        unsignedDataPayload8_1.comment += $" | HTTP 錯誤：{ex.Message}";
                    }
                    catch (TaskCanceledException ex)
                    {
                        _logger.Error(ex, "❌ 請求逾時");
                        unsignedDataPayload8_1.comment += " | 請求逾時";
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "❌ API 呼叫發生未預期錯誤");
                        unsignedDataPayload8_1.comment += $" | 錯誤：{ex.Message}";
                    }

                    //if (response.Value.rCode == "0000")
                    //{
                    //    unsignedDataPayload8_1.comment += " API OK";
                    //}
                    //else
                    //{
                    //    unsignedDataPayload8_1.comment += $" API Failed {response.Value.rCode} - {response.Value.rCodeDesc}";
                    //}
                }
            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);
                unsignedDataPayload8_1.comment = $"SFTP upload failed: {errorCode} - {errorMsg}";
            }
            //_logger.Info("PresentOneBank: FTP upload succeeded. Path={0} Bank={1} Records={2} TotalAmt={3}", ftpFullPath, payeeBkCod, recordNum, totalAmtInt);
            return Ok(unsignedDataPayload8_1);
        }


        /// <summary>
        /// 預覽提示銀行的電子支票資料
        /// </summary>
        /// <param name="payeeBkCod"></param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<List<CheckInfoDB>>> PresentOneBankPreview(string payeeBkCod, string nextDay, CancellationToken ct = default)
        {
            UnsignedDataPayload8_1 unsignedDataPayload8_1 = new();            // 改善：把共用過濾條件抽成 baseQuery，避免重複、保持可讀性並在 DB 端執行統計
            var baseQuery = _context.CheckInfoDBs
                .AsNoTracking()
                .Where(
                c => (string.IsNullOrEmpty(payeeBkCod) || string.IsNullOrEmpty(c.payeeBkCod) ? false : c.payeeBkCod.Contains(payeeBkCod))
                && (c.checkstatus == "03" /*|| c.checkstatus == "02"*/)
                && c.txType3_1 == "00"
                && (string.IsNullOrEmpty(c.paidstatus) || c.paidstatus == "01")
                && c.prsnClrgD != null
                );

            var checkInfoDBList = await baseQuery
                .Where(c => string.Compare(c.prsnClrgD, nextDay) <= 0) // 對 yyyyMMdd 字串進行字典序比較
                .ToListAsync(ct);
            return Ok(checkInfoDBList);
        }

        /// <summary>
        /// (來自網頁) 8.0 API 提示通知 API 由「電子支票平台」發送到「提示銀行」
        /// </summary>
        /// <param name="unsignedDataPayload8_1"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<SignedData8_1ResponseMsg>> SendPresentOneBank([FromBody] UnsignedDataPayload8_1 unsignedDataPayload8_1, CancellationToken ct = default)
        {
            Func<Request<UnsignedDataPayload8_1>, CancellationToken, Task<ActionResult<SignedData8_1ResponseMsg>>> processFunc = async (x, token) =>
            {

                return await SendPresentOneBank1(/*unsignedDataPayload0*//* x.userUnsignedData*/x, token);
            };
           
           
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            BankCodeConverter.ConvertPayeeBKCod8To7(unsignedDataPayload8_1.payeeBkCod);

            Request<UnsignedDataPayload8_1> request = new();
            request.destID = BankCodeConverter.ConvertPayeeBKCod8To7(unsignedDataPayload8_1.payeeBkCod);
            request.sourceID = "9990250";
            request.seqNo = await _dictionaryService.HGETSeqNo("IssueController", "SendPresentOneBank");/*DateTime.Now.ToString("HHmmssffff");*/
            request.seqNo = request.seqNo.PadLeft(10, '0');

            request.transData.userUnsignedData = unsignedDataPayload8_1;


            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload8_1>, SignedData8_1ResponseMsg, SignedDataMsgDB>(
            request,
            processFunc,
            msg => JsonCloner.DeepClone<Request<UnsignedDataPayload8_1>, SignedData8_1ResponseMsg>(msg),
            msg => JsonCloner.DeepClone<Request<UnsignedDataPayload8_1>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs, ct);
            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            if (!success) return BadRequest(response);

            bool updateSuccess = await UpdateSignedDataResponse8Async<SignedData8_1ResponseMsg>(response.seqNo, response, ct);



            return Ok(response);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        private async Task<ActionResult<SignedData8_1ResponseMsg>> SendPresentOneBank1(Request<UnsignedDataPayload8_1> request, CancellationToken ct = default)
        {
            try
            {
                // 取得目標銀行 URL（若有）

                var payeeBkCod7 = BankCodeConverter.ConvertPayeeBKCod8To7(request.transData.userUnsignedData.payeeBkCod);

                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == payeeBkCod7, ct);
                
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                    fullUrlOrRelativePath = "https://localhost:7320";

                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/prsnClrgReq";

                          // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //var outgoingResult = await _helper.OutGoingSendPayloadXXSave1Async < UnsignedDataPayload0, SignedDataResponseMsg0>

                    //Request<UnsignedDataPayload7_1> request = new();
                    //request.destID = "9990250";
                    //request.sourceID = sourceID;
                    //request.userUnsignedData = unsignedDataPayload7_1;

                    var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload8_1, Identity_DbContext, SignedData8_1ResponseMsg>
                           (
                           fullUrlOrRelativePath,
                           _context,
                           request/*unsignedDataPayload7_1*/,
                           userSignedSignature: null,
                           endrserSignature: null,
                           ct: ct);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is BadRequestObjectResult badReq)
                    {
                        SignedData8_1ResponseMsg errorResponse = new SignedData8_1ResponseMsg
                        {
                            rCode = "0176",
                            rCodeDesc = TransactionStatusCodes.GetDescription("0176") //"交易傳送資料有誤"
                        };
                        return BadRequest(errorResponse);
                    }

                    return outgoingResult;
                }
                else
                {
                    SignedData8_1ResponseMsg errorResponse = new SignedData8_1ResponseMsg
                    {
                        rCode = "0136",
                        rCodeDesc = TransactionStatusCodes.GetDescription("0136")//"銀行代號格式不符或不可為空白"
                    };
                    return BadRequest(errorResponse);
                }

            }
            catch (Exception ex)
            {
                SignedDataResponseMsg0 errorResponse = new SignedDataResponseMsg0
                {
                    rCode = "0131",
                    rCodeDesc = "System Error: " + ex.Message
                };
                return BadRequest(errorResponse);
            }
        }



        #endregion 8.0 API

        #region 9.0 API 「確認回覆」API 訊息規格  bank---> center
        /// <summary>
        /// (來自銀行) 9.0 API 提供提示銀行於票據處理日 16:30~18:00 以「確認回覆」API 回覆提示交換明細檔予電子支票平台。回覆提示交換明細檔:參考附錄二之提出交換票據資料檔。
        /// </summary>
        /// <param name="signedDataMsg"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/prsnClrgConf")]
        //public async Task<ActionResult<SignedData9_1ResponseMsg>> ConfirmPresent(SignedDataMultiSignatureDto<Request<UnsignedDataPayload9_1>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedData9_1ResponseMsg>> ConfirmPresent(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload9_1>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload9_1>>();

            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload9_1>>>(signedDataMultiSignatureDto);

            string signature = signedDataMultiSignature.ToBase64<Signature>(signedDataMultiSignature.signatures[0]);

            Func<Request<UnsignedDataPayload9_1>, CancellationToken, Task<ActionResult<SignedData9_1ResponseMsg>>> processFunc = (req, token) => ConfirmPresent01(req, token);


            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload9_1>, SignedData9_1ResponseMsg, SignedDataMsgDB>(
             signedDataMultiSignature.payload,
             processFunc,
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload9_1>, SignedData9_1ResponseMsg>(msg),
             msg => JsonCloner.DeepClone<Request<UnsignedDataPayload9_1>, SignedDataMsgDB>(msg),
             _context.SignedDataMsgDBs, ct);


            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData9_1ResponseMsg>(signedDataMultiSignature.payload.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0131";
                response.rCodeDesc = "System Error: Failed to update response in DB.";
                return BadRequest(response);
            }

            return Ok(response);
        }
        private async Task<ActionResult<SignedData9_1ResponseMsg>> ConfirmPresent01(Request<UnsignedDataPayload9_1> request, CancellationToken ct = default) // 退回
        {
            SignedData9_1ResponseMsg signedData9_1ResponseMsg = new();

            //signedData3_1ResponseMsg = CreateResponse<SignedData3_1ResponseMsg>(signedDataMsg, /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData9_1ResponseMsg = CreateResponseFromRequest<SignedData9_1ResponseMsg>(request,
               /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
            signedData9_1ResponseMsg.txNo = request?.txNo;
            if (DateTimeHelpers.TryParseSignedTime(request.time, out var msgTime0))
            {
                if (!DateTimeHelpers.IsBetween16_30And18_00(msgTime0))
                {
                    signedData9_1ResponseMsg.rCode = "0144";
                    signedData9_1ResponseMsg.rCodeDesc = "Time window violation: only 16:30~18:00 allowed.";
                    return Ok(signedData9_1ResponseMsg);
                }
            }
            else
            {
                signedData9_1ResponseMsg.rCode = "0144";
                signedData9_1ResponseMsg.rCodeDesc = "Time window violation: only 16:30~18:00 allowed.";
                return Ok(signedData9_1ResponseMsg);
            }


            try
            {

                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                UnsignedDataPayload9_1 unsignedDataPayload9_1 = payloadObj;
                //"yyyy-MM-ddTHH:mm:ssZ"
                //DateTimeOffsetHelpers.TryParseIsoWithOffset(signedDataMsg.time, out DateTimeOffset msgTime);
                ////"yyyyMMdd"
                //DateTimeOffsetHelpers.TryParseIsoWithOffset(checkinfo.prsnClrgD, out DateTimeOffset prsnClrgTime);

                // mark out for the time being, since the date comparison logic is a bit complex and may need adjustments based on actual requirements and time zones
                //bool isNextDay = DateTimeOffsetHelpers.IsNextDay(request.time, unsignedDataPayload9_1.prsnClrgD, out DateTimeOffset msgTime, out DateTimeOffset prsnClrgDate);
                //if (!isNextDay)
                //{
                //    signedData9_1ResponseMsg.rCode = "0141";
                //    signedData9_1ResponseMsg.rCodeDesc = "Date Mismatch.";
                //    return Ok(signedData9_1ResponseMsg);
                //}
                var isBankCodeMatch = request.sourceID.Substring(0, 3) == unsignedDataPayload9_1.prsnClrgBkCod.Substring(2, 3);
                if (!isBankCodeMatch)
                {
                    signedData9_1ResponseMsg.rCode = "0142";
                    signedData9_1ResponseMsg.rCodeDesc = "BankCode Mismatch.";
                    return Ok(signedData9_1ResponseMsg);
                }
                // 檢查（非同步）
                // 替換原本只計數的段落，改為一次查回 count 與 amt 總和（單一 DB roundtrip）
                //var stats = await _context.CheckInfoDBs
                //    .Where(c => unsignedDataPayload9_1.prsnClrgD == c.prsnClrgD && unsignedDataPayload9_1.prsnClrgBkCod == c.payeeBkCod)
                //    .GroupBy(_ => 1)
                //    .Select(g => new
                //    {
                //        Count = g.Count(),
                //        SumAmt = g.Sum(x => (long)x.amt) // amt 是 int，轉 long 以避免溢位
                //    })
                //    .FirstOrDefaultAsync();

                //var count = stats?.Count ?? 0;
                //long totalAmt = stats?.SumAmt ?? 0;

                // 如果還要比對 client 傳入的總金額字串
                //if (!string.IsNullOrEmpty(unsignedDataPayload9_1.prsnClrgConfTotal) && long.TryParse(unsignedDataPayload9_1.prsnClrgConfTotal, out var expectedTotal))
                //{
                //    if (totalAmt != expectedTotal)
                //    {
                //        signedData9_1ResponseMsg.rCode = "0145";
                //        signedData9_1ResponseMsg.rCodeDesc = "Total amount mismatch.";
                //        return Ok(signedData9_1ResponseMsg);
                //    }
                //}

                //int count1 = int.TryParse(unsignedDataPayload9_1.prsnClrgConfN, out var tmpCount) ? tmpCount : 0;
                //if (count == count1)
                //{
                //    signedData9_1ResponseMsg.rCode = "0000";
                //    signedData9_1ResponseMsg.rCodeDesc = "Success";
                //    //return Ok(signedData8_1ResponseMsg);
                //}
                //else
                //{
                //    signedData9_1ResponseMsg.rCode = "0143";
                //    signedData9_1ResponseMsg.rCodeDesc = "Confirmation Number Mismatch.";
                //    return Ok(signedData9_1ResponseMsg);
                //}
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
                ct);
               
                //string fileContent = readResult.Content ?? string.Empty;


                // 若為固定寬度多筆紀錄，可用 FixedWidthSerializer.DeserializeList<T> 解析
                var records = FixedWidthSerializer.DeserializeList<PresentFTPRecord>(fileContent, allowIncompleteLast: false);
                foreach (var rec in records)
                {
                    if(rec != records.Last())
                    {
                       var result = await ProcessOnePresentFTPRecord9_1(rec, ct);
                    }
                        
                }
                // to do : 最後一筆是總計，若需要也可以處理
                return Ok(signedData9_1ResponseMsg);

            }
            catch (Exception ex)
            {
                signedData9_1ResponseMsg.rCode = "0131";
                signedData9_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                return Ok(signedData9_1ResponseMsg);
            }
        }


        private async Task<ActionResult<bool>> ProcessOnePresentFTPRecord9_1(PresentFTPRecord presentFTPRecord, CancellationToken ct = default)
        {
            try
            {
                CheckInfoDB checkInfoDBNew = new CheckInfoDB();
                checkInfoDBNew = _mapper.Map<PresentFTPRecord, CheckInfoDB>(presentFTPRecord);
                var checkInfoDBExisted = await _context.CheckInfoDBs
                   .FirstAsync(c => c.payeeBkCod == checkInfoDBNew.payeeBkCod && c.payingBkCod == checkInfoDBNew.payingBkCod && checkInfoDBNew.checkNo == c.checkNo, ct)
                   ;
                checkInfoDBExisted.checkstatus = "03";
                checkInfoDBExisted.paidstatus = "02";
                await _context.SaveChangesAsync(ct);


                var listExisted = await _context.PaidFTPRecordDBs.Where(e=>e.payeeBkCod == checkInfoDBNew.payeeBkCod && e.payingBkCod == checkInfoDBNew.payingBkCod && e.checkNo == checkInfoDBNew.checkNo).ToListAsync(ct);
                if (listExisted != null && listExisted.Count > 0)
                {
                    foreach(var item in listExisted)
                    {
                        _context.PaidFTPRecordDBs.Remove(item);
                    }
                    await _context.SaveChangesAsync(ct);
                }

                PaidFTPRecord paidFTPRecord = _mapper.Map<PaidFTPRecord>(presentFTPRecord);
                PaidFTPRecordDB paidFTPRecordDB = _mapper.Map<PaidFTPRecordDB>(paidFTPRecord);
                paidFTPRecordDB.PaidFTPRecordDate = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
                paidFTPRecordDB.Id = 0;
                await _context.PaidFTPRecordDBs.AddAsync(paidFTPRecordDB, ct);

                //_context.PaidFTPRecordDBs.Update(paidFTPRecordDB);

                await _context.SaveChangesAsync(ct);

                return Ok(true);
            }
            catch(Exception ex)
            {
                _logger.Error("ProcessOnePayload9_1: Exception occurred. Message={0}", ex.Message);
                return false;
            }
        }


        #endregion 9.0 API . 「確認回覆」API 訊息規格  bank---> center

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


        #region 10.0 API 「提回通知」API 訊息規格  center --->  bank
        /// <summary>
        /// 提回票據  10.0 API  提回通知 (POST銀行指定之 host/ECHECK_API/V1/msg/paidInfoReq)
        /// </summary>
        /// <param name="paidBkCod">提回銀行</param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<SignedData10_1ResponseMsg>> PaidOneBank(string paidBkCod, string nextDay, CancellationToken ct = default)
        {
            var payloadAct = await PaidOneBank0(paidBkCod, nextDay, ct);  //Processes payment information for a specified bank and date, aggregates the results, and uploads the data to
            var payload = payloadAct?.Value;
            if (payload != null && !payload.comment.Contains("no error"))
            {
                throw new Exception("Error occurred during PaidOneBank0 processing: " + payload.comment);
            }
            try
            {
                Request<UnsignedDataPayload10_1> request2 = new Request<UnsignedDataPayload10_1>
                {
                    sourceID = "9990250",
                    destID = paidBkCod,//request.destID,
                    seqNo = "9999001245",
                    txNo = null,
                    txType = null,
                    flagType = null,
                    
                }; //
                request2.transData.userUnsignedData = payload;
                var res = await SendPaidOneBank(request2, ct);  // send request to bank and get response
                return res;
            }
            catch (Exception ex)
            {
                SignedData9_1ResponseMsg errorResponse = new SignedData9_1ResponseMsg
                {
                    rCode = "0125",
                    rCodeDesc = "System Error: Destination bank URL not found." + ex.Message
                };
                return BadRequest(errorResponse);
            }
        }


        [HttpGet]
        private async Task<ActionResult<Dictionary<string, SignedData10_1ResponseMsg?>?>> PaidAllGroupByBankcode(string nextDay, CancellationToken ct = default)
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


            Dictionary<string, SignedData10_1ResponseMsg?> dic = new();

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
                var one = await PaidOneBank(group.PayingBkCod, nextDay, ct);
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
        private async Task<ActionResult<UnsignedDataPayload10_1>> PaidOneBank0(string paidBkCod, string nextDay, CancellationToken ct = default)
        {
            UnsignedDataPayload10_1 unsignedDataPayload10_1 = new();

            //var checkInfoDBList = await _context.CheckInfoDBs
            //    .Where(c => c.payingBkCod == paidBkCod && c.prsnClrgD == nextDay && c.checkstatus == "03")
            //    .ToListAsync();

            var paidFTPRecordDBList = await _context.PaidFTPRecordDBs
               .Where(c => c.payingBkCod == paidBkCod)
               .ToListAsync(ct);

            //var stats = await _context.CheckInfoDBs
            //    .Where(c => c.payeeBkCod == paidBkCod && c.prsnClrgD == nextDay && c.checkstatus == "03")
            //    .GroupBy(_ => 1)
            //    .Select(g => new
            //    {
            //        Count = g.Count(),
            //        SumAmt = g.Sum(x => (long)x.amt)
            //    })
            //    .FirstOrDefaultAsync();

            //int count = stats?.Count ?? 0;
            //long totalAmt = stats?.SumAmt ?? 0;

            var stats = await _context.PaidFTPRecordDBs
                .Where(c => c.payeeBkCod == paidBkCod )
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    SumAmt = g.Sum(x => (long)x.amt)
                })
                .FirstOrDefaultAsync(ct);

            int count = stats?.Count ?? 0;
            long totalAmt = stats?.SumAmt ?? 0;
            //unsignedDataPayload10_1 = new();
            unsignedDataPayload10_1.paidBkCod= paidBkCod;
            unsignedDataPayload10_1.paidInfoD = nextDay;
            unsignedDataPayload10_1.paidInfoN = count.ToString();
            unsignedDataPayload10_1.paidInfoTotal = totalAmt.ToString();
            unsignedDataPayload10_1.paidInfoFile = $"{paidBkCod}";
            unsignedDataPayload10_1.paidInfoFTP = _config["CenterSFTPServer"];
            unsignedDataPayload10_1.comment = "提回交換明細檔";
            unsignedDataPayload10_1.paidInfoFileTime = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-ddTHH:mm:sszzz");

           // var ftpFullPath = $"{unsignedDataPayload10_1.paidInfoFTP}/EC_b+7{paidBkCod}_FILE001.txt";

            var sb = new StringBuilder();
            int recordNum = 0;
            long totalAmtInt = 0;
            var errors = new List<string>();
            foreach (var checkInfoDB in paidFTPRecordDBList)
            {
                var paidFTPRecord = _mapper.Map<PaidFTPRecord>(checkInfoDB);
                var strPaidFTPRecord = FixedWidthSerializerLeftPad.Serialize<PaidFTPRecord>(paidFTPRecord);
                sb.Append(strPaidFTPRecord);
                recordNum++;
                totalAmtInt += checkInfoDB.amt;

                try
                {
                    var presentFTPRecord = _mapper.Map<PaidFTPRecord>(checkInfoDB);
                    var strPresentFTPRecord = FixedWidthSerializerLeftPad.Serialize<PaidFTPRecord>(paidFTPRecord);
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

            var presentFTPLastRecord = new PresentFTPLastRecord
            {
                totalN = recordNum.ToString().PadLeft(10, '0'),
                totalAmt = totalAmtInt.ToString().PadLeft(15, '0'),
            };
            sb.Append(FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>(presentFTPLastRecord));


            if (errors.Count() > 0)
            {
                unsignedDataPayload10_1.comment = string.Join("<br/>", errors);
                unsignedDataPayload10_1.comment.Substring(0, 80);
            }
            else
            {
                unsignedDataPayload10_1.comment = "no error --- 提示交換明細檔";
            }

            var payload = sb.ToString();


            var logger = LogManager.GetCurrentClassLogger();

            var (success, errorCode, errorMsg) =
                await IssueControllerFtpHelpers.UploadStringToSftpAsync(
                    host: unsignedDataPayload10_1.paidInfoFTP, //"192.168.10.107",
                    port: 22,
                    username: _config["CenterSFTPUsername"], //"sftpuser",
                    password: _config["CenterSFTPPassword"], //"REDACTED_CONFIGURE_LOCALLY",
                    remotePath: unsignedDataPayload10_1.paidInfoFile, //"/upload/test.txt",
                    content: payload, //"SFTP 測試內容",
                    logger: logger
                );
            if (success)
            {
                logger.Info("SFTP 上傳成功");
            }
            else
            {
                logger.Error("SFTP 上傳失敗：{0} - {1}", errorCode, errorMsg);

            }
             return Ok(unsignedDataPayload10_1);
        }



        private async Task<ActionResult<SignedData10_1ResponseMsg>> SendPaidOneBank(Request<UnsignedDataPayload10_1> request, CancellationToken ct = default) // 退回
        {
            SignedData10_1ResponseMsg signedDataResponseMsg0 = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            signedDataResponseMsg0 = CreateResponseFromRequest<SignedData10_1ResponseMsg>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ "交易成功");

            try
            {
                // 取得 payload（Request<T> 在程式中會有 userUnsignedData / userSignedPayload 等成員）
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");

                // 透過 AutoMapper 取得需要的型別（若 profile 有設定），或直接存取 payloadObj.checkInfo
                var checkinfo = payloadObj; // _mapper.Map<CheckInfo2_1>(payloadObj.checkInfo);

                // pass to InGoing controller
                // 準備要送出的訊息（SignedData2_1Msg） to bank
                var protectedHeader = new NIECheckCommon.Models.ProtectedHeader();
                try
                {
                    Request<UnsignedDataPayload10_1> request2 = new Request<UnsignedDataPayload10_1>
                    {
                        sourceID = "9990250",
                        destID = request.transData.userUnsignedData.paidBkCod,//request.destID,
                        txNo = request.txNo,
                        txType = /*request.txType*/"01",
                        flagType = request.flagType,
                    }; 
                    request2.transData.userUnsignedData = request.transData.userUnsignedData;
                    SignedDataMultiSignatureDto<Request<UnsignedDataPayload10_1>> signedDataMultiSignatureDto = new();
                    signedDataMultiSignatureDto.payload = request2;


                    var bank0 = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.transData.userUnsignedData.paidBkCod, ct);
                    string fullUrlOrRelativePath = bank0?.WebIP ?? string.Empty;
                    if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                        fullUrlOrRelativePath = "https://localhost:7321";

                    fullUrlOrRelativePath += "/ECHECK_API/V1/msg/paidInfoReq";
                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<Request<UnsignedDataPayload10_1>, Identity_DbContext, SignedData10_1ResponseMsg>
                            (fullUrlOrRelativePath,
                            _context,
                            request2,
                            userSignedSignature: null,
                            endrserSignature: null,
                            ct: ct);

                        signedDataResponseMsg0 = outgoingResult.Value;
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                            { //•	0136 - 銀行代號格式不符或不可為空白
                                rCode = "0136",
                                rCodeDesc = TransactionStatusCodes.GetDescription("0136")/*   "System Error: Call destination bank failed."*/
                            };// //
                            return BadRequest(errorResponse);
                        }

                    }
                    else
                    {
                        SignedDataResponseMsg errorResponse = new SignedDataResponseMsg
                        {
                            //•	0137 - 銀行帳號格式不符或不可為空白
                            rCode = "0124",
                            rCodeDesc = "System Error: Destination bank URL not found."
                        };
                        return BadRequest(errorResponse);
                    }

                }
                catch (Exception ex)
                {
                    SignedData10_1ResponseMsg errorResponse = new SignedData10_1ResponseMsg
                    {
                        rCode = "0125",
                        rCodeDesc = "System Error: Destination bank URL not found."
                    };
                    return BadRequest(errorResponse);
                }

                return Ok(signedDataResponseMsg0);
            }
            catch (Exception ex)
            {
                signedDataResponseMsg0.rCode = "0131";
                signedDataResponseMsg0.rCodeDesc = "System Error: " + ex.Message;
                return BadRequest(signedDataResponseMsg0);
            }
        }


        #endregion 10.0 API 「確認回覆」API 訊息規格  bank---> center


        #region API 11.1
        /// <summary>
        /// API 11.1 銀行開關關機通知 (center-->bank)
        /// </summary>
        /// <param name="unsignedDataPayload11_1"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<SignedData11_1ResponseMsg>> BankClose(UnsignedDataPayload11_1 unsignedDataPayload11_1, string bankCode, CancellationToken ct = default)
        //public async Task<ActionResult<SignedDataResponseMsg>> SendCheck(SignedDataPayload signedDataPayload)
        {
            Func<UnsignedDataPayload11_1, CancellationToken, Task<ActionResult<SignedData11_1ResponseMsg>>> processFunc = async (UnsignedDataPayload11_1, token) =>
            {

                return await BankClose1(unsignedDataPayload11_1, bankCode, token);


            };
            //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

            // save check info to local db

            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            var (success, response) = await HandleMessageAsync<UnsignedDataPayload11_1, SignedData11_1ResponseMsg, SignedDataMsgDB>(
            unsignedDataPayload11_1,
            processFunc,
            msg => JsonCloner.DeepClone<UnsignedDataPayload11_1, SignedData11_1ResponseMsg>(msg),
            msg => JsonCloner.DeepClone<UnsignedDataPayload11_1, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs, ct);
            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData11_1ResponseMsg>("", response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0363";
                response.rCodeDesc = TransactionStatusCodes.GetDescription("0363");  //"不明錯誤發生，請洽詢相關單位。";
                return BadRequest(response);
            }
            return Ok(response);
        }
        private async Task<ActionResult<SignedData11_1ResponseMsg>> BankClose1(UnsignedDataPayload11_1 unsignedDataPayload11_1, string bankCode, CancellationToken ct = default)
        {
            try
            {
                // 取得目標銀行 URL（若有）
                var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == bankCode, ct);
                string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;
                fullUrlOrRelativePath += "/ECHECK_API/V1/msg/notice";
                // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                {
                    //if (sig == null) sig = await _signedDataServiceWithDb.GetSignatureAsync(userSignedPayload, (await GetBankCredential()).Value, (await GetBankProtectedHeader()).Value);

                    var outgoingResult = await _helper.SendPayloadXXSave1Async<UnsignedDataPayload11_1, Identity_DbContext, SignedData11_1ResponseMsg>(
                        fullUrlOrRelativePath,
                        _context,
                        unsignedDataPayload11_1,
                        userSignedSignature: null,
                        endrserSignature: null,
                        ct: ct);

                    // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                    if (outgoingResult.Result is BadRequestObjectResult badReq)
                    {
                        SignedDataResponseMsg7_1 errorResponse = new SignedDataResponseMsg7_1
                        {
                            rCode = "0176",
                            rCodeDesc = TransactionStatusCodes.GetDescription("0176") //"交易傳送資料有誤"
                        };
                        return BadRequest(errorResponse);
                    }

                    return outgoingResult;
                }
                else
                {
                    SignedData11_3ResponseMsg errorResponse = new SignedData11_3ResponseMsg
                    {
                        rCode = "0136",
                        rCodeDesc = TransactionStatusCodes.GetDescription("0136")//"銀行代號格式不符或不可為空白"
                    };
                    return BadRequest(errorResponse);
                }

            }
            catch (Exception ex)
            {
                SignedData11_3ResponseMsg errorResponse = new SignedData11_3ResponseMsg
                {
                    rCode = "0363",
                    rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message//"不明錯誤發生，請洽詢相關單位。"
                };
                return BadRequest(errorResponse);
            }
        }
        #endregion API 11.1

        #region API 11.3
        /// <summary>
        /// API 11.3 (來自銀行) 銀行開關機通知
        /// </summary>
        /// <param name="signedDataMultiSignatureDto"></param>
        /// <returns></returns>
        [HttpPost("/ECHECK_API/V1/msg/notice")]
        //public async Task<ActionResult<SignedData11_3ResponseMsg>> CenterClose(SignedDataMultiSignatureDto<Request<UnsignedDataPayload11_3>> signedDataMultiSignatureDto)
        public async Task<ActionResult<SignedData11_3ResponseMsg>> CenterClose(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)
        {
            SignedDataMultiSignature<Request<UnsignedDataPayload11_3>> signedDataMultiSignature = signedDataMultiSignatureDto.ToGeneric<Request<UnsignedDataPayload11_3>>();

            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<MyPayload>>>(signedDataMultiSignatureDto);
            //var signedDataMultiSignature = _mapper.Map<SignedDataMultiSignature<Request<UnsignedDataPayload11_3>>>(signedDataMultiSignatureDto);

            // processFunc 接受 Request<UnsignedDataPayload2_1> 並回傳對應的 Task<ActionResult<...>>
            Func<Request<UnsignedDataPayload11_3>, CancellationToken, Task<ActionResult<SignedData11_3ResponseMsg>>> processFunc = (req, token) => CenterClose01(req, token);


            var (success, response) = await HandleMessageAsync<Request<UnsignedDataPayload11_3>, SignedData11_3ResponseMsg, SignedDataMsgDB>(
            signedDataMultiSignature.payload,
            processFunc,
            msg => JsonCloner.DeepClone<Request<UnsignedDataPayload11_3>, SignedData11_3ResponseMsg>(msg),
            msg => JsonCloner.DeepClone<Request<UnsignedDataPayload11_3>, SignedDataMsgDB>(msg),
            _context.SignedDataMsgDBs, ct);
            //var (success, response) = await HandleSignedDataAsync(signedDataMsg, processFunc);
            

            bool updateSuccess = await UpdateSignedDataResponseAsync<SignedData11_3ResponseMsg>(signedDataMultiSignature.payload.txNo, response, ct);
            if (!success) return BadRequest(response);
            if (!updateSuccess)
            {
                response.rCode = "0363";
                response.rCodeDesc = TransactionStatusCodes.GetDescription("0363");  //"不明錯誤發生，請洽詢相關單位。";
                return BadRequest(response);
            }

            return Ok(response);
        }

        private async Task<ActionResult<SignedData11_3ResponseMsg>> CenterClose01(Request<UnsignedDataPayload11_3> request, CancellationToken ct = default) // 退回
        {
            //SignedData4_1ResponseMsg signedData4_1ResponseMsg = new();

            //signedData4_1ResponseMsg = CreateResponse<SignedData4_1ResponseMsg, SignedData4_1Msg>(signedDataMsg,
            //    /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");


            SignedData11_3ResponseMsg signedData11_3ResponseMsg = new();

            // 使用反射友善的建立回應方法（Request<T> 並非 SignedDataMsgBase0）
            signedData11_3ResponseMsg = CreateResponseFromRequest<SignedData11_3ResponseMsg>(request,
                /*string rCode =*/ "0000", /*string rCodeDesc =*/ TransactionStatusCodes.GetDescription("0000"));
            //signedData2_1ResponseMsg.txNo = signedDataMsg.txNo;
            try
            {
                var payloadObj = request?.transData.userUnsignedData ?? throw new ArgumentException("Missing payload");
                // extract the check info
                var checkinfo = payloadObj/*.checkInfo10_1*/;

                // Do your processing with checkinfo here
                {
                    var result = await _dictionaryService.HSET("Bank:"+ request.transData.userUnsignedData.unitCod, "IsClose", request.txFlag);

                    if (result?.errorCode != "0")
                    {
                        signedData11_3ResponseMsg.rCode = "0363";
                        signedData11_3ResponseMsg.rCodeDesc = TransactionStatusCodes.GetDescription("0363");
                        return BadRequest(signedData11_3ResponseMsg);
                    }

                }

                // if the check is ok,  save to db and return success response
                return Ok(signedData11_3ResponseMsg);
            }
            catch (Exception ex)
            {
                //signedData10_1ResponseMsg.rCode = "0131";
                //signedData10_1ResponseMsg.rCodeDesc = "System Error: " + ex.Message;
                //return BadRequest(signedData10_1ResponseMsg);


                SignedData11_1ResponseMsg errorResponse = new SignedData11_1ResponseMsg
                {
                    rCode = "0363",
                    rCodeDesc = TransactionStatusCodes.GetDescription("0363") + "->" + ex.Message//"不明錯誤發生，請洽詢相關單位。"
                };
                return BadRequest(errorResponse);
            }

        }
        #endregion API 11.3

    }
}