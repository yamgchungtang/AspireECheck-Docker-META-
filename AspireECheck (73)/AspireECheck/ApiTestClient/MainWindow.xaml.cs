using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using ApiTestClient.Models;
using ApiTestClient.Panes;
using ApiTestClient.Services;

namespace ApiTestClient;

public partial class MainWindow : Window
{
    // HTTPS ports pulled from each project's Properties/launchSettings.json. Must be https, not the
    // sibling http port: every service calls app.UseHttpsRedirection(), which 307-redirects a plain-http
    // request to https on a DIFFERENT PORT. HttpClient's redirect handling strips the Authorization header
    // whenever the redirect target's authority (host+port) changes - so an http base URL works fine for
    // Login (no auth header to lose) but silently drops the Bearer token on every [Authorize] call after
    // it (Logout, and any future authenticated endpoint test), which looks like the server action never
    // running. Using https directly avoids the redirect hop entirely. Edit the Base URL box if a given
    // service is actually running on a different port/host in your setup.
    private static readonly List<ApiTarget> Targets = new()
    {
        new ApiTarget { Name = "NIBankECheck", BaseUrl = "https://localhost:7320" },
        new ApiTarget { Name = "NIECheck",     BaseUrl = "https://localhost:7321" },
        new ApiTarget { Name = "NIAdminV1",    BaseUrl = "https://localhost:7130" },
    };

    // Plain "new HttpClient()" uses the OS's default TLS validation, which performs full certificate-chain
    // + revocation checking against ASP.NET Core's self-signed localhost dev certificate. When that
    // revocation check can't complete quickly (no route to a CRL/OCSP endpoint, which is common on a dev
    // box), .NET's HttpClient hangs on the handshake until the overall request Timeout elapses - it doesn't
    // fail fast the way curl -k or a browser (which use a different/looser validation path) do. This is a
    // local-only test harness that only ever talks to localhost dev-cert HTTPS endpoints, so it's safe to
    // just accept any server certificate outright instead of eating that hang on every call.
    // Identity_DbContext (NIAdminV1) connects to a REMOTE SQL Server (192.168.1.211, per appsettings.json),
    // not a local DB. Confirmed via server console: it intermittently throws SqlException "Execution Timeout
    // Expired" - some queries take longer than SqlClient's default 30s command timeout. A 15s client-side
    // HttpClient.Timeout was shorter than that, so the WPF client was giving up (and misleadingly reporting
    // "Request timed out") before the server even finished trying. Raised to 60s so slow-but-eventually-
    // successful calls have a chance to complete. This doesn't fix the underlying remote-DB slowness (that's
    // a network/server-load issue on 192.168.1.211, outside this client's control) - it just stops this
    // client from cutting requests off early.
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
    })
    { Timeout = TimeSpan.FromSeconds(60) };

    private UserControl? _currentPane;
    private AuthenticatedApiClient? _currentClient;

    public MainWindow()
    {
        InitializeComponent();

        foreach (var target in Targets) TargetComboBox.Items.Add(target);
        TargetComboBox.SelectedIndex = 0;
    }

    private void TargetComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TargetComboBox.SelectedItem is ApiTarget target)
        {
            BaseUrlTextBox.Text = target.BaseUrl;

            // Only NIAdminV1 proxies calls to NIBankECheck (via NIAdminV1Pane's NIBankECheckClient), so the
            // IP:port input is only meaningful - and only shown - for that target.
            NIBankECheckAddressPanel.Visibility = target.Name == "NIAdminV1" ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        if (TargetComboBox.SelectedItem is not ApiTarget target)
        {
            StatusTextBlock.Text = "請先選擇服務。";
            return;
        }

        var baseUrl = BaseUrlTextBox.Text.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            StatusTextBlock.Text = "請輸入服務位址。";
            return;
        }

        // Every consuming project (NIBankECheck, NIECheck, NIAdminV1) exposes the same
        // POST /api/Login/Login route (attribute routing: [Route("/api/[controller]/[action]")] on
        // LoginController, action name Login) with the same request/response shape.
        var url = $"{baseUrl}/api/Login/Login";

        var request = new LoginRequest
        {
            Uid = "",
            UserName = UserNameTextBox.Text,
            Password = PasswordInput.Password,
        };

        LoginButton.IsEnabled = false;
        StatusTextBlock.Text = "傳送中...";
        ResultTextBox.Text = "";

        try
        {
            using var response = await Http.PostAsJsonAsync(url, request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                StatusTextBlock.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                ResultTextBox.Text = rawBody;
                return;
            }

            LoginResponse? result;
            try
            {
                result = JsonSerializer.Deserialize<LoginResponse>(rawBody,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException)
            {
                StatusTextBlock.Text = "HTTP 200，但回應內容並非預期的 JSON 格式。";
                ResultTextBox.Text = rawBody;
                return;
            }

            if (result == null)
            {
                StatusTextBlock.Text = "回應內容為空。";
                return;
            }

            if (result.errorCode == "0")
            {
                StatusTextBlock.Text = "登入成功。";
                ShowPane(target, baseUrl, UserNameTextBox.Text, result.token);
                return;
            }

            StatusTextBlock.Text = $"登入失敗（錯誤代碼={result.errorCode}）。";
            ResultTextBox.Text =
                $"錯誤代碼：{result.errorCode}\n" +
                $"訊息：　　{result.message}\n" +
                $"權杖：　　{result.token}\n\n" +
                $"原始回應：\n{rawBody}";
        }
        catch (HttpRequestException ex)
        {
            StatusTextBlock.Text = "連線失敗。";
            ResultTextBox.Text = $"無法連線至 {url}\n\n{ex.Message}\n\n" +
                                  "請確認目標服務是否正在執行，以及服務位址／連接埠是否正確。";
        }
        catch (TaskCanceledException)
        {
            StatusTextBlock.Text = "要求逾時。";
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Swaps LoginPanel out for the per-service pane matching the selected target. The token stays in
    /// memory for the rest of the session via the AuthenticatedApiClient handed to the pane - it's attached
    /// as a Bearer header on every request that client makes (including future endpoint tests, not just
    /// this initial display), so nothing downstream needs to re-supply it.
    /// </summary>
    private void ShowPane(ApiTarget target, string baseUrl, string userName, string token)
    {
        var client = new AuthenticatedApiClient(baseUrl, userName, token);

        UserControl pane = target.Name switch
        {
            // NIBankECheckAddressTextBox is only populated/visible for the NIAdminV1 target (see
            // TargetComboBox_SelectionChanged); pre-seeds NIAdminV1Pane's own "NIBankECheck 登入" base-URL
            // box so the user doesn't have to retype the address there after landing on the pane.
            "NIAdminV1" => new NIAdminV1Pane(client, NIBankECheckAddressTextBox.Text.Trim()),
            "NIECheck" => new NIECheckPane(client),
            "NIBankECheck" => new NIBankECheckPane(client),
            _ => throw new InvalidOperationException($"No pane registered for service '{target.Name}'."),
        };

        if (pane is ILoggedInPane loggedInPane)
        {
            loggedInPane.LogoutRequested += ReturnToLogin;
        }

        _currentPane = pane;
        _currentClient = client;
        PaneHost.Content = pane;
        PaneHost.Visibility = Visibility.Visible;
        LoginPanel.Visibility = Visibility.Collapsed;

        // ADDED (2026-10-29): each pane's own MenuList_SelectionChanged prefixes the window title
        // with the currently-selected menu item's label (see e.g. NIBankECheckPane.xaml.cs), but
        // nothing selects a menu item by default when a pane first loads - so without this reset, a
        // freshly-shown pane would still display whatever label was left over from the PREVIOUS
        // pane/session's last selection (stale and potentially for an entirely different service).
        // Reset to the static title here so it only shows a menu item's name once the user actually
        // picks one in this pane.
        Title = "AspireECheck API 測試工具";
    }

    /// <summary>
    /// Handles a pane's "Log out" click (fired after the pane's own best-effort server-side logout call
    /// has already completed - see AuthenticatedApiClient.LogoutAsync). Unhooks the event, disposes the
    /// client (dropping the in-memory token), and restores the login view.
    /// </summary>
    private void ReturnToLogin()
    {
        if (_currentPane is ILoggedInPane loggedInPane)
        {
            loggedInPane.LogoutRequested -= ReturnToLogin;
        }

        _currentClient?.Dispose();
        _currentClient = null;

        PaneHost.Content = null;
        _currentPane = null;
        PaneHost.Visibility = Visibility.Collapsed;
        LoginPanel.Visibility = Visibility.Visible;

        PasswordInput.Password = "";
        StatusTextBlock.Text = "已登出。";
        ResultTextBox.Text = "";

        // ADDED (2026-10-29): same reasoning as the one in ShowPane() above - logging out leaves the
        // title bar on whatever menu item label was last selected in the pane just closed, which no
        // longer means anything once back at the login screen.
        Title = "AspireECheck API 測試工具";
    }
}
