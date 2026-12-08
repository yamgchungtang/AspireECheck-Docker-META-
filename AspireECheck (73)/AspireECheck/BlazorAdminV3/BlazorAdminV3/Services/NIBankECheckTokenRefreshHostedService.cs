using Microsoft.Extensions.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace BlazorAdminV3.Services;

/// <summary>
/// Owns proactive refresh of NIBankECheck's shared access/refresh token pair, running for the lifetime of
/// this server process rather than any single user's browser session.
///
/// Why this exists: this app's NIBankECheck token is shared by all logged-in users of this app (by design -
/// one token pair, cached in NIAdminV1's NIDictionary under volumn "NIBankECheckIP"). It used to only get
/// refreshed by a page-scoped loop on RefreshEx.razor ("/refreshex") that only ran while someone happened to
/// keep that page open in a browser tab - in production, effectively never. This hosted service replaces
/// that: RefreshEx.razor now only exposes a manual "refresh now" trigger and a status display.
///
/// Deliberately self-contained rather than reusing DictionaryService/CheckQueryInGoingService: both of those
/// depend (directly, or via ProtectedSessionStorageHelper) on ProtectedSessionStorage, which does JS interop
/// over a live Blazor Server circuit's SignalR connection - DictionaryService.CreateAsync() in particular
/// calls _protectedSessionStore.GetAsync(...) to pull the CURRENT BROWSING USER's own NIAdminV1 login token
/// before calling NIDictionary. None of that exists for a singleton BackgroundService running independently
/// of any user session, so this talks to NIAdminV1's NIDictionary endpoints and NIBankECheck's
/// Login/RefreshToken endpoint directly over its own named HttpClients (registered in Program.cs) instead.
///
/// NOTE: as of this writing, NIAdminV1's NIDictionariesController has no [Authorize] attribute and
/// NIAdminV1's Program.cs sets no global fallback authorization policy, so its HGET/HSET actions are
/// effectively anonymous - this service calls them unauthenticated to match. If NIAdminV1 ever adds
/// authorization to that controller, this service will need its own way to obtain a token (there is no
/// "current browsing user" it can borrow one from, unlike DictionaryService) - not implemented here.
/// </summary>
public class NIBankECheckTokenRefreshHostedService : BackgroundService
{
    /// <summary>Named HttpClient pointing at NIBankECheck, registered in Program.cs.</summary>
    public const string NIBankECheckHttpClientName = "NIBankECheckTokenRefresh_NIBankECheck";

    /// <summary>Named HttpClient pointing at NIAdminV1 (for the NIDictionary HGET/HSET calls), registered in Program.cs.</summary>
    public const string NIAdminV1HttpClientName = "NIBankECheckTokenRefresh_NIAdminV1";

    /// <summary>Matches DictionaryService.UpdateTokenCacheNIBankECheckAsync's volumn - deliberately kept the
    /// same "IP" spelling for compatibility with whatever already reads/writes that key, even though
    /// GetTokenNIBankECheckAsync's own sibling reads from "NIBankECheck" (no "IP") - a pre-existing mismatch
    /// in that reference code, out of scope here.</summary>
    private const string DictionaryVolumn = "NIBankECheckIP";

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(60);

    private static readonly TimeSpan hour48 = TimeSpan.FromHours(48);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NIBankECheckTokenRefreshHostedService> _logger;

    /// <summary>Guards RefreshIfDueAsync so overlapping triggers (this loop plus, in the future, any manual
    /// "refresh now" call wired to this same service) can't race each other over the one shared refresh
    /// token - a stale concurrent refresh call could otherwise fail or clobber a newer token.</summary>
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public NIBankECheckTokenRefreshHostedService(
        IHttpClientFactory httpClientFactory,
        ILogger<NIBankECheckTokenRefreshHostedService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Small startup delay so this doesn't race NIAdminV1/NIBankECheck still coming up if everything is
        // launched together (e.g. under an orchestrator).
        try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshIfDueAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                // Never let one bad cycle kill the loop - unlike the old page-scoped version, there's no
                // user watching this to notice and restart it.
                _logger.LogError(ex, "NIBankECheck token refresh cycle failed unexpectedly.");
            }

            try { await Task.Delay(PollInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task RefreshIfDueAsync(CancellationToken cancellationToken)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            var (token, refreshToken, expirationString) = await ReadCachedTokensAsync(cancellationToken);
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(refreshToken))
            {
                _logger.LogDebug("NIBankECheck token refresh: no cached token pair in NIDictionary yet - nothing to do.");
                return;
            }

            // Same guard CheckQueryInGoingService.RefreshToken() already used (see that file's own notes on
            // why RefreshTokenExpirationString - a REFRESH token expiry, not the access token's - is still
            // being used as the "is it due" signal; this hosted service intentionally mirrors that existing,
            // already-fixed decision rather than introducing separate refresh-timing logic here).
            if (!DateTimeOffset.TryParseExact(
                    expirationString,
                    "yyyyMMddHHmmssfff",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeLocal,
                    out var dtExpire))
            {
                _logger.LogWarning("NIBankECheck token refresh: cached RefreshTokenExpirationString ('{Value}') did not parse - skipping this cycle.",
                    expirationString);
                return;
            }

            if (dtExpire > DateTimeOffset.Now + hour48)
            {
                return; // not due yet
            }

            await DoRefreshAsync(token, refreshToken, cancellationToken);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task DoRefreshAsync(string token, string refreshToken, CancellationToken cancellationToken)
    {
        var http = _httpClientFactory.CreateClient(NIBankECheckHttpClientName);
        using var response = await http.PostAsJsonAsync(
            "api/Login/RefreshToken",
            new { AccessToken = token, RefreshToken = refreshToken },
            cancellationToken);
        var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("NIBankECheck token refresh: HTTP {Status} calling RefreshToken. Body: {Body}",
                (int)response.StatusCode, rawBody);
            return;
        }

        // Deserialize into a local DTO shaped to match the server's actual (lowercase) JSON exactly, rather
        // than reusing BlazorAdminV3.Common.RefreshResult_Model (the PascalCase, Newtonsoft-attributed
        // swagger-generated copy) - that class, read via System.Text.Json with no case-insensitive option,
        // is exactly what caused the token-corruption bug fixed earlier in CheckQueryInGoingService.
        // RefreshToken(). Matching the wire format directly here sidesteps that whole class of bug.
        RefreshResultDto? result;
        try
        {
            result = JsonSerializer.Deserialize<RefreshResultDto>(rawBody);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "NIBankECheck token refresh: response body did not deserialize. Body: {Body}", rawBody);
            return;
        }

        if (result is null || result.errorCode != "0")
        {
            _logger.LogWarning("NIBankECheck token refresh failed (errorCode={ErrorCode}): {Message}",
                result?.errorCode, result?.message);
            return;
        }

        await WriteCachedTokensAsync(result, cancellationToken);
        _logger.LogInformation("NIBankECheck token refreshed successfully. New refresh-token expiry: {Expiration}",
            result.expirationString);
    }

    private async Task<(string? Token, string? RefreshToken, string? ExpirationString)> ReadCachedTokensAsync(CancellationToken cancellationToken)
    {
        var http = _httpClientFactory.CreateClient(NIAdminV1HttpClientName);
        var token = await HGetAsync(http, "Token", cancellationToken);
        var refreshToken = await HGetAsync(http, "RefreshToken", cancellationToken);
        var expirationString = await HGetAsync(http, "RefreshTokenExpirationString", cancellationToken);
        return (token, refreshToken, expirationString);
    }

    private async Task<string?> HGetAsync(HttpClient http, string field, CancellationToken cancellationToken)
    {
        var url = $"api/NIDictionaries/HGET?key={Uri.EscapeDataString(DictionaryVolumn)}&field={Uri.EscapeDataString(field)}";
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;

            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
            // HGET's action returns a bare string (or JSON null), not a wrapped object.
            return JsonSerializer.Deserialize<string?>(rawBody);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "NIBankECheck token refresh: HGET failed for field {Field}.", field);
            return null;
        }
    }

    private async Task WriteCachedTokensAsync(RefreshResultDto result, CancellationToken cancellationToken)
    {
        var http = _httpClientFactory.CreateClient(NIAdminV1HttpClientName);
        var fields = new (string Field, string? Value)[]
        {
            ("Token", result.token),
            ("RefreshToken", result.refreshToken),
            ("RefreshTokenExpirationString", result.expirationString),
        };

        foreach (var (field, value) in fields)
        {
            var url = $"api/NIDictionaries/HSET?key={Uri.EscapeDataString(DictionaryVolumn)}" +
                      $"&field={Uri.EscapeDataString(field)}&value={Uri.EscapeDataString(value ?? "")}";
            try
            {
                using var response = await http.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("NIBankECheck token refresh: failed to persist field {Field} to NIDictionary (HTTP {Status}).",
                        field, (int)response.StatusCode);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "NIBankECheck token refresh: HSET failed for field {Field}.", field);
            }
        }
    }

    /// <summary>Local mirror of NIGateV3._1.OutputModels.RefreshResult_Model's actual wire shape (lowercase
    /// property names matching the JSON exactly) - see the class-level remarks above for why this doesn't
    /// reuse either of the two existing RefreshResult_Model classes already in this project.</summary>
    private class RefreshResultDto
    {
        public string errorCode { get; set; } = "";
        public string message { get; set; } = "";
        public string token { get; set; } = "";
        public string refreshToken { get; set; } = "";
        public string expirationString { get; set; } = "";
    }
}
