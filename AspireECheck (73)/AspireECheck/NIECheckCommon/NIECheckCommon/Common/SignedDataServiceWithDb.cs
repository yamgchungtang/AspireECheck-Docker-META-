using AutoMapper;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG;
using NIECheckCommon.shared;
using System;
using System.Net;
using System.Net.Http;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Map = NIECheckCommon.Models.ECheckModelsG;
using ProtectedHeader = NIECheckCommon.Models.ProtectedHeader;
namespace NIECheckCommon.Common
{
    /// <summary>
    /// HttpClient + DB logging: 序列化請求、POST、反序列化回應，並在 SignedDataMsgDB 中記錄 request/response。
    /// 現在 DbContext 不再由建構子注入；呼叫端需將具體 DbContext（例如 Identity_DbContext）傳入方法。
    /// </summary>
    public class SignedDataServiceWithDb
    {
        private readonly HttpClient _http;
        private readonly IMapper _mapper; // 新增
        private readonly ILogger<SignedDataServiceWithDb> _logger;
        public SignedDataServiceWithDb(HttpClient http, IMapper mapper, ILogger<SignedDataServiceWithDb> logger)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        #region not used, keep for reference
        /// <summary>
        /// 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="db"></param>
        /// <param name="fullUrlOrRelative"></param>
        /// <param name="request">protectedHeader, bankCredential are used</param>
        /// <param name="token"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<TResponse?> PostToUrlAndLog00Async<T , TResponse>(
            DbContext db, 
            string fullUrlOrRelative,
            Map.Request<T> request,
            string? token = null, // Added token parameter
            CancellationToken ct = default)
        where T : class
        where TResponse : class
        {
            if (db is null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelative))
                throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrlOrRelative));
            if (request is null) throw new ArgumentNullException(nameof(request));

            //var jsonRequest = JsonConvert.SerializeObject(request.GetSignedDataMultiSignatureEx());
            var jsonRequest = request.GetSignedDataMultiSignatureEx().ToBase64();

            // Resolve absolute Uri: accept absolute URL or relative path combined with HttpClient.BaseAddress
            Uri requestUri;
            if (Uri.TryCreate(fullUrlOrRelative, UriKind.Absolute, out var absUri))
            {
                requestUri = absUri;
            }
            else
            {
                if (_http.BaseAddress == null)
                    throw new InvalidOperationException("HttpClient.BaseAddress is null; cannot resolve relative URL. Set BaseAddress or provide an absolute URL.");
                // ensure relative path does not accidentally remove BaseAddress segments
                requestUri = new Uri(_http.BaseAddress, fullUrlOrRelative);
            }


            var dbEntry = new SignedDataMsgDB();
            

           // dbEntry = _mapper.Map(request, dbEntry);

            dbEntry = JsonCloner.DeepClone<Map.Request<T>, SignedDataMsgDB>(request);

            dbEntry.destID = request.destID;

            dbEntry.RequestDateTime = DateTimeOffset.UtcNow;
            dbEntry.msgCode = "Exchange:" + request.TransData.userUnsignedData?.GetType().FullName ?? typeof(T).FullName;
            dbEntry.msgJsonRequest = jsonRequest;

            // bizDate/rCode/rCodeDesc/checkStatus/time are all NOT NULL columns on SignedDataMsgDBs with no
            // C# default and no matching field on Request<T> for JsonCloner.DeepClone to populate them from -
            // see PrepareDbEntry's identical fix/comment below (this older sibling method,
            // PostToUrlAndLog00Async, builds its SignedDataMsgDB inline instead of via PrepareDbEntry, so it
            // needs the same seeding applied separately here).
            dbEntry.bizDate ??= DateTimeOffset.Now.ToString("yyyyMMdd");
            dbEntry.rCode ??= string.Empty;
            dbEntry.rCodeDesc ??= string.Empty;
            dbEntry.checkStatus ??= string.Empty;
            dbEntry.time ??= DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

            await db.Set<SignedDataMsgDB>().AddAsync(dbEntry, ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            try
            {
                using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content };
                httpReq.Headers.Accept.ParseAdd("application/json");
                if (!string.IsNullOrEmpty(token))
                {
                    httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
                using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);
                var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);




                // 更新 DB 紀錄（回覆）
                dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                dbEntry.msgJsonReply = respJson;
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                resp.EnsureSuccessStatusCode();
                return JsonConvert.DeserializeObject<TResponse>(respJson);
            }
            catch (Exception ex)
            {
                try
                {
                    dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                    dbEntry.msgJsonReply = JsonConvert.SerializeObject(new { error = ex.Message });
                    // Use CancellationToken.None: this is best-effort forensic logging of the
                    // failure itself, so it must not be aborted by the same cancellation (e.g.
                    // an already-aborted caller request) that caused ex in the first place.
                    await db.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception dbEx)
                {
                    LogDebug($"[{request.sourceID}_{request.seqNo}] Failed to log error to database: {dbEx.GetType().Name} - {dbEx.Message}");
                }
                throw;
            }
        }
        #endregion  not used, keep for reference
        #region PostToUrlAndLogAsync latest  using this
        public async Task<TResponse?> PostToUrlAndLogAsync<T, TResponse>(
        DbContext db,
        string fullUrlOrRelative,
        Map.Request<T> request,
        BankCredential? bankCredential = null,
        ProtectedHeader? protectedHeader0 = null,
        string? token = null,
        CancellationToken ct = default,
        Func<CancellationToken, Task<string?>>? refreshTokenAsync = null)
        where T : class
        where TResponse : class
        {
            // ✅ 輸入驗證
            if (db is null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelative))
                throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrlOrRelative));
            if (request is null) throw new ArgumentNullException(nameof(request));

            var requestId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
            SignedDataMsgDB dbEntry = null;
            HttpResponseMessage resp = null;

            try
            {
                // ✅ 準備請求體
                var httpBody = request.GetSignedDataMultiSignatureEx(bankCredential, protectedHeader0);
                var jsonRequest0 = httpBody.ToJsonString();
                var jsonRequest = httpBody.ToDto().ToJsonString();

                LogDebug($"[{request.sourceID}_{request.seqNo}] Request size: {jsonRequest.Length} bytes");

                // ✅ 解析 URI
                Uri requestUri = ResolveUri(fullUrlOrRelative);
                LogDebug($"[{request.sourceID}_{request.seqNo}] Target URI: {requestUri}");

                // ✅ 準備 DB 記錄
                dbEntry = PrepareDbEntry(request, jsonRequest0, request.sourceID, request.seqNo);
                dbEntry.objectName = request.GetType().FullName;
                // Last-resort defense (same as the identical clamp calls in OutGoingController.cs/
                // InGoingController.cs's UpdateSignedDataResponseAsync): objectName especially is
                // request.GetType().FullName, which for a closed generic request type (e.g.
                // ECheckTransferRequest<UserUnsignedData>) embeds the assembly-qualified name of its
                // generic type argument(s) and can run well past objectName's nvarchar(256) - this is
                // the FIRST SaveChangesAsync in the whole outbound relay pipeline (happens before the
                // HTTP call is even sent), so an unclamped overflow here throws SqlException '字串或
                // 二進位資料會被截斷' with no column name, several frames before any of the other
                // clamp sites downstream ever run.
                EntityStringLengthClamp.ClampStringLengths(dbEntry);
                await db.Set<SignedDataMsgDB>().AddAsync(dbEntry, ct).ConfigureAwait(false);
                try
                {
                    await db.SaveChangesAsync(ct).ConfigureAwait(false);
                }
                catch (DbUpdateConcurrencyException concurrencyEx)
                {
                    // BUGFIX: this SaveChangesAsync flushes EVERY pending change in the shared `db`
                    // context, not just dbEntry - including whatever the CALLER already mutated on a
                    // completely unrelated aggregate (e.g. checkInfoDBNew/userUnsignedData/discntInfo
                    // in AlterCheck01) but hasn't explicitly saved yet, when that caller triggers an
                    // outbound relay like this one (e.g. a MsgECheck notification) BEFORE its own
                    // PutCheckDBEx save. If that unrelated entity's [Timestamp] RowRevision has gone
                    // stale - another request already updated the same row - the whole batch, this
                    // audit-log insert included, fails here, aborting an entirely unrelated outbound
                    // call over someone else's bookkeeping. dbEntry.Id stays unset (this one log row
                    // doesn't get persisted), but the caller's own pending changes stay tracked/dirty
                    // exactly as they were, so its later explicit save still saves them correctly -
                    // only this relay's own audit trail for this attempt is lost, not any business
                    // data. Logging and continuing lets the actual outbound call still go out instead
                    // of failing the whole operation over someone else's stale token.
                    _logger.LogWarning(concurrencyEx,
                        "[{SourceID}_{SeqNo}] Lost an optimistic-concurrency race while saving the outbound " +
                        "request log entry for {Uri} - another entity sharing this DbContext had a stale " +
                        "RowRevision. Continuing without persisting this log row; the outbound call still proceeds.",
                        request.sourceID, request.seqNo, fullUrlOrRelative);
                }

                LogDebug($"[{request.sourceID}_{request.seqNo}] DB entry created: {dbEntry.Id}");

                // ✅ 發送 HTTP 請求
                resp = await SendHttpRequestAsync(request.sourceID, request.seqNo, jsonRequest, requestUri, token, ct, refreshTokenAsync);

                // ✅ 讀取回應
                var respJsonJWS = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                ////////////////un-wrap jws on response message///////////////////////////////////////////////////////////////
                //
                Map.SignedDataMultiSignatureDto? sdm = Map.SignedDataMultiSignatureDto.FromJson(respJsonJWS);

                //var vvv = Base64UrlHelper.Decode(sdm.payload);
                //var vvvv = System.Text.Encoding.UTF8.GetString(vvv);
                //var vvvvv = Convert.FromBase64String(vvvv);
                //var vvvvvv = Encoding.UTF8.GetString(vvvvv);

                //string json = Encoding.UTF8.GetString(Base64UrlHelper.Decode(sdm.payload));

                string? respJson = sdm == null ? respJsonJWS : Encoding.UTF8.GetString(Base64UrlHelper.Decode(sdm.payload)); 
                    //: Encoding.UTF8.GetString(Convert.FromBase64String(System.Text.Encoding.UTF8.GetString(Base64UrlHelper.Decode(sdm.payload))));
                // 


                // convert radix64 to normal
                //var bytes = Convert.FromBase64String(Base64UrlHelper.Decode(sdm.payload));
                //var decodedString = Encoding.UTF8.GetString(bytes);
                // convert radix64 to normal end

                //////////////////////////////////////////////////////////////////////////////////////////////////


                LogDebug($"[{request.sourceID}_{request.seqNo}] Response size: {respJson.Length} bytes, StatusCode: {resp.StatusCode}");

                // ✅ 更新 DB 回應記錄
                dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                dbEntry.msgJsonReply = respJson;
                //dbEntry.objectName = request.GetType();

                //dbEntry.ResponseStatusCode = (int)resp.StatusCode;
                // Same last-resort defense as the save above - msgJsonReply itself is nvarchar(max)
                // (unbounded) so it's not the risk here, but re-clamping is cheap and this covers any
                // other fixed-width column PrepareDbEntry/this method touches.
                EntityStringLengthClamp.ClampStringLengths(dbEntry);


                TResponse? parsedBody = null;
                try
                {
                    parsedBody = JsonConvert.DeserializeObject<TResponse>(respJson);

                    // BUGFIX: GetProperty(...) returns null when TResponse doesn't declare that
                    // property at all (as opposed to the property existing but its VALUE being
                    // null) - calling .GetValue(...) on that null PropertyInfo throws
                    // NullReferenceException immediately, which used to be silently swallowed by
                    // the catch below. Because rCode/rCodeDesc/checkStatus all live in this one
                    // try, a TResponse missing the rCode property used to abort the whole block
                    // and skip rCodeDesc/checkStatus too - including checkStatus, even though it
                    // was specifically hardened (below) against exactly this kind of silent
                    // failure. Guard all three the same way: check the PropertyInfo itself exists
                    // before dereferencing, and use ?. so a null VALUE just skips the assignment
                    // instead of throwing.
                    var rCodeProp = parsedBody.GetType().GetProperty("rCode");
                    if (rCodeProp != null)
                    {
                        var v = rCodeProp.GetValue(parsedBody)?.ToString();
                        if (v != null) dbEntry.rCode = v.Truncate(4);
                    }

                    var rCodeDescProp = parsedBody.GetType().GetProperty("rCodeDesc");
                    if (rCodeDescProp != null)
                    {
                        var v = rCodeDescProp.GetValue(parsedBody)?.ToString();
                        if (v != null) dbEntry.rCodeDesc = v.Truncate(300);
                    }

                    var v1 = parsedBody.GetType().GetProperty("checkStatus");
                    // v1 != null only confirms the checkStatus PROPERTY exists on TResponse -
                    // it says nothing about whether its VALUE is null, which is routine for response
                    // types that carry the property but don't always populate it (unlike rCode/
                    // rCodeDesc above, which are [Required] on ECheckTransferResponseBase and so
                    // always populated on a conforming response). GetValue(...).ToString() used to
                    // throw NullReferenceException whenever the value was null, silently swallowed by
                    // the catch below - so dbEntry.checkStatus just quietly never got set, with
                    // nothing logged. The null-conditional ?. lets a null value simply skip the
                    // assignment instead of throwing.
                    if (v1 != null)
                    {
                        var v = v1.GetValue(parsedBody)?.ToString();
                        if (v != null) dbEntry.checkStatus = v.Truncate(120);
                    }
                }
                catch { /* not a parseable TResponse body - fall through to EnsureSuccessStatusCode() */ }


                try
                {
                    await db.SaveChangesAsync(ct).ConfigureAwait(false);
                    LogDebug($"[{request.sourceID}_{request.seqNo}] DB response logged");
                }
                catch (DbUpdateConcurrencyException concurrencyEx)
                {
                    // Same shared-context race as the save above, now for the reply-update half of
                    // this audit-log row. respJson/parsedBody are already fully read and ready to
                    // return below, so losing this one save doesn't affect the actual response this
                    // method hands back to its caller - only this attempt's audit trail for the
                    // reply is incomplete.
                    _logger.LogWarning(concurrencyEx,
                        "[{SourceID}_{SeqNo}] Lost an optimistic-concurrency race while saving the outbound " +
                        "response log entry for {Uri} - another entity sharing this DbContext had a stale " +
                        "RowRevision. Continuing; the already-received response is still returned as-is.",
                        request.sourceID, request.seqNo, fullUrlOrRelative);
                }

                // ✅ 檢查 HTTP 成功狀態
                if (!resp.IsSuccessStatusCode)
                {
                    // BUGFIX: EnsureSuccessStatusCode() used to run unconditionally here and throw
                    // HttpRequestException the instant the status was non-2xx - discarding respJson,
                    // which we'd JUST read above and already logged to dbEntry.msgJsonReply. For an
                    // application-level rejection (e.g. NIECheck's IssueController validating the
                    // request and returning BadRequest(signedDataResponseMsg) with a real rCode/
                    // rCodeDesc explaining WHY), respJson is a perfectly well-formed TResponse body -
                    // it's just wrapped in a 400 status. Throwing away that body meant the caller
                    // (SendPayloadXXSave1Async's retry loop in SignedDataHelper.cs) only ever saw
                    // HttpRequestException's generic "Response status code does not indicate
                    // success: 400 (Bad Request)." text, retried twice more for nothing (a business
                    // rejection isn't transient), then exhausted retries and stamped the response
                    // with a hardcoded rCode="A304" ("counterparty timeout") - mislabeling a genuine
                    // rejection as a tolerable timeout, which IssueController.cs elsewhere treats as
                    // retryable/acceptable ("if (rCode == A304) goto overtimeSuccess;"). Fixed by
                    // trying to parse respJson as TResponse first; if NIECheck sent back a real,
                    // populated business response (non-empty rCode), we return THAT instead of
                    // throwing, so the real rCode/rCodeDesc reaches the caller unmodified and no
                    // retry/A304 relabeling happens at all. Only if respJson doesn't parse as a
                    // proper TResponse (truly malformed body, empty body, an upstream proxy's HTML
                    // error page, etc.) do we fall back to the original EnsureSuccessStatusCode()
                    // throw, preserving the original behavior for that case.
                    TResponse? parsedErrorBody = null;
                    try
                    {
                        parsedErrorBody = JsonConvert.DeserializeObject<TResponse>(respJson);
                    }
                    catch { /* not a parseable TResponse body - fall through to EnsureSuccessStatusCode() */ }

                    var rCodeProp = typeof(TResponse).GetProperty("rCode");
                    var rCodeValue = rCodeProp?.GetValue(parsedErrorBody) as string;
                    if (parsedErrorBody != null && !string.IsNullOrWhiteSpace(rCodeValue))
                    {
                        _logger.LogWarning(
                            "[{SourceID}_{SeqNo}] Remote returned HTTP {StatusCode} but with a structured business response (rCode={RCode}); returning it as-is instead of throwing.",
                            request.sourceID, request.seqNo, (int)resp.StatusCode, rCodeValue);
                        return parsedErrorBody;
                    }

                    resp.EnsureSuccessStatusCode();

                    //await db.SaveChangesAsync(ct).ConfigureAwait(false);
                    //LogDebug($"[{request.sourceID}_{request.seqNo}] DB response logged");
                }

                // ✅ 反序列化回應
                var result = JsonConvert.DeserializeObject<TResponse>(respJson);
                LogDebug($"[{request.sourceID}_{request.seqNo}] Response deserialized successfully");
                return result;
            }
            catch (HttpRequestException httpEx)
            {
                _logger.LogWarning(httpEx, "[{SourceID}_{SeqNo}] HTTP request to {Uri} failed.", request.sourceID, request.seqNo, fullUrlOrRelative);
                await LogErrorToDbAsync(db, dbEntry, request.sourceID, request.seqNo, httpEx, CancellationToken.None);
                throw;
            }
            catch (JsonSerializationException jsonEx)
            {
                _logger.LogError(jsonEx, "[{SourceID}_{SeqNo}] Failed to serialize/deserialize request or response for {Uri}.", request.sourceID, request.seqNo, fullUrlOrRelative);
                await LogErrorToDbAsync(db, dbEntry, request.sourceID, request.seqNo, jsonEx, CancellationToken.None);
                throw;
            }
            catch (OperationCanceledException timeoutEx)
            {
                // 不再假設固定的逾時秒數 - SendOnceAsync 已經不會另外建立自己的
                // CancellationTokenSource 了，逾時／取消的時限完全由呼叫端傳入的 ct 決定（可能是
                // Controller 自己的 CancellationTokenSource，也可能只剩 HttpClient.Timeout 這個
                // 預設界限），這裡無法得知究竟是哪一個來源、經過了多久才取消。
                var timeoutMsg = "HTTP request was canceled or timed out (caller-provided CancellationToken).";
                _logger.LogWarning(timeoutEx, "[{SourceID}_{SeqNo}] {TimeoutMsg} calling {Uri}.", request.sourceID, request.seqNo, timeoutMsg, fullUrlOrRelative);
                await LogErrorToDbAsync(db, dbEntry, request.sourceID, request.seqNo, new TimeoutException(timeoutMsg, timeoutEx), CancellationToken.None);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{SourceID}_{SeqNo}] Unexpected error calling {Uri}: {ExType}.", request.sourceID, request.seqNo, fullUrlOrRelative, ex.GetType().Name);
                await LogErrorToDbAsync(db, dbEntry, request.sourceID, request.seqNo    , ex, CancellationToken.None);
                throw;
            }
            finally
            {
                resp?.Dispose();
            }
        }

        // ✅ 輔助方法

        /// <summary>
        /// 解析並驗證請求 URI
        /// </summary>
        private Uri ResolveUri(string fullUrlOrRelative)
        {
            if (Uri.TryCreate(fullUrlOrRelative, UriKind.Absolute, out var absUri))
            {
                return absUri;
            }

            if (_http.BaseAddress == null)
                throw new InvalidOperationException(
                    "HttpClient.BaseAddress is null; cannot resolve relative URL. Set BaseAddress or provide an absolute URL.");

            return new Uri(_http.BaseAddress, fullUrlOrRelative);
        }

        /// <summary>
        /// 準備 DB 記錄
        /// </summary>
        private SignedDataMsgDB PrepareDbEntry<T>(Map.Request<T> request, string jsonRequest, string sourceID,string seqNo) where T : class
        {
            try
            {
                var dbEntry = JsonCloner.DeepClone<Map.Request<T>, SignedDataMsgDB>(request);
                dbEntry.destID = request.destID;
                dbEntry.RequestDateTime = DateTimeOffset.UtcNow;
                dbEntry.msgCode = "Exchange:" + (request.TransData.userUnsignedData?.GetType().FullName ?? typeof(T).FullName);
                dbEntry.msgJsonRequest = jsonRequest;
                dbEntry.sourceID = sourceID;
                dbEntry.seqNo = seqNo;

                // bizDate/rCode/rCodeDesc/checkStatus/time are all NOT NULL columns on SignedDataMsgDBs with
                // no C# default (see the identical fix/comment in OutGoingController/InGoingController/
                // IssueController's own HandleMessageAsync - this is the same SignedDataMsgDB-logging pattern,
                // just reached via a different path: SendPayloadXXSave1Async -> PostToUrlAndLogAsync ->
                // PrepareDbEntry, for the *outbound relay* leg rather than the initial inbound-request log).
                // rCode/rCodeDesc only exist on ECheckTransferResponseBase (the response side), not on
                // Request<T> (this method's own request parameter) - and bizDate/checkStatus/time aren't
                // populated by JsonCloner.DeepClone(request) either, since Request<T> has no matching
                // [JsonProperty]-named fields for any of them. Left unset, SQL Server rejected the insert
                // ("Cannot insert NULL value into column 'bizDate'..."). Seeded the same placeholders as the
                // other fix sites: today's business date for bizDate, "" for the others (matching rev38's own
                // migration-time default), and the "yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm" format from time's own
                // doc comment.
                dbEntry.bizDate ??= DateTimeOffset.Now.ToString("yyyyMMdd");
                dbEntry.rCode ??= string.Empty;
                dbEntry.rCodeDesc ??= string.Empty;
                dbEntry.checkStatus ??= string.Empty;
                dbEntry.time ??= DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

                return dbEntry;
            }
            catch (Exception ex)
            {
                LogDebug($"[{sourceID}_{seqNo}] Failed to prepare DB entry: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 發送 HTTP 請求（帶超時和重試）。若對方回應 401（權杖過期/無效）且呼叫端提供了
        /// <paramref name="refreshTokenAsync"/>，會先刷新權杖一次，再用新權杖重送同一個請求一次 -
        /// 而不是直接把 401 往上拋，讓呼叫端誤以為是簽章或業務錯誤。
        /// </summary>
        /// <param name="refreshTokenAsync">
        /// 取得新權杖的委派（例如呼叫 NIECheck 的 /api/Login/RefreshToken 並回傳新的 AccessToken）。
        /// 回傳 null 或空字串表示刷新失敗，此時原本的 401 回應會照樣回傳給呼叫端。未提供時（null）
        /// 行為與原本一樣，遇到 401 不會重試 - 這裡不知道、也不該知道權杖是怎麼刷新的，那是呼叫端
        /// （例如 NIBankECheck 的 SignedDataHelper，透過 TokenRefreshService）的責任。
        /// </param>
        private async Task<HttpResponseMessage> SendHttpRequestAsync(
            string sourceID,
            string seqNo,
            string jsonRequest,
            Uri requestUri,
            string? token,
            CancellationToken ct,
            Func<CancellationToken, Task<string?>>? refreshTokenAsync = null)
        {
            var resp = await SendOnceAsync(sourceID, seqNo, jsonRequest, requestUri, token, ct).ConfigureAwait(false);

            if (resp.StatusCode != HttpStatusCode.Unauthorized || refreshTokenAsync is null)
            {
                return resp;
            }

            LogDebug($"[{sourceID}_{seqNo}] Received 401 Unauthorized - attempting one token refresh + retry.");

            string? newToken;
            try
            {
                newToken = await refreshTokenAsync(ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogDebug($"[{sourceID}_{seqNo}] Token refresh threw: {ex.Message} - returning original 401 response.");
                return resp;
            }

            if (string.IsNullOrWhiteSpace(newToken))
            {
                LogDebug($"[{sourceID}_{seqNo}] Token refresh returned no token - returning original 401 response.");
                return resp;
            }

            // 舊的 401 回應已經沒用了 - 換上新權杖後重送同一個請求（僅重試一次，避免無限迴圈：若新權杖
            // 仍然換來 401，就把那次的回應原樣回傳，不再繼續刷新）。
            resp.Dispose();
            LogDebug($"[{sourceID}_{seqNo}] Retrying with refreshed token.");
            return await SendOnceAsync(sourceID, seqNo, jsonRequest, requestUri, newToken, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// 建立並送出單次 HTTP 請求，不含 401 重試邏輯 - 供 SendHttpRequestAsync 在初次呼叫與換權杖
        /// 後的重試呼叫共用，避免重複建立 HttpRequestMessage 的程式碼。
        /// 逾時／取消完全交由呼叫端傳入的 <paramref name="ct"/> 決定 - 這裡不再另外建立內部的
        /// CancellationTokenSource，也不假設任何固定秒數：時限多長、是否會逾時，由呼叫端
        /// （例如 Controller 自己建立的 CancellationTokenSource，一路透過 PostToUrlAndLogAsync /
        /// SendHttpRequestAsync 傳進來）決定；若呼叫端傳入 CancellationToken.None/default，
        /// 就只剩 HttpClient.Timeout（此處未設定，為預設的 100 秒）這個界限。
        /// </summary>
        private async Task<HttpResponseMessage> SendOnceAsync(
            string sourceID,
            string seqNo,
            string jsonRequest,
            Uri requestUri,
            string? token,
            CancellationToken ct)
        {
            using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
            using var httpReq = new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content };

            // ✅ 設置標頭
            httpReq.Headers.Accept.ParseAdd("application/json");
            httpReq.Headers.Add("X-sourceID", sourceID);
            httpReq.Headers.Add("X-seqNo", seqNo);

            // ✅ 添加自訂標頭（如果存在）
            if (!string.IsNullOrEmpty(token))
            {
                httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
              
            }

            // ✅ 添加業務邏輯相關的自訂標頭
            if (jsonRequest.Length > 0)
            {
                httpReq.Content?.Headers.ContentLength = Encoding.UTF8.GetByteCount(jsonRequest);
            }

            LogDebug($"[{sourceID}_{seqNo}] Sending HTTP POST to {sourceID}_{seqNo}");

            // ✅ 使用 30 秒超時
            //using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            //using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, ct);

            //try
            //{
            //    var res =  await _http.SendAsync(httpReq, /*ct*/linkedCts.Token).ConfigureAwait(false);
            //    return res;

            //    //return await _http.SendAsync(httpReq, linkedCts.Token).ConfigureAwait(false);
            //}
            try
            {
                var res = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);
                return res;
            }
            catch (OperationCanceledException)
            {
                LogDebug($"[{sourceID}_{seqNo}] HTTP request cancelled");
                throw;
            }
        }

        /// <summary>
        /// 將錯誤記錄到資料庫
        /// </summary>
        private async Task LogErrorToDbAsync(
            DbContext db,
            SignedDataMsgDB dbEntry,
            string sourceID,
            string seqNo,
            Exception ex,
            CancellationToken ct)
        {
            if (dbEntry == null)
            {
                LogDebug($"[{sourceID}_{seqNo}] DB entry is null, cannot log error");
                return;
            }

            try
            {
                dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;

                // BUGFIX: don't clobber a real response body that was already captured (and
                // already saved via the SaveChangesAsync a few lines above this call site) before
                // this exception was thrown - e.g. resp.EnsureSuccessStatusCode() throwing
                // HttpRequestException because a non-2xx response's body didn't parse as a
                // business TResponse with a usable rCode. dbEntry.msgJsonReply at that point
                // already holds the real raw response text; overwriting it with a generic
                // "{error:{message:...}}" wrapper destroyed exactly the forensic detail
                // (malformed body, a proxy's HTML error page, an unexpected shape) that's most
                // useful for debugging *that* failure mode. Only synthesize an error body when
                // there is no real response recorded yet - e.g. the request was never sent at all
                // because a serialization/URI-resolution error was thrown before the HTTP call
                // happened, so msgJsonReply is still unset.
                if (string.IsNullOrEmpty(dbEntry.msgJsonReply))
                {
                    dbEntry.msgJsonReply = BuildDetailedErrorJson(ex, sourceID, seqNo);
                }
                dbEntry.ResponseStatusCode = GetHttpStatusCode(ex);
                //dbEntry.IsError = true;

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                LogDebug($"[{sourceID}_{seqNo}] Error logged to database");
            }
            catch (DbUpdateException dbEx)
            {
                LogDebug($"[{sourceID}_{seqNo}] Failed to log error to database: {dbEx.Message}\nInner: {dbEx.InnerException?.Message}");
            }
            catch (Exception dbEx)
            {
                LogDebug($"[{sourceID}_{seqNo}] Unexpected error during error logging: {dbEx.GetType().Name} - {dbEx.Message}");
            }
        }

        /// <summary>
        /// 構建詳細的結構化錯誤 JSON
        /// </summary>
        private static string BuildDetailedErrorJson(Exception ex, string sourceID,string seqNo)
        {
            try
            {
                var errorResponse = new
                {
                    success = false,
                    sourceID = sourceID,
                    seqNo = seqNo,
                    timestamp = DateTimeOffset.UtcNow,
                    error = new
                    {
                        message = ex.Message ?? "Unknown error",
                        type = ex.GetType().Name,
                        httpStatus = GetHttpStatusCode(ex),
                        details = GetExceptionDetails(ex),
                        innerError = ex.InnerException?.Message
                    }
                };

                return JsonConvert.SerializeObject(errorResponse, new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    DateFormatString = "O",
                    MaxDepth = 3
                });
            }
            catch
            {
                // ✅ 序列化失敗回退 — 返回簡單的 JSON
                return $@"{{
                        ""success"": false,
                        ""sourceID"": ""{sourceID}"",
                        ""seqNo"": ""{seqNo}"",
                        ""error"": {{
                            ""message"": ""{EscapeJsonString(ex.Message)}"",
                            ""type"": ""{ex.GetType().Name}""
                        }}
                    }}";
            }
        }

        /// <summary>
        /// 提取異常詳細信息
        /// </summary>
        private static object GetExceptionDetails(Exception ex)
        {
            if(ex==null) return null;
#pragma warning disable CS8603 // 可能有 Null 參考傳回。
            return ex switch
            {
                HttpRequestException httpEx => new
                {
                    statusCode = httpEx.StatusCode?.ToString(),
                    reason = httpEx.Message
                },
                JsonSerializationException jsonEx => new
                {
                    jsonPath = jsonEx.Path,
                    lineNumber = jsonEx.LineNumber,
                    linePosition = jsonEx.LinePosition
                },
                TimeoutException => new { reason = "Request timeout" },
                _ => null
            };
#pragma warning restore CS8603 // 可能有 Null 參考傳回。
        }

        /// <summary>
        /// 從異常推斷 HTTP 狀態碼
        /// </summary>
        private static int GetHttpStatusCode(Exception ex)
        {
            return ex switch
            {
                HttpRequestException httpEx when httpEx.StatusCode.HasValue => (int)httpEx.StatusCode.Value,
                TimeoutException => 408,
                JsonSerializationException => 422,
                ArgumentException => 400,
                InvalidOperationException => 409,
                _ => 500
            };
        }

        /// <summary>
        /// 轉義 JSON 字串特殊字符
        /// </summary>
        private static string EscapeJsonString(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }

        /// <summary>
        /// 調試日誌 - 同時寫入 Debug.WriteLine（除錯時即時可見）與 NLog（透過注入的 ILogger，
        /// 這樣逾時／錯誤等事件才會真正進到 nlog-all/nlog-own 檔案，而不是只有除錯器附加時才看得到。
        /// </summary>
        private void LogDebug(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[SignedDataServiceWithDb] {message}");
            _logger.LogDebug("[SignedDataServiceWithDb] {Message}", message);
        }
        #endregion PostToUrlAndLogAsync latest

        #region not used, keep for reference
        public async Task<TResponse?> PostToUrlAndLogAsync__<T, TResponse>(
           DbContext db,
           string fullUrlOrRelative,
           Map.Request<T> request,
           BankCredential? bankCredential = null,
           ProtectedHeader? protectedHeader0 = null,
           string? token = null, // Added token parameter
           CancellationToken ct = default)
           where T : class
           where TResponse : class
        {
            if (db is null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelative))
                throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrlOrRelative));
            if (request is null) throw new ArgumentNullException(nameof(request));

            //var jsonRequest = JsonConvert.SerializeObject(request.GetSignedDataMultiSignatureEx());

            var httpBody = request.GetSignedDataMultiSignatureEx(bankCredential, protectedHeader0);

            var jsonRequest0 = httpBody.ToJsonString();
            var jsonRequest = httpBody.ToDto().ToJsonString();
            //var jsonRequest = request.GetSignedDataMultiSignatureEx(bankCredential, protectedHeader0).ToBase64();

            // Resolve absolute Uri: accept absolute URL or relative path combined with HttpClient.BaseAddress
            Uri requestUri;
            if (Uri.TryCreate(fullUrlOrRelative, UriKind.Absolute, out var absUri))
            {
                requestUri = absUri;
            }
            else
            {
                if (_http.BaseAddress == null)
                    throw new InvalidOperationException("HttpClient.BaseAddress is null; cannot resolve relative URL. Set BaseAddress or provide an absolute URL.");
                // ensure relative path does not accidentally remove BaseAddress segments
                requestUri = new Uri(_http.BaseAddress, fullUrlOrRelative);
            }


            var dbEntry = new SignedDataMsgDB();


            // dbEntry = _mapper.Map(request, dbEntry);

            dbEntry = JsonCloner.DeepClone<Map.Request<T>, SignedDataMsgDB>(request);

            dbEntry.destID = request.destID;

            dbEntry.RequestDateTime = DateTimeOffset.UtcNow;
            dbEntry.msgCode = "Exchange:" + request.TransData.userUnsignedData?.GetType().FullName ?? typeof(T).FullName;
            dbEntry.msgJsonRequest = jsonRequest0;

            // bizDate/rCode/rCodeDesc/checkStatus/time are all NOT NULL columns on SignedDataMsgDBs with no
            // C# default and no matching field on Request<T> for JsonCloner.DeepClone to populate them from -
            // see PrepareDbEntry's identical fix/comment below.
            dbEntry.bizDate ??= DateTimeOffset.Now.ToString("yyyyMMdd");
            dbEntry.rCode ??= string.Empty;
            dbEntry.rCodeDesc ??= string.Empty;
            dbEntry.checkStatus ??= string.Empty;
            dbEntry.time ??= DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

            await db.Set<SignedDataMsgDB>().AddAsync(dbEntry, ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            try
            {
                using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content };

                // ✅ 設置請求超時
                var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)); // 30秒超時
                var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, ct);
                httpReq.Headers.Accept.ParseAdd("application/json");
                if (!string.IsNullOrEmpty(token))
                {
                    httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }

                // ✅ 添加自訂標頭
                httpReq.Headers.Add("X-sourceID", request.sourceID);           // 簡單自訂標頭
                httpReq.Headers.Add("X-seqNo", request.seqNo); // 請求追蹤 ID
                try {
                //using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);
                using var resp = await _http.SendAsync(httpReq, linkedCts.Token).ConfigureAwait(false);

                var respJson = await resp.Content.ReadAsStringAsync(linkedCts.Token).ConfigureAwait(false);

                // 更新 DB 紀錄（回覆）
                dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                dbEntry.msgJsonReply = respJson;
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                resp.EnsureSuccessStatusCode();
                return JsonConvert.DeserializeObject<TResponse>(respJson);
                }
                catch (OperationCanceledException)
                {
                    // 請求超時
                    throw new TimeoutException("HTTP 請求超時");
                }
                finally
                {
                    linkedCts.Dispose();
                    cts.Dispose();
                }

            }
            catch (Exception ex)
            {
                try
                {
                    dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                    dbEntry.msgJsonReply = JsonConvert.SerializeObject(new { error = ex.Message });
                    await db.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception dbEx)
                {
                    LogDebug($"[{request.sourceID}_{request.seqNo}] Failed to log error to database: {dbEx.GetType().Name} - {dbEx.Message}");
                }
                throw;
            }
            
        }

        public async Task<TResponse?> PostToUrlAndLogAsync<TResponse>(
            DbContext db, 
            string fullUrlOrRelative, 
            object request, 
            BankCredential? bankCredential=null, 
            ProtectedHeader? protectedHeader0 = null,
            string? token = null, // Added token parameter
            CancellationToken ct = default)
       //where T : class
        where TResponse : class
        {
            if (db is null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelative))
                throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrlOrRelative));
            if (request is null) throw new ArgumentNullException(nameof(request));

            Map.SignedDataMultiSignature<object> httpBody = new Map.SignedDataMultiSignature<object>(request, bankCredential, protectedHeader0);


            //var jsonRequest = JsonConvert.SerializeObject(/*request*/httpBody);

            // var jsonRequest = httpBody.ToBase64();
            var jsonRequest = httpBody.ToDto().ToJsonString();

            //SignedDataMultiSignature<Request<UnsignedDataPayload0>> ttt = JsonConvert.DeserializeObject<SignedDataMultiSignature<Request<UnsignedDataPayload0>>>(jsonRequest);
           // SignedDataMultiSignature<object> ttt = JsonConvert.DeserializeObject<SignedDataMultiSignature<object>>(jsonRequest);


            //var aaa = ttt.payload;
            //https://localhost:7321/ECHECK_API/V1/inquiry/holdersCheck
            //https://localhost:7321/ECHECK_API/V1/inquiry/holdersCheck
            // Resolve absolute Uri: accept absolute URL or relative path combined with HttpClient.BaseAddress
            //Uri requestUri = new Uri(fullUrlOrRelative);

            // ✅ 清理和驗證 URL
            var cleanUrl = fullUrlOrRelative.Trim();

            // 詳細的診斷資訊
            if (!Uri.TryCreate(cleanUrl, UriKind.Absolute, out var requestUri))
            {
                // 提供更詳細的錯誤訊息
                var errorDetails = new StringBuilder();
                errorDetails.AppendLine($"Failed to parse URL: '{cleanUrl}'");
                errorDetails.AppendLine($"Original: '{fullUrlOrRelative}'");
                errorDetails.AppendLine($"Length: {cleanUrl.Length}");
                errorDetails.AppendLine($"Has non-ASCII: {cleanUrl.Any(c => c > 127)}");

                // 嘗試用更寬鬆的方式解析
                if (Uri.TryCreate(cleanUrl, UriKind.RelativeOrAbsolute, out var testUri))
                {
                    errorDetails.AppendLine($"Parsed as RelativeOrAbsolute: {testUri}");
                    errorDetails.AppendLine($"IsAbsoluteUri: {testUri.IsAbsoluteUri}");
                }

                throw new ArgumentException(errorDetails.ToString(), nameof(fullUrlOrRelative));
            }
            // 確保是 HTTPS 或 HTTP
            if (requestUri.Scheme != Uri.UriSchemeHttp && requestUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new ArgumentException(
                    $"URL must use HTTP or HTTPS scheme. Got: {requestUri.Scheme}",
                    nameof(fullUrlOrRelative));
            }


            //if (Uri.TryCreate(fullUrlOrRelative, UriKind.Absolute, out var absUri))
            //{
            //    requestUri = absUri;
            //}
            //else
            //{
            //    if (_http.BaseAddress == null)
            //        throw new InvalidOperationException("HttpClient.BaseAddress is null; cannot resolve relative URL. Set BaseAddress or provide an absolute URL.");
            //    // ensure relative path does not accidentally remove BaseAddress segments
            //    requestUri = new Uri(_http.BaseAddress, fullUrlOrRelative);
            //}

            #region logging
            var dbEntry = new SignedDataMsgDB();
            // dbEntry = _mapper.Map(request, dbEntry);
            dbEntry = JsonCloner.DeepClone<object, SignedDataMsgDB>(request);

            dbEntry.destID = /*request.destID*/"";
            dbEntry.RequestDateTime = DateTimeOffset.UtcNow;
            dbEntry.msgCode = dbEntry.msgCode = request.GetType().FullName ?? typeof(object).FullName;
            dbEntry.msgJsonRequest = jsonRequest;

            // bizDate/rCode/rCodeDesc/checkStatus/time are all NOT NULL columns on SignedDataMsgDBs with no
            // C# default and no matching field on the cloned source object for JsonCloner.DeepClone to
            // populate them from - see PrepareDbEntry's identical fix/comment below.
            dbEntry.bizDate ??= DateTimeOffset.Now.ToString("yyyyMMdd");
            dbEntry.rCode ??= string.Empty;
            dbEntry.rCodeDesc ??= string.Empty;
            dbEntry.checkStatus ??= string.Empty;
            dbEntry.time ??= DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");

            await db.Set<SignedDataMsgDB>().AddAsync(dbEntry, ct).ConfigureAwait(false);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            #endregion logging

            try
            {
                using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content };
                httpReq.Headers.Accept.ParseAdd("application/json");
                if (!string.IsNullOrEmpty(token))
                {
                    httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
                using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);
                var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

                // 更新 DB 紀錄（回覆）
                dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                dbEntry.msgJsonReply = respJson;
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                resp.EnsureSuccessStatusCode();
                return JsonConvert.DeserializeObject<TResponse>(respJson);
            }
            catch (Exception ex)
            {
                try
                {
                    dbEntry.ReplyDateTime = DateTimeOffset.UtcNow;
                    dbEntry.msgJsonReply = JsonConvert.SerializeObject(new { error = ex.Message });
                    await db.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception dbEx)
                {
                    LogDebug($"[DbEntry {dbEntry?.Id}] Failed to log error to database: {dbEx.GetType().Name} - {dbEx.Message}");
                }

                throw;
            }
        }
        #endregion  not used, keep for reference

        public async Task<string?> GetSignatureAsync(object request, BankCredential? bankCredential = null, ProtectedHeader? protectedHeader0 = null, CancellationToken ct = default)
        {
            if (request is null) return null;

            var httpBody = new Map.SignedDataMultiSignature<object>(request, bankCredential, protectedHeader0);
            var jsonRequest = JsonConvert.SerializeObject(request);
            return jsonRequest;

        }
    }
}