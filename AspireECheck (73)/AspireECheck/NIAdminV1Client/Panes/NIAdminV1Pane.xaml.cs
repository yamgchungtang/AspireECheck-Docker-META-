using Microsoft.Win32;
using NIAdminV1Client.Models;
using NIAdminV1Client.Services;
using NIAdminV1Client.Windows;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace NIAdminV1Client.Panes;

public partial class NIAdminV1Pane : UserControl, ILoggedInPane
{
    /// <summary>Raised once the (best-effort) server-side logout call has finished - MainWindow swaps back to the login view.</summary>
    public event Action? LogoutRequested;

    public AuthenticatedApiClient Client { get; }

    /// <summary>
    /// Set once the "NIBankECheck 登入" panel's LoginEx call succeeds - scoped to NIBankECheck's own base
    /// URL/token (a separate service from Client above, which only ever carries a NIAdminV1 token/base
    /// address). Any future feature added to this pane that needs to call NIBankECheck should reuse this
    /// client rather than opening its own HttpClient, so it automatically picks up a refreshed token too.
    /// </summary>
    public AuthenticatedApiClient? NIBankECheckClient { get; private set; }

    /// <summary>Refresh token from the most recent LoginEx/RefreshToken call, kept alongside
    /// NIBankECheckClient since AuthenticatedApiClient itself only holds the access token.</summary>
    private string? _nibankecheckRefreshToken;

    // NIAdminV1's Program.cs sets JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve on
    // every controller (to avoid cycles in EF navigation properties), which changes how it serializes
    // collections: "rows":[...] becomes "rows":{"$id":"2","$values":[...]}. Preserve here too so the
    // client-side deserializer knows to unwrap that $id/$values envelope instead of choking on it.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.Preserve,
    };

    /// <summary>Cell under the mouse pointer at the moment of the last right-click, captured so the
    /// "複製儲存格內容" context menu item (which fires with no direct reference to which cell was
    /// clicked) knows what to copy.</summary>
    private Telerik.Windows.Controls.GridView.GridViewCell? _rightClickedCell;

    public NIAdminV1Pane(AuthenticatedApiClient client, string? niBankECheckBaseUrl = null)
    {
        InitializeComponent();
        Client = client;

        HeaderText.Text = $"NIAdminV1 — 登入身分：{client.UserName}";
        BaseUrlText.Text = client.BaseUrl;
        TokenTextBox.Text = client.Token;

        // Pre-seed the "NIBankECheck 登入" panel's base-URL box from the IP:port entered on MainWindow's
        // own startup login screen (see MainWindow.ShowPane), so the user doesn't have to retype NIBankECheck's
        // address here too. Falls back to the XAML-declared default (https://localhost:7320) when the
        // startup field was left blank.
        if (!string.IsNullOrWhiteSpace(niBankECheckBaseUrl))
        {
            NIBankECheckBaseUrlBox.Text = niBankECheckBaseUrl;
        }

        InQueryCheckStatusBox.ItemsSource = NIAdminV1Client.Helpers.CheckStatusOptions.All;
        OutQueryCheckStatusBox.ItemsSource = NIAdminV1Client.Helpers.CheckStatusOptions.All;
        PayeeActionCheckStatusBox.ItemsSource = NIAdminV1Client.Helpers.CheckStatusOptions.All;
        DrawerActionCheckStatusBox.ItemsSource = NIAdminV1Client.Helpers.CheckStatusOptions.All;
    }

    private async void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        LogoutButton.IsEnabled = false;
        await Client.LogoutAsync();
        LogoutRequested?.Invoke();
    }

    /// <summary>2026-10-24 新增，取代一開始用 ListBox.ItemContainerStyle + Setter.Value 掛 ContextMenu
    /// 的寫法——那個寫法在 Setter.Value 裡面的 MenuItem 用 Click 屬性掛事件，會讓
    /// IComponentConnector.Connect() 產生的 connectionId 對應錯物件型別（MenuItem 被誤判成
    /// ListBoxItem），一開啟這個畫面就直接 XamlParseException / InvalidCastException，整個視窗都開不
    /// 起來。改成跟同檔案裡 ResultsGrid_PreviewMouseRightButtonDown / CopyCell_Click 完全一樣的既有
    /// 慣例：ContextMenu 直接掛在 MenuList 本身（真正存在於畫面樹上的元素），右鍵按下的當下先記住是
    /// 哪一個 ListBoxItem。</summary>
    private ListBoxItem? _rightClickedMenuItem;

    private void MenuList_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _rightClickedMenuItem = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
    }

    private void CopyMenuItemName_Click(object sender, RoutedEventArgs e)
    {
        if (_rightClickedMenuItem?.Content is not string label) return;
        try { Clipboard.SetText(label); } catch { /* 剪貼簿偶爾會被其他程式鎖住，複製失敗不影響主流程 */ }
    }

    private void MenuList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MenuList.SelectedItem is not ListBoxItem { Content: string label }) return;

        // ADDED (2026-10-29): mirrors NIBankECheckPane.xaml.cs's own MenuList_SelectionChanged - see
        // that one's comment for the full explanation. Shows the selected menu item's own label at
        // the left of the window's title bar so the currently-open section is visible at a glance.
        if (Window.GetWindow(this) is Window window)
        {
            window.Title = $"{label} — AspireECheck API 測試工具";
        }

        // ADDED (2026-10-29): mirrors NIBankECheckPane.xaml.cs's own HeaderText update - the bold
        // headline at the top of the page was fixed to the pane name since the constructor and never
        // reflected the selected menu item. Swap in the selected label here too.
        HeaderText.Text = $"{label} — 登入身分：{Client.UserName}";

        NIBankECheckLoginPanel.Visibility = Visibility.Collapsed;
        ClientSignPanel.Visibility = Visibility.Collapsed;
        InGoingQueryPanel.Visibility = Visibility.Collapsed;
        OutGoingQueryPanel.Visibility = Visibility.Collapsed;
        PayeeActionPanel.Visibility = Visibility.Collapsed;
        DrawerActionPanel.Visibility = Visibility.Collapsed;

        switch (label)
        {
            case "NIBankECheck 登入":
                NIBankECheckLoginPanel.Visibility = Visibility.Visible;
                break;
            case "用戶端簽章":
                ClientSignPanel.Visibility = Visibility.Visible;
                _ = LoadClientSignBindingOptionsAsync();
                break;
            case "提示銀行查詢":
                InGoingQueryPanel.Visibility = Visibility.Visible;
                _ = LoadInGoingBindingOptionsAsync();
                break;
            case "提回銀行查詢":
                OutGoingQueryPanel.Visibility = Visibility.Visible;
                _ = LoadOutGoingBindingOptionsAsync();
                break;
            case "受款人作業":
                PayeeActionPanel.Visibility = Visibility.Visible;
                _ = LoadPayeeActionBindingOptionsAsync();
                break;
            case "發票人作業":
                DrawerActionPanel.Visibility = Visibility.Visible;
                _ = LoadDrawerActionBindingOptionsAsync();
                break;
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // NIBankECheck 登入 (LoginEx / RefreshToken) - NIBankECheck.Controllers.LoginController, ported from
    // BlazorAdminV3's LoginEx.razor. NIBankECheck is a separate service from this pane's own NIAdminV1
    // Client, so these calls use a fresh, unauthenticated HttpClient (LoginEx/RefreshToken are both
    // [AllowAnonymous]) rather than Client - there is no NIAdminV1 token that would work against it anyway.
    // ---------------------------------------------------------------------------------------------------

    private async void LoginExButton_Click(object sender, RoutedEventArgs e)
    {
        var baseUrl = NIBankECheckBaseUrlBox.Text.Trim();
        var userName = NIBankECheckUserNameBox.Text.Trim();
        var password = NIBankECheckPasswordInput.Password;

        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            NIBankECheckLoginStatusText.Text = "請輸入服務位址、帳號與密碼。";
            return;
        }

        NIBankECheckLoginStatusText.Text = "登入中...";
        LoginExButton.IsEnabled = false;

        try
        {
            using var http = CreateNIBankECheckHttpClient(baseUrl);
            var request = new NIBankECheckLoginRequest { UserName = userName, Password = password };
            using var response = await http.PostAsJsonAsync("api/Login/LoginEx", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                NIBankECheckLoginStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<NIBankECheckLoginResult>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                NIBankECheckLoginStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"登入失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ApplyNIBankECheckTokens(baseUrl, userName, result);
            NIBankECheckLoginStatusText.Text = "登入成功，已取得存取權杖與刷新權杖。\n"
                + "之後呼叫遇到 401（TOKEN_EXPIRED）時將自動刷新重試，屬被動式，非背景定時刷新。";
            await PersistNIBankECheckTokensAsync(result);
        }
        catch (HttpRequestException ex)
        {
            NIBankECheckLoginStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            NIBankECheckLoginStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            NIBankECheckLoginStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            LoginExButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with the current access+refresh token pair. Per LoginController's
    /// actual implementation this only succeeds once the access token has genuinely expired (IsTokenExpired
    /// check) - calling it too early returns errorCode "4" ("訪問令牌未過期,刷新令牌未過期"), not a new pair.
    /// </summary>
    private async void RefreshTokenButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await EnsureNIBankECheckClientAsync(NIBankECheckLoginStatusText))
        {
            return;
        }

        if (string.IsNullOrEmpty(_nibankecheckRefreshToken))
        {
            NIBankECheckLoginStatusText.Text = "此帳號沒有可用的刷新權杖（僅屬於 JWTRefresh 角色的帳號才會核發），請重新登入（LoginEx）。";
            return;
        }

        NIBankECheckLoginStatusText.Text = "刷新中...";
        RefreshTokenButton.IsEnabled = false;

        try
        {
            await RefreshNIBankECheckTokenAsync(NIBankECheckLoginStatusText);
        }
        finally
        {
            RefreshTokenButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with NIBankECheckClient's current access token plus
    /// _nibankecheckRefreshToken, and on success re-applies and re-persists the new pair. Shared by the
    /// manual "重新整理權杖" button and by CallNIBankECheckWithAutoRefreshAsync's automatic-on-401 path
    /// below, so both go through the exact same refresh/apply/persist logic. Assumes the caller has already
    /// confirmed NIBankECheckClient/_nibankecheckRefreshToken are populated (EnsureNIBankECheckClientAsync).
    /// Uses NIBankECheckClient's own BaseUrl/UserName (not the textboxes, which the user may have since
    /// edited) so this reflects whichever login actually produced the token being refreshed.
    /// </summary>
    private async Task<bool> RefreshNIBankECheckTokenAsync(TextBlock statusText)
    {
        if (NIBankECheckClient is null || string.IsNullOrEmpty(_nibankecheckRefreshToken))
        {
            statusText.Text = "沒有可用的存取權杖/刷新權杖可供刷新，請先登入（LoginEx）。";
            return false;
        }

        var baseUrl = NIBankECheckClient.BaseUrl;
        var userName = NIBankECheckClient.UserName;

        try
        {
            using var http = CreateNIBankECheckHttpClient(baseUrl);
            var request = new NIBankECheckTokenModel
            {
                AccessToken = NIBankECheckClient.Token,
                RefreshToken = _nibankecheckRefreshToken,
            };
            using var response = await http.PostAsJsonAsync("api/Login/RefreshToken", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                statusText.Text = $"刷新失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return false;
            }

            var result = JsonSerializer.Deserialize<NIBankECheckLoginResult>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                statusText.Text = result is null
                    ? "刷新失敗：回應內容為空。"
                    : $"刷新失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return false;
            }

            ApplyNIBankECheckTokens(baseUrl, userName, result);
            statusText.Text = "權杖已刷新。";
            await PersistNIBankECheckTokensAsync(result);
            return true;
        }
        catch (HttpRequestException ex)
        {
            statusText.Text = $"連線失敗：{ex.Message}";
            return false;
        }
        catch (TaskCanceledException)
        {
            statusText.Text = "要求逾時。";
            return false;
        }
        catch (JsonException)
        {
            statusText.Text = "回應內容並非預期的 JSON 格式。";
            return false;
        }
    }

    /// <summary>
    /// Calls a NIBankECheck endpoint through NIBankECheckClient, transparently refreshing the access token
    /// and retrying once if the server reports it expired (HTTP 401) - a reactive counterpart to
    /// RefreshEx.razor's auto-refresh loop.
    ///
    /// RefreshEx.razor's loop instead polls on a timer and decides whether to refresh by checking a cached
    /// "RefreshTokenExpirationString" - but per LoginController.cs (both the LoginEx and RefreshToken actions
    /// set expiration/expirationString from user.RefreshTokenExpiryTime), that field is actually the REFRESH
    /// token's own expiry, not the access token's - so it can't reliably predict when the access token
    /// itself (the one presented on every other call) has expired. Reacting to the server's actual 401 is
    /// the reliable signal instead, and this pane has no polling loop/timer to maintain.
    ///
    /// NIBankECheck's JwtBearerEvents (Program.cs) now tells us WHY a 401 happened: errorCode "TOKEN_EXPIRED"
    /// means the access token specifically expired (worth refreshing), anything else - "TOKEN_INVALID" for a
    /// missing/malformed/bad-signature token, or an older server that predates this feature and returns no
    /// body at all - means refreshing is pointless, since a bad token stays bad after a refresh. Only spend a
    /// refresh call when the server actually says "expired".
    /// </summary>
    private async Task<HttpResponseMessage> CallNIBankECheckWithAutoRefreshAsync(
        Func<Task<HttpResponseMessage>> call, TextBlock statusText)
    {
        var response = await call();
        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
        {
            return response;
        }

        NIBankECheckAuthChallengeResult? challenge = null;
        try
        {
            var rawBody = await response.Content.ReadAsStringAsync();
            challenge = JsonSerializer.Deserialize<NIBankECheckAuthChallengeResult>(rawBody, JsonOptions);
        }
        catch (JsonException)
        {
            // Non-JSON or empty 401 body - either an older server, or something other than our own
            // JwtBearerEvents challenge handler produced this 401. Fall through and treat as "don't know why".
        }

        if (challenge?.errorCode != "TOKEN_EXPIRED")
        {
            statusText.Text = challenge is not null
                ? $"存取權杖被拒絕（{challenge.errorCode}）：{challenge.message}"
                : "存取權杖被拒絕（HTTP 401），且無法判斷原因，可能是伺服器版本較舊 - 請重新登入。";
            return response; // still the original 401 - let the caller report it normally, no point refreshing
        }

        response.Dispose();
        statusText.Text = "偵測到存取權杖已過期（TOKEN_EXPIRED），正在自動刷新...";

        if (!await RefreshNIBankECheckTokenAsync(statusText))
        {
            statusText.Text += " 自動刷新失敗，請重新登入（LoginEx）。";
            return await call(); // let the caller see/report the original 401 the normal way
        }

        return await call();
    }

    /// <summary>
    /// Persists the NIBankECheck token pair into NIAdminV1's own NIDictionary (a Redis-backed key/value
    /// cache reachable at GET /api/NIDictionaries/HSET on this pane's own service), via Client - the
    /// AuthenticatedApiClient already scoped/authorized to NIAdminV1 - rather than the in-memory-only
    /// NIBankECheckClient/_nibankecheckRefreshToken fields, so the tokens survive past this WPF process.
    ///
    /// Mirrors BlazorAdminV3's DictionaryService.UpdateTokenCacheNIBankECheckAsync, written under the same
    /// volumn it uses: "NIBankECheckIP". Note that method's own sibling GetTokenNIBankECheckAsync reads back
    /// from volumn "NIBankECheck" instead (no "IP") - an apparent mismatch in that reference code - so a
    /// reader following that same read method would not find what this writes under "NIBankECheckIP".
    ///
    /// Each field is HSET individually (key=volumn, field=field name, value); failures are reported as
    /// warnings appended to the status text rather than thrown, since the login itself already succeeded -
    /// this is a best-effort mirror to the server-side cache, not a requirement for this pane to keep working.
    /// </summary>
    private async Task PersistNIBankECheckTokensAsync(NIBankECheckLoginResult result)
    {
        var fields = new (string Field, string? Value)[]
        {
            ("Token", result.token),
            ("RefreshToken", result.refreshToken),
            ("RefreshTokenExpirationString", result.expirationString),
        };

        foreach (var (field, value) in fields)
        {
            try
            {
                var url = "api/NIDictionaries/HSET?key=" + Uri.EscapeDataString("NIBankECheckIP")
                    + "&field=" + Uri.EscapeDataString(field)
                    + "&value=" + Uri.EscapeDataString(value ?? "");
                using var response = await Client.GetAsync(url);
                var rawBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    NIBankECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 失敗：HTTP {(int)response.StatusCode}）";
                    continue;
                }

                var dicResult = JsonSerializer.Deserialize<NIDictionaryResult>(rawBody, JsonOptions);
                if (dicResult is not null && dicResult.errorCode != "0")
                {
                    NIBankECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 失敗：{dicResult.message}）";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                NIBankECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 時發生例外：{ex.Message}）";
            }
        }
    }

    /// <summary>
    /// Reads a single field back from NIAdminV1's NIDictionary (GET /api/NIDictionaries/HGET) under the same
    /// volumn PersistNIBankECheckTokensAsync writes to ("NIBankECheckIP"). HGET's action returns a bare
    /// string (or JSON null) rather than a wrapped DTO, so the response body is deserialized as a raw string.
    /// </summary>
    private async Task<string?> HGetNIBankECheckDictionaryFieldAsync(string field)
    {
        var url = "api/NIDictionaries/HGET?key=" + Uri.EscapeDataString("NIBankECheckIP")
            + "&field=" + Uri.EscapeDataString(field);
        using var response = await Client.GetAsync(url);
        if (!response.IsSuccessStatusCode) return null;

        var rawBody = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrEmpty(rawBody)) return null;

        // BUGFIX: HGET's action declares a bare "string?" return type (not wrapped in an ActionResult/DTO),
        // so ASP.NET Core's StringOutputFormatter writes the value as plain, UNQUOTED text rather than a
        // JSON-encoded string. A JWT access token conventionally starts with "eyJ..." (the base64 encoding
        // of a JSON header's opening brace), which isn't a valid JSON value on its own - JsonSerializer.Deserialize<string?> on the raw body
        // threw "'e' is an invalid start of a value" the first time a real token round-tripped through
        // here. Use the body verbatim; only attempt JSON decoding if it actually looks like a JSON string
        // literal (defensive, in case the server-side contract ever changes to JSON-encode it).
        if (rawBody.Length >= 2 && rawBody[0] == '"' && rawBody[^1] == '"')
        {
            try
            {
                return JsonSerializer.Deserialize<string?>(rawBody, JsonOptions);
            }
            catch (JsonException)
            {
                // Looked quoted but wasn't valid JSON after all - fall through and use it verbatim.
            }
        }

        return rawBody;
    }

    /// <summary>
    /// Makes sure NIBankECheckClient is populated before a NIBankECheck call, fetching the token pair from
    /// NIAdminV1's NIDictionary if it isn't already in memory - e.g. right after this WPF app is restarted,
    /// when NIBankECheckClient is null but an earlier session already persisted tokens via
    /// PersistNIBankECheckTokensAsync. The NIDictionary only mirrors the token pair itself (Token/
    /// RefreshToken/RefreshTokenExpirationString - matching what GetTokenNIBankECheckAsync returns in the
    /// reference), so the base URL/username still come from this panel's own textboxes.
    ///
    /// Returns true once NIBankECheckClient is usable (either it already was, or it was just restored),
    /// false if there's nothing to restore - the caller should bail out with its own status message in
    /// that case (no tokens have ever been saved, or the base URL box is empty).
    /// </summary>
    private async Task<bool> EnsureNIBankECheckClientAsync(TextBlock statusText)
    {
        if (NIBankECheckClient is not null) return true;

        var baseUrl = NIBankECheckBaseUrlBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            statusText.Text = "請輸入服務位址。";
            return false;
        }

        statusText.Text = "尚未登入，正在從 NIDictionary 讀取先前儲存的權杖...";

        try
        {
            var token = await HGetNIBankECheckDictionaryFieldAsync("Token");
            if (string.IsNullOrEmpty(token))
            {
                statusText.Text = "NIDictionary 中尚無已儲存的權杖，請先登入（LoginEx）。";
                return false;
            }

            var refreshToken = await HGetNIBankECheckDictionaryFieldAsync("RefreshToken");
            var expirationString = await HGetNIBankECheckDictionaryFieldAsync("RefreshTokenExpirationString");

            var userName = NIBankECheckUserNameBox.Text.Trim();
            NIBankECheckClient = new AuthenticatedApiClient(baseUrl, userName, token);
            _nibankecheckRefreshToken = refreshToken;

            AccessTokenBox.Text = token;
            RefreshTokenBox.Text = refreshToken ?? "";
            ExpirationText.Text = string.IsNullOrEmpty(expirationString)
                ? "已從 NIDictionary 還原權杖（無到期時間資訊）。"
                : $"已從 NIDictionary 還原權杖，刷新權杖到期時間字串：{expirationString}";
            RefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(refreshToken);
            TestCallButton.IsEnabled = true;

            statusText.Text = "已從 NIDictionary 還原權杖。";
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            statusText.Text = $"從 NIDictionary 讀取權杖失敗：{ex.Message}";
            return false;
        }
    }

    /// <summary>(Re)builds NIBankECheckClient from a LoginEx/RefreshToken result and updates the token
    /// display fields. Disposes any previously-held client first (a fresh AuthenticatedApiClient is created
    /// each time since its Token is set only in the constructor, not mutable in place).</summary>
    private void ApplyNIBankECheckTokens(string baseUrl, string userName, NIBankECheckLoginResult result)
    {
        NIBankECheckClient?.Dispose();
        NIBankECheckClient = new AuthenticatedApiClient(baseUrl, userName, result.token);
        _nibankecheckRefreshToken = result.refreshToken;

        AccessTokenBox.Text = result.token;
        RefreshTokenBox.Text = result.refreshToken;
        ExpirationText.Text = string.IsNullOrEmpty(result.refreshToken)
            ? "此帳號未核發刷新權杖（僅屬於 JWTRefresh 角色的帳號才會核發）。"
            : $"刷新權杖到期時間：{result.expiration:yyyy-MM-dd HH:mm:ss} zzz";
        RefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(result.refreshToken);
        TestCallButton.IsEnabled = true;
    }

    /// <summary>
    /// Proves the bearer token actually works, not just that LoginEx returned one - calls a real
    /// [Authorize] NIBankECheck endpoint (GET /api/Account/GetRoles, the same one 角色資料維護 uses) through
    /// NIBankECheckClient and reports back the HTTP result / role count.
    /// </summary>
    private async void TestCallButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await EnsureNIBankECheckClientAsync(TestCallStatusText))
        {
            return;
        }

        TestCallStatusText.Text = "呼叫中...";
        TestCallButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/Account/GetRoles"), TestCallStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // For a 401, CallNIBankECheckWithAutoRefreshAsync already left a specific reason in
                // TestCallStatusText (TOKEN_EXPIRED-but-refresh-failed, TOKEN_INVALID, or "reason unknown") -
                // don't clobber that with a generic message. Anything else (500, timeout-as-HTTP-error, etc.)
                // still gets the plain HTTP status line here.
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    TestCallStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var roles = JsonSerializer.Deserialize<List<ComboboxDataDto>>(rawBody, JsonOptions);
            TestCallStatusText.Text = $"呼叫成功：GET /api/Account/GetRoles 回傳 {roles?.Count ?? 0} 個角色，權杖有效。";
        }
        catch (HttpRequestException ex)
        {
            TestCallStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            TestCallStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            TestCallStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            TestCallButton.IsEnabled = true;
        }
    }

    /// <summary>Same cert-bypass/60s-timeout reasoning as MainWindow.Http/AuthenticatedApiClient - this app
    /// only ever talks to localhost ASP.NET Core dev-cert HTTPS endpoints.</summary>
    private static HttpClient CreateNIBankECheckHttpClient(string baseUrl) => new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
    })
    {
        BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(60),
    };

    /// <summary>
    /// Walks up the visual tree from the click point to find the GridViewCell that was right-clicked, since
    /// RadGridView's ContextMenu itself has no reference to which cell it was opened on.
    /// </summary>
    private void ResultsGrid_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _rightClickedCell = FindAncestor<Telerik.Windows.Controls.GridView.GridViewCell>(e.OriginalSource as DependencyObject);
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match) return match;
            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }
        return null;
    }

    private void CopyCell_Click(object sender, RoutedEventArgs e)
    {
        if (_rightClickedCell is null) return;
        Clipboard.SetText(_rightClickedCell.Value?.ToString() ?? "");
    }

    /// <summary>Pretty-prints a raw JSON response body for display, falling back to the raw text unchanged
    /// if it isn't valid JSON (e.g. an empty body, or a non-JSON error page from some intermediary).</summary>
    private static string PrettyPrintJson(string rawBody)
    {
        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return "(空白回應)";
        }

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            // Encoder: System.Text.Json's default encoder escapes all non-ASCII characters (Chinese
            // included) as \uXXXX, even though the raw response body already has them as plain UTF-8
            // text. This is purely a display re-serialization for the test client (not going into HTML),
            // so it's safe to relax the encoder to pass CJK and other non-ASCII characters through
            // unescaped.
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            return JsonSerializer.Serialize(doc.RootElement, options);
        }
        catch (JsonException)
        {
            return rawBody;
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // Client Sign - ported from NIBankECheckPane's own "Client Sign" panel; routed through
    // NIBankECheckClient/EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync like the other
    // ported NIBankECheck panels above. PrettyPrintJson is NOT duplicated here - it's reused from this
    // file's own already-ported API8.0 panel.
    //
    // The actual PKCS#7 signing step below fetches the current user's bound/custodial certificate's
    // THUMBPRINT from NIAdminV1's own GET api/Account/GetCertStatus (via this pane's own Client property -
    // NOT NIBankECheckClient), then signs LOCALLY on this machine via
    // NIECheckCommon.Common.Pkcs7Signer.SignBase64WithCertificateFromStore, looking up that same thumbprint
    // in THIS machine's own CurrentUser\My store (StoreName.My/StoreLocation.CurrentUser).
    //
    // IMPORTANT: GetCertStatus's thumbprint identifies a certificate in the *NIAdminV1 server's own*
    // certificate store (see AccountController.GetCertStatus/_userManager.GetAuthenticationTokenAsync -
    // the thumbprint recorded in AspNetUserTokens via the "憑證代管簽章設定" flow). Signing locally with
    // that thumbprint only succeeds if the SAME certificate (with its private key) has ALSO been installed
    // in this machine's own CurrentUser\My store; otherwise SignBase64WithCertificateFromStore throws
    // CryptographicException ("找不到指紋為 ... 的憑證" / "沒有可用的私鑰"), caught below with a clearer
    // message. This was an explicit choice (see conversation) over the alternative - calling NIAdminV1's
    // own POST api/Account/SignString instead, which signs on the server where the key actually lives and
    // has no such local-installation requirement (that's what ApiTestClientBlazor's own ClientSign.razor
    // GetBase64AndSignAsync/CustodialSigningService.SignStringAsync does, and what EndorsementWindow's own
    // signing step in this app still does).

    /// <summary>Mirrors AccountController's GetCertStatus response shape (CertStatusResult(string?
    /// Thumbprint, DateTime? NotAfter, bool IsExpired)) - Thumbprint/NotAfter are null when the current
    /// user has not set up a custodial certificate yet.</summary>
    private class ClientSignCertStatusResult
    {
        public string? Thumbprint { get; set; }
        public DateTime? NotAfter { get; set; }
        public bool IsExpired { get; set; }
    }

    /// <summary>One row of ClientSignBindingCombo's ItemsSource - wraps a CheckAccountBinding (from the
    /// currently logged-in NIAdminV1 user's own "api/Account/GetCheckAccountBindings") with the display
    /// Label text and a Key the combo can select by. Matches ApiTestClientBlazor's ClientSign.razor
    /// BindingOption nested class field-for-field (same selector, ported here for the WPF client - this
    /// panel always makes the two fields required/read-only and fills them only via the selector, unlike
    /// ClientSign.razor's own optional/editable combo, per the explicit instruction to follow the
    /// OutGoingQuery/DrawerAction panels' pattern above instead).</summary>
    private class ClientSignBindingOption
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public CheckAccountBinding Binding { get; set; } = null!;
    }

    /// <summary>Populates ClientSignBindingCombo from GET api/Account/GetCheckAccountBindings - called via
    /// Client (this pane's own NIAdminV1 AuthenticatedApiClient), NOT NIBankECheckClient. Same
    /// payingBkCod-non-empty filter as LoadOutGoingBindingOptionsAsync/LoadDrawerActionBindingOptionsAsync
    /// above, for the same reason (this panel's 付款行代號／發票人帳號 are the paying/drawer side).</summary>
    private async Task LoadClientSignBindingOptionsAsync()
    {
        try
        {
            using var response = await Client.GetAsync("api/Account/GetCheckAccountBindings");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ClientSignStatusText.Text = $"讀取已綁定支票帳戶失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var bindings = JsonSerializer.Deserialize<List<CheckAccountBinding>>(rawBody, JsonOptions) ?? new();
            ClientSignBindingCombo.ItemsSource = bindings.Where(b => !string.IsNullOrEmpty(b.payingBkCod)).Select(b => new ClientSignBindingOption
            {
                Key = $"{b.payingBkCod}|{b.drwrAcctNo}",
                Label = (b.isDefault ? "★ " : "") + b.payingBkCod + " / " + b.drwrAcctNo +
                        (string.IsNullOrEmpty(b.drwr) ? "" : $"（{b.drwr}）"),
                Binding = b,
            }).ToList();
        }
        catch (HttpRequestException ex)
        {
            ClientSignStatusText.Text = $"讀取已綁定支票帳戶時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ClientSignStatusText.Text = "讀取已綁定支票帳戶逾時。";
        }
        catch (JsonException)
        {
            ClientSignStatusText.Text = "讀取已綁定支票帳戶回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>Fills the now-readonly ClientSignPayingBkCodBox/ClientSignDrwrAcctNoBox from the selected
    /// binding - same mapping as OutGoingBindingCombo_SelectionChanged/DrawerActionBindingCombo_SelectionChanged
    /// above (payingBkCod as-is, drwrAcctNo as-is/unpadded - ClientSignSubmitButton_Click's own payload
    /// builder already sends drwrAcctNo untouched, via CheckBaseInfo.drwrAcctNo).</summary>
    private void ClientSignBindingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ClientSignBindingCombo.SelectedItem is not ClientSignBindingOption option) return;
        ClientSignPayingBkCodBox.Text = option.Binding.payingBkCod ?? "";
        ClientSignDrwrAcctNoBox.Text = option.Binding.drwrAcctNo;
    }

    private async void ClientSignSubmitButton_Click(object sender, RoutedEventArgs e)
    {
        ClientSignStatusText.Text = "";
        ClientSignBase64Text.Text = "尚未送出。";
        ClientSignPkcs7Text.Text = "尚未簽章。";

        if (string.IsNullOrWhiteSpace(ClientSignPayingBkCodBox.Text) || string.IsNullOrWhiteSpace(ClientSignDrwrAcctNoBox.Text))
        {
            ClientSignStatusText.Text = "請先從上方「從已綁定支票帳戶選擇」選擇一筆支票帳戶，以填入「付款行代號」與「發票人帳號」－此二欄位為必填。";
            return;
        }

        if (!long.TryParse(ClientSignAmtBox.Text.Trim(), out var amt))
        {
            ClientSignStatusText.Text = "金額必須為數字。";
            return;
        }

        if (ClientSignCheckDPicker.SelectedDate is not { } checkDDate)
        {
            ClientSignStatusText.Text = "請選擇發票日。";
            return;
        }
        var checkD = checkDDate.ToString("yyyyMMdd");

        // payeeAcctInfo (PayeeInfo.payeeAcctInfo) is spec'd as "執票人之銀行往來帳號 (右靠左補0，需填滿16位)"
        // - callers are expected to type their actual account number and have it zero-padded to exactly
        // 16 digits, not type all 16 digits themselves. Without this, a shorter account number (the normal
        // case) fails server-side validation: StringLength(16,16) + RegularExpression ^\d{16}$.
        var payeeAcctInfoRaw = ClientSignPayeeAcctInfoBox.Text.Trim();
        if (payeeAcctInfoRaw.Length > 16)
        {
            ClientSignStatusText.Text = "執票人帳號長度不可超過 16 碼。";
            return;
        }
        var payeeAcctInfo = payeeAcctInfoRaw.PadLeft(16, '0');

        var payload = new ECheck.Models.API01.UserSignedSignaturePayload
        {
            checkBaseInfo = new ECheck.Models.API01.CheckBaseInfo
            {
                checkNo = ClientSignCheckNoBox.Text.Trim(),
                checkD = checkD,
                currCod = ClientSignCurrCodBox.Text.Trim(),
                amt = amt,
                checkType = ClientSignCheckTypeBox.Text.Trim(),
                payingBkCod = ClientSignPayingBkCodBox.Text.Trim(),
                drwrAcctNo = ClientSignDrwrAcctNoBox.Text.Trim(),
            },
            payeeInfo = new ECheck.Models.API01.PayeeInfo
            {
                payeeBkCod = ClientSignPayeeBkCodBox.Text.Trim(),
                payeeAcctInfo = payeeAcctInfo,
                payeeNo = ClientSignPayeeNoBox.Text.Trim(),
                payeeIdNo = ClientSignPayeeIdNoBox.Text.Trim(),
            },
        };

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return;
        }

        ClientSignSubmitButton.IsEnabled = false;
        ClientSignStatusText.Text = "送出中（GetBase64ToSign）...";
        try
        {
            string base64;
            using (var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/GetBase64ToSign", payload),
                ClientSignStatusText))
            {
                var rawBody = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                    {
                        ClientSignStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                    }
                    ClientSignBase64Text.Text = PrettyPrintJson(rawBody);
                    return;
                }

                // GetBase64ToSign returns ActionResult<string> - the body is a plain JSON string literal
                // (quoted), not an object, so it needs unwrapping rather than being used as-is.
                base64 = JsonSerializer.Deserialize<string>(rawBody) ?? rawBody;
            }

            ClientSignBase64Text.Text = base64;
            #region 綁定憑證簽章
            ClientSignStatusText.Text = "查詢綁定憑證指紋（GetCertStatus）...";
            string thumbprint;
            using (var certStatusResponse = await Client.GetAsync("api/Account/GetCertStatus"))
            {
                var certStatusRawBody = await certStatusResponse.Content.ReadAsStringAsync();
                if (!certStatusResponse.IsSuccessStatusCode)
                {
                    ClientSignStatusText.Text = $"讀取綁定憑證狀態失敗：HTTP {(int)certStatusResponse.StatusCode} {certStatusResponse.ReasonPhrase} {certStatusRawBody}";
                    return;
                }

                var certStatus = JsonSerializer.Deserialize<ClientSignCertStatusResult>(certStatusRawBody, JsonOptions);
                if (string.IsNullOrEmpty(certStatus?.Thumbprint))
                {
                    ClientSignStatusText.Text = "目前登入使用者尚未設定綁定憑證（請先至「憑證綁定簽章設定」匯入憑證）。";
                    return;
                }
                if (certStatus.IsExpired)
                {
                    ClientSignStatusText.Text = $"綁定憑證已於 {certStatus.NotAfter:yyyy-MM-dd HH:mm} 過期，請先更新憑證。";
                    return;
                }

                thumbprint = certStatus.Thumbprint;
            }

            // See this method's own leading comment for why this thumbprint (from the server's own
            // GetCertStatus) must ALSO exist in this machine's own CurrentUser\My store for the next line
            // to succeed.
            ClientSignStatusText.Text = "簽章中...";
            var detached = false;
            var digestOid = "2.16.840.1.101.3.4.2.1";
            var pkcs7Base64 = await Task.Run(() => NIECheckCommon.Common.Pkcs7Signer.SignBase64WithCertificateFromStore(
                base64, thumbprint, StoreName.My, StoreLocation.CurrentUser, detached, digestOid));
            ClientSignPkcs7Text.Text = pkcs7Base64;

            ClientSignStatusText.Text = "簽章成功。";
            #endregion 綁定憑證簽章
        }
        catch (HttpRequestException ex)
        {
            ClientSignStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ClientSignStatusText.Text = "要求逾時。";
        }
        catch (CryptographicException ex)
        {
            ClientSignStatusText.Text = $"簽章失敗（本機憑證存放區找不到該指紋對應的憑證或私鑰 - 代管憑證僅存在於伺服端時會發生此錯誤）：{ex.Message}";
        }
        catch (Exception ex)
        {
            ClientSignStatusText.Text = $"簽章失敗：{ex.Message}";
        }
        finally
        {
            ClientSignSubmitButton.IsEnabled = true;
        }
    }

    private void CopyClientSignBase64Button_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(ClientSignBase64Text.Text)) Clipboard.SetText(ClientSignBase64Text.Text);
    }

    private void CopyClientSignPkcs7Button_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(ClientSignPkcs7Text.Text)) Clipboard.SetText(ClientSignPkcs7Text.Text);
    }

    /// <summary>
    /// Looks up the paying bank's name/location via POST api/BankInfoDBs/QueryBankInfo
    /// (BankInfoDBsController.cs - same endpoint/model as the "BankInfoDB CRUD" panel above), keyed on the
    /// 付款行代號 already entered in ClientSignPayingBkCodBox. Same 9-digit-minus-2-digit-clearing-zone-prefix
    /// handling as the source panel - see NIBankECheckPane.xaml.cs's own copy of this method for the full
    /// rationale. Never throws - on any miss DisplayLine explains why and the tuple's other fields come
    /// back null, leaving IssueCheckWindow to open with those fields blank rather than blocking the flow.
    /// </summary>
    private async Task<(string? PayingPlace, string? PayingBkName, string? PayingBkTel, string DisplayLine)> LookupPayingBankInfoAsync()
    {
        var rawCode = ClientSignPayingBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(rawCode))
        {
            return (null, null, null, "尚未輸入付款行代號，略過付款行資訊查詢。");
        }

        var code = rawCode.Length == 9 ? rawCode.Substring(2) : rawCode;

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return (null, null, null, $"查詢付款行資訊失敗：{ClientSignStatusText.Text}");
        }

        try
        {
            var request = new BankInfoQuery { Code = code };
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request),
                ClientSignStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (null, null, null, $"查詢付款行資訊失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var results = JsonSerializer.Deserialize<List<BankInfoDB>>(rawBody, JsonOptions);
            var bank = results?.FirstOrDefault(b => b.Code == code) ?? results?.FirstOrDefault();

            if (bank is null)
            {
                return (null, null, null, $"查無付款行代號 {rawCode}（銀行代碼 {code}）對應的銀行資訊，請於彈出視窗中手動輸入付款地／付款行名稱／付款行電話。");
            }

            var line = $"付款行代號：{rawCode}　銀行代碼：{bank.Code}　銀行名稱：{bank.Name}　銀行所在地代碼：{bank.bankPlace ?? "（無）"}　銀行電話：{bank.bankTel ?? "（無）"}";
            return (bank.bankPlace, bank.Name, bank.bankTel, line);
        }
        catch (HttpRequestException ex)
        {
            return (null, null, null, $"查詢付款行資訊時連線失敗：{ex.Message}");
        }
        catch (TaskCanceledException)
        {
            return (null, null, null, "查詢付款行資訊逾時。");
        }
        catch (JsonException)
        {
            return (null, null, null, "查詢付款行資訊回應並非預期的 JSON 格式。");
        }
    }

    /// <summary>
    /// Looks up the presenting/payee bank's name and location (提示行所在地) via POST
    /// api/BankInfoDBs/QueryBankInfo (BankInfoDBsController.cs), keyed on the 提示行代號 already entered in
    /// ClientSignPayeeBkCodBox. Same 9-digit-minus-2-digit-clearing-zone-prefix handling as
    /// LookupPayingBankInfoAsync. Purely informational - never returns data to prefill IssueCheckWindow.
    /// Never throws - on any miss DisplayLine explains why.
    /// </summary>
    private async Task<string> LookupPayeeBankInfoAsync()
    {
        var rawCode = ClientSignPayeeBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(rawCode))
        {
            return "尚未輸入提示行代號，略過提示行資訊查詢。";
        }

        var code = rawCode.Length == 9 ? rawCode.Substring(2) : rawCode;

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return $"查詢提示行資訊失敗：{ClientSignStatusText.Text}";
        }

        try
        {
            var request = new BankInfoQuery { Code = code };
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request),
                ClientSignStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"查詢提示行資訊失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
            }

            var results = JsonSerializer.Deserialize<List<BankInfoDB>>(rawBody, JsonOptions);
            var bank = results?.FirstOrDefault(b => b.Code == code) ?? results?.FirstOrDefault();

            if (bank is null)
            {
                return $"查無提示行代號 {rawCode}（銀行代碼 {code}）對應的銀行資訊。";
            }

            return $"提示行代號：{rawCode}　銀行代碼：{bank.Code}　提示行名稱：{bank.Name}　提示行所在地代碼：{bank.bankPlace ?? "（無）"}";
        }
        catch (HttpRequestException ex)
        {
            return $"查詢提示行資訊時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            return "查詢提示行資訊逾時。";
        }
        catch (JsonException)
        {
            return "查詢提示行資訊回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>
    /// Looks up the payee's masked account name (執票人遮罩戶名) via POST api/OutGoing/SendEnquery (API 8.0,
    /// OutGoingController.cs), keyed on
    /// the 提示行代號/執票人帳號/執票人身分識別代碼/執票人身份資訊 already entered in ClientSignPayeeBkCodBox/
    /// ClientSignPayeeAcctInfoBox/ClientSignPayeeNoBox/ClientSignPayeeIdNoBox. Only called from
    /// IssueCheckButton_Click when ClientSignGetMaskedNameCheckBox is checked. Never throws - same
    /// defensive pattern as the other Lookup* methods.
    /// </summary>
    private async Task<(string? MaskName, string DisplayLine)> LookupPayeeMaskedNameAsync()
    {
        var rawPayeeBkCod = ClientSignPayeeBkCodBox.Text.Trim();
        var payeeAcctInfoRaw = ClientSignPayeeAcctInfoBox.Text.Trim();
        var payeeNo = ClientSignPayeeNoBox.Text.Trim();
        var payeeIdNo = ClientSignPayeeIdNoBox.Text.Trim();

        if (string.IsNullOrEmpty(rawPayeeBkCod) || string.IsNullOrEmpty(payeeAcctInfoRaw)
            || string.IsNullOrEmpty(payeeNo) || string.IsNullOrEmpty(payeeIdNo))
        {
            return (null, "提示行代號／執票人帳號／執票人身分識別代碼／執票人身份資訊尚未完整輸入，略過執票人遮罩戶名查詢。");
        }
        if (payeeAcctInfoRaw.Length > 16)
        {
            return (null, "執票人帳號長度不可超過 16 碼，略過執票人遮罩戶名查詢。");
        }

        // Same 9-digit-format-minus-2-digit-clearing-zone-prefix handling as LookupPayingBankInfoAsync/
        // LookupPayeeBankInfoAsync - ECheck.Models.API08.UserUnsignedData.payeeBkCod wants only the
        // 7-digit 銀行代碼+分行代碼, same as Api8PayeeBkCodBox (MaxLength=7) on the standalone API 8.0 panel.
        var payeeBkCod = rawPayeeBkCod.Length == 9 ? rawPayeeBkCod.Substring(2) : rawPayeeBkCod;

        // Same 右靠左補0至16碼 handling as ClientSignSubmitButton_Click's own payeeAcctInfo above.
        var payeeAcctInfo = payeeAcctInfoRaw.PadLeft(16, '0');

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return (null, $"查詢執票人遮罩戶名失敗：{ClientSignStatusText.Text}");
        }

        try
        {
            var request = new HoldersCheckUserUnsignedData
            {
                payeeBkCod = payeeBkCod,
                payeeAcctInfo = payeeAcctInfo,
                payeeNo = payeeNo,
                payeeIdNo = payeeIdNo,
            };
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SendEnquery", request),
                ClientSignStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (null, $"查詢執票人遮罩戶名失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var result = JsonSerializer.Deserialize<ECheck.Models.API08.HoldersCheckResponse>(rawBody, JsonOptions);
            if (result is null || result.rCode != "0000" || string.IsNullOrWhiteSpace(result.maskName))
            {
                var reason = result is null ? "回應無法解析" : $"{result.rCode} {result.rCodeDesc}";
                return (null, $"查無執票人遮罩戶名（{reason}），請於彈出視窗中手動輸入。");
            }

            return (result.maskName, $"執票人遮罩戶名：{result.maskName}　實際執票行代號：{result.actpayeeBk ?? "（無）"}");
        }
        catch (HttpRequestException ex)
        {
            return (null, $"查詢執票人遮罩戶名時連線失敗：{ex.Message}");
        }
        catch (TaskCanceledException)
        {
            return (null, "查詢執票人遮罩戶名逾時。");
        }
        catch (JsonException)
        {
            return (null, "查詢執票人遮罩戶名回應並非預期的 JSON 格式。");
        }
    }

    /// <summary>
    /// Looks up the drawer's registered name and place (發票人戶名／發票地) via POST
    /// api/CheckAccountInfoDBs/QueryCheckLocal (CheckAccountInfoDBsController.cs - same endpoint/model as
    /// the "CheckAccountInfo CRUD" panel above), keyed on the 發票人帳號 already entered in
    /// ClientSignDrwrAcctNoBox. Never throws - on any miss DisplayLine explains why and Drwr/DrwrPlace come
    /// back null, leaving IssueCheckWindow to open with those fields blank rather than blocking the flow.
    /// </summary>
    private async Task<(string? Drwr, string? DrwrPlace, string DisplayLine)> LookupDrawerInfoAsync()
    {
        var drwrAcctNo = ClientSignDrwrAcctNoBox.Text.Trim();
        if (string.IsNullOrEmpty(drwrAcctNo))
        {
            return (null, null, "尚未輸入發票人帳號，略過發票人戶名／發票地查詢。");
        }

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return (null, null, $"查詢發票人戶名／發票地失敗：{ClientSignStatusText.Text}");
        }

        try
        {
            var request = new CheckAccountInfoQuery { drwrAcctNo = drwrAcctNo };
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/CheckAccountInfoDBs/QueryCheckLocal", request),
                ClientSignStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (null, null, $"查詢發票人戶名／發票地失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var results = JsonSerializer.Deserialize<List<CheckAccountInfoDB>>(rawBody, JsonOptions);
            var account = results?.FirstOrDefault();

            if (account is null || string.IsNullOrWhiteSpace(account.drwr))
            {
                return (null, null, $"查無發票人帳號 {drwrAcctNo} 對應的發票人戶名／發票地，請於彈出視窗中手動輸入。");
            }

            var line = $"發票人帳號：{drwrAcctNo}　發票人戶名：{account.drwr}　發票地代碼：{(string.IsNullOrWhiteSpace(account.drwrPlace) ? "（無）" : account.drwrPlace)}";
            return (account.drwr, account.drwrPlace, line);
        }
        catch (HttpRequestException ex)
        {
            return (null, null, $"查詢發票人戶名／發票地時連線失敗：{ex.Message}");
        }
        catch (TaskCanceledException)
        {
            return (null, null, "查詢發票人戶名／發票地逾時。");
        }
        catch (JsonException)
        {
            return (null, null, "查詢發票人戶名／發票地回應並非預期的 JSON 格式。");
        }
    }

    /// <summary>
    /// "Issue Check": pops up IssueCheckWindow to collect ECheck.Models.API01.UserUnsignedData's scalar
    /// fields, then calls api/OutGoing/SendCheck with the pkcs7Base64 already produced by the signing step
    /// above (SendCheck only reads TransData.userSignedSignature/userUnsignedData - everything else is
    /// filled in server-side).
    /// </summary>
    private async void IssueCheckButton_Click(object sender, RoutedEventArgs e)
    {
        IssueCheckResponseText.Text = "尚未送出。";

        var pkcs7Base64 = ClientSignPkcs7Text.Text;
        if (string.IsNullOrWhiteSpace(pkcs7Base64) || pkcs7Base64 == "尚未簽章。")
        {
            ClientSignStatusText.Text = "請先完成上方「取得 Base64 並選擇憑證簽章」步驟，取得 pkcs7Base64 後再簽發支票。";
            return;
        }

        ClientSignBankInfoText.Text = "查詢中...";
        var (payingPlace, payingBkName, payingBkTel, payingBankLine) = await LookupPayingBankInfoAsync();
        var payeeBankLine = await LookupPayeeBankInfoAsync();
        var (drwr, drwrPlace, drwrLine) = await LookupDrawerInfoAsync();
        string? maskName = null;
        var maskNameLine = "尚未勾選查詢執票人遮罩戶名。";
        if (ClientSignGetMaskedNameCheckBox.IsChecked == true)
        {
            (maskName, maskNameLine) = await LookupPayeeMaskedNameAsync();
        }
        ClientSignBankInfoText.Text = payingBankLine + "\n" + payeeBankLine + "\n" + drwrLine + "\n" + maskNameLine;

        var dialog = new IssueCheckWindow(payingPlace, payingBkName, payingBkTel, drwr, drwrPlace, maskName) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return; // user cancelled
        }

        var transData = new NIECheckCommon.Models.ECheckModelsG.TransData<ECheck.Models.API01.UserUnsignedData>
        {
            userSignedSignature = pkcs7Base64,
            userUnsignedData = dialog.Result,
        };

        if (!await EnsureNIBankECheckClientAsync(ClientSignStatusText))
        {
            return;
        }

        IssueCheckButton.IsEnabled = false;
        ClientSignStatusText.Text = "送出中（SendCheck）...";
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SendCheck", transData),
                ClientSignStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
            {
                ClientSignStatusText.Text = response.IsSuccessStatusCode
                    ? "支票簽發成功。"
                    : $"SendCheck 失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
            }
            IssueCheckResponseText.Text = PrettyPrintJson(rawBody);
        }
        catch (HttpRequestException ex)
        {
            ClientSignStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ClientSignStatusText.Text = "要求逾時。";
        }
        finally
        {
            IssueCheckButton.IsEnabled = true;
        }
    }

    private void CopyIssueCheckResponseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(IssueCheckResponseText.Text)) Clipboard.SetText(IssueCheckResponseText.Text);
    }

    // ---------------------------------------------------------------------------------------------------
    // Ingoing query / OutGoing query - ported from NIBankECheckPane's own "Ingoing query"/"OutGoing query"
    // panels; routed through NIBankECheckClient/EnsureNIBankECheckClientAsync/
    // CallNIBankECheckWithAutoRefreshAsync like the other ported NIBankECheck panels above.
    // ViewAttachFilePdfButton_Click/ViewFullValueButton_Click/ViewAttachFileExcelButton_Click/
    // ViewAttachFileWordButton_Click are shared row-detail handlers (generic over sender's DataContext),
    // reused as-is by the Payee Action/Drawer Action panels ported later - not redefined there. ----

    private void InGoingQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingBindingCombo.SelectedItem = null;
        InQueryBegDPicker.SelectedDate = null;
        InQueryEndDPicker.SelectedDate = null;
        InQueryCheckNoBox.Text = "";
        InQueryPayingBkCodBox.Text = "";
        InQueryDrwrAcctNoBox.Text = "";
        InQueryCheckTypeBox.Text = "61";
        InQueryPayeeBkCodBox.Text = "";
        InQueryPayeeAcctInfoBox.Text = "";
        InQueryPrsnClrgDBox.Text = "";
        InQueryCheckStatusBox.SelectedItem = null;
        InQueryCheckStatusBox.Text = "";
        InQueryPaidStatusBox.Text = "";
    }

    private void CopyInGoingQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InGoingQueryStatusText.Text)) Clipboard.SetText(InGoingQueryStatusText.Text);
    }

    private async void InGoingQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchInGoingAsync();

    /// <summary>One row of InGoingBindingCombo's ItemsSource - wraps a CheckAccountBinding (from the
    /// currently logged-in NIAdminV1 user's own "api/Account/GetCheckAccountBindings") with the display
    /// Label text and a Key the combo can select by. Matches ApiTestClientBlazor's InGoingQuery.razor
    /// BindingOption nested class field-for-field (same selector, ported here for the WPF client).</summary>
    private class InGoingBindingOption
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public CheckAccountBinding Binding { get; set; } = null!;
    }

    /// <summary>Populates InGoingBindingCombo from GET api/Account/GetCheckAccountBindings - called via
    /// Client (this pane's own NIAdminV1 AuthenticatedApiClient, already carrying the logged-in user's
    /// Bearer token), NOT NIBankECheckClient: these bindings belong to the NIAdminV1 user, not to
    /// NIBankECheck. Ported from InGoingQuery.razor's OnInitializedAsync/BindingOptions - see that file's
    /// comment for why both the 9-digit payingBkCod and 7-digit payeeBkCod forms are included (the server
    /// accepts either length).</summary>
    private async Task LoadInGoingBindingOptionsAsync()
    {
        try
        {
            using var response = await Client.GetAsync("api/Account/GetCheckAccountBindings");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingQueryStatusText.Text = $"讀取已綁定支票帳戶失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var bindings = JsonSerializer.Deserialize<List<CheckAccountBinding>>(rawBody, JsonOptions) ?? new();
            InGoingBindingCombo.ItemsSource = bindings.Select(b => new InGoingBindingOption
            {
                Key = $"{b.payeeBkCod}|{b.payingBkCod}|{b.drwrAcctNo}",
                Label = (b.isDefault ? "★ " : "") + (b.payeeBkCod ?? b.payingBkCod) + " / " + b.drwrAcctNo +
                        (string.IsNullOrEmpty(b.drwr) ? "" : $"（{b.drwr}）") +
                        (string.IsNullOrEmpty(b.payingBkCod) ? "（僅供提示用途）" : ""),
                Binding = b,
            }).ToList();
        }
        catch (HttpRequestException ex)
        {
            InGoingQueryStatusText.Text = $"讀取已綁定支票帳戶時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingQueryStatusText.Text = "讀取已綁定支票帳戶逾時。";
        }
        catch (JsonException)
        {
            InGoingQueryStatusText.Text = "讀取已綁定支票帳戶回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>Fills the now-readonly InQueryPayeeBkCodBox/InQueryPayeeAcctInfoBox from the selected
    /// binding - same payeeBkCod??payingBkCod / drwrAcctNo.PadLeft(16,'0') mapping as InGoingQuery.razor's
    /// OnBindingPicked.</summary>
    private void InGoingBindingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InGoingBindingCombo.SelectedItem is not InGoingBindingOption option) return;
        InQueryPayeeBkCodBox.Text = option.Binding.payeeBkCod ?? option.Binding.payingBkCod ?? "";
        InQueryPayeeAcctInfoBox.Text = option.Binding.drwrAcctNo.PadLeft(16, '0');
    }

    /// <summary>Calls POST /api/InCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to InGoingQueryResultsGrid. Like CheckAccountInfoDBsController.QueryCheckLocal,
    /// InCheckDBExsController.QueryCheckLocal swallows exceptions and returns Ok(emptyList) either way, so
    /// "0 筆" here can mean either "no matches" or a server-side error.</summary>
    private async Task SearchInGoingAsync()
    {
        InGoingQueryStatusText.Text = "查詢中...";
        InGoingQueryResultsGrid.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(InQueryPayeeBkCodBox.Text) || string.IsNullOrWhiteSpace(InQueryPayeeAcctInfoBox.Text))
        {
            InGoingQueryStatusText.Text = "請先從上方「從已綁定支票帳戶選擇」選擇一筆支票帳戶，以填入「提示行代號」與「執票人帳號」－此二欄位為必填。";
            return;
        }

        var request = new CheckDBExQuery
        {
            inquBegD = InQueryBegDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            inquEndD = InQueryEndDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            checkNo = InQueryCheckNoBox.Text.Trim(),
            payingBkCod = InQueryPayingBkCodBox.Text.Trim(),
            drwrAcctNo = InQueryDrwrAcctNoBox.Text.Trim(),
            checkType = InQueryCheckTypeBox.Text.Trim(),
            payeeBkCod = InQueryPayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = InQueryPayeeAcctInfoBox.Text.Trim(),
            prsnClrgD = InQueryPrsnClrgDBox.Text.Trim(),
            checkStatus = InQueryCheckStatusBox.Text?.Trim() ?? "",
            paidstatus = InQueryPaidStatusBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(InGoingQueryStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InCheckDBExs/QueryCheckLocal", request),
                InGoingQueryStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InGoingQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                InGoingQueryStatusText.Text = "回應內容為空。";
                return;
            }

            InGoingQueryResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            InGoingQueryStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            InGoingQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InGoingQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void OutGoingQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingBindingCombo.SelectedItem = null;
        OutQueryBegDPicker.SelectedDate = null;
        OutQueryEndDPicker.SelectedDate = null;
        OutQueryCheckNoBox.Text = "";
        OutQueryPayingBkCodBox.Text = "";
        OutQueryDrwrAcctNoBox.Text = "";
        OutQueryCheckTypeBox.Text = "61";
        OutQueryPayeeBkCodBox.Text = "";
        OutQueryPayeeAcctInfoBox.Text = "";
        OutQueryPrsnClrgDBox.Text = "";
        OutQueryCheckStatusBox.SelectedItem = null;
        OutQueryCheckStatusBox.Text = "";
        OutQueryPaidStatusBox.Text = "";
    }

    private void CopyOutGoingQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutGoingQueryStatusText.Text)) Clipboard.SetText(OutGoingQueryStatusText.Text);
    }

    private async void OutGoingQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchOutGoingAsync();

    /// <summary>One row of OutGoingBindingCombo's ItemsSource - wraps a CheckAccountBinding (from the
    /// currently logged-in NIAdminV1 user's own "api/Account/GetCheckAccountBindings") with the display
    /// Label text and a Key the combo can select by. Matches ApiTestClientBlazor's OutGoingQuery.razor
    /// BindingOption nested class field-for-field (same selector, ported here for the WPF client).</summary>
    private class OutGoingBindingOption
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public CheckAccountBinding Binding { get; set; } = null!;
    }

    /// <summary>Populates OutGoingBindingCombo from GET api/Account/GetCheckAccountBindings - called via
    /// Client (this pane's own NIAdminV1 AuthenticatedApiClient, already carrying the logged-in user's
    /// Bearer token), NOT NIBankECheckClient. Ported from OutGoingQuery.razor's OnInitializedAsync -
    /// unlike InGoingBindingCombo/PayeeActionBindingCombo above (which show every binding, annotating the
    /// ones unusable for their purpose), this panel's 付款行代號／發票人帳號 are the paying/drawer side, so
    /// only bindings whose payingBkCod is non-empty are included at all - a binding with payingBkCod ==
    /// null/empty exists only for 提示(執票人) use and has no paying-side data to offer here, exactly as
    /// OutGoingQuery.razor's own filter (bindings.Where(b => !string.IsNullOrEmpty(b.payingBkCod))) and
    /// doc comment explain.</summary>
    private async Task LoadOutGoingBindingOptionsAsync()
    {
        try
        {
            using var response = await Client.GetAsync("api/Account/GetCheckAccountBindings");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingQueryStatusText.Text = $"讀取已綁定支票帳戶失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var bindings = JsonSerializer.Deserialize<List<CheckAccountBinding>>(rawBody, JsonOptions) ?? new();
            OutGoingBindingCombo.ItemsSource = bindings.Where(b => !string.IsNullOrEmpty(b.payingBkCod)).Select(b => new OutGoingBindingOption
            {
                Key = $"{b.payingBkCod}|{b.drwrAcctNo}",
                Label = (b.isDefault ? "★ " : "") + b.payingBkCod + " / " + b.drwrAcctNo +
                        (string.IsNullOrEmpty(b.drwr) ? "" : $"（{b.drwr}）"),
                Binding = b,
            }).ToList();
        }
        catch (HttpRequestException ex)
        {
            OutGoingQueryStatusText.Text = $"讀取已綁定支票帳戶時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingQueryStatusText.Text = "讀取已綁定支票帳戶逾時。";
        }
        catch (JsonException)
        {
            OutGoingQueryStatusText.Text = "讀取已綁定支票帳戶回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>Fills the now-readonly OutQueryPayingBkCodBox/OutQueryDrwrAcctNoBox from the selected
    /// binding - payingBkCod as-is (filtering above already guarantees it's non-empty) and drwrAcctNo
    /// as-is (no zero-padding here - unlike InGoingBindingCombo_SelectionChanged's payeeAcctInfo, this
    /// panel's own SearchOutGoingAsync already sends drwrAcctNo untouched/unpadded, matching
    /// OutGoingQuery.razor's own OnBindingPicked).</summary>
    private void OutGoingBindingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OutGoingBindingCombo.SelectedItem is not OutGoingBindingOption option) return;
        OutQueryPayingBkCodBox.Text = option.Binding.payingBkCod ?? "";
        OutQueryDrwrAcctNoBox.Text = option.Binding.drwrAcctNo;
    }

    /// <summary>Calls POST /api/OutCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to OutGoingQueryResultsGrid. Same caveat as SearchInGoingAsync regarding "0 筆".</summary>
    private async Task SearchOutGoingAsync()
    {
        OutGoingQueryStatusText.Text = "查詢中...";
        OutGoingQueryResultsGrid.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(OutQueryPayingBkCodBox.Text) || string.IsNullOrWhiteSpace(OutQueryDrwrAcctNoBox.Text))
        {
            OutGoingQueryStatusText.Text = "請先從上方「從已綁定支票帳戶選擇」選擇一筆支票帳戶，以填入「付款行代號」與「發票人帳號」－此二欄位為必填。";
            return;
        }

        var request = new CheckDBExQuery
        {
            inquBegD = OutQueryBegDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            inquEndD = OutQueryEndDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            checkNo = OutQueryCheckNoBox.Text.Trim(),
            payingBkCod = OutQueryPayingBkCodBox.Text.Trim(),
            drwrAcctNo = OutQueryDrwrAcctNoBox.Text.Trim(),
            checkType = OutQueryCheckTypeBox.Text.Trim(),
            payeeBkCod = OutQueryPayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = OutQueryPayeeAcctInfoBox.Text.Trim(),
            prsnClrgD = OutQueryPrsnClrgDBox.Text.Trim(),
            checkStatus = OutQueryCheckStatusBox.Text?.Trim() ?? "",
            paidstatus = OutQueryPaidStatusBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(OutGoingQueryStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutCheckDBExs/QueryCheckLocal", request),
                OutGoingQueryStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutGoingQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                OutGoingQueryStatusText.Text = "回應內容為空。";
                return;
            }

            OutGoingQueryResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            OutGoingQueryStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            OutGoingQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutGoingQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    /// <summary>Opens an "...attachFile" detail row's decoded PDF bytes (CheckDBExDetailField.PdfBytes) in
    /// the modeless PdfViewerWindow (WebView2) also used by 通用表單編號's ViewPdfButton_Click. sender is the
    /// Button inside the RowDetailsTemplate; its DataContext is the CheckDBExDetailField for that row, not
    /// the whole CheckDBExRow. Shared by Ingoing/OutGoing query and the Payee Action/Drawer Action panels
    /// ported later.</summary>
    private void ViewAttachFilePdfButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field } || field.PdfBytes is null)
            return;

        var viewer = new PdfViewerWindow(field.PdfBytes, field.PdfFileName)
        {
            Owner = Window.GetWindow(this),
        };
        viewer.Show();
    }

    /// <summary>Opens a detail row's full, untruncated Value (CheckDBExDetailField.DisplayValue truncates
    /// past 40 chars for the grid row itself) in FullValueWindow. Shared by Ingoing/OutGoing query and the
    /// Payee Action/Drawer Action panels ported later.</summary>
    private void ViewFullValueButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field }) return;

        var viewer = new FullValueWindow(field.Name, field.Value) { Owner = Window.GetWindow(this) };
        viewer.Show();
    }

    /// <summary>Opens an "...attachFile" detail row's decoded Excel/legacy-Office bytes
    /// (CheckDBExDetailField.ExcelBytes) by saving to a temp file and launching the OS's own default
    /// handler for that extension (UseShellExecute). Shared by Ingoing/OutGoing query and the Payee
    /// Action/Drawer Action panels ported later.</summary>
    private void ViewAttachFileExcelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field } || field.ExcelBytes is null)
            return;

        try
        {
            var fileName = string.IsNullOrEmpty(field.ExcelFileName) ? "attachment.xlsx" : field.ExcelFileName;
            var tempPath = Path.Combine(Path.GetTempPath(), $"NIAdminV1Client_{Guid.NewGuid():N}_{fileName}");
            File.WriteAllBytes(tempPath, field.ExcelBytes);
            Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"無法開啟附件：{ex.Message}", "開啟失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Opens an "...attachFile" detail row's decoded Word bytes (CheckDBExDetailField.WordBytes)
    /// the same way ViewAttachFileExcelButton_Click opens Excel bytes. Shared by Ingoing/OutGoing query and
    /// the Payee Action/Drawer Action panels ported later.</summary>
    private void ViewAttachFileWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field } || field.WordBytes is null)
            return;

        try
        {
            var fileName = string.IsNullOrEmpty(field.WordFileName) ? "attachment.docx" : field.WordFileName;
            var tempPath = Path.Combine(Path.GetTempPath(), $"NIAdminV1Client_{Guid.NewGuid():N}_{fileName}");
            File.WriteAllBytes(tempPath, field.WordBytes);
            Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"無法開啟附件：{ex.Message}", "開啟失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // Payee Action / Drawer Action - ported from NIBankECheckPane's own "Payee Action"/"Drawer Action"
    // panels; routed through NIBankECheckClient/EnsureNIBankECheckClientAsync/
    // CallNIBankECheckWithAutoRefreshAsync like the other ported NIBankECheck panels above. The eight
    // (Payee Action) / four (Drawer Action) pop-up action windows all take an AuthenticatedApiClient
    // directly (not wrapped), so NIBankECheckClient! is passed to them after an Ensure gate, same as how
    // this pane passes NIBankECheckClient! into CallNIBankECheckWithAutoRefreshAsync's lambdas elsewhere.
    // ViewAttachFilePdfButton_Click/ViewFullValueButton_Click/ViewAttachFileExcelButton_Click/
    // ViewAttachFileWordButton_Click and CopyCell_Click are reused as-is from the Ingoing/OutGoing query
    // port above - not redefined here. ----

    private void PayeeActionClearButton_Click(object sender, RoutedEventArgs e)
    {
        PayeeActionBindingCombo.SelectedItem = null;
        PayeeActionQueryBegDPicker.SelectedDate = null;
        PayeeActionQueryEndDPicker.SelectedDate = null;
        PayeeActionCheckNoBox.Text = "";
        PayeeActionPayingBkCodBox.Text = "";
        PayeeActionDrwrAcctNoBox.Text = "";
        PayeeActionCheckTypeBox.Text = "61";
        PayeeActionPayeeBkCodBox.Text = "";
        PayeeActionPayeeAcctInfoBox.Text = "";
        PayeeActionPrsnClrgDBox.Text = "";
        PayeeActionCheckStatusBox.SelectedItem = null;
        PayeeActionCheckStatusBox.Text = "";
        PayeeActionPaidStatusBox.Text = "";
    }

    private async void PayeeActionSearchButton_Click(object sender, RoutedEventArgs e) => await SearchPayeeActionAsync();

    /// <summary>One row of PayeeActionBindingCombo's ItemsSource - see InGoingBindingOption's doc comment;
    /// identical shape, just for this panel's own combo.</summary>
    private class PayeeActionBindingOption
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public CheckAccountBinding Binding { get; set; } = null!;
    }

    /// <summary>Populates PayeeActionBindingCombo from GET api/Account/GetCheckAccountBindings - see
    /// LoadInGoingBindingOptionsAsync's doc comment; identical logic, just targeting this panel's own
    /// combo/status text.</summary>
    private async Task LoadPayeeActionBindingOptionsAsync()
    {
        try
        {
            using var response = await Client.GetAsync("api/Account/GetCheckAccountBindings");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                PayeeActionStatusText.Text = $"讀取已綁定支票帳戶失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var bindings = JsonSerializer.Deserialize<List<CheckAccountBinding>>(rawBody, JsonOptions) ?? new();
            PayeeActionBindingCombo.ItemsSource = bindings.Select(b => new PayeeActionBindingOption
            {
                Key = $"{b.payeeBkCod}|{b.payingBkCod}|{b.drwrAcctNo}",
                Label = (b.isDefault ? "★ " : "") + (b.payeeBkCod ?? b.payingBkCod) + " / " + b.drwrAcctNo +
                        (string.IsNullOrEmpty(b.drwr) ? "" : $"（{b.drwr}）") +
                        (string.IsNullOrEmpty(b.payingBkCod) ? "（僅供提示用途）" : ""),
                Binding = b,
            }).ToList();
        }
        catch (HttpRequestException ex)
        {
            PayeeActionStatusText.Text = $"讀取已綁定支票帳戶時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PayeeActionStatusText.Text = "讀取已綁定支票帳戶逾時。";
        }
        catch (JsonException)
        {
            PayeeActionStatusText.Text = "讀取已綁定支票帳戶回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>Fills the now-readonly PayeeActionPayeeBkCodBox/PayeeActionPayeeAcctInfoBox from the
    /// selected binding - see InGoingBindingCombo_SelectionChanged's doc comment.</summary>
    private void PayeeActionBindingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PayeeActionBindingCombo.SelectedItem is not PayeeActionBindingOption option) return;
        PayeeActionPayeeBkCodBox.Text = option.Binding.payeeBkCod ?? option.Binding.payingBkCod ?? "";
        PayeeActionPayeeAcctInfoBox.Text = option.Binding.drwrAcctNo.PadLeft(16, '0');
    }

    /// <summary>Calls POST /api/InCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to PayeeActionResultsGrid - identical query/binding to SearchInGoingAsync above, just
    /// targeting this panel's own filter boxes/grid/status text.</summary>
    private async Task SearchPayeeActionAsync()
    {
        PayeeActionStatusText.Text = "查詢中...";
        PayeeActionResultsGrid.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(PayeeActionPayeeBkCodBox.Text) || string.IsNullOrWhiteSpace(PayeeActionPayeeAcctInfoBox.Text))
        {
            PayeeActionStatusText.Text = "請先從上方「從已綁定支票帳戶選擇」選擇一筆支票帳戶，以填入「提示行代號」與「執票人帳號」－此二欄位為必填。";
            return;
        }

        var request = new CheckDBExQuery
        {
            inquBegD = PayeeActionQueryBegDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            inquEndD = PayeeActionQueryEndDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            checkNo = PayeeActionCheckNoBox.Text.Trim(),
            payingBkCod = PayeeActionPayingBkCodBox.Text.Trim(),
            drwrAcctNo = PayeeActionDrwrAcctNoBox.Text.Trim(),
            checkType = PayeeActionCheckTypeBox.Text.Trim(),
            payeeBkCod = PayeeActionPayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = PayeeActionPayeeAcctInfoBox.Text.Trim(),
            prsnClrgD = PayeeActionPrsnClrgDBox.Text.Trim(),
            checkStatus = PayeeActionCheckStatusBox.Text?.Trim() ?? "",
            paidstatus = PayeeActionPaidStatusBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(PayeeActionStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InCheckDBExs/QueryCheckLocal", request),
                PayeeActionStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    PayeeActionStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                PayeeActionStatusText.Text = "回應內容為空。";
                return;
            }

            PayeeActionResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            PayeeActionStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            PayeeActionStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PayeeActionStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            PayeeActionStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    /// <summary>Shared Checked handler for all eight action RadioButtons - just copies the checked button's
    /// own Content (its Chinese label) onto PayeeActionResultsGrid.Tag, which the grid's "動作" column
    /// CellTemplate binds back via RelativeSource for every row's button label.</summary>
    private void PayeeActionRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Content: string label } && PayeeActionResultsGrid is not null)
            PayeeActionResultsGrid.Tag = label;
    }

    /// <summary>Opens the pop-up window for whichever action is currently selected (PayeeActionResultsGrid.Tag),
    /// for the row the clicked button belongs to. sender is the Button inside the "動作" column's
    /// CellTemplate; its DataContext is the CheckDBExRow for that particular row. Wired to
    /// PreviewMouseLeftButtonDown rather than Click - RadGridView's own row/cell selection handling
    /// swallows the routed Click event on a row's first click, so the tunneling
    /// PreviewMouseLeftButtonDown reaches this button before RadGridView gets a chance to intercept it.</summary>
    private async void PayeeActionRowButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExRow row }) return;

        var action = PayeeActionResultsGrid.Tag as string ?? "";

        // "刪除" doesn't open a pop-up like the other actions below - it deletes the row directly
        // (after confirmation), so it's handled here instead of in the switch.
        if (action == "刪除")
        {
            await DeletePayeeActionRowAsync(row);
            return;
        }

        if (!await EnsureNIBankECheckClientAsync(PayeeActionStatusText))
        {
            return;
        }

        Window? popup = action switch
        {
            "背書轉讓" => new EndorsementWindow(row, NIBankECheckClient!, Client),
            "改存" => new RedepositWindow(row, NIBankECheckClient!),
            "退回" => new ReturnCheckWindow(row, NIBankECheckClient!),
            "作廢" => new VoidCheckWindow(row, NIBankECheckClient!),
            "融資註記" => new FinancingMarkWindow(row, NIBankECheckClient!),
            "取消融資註記" => new FinancingMarkCancelWindow(row, NIBankECheckClient!),
            "變更提示日" => new ChangePresentationDateWindow(row, NIBankECheckClient!),
            "當日提示" => new SameDayPresentWindow(row, NIBankECheckClient!),
            _ => null,
        };
        if (popup is null) return;

        popup.Owner = Window.GetWindow(this);
        popup.Show();
    }

    /// <summary>Handles the "刪除" Payee Action: confirms, then calls DELETE
    /// api/InCheckDBExs/DeleteCheckDBEx/{id} for the row (the payee/holder side CheckDBEx table this
    /// panel's own PayeeActionResultsGrid is querying), and re-runs the current search on success.</summary>
    private async Task DeletePayeeActionRowAsync(CheckDBExRow row)
    {
        var confirm = MessageBox.Show($"確定要刪除支票「{row.checkNo}」（Id={row.Id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        if (!await EnsureNIBankECheckClientAsync(PayeeActionStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.DeleteAsync($"api/InCheckDBExs/DeleteCheckDBEx/{row.Id}"),
                PayeeActionStatusText);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    var rawBody = await response.Content.ReadAsStringAsync();
                    PayeeActionStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            PayeeActionStatusText.Text = $"已刪除支票「{row.checkNo}」。";
            await SearchPayeeActionAsync();
        }
        catch (HttpRequestException ex)
        {
            PayeeActionStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PayeeActionStatusText.Text = "要求逾時。";
        }
    }

    private void DrawerActionClearButton_Click(object sender, RoutedEventArgs e)
    {
        DrawerActionBindingCombo.SelectedItem = null;
        DrawerActionQueryBegDPicker.SelectedDate = null;
        DrawerActionQueryEndDPicker.SelectedDate = null;
        DrawerActionCheckNoBox.Text = "";
        DrawerActionPayingBkCodBox.Text = "";
        DrawerActionDrwrAcctNoBox.Text = "";
        DrawerActionCheckTypeBox.Text = "61";
        DrawerActionPayeeBkCodBox.Text = "";
        DrawerActionPayeeAcctInfoBox.Text = "";
        DrawerActionPrsnClrgDBox.Text = "";
        DrawerActionCheckStatusBox.SelectedItem = null;
        DrawerActionCheckStatusBox.Text = "";
        DrawerActionPaidStatusBox.Text = "";
    }

    private async void DrawerActionSearchButton_Click(object sender, RoutedEventArgs e) => await SearchDrawerActionAsync();

    /// <summary>One row of DrawerActionBindingCombo's ItemsSource - wraps a CheckAccountBinding (from
    /// the currently logged-in NIAdminV1 user's own "api/Account/GetCheckAccountBindings") with the
    /// display Label text and a Key the combo can select by. Matches ApiTestClientBlazor's
    /// DrawerAction.razor BindingOption nested class field-for-field (same selector, ported here for the
    /// WPF client).</summary>
    private class DrawerActionBindingOption
    {
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public CheckAccountBinding Binding { get; set; } = null!;
    }

    /// <summary>Populates DrawerActionBindingCombo from GET api/Account/GetCheckAccountBindings - called
    /// via Client (this pane's own NIAdminV1 AuthenticatedApiClient), NOT NIBankECheckClient. Ported from
    /// DrawerAction.razor's OnInitializedAsync - same payingBkCod-non-empty filter as
    /// LoadOutGoingBindingOptionsAsync above, for the same reason (this panel's 付款行代號／發票人帳號 are
    /// the paying/drawer side, so a payee-only binding has nothing to offer here).</summary>
    private async Task LoadDrawerActionBindingOptionsAsync()
    {
        try
        {
            using var response = await Client.GetAsync("api/Account/GetCheckAccountBindings");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                DrawerActionStatusText.Text = $"讀取已綁定支票帳戶失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var bindings = JsonSerializer.Deserialize<List<CheckAccountBinding>>(rawBody, JsonOptions) ?? new();
            DrawerActionBindingCombo.ItemsSource = bindings.Where(b => !string.IsNullOrEmpty(b.payingBkCod)).Select(b => new DrawerActionBindingOption
            {
                Key = $"{b.payingBkCod}|{b.drwrAcctNo}",
                Label = (b.isDefault ? "★ " : "") + b.payingBkCod + " / " + b.drwrAcctNo +
                        (string.IsNullOrEmpty(b.drwr) ? "" : $"（{b.drwr}）"),
                Binding = b,
            }).ToList();
        }
        catch (HttpRequestException ex)
        {
            DrawerActionStatusText.Text = $"讀取已綁定支票帳戶時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            DrawerActionStatusText.Text = "讀取已綁定支票帳戶逾時。";
        }
        catch (JsonException)
        {
            DrawerActionStatusText.Text = "讀取已綁定支票帳戶回應並非預期的 JSON 格式。";
        }
    }

    /// <summary>Fills the now-readonly DrawerActionPayingBkCodBox/DrawerActionDrwrAcctNoBox from the
    /// selected binding - same mapping as OutGoingBindingCombo_SelectionChanged above (payingBkCod as-is,
    /// drwrAcctNo as-is/unpadded).</summary>
    private void DrawerActionBindingCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DrawerActionBindingCombo.SelectedItem is not DrawerActionBindingOption option) return;
        DrawerActionPayingBkCodBox.Text = option.Binding.payingBkCod ?? "";
        DrawerActionDrwrAcctNoBox.Text = option.Binding.drwrAcctNo;
    }

    /// <summary>Calls POST /api/OutCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to DrawerActionResultsGrid - identical query/binding to SearchOutGoingAsync above,
    /// just targeting this panel's own filter boxes/grid/status text.</summary>
    private async Task SearchDrawerActionAsync()
    {
        DrawerActionStatusText.Text = "查詢中...";
        DrawerActionResultsGrid.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(DrawerActionPayingBkCodBox.Text) || string.IsNullOrWhiteSpace(DrawerActionDrwrAcctNoBox.Text))
        {
            DrawerActionStatusText.Text = "請先從上方「從已綁定支票帳戶選擇」選擇一筆支票帳戶，以填入「付款行代號」與「發票人帳號」－此二欄位為必填。";
            return;
        }

        var request = new CheckDBExQuery
        {
            inquBegD = DrawerActionQueryBegDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            inquEndD = DrawerActionQueryEndDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            checkNo = DrawerActionCheckNoBox.Text.Trim(),
            payingBkCod = DrawerActionPayingBkCodBox.Text.Trim(),
            drwrAcctNo = DrawerActionDrwrAcctNoBox.Text.Trim(),
            checkType = DrawerActionCheckTypeBox.Text.Trim(),
            payeeBkCod = DrawerActionPayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = DrawerActionPayeeAcctInfoBox.Text.Trim(),
            prsnClrgD = DrawerActionPrsnClrgDBox.Text.Trim(),
            checkStatus = DrawerActionCheckStatusBox.Text?.Trim() ?? "",
            paidstatus = DrawerActionPaidStatusBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(DrawerActionStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutCheckDBExs/QueryCheckLocal", request),
                DrawerActionStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    DrawerActionStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                DrawerActionStatusText.Text = "回應內容為空。";
                return;
            }

            DrawerActionResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            DrawerActionStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            DrawerActionStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            DrawerActionStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            DrawerActionStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    /// <summary>Shared Checked handler for all four action RadioButtons - same pattern as
    /// PayeeActionRadio_Checked above, just targeting DrawerActionResultsGrid.</summary>
    private void DrawerActionRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Content: string label } && DrawerActionResultsGrid is not null)
            DrawerActionResultsGrid.Tag = label;
    }

    /// <summary>Opens the pop-up window for whichever action is currently selected
    /// (DrawerActionResultsGrid.Tag), for the row the clicked button belongs to. Same
    /// PreviewMouseLeftButtonDown reasoning as PayeeActionRowButton_Click above.</summary>
    private async void DrawerActionRowButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExRow row }) return;

        var action = DrawerActionResultsGrid.Tag as string ?? "";

        // Same reasoning as PayeeActionRowButton_Click's own "刪除" branch - deletes the row
        // directly (after confirmation) rather than opening a pop-up.
        if (action == "刪除")
        {
            await DeleteDrawerActionRowAsync(row);
            return;
        }

        if (!await EnsureNIBankECheckClientAsync(DrawerActionStatusText))
        {
            return;
        }

        Window? popup = action switch
        {
            "撤銷付款委託" => new RevokePaymentOrderWindow(row, NIBankECheckClient!),
            "取消撤銷付款委託" => new CancelRevokePaymentOrderWindow(row, NIBankECheckClient!),
            "假處份退票" => new ProvisionalSeizureReturnWindow(row, NIBankECheckClient!),
            "撤銷假處份" => new CancelProvisionalSeizureWindow(row, NIBankECheckClient!),
            _ => null,
        };
        if (popup is null) return;

        popup.Owner = Window.GetWindow(this);
        popup.Show();
    }

    /// <summary>Handles the "刪除" Drawer Action: confirms, then calls DELETE
    /// api/OutCheckDBExs/DeleteCheckDBEx/{id} for the row (the drawer/paying side CheckDBEx table this
    /// panel's own DrawerActionResultsGrid is querying), and re-runs the current search on success - same
    /// pattern as DeletePayeeActionRowAsync above, just against the Out* controller/grid/status text.</summary>
    private async Task DeleteDrawerActionRowAsync(CheckDBExRow row)
    {
        var confirm = MessageBox.Show($"確定要刪除支票「{row.checkNo}」（Id={row.Id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        if (!await EnsureNIBankECheckClientAsync(DrawerActionStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.DeleteAsync($"api/OutCheckDBExs/DeleteCheckDBEx/{row.Id}"),
                DrawerActionStatusText);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    var rawBody = await response.Content.ReadAsStringAsync();
                    DrawerActionStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            DrawerActionStatusText.Text = $"已刪除支票「{row.checkNo}」。";
            await SearchDrawerActionAsync();
        }
        catch (HttpRequestException ex)
        {
            DrawerActionStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            DrawerActionStatusText.Text = "要求逾時。";
        }
    }
}
