using ApiTestClientBlazor.Common;
using ApiTestClientBlazor.Models;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Linq;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Converted from ApiTestClient (WPF)'s NIAdminV1Pane "提示銀行查詢" (Ingoing Query) section
    /// (SearchInGoingAsync / EnsureNIBankECheckClientAsync / CallNIBankECheckWithAutoRefreshAsync /
    /// RefreshNIBankECheckTokenAsync in NIAdminV1Pane.xaml.cs).
    ///
    /// NIBankECheck is a separate backend microservice from NIAdminV1 (its own base URL - see
    /// appsettings.json's "NIBankECheck" entry), with its own JWT access/refresh token pair - this project
    /// doesn't log into it directly. Instead, per the WPF app's own pattern:
    ///   - The token pair is read from NIAdminV1's own NIDictionary (a Redis-backed key/value cache,
    ///     reachable through NIAdminV1's generated swagger1Client.HGETAsync/HSETAsync - see MySetting/
    ///     ProtectedSessionStorageHelper) under volumn "NIBankECheckIP", fields "Token"/"RefreshToken"/
    ///     "RefreshTokenExpirationString" - same volumn name the WPF app's own
    ///     PersistNIBankECheckTokensAsync/HGetNIBankECheckDictionaryFieldAsync read and write.
    ///   - Calls react to a 401 rather than polling a timer: CallWithAutoRefreshAsync inspects the 401
    ///     body for NIBankECheck's {errorCode, message} JwtBearerEvents.OnChallenge envelope, and only
    ///     spends a refresh call when errorCode is specifically "TOKEN_EXPIRED" (anything else - a bad/
    ///     missing token, or no body at all from an older server - means refreshing won't help).
    ///   - A successful refresh (POST api/Login/RefreshToken) is persisted straight back to the same
    ///     NIDictionary fields, so the next page load (or another NIBankECheck-calling page added later)
    ///     picks up the refreshed pair too - this project only tracks the token pair in NIDictionary, never
    ///     in ProtectedSessionStorage, so there's one source of truth shared with the WPF app.
    /// </summary>
    public class NIBankECheckQueryService
    {
        private const string DictVolumn = "NIBankECheckIP";

        private readonly HttpClient _httpClient;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NIBankECheckQueryService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;

        private string? _accessToken;
        private string? _refreshToken;

        public NIBankECheckQueryService(
            HttpClient httpClient,
            IHttpClientFactory httpClientFactory,
            ILogger<NIBankECheckQueryService> logger,
            ProtectedSessionStorageHelper helper)
        {
            _httpClient = httpClient;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _helper = helper;
        }

        /// <summary>A fresh swagger1Client scoped to NIAdminV1, authorized with this session's own
        /// BlazorAppContext token (NOT the NIBankECheck one) - used only to read/write the NIBankECheck
        /// token pair in NIAdminV1's NIDictionary.</summary>
        private async Task<swagger1Client> CreateNIAdminV1ClientAsync()
        {
            var niAdminHttp = _httpClientFactory.CreateClient();
            await _helper.SetAuthorizationHeaderAsync(niAdminHttp);
            return new swagger1Client(new MySetting().ApiUrl, niAdminHttp);
        }

        /// <summary>Makes sure _accessToken is populated before a NIBankECheck call, reading it (and
        /// _refreshToken) from NIAdminV1's NIDictionary if it isn't already in memory for this
        /// service instance - mirrors the WPF app's EnsureNIBankECheckClientAsync. Returns false if
        /// NIDictionary has no token stored (nobody has ever logged into NIBankECheck and persisted one
        /// there).</summary>
        private async Task<bool> EnsureTokenAsync()
        {
            if (!string.IsNullOrEmpty(_accessToken))
            {
                return true;
            }

            var niAdminClient = await CreateNIAdminV1ClientAsync();
            _accessToken = await niAdminClient.HGETAsync(DictVolumn, "Token");
            _refreshToken = await niAdminClient.HGETAsync(DictVolumn, "RefreshToken");

            if (string.IsNullOrEmpty(_accessToken))
            {
                return false;
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

            // NIBankECheck wants to know which ApiTestClientBlazor user is driving each request (not
            // NIBankECheck's own service-account bearer token above, which identifies the microservice
            // call itself, not a person) - read it from this app's own login state (BlazorAppContext,
            // via ProtectedSessionStorageHelper) and send it as a plain "actor" header on every
            // NIBankECheck call _httpClient makes. Best-effort: if nobody is logged into this app (or
            // the read fails) the header is simply omitted rather than blocking the NIBankECheck call.
            var actorUserName = await _helper.GetCurrentUserNameAsync();
            _httpClient.DefaultRequestHeaders.Remove("actor");
            if (!string.IsNullOrEmpty(actorUserName))
            {
                _httpClient.DefaultRequestHeaders.Add("actor", actorUserName);
            }

            return true;
        }

        /// <summary>Calls POST api/Login/RefreshToken on NIBankECheck with the current access+refresh
        /// token pair, and on success re-applies the new pair to _httpClient and persists it back to
        /// NIAdminV1's NIDictionary - mirrors the WPF app's RefreshNIBankECheckTokenAsync.</summary>
        private async Task<bool> RefreshTokenAsync()
        {
            if (string.IsNullOrEmpty(_refreshToken))
            {
                _logger.LogWarning("NIBankECheck refresh skipped: no refresh token available from NIDictionary");
                return false;
            }

            try
            {
                var request = new NIBankECheckTokenModel { AccessToken = _accessToken, RefreshToken = _refreshToken };
                using var response = await _httpClient.PostAsJsonAsync("api/Login/RefreshToken", request);
                var rawBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("NIBankECheck RefreshToken failed: HTTP {Status}", (int)response.StatusCode);
                    return false;
                }

                var result = JsonConvert.DeserializeObject<NIBankECheckLoginResult>(rawBody);
                if (result is null || result.errorCode != "0")
                {
                    _logger.LogWarning("NIBankECheck RefreshToken failed: errorCode={ErrorCode} {Message}",
                        result?.errorCode, result?.message);
                    return false;
                }

                _accessToken = result.token;
                _refreshToken = result.refreshToken;
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

                var niAdminClient = await CreateNIAdminV1ClientAsync();
                await niAdminClient.HSETAsync(DictVolumn, "Token", _accessToken);
                await niAdminClient.HSETAsync(DictVolumn, "RefreshToken", _refreshToken);
                await niAdminClient.HSETAsync(DictVolumn, "RefreshTokenExpirationString", result.expirationString);

                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _logger.LogError(ex, "NIBankECheck RefreshToken threw");
                return false;
            }
        }

        /// <summary>Calls a NIBankECheck endpoint, transparently refreshing the access token and retrying
        /// once if the server reports it expired (HTTP 401 with errorCode "TOKEN_EXPIRED") - mirrors the
        /// WPF app's CallNIBankECheckWithAutoRefreshAsync.</summary>
        private async Task<HttpResponseMessage> CallWithAutoRefreshAsync(Func<Task<HttpResponseMessage>> call)
        {
            var response = await call();
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                return response;
            }

            // Buffer the body before peeking at it below: ReadAsStringAsync drains the network stream, and
            // without buffering first, a second ReadAsStringAsync() by the caller (QueryCheckLocalAsync/
            // PostActionAsync/DeleteCheckDBExAsync, which always re-reads the body to build the error
            // message) comes back empty on any 401 that isn't TOKEN_EXPIRED - hiding the real errorCode/
            // message (e.g. TOKEN_INVALID for a bad/missing/wrong-signature token) behind a bare
            // "HTTP 401 (Unauthorized)" with no detail.
            await response.Content.LoadIntoBufferAsync();

            string rawBody = string.Empty;
            NIBankECheckAuthChallengeResult? challenge = null;
            try
            {
                rawBody = await response.Content.ReadAsStringAsync();
                challenge = JsonConvert.DeserializeObject<NIBankECheckAuthChallengeResult>(rawBody);
            }
            catch (JsonException ex)
            {
                // Non-JSON or empty 401 body - fall through and treat as "don't know why".
                _logger.LogWarning(ex, "NIBankECheck 401 body was not valid JSON. Body={RawBody}", rawBody);
            }

            if (string.IsNullOrEmpty(challenge?.errorCode))
            {
                // challenge is null (or has no errorCode) here, which means neither TOKEN_EXPIRED nor
                // TOKEN_INVALID below can ever match, so every self-heal branch in this method is
                // silently skipped and the caller just sees the original bare 401 - this is almost
                // certainly why the TOKEN_EXPIRED/TOKEN_INVALID self-heal fixes above had no effect on
                // this particular failure. A non-null challenge with no errorCode means the custom
                // {errorCode, message} envelope from NIBankECheck's JwtBearerEvents.OnChallenge handler
                // (see NIBankECheck/Program.cs) genuinely wasn't what came back - either this 401 never
                // reached that handler at all (a stale pooled connection, a proxy, or some other
                // middleware answered first), or the body was empty/plain-text/HTML. Log everything
                // observable so the NEXT occurrence is diagnosable instead of another silent bare 401.
                _logger.LogWarning(
                    "NIBankECheck returned HTTP 401 with no recognizable errorCode/message body. " +
                    "ReasonPhrase={ReasonPhrase} ContentType={ContentType} BodyLength={BodyLength} Body={RawBody} Headers={Headers}",
                    response.ReasonPhrase,
                    response.Content.Headers.ContentType?.ToString(),
                    rawBody.Length,
                    rawBody,
                    string.Join("; ", response.Headers.Select(h => h.Key + "=" + string.Join(",", h.Value))));
            }

            if (challenge?.errorCode == "TOKEN_EXPIRED")
            {
                response.Dispose();
                if (await RefreshTokenAsync())
                {
                    return await call();
                }

                // Refresh failed - most likely because this refresh token has already been rotated away
                // by another session/circuit refreshing first: NIBankECheck's RefreshToken action issues a
                // brand-new, single-use refresh token on every success and rejects the superseded one with
                // errorCode "2" (see LoginController.cs) - it does NOT mean nobody has ever logged in.
                // NIDictionary may already hold that newer pair, so self-heal once: clear the in-memory
                // pair and re-read NIDictionary via EnsureTokenAsync before giving up. Same one-shot retry
                // discipline as the TOKEN_INVALID branch below - never loop.
                _accessToken = null;
                _refreshToken = null;
                if (await EnsureTokenAsync())
                {
                    return await call();
                }

                return await call(); // nothing to recover with - let the caller see/report the original 401
            }

            if (challenge?.errorCode == "TOKEN_INVALID")
            {
                // _accessToken may simply be stale rather than genuinely bad: this service instance is
                // Scoped (AddHttpClient<T>'s default), and a Blazor Server scope lasts the whole circuit
                // (i.e. as long as the browser tab stays connected) - EnsureTokenAsync only ever reads
                // NIAdminV1's NIDictionary once, the FIRST time it's called for this circuit. If something
                // else (a fresh login via Swagger/the WPF app, a manual refresh elsewhere) has since
                // replaced the token pair there, a long-lived circuit never notices on its own and keeps
                // retrying with its original, now-rejected pair forever. Self-heal once: clear the
                // in-memory pair and re-read NIDictionary; if it now holds a different pair, retry with
                // that. Only one retry - if NIDictionary still has nothing, or the retry also 401s, that
                // result is returned as-is rather than looping.
                response.Dispose();
                _accessToken = null;
                _refreshToken = null;
                if (await EnsureTokenAsync())
                {
                    return await call();
                }

                // NIDictionary still has nothing - re-run the original call so the caller gets a fresh
                // 401 (with a readable body) rather than the already-disposed response above.
                return await call();
            }

            return response; // still the original 401, cause unknown - let the caller report it as-is
        }

        /// <summary>Converted from WPF SearchInGoingAsync(): POST api/InCheckDBExs/QueryCheckLocal on
        /// NIBankECheck. Returns (rows, error) - error is null on success (rows may still legitimately be
        /// empty), or a message to show the user otherwise. Like the WPF original notes,
        /// InCheckDBExsController.QueryCheckLocal swallows exceptions and returns Ok(emptyList) either way
        /// server-side, so an empty result here can mean either "no matches" or a server-side error.
        /// </summary>
        public Task<(List<CheckDBExRow>? Rows, string? Error)> QueryInGoingAsync(CheckDBExQuery query)
            => QueryCheckLocalAsync("api/InCheckDBExs/QueryCheckLocal", query);

        /// <summary>Converted from WPF SearchOutGoingAsync(): POST api/OutCheckDBExs/QueryCheckLocal on
        /// NIBankECheck - identical request/response shape to QueryInGoingAsync above, just against the
        /// drawer/paying-side table (OutCheckDBExsController) for 提回銀行查詢/發票人作業.</summary>
        public Task<(List<CheckDBExRow>? Rows, string? Error)> QueryOutGoingAsync(CheckDBExQuery query)
            => QueryCheckLocalAsync("api/OutCheckDBExs/QueryCheckLocal", query);

        private async Task<(List<CheckDBExRow>? Rows, string? Error)> QueryCheckLocalAsync(string route, CheckDBExQuery query)
        {
            if (!await EnsureTokenAsync())
            {
                return (null, "NIDictionary 中尚無已儲存的 NIBankECheck 權杖，請先透過其他方式登入 NIBankECheck 並完成一次 LoginEx（將權杖存入 NIDictionary）。");
            }

            try
            {
                using var response = await CallWithAutoRefreshAsync(
                    () => _httpClient.PostAsJsonAsync(route, query));
                var rawBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, FormatError(response, rawBody));
                }

                var result = JsonConvert.DeserializeObject<List<CheckDBEx>>(rawBody);
                if (result is null)
                {
                    return (new List<CheckDBExRow>(), null);
                }

                return (result.Select(c => new CheckDBExRow(c)).ToList(), null);
            }
            catch (HttpRequestException ex)
            {
                return (null, $"連線失敗：{ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (null, "要求逾時。");
            }
            catch (JsonException)
            {
                return (null, "回應內容並非預期的 JSON 格式。");
            }
        }

        /// <summary>DELETE api/InCheckDBExs/DeleteCheckDBEx/{id} - 受款人作業的「刪除」動作。converted from WPF
        /// DeletePayeeActionRowAsync (confirmation itself stays a UI concern - the caller should confirm
        /// with the user before calling this).</summary>
        public Task<(bool Success, string? Error)> DeleteInCheckDBExAsync(long id)
            => DeleteCheckDBExAsync("api/InCheckDBExs/DeleteCheckDBEx", id);

        /// <summary>DELETE api/OutCheckDBExs/DeleteCheckDBEx/{id} - 發票人作業的「刪除」動作。converted from WPF
        /// DeleteDrawerActionRowAsync.</summary>
        public Task<(bool Success, string? Error)> DeleteOutCheckDBExAsync(long id)
            => DeleteCheckDBExAsync("api/OutCheckDBExs/DeleteCheckDBEx", id);

        private async Task<(bool Success, string? Error)> DeleteCheckDBExAsync(string routePrefix, long id)
        {
            if (!await EnsureTokenAsync())
            {
                return (false, "NIDictionary 中尚無已儲存的 NIBankECheck 權杖。");
            }

            try
            {
                using var response = await CallWithAutoRefreshAsync(
                    () => _httpClient.DeleteAsync($"{routePrefix}/{id}"));

                if (!response.IsSuccessStatusCode)
                {
                    var rawBody = await response.Content.ReadAsStringAsync();
                    return (false, $"HTTP {(int)response.StatusCode}：{rawBody}");
                }

                return (true, null);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"連線失敗：{ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "要求逾時。");
            }
        }

        /// <summary>Shared POST helper for every「動作」(alter/deposit/present-date-change) call below -
        /// deserializes the response body as TResponse on a 2xx, same JsonConvert/JsonException handling as
        /// QueryCheckLocalAsync above. RawBody is always returned too (even on success) so a caller that
        /// wants to show the raw payload alongside the parsed fields - same as every WPF action window's own
        /// ResponseText - can do so without a second round-trip.</summary>
        private async Task<(TResponse? Result, string? RawBody, string? Error)> PostActionAsync<TResponse>(string route, object body)
            where TResponse : class
        {
            if (!await EnsureTokenAsync())
            {
                return (null, null, "NIDictionary 中尚無已儲存的 NIBankECheck 權杖。");
            }

            try
            {
                using var response = await CallWithAutoRefreshAsync(
                    () => _httpClient.PostAsJsonAsync(route, body));
                var rawBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, rawBody, FormatError(response, rawBody));
                }

                try
                {
                    var result = JsonConvert.DeserializeObject<TResponse>(rawBody);
                    return (result, rawBody, null);
                }
                catch (JsonException)
                {
                    return (null, rawBody, "回應內容並非預期的 JSON 格式。");
                }
            }
            catch (HttpRequestException ex)
            {
                return (null, null, $"連線失敗：{ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (null, null, "要求逾時。");
            }
        }

        /// <summary>
        /// NIBankECheck 的 BadRequest(string) 在走 [ApiController] 預設的 System.Text.Json 輸出格式器時，
        /// 會把字串本身序列化成帶引號的 JSON 字面值（例如 "找不到..."）。嘗試解開成原始訊息；若 body 不是
        /// 這種形式（例如空字串、或非 JSON 的純文字），就退回顯示 HTTP 狀態碼（可能再附上原始 body），
        /// 而不是回傳一段空白訊息。
        /// </summary>
        private static string FormatError(HttpResponseMessage response, string? body)
        {
            string? unwrapped = UnwrapJsonString(body);
            if (!string.IsNullOrEmpty(unwrapped))
            {
                return unwrapped;
            }

            return $"HTTP {(int)response.StatusCode} ({response.StatusCode})" + (string.IsNullOrEmpty(body) ? "" : $"：{body}");
        }

        private static string? UnwrapJsonString(string? body)
        {
            if (string.IsNullOrEmpty(body)) return body;

            try
            {
                return JsonConvert.DeserializeObject<string>(body);
            }
            catch
            {
                return body;
            }
        }

        /// <summary>POST api/InGoing/SendAlter?txType=NN（01=退回, 02=作廢, 03=融資註記, 04=取消融資註記,
        /// 07=當日提示）- 受款人作業自己的「bare」系列動作，converted from ReturnCheckWindow/VoidCheckWindow/
        /// FinancingMarkWindow/FinancingMarkCancelWindow/SameDayPresentWindow's identical PostAsJsonAsync
        /// call. InGoingController's own SendAlter only accepts this InGoing-side txType set -
        /// OutGoingController has a separate, same-named action for the Drawer Action set
        /// (SendOutGoingAlterAsync below).</summary>
        public Task<(ECheck.Models.API04.OperECheckResponse? Result, string? RawBody, string? Error)> SendInGoingAlterAsync(
            string txType, ECheck.Models.API04.UserUnsignedData body)
            => PostActionAsync<ECheck.Models.API04.OperECheckResponse>($"api/InGoing/SendAlter?txType={txType}", body);

        /// <summary>POST api/OutGoing/SendAlter?txType=NN（05=撤銷付款委託, 06=取消撤銷付款委託,
        /// 08=假處份退票, 09=撤銷假處份）- 發票人作業自己的「bare」系列動作，converted from
        /// RevokePaymentOrderWindow/CancelRevokePaymentOrderWindow/ProvisionalSeizureReturnWindow/
        /// CancelProvisionalSeizureWindow's identical PostAsJsonAsync call.</summary>
        public Task<(ECheck.Models.API04.OperECheckResponse? Result, string? RawBody, string? Error)> SendOutGoingAlterAsync(
            string txType, ECheck.Models.API04.UserUnsignedData body)
            => PostActionAsync<ECheck.Models.API04.OperECheckResponse>($"api/OutGoing/SendAlter?txType={txType}", body);

        /// <summary>POST api/InGoing/DepositCheck - 受款人作業的「改存」(Redeposit) 動作，converted from
        /// RedepositWindow's identical PostAsJsonAsync call.</summary>
        public Task<(ECheck.Models.API01.ECheckTransferResponse? Result, string? RawBody, string? Error)> DepositCheckAsync(
            NIECheckCommon.Models.ECheckModelsG.TransData<ECheck.Models.API01.UserUnsignedData> body)
            => PostActionAsync<ECheck.Models.API01.ECheckTransferResponse>("api/InGoing/DepositCheck", body);

        /// <summary>POST api/InGoing/GetBase64ToSign - 受款人作業的「背書轉讓」(Endorsement) 動作，第一步：依
        /// checkBaseInfo/endorserInfo/endorseeInfo/exUserSignValue 組出待簽章的 Base64 字串。converted from
        /// WPF EndorsementWindow.GetBase64Button_Click 的對應呼叫（簽章本身改走 CustodialSigningService.
        /// SignStringAsync 的代管憑證，而非本機憑證存放區 - 見 PayeeAction.razor 的呼叫端說明）。
        /// PostActionAsync&lt;string&gt; 已經會把 GetBase64ToSign 回傳的、加了引號的 JSON 字串字面值解開成
        /// 一般字串。</summary>
        public Task<(string? Result, string? RawBody, string? Error)> GetInGoingBase64ToSignAsync(
            ECheck.Models.API01.EndorserSignedSignaturePayload payload)
            => PostActionAsync<string>("api/InGoing/GetBase64ToSign", payload);

        /// <summary>POST api/InGoing/EndorseCheck - 受款人作業的「背書轉讓」(Endorsement) 動作，第二步：送出
        /// TransData{endorserSignedSignature, userUnsignedData}。converted from WPF EndorsementWindow.
        /// SendButton_Click 的對應呼叫。</summary>
        public Task<(ECheck.Models.API01.ECheckTransferResponse? Result, string? RawBody, string? Error)> EndorseCheckAsync(
            NIECheckCommon.Models.ECheckModelsG.TransData<ECheck.Models.API01.UserUnsignedData> body)
            => PostActionAsync<ECheck.Models.API01.ECheckTransferResponse>("api/InGoing/EndorseCheck", body);

        /// <summary>POST api/InGoing/SendPresentCheck - 受款人作業的「變更提示日」(Change Presentation Date)
        /// 動作，converted from ChangePresentationDateWindow's identical PostAsJsonAsync call.</summary>
        public Task<(ECheck.Models.API06.ChgECheckClrDResponse? Result, string? RawBody, string? Error)> SendPresentCheckAsync(
            ECheck.Models.API06.UserUnsignedData body)
            => PostActionAsync<ECheck.Models.API06.ChgECheckClrDResponse>("api/InGoing/SendPresentCheck", body);

        /// <summary>POST api/CheckAccountInfoDBs/EnsureCheckAccountInfoDB - 確保 NIBankECheck 本地的
        /// CheckAccountInfoDBs 中已有符合條件的資料，若尚不存在則依 BankInfoDBs 對應的銀行資料，搭配呼叫端
        /// 提供的 drwr（發票人戶名）/drwrPlace（發票人登記地碼）自動建立一筆新的（詳見伺服器端
        /// CheckAccountInfoDBsController.EnsureCheckAccountInfoDB 的文件註解）。用於「憑證代管簽章設定」頁
        /// 儲存設定之後自動補登支票帳戶資料；drwr/drwrPlace 僅在該帳號尚不存在、伺服器端需要新建立時才會
        /// 用到，若帳號已存在則會被伺服器端忽略，可傳 null。
        /// payingBkCod 與 payeeBkCod 至少需提供一項：依 CheckAccountInfoDBs 的資料不變式，payingBkCod 為
        /// null/空值代表該筆不可作為付款(發票人)帳戶使用，payeeBkCod 為 null/空值代表該筆不可作為提示(執票人)
        /// 帳戶使用；兩者都提供時必須彼此一致（payeeBkCod 等於 payingBkCod 末 7 碼）。</summary>
        public Task<(EnsureCheckAccountInfoResult? Result, string? RawBody, string? Error)> EnsureCheckAccountInfoDBAsync(
            string? payingBkCod, string drwrAcctNo, string? drwr = null, string? drwrPlace = null, string? payeeBkCod = null)
            => PostActionAsync<EnsureCheckAccountInfoResult>(
                "api/CheckAccountInfoDBs/EnsureCheckAccountInfoDB",
                new { payingBkCod, drwrAcctNo, drwr, drwrPlace, payeeBkCod });

        // -----------------------------------------------------------------------------------------------
        // 用戶端簽章 (Client Sign / Issue Check) - converted from WPF NIAdminV1Pane.xaml.cs's
        // ClientSignSubmitButton_Click / LookupPayingBankInfoAsync / LookupPayeeBankInfoAsync /
        // LookupDrawerInfoAsync / LookupPayeeMaskedNameAsync / IssueCheckButton_Click. The actual signing
        // step itself is NOT here - it goes through CustodialSigningService.SignStringAsync (NIAdminV1's
        // custodial cert in AspNetUserTokens), not a local certificate; everything below is the
        // surrounding NIBankECheck calls (building the string to sign, the informational lookups, and the
        // final SendCheck submission).
        // -----------------------------------------------------------------------------------------------

        /// <summary>POST api/OutGoing/GetBase64ToSign - 依 checkBaseInfo/payeeInfo 組出待簽章的 Base64
        /// 字串。converted from WPF ClientSignSubmitButton_Click 的對應呼叫。PostActionAsync&lt;string&gt;
        /// 已經會把 GetBase64ToSign 回傳的、加了引號的 JSON 字串字面值解開成一般字串。</summary>
        public Task<(string? Result, string? RawBody, string? Error)> GetBase64ToSignAsync(
            ECheck.Models.API01.UserSignedSignaturePayload payload)
            => PostActionAsync<string>("api/OutGoing/GetBase64ToSign", payload);

        /// <summary>POST api/BankInfoDBs/QueryBankInfo - 以銀行代碼（3 碼銀行代碼+4 碼分行代碼，共 7 碼）
        /// 查詢銀行資料。converted from WPF LookupPayingBankInfoAsync/LookupPayeeBankInfoAsync 共用的查詢
        /// 呼叫。</summary>
        public Task<(List<NIECheckCommon.Models.BankInfoDB>? Result, string? RawBody, string? Error)> QueryBankInfoAsync(string code)
            => PostActionAsync<List<NIECheckCommon.Models.BankInfoDB>>(
                "api/BankInfoDBs/QueryBankInfo",
                new NIECheckCommon.Models.BankInfoQuery { Code = code });

        /// <summary>POST api/CheckAccountInfoDBs/QueryCheckLocal - 以發票人帳號查詢其登記戶名／發票地。
        /// converted from WPF LookupDrawerInfoAsync。</summary>
        public Task<(List<NIECheckCommon.Models.CheckAccountInfoDB>? Result, string? RawBody, string? Error)> QueryCheckAccountInfoAsync(string drwrAcctNo)
            => PostActionAsync<List<NIECheckCommon.Models.CheckAccountInfoDB>>(
                "api/CheckAccountInfoDBs/QueryCheckLocal",
                new NIECheckCommon.Models.CheckAccountInfoQuery { drwrAcctNo = drwrAcctNo });

        /// <summary>POST api/OutGoing/SendEnquery（API 8.0）- 查詢執票人遮罩戶名。converted from WPF
        /// LookupPayeeMaskedNameAsync。</summary>
        public Task<(ECheck.Models.API08.HoldersCheckResponse? Result, string? RawBody, string? Error)> SendEnqueryAsync(
            ECheck.Models.API08.UserUnsignedData userUnsignedData)
            => PostActionAsync<ECheck.Models.API08.HoldersCheckResponse>("api/OutGoing/SendEnquery", userUnsignedData);

        /// <summary>POST api/OutGoing/SendCheck - 簽發支票。converted from WPF IssueCheckButton_Click。
        /// flagType 固定傳 false（重送交易註記，此頁面不支援標記重送）。</summary>
        public Task<(ECheck.Models.API01.ECheckTransferResponse? Result, string? RawBody, string? Error)> SendCheckAsync(
            NIECheckCommon.Models.ECheckModelsG.TransData<ECheck.Models.API01.UserUnsignedData> transData)
            => PostActionAsync<ECheck.Models.API01.ECheckTransferResponse>("api/OutGoing/SendCheck?flagType=false", transData);

        // -----------------------------------------------------------------------------------------------
        // NIBankECheckControllerTrace 查詢 (Query 選單) - converted against NIBankECheck/Controllers/
        // ControllerTraceController.cs's QueryTags / QueryCheckLocalThenFeel. Same EnsureTokenAsync/
        // CallWithAutoRefreshAsync/PostActionAsync plumbing as everything else in this service - these
        // two just reuse PostActionAsync directly since both are plain POST-body-get-JSON-back calls.
        // -----------------------------------------------------------------------------------------------

        /// <summary>POST api/ControllerTrace/QueryTags - 依 <paramref name="filter"/> 條件篩選後，回傳符合
        /// 條件的 ControllerTrace 紀錄中，Req_ParamList 裡所有 tag 的聯集（去重）。用來讓「新增標籤條件」
        /// 的下拉選單/FEEL 變數清單知道目前資料庫裡實際出現過哪些 tag，而不必憑空輸入。</summary>
        public Task<(List<string>? Tags, string? RawBody, string? Error)> QueryControllerTraceTagsAsync(ControllerTraceQueryFilter filter)
            => PostActionAsync<List<string>>("api/ControllerTrace/QueryTags", filter);

        /// <summary>POST api/ControllerTrace/QueryCheckLocalThenFeel?strFeel=... - 依 <paramref name="filter"/>
        /// 條件（含 Req_ParamList 的 tag/value 比對）分頁查詢 ControllerTrace，再用 FEEL 布林運算式對這一頁
        /// 的結果做進一步篩選；strFeel 留空時直接回傳這一頁未經 FEEL 篩選的結果（見伺服器端方法文件註解）。
        /// strFeel 是純量 query string 參數（後端沒加 [FromBody]），不是 body 的一部分，所以用
        /// Uri.EscapeDataString 附加在路由上，跟 BlazorAdminV3.CheckFeelQueryService.QueryCheckFeelAsync
        /// 的做法一致。</summary>
        public Task<(List<NIBankECheckControllerTrace>? Result, string? RawBody, string? Error)> QueryControllerTraceThenFeelAsync(
            ControllerTraceQueryFilterEx filter, string? strFeel)
            => PostActionAsync<List<NIBankECheckControllerTrace>>(
                $"api/ControllerTrace/QueryCheckLocalThenFeel?strFeel={Uri.EscapeDataString(strFeel ?? string.Empty)}",
                filter);

        // -----------------------------------------------------------------------------------------------
        // SignedDataMsgDB 明細查詢 - 給 ControllerTraceFeelQuery.razor 的「明細」按鈕用：ControllerName 為
        // InGoing/OutGoing 的 ControllerTrace 列，各自對應 NIBankECheck 自己 SignedDataMsgDBsInController/
        // SignedDataMsgDBsOutController 的 QuerySignedDataMsgDB（同一個 NIBankECheck 後端，走跟上面
        // ControllerTrace 查詢一樣的 EnsureTokenAsync/CallWithAutoRefreshAsync/PostActionAsync 管線，不是
        // 另一個要另外登入的服務）。
        // -----------------------------------------------------------------------------------------------

        /// <summary>POST api/SignedDataMsgDBsIn/QuerySignedDataMsgDB - 查詢 InGoing 方向的 SignedDataMsgDB
        /// 原始訊息紀錄（含完整 msgJsonRequest/msgJsonReply）。</summary>
        public Task<(List<SignedDataMsgDB>? Result, string? RawBody, string? Error)> QuerySignedDataMsgDBInAsync(SignedDataMsgDBQuery query)
            => PostActionAsync<List<SignedDataMsgDB>>("api/SignedDataMsgDBsIn/QuerySignedDataMsgDB", query);

        /// <summary>POST api/SignedDataMsgDBsOut/QuerySignedDataMsgDB - 同上，OutGoing 方向。</summary>
        public Task<(List<SignedDataMsgDB>? Result, string? RawBody, string? Error)> QuerySignedDataMsgDBOutAsync(SignedDataMsgDBQuery query)
            => PostActionAsync<List<SignedDataMsgDB>>("api/SignedDataMsgDBsOut/QuerySignedDataMsgDB", query);
    }
}
