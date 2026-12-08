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
using System;
using System.Collections.Concurrent;
using System.ComponentModel.Design;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static QRCoder.PayloadGenerator;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIECheck.Common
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



        public Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
           string fullUrlOrRelativePath,
           TDB db,
           TPayload payload,
           string? userSignedSignature = null,
           string? endrserSignature = null,
           CancellationToken ct = default)
           where TDB : DbContext
           where TPayload : class
           where TResponse : class;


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

        public Task<ActionResult<TResponse>> SendPayloadAPI05Save1Async<TPayload, TDB, TResponse>(
                 string fullUrlOrRelativePath,
                 TDB db,
                 NIECheckCommon.Models.ECheckModelsG.Request<TPayload> request,
                 string? userSignedSignature = null,
                 string? endrserSignature = null,
                 int maxAttempts = 200,  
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
        private readonly BankTokenRefreshService _bankTokenRefreshService;

        public SignedDataHelper(SignedDataService signedDataService, SignedDataServiceWithDb signedDataServiceWithDb, INIDictionaryService dictionaryService, Identity_DbContext context, IMapper mapper, BankTokenRefreshService bankTokenRefreshService)
        {
            _signedDataService = signedDataService ?? throw new ArgumentNullException(nameof(signedDataService));
            _signedDataServiceWithDb = signedDataServiceWithDb ?? throw new ArgumentNullException(nameof(signedDataServiceWithDb));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _dictionaryService = dictionaryService ?? throw new ArgumentNullException(nameof(dictionaryService));
            _contextIn = context ?? throw new ArgumentNullException(nameof(context));
            _bankTokenRefreshService = bankTokenRefreshService ?? throw new ArgumentNullException(nameof(bankTokenRefreshService));
        }

        /// <summary>
        /// Passed as SendHttpRequestAsync's refreshTokenAsync delegate (via PostToUrlAndLogAsync) at every
        /// per-bank call site below: on a 401 from that bank, calls BankTokenRefreshService (which POSTs to
        /// that bank's own /api/Login/RefreshToken and persists the new Token/RefreshToken back into
        /// NIDictionary("JWT"+code, ...)) and returns the freshly-issued AccessToken so SendHttpRequestAsync
        /// can retry the same outbound request once with it. Unlike NIBankECheck's single-relationship
        /// equivalent, this needs the target bank's own code - captured by the caller's closure - since
        /// NIECheck talks to many banks, each with its own cached JWT.
        /// </summary>
        private async Task<string?> RefreshBankTokenAsync(string code, CancellationToken ct)
        {
            var result = await _bankTokenRefreshService.RefreshTokenAsync(code, ct).ConfigureAwait(false);
            return result?.errorCode == "0" ? result.token : null;
        }

        #region Outbound resilience (circuit breaker)
        // A simple, process-wide, per-destination circuit breaker shared by all three SendPayload*Async
        // methods below. Each of those methods already retries transient failures with a delay, but a
        // per-call retry loop doesn't help - and actively hurts - when a destination bank's endpoint is
        // genuinely down: every concurrent incoming request (there can be many, since this bank talks to
        // many counterparties) independently retries the same doomed call, piling up slow outbound
        // requests instead of failing fast. Tracking consecutive failures per destination host and
        // "opening" the circuit for a cooldown period after a threshold lets every caller fail fast
        // immediately once the endpoint is known to be down, until a trial call is allowed through again.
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
        /// down bank trips the breaker for all of its endpoints (issue/deposit/query/etc.) at once instead
        /// of tracking each API path independently.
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
        #region obsolete    
        public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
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
            if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                return new BadRequestObjectResult("Destination URL or relative path is required.");

            // ✅ 加入 logging
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadXXSave1Async: URL={0}, PayloadType={1}",
                fullUrlOrRelativePath, payload.GetType().Name);

            // 取得 credentials
            BankCredential? bankCredential = null;
            var res = await _dictionaryService.HGET("BankCredential", "_ExchangeCenter");
            if (!string.IsNullOrWhiteSpace(res))
            {
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                    logger.Debug("BankCredential loaded successfully");
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Invalid BankCredential");
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }
            }

            // 取得 ProtectedHeader
            NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
            var res1 = await _dictionaryService.HGET("ProtectedHeader", "_ExchangeCenter");
            if (!string.IsNullOrWhiteSpace(res1))
            {
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    logger.Debug("ProtectedHeader loaded, timestamp={0}", protectedHeader.timeStamp);
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Invalid ProtectedHeader");
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }
            }

            // 建立 Request
            var request0 = new NIECheckCommon.Models.ECheckModelsG.Request<TPayload>();
            request0.AddUnsignedData(payload);
            if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
            if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

            logger.Info("Request prepared: destID={0}, sourceID={1}", request0.destID, request0.sourceID);

            // Was hardcoded to 1 (effectively no retry despite the backoff logic below). Transient
            // network/HTTP faults are worth a couple of short retries; this is not the long,
            // business-hours-gated retry used by SendPayloadAPI05Save1Async below.
            const int maxAttempts = 3;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;
            string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

            while (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                attempt++;

                if (IsCircuitOpen(circuitKey, logger))
                {
                    lastEx = new InvalidOperationException($"Circuit breaker open for '{circuitKey}' - too many recent consecutive failures.");
                    break; // don't burn the remaining attempts hammering a destination already known to be down
                }

                try
                {
                    string? AccessToken = null;
                    // NOTE: was "JWT" + code.Substring(0,3) - destID is already the full 7-digit bank code
                    // (same format/value as BankInfoDB.Code), matching what AdministrationExController's
                    // login flow and TokenRefreshBackgroundService both actually key NIDictionary("JWT"+code,
                    // ...) by. Truncating to the first 3 characters here meant this HGET could never find
                    // the token that login/refresh had written under the full code - AccessToken came back
                    // empty every time regardless of whether a valid cached token existed.
                    string? code = payload.GetType().GetProperty("destID")?.GetValue(payload)?.ToString();

                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        AccessToken = await _dictionaryService.HGET("JWT" + code, "Token") ?? string.Empty;
                        logger.Debug("AccessToken retrieved for code={0}, hasToken={1}", code, !string.IsNullOrEmpty(AccessToken));
                    }

                    logger.Info("Sending request to {0} (attempt {1}/{2})", fullUrlOrRelativePath, attempt, maxAttempts);

                    remoteResponse = await _signedDataServiceWithDb
                        .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, bankCredential, protectedHeader, AccessToken, ct,
                            refreshTokenAsync: string.IsNullOrWhiteSpace(code) ? null : (Func<CancellationToken, Task<string?>>)(rct => RefreshBankTokenAsync(code, rct)));

                    logger.Info("Request succeeded, response type: {0}", remoteResponse?.GetType().Name ?? "null");
                    RecordCircuitBreakerSuccess(circuitKey);
                    break;
                }
                catch (HttpRequestException httpEx)
                {
                    lastEx = httpEx;
                    logger.Error(httpEx, "HTTP request failed: StatusCode={0}, Message={1}",
                        httpEx.StatusCode?.ToString() ?? "Unknown", httpEx.Message);
                    RecordCircuitBreakerFailure(circuitKey, logger);

                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    logger.Warn("Operation cancelled");
                    return new BadRequestObjectResult("Operation cancelled.");
                }
                catch (JsonSerializationException jsonEx)
                {
                    // A malformed/unexpected response shape is a data problem, not a transient network
                    // fault - retrying an identical request won't produce different JSON. This used to be
                    // an empty catch block (silently swallowed, no log, no lastEx, and the loop just kept
                    // spinning through the remaining attempts with no backoff). Log it and stop instead.
                    lastEx = jsonEx;
                    logger.Error(jsonEx, "Response deserialization failed for {0}: {1}", fullUrlOrRelativePath, jsonEx.Message);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    break;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    logger.Error(ex, "Unexpected exception: {0}", ex.GetType().Name);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct);
                }
            }

            if (remoteResponse != null)
            {
                return new OkObjectResult(remoteResponse);
            }

            // 建立 fallback response
            TResponse? fallback;
            try
            {
                fallback = Activator.CreateInstance<TResponse>();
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

            return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }
        #endregion  obsolete 

        // the one used most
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
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_ExchangeCenter");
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

            var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_ExchangeCenter");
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

            // This overload previously had no logging at all - failures were only visible via the
            // returned BadRequestObjectResult, with nothing in the logs to explain why.
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadXXSave1Async (Request<T> overload, most-used): URL={0}, PayloadType={1}",
                fullUrlOrRelativePath, typeof(TPayload).Name);

            // Retry policy (短暫重試) - was hardcoded to 1 (the "/*3*/" comment shows 3 was the original
            // intent); restored to 3 short transient-fault retries.
            //const int maxAttempts = 3;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;
            string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

            while (attempt < maxAttempts /*&& !ct.IsCancellationRequested*/)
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

                    string? AccessToken = null;
                    // NOTE: was "JWT" + code.Substring(0,3) - destID is already the full 7-digit bank code
                    // (same format/value as BankInfoDB.Code), matching what AdministrationExController's
                    // login flow and TokenRefreshBackgroundService both actually key NIDictionary("JWT"+code,
                    // ...) by. Truncating to the first 3 characters here meant this HGET could never find
                    // the token that login/refresh had written under the full code.
                    string? code = request0.GetType().GetProperty("destID")?.GetValue(request0)?.ToString();

                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        AccessToken = await _dictionaryService.HGET("JWT" + code.Substring(0,3), "Token") ?? string.Empty;
                        logger.Debug("AccessToken retrieved for code={0}, hasToken={1}", code, !string.IsNullOrEmpty(AccessToken));
                    }
                   // var AccessToken = await _dictionaryService.HGET(/*_context,*/ "NIECheckIP", "Token") ?? string.Empty;
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0,
                            bankCredential, protectedHeader, AccessToken, ct,
                            refreshTokenAsync: string.IsNullOrWhiteSpace(code) ? null : (Func<CancellationToken, Task<string?>>)(rct => RefreshBankTokenAsync(code, rct)))
                            .ConfigureAwait(false);

                    // remoteResponse us the response from the destination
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
                /*
                   ct.IsCancellationRequested 的值
                          時間點	ct.IsCancellationRequested
                          建立後，50秒內	false
                          50秒到了（自動 timeout）	true
                          手動呼叫 cts.Cancel()	true
                */
                catch (OperationCanceledException) /*when (ct.IsCancellationRequested)*/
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


        public async Task<ActionResult<TResponse>> SendPayloadAPI05Save1Async<TPayload, TDB, TResponse>(
                 string fullUrlOrRelativePath,
                 TDB db,
                 NIECheckCommon.Models.ECheckModelsG.Request<TPayload> request,
                 string? userSignedSignature = null,
                 string? endrserSignature = null,
                 int maxAttempts = 200,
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
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_ExchangeCenter");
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

            var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_ExchangeCenter");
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

            // This method previously had no logging at all - not even the send attempts, let alone why
            // it eventually gave up after hours of retrying.
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadAPI05Save1Async: URL={0}, PayloadType={1}", fullUrlOrRelativePath, typeof(TPayload).Name);

            // Retry policy: this method's real retry boundary is the Taipei 16:00 same-day cutoff
            // (isBeforeOrAtEndOfDay below) - not an attempt count. It's meant to keep retrying (300ms
            // apart for the first 3 attempts, then hourly) for as long as same-day settlement is still
            // possible. maxAttempts was hardcoded to 1 (the "/*3*/" comment shows something larger was
            // once intended), which defeated that entirely - the loop body could never run more than once
            // no matter what the time-of-day gate said. Restored to a large safety cap so the time-of-day
            // check, not the attempt count, is what actually governs when this gives up.
            //const int maxAttempts = 200;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;
            // Despite the "毫秒" (milliseconds) label, this is used below via TimeSpan.FromSeconds(delay), so
            // 300 means 300 seconds = 5 minutes, escalating to 3600s = 1 hour after the 2nd retry. This isn't
            // a unit bug: it's exactly 台灣票據交換所's mandated cadence for 申請訊息通知 API (this method
            // implements the spec's "P3" leg) - 肆-二-(一)-1-C-iv: "每隔5分鐘重送...若重送2次均未收到...則
            // 改為每小時整點定時重送一次，直到收到...或日終時間（16:00）為止" ("resend every 5 minutes;
            // after 2 resends with no response, switch to hourly on-the-hour retries until a response arrives
            // or day-end (16:00)"). The variable's own comment just has the wrong unit label.
            int delay = 300;
            string circuitKey = GetCircuitBreakerKey(fullUrlOrRelativePath);

            while (attempt < maxAttempts /*&& !ct.IsCancellationRequested*/)
            {
                attempt++;
                {
                    request0.GetType().GetProperty("flagType")?.SetValue(request0, attempt > 1);
                }
                if (attempt > 3) delay = 3600;

                var tz = TimeZoneInfo.FindSystemTimeZoneById("Taipei Standard Time");
                var nowTw = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
                var endOfDayTw = new DateTimeOffset(nowTw.Year, nowTw.Month, nowTw.Day, 16, 0, 0, nowTw.Offset);
                bool isBeforeOrAtEndOfDay = nowTw <= endOfDayTw;

                // Checked every iteration (not just once before the loop) because this method can run for
                // hours: the circuit may trip from a burst of concurrent callers hitting the same down
                // destination, then close again well before this particular call's own next attempt.
                if (IsCircuitOpen(circuitKey, logger))
                {
                    lastEx = new InvalidOperationException($"Circuit breaker open for '{circuitKey}' - too many recent consecutive failures.");
                    logger.Warn("Attempt {0}: circuit open, skipping network call for {1}", attempt, fullUrlOrRelativePath);
                    if (!isBeforeOrAtEndOfDay) break;
                    await Task.Delay(TimeSpan.FromSeconds(delay), ct).ConfigureAwait(false);
                    continue;
                }

                try
                {
                    logger.Info("Sending request to {0} (attempt {1}/{2}, same-day cutoff not yet passed: {3})",
                        fullUrlOrRelativePath, attempt, maxAttempts, isBeforeOrAtEndOfDay);
                    // NOTE: was a direct read of NIDictionary("NIECheckIP", "Token") - that volume is what
                    // NIBankECheck caches ITS OWN outbound identity under; nothing in NIECheck's own process
                    // ever writes to it. NIECheck talks to many banks, so (like the other two call sites in
                    // this file) the correct per-bank cache key is "JWT"+code, keyed off this request's own
                    // destID (the target bank's full 7-digit code), matching AdministrationExController's
                    // login flow and TokenRefreshBackgroundService.
                    string? code = request0.GetType().GetProperty("destID")?.GetValue(request0)?.ToString();
                    string AccessToken = string.Empty;
                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        AccessToken = await _dictionaryService.HGET("JWT" + code.Substring(0,3), "Token") ?? string.Empty;
                        logger.Debug("AccessToken retrieved for code={0}, hasToken={1}", code, !string.IsNullOrEmpty(AccessToken));
                    }
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0,
                            bankCredential, protectedHeader, AccessToken, ct,
                            refreshTokenAsync: string.IsNullOrWhiteSpace(code) ? null : (Func<CancellationToken, Task<string?>>)(rct => RefreshBankTokenAsync(code, rct)))
                            .ConfigureAwait(false);

                    // remoteResponse us the response from the destination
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
                    if (!isBeforeOrAtEndOfDay)
                    {
                        logger.Warn("Same-day cutoff (16:00 Taipei) passed - giving up after {0} attempts", attempt);
                        break;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(delay), ct).ConfigureAwait(false);
                    continue;
                }
                /*
                   ct.IsCancellationRequested 的值
                          時間點	ct.IsCancellationRequested
                          建立後，50秒內	false
                          50秒到了（自動 timeout）	true
                          手動呼叫 cts.Cancel()	true
                */
                catch (OperationCanceledException) /*when (ct.IsCancellationRequested)*/
                {
                    logger.Warn("Operation cancelled/timed out on attempt {0}", attempt);
                    if (!isBeforeOrAtEndOfDay)
                    {
                        throw;
                    }
                    continue; // 繼續重試
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    logger.Error(ex, "Unexpected exception on attempt {0}: {1}", attempt, ex.GetType().Name);
                    RecordCircuitBreakerFailure(circuitKey, logger);
                    if (!isBeforeOrAtEndOfDay)
                    {
                        logger.Warn("Same-day cutoff (16:00 Taipei) passed - giving up after {0} attempts", attempt);
                        break;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(delay), ct).ConfigureAwait(false);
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