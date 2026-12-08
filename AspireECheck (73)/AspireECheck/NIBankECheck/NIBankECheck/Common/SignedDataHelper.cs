using AutoMapper;
using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Concurrent;
using System.ComponentModel.Design;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIBankECheck.Common
{
    public interface ISignedDataHelper
    {
        //public Task<ActionResult<TResponse>> SendSignedPayload0Save1Async<TPayload, TResponse>(
        //     Identity_DbContextOut db,
        //     TPayload payload,
        //     string fullUrlOrRelativePath,
        //     Func<TPayload, SignedDataPayload> toSignedDataPayload,
        //     CancellationToken ct = default)
        //     where TPayload : UnsignedDataPayload0
        //     where TResponse : SignedDataResponseMsg0;


        //public Task<ActionResult<TResponse>> SendSignedPayloadXSave1Async<TPayload, TResponse>(
        //   string fullUrlOrRelativePath,
        //   Identity_DbContextOut db,
        //   TPayload payload,
        //   string? userSignedSignature = null,
        //   string? endrserSignature = null,
        //   CancellationToken ct = default) where TPayload : class
        //   where TResponse : class;

        //public Task<ActionResult<TResponse>> InGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //   string fullUrlOrRelativePath,
        //   Identity_DbContext db,
        //   TPayload payload,
        //   string? userSignedSignature = null,
        //   string? endrserSignature = null,
        //   CancellationToken ct = default)
        //   where TPayload : class
        //   where TResponse : class;


        //public Task<ActionResult<TResponse>> OutGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContextOut db,
        //TPayload payload,
        //string? userSignedSignature = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default) 
        //    where TPayload : class
        //   where TResponse : class;



        //public Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
        //   string fullUrlOrRelativePath,
        //   TDB db,
        //   TPayload payload,
        //   string? userSignedSignature = null,
        //   string? endrserSignature = null,
        //   CancellationToken ct = default)
        //   where TDB : DbContext
        //   where TPayload : class
        //   where TResponse : class;


        public Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
                  string fullUrlOrRelativePath,
                  TDB db,
                  NIECheckCommon.Models.ECheckModelsG.Request<TPayload> request,
                  string? userSignedSignature = null,
                  string? endrserSignature = null,
                  int maxAttempts = 1,
                  CancellationToken ct = default)
                  where TDB : DbContext
                  where TPayload : class
                  where TResponse : class;
    }

    public class SignedDataHelper : ISignedDataHelper
    {
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper;
        private readonly INIDictionaryService _dictionaryService;
        private readonly Identity_DbContext _contextIn;
        private readonly TokenRefreshService _tokenRefreshService;

        public SignedDataHelper(SignedDataService signedDataService, SignedDataServiceWithDb signedDataServiceWithDb, INIDictionaryService dictionaryService, Identity_DbContext context, IMapper mapper, TokenRefreshService tokenRefreshService)
        {
            _signedDataService = signedDataService ?? throw new ArgumentNullException(nameof(signedDataService));
            _signedDataServiceWithDb = signedDataServiceWithDb ?? throw new ArgumentNullException(nameof(signedDataServiceWithDb));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _dictionaryService = dictionaryService ?? throw new ArgumentNullException(nameof(dictionaryService));
            _contextIn = context ?? throw new ArgumentNullException(nameof(context));
            _tokenRefreshService = tokenRefreshService ?? throw new ArgumentNullException(nameof(tokenRefreshService));
        }

        /// <summary>
        /// Passed as SendHttpRequestAsync's refreshTokenAsync delegate (via PostToUrlAndLogAsync) at every
        /// call site below: on a 401 from the remote side, calls NIECheck's /api/Login/RefreshToken (via the
        /// already-existing TokenRefreshService, the same one TokenRefreshScheduler uses for its periodic
        /// background refresh) and returns the freshly-issued AccessToken so SendHttpRequestAsync can retry
        /// the same outbound request once with it. TokenRefreshService already persists the new Token/
        /// RefreshToken back into NIDictionary("NIECheckIP", ...) on success, so this doesn't need to do that
        /// itself - just report the new token back (or null on failure, so the original 401 is returned as-is).
        /// </summary>
        private async Task<string?> RefreshNIECheckTokenAsync(CancellationToken ct)
        {
            var result = await _tokenRefreshService.RefreshTokenAsync().ConfigureAwait(false);
            return result?.errorCode == "0" ? result.token : null;
        }

        #region Outbound resilience (circuit breaker)
        // A simple, process-wide, per-destination circuit breaker shared by every SendPayload*Async method
        // below. This bank's endpoints (InGoingController/OutGoingController) can receive many concurrent
        // incoming transactions that each independently need to call back out to the exchange platform (or,
        // for two-party bank-initiated flows, out to another participant); if that destination is down,
        // every one of those concurrent calls retrying independently just piles up slow, doomed outbound
        // requests instead of failing fast. Tracking consecutive failures per destination host and "opening"
        // the circuit for a cooldown period after a threshold lets every caller fail fast immediately once a
        // destination is known to be down, until a trial call is allowed through again.
        // (Mirrors the same mechanism added to NIECheck's copy of this class - the two are separate,
        // unshared files, not a NIECheckCommon type, so the fix has to be applied on both sides.)
        private static readonly ConcurrentDictionary<string, CircuitBreakerState> _circuitBreakers = new();
        private const int CircuitBreakerFailureThreshold = 5;
        private static readonly TimeSpan CircuitBreakerOpenDuration = TimeSpan.FromSeconds(30);

        private sealed class CircuitBreakerState
        {
            public int ConsecutiveFailures;
            public DateTimeOffset OpenUntilUtc = DateTimeOffset.MinValue;
        }

        /// <summary>
        /// Groups circuit-breaker state by destination host+scheme+port rather than the full URL, so a
        /// down counterparty trips the breaker for all of its endpoints at once instead of tracking each
        /// API path independently.
        /// </summary>
        private static string GetCircuitBreakerKey(string fullUrlOrRelativePath)
        {
            if (Uri.TryCreate(fullUrlOrRelativePath, UriKind.Absolute, out var uri))
                return uri.GetLeftPart(UriPartial.Authority);
            return fullUrlOrRelativePath ?? string.Empty;
        }

        private static bool IsCircuitOpen(string destinationKey, NLog.Logger logger)
        {
            if (_circuitBreakers.TryGetValue(destinationKey, out var state))
            {
                var openUntil = state.OpenUntilUtc;
                if (DateTimeOffset.UtcNow < openUntil)
                {
                    logger.Warn("Circuit breaker OPEN for {0} - failing fast without calling out (reopens after {1:o})",
                        destinationKey, openUntil);
                    return true;
                }
                else if (openUntil != DateTimeOffset.MinValue)
                {
                    // BUGFIX: the cooldown window just elapsed, but ConsecutiveFailures was left at
                    // whatever value tripped the breaker (>= CircuitBreakerFailureThreshold) - only
                    // RecordCircuitBreakerSuccess ever reset it back to 0. That meant the very next
                    // call after cooldown, if it failed even ONCE, immediately exceeded the threshold
                    // again in RecordCircuitBreakerFailure and re-opened the breaker for another full
                    // CircuitBreakerOpenDuration - never giving the destination a real half-open trial
                    // that needs a FRESH run of consecutive failures to re-trip. Resetting the counter
                    // here, right as the breaker transitions from open back to closed, gives it that
                    // clean slate.
                    Interlocked.Exchange(ref state.ConsecutiveFailures, 0);
                    state.OpenUntilUtc = DateTimeOffset.MinValue;
                }
            }
            return false;
        }

        private static void RecordCircuitBreakerSuccess(string destinationKey)
        {
            if (_circuitBreakers.TryGetValue(destinationKey, out var state))
            {
                Interlocked.Exchange(ref state.ConsecutiveFailures, 0);
                state.OpenUntilUtc = DateTimeOffset.MinValue;
            }
        }

        private static void RecordCircuitBreakerFailure(string destinationKey, NLog.Logger logger)
        {
            var state = _circuitBreakers.GetOrAdd(destinationKey, _ => new CircuitBreakerState());
            int failures = Interlocked.Increment(ref state.ConsecutiveFailures);
            if (failures >= CircuitBreakerFailureThreshold)
            {
                state.OpenUntilUtc = DateTimeOffset.UtcNow.Add(CircuitBreakerOpenDuration);
                logger.Warn("Circuit breaker TRIPPED for {0} after {1} consecutive failures - opening for {2}",
                    destinationKey, failures, CircuitBreakerOpenDuration);
            }
        }
        #endregion Outbound resilience (circuit breaker)

        //public async Task<ActionResult<TResponse>> SendSignedPayload0Save1Async<TPayload, TResponse>(
        // Identity_DbContextOut db,
        // TPayload payload,
        // //string signature,
        // //string srcBankCode,
        // //string destBankCode,
        // string fullUrlOrRelativePath,
        // //string txType,
        // Func<TPayload, SignedDataPayload> toSignedDataPayload,
        // CancellationToken ct = default)
        // where TPayload : UnsignedDataPayload0
        // where TResponse : SignedDataResponseMsg0
        //{
        //    if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //    if (toSignedDataPayload == null) throw new ArgumentNullException(nameof(toSignedDataPayload));
        //    if (db == null) throw new ArgumentNullException(nameof(db));

        //    var signedDataPayload = toSignedDataPayload(payload);

        //    var res = await _dictionaryService.HGET(/*_context,*/ "BankCredential", "_PayingBank");
        //    BankCredential bankCredential = JsonConvert.DeserializeObject<BankCredential>(res);
        //    var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
        //    NIECheckCommon.Models.ProtectedHeader protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1);

        //    //UnsignedDataPayload0 userSignedData0 = _mapper.Map<UnsignedDataPayload0>(signedDataPayload.userSignedPayload);
        //    //Request<UnsignedDataPayload0> request = new Request<UnsignedDataPayload0>();

        //    // Correct code:
        //    UnsignedDataPayload0 userSignedData0 = _mapper.Map<UnsignedDataPayload0>(signedDataPayload.userSignedPayload);
        //    Request<UnsignedDataPayload0> request0 = new Request<UnsignedDataPayload0>();
        //    request0.protectedHeader = protectedHeader;
        //    request0.bankCredential = bankCredential;


        //    request0.AddUnsignedData(userSignedData0);
        //    TResponse? response0 = await _signedDataServiceWithDb.PostToUrlAndLogAsync<UnsignedDataPayload0, TResponse>(
        //        db, fullUrlOrRelativePath, request0/*, bankCredential, protectedHeader *//*, ct*/);
        //    return response0;

        //}



        //public async Task<ActionResult<TResponse>> SendSignedPayloadXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContextOut db,
        //TPayload payload,
        //string? userSignedSignature  = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default)
        //where TPayload : class
        //where TResponse : class
        //{
        //    if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //    if (db == null) throw new ArgumentNullException(nameof(db));
        //    if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

        //    // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
        //    var res = await _dictionaryService.HGET(/*_context,*/ "BankCredential", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res)) return new BadRequestObjectResult("BankCredential not configured.");
        //    BankCredential bankCredential;
        //    try
        //    {
        //        bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
        //                         ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
        //    }

        //    var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res1)) return new BadRequestObjectResult("ProtectedHeader not configured.");
        //    NIECheckCommon.Models.ProtectedHeader protectedHeader;
        //    try
        //    {
        //        protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
        //                          ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
        //    }

        //    // 建立 Request<TPayload>
        //    var request0 = new Request<TPayload>
        //    {
        //        protectedHeader = protectedHeader,
        //        bankCredential = bankCredential
        //    };
        //    request0.AddUnsignedData(payload);
        //    request0.AddUserSignedSignature(userSignedSignature);
        //    request0.AddEndrserSignature(endrserSignature);

        //    TResponse? response0 = await _signedDataServiceWithDb.PostToUrlAndLogAsync<TPayload, TResponse>(
        //        db, fullUrlOrRelativePath, request0/*, bankCredential, protectedHeader *//*, ct*/);
        //    return response0;

        //}

        /// <summary>
        /// robust version of SendSignedPayloadXSave1Async with retry and error handling
        /// </summary>
        /// <typeparam name="TPayload"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="fullUrlOrRelativePath"></param>
        /// <param name="db"></param>
        /// <param name="payload"></param>
        /// <param name="userSignedSignature"></param>
        /// <param name="endrserSignature"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<ActionResult<TResponse>> OutGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        string fullUrlOrRelativePath,
        Identity_DbContextOut db,
        TPayload payload,
        string? userSignedSignature = null,
        string? endrserSignature = null,
        CancellationToken ct = default)
        where TPayload : class
        where TResponse : class
        {

            return  await SendPayloadXXSave1Async<TPayload, Identity_DbContextOut, TResponse>(
                fullUrlOrRelativePath,
                db,
                payload,
                userSignedSignature,
                endrserSignature,
                ct);



          
          
        }


       public async Task<ActionResult<TResponse>> InGoingSendPayloadXXSave1Async<TPayload, TResponse>(
       string fullUrlOrRelativePath,
       Identity_DbContext db,
       TPayload payload,
       string? userSignedSignature = null,
       string? endrserSignature = null,
       CancellationToken ct = default)
       where TPayload : class
       where TResponse : class
        {
            return  /*async Task<ActionResult<TResponse>>*/ await SendPayloadXXSave1Async<TPayload, Identity_DbContext, TResponse>(
          fullUrlOrRelativePath,
          db,
          payload,
          userSignedSignature,
          endrserSignature,
          ct);
        }

        #region not correct
        // not correct
        public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload,TDB, TResponse>(
          string fullUrlOrRelativePath,
          TDB db,
          TPayload payload,
          string? userSignedSignature = null,
          string? endrserSignature = null,
          CancellationToken ct = default)
          where TDB: DbContext
          where TPayload : class
          where TResponse : class
            {
                if (payload == null) return new BadRequestObjectResult("Payload is null.");
                if (db == null) throw new ArgumentNullException(nameof(db));
                if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

                // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
                BankCredential bankCredential = null;
                var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
                if (!string.IsNullOrWhiteSpace(res))
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }

                var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
                NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
                if (!string.IsNullOrWhiteSpace(res1))
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }

                // 建立 Request<TPayload>
                var request0 = new NIECheckCommon.Models.ECheckModelsG.Request<TPayload>
                {
                    //protectedHeader = protectedHeader,
                    //bankCredential = bankCredential
                };
                request0.AddUnsignedData(payload);
                if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
                if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

                // This method had no logging at all - failures were only visible via the returned
                // BadRequestObjectResult, with nothing in the logs to explain why.
                var logger = NLog.LogManager.GetCurrentClassLogger();
                logger.Info("SendPayloadXXSave1Async (TPayload overload): URL={0}, PayloadType={1}",
                    fullUrlOrRelativePath, typeof(TPayload).Name);

                // Retry policy (短暫重試)
                const int maxAttempts = 3;
                int attempt = 0;
                Exception? lastEx = null;
                TResponse? remoteResponse = null;
                string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

                while (attempt < maxAttempts && !ct.IsCancellationRequested)
                {
                    attempt++;
                    //if (attempt == 1) request0.flagType = false; else request0.flagType = true;

                    if (IsCircuitOpen(circuitKey, logger))
                    {
                        lastEx = new InvalidOperationException($"Circuit breaker open for '{circuitKey}' - too many recent consecutive failures.");
                        break;
                    }

                    try
                    {
                    logger.Info("Sending request to {0} (attempt {1}/{2})", fullUrlOrRelativePath, attempt, maxAttempts);
                    var AccessToken = await _dictionaryService.HGET(/*_context,*/ "NIECheckIP", "Token") ?? string.Empty;
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0,
                            bankCredential, protectedHeader, AccessToken, ct, refreshTokenAsync: RefreshNIECheckTokenAsync)
                            .ConfigureAwait(false);

                        logger.Info("Request succeeded, response type: {0}", remoteResponse?.GetType().Name ?? "null");
                        RecordCircuitBreakerSuccess(circuitKey);

                        // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
                        break;
                    }
                    catch (HttpRequestException httpEx)
                    {
                        lastEx = httpEx;
                        logger.Error(httpEx, "HTTP request failed (attempt {0}): StatusCode={1}, Message={2}",
                            attempt, httpEx.StatusCode?.ToString() ?? "Unknown", httpEx.Message);
                        RecordCircuitBreakerFailure(circuitKey, logger);
                        if (attempt >= maxAttempts) break;
                        await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                        continue;
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        logger.Warn("Operation cancelled");
                        return new BadRequestObjectResult("Operation cancelled.");
                    }
                    catch (Exception ex)
                    {
                        lastEx = ex;
                        logger.Error(ex, "Unexpected exception on attempt {0}: {1}", attempt, ex.GetType().Name);
                        RecordCircuitBreakerFailure(circuitKey, logger);
                        if (attempt >= maxAttempts) break;
                        await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                    }
                }

                // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
                if (remoteResponse != null)
                {
                    return new OkObjectResult(remoteResponse);
                }

                // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
                TResponse? fallback;
                try
                {
                    fallback = Activator.CreateInstance<TResponse>();
                    // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
                    var propRCode = typeof(TResponse).GetProperty("rCode");
                    var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
                    propRCode?.SetValue(fallback, "0131");
                    propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
                    logger.Error("Returning error response: {0}", lastEx?.Message ?? "No response");
                }
                catch
                {
                    fallback = null;
                }

                if (fallback != null)
                    return new BadRequestObjectResult(fallback);

                // 最後回傳通用錯誤
                return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }
        #endregion not correct
        #region correct
        // correct
        public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
                  string fullUrlOrRelativePath,
                  TDB db,
                  NIECheckCommon.Models.ECheckModelsG.Request<TPayload> request,
                  string? userSignedSignature = null,
                  string? endrserSignature = null,
                  int maxAttempts = 1,
                  CancellationToken ct = default)
                  where TDB : DbContext
                  where TPayload : class
                  where TResponse : class
        {
            if (request == null) return new BadRequestObjectResult("Payload is null.");
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

            // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
            BankCredential bankCredential = null;
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
            if (!string.IsNullOrWhiteSpace(res))
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }

            var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
            NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
            if (!string.IsNullOrWhiteSpace(res1))
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }

            // 建立 Request<TPayload>
            var request0 = request;
            if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
            if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

            // This overload (the one most call sites in InGoingController/OutGoingController actually
            // resolve to) had no logging at all - failures were only visible via the returned
            // BadRequestObjectResult, with nothing in the logs to explain why.
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadXXSave1Async (Request<T> overload): URL={0}, PayloadType={1}",
                fullUrlOrRelativePath, typeof(TPayload).Name);

            // Retry policy (短暫重試)
            //const int maxAttempts = 3;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;
            string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

            while (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                attempt++;
                {
                    request0.GetType().GetProperty("flagType")?.SetValue(request0, attempt > 1);
                }

                if (IsCircuitOpen(circuitKey, logger))
                {
                    lastEx = new InvalidOperationException($"Circuit breaker open for '{circuitKey}' - too many recent consecutive failures.");
                    break;
                }

                try
                {
                    logger.Info("Sending request to {0} (attempt {1}/{2})", fullUrlOrRelativePath, attempt, maxAttempts);
                    var AccessToken = await _dictionaryService.HGET(/*_context,*/ "NIECheckIP", "Token") ?? string.Empty;
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0,
                            bankCredential, protectedHeader, AccessToken, ct, refreshTokenAsync: RefreshNIECheckTokenAsync)
                            .ConfigureAwait(false);

                    logger.Info("Request succeeded, response type: {0}", remoteResponse?.GetType().Name ?? "null");
                    RecordCircuitBreakerSuccess(circuitKey);

                    // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
                    break;
                }
                catch (HttpRequestException httpEx)
                {
                    lastEx = httpEx;
                    logger.Error(httpEx, "HTTP request failed (attempt {0}): StatusCode={1}, Message={2}",
                        attempt, httpEx.StatusCode?.ToString() ?? "Unknown", httpEx.Message);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                    continue;// 繼續重試
                }
                /*
                 ct.IsCancellationRequested 的值
                        時間點	ct.IsCancellationRequested
                        建立後，50秒內	false
                        50秒到了（自動 timeout）	true
                        手動呼叫 cts.Cancel()	true
                 */
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    logger.Warn("Operation cancelled/timed out on attempt {0}/{1}", attempt, maxAttempts);
                    if (attempt == maxAttempts) throw; // 保留 stack trace
                    continue; // 繼續重試
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    logger.Error(ex, "Unexpected exception on attempt {0}: {1}", attempt, ex.GetType().Name);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                }
            }

            // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
            if (remoteResponse != null)
            {
                return new OkObjectResult(remoteResponse);
            }

            // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
            TResponse? fallback;
            try
            {
                fallback = Activator.CreateInstance<TResponse>();
                // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
                var propRCode = typeof(TResponse).GetProperty("rCode");
                var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
                propRCode?.SetValue(fallback, "A304");//A304
                propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "交易收受單位回應逾時.");
                logger.Error("Returning error response: {0}", lastEx?.Message ?? "交易收受單位回應逾時.");
            }
            catch
            {
                fallback = null;
            }

            if (fallback != null)
                return new BadRequestObjectResult(fallback);

            // 最後回傳通用錯誤
            return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }
        #endregion correct





        #region not used
        public async Task<ActionResult<TResponse>> SendPayloadXXSave1ExAsync<TPayload, TDB, TResponse>(
          string fullUrlOrRelativePath,
          TDB db,
          TPayload payload,
          string? userSignedSignature = null,
          string? endrserSignature = null,
          CancellationToken ct = default)
          where TDB : DbContext
          where TPayload : class
          where TResponse : class
        {
            if (payload == null) return new BadRequestObjectResult("Payload is null.");
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

            // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
            BankCredential bankCredential = null;
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
            if (!string.IsNullOrWhiteSpace(res))
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }

            var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
            NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
            if (!string.IsNullOrWhiteSpace(res1))
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }

            // 建立 Request<TPayload>
            var request0 = new NIECheckCommon.Models.ECheckModelsG.Request<TPayload>
            {
                //protectedHeader = protectedHeader,
                //bankCredential = bankCredential
            };
            request0.AddUnsignedData(payload);
            if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
            if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

            // No logging previously - same gap as the other two methods above.
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadXXSave1ExAsync: URL={0}, PayloadType={1}", fullUrlOrRelativePath, typeof(TPayload).Name);

            // Retry policy (短暫重試)
            const int maxAttempts = 3;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;
            string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

            while (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                attempt++;
                //if (attempt == 1) request0.flagType = false; else request0.flagType = true;

                if (IsCircuitOpen(circuitKey, logger))
                {
                    lastEx = new InvalidOperationException($"Circuit breaker open for '{circuitKey}' - too many recent consecutive failures.");
                    break;
                }

                try
                {
                    logger.Info("Sending request to {0} (attempt {1}/{2})", fullUrlOrRelativePath, attempt, maxAttempts);
                    var AccessToken = await _dictionaryService.HGET(/*_context,*/ "NIECheckIP", "Token") ?? string.Empty;
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, bankCredential, protectedHeader, AccessToken, ct, refreshTokenAsync: RefreshNIECheckTokenAsync)
                            .ConfigureAwait(false);

                    logger.Info("Request succeeded, response type: {0}", remoteResponse?.GetType().Name ?? "null");
                    RecordCircuitBreakerSuccess(circuitKey);

                    // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
                    break;
                }
                catch (HttpRequestException httpEx)
                {
                    lastEx = httpEx;
                    logger.Error(httpEx, "HTTP request failed (attempt {0}): StatusCode={1}, Message={2}",
                        attempt, httpEx.StatusCode?.ToString() ?? "Unknown", httpEx.Message);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                    continue;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    logger.Warn("Operation cancelled");
                    return new BadRequestObjectResult("Operation cancelled.");
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    logger.Error(ex, "Unexpected exception on attempt {0}: {1}", attempt, ex.GetType().Name);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                }
            }

            // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
            if (remoteResponse != null)
            {
                return new OkObjectResult(remoteResponse);
            }

            // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
            TResponse? fallback;
            try
            {
                fallback = Activator.CreateInstance<TResponse>();
                // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
                var propRCode = typeof(TResponse).GetProperty("rCode");
                var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
                propRCode?.SetValue(fallback, "0131");
                propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
                logger.Error("Returning error response: {0}", lastEx?.Message ?? "No response");
            }
            catch
            {
                fallback = null;
            }

            if (fallback != null)
                return new BadRequestObjectResult(fallback);

            // 最後回傳通用錯誤
            return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }
        #endregion not used


        //private static string Base64UrlEncode(string input)
        //{
        //    if (input == null) return string.Empty;
        //    var bytes = Encoding.UTF8.GetBytes(input);
        //    var base64 = Convert.ToBase64String(bytes);
        //    // URL-safe: '+' -> '-', '/' -> '_', remove '=' padding
        //    return base64.TrimEnd('=').Replace('+', '-').Replace('/', '_');
        //}



    }


}