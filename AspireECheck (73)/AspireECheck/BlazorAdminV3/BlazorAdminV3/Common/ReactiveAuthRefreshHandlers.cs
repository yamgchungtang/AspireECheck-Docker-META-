using BlazorAdminV3.Services;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorAdminV3.Common
{
    /// <summary>
    /// Shared reactive-on-401 logic for BlazorAdminV3's outbound calls to NIBankECheck and NIECheck. Wired in
    /// as an <see cref="System.Net.Http.DelegatingHandler"/> on every typed <see cref="HttpClient"/> that
    /// targets one of those two servers (see Program.cs), so every existing service (CheckQueryOutGoingService,
    /// CheckQueryInGoingService, CheckQueryIssueService, BankInfoService(Center), etc.) gets this for free
    /// without any change to its own call sites.
    ///
    /// Flow per request: send it; if the response isn't 401, pass it through untouched. If it IS 401, read the
    /// {errorCode, message} challenge body NIBankECheck's/NIECheck's JwtBearerEvents.OnChallenge now writes
    /// (added earlier this project) - only "TOKEN_EXPIRED" is worth refreshing for, "TOKEN_INVALID" or an
    /// unparseable/older-server body means refreshing won't help and the original 401 is returned as-is.
    /// On TOKEN_EXPIRED: refresh (single-flight per server, since the cached token pair is shared/non-per-user
    /// by explicit design - see DictionaryService/NIDictionary "NIBankECheckIP"/"NIECheckIP" volumns), then
    /// replay the original request once with the new access token. If refresh itself fails, the original 401
    /// is returned (never an infinite loop, never a second retry).
    ///
    /// Proactive (background timer) refresh is a separate, optional concern - see
    /// NIBankECheckTokenRefreshHostedService. This handler is the "must have" reactive half.
    /// </summary>
    public abstract class ReactiveAuthRefreshHandlerBase : DelegatingHandler
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly DictionaryService _dic;
        private readonly ILogger _logger;
        private readonly SemaphoreSlim _refreshLock;

        protected ReactiveAuthRefreshHandlerBase(
            IHttpClientFactory httpClientFactory,
            DictionaryService dic,
            ILogger logger,
            SemaphoreSlim sharedRefreshLock)
        {
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _dic = dic ?? throw new ArgumentNullException(nameof(dic));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _refreshLock = sharedRefreshLock ?? throw new ArgumentNullException(nameof(sharedRefreshLock));
        }

        /// <summary>Label used only in log messages ("NIBankECheck" / "NIECheck").</summary>
        protected abstract string ServerLabel { get; }

        /// <summary>Name of the plain, undecorated named HttpClient (registered in Program.cs) used ONLY for
        /// the RefreshToken call itself. Deliberately not one of the decorated typed clients - reusing one of
        /// those here would re-enter this same handler and could recurse.</summary>
        protected abstract string RefreshHttpClientName { get; }

        protected abstract Task<Dictionary<string, string?>> GetCachedTokensAsync();

        protected abstract Task WriteCachedTokensAsync(RefreshResultDto result);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Buffer the outgoing body (if any) upfront so it can be replayed on retry - HttpRequestMessage
            // itself cannot be resent once its Content has been read/sent.
            byte[]? bodyBytes = null;
            string? mediaType = null;
            if (request.Content != null)
            {
                bodyBytes = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                mediaType = request.Content.Headers.ContentType?.MediaType;
            }

            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                return response;
            }

            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var errorCode = TryExtractErrorCode(rawBody);

            if (errorCode != "TOKEN_EXPIRED")
            {
                // TOKEN_INVALID, or an unparseable/older-server body - refreshing a token that was never
                // valid (or whose reason we can't determine) won't help. Restore the body (already consumed
                // above) and hand the original 401 back to the caller untouched.
                response.Content = new StringContent(rawBody, Encoding.UTF8, "application/json");
                return response;
            }

            response.Dispose();

            var refreshed = await RefreshIfDueAsync(cancellationToken).ConfigureAwait(false);
            if (!refreshed)
            {
                _logger.LogWarning("{Server} reactive-401: refresh failed, returning original 401 to caller.", ServerLabel);
                return new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent(rawBody, Encoding.UTF8, "application/json"),
                    RequestMessage = request
                };
            }

            var tokens = await GetCachedTokensAsync().ConfigureAwait(false);
            var newAccessToken = tokens.GetValueOrDefault("Token");

            var retryRequest = CloneRequest(request, bodyBytes, mediaType);
            retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken ?? "");

            _logger.LogInformation("{Server} reactive-401: token refreshed, replaying original request once.", ServerLabel);
            return await base.SendAsync(retryRequest, cancellationToken).ConfigureAwait(false);
        }

        private async Task<bool> RefreshIfDueAsync(CancellationToken cancellationToken)
        {
            await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var tokens = await GetCachedTokensAsync().ConfigureAwait(false);
                var accessToken = tokens.GetValueOrDefault("Token");
                var refreshToken = tokens.GetValueOrDefault("RefreshToken");

                if (string.IsNullOrEmpty(refreshToken))
                {
                    _logger.LogWarning("{Server} reactive-401: no cached refresh token available - cannot refresh.", ServerLabel);
                    return false;
                }

                var http = _httpClientFactory.CreateClient(RefreshHttpClientName);

                // Request body: NIBankECheck/NIECheck both use .AddNewtonsoftJson() globally for MVC
                // input/output formatting, and Newtonsoft's default model binding matches JSON property names
                // case-insensitively - so a PascalCase anonymous object serialized via System.Text.Json's
                // PostAsJsonAsync binds correctly server-side to TokenModel.AccessToken/RefreshToken.
                using var response = await http.PostAsJsonAsync(
                    "api/Login/RefreshToken",
                    new { AccessToken = accessToken, RefreshToken = refreshToken },
                    cancellationToken).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("{Server} reactive-401: RefreshToken call failed with HTTP {Status}.", ServerLabel, response.StatusCode);
                    return false;
                }

                // Response body: read as string and deserialize with Newtonsoft, NOT System.Text.Json's
                // ReadFromJsonAsync<RefreshResult_Model> - RefreshResult_Model only carries Newtonsoft
                // [JsonProperty] attributes, which System.Text.Json ignores. That exact double-deserialize
                // mismatch silently corrupted the cached NIBankECheck tokens earlier in this project
                // (CheckQueryInGoingService.RefreshToken) - not repeating it here. RefreshResultDto below is a
                // local, already-lowercase DTO shaped to match the server's actual wire format directly, so
                // plain System.Text.Json deserialization against it is safe.
                var raw = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var result = JsonConvert.DeserializeObject<RefreshResultDto>(raw);

                if (result is null || result.errorCode != "0")
                {
                    _logger.LogWarning("{Server} reactive-401: server rejected RefreshToken (errorCode={Code}).", ServerLabel, result?.errorCode);
                    return false;
                }

                await WriteCachedTokensAsync(result).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Server} reactive-401: refresh threw an exception.", ServerLabel);
                return false;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        private static string? TryExtractErrorCode(string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody)) return null;
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("errorCode", out var value))
                {
                    return value.GetString();
                }
            }
            catch (System.Text.Json.JsonException ex)
            {
                // Non-JSON or empty 401 body - either an older server, or something other than our own
                // JwtBearerEvents challenge handler produced this 401.
            }
            return null;
        }

        private static HttpRequestMessage CloneRequest(HttpRequestMessage original, byte[]? bodyBytes, string? mediaType)
        {
            var clone = new HttpRequestMessage(original.Method, original.RequestUri)
            {
                Version = original.Version
            };

            foreach (var header in original.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            if (bodyBytes != null)
            {
                clone.Content = new ByteArrayContent(bodyBytes);
                if (mediaType != null)
                {
                    clone.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
                }
            }

            return clone;
        }
    }

    /// <summary>Mirrors the actual wire shape of NIGateV3._1.OutputModels.RefreshResult_Model (lowercase
    /// properties, no attributes needed since that's how Newtonsoft's DefaultContractResolver serializes it
    /// server-side) - see the long comment in RefreshIfDueAsync above for why this exists as its own type
    /// instead of reusing BlazorAdminV3.Common.RefreshResult_Model.</summary>
    public sealed class RefreshResultDto
    {
        public string errorCode { get; set; } = "";
        public string message { get; set; } = "";
        public string token { get; set; } = "";
        public string refreshToken { get; set; } = "";
        public string expirationString { get; set; } = "";
    }

    public sealed class NIBankECheckAuthRefreshHandler : ReactiveAuthRefreshHandlerBase
    {
        public const string RefreshHttpClientNameConst = "AuthRefresh_NIBankECheck";
        private static readonly SemaphoreSlim SharedRefreshLock = new(1, 1);

        public NIBankECheckAuthRefreshHandler(IHttpClientFactory httpClientFactory, DictionaryService dic, ILogger<NIBankECheckAuthRefreshHandler> logger)
            : base(httpClientFactory, dic, logger, SharedRefreshLock)
        {
            _dicRef = dic;
        }

        private readonly DictionaryService _dicRef;

        protected override string ServerLabel => "NIBankECheck";
        protected override string RefreshHttpClientName => RefreshHttpClientNameConst;

        protected override Task<Dictionary<string, string?>> GetCachedTokensAsync()
            => _dicRef.GetTokenNIBankECheckAsync();

        protected override Task WriteCachedTokensAsync(RefreshResultDto result)
        {
            var mapped = new RefreshResult_Model
            {
                ErrorCode = result.errorCode,
                Token = result.token,
                RefreshToken = result.refreshToken,
                ExpirationString = result.expirationString
            };
            return _dicRef.UpdateTokenCacheNIBankECheckAsync(mapped);
        }
    }

    public sealed class NIECheckAuthRefreshHandler : ReactiveAuthRefreshHandlerBase
    {
        public const string RefreshHttpClientNameConst = "AuthRefresh_NIECheck";
        private static readonly SemaphoreSlim SharedRefreshLock = new(1, 1);

        public NIECheckAuthRefreshHandler(IHttpClientFactory httpClientFactory, DictionaryService dic, ILogger<NIECheckAuthRefreshHandler> logger)
            : base(httpClientFactory, dic, logger, SharedRefreshLock)
        {
            _dicRef = dic;
        }

        private readonly DictionaryService _dicRef;

        protected override string ServerLabel => "NIECheck";
        protected override string RefreshHttpClientName => RefreshHttpClientNameConst;

        protected override Task<Dictionary<string, string?>> GetCachedTokensAsync()
            => _dicRef.GetTokenNIECheckAsync();

        protected override Task WriteCachedTokensAsync(RefreshResultDto result)
        {
            var mapped = new RefreshResult_Model
            {
                ErrorCode = result.errorCode,
                Token = result.token,
                RefreshToken = result.refreshToken,
                ExpirationString = result.expirationString
            };
            return _dicRef.UpdateTokenCacheNIECheckAsync(mapped);
        }
    }
}
