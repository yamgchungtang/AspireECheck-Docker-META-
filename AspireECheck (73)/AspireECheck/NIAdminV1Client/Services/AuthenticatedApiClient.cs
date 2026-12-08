using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace NIAdminV1Client.Services;

/// <summary>
/// Holds the JWT returned by a successful /api/Login/Login call in memory for the lifetime of the logged-in
/// session, and wraps an HttpClient that already carries it as "Authorization: Bearer {token}" on every
/// request - so any endpoint test added to a pane later just calls Client.GetAsync/PostAsJsonAsync/etc.
/// without having to re-attach the token itself.
/// </summary>
public class AuthenticatedApiClient : IDisposable
{
    private readonly HttpClient _http;

    public string BaseUrl { get; }
    public string UserName { get; }
    public string Token { get; }

    public AuthenticatedApiClient(string baseUrl, string userName, string token)
    {
        BaseUrl = baseUrl;
        UserName = userName;
        Token = token;

        // Same reasoning as MainWindow.Http: skip TLS certificate/revocation validation, since this client
        // only ever talks to localhost ASP.NET Core dev-cert HTTPS endpoints and the default validation path
        // can hang on a revocation check instead of failing fast - see MainWindow.xaml.cs's Http field.
        // See MainWindow.xaml.cs's Http field: the remote SQL Server (192.168.1.211) NIAdminV1 talks to can
        // intermittently take longer than 15s to respond, so the client-side timeout is raised to 60s to
        // match/exceed the server's own 30s SqlClient command timeout instead of cutting requests off early.
        _http = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
        })
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(60),
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    // relativeUrl must NOT start with "/" - a leading slash would replace BaseAddress's path instead of
    // combining with it (standard System.Uri combine-with-base behavior).
    public Task<HttpResponseMessage> GetAsync(string relativeUrl) => _http.GetAsync(relativeUrl);

    public Task<HttpResponseMessage> PostAsync(string relativeUrl, HttpContent? content = null)
        => _http.PostAsync(relativeUrl, content ?? new StringContent(""));

    public Task<HttpResponseMessage> PostAsJsonAsync<T>(string relativeUrl, T value)
        => _http.PostAsJsonAsync(relativeUrl, value);

    public Task<HttpResponseMessage> PutAsJsonAsync<T>(string relativeUrl, T value)
        => _http.PutAsJsonAsync(relativeUrl, value);

    public Task<HttpResponseMessage> DeleteAsync(string relativeUrl)
        => _http.DeleteAsync(relativeUrl);

    /// <summary>
    /// Calls the shared LoginController's POST /api/Login/Logout (an [Authorize] action, satisfied by the
    /// Bearer token already attached above). Best-effort: the caller should proceed with the local logout
    /// (return to the login screen) regardless of whether this succeeds - a dead/expired token or an
    /// unreachable server shouldn't trap the user in the pane.
    /// </summary>
    public async Task<bool> LogoutAsync()
    {
        try
        {
            using var response = await PostAsync("api/Login/Logout");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    public void Dispose() => _http.Dispose();
}
