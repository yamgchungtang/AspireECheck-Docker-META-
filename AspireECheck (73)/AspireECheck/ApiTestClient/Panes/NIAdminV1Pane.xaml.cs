using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using ApiTestClient.Models;
using ApiTestClient.Services;
using ApiTestClient.Windows;
using Microsoft.Win32;
using NIECheckCommon.Models.ECheckModelsG.MapEx;

namespace ApiTestClient.Panes;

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

    /// <summary>UserName of the row currently loaded into the edit form, or null when the form is in
    /// "New user" (Add) mode. Set by ResultsGrid_SelectionChanged / cleared by NewUserButton_Click.</summary>
    private string? _editingUserName;

    /// <summary>Set true while a grid-selection-driven form load is in progress, so
    /// ResultsGrid_SelectionChanged doesn't re-enter itself via SelectedItem changes it causes indirectly.</summary>
    private bool _suppressSelectionHandling;

    /// <summary>Cell under the mouse pointer at the moment of the last right-click, captured so the
    /// "複製儲存格內容" context menu item (which fires with no direct reference to which cell was
    /// clicked) knows what to copy.</summary>
    private Telerik.Windows.Controls.GridView.GridViewCell? _rightClickedCell;

    // ---- BankInfoDB CRUD - ported from NIBankECheckPane's own "BankInfoDB CRUD" panel; routed through
    // NIBankECheckClient/EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync instead of a
    // directly-injected Client, since NIBankECheck is a secondary/cross-service target for this pane. ----
    private long? _editingBankId;
    private bool _suppressBankSelectionHandling;
    private readonly ObservableCollection<AliasDB> _currentBankAliases = new();

    // ---- CheckAccountInfo CRUD + AccountRequiredSigners subpane (ported from NIBankECheckPane) ----
    private long? _editingCheckAccountId;
    private bool _suppressCheckAccountSelectionHandling;
    private byte[]? _currentCheckAccountRowRevision;
    private readonly ObservableCollection<AccountRequiredSignerDto> _currentSigners = new();

    // ---- 角色資料維護 (role management, ported from NIBankECheckPane) ----
    private string? _selectedBankRoleName;

    // ---- 通用表單編號 (generic form codes, ported from NIBankECheckPane) ----
    private bool _suppressFormGridSelection;
    private GenericFormCodeDto? _currentForm;
    private byte[]? _pdfBytes;
    private string? _pdfFileName;

    // ---- InGoingBankCredential / OutGoingBankCredential (ported from NIBankECheckPane) ----
    private byte[]? _inGoingPfxBytes;
    private string? _inGoingPfxFileName;
    private byte[]? _outGoingPfxBytes;
    private string? _outGoingPfxFileName;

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

        // Default both ProtectedHeader panels' timeStamp fields to "now" (Unix seconds) rather than
        // leaving them blank until the user clicks "重設為現在" - matches NIBankECheckPane's own
        // constructor-time default (see its own copy of this line) and ProtectedHeader.timeStamp's own
        // default in Models/ProtectedHeaderModels.cs.
        var nowUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        InGoingProtectedHeaderTimeStampBox.Text = nowUnixSeconds;
        OutGoingProtectedHeaderTimeStampBox.Text = nowUnixSeconds;

        InQueryCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        OutQueryCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        PayeeActionCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        DrawerActionCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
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

        UserManagementPanel.Visibility = Visibility.Collapsed;
        NIBankECheckLoginPanel.Visibility = Visibility.Collapsed;
        QryCheckInfoPanel.Visibility = Visibility.Collapsed;
        BankInfoPanel.Visibility = Visibility.Collapsed;
        CheckAccountInfoPanel.Visibility = Visibility.Collapsed;
        RoleManagementPanel.Visibility = Visibility.Collapsed;
        GenericFormPanel.Visibility = Visibility.Collapsed;
        InGoingBankCredentialPanel.Visibility = Visibility.Collapsed;
        OutGoingBankCredentialPanel.Visibility = Visibility.Collapsed;
        InGoingProtectedHeaderPanel.Visibility = Visibility.Collapsed;
        OutGoingProtectedHeaderPanel.Visibility = Visibility.Collapsed;
        Api8HoldersCheckPanel.Visibility = Visibility.Collapsed;
        ClientSignPanel.Visibility = Visibility.Collapsed;
        InGoingQueryPanel.Visibility = Visibility.Collapsed;
        OutGoingQueryPanel.Visibility = Visibility.Collapsed;
        PayeeActionPanel.Visibility = Visibility.Collapsed;
        DrawerActionPanel.Visibility = Visibility.Collapsed;
        InMsgQueryPanel.Visibility = Visibility.Collapsed;
        OutMsgQueryPanel.Visibility = Visibility.Collapsed;
        QryCheckTxHistoryPanel.Visibility = Visibility.Collapsed;

        switch (label)
        {
            case "使用者管理":
                UserManagementPanel.Visibility = Visibility.Visible;
                ResetForm();
                break;
            case "NIBankECheck 登入":
                NIBankECheckLoginPanel.Visibility = Visibility.Visible;
                break;
            case "電子支票資訊查詢":
                QryCheckInfoPanel.Visibility = Visibility.Visible;
                break;
            case "銀行資料維護":
                BankInfoPanel.Visibility = Visibility.Visible;
                ResetBankInfoForm();
                break;
            case "支票帳戶資料維護":
                CheckAccountInfoPanel.Visibility = Visibility.Visible;
                ResetCheckAccountForm();
                break;
            case "角色資料維護":
                RoleManagementPanel.Visibility = Visibility.Visible;
                _ = LoadBankRolesAsync();
                break;
            case "通用表單編號":
                GenericFormPanel.Visibility = Visibility.Visible;
                ResetFormEditor();
                _ = LoadFormsAsync();
                break;
            case "提示銀行憑證設定":
                InGoingBankCredentialPanel.Visibility = Visibility.Visible;
                break;
            case "提回銀行憑證設定":
                OutGoingBankCredentialPanel.Visibility = Visibility.Visible;
                break;
            case "提示保護標頭設定":
                InGoingProtectedHeaderPanel.Visibility = Visibility.Visible;
                break;
            case "提回保護標頭設定":
                OutGoingProtectedHeaderPanel.Visibility = Visibility.Visible;
                break;
            case "API8.0 帳號戶名查詢":
                Api8HoldersCheckPanel.Visibility = Visibility.Visible;
                break;
            case "用戶端簽章":
                ClientSignPanel.Visibility = Visibility.Visible;
                break;
            case "提示銀行查詢":
                InGoingQueryPanel.Visibility = Visibility.Visible;
                break;
            case "提回銀行查詢":
                OutGoingQueryPanel.Visibility = Visibility.Visible;
                break;
            case "受款人作業":
                PayeeActionPanel.Visibility = Visibility.Visible;
                break;
            case "發票人作業":
                DrawerActionPanel.Visibility = Visibility.Visible;
                break;
            case "提示訊息查詢":
                InMsgQueryPanel.Visibility = Visibility.Visible;
                break;
            case "提回訊息查詢":
                OutMsgQueryPanel.Visibility = Visibility.Visible;
                break;
            case "單一電子支票交易歷程查詢":
                QryCheckTxHistoryPanel.Visibility = Visibility.Visible;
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

        if (await RefreshNIBankECheckTokenAsync(statusText))
        {
            return await call();
        }

        // 自動刷新失敗最可能的原因：這份刷新權杖已被別的工作階段（本程式的其他視窗、ApiTestClientBlazor 的
        // 另一個 circuit 等）搶先用掉並輪替成新的了 - NIBankECheck 的 RefreshToken 動作每次成功都會核發新的、
        // 一次性刷新權杖，並對已輪替掉的舊權杖回傳 errorCode "2"（見 LoginController.cs），不代表沒人登入過。
        // NIDictionary 很可能已經有更新的權杖組，自救一次：清掉記憶體中的權杖組並透過
        // EnsureNIBankECheckClientAsync 重新從 NIDictionary 讀取，成功的話重試一次；跟下面 TOKEN_INVALID
        // 的處理方式一樣，只重試一次，不循環。
        statusText.Text += " 自動刷新失敗，嘗試從 NIDictionary 重新讀取權杖...";
        NIBankECheckClient?.Dispose();
        NIBankECheckClient = null;
        _nibankecheckRefreshToken = null;

        if (await EnsureNIBankECheckClientAsync(statusText))
        {
            return await call();
        }

        statusText.Text += " 仍無可用權杖，請重新登入（LoginEx）。";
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
    /// [Authorize] NIBankECheck endpoint (GET /api/Account/GetRoles) through NIBankECheckClient and
    /// reports back the HTTP result / role count. (角色資料維護 itself calls NIAdminV1's own identically-
    /// named action through Client instead - this test call is only about verifying this LoginEx
    /// section's own NIBankECheck token.)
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

    // ---------------------------------------------------------------------------------------------------
    // 電子支票資訊查詢 (API 7.0 InGoingController.QueryCheck, txType=01) - ported from NIBankECheckPane's
    // QryCheckInfoPanel/SearchQryCheckInfoAsync. The only change from that version: the call goes through
    // NIBankECheckClient via CallNIBankECheckWithAutoRefreshAsync (token sourced from NIAdminV1's
    // NIDictionary, refreshed reactively on a 401) instead of this pane's own NIAdminV1-scoped Client.
    // ---------------------------------------------------------------------------------------------------

    private void QryCheckInfoClearButton_Click(object sender, RoutedEventArgs e)
    {
        QryCheckInfoRoleCombo.SelectedIndex = 1;
        QryCheckInfoBkCodBox.Text = "";
        QryCheckInfoAcctNoBox.Text = "";
        QryCheckInfoDateTypeCombo.SelectedIndex = 0;
        QryCheckInfoBegDPicker.SelectedDate = null;
        QryCheckInfoEndDPicker.SelectedDate = null;
        QryCheckInfoResultsGrid.ItemsSource = null;
        QryCheckInfoStatusText.Text = "請輸入查詢人角色／銀行代號／銀行帳號（均為必填）並點選查詢。";
    }

    private void CopyQryCheckInfoStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(QryCheckInfoStatusText.Text)) Clipboard.SetText(QryCheckInfoStatusText.Text);
    }

    private async void QryCheckInfoSearchButton_Click(object sender, RoutedEventArgs e) => await SearchQryCheckInfoAsync();

    /// <summary>Calls POST api/InGoing/QueryCheck?txType=01 on NIBankECheck through NIBankECheckClient
    /// (EnsureNIBankECheckClientAsync restores it from NIAdminV1's NIDictionary if this is a fresh session;
    /// CallNIBankECheckWithAutoRefreshAsync transparently refreshes and retries once on a 401). Binds the
    /// returned qryCheckResult.checkList straight to QryCheckInfoResultsGrid, same as the source panel.</summary>
    private async Task SearchQryCheckInfoAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(QryCheckInfoStatusText))
        {
            return;
        }

        var qryBkCod = QryCheckInfoBkCodBox.Text.Trim();
        var qryAcctNo = QryCheckInfoAcctNoBox.Text.Trim();
        if (string.IsNullOrEmpty(qryBkCod) || string.IsNullOrEmpty(qryAcctNo))
        {
            QryCheckInfoStatusText.Text = "查詢人銀行代號與查詢人銀行帳號為必填欄位，請先填寫後再查詢。";
            return;
        }

        QryCheckInfoStatusText.Text = "查詢中...";
        QryCheckInfoResultsGrid.ItemsSource = null;

        var role = (QryCheckInfoRoleCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "02";
        var dateType = (QryCheckInfoDateTypeCombo.SelectedItem as ComboBoxItem)?.Tag as string;

        // qryAcctNo is 9~16 碼，右靠左補 0 - same convention as NIBankECheckPane's own version of this call.
        var reqUserUnsignedData = new ECheck.Models.API07.ReqUserUnsignedData
        {
            qryRole = role,
            qryBkCod = qryBkCod,
            qryAcctNo = qryAcctNo.PadLeft(16, '0'),
            qryDateType = string.IsNullOrEmpty(dateType) ? null : dateType,
            inquBegD = QryCheckInfoBegDPicker.SelectedDate?.ToString("yyyyMMdd"),
            inquEndD = QryCheckInfoEndDPicker.SelectedDate?.ToString("yyyyMMdd"),
        };

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InGoing/QueryCheck?txType=01", reqUserUnsignedData),
                QryCheckInfoStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // A 401 already got a specific reason from CallNIBankECheckWithAutoRefreshAsync (TOKEN_EXPIRED-
                // but-refresh-failed, TOKEN_INVALID, or unknown) - don't overwrite that with the generic message.
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    QryCheckInfoStatusText.Text = $"查詢失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ECheck.Models.API07.TxnECheckResponse>(rawBody, JsonOptions);
            if (result is null)
            {
                QryCheckInfoStatusText.Text = "回應內容為空。";
                return;
            }
            if (result.rCode != "0000")
            {
                QryCheckInfoStatusText.Text = $"查詢失敗：{result.rCode} {result.rCodeDesc}";
                return;
            }

            var checkList = result.qryCheckResult?.checkList ?? new List<ECheck.Models.API07.QryCheckListItem>();
            QryCheckInfoResultsGrid.ItemsSource = checkList;
            QryCheckInfoStatusText.Text = $"共 {result.qryCheckResult?.recordNum ?? checkList.Count} 筆支票資訊。";
        }
        catch (HttpRequestException ex)
        {
            QryCheckInfoStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            QryCheckInfoStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            QryCheckInfoStatusText.Text = "回應內容並非預期的 JSON 格式。";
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
    /// UserRow.type/value are always "" from GetAllUsers/QueryUsers (see UserRow's doc comment) - they're
    /// only meaningful to other AccountController actions that reuse the same DTO shape, so they're just
    /// blank noise columns here. Cancelling their auto-generation drops them from the grid entirely.
    /// </summary>
    private void ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column.UniqueName is "type" or "value") { e.Cancel = true; return; }

        // Any other string column (uid/upass/uname/UserName/roles/claims/branch) gets the shared
        // truncate+"view full value" treatment - see GridColumnHelpers' doc comment.
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(ApiTestClient.Models.UserRow).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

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

    private void CompanyCodeFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchAsync();
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e) => await SearchAsync();

    /// <summary>Calls POST /api/Account/QueryUsers (AccountController.cs) filtered by the company-code box
    /// and binds the rows to ResultsGrid.</summary>
    private async Task SearchAsync()
    {
        ContentStatusText.Text = "查詢中...";
        ResultsGrid.ItemsSource = null;

        var request = new UserQueryRequest { branch = CompanyCodeFilterBox.Text.Trim() };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/QueryUsers", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<UserGridResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                ContentStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"查詢使用者失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ResultsGrid.ItemsSource = result.rows;
            ContentStatusText.Text = $"共 {result.total} 位使用者。";
        }
        catch (HttpRequestException ex)
        {
            ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    // RadGridView's SelectionChanged uses Telerik's own SelectionChangeEventArgs (note: "Change", not
    // "Changed"), a different type from the WPF Selector.SelectionChanged used elsewhere in this file.
    private void ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressSelectionHandling) return;

        if (ResultsGrid.SelectedItem is not UserRow row)
        {
            return;
        }

        _editingUserName = row.UserName;
        EditModeText.Text = $"編輯中：{row.UserName}";
        UserNameBox.Text = row.UserName;
        UserNameBox.IsEnabled = false; // UserName is the lookup key for Update/Delete - not changeable here.
        PasswordInput.Password = "";
        PasswordInput.IsEnabled = false; // UpdateUser2 doesn't take a password - only relevant when adding.
        DisplayNameBox.Text = row.uname;
        CompanyCodeBox.Text = row.branch;
        RolesBox.Text = row.roles;
        ClaimsBox.Text = row.claims;
        FormStatusText.Text = "";
        SaveButton.Content = "儲存";
        DeleteButton.IsEnabled = true;
    }

    private void NewUserButton_Click(object sender, RoutedEventArgs e) => ResetForm();

    private void ResetForm()
    {
        _editingUserName = null;
        EditModeText.Text = "新增使用者";
        UserNameBox.Text = "";
        UserNameBox.IsEnabled = true;
        PasswordInput.Password = "";
        PasswordInput.IsEnabled = true;
        DisplayNameBox.Text = "";
        CompanyCodeBox.Text = "";
        RolesBox.Text = "";
        ClaimsBox.Text = "";
        FormStatusText.Text = "";
        SaveButton.Content = "新增";
        DeleteButton.IsEnabled = false;

        _suppressSelectionHandling = true;
        ResultsGrid.SelectedItem = null;
        _suppressSelectionHandling = false;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        FormStatusText.Text = "";

        if (_editingUserName is null)
        {
            await AddUserAsync();
        }
        else
        {
            await UpdateUserAsync(_editingUserName);
        }
    }

    /// <summary>Calls POST /api/Account/AddUser (AccountController.cs) with the form fields.</summary>
    private async Task AddUserAsync()
    {
        var userName = UserNameBox.Text.Trim();
        var password = PasswordInput.Password;

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            FormStatusText.Text = "新增使用者時必須輸入帳號與密碼。";
            return;
        }

        var request = new UserRow
        {
            UserName = userName,
            upass = password,
            uname = DisplayNameBox.Text.Trim(),
            branch = CompanyCodeBox.Text.Trim(),
            roles = RolesBox.Text.Trim(),
            claims = ClaimsBox.Text.Trim(),
        };

        SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/AddUser", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                FormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                FormStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"新增使用者失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ResetForm();
            await SearchAsync();
        }
        catch (HttpRequestException ex)
        {
            FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Account/UpdateUser2 (AccountController.cs). RoleStr/ClaimStr are query-string
    /// parameters on that action (only UserName/Uid/Uname/Companycode ride in the JSON body - see
    /// UpdateUserRequest), so they're URL-encoded onto the request URL here.
    /// </summary>
    private async Task UpdateUserAsync(string userName)
    {
        var request = new UpdateUserRequest
        {
            UserName = userName,
            Uid = userName, // Mirrors AddUser's convention of Uid == UserName.
            Uname = DisplayNameBox.Text.Trim(),
            Companycode = CompanyCodeBox.Text.Trim(),
        };

        var roleStr = Uri.EscapeDataString(RolesBox.Text.Trim());
        var claimStr = Uri.EscapeDataString(ClaimsBox.Text.Trim());
        var url = $"api/Account/UpdateUser2?RoleStr={roleStr}&ClaimStr={claimStr}";

        SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync(url, request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                FormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                FormStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"更新使用者失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ResetForm();
            await SearchAsync();
        }
        catch (HttpRequestException ex)
        {
            FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls POST /api/Account/DeleteUser (AccountController.cs) for the row loaded in the form.</summary>
    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingUserName is null) return;

        var confirm = MessageBox.Show($"確定要刪除使用者「{_editingUserName}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        var request = new UserRow { UserName = _editingUserName };

        DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/DeleteUser", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                FormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                FormStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"刪除使用者失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ResetForm();
            await SearchAsync();
        }
        catch (HttpRequestException ex)
        {
            FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            DeleteButton.IsEnabled = true;
        }
    }

    // ---- BankInfoDB CRUD handlers (ported from NIBankECheckPane.xaml.cs; calls go through
    // NIBankECheckClient via EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync instead
    // of a directly-injected Client). ----

    private void BankInfoResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column.UniqueName is "listAliasDB") { e.Cancel = true; return; }

        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(BankInfoDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void BankCodeFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchBankAsync();
    }

    private async void BankSearchButton_Click(object sender, RoutedEventArgs e) => await SearchBankAsync();

    private async Task SearchBankAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(BankContentStatusText))
        {
            return;
        }

        BankContentStatusText.Text = "查詢中...";
        BankInfoResultsGrid.ItemsSource = null;

        var request = new BankInfoQuery
        {
            Code = BankCodeFilterBox.Text.Trim(),
            Name = BankNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request),
                BankContentStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    BankContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<BankInfoDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                BankContentStatusText.Text = "回應內容為空。";
                return;
            }

            BankInfoResultsGrid.ItemsSource = result;
            BankContentStatusText.Text = $"共 {result.Count} 筆銀行資訊。";
        }
        catch (HttpRequestException ex)
        {
            BankContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            BankContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            BankContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void BankInfoResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressBankSelectionHandling) return;

        if (BankInfoResultsGrid.SelectedItem is not BankInfoDB row)
        {
            return;
        }

        _editingBankId = row.Id;
        BankEditModeText.Text = $"編輯中：{row.Code} - {row.Name}";
        BankCodeBox.Text = row.Code;
        BankNameBox.Text = row.Name;
        BankWebIPBox.Text = row.WebIP ?? "";
        BankMobileIPBox.Text = row.MobileIP ?? "";
        BankOtherIPBox.Text = row.OtherIP ?? "";
        BankTelBox.Text = row.bankTel ?? "";
        BankPlaceBox.Text = row.bankPlace ?? "";

        _currentBankAliases.Clear();
        if (row.listAliasDB != null)
        {
            foreach (var alias in row.listAliasDB)
                _currentBankAliases.Add(new AliasDB { Id = alias.Id, Name = alias.Name, BankInfoDBId = alias.BankInfoDBId });
        }

        BankFormStatusText.Text = "";
        BankSaveButton.Content = "儲存";
        BankDeleteButton.IsEnabled = true;
    }

    private void NewBankButton_Click(object sender, RoutedEventArgs e) => ResetBankInfoForm();

    private void ResetBankInfoForm()
    {
        _editingBankId = null;
        BankEditModeText.Text = "新增銀行資訊";
        BankCodeBox.Text = "";
        BankNameBox.Text = "";
        BankWebIPBox.Text = "";
        BankMobileIPBox.Text = "";
        BankOtherIPBox.Text = "";
        BankTelBox.Text = "";
        BankPlaceBox.Text = "";
        _currentBankAliases.Clear();
        BankFormStatusText.Text = "";
        BankSaveButton.Content = "新增";
        BankDeleteButton.IsEnabled = false;

        _suppressBankSelectionHandling = true;
        BankInfoResultsGrid.SelectedItem = null;
        _suppressBankSelectionHandling = false;
    }

    private async void BankSaveButton_Click(object sender, RoutedEventArgs e)
    {
        BankFormStatusText.Text = "";

        if (_editingBankId is null)
        {
            await AddBankInfoAsync();
        }
        else
        {
            await UpdateBankInfoAsync(_editingBankId.Value);
        }
    }

    private BankInfoDB BuildBankInfoFromForm(long id) => new()
    {
        Id = id,
        Code = BankCodeBox.Text.Trim(),
        Name = BankNameBox.Text.Trim(),
        WebIP = BankWebIPBox.Text.Trim(),
        MobileIP = BankMobileIPBox.Text.Trim(),
        OtherIP = BankOtherIPBox.Text.Trim(),
        bankTel = BankTelBox.Text.Trim(),
        bankPlace = BankPlaceBox.Text.Trim(),
        listAliasDB = _currentBankAliases
            .Select(a => new AliasDB { Id = a.Id, Name = a.Name, BankInfoDBId = id })
            .ToList(),
    };

    private void NewAliasNameBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) AddAliasButton_Click(sender, e);
    }

    private void AddAliasButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NewAliasNameBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            BankFormStatusText.Text = "請輸入別名名稱。";
            return;
        }

        if (_currentBankAliases.Any(a => a.Name == name))
        {
            BankFormStatusText.Text = "別名名稱不可重複。";
            return;
        }

        _currentBankAliases.Add(new AliasDB { Id = 0, Name = name, BankInfoDBId = _editingBankId ?? 0 });
        NewAliasNameBox.Text = "";
        BankFormStatusText.Text = "";
    }

    private void RemoveAliasButton_Click(object sender, RoutedEventArgs e)
    {
        if (BankAliasesListBox.SelectedItem is AliasDB alias)
        {
            _currentBankAliases.Remove(alias);
        }
        else
        {
            BankFormStatusText.Text = "請先在別名清單中選取要移除的項目。";
        }
    }

    private void CopyBankFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(BankFormStatusText.Text)) Clipboard.SetText(BankFormStatusText.Text);
    }

    private async Task AddBankInfoAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(BankFormStatusText))
        {
            return;
        }

        var code = BankCodeBox.Text.Trim();
        var name = BankNameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            BankFormStatusText.Text = "新增銀行資訊時必須輸入銀行代號與銀行名稱。";
            return;
        }

        var request = BuildBankInfoFromForm(0);

        BankSaveButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/BankInfoDBs/PostBankInfoDB", request),
                BankFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    BankFormStatusText.Text = $"新增銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetBankInfoForm();
            await SearchBankAsync();
        }
        catch (HttpRequestException ex)
        {
            BankFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            BankFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            BankSaveButton.IsEnabled = true;
        }
    }

    private async Task UpdateBankInfoAsync(long id)
    {
        if (!await EnsureNIBankECheckClientAsync(BankFormStatusText))
        {
            return;
        }

        var request = BuildBankInfoFromForm(id);

        BankSaveButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PutAsJsonAsync($"api/BankInfoDBs/PutBankInfoDB/{id}", request),
                BankFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    BankFormStatusText.Text = $"更新銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetBankInfoForm();
            await SearchBankAsync();
        }
        catch (HttpRequestException ex)
        {
            BankFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            BankFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            BankSaveButton.IsEnabled = true;
        }
    }

    private async void BankDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingBankId is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除銀行資訊「{BankCodeBox.Text} - {BankNameBox.Text}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        if (!await EnsureNIBankECheckClientAsync(BankFormStatusText))
        {
            return;
        }

        BankDeleteButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.DeleteAsync($"api/BankInfoDBs/DeleteBankInfoDB/{id}"),
                BankFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    BankFormStatusText.Text = $"刪除銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetBankInfoForm();
            await SearchBankAsync();
        }
        catch (HttpRequestException ex)
        {
            BankFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            BankFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            BankDeleteButton.IsEnabled = true;
        }
    }

    // ---- CheckAccountInfo CRUD handlers (ported from NIBankECheckPane.xaml.cs) ----

    private void CheckAccountInfoResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column.UniqueName is "RowRevision") { e.Cancel = true; return; }

        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(CheckAccountInfoDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void CheckDrwrAcctNoFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchCheckAccountAsync();
    }

    private async void CheckAccountSearchButton_Click(object sender, RoutedEventArgs e) => await SearchCheckAccountAsync();

    private async Task SearchCheckAccountAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(CheckAccountContentStatusText))
        {
            return;
        }

        CheckAccountContentStatusText.Text = "查詢中...";
        CheckAccountInfoResultsGrid.ItemsSource = null;

        var request = new CheckAccountInfoQuery
        {
            drwrAcctNo = CheckDrwrAcctNoFilterBox.Text.Trim(),
            payingBkCod = CheckPayingBkCodFilterBox.Text.Trim(),
            payeeBkCod = CheckPayeeBkCodFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/CheckAccountInfoDBs/QueryCheckLocal", request),
                CheckAccountContentStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckAccountInfoDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                CheckAccountContentStatusText.Text = "回應內容為空。";
                return;
            }

            CheckAccountInfoResultsGrid.ItemsSource = result;
            CheckAccountContentStatusText.Text = $"共 {result.Count} 筆支票戶資訊。";
        }
        catch (HttpRequestException ex)
        {
            CheckAccountContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            CheckAccountContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void CheckAccountInfoResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressCheckAccountSelectionHandling) return;

        if (CheckAccountInfoResultsGrid.SelectedItem is not CheckAccountInfoDB row)
        {
            return;
        }

        _editingCheckAccountId = row.Id;
        _currentCheckAccountRowRevision = row.RowRevision;
        CheckAccountEditModeText.Text = $"編輯中：{row.drwrAcctNo} - {row.payingBkName}";
        CheckDrwrAcctNoBox.Text = row.drwrAcctNo;
        CheckPayeeBkCodBox.Text = row.payeeBkCod;
        CheckPayingBkCodBox.Text = row.payingBkCod ?? "";
        CheckPayingPlaceBox.Text = row.payingPlace;
        CheckPayingBkNameBox.Text = row.payingBkName;
        CheckPayingBkTelBox.Text = row.payingBkTel;
        CheckChTmpltBox.Text = row.chTmplt;
        CheckDrwrBox.Text = row.drwr;
        CheckDrwrPlaceBox.Text = row.drwrPlace;
        CheckNoPrefixBox.Text = row.checkNoPrefix;
        CheckNoNowBox.Text = row.checkNoNow;
        CheckAvailCountBox.Text = row.availCheckCount.ToString();
        CheckDecisionRuleBox.Text = row.decisionRule;

        CheckAccountFormStatusText.Text = "";
        CheckAccountSaveButton.Content = "儲存";
        CheckAccountDeleteButton.IsEnabled = true;

        _ = QuerySignerRosterAsync();
    }

    private void NewCheckAccountButton_Click(object sender, RoutedEventArgs e) => ResetCheckAccountForm();

    private void ResetCheckAccountForm()
    {
        _editingCheckAccountId = null;
        _currentCheckAccountRowRevision = null;
        CheckAccountEditModeText.Text = "新增支票戶";
        CheckDrwrAcctNoBox.Text = "";
        CheckPayeeBkCodBox.Text = "9990001";
        CheckPayingBkCodBox.Text = "";
        CheckPayingPlaceBox.Text = "";
        CheckPayingBkNameBox.Text = "";
        CheckPayingBkTelBox.Text = "";
        CheckChTmpltBox.Text = "C";
        CheckDrwrBox.Text = "";
        CheckDrwrPlaceBox.Text = "";
        CheckNoPrefixBox.Text = "EK";
        CheckNoNowBox.Text = "";
        CheckAvailCountBox.Text = "0";
        CheckDecisionRuleBox.Text = "";
        CheckAccountFormStatusText.Text = "";
        CheckAccountSaveButton.Content = "新增";
        CheckAccountDeleteButton.IsEnabled = false;
        _currentSigners.Clear();
        NewSignerKidBox.Text = "";
        NewSignerRoleLabelBox.Text = "";

        _suppressCheckAccountSelectionHandling = true;
        CheckAccountInfoResultsGrid.SelectedItem = null;
        _suppressCheckAccountSelectionHandling = false;
    }

    private async void CheckAccountSaveButton_Click(object sender, RoutedEventArgs e)
    {
        CheckAccountFormStatusText.Text = "";

        if (_editingCheckAccountId is null)
        {
            await AddCheckAccountInfoAsync();
        }
        else
        {
            await UpdateCheckAccountInfoAsync(_editingCheckAccountId.Value);
        }
    }

    private CheckAccountInfoDB BuildCheckAccountInfoFromForm(long id) => new()
    {
        Id = id,
        payeeBkCod = CheckPayeeBkCodBox.Text.Trim(),
        payingBkCod = CheckPayingBkCodBox.Text.Trim(),
        drwrAcctNo = CheckDrwrAcctNoBox.Text.Trim(),
        RowRevision = _currentCheckAccountRowRevision,
        checkNoPrefix = CheckNoPrefixBox.Text.Trim(),
        checkNoNow = CheckNoNowBox.Text.Trim(),
        availCheckCount = int.TryParse(CheckAvailCountBox.Text.Trim(), out var count) ? count : 0,
        decisionRule = CheckDecisionRuleBox.Text.Trim(),
        payingPlace = CheckPayingPlaceBox.Text.Trim(),
        payingBkName = CheckPayingBkNameBox.Text.Trim(),
        payingBkTel = CheckPayingBkTelBox.Text.Trim(),
        chTmplt = CheckChTmpltBox.Text.Trim(),
        drwr = CheckDrwrBox.Text.Trim(),
        drwrPlace = CheckDrwrPlaceBox.Text.Trim(),
    };

    private void CopyCheckAccountFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(CheckAccountFormStatusText.Text)) Clipboard.SetText(CheckAccountFormStatusText.Text);
    }

    private async Task AddCheckAccountInfoAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(CheckAccountFormStatusText))
        {
            return;
        }

        var drwrAcctNo = CheckDrwrAcctNoBox.Text.Trim();
        var payingPlace = CheckPayingPlaceBox.Text.Trim();
        var payingBkName = CheckPayingBkNameBox.Text.Trim();
        var payingBkTel = CheckPayingBkTelBox.Text.Trim();
        var drwr = CheckDrwrBox.Text.Trim();
        var drwrPlace = CheckDrwrPlaceBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(drwrAcctNo) || string.IsNullOrWhiteSpace(payingPlace)
            || string.IsNullOrWhiteSpace(payingBkName) || string.IsNullOrWhiteSpace(payingBkTel)
            || string.IsNullOrWhiteSpace(drwr) || string.IsNullOrWhiteSpace(drwrPlace))
        {
            CheckAccountFormStatusText.Text = "新增支票戶時必須輸入發票人帳號、付款銀行所在地、付款行名稱、付款行電話、發票人資訊與發票地。";
            return;
        }

        var request = BuildCheckAccountInfoFromForm(0);

        CheckAccountSaveButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/CheckAccountInfoDBs/PostCheckAccountInfoDB", request),
                CheckAccountFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountFormStatusText.Text = $"新增支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetCheckAccountForm();
            await SearchCheckAccountAsync();
        }
        catch (HttpRequestException ex)
        {
            CheckAccountFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            CheckAccountSaveButton.IsEnabled = true;
        }
    }

    private async Task UpdateCheckAccountInfoAsync(long id)
    {
        if (!await EnsureNIBankECheckClientAsync(CheckAccountFormStatusText))
        {
            return;
        }

        var request = BuildCheckAccountInfoFromForm(id);

        CheckAccountSaveButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PutAsJsonAsync($"api/CheckAccountInfoDBs/PutCheckAccountInfoDB/{id}", request),
                CheckAccountFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountFormStatusText.Text = $"更新支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetCheckAccountForm();
            await SearchCheckAccountAsync();
        }
        catch (HttpRequestException ex)
        {
            CheckAccountFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            CheckAccountSaveButton.IsEnabled = true;
        }
    }

    private async void CheckAccountDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingCheckAccountId is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除支票戶「{CheckDrwrAcctNoBox.Text} - {CheckPayingBkNameBox.Text}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        if (!await EnsureNIBankECheckClientAsync(CheckAccountFormStatusText))
        {
            return;
        }

        CheckAccountDeleteButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.DeleteAsync($"api/CheckAccountInfoDBs/DeleteCheckAccountInfoDB/{id}"),
                CheckAccountFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountFormStatusText.Text = $"刪除支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            ResetCheckAccountForm();
            await SearchCheckAccountAsync();
        }
        catch (HttpRequestException ex)
        {
            CheckAccountFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            CheckAccountDeleteButton.IsEnabled = true;
        }
    }

    // ---- AccountRequiredSigners subpane (embedded in CheckAccountInfo CRUD's edit form; ported from
    // NIBankECheckPane.xaml.cs) ----

    private string SignerComposeAccountId() => CheckPayingBkCodBox.Text.Trim() + CheckDrwrAcctNoBox.Text.Trim();

    private async void SignerQueryButton_Click(object sender, RoutedEventArgs e) => await QuerySignerRosterAsync();

    private async Task QuerySignerRosterAsync()
    {
        if (string.IsNullOrWhiteSpace(CheckDrwrAcctNoBox.Text.Trim()))
        {
            _currentSigners.Clear();
            return;
        }

        if (!await EnsureNIBankECheckClientAsync(CheckAccountFormStatusText))
        {
            return;
        }

        var accountId = SignerComposeAccountId();
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync($"api/OutGoing/GetAccountRequiredSigners?accountId={Uri.EscapeDataString(accountId)}"),
                CheckAccountFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountFormStatusText.Text = $"查詢簽署人名冊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<AccountRequiredSignerDto>>(rawBody, JsonOptions);
            if (result is null) return;

            _currentSigners.Clear();
            foreach (var signer in result) _currentSigners.Add(signer);
        }
        catch (HttpRequestException ex)
        {
            CheckAccountFormStatusText.Text = $"查詢簽署人名冊時連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountFormStatusText.Text = "查詢簽署人名冊時要求逾時。";
        }
        catch (JsonException)
        {
            CheckAccountFormStatusText.Text = "查詢簽署人名冊的回應內容並非預期的 JSON 格式。";
        }
    }

    private void AddSignerButton_Click(object sender, RoutedEventArgs e)
    {
        var kid = NewSignerKidBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(kid))
        {
            CheckAccountFormStatusText.Text = "簽署人 kid 為必填。";
            return;
        }

        _currentSigners.Add(new AccountRequiredSignerDto
        {
            Order = _currentSigners.Count,
            Kid = kid,
            RoleLabel = string.IsNullOrWhiteSpace(NewSignerRoleLabelBox.Text) ? null : NewSignerRoleLabelBox.Text.Trim(),
        });
        NewSignerKidBox.Text = "";
        NewSignerRoleLabelBox.Text = "";
    }

    private void RemoveSignerButton_Click(object sender, RoutedEventArgs e)
    {
        if (SignerRosterListBox.SelectedItem is not AccountRequiredSignerDto signer) return;
        _currentSigners.Remove(signer);
        RenumberSigners();
    }

    private void MoveSignerUpButton_Click(object sender, RoutedEventArgs e)
    {
        if (SignerRosterListBox.SelectedItem is not AccountRequiredSignerDto signer) return;
        var index = _currentSigners.IndexOf(signer);
        if (index <= 0) return;
        _currentSigners.Move(index, index - 1);
        RenumberSigners();
        SignerRosterListBox.SelectedItem = signer;
    }

    private void MoveSignerDownButton_Click(object sender, RoutedEventArgs e)
    {
        if (SignerRosterListBox.SelectedItem is not AccountRequiredSignerDto signer) return;
        var index = _currentSigners.IndexOf(signer);
        if (index < 0 || index >= _currentSigners.Count - 1) return;
        _currentSigners.Move(index, index + 1);
        RenumberSigners();
        SignerRosterListBox.SelectedItem = signer;
    }

    private void RenumberSigners()
    {
        for (var i = 0; i < _currentSigners.Count; i++) _currentSigners[i].Order = i;
        SignerRosterListBox.Items.Refresh();
    }

    private async void SignerSaveButton_Click(object sender, RoutedEventArgs e) => await SaveSignerRosterAsync();

    private async Task SaveSignerRosterAsync()
    {
        if (string.IsNullOrWhiteSpace(CheckDrwrAcctNoBox.Text.Trim()))
        {
            CheckAccountFormStatusText.Text = "請先輸入發票人帳號（上方支票戶欄位）。";
            return;
        }
        if (_currentSigners.Count == 0)
        {
            CheckAccountFormStatusText.Text = "名冊至少需要一位簽署人。";
            return;
        }

        if (!await EnsureNIBankECheckClientAsync(CheckAccountFormStatusText))
        {
            return;
        }

        var accountId = SignerComposeAccountId();
        var request = new SetAccountRequiredSignersRequest
        {
            AccountId = accountId,
            RequiredSigners = _currentSigners
                .Select(s => new RequiredSignerRequest { Kid = s.Kid, RoleLabel = s.RoleLabel })
                .ToList(),
            UpdatedByKid = string.IsNullOrWhiteSpace(SignerUpdatedByKidBox.Text) ? null : SignerUpdatedByKidBox.Text.Trim(),
        };

        SignerSaveButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SetAccountRequiredSigners", request),
                CheckAccountFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    CheckAccountFormStatusText.Text = $"儲存名冊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                }
                return;
            }

            CheckAccountFormStatusText.Text = $"已儲存，帳戶「{accountId}」共 {_currentSigners.Count} 位簽署人。";
            await QuerySignerRosterAsync();
        }
        catch (HttpRequestException ex)
        {
            CheckAccountFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CheckAccountFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            SignerSaveButton.IsEnabled = true;
        }
    }

    // ---- 角色資料維護 handlers (ported from NIBankECheckPane.xaml.cs; AccountController's
    // GetRoles/AddRole/DeleteRole/GetRoleClaims/AddRoleClaim/RemoveRoleClaim actions - routed through
    // Client (NIAdminV1 itself), matching the QueryUsers/AddUser/DeleteUser calls elsewhere in this
    // pane. This menu item lives under the "NIAdminV1" pane and NIAdminV1 has its own identical set
    // of these actions, so there is no reason for it to depend on a separate NIBankECheck login. ----

    private async Task LoadBankRolesAsync()
    {
        RoleStatusText.Text = "查詢中...";
        RoleGrid.ItemsSource = null;
        ClearBankRoleClaimsSelection();

        try
        {
            using var response = await Client.GetAsync("api/Account/GetRoles");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var roles = JsonSerializer.Deserialize<List<ComboboxDataDto>>(rawBody, JsonOptions);
            RoleGrid.ItemsSource = roles;
            RoleStatusText.Text = $"共 {roles?.Count ?? 0} 個角色。";
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            RoleStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void RefreshRolesButton_Click(object sender, RoutedEventArgs e) => _ = LoadBankRolesAsync();

    private async void AddRoleButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NewRoleNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            RoleStatusText.Text = "請輸入新角色名稱。";
            return;
        }

        var request = new RoleClaimRequest { roles = name };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/AddRole", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                RoleStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"新增角色失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            NewRoleNameBox.Text = "";
            await LoadBankRolesAsync();
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
    }

    private async void DeleteRoleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedBankRoleName is null) return;

        var confirm = MessageBox.Show($"確定要刪除角色「{_selectedBankRoleName}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        var request = new RoleClaimRequest { roles = _selectedBankRoleName };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/DeleteRole", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                RoleStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"刪除角色失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ClearBankRoleClaimsSelection();
            await LoadBankRolesAsync();
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
    }

    private void RoleGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (RoleGrid.SelectedItem is not ComboboxDataDto role)
        {
            ClearBankRoleClaimsSelection();
            return;
        }

        _selectedBankRoleName = role.value;
        SelectedRoleText.Text = $"目前角色：{role.value}" + (string.IsNullOrEmpty(role.text) ? "" : $"（{role.text}）");
        ClaimTypeBox.Text = "";
        ClaimValueBox.Text = "";
        _ = LoadBankRoleClaimsAsync(role.value);
    }

    private void ClearBankRoleClaimsSelection()
    {
        _selectedBankRoleName = null;
        SelectedRoleText.Text = "請先於上方選取一個角色。";
        ClaimTypeBox.Text = "";
        ClaimValueBox.Text = "";
        RoleClaimsGrid.ItemsSource = null;
    }

    private async Task LoadBankRoleClaimsAsync(string roleName)
    {
        RoleClaimsGrid.ItemsSource = null;

        var request = new RoleClaimRequest { roles = roleName };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/GetRoleClaims", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var claims = JsonSerializer.Deserialize<List<ComboboxDataDto>>(rawBody, JsonOptions);
            RoleClaimsGrid.ItemsSource = claims;
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            RoleStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private async void AddRoleClaimButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedBankRoleName is null)
        {
            RoleStatusText.Text = "請先於上方選取一個角色。";
            return;
        }

        var type = ClaimTypeBox.Text.Trim();
        var value = ClaimValueBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(value))
        {
            RoleStatusText.Text = "新增聲明時必須輸入聲明類型與聲明值。";
            return;
        }

        var request = new RoleClaimRequest { roles = _selectedBankRoleName, type = type, value = value };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/AddRoleClaim", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                RoleStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"新增聲明失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ClaimTypeBox.Text = "";
            ClaimValueBox.Text = "";
            await LoadBankRoleClaimsAsync(_selectedBankRoleName);
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
    }

    private async void RemoveRoleClaim_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedBankRoleName is null) return;
        if (RoleClaimsGrid.SelectedItem is not ComboboxDataDto claim) return;

        var parts = claim.value.Split(" : ", 2);
        if (parts.Length != 2) return;

        var confirm = MessageBox.Show($"確定要移除聲明「{claim.value}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        var request = new RoleClaimRequest { roles = _selectedBankRoleName, type = parts[0], value = parts[1] };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Account/RemoveRoleClaim", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                RoleStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                RoleStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"移除聲明失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            await LoadBankRoleClaimsAsync(_selectedBankRoleName);
        }
        catch (HttpRequestException ex)
        {
            RoleStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            RoleStatusText.Text = "要求逾時。";
        }
    }

    private void ViewFullRoleNameButton_Click(object sender, RoutedEventArgs e) => ShowFullBankValue(sender, "角色名稱");
    private void ViewFullRoleDescriptionButton_Click(object sender, RoutedEventArgs e) => ShowFullBankValue(sender, "角色描述");
    private void ViewFullRoleClaimButton_Click(object sender, RoutedEventArgs e) => ShowFullBankValue(sender, "聲明 (類型 : 值)");

    private static void ShowFullBankValue(object sender, string displayName)
    {
        if (sender is not FrameworkElement { Tag: string value } element) return;
        var window = new ApiTestClient.Windows.FullValueWindow(displayName, value) { Owner = Window.GetWindow(element) };
        window.Show();
    }

    // ---- 通用表單編號 handlers (ported from NIBankECheckPane.xaml.cs; NIBankECheck.Controllers.
    // GenericFormCodesController, routed through NIBankECheckClient). ----

    private async Task LoadFormsAsync()
    {
        if (!await EnsureNIBankECheckClientAsync(GenericFormStatusText))
        {
            return;
        }

        GenericFormStatusText.Text = "查詢中...";
        FormGrid.ItemsSource = null;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/GenericFormCodes/GetGenericForms"),
                GenericFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    GenericFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var forms = JsonSerializer.Deserialize<List<GenericFormCodeDto>>(rawBody, JsonOptions) ?? new();

            var filter = (FormStatusFilterBox.SelectedItem as ComboBoxItem)?.Content as string;
            if (!string.IsNullOrEmpty(filter) && filter != "全部")
                forms = forms.Where(f => f.Status == filter).ToList();

            FormGrid.ItemsSource = forms;
            GenericFormStatusText.Text = $"共 {forms.Count} 筆表單。";
        }
        catch (HttpRequestException ex)
        {
            GenericFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            GenericFormStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            GenericFormStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void RefreshFormsButton_Click(object sender, RoutedEventArgs e) => _ = LoadFormsAsync();

    private void FormStatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => _ = LoadFormsAsync();

    private void FormGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column.UniqueName is "FormFileContent" or "listGenericFormProperties"
            or "listGenericFormApproveLogs" or "RowRevision") { e.Cancel = true; return; }

        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(ApiTestClient.Models.GenericFormCodeDto).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void FormGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressFormGridSelection) return;
        if (FormGrid.SelectedItem is not GenericFormCodeDto row) return;

        _ = LoadFormDetailAsync(row.Id);
    }

    private async Task LoadFormDetailAsync(long id)
    {
        GenericFormFormStatusText.Text = "";

        if (!await EnsureNIBankECheckClientAsync(GenericFormFormStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync($"api/GenericFormCodes/GetGenericForm/{id}"),
                GenericFormFormStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    GenericFormFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var form = JsonSerializer.Deserialize<GenericFormCodeDto>(rawBody, JsonOptions);
            if (form is null)
            {
                GenericFormFormStatusText.Text = "回應內容為空。";
                return;
            }

            _currentForm = form;
            _pdfBytes = null;
            _pdfFileName = form.FormFileName;

            FormEditModeText.Text = $"編輯中：{form.FormCode}（Id={form.Id}）";
            FormCodeBox.Text = form.FormCode ?? "";
            FormNameBox.Text = form.FormName;
            AgentCodeBox.Text = form.AgentCode ?? "";
            SetComboByContent(FormStatusBox, form.Status);
            ApprovePathBox.Text = form.ApprovePath ?? "";
            PropertiesBox.Text = string.Join("; ", (form.listGenericFormProperties ?? new())
                .Select(p => $"{p.Tag}={p.Value}"));
            ApproveContentBox.Text = "";
            PdfFileNameText.Text = string.IsNullOrEmpty(form.FormFileName)
                ? "此表單尚未附加 PDF 檔案。"
                : $"已附加檔案：{form.FormFileName}（{(form.FormFileContent?.Length ?? 0):N0} bytes）";
            DeleteFormButton.IsEnabled = true;
        }
        catch (HttpRequestException ex)
        {
            GenericFormFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            GenericFormFormStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            GenericFormFormStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void NewFormButton_Click(object sender, RoutedEventArgs e) => ResetFormEditor();

    private void ResetFormEditor()
    {
        _currentForm = null;
        _pdfBytes = null;
        _pdfFileName = null;

        FormEditModeText.Text = "新增表單";
        FormCodeBox.Text = "";
        FormNameBox.Text = "";
        AgentCodeBox.Text = NIBankECheckClient?.UserName ?? "";
        SetComboByContent(FormStatusBox, "暫存草稿");
        ApprovePathBox.Text = "";
        PropertiesBox.Text = "";
        ApproveContentBox.Text = "";
        PdfFileNameText.Text = "尚未選擇 PDF 檔案。";
        GenericFormFormStatusText.Text = "";
        DeleteFormButton.IsEnabled = false;

        _suppressFormGridSelection = true;
        FormGrid.SelectedItem = null;
        _suppressFormGridSelection = false;
    }

    private void BrowsePdfButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PDF 檔案|*.pdf|所有檔案|*.*" };
        if (dialog.ShowDialog() != true) return;

        try
        {
            _pdfBytes = File.ReadAllBytes(dialog.FileName);
            _pdfFileName = Path.GetFileName(dialog.FileName);
            PdfFileNameText.Text = $"已選擇檔案：{_pdfFileName}（{_pdfBytes.Length:N0} bytes，儲存後生效）";
        }
        catch (IOException ex)
        {
            GenericFormFormStatusText.Text = $"讀取檔案失敗：{ex.Message}";
        }
    }

    private void ViewPdfButton_Click(object sender, RoutedEventArgs e)
    {
        var bytes = _pdfBytes ?? _currentForm?.FormFileContent;
        if (bytes is null || bytes.Length == 0)
        {
            GenericFormFormStatusText.Text = "尚無 PDF 內容可檢視。";
            return;
        }

        var viewer = new PdfViewerWindow(bytes, _pdfFileName ?? _currentForm?.FormFileName)
        {
            Owner = Window.GetWindow(this),
        };
        viewer.Show();
    }

    private void SavePdfButton_Click(object sender, RoutedEventArgs e)
    {
        var bytes = _pdfBytes ?? _currentForm?.FormFileContent;
        if (bytes is null || bytes.Length == 0)
        {
            GenericFormFormStatusText.Text = "尚無 PDF 內容可另存。";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "PDF 檔案|*.pdf",
            FileName = _pdfFileName ?? _currentForm?.FormFileName ?? "form.pdf",
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            File.WriteAllBytes(dialog.FileName, bytes);
        }
        catch (IOException ex)
        {
            GenericFormFormStatusText.Text = $"儲存檔案失敗：{ex.Message}";
        }
    }

    private List<GenericFormPropertyDto> ParsePropertiesFromTextBox()
    {
        var existing = _currentForm?.listGenericFormProperties ?? new();
        var result = new List<GenericFormPropertyDto>();

        foreach (var chunk in PropertiesBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = chunk.Split('=', 2);
            if (parts.Length != 2) continue;

            var tag = parts[0].Trim();
            var value = parts[1].Trim();
            if (tag.Length == 0) continue;

            var match = existing.FirstOrDefault(p => p.Tag == tag);
            result.Add(new GenericFormPropertyDto
            {
                Id = match?.Id ?? 0,
                GenericFormCodeId = _currentForm?.Id ?? 0,
                Tag = tag,
                Value = value,
            });
        }

        return result;
    }

    private async void SaveFormButton_Click(object sender, RoutedEventArgs e)
    {
        GenericFormFormStatusText.Text = "";

        var formCode = FormCodeBox.Text.Trim();
        var formName = FormNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(formName))
        {
            GenericFormFormStatusText.Text = "表單名稱不得為空白。";
            return;
        }

        if (!await EnsureNIBankECheckClientAsync(GenericFormFormStatusText))
        {
            return;
        }

        var status = GetComboContent(FormStatusBox) ?? "暫存草稿";
        var approveContent = ApproveContentBox.Text.Trim();
        var agentCode = NIBankECheckClient?.UserName ?? "";

        var approveLogs = new List<GenericFormApproveLogDto>(_currentForm?.listGenericFormApproveLogs ?? new());
        if (approveContent.Length > 0)
        {
            approveLogs.Add(new GenericFormApproveLogDto
            {
                Id = 0,
                GenericFormCodeId = _currentForm?.Id ?? 0,
                ApproveStep = status,
                ApproverCode = agentCode,
                ApproverName = agentCode,
                Status = status,
                ApproveContent = approveContent,
                ApproveDateTime = DateTimeOffset.Now,
            });
        }

        SaveFormButton.IsEnabled = false;
        try
        {
            HttpResponseMessage response;

            if (_currentForm is null)
            {
                var request = new GenericFormCodeDto
                {
                    FormCode = formCode,
                    FormName = formName,
                    AgentCode = agentCode,
                    Status = status,
                    ApprovePath = ApprovePathBox.Text.Trim(),
                    FormFileContent = _pdfBytes,
                    FormFileName = _pdfFileName,
                    listGenericFormProperties = ParsePropertiesFromTextBox(),
                    listGenericFormApproveLogs = approveLogs,
                };
                response = await CallNIBankECheckWithAutoRefreshAsync(
                    () => NIBankECheckClient!.PostAsJsonAsync("api/GenericFormCodes/PostGenericForm", request),
                    GenericFormFormStatusText);
            }
            else
            {
                var request = new GenericFormCodeDto
                {
                    Id = _currentForm.Id,
                    FormCode = formCode,
                    FormName = formName,
                    AgentCode = _currentForm.AgentCode,
                    Status = status,
                    ApprovePath = ApprovePathBox.Text.Trim(),
                    FormFileContent = _pdfBytes ?? _currentForm.FormFileContent,
                    FormFileName = _pdfFileName ?? _currentForm.FormFileName,
                    CreateDateTime = _currentForm.CreateDateTime,
                    CreateUserID = _currentForm.CreateUserID,
                    listGenericFormProperties = ParsePropertiesFromTextBox(),
                    listGenericFormApproveLogs = approveLogs,
                    RowRevision = _currentForm.RowRevision,
                };
                response = await CallNIBankECheckWithAutoRefreshAsync(
                    () => NIBankECheckClient!.PutAsJsonAsync($"api/GenericFormCodes/PutGenericForm/{_currentForm.Id}", request),
                    GenericFormFormStatusText);
            }

            using (response)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                {
                    GenericFormFormStatusText.Text = "儲存失敗：資料已被其他使用者修改（並發衝突），請重新整理後再試。";
                    return;
                }

                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        return;
                    }
                    var rawBody = await response.Content.ReadAsStringAsync();
                    GenericFormFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}：{rawBody}";
                    return;
                }

                ResetFormEditor();
                await LoadFormsAsync();
            }
        }
        catch (HttpRequestException ex)
        {
            GenericFormFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            GenericFormFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            SaveFormButton.IsEnabled = true;
        }
    }

    private async void DeleteFormButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentForm is null) return;

        var confirm = MessageBox.Show($"確定要刪除表單「{_currentForm.FormCode}」（Id={_currentForm.Id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        if (!await EnsureNIBankECheckClientAsync(GenericFormFormStatusText))
        {
            return;
        }

        DeleteFormButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.DeleteAsync($"api/GenericFormCodes/DeleteGenericForm/{_currentForm.Id}"),
                GenericFormFormStatusText);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return;
                }
                var rawBody = await response.Content.ReadAsStringAsync();
                GenericFormFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}：{rawBody}";
                return;
            }

            ResetFormEditor();
            await LoadFormsAsync();
        }
        catch (HttpRequestException ex)
        {
            GenericFormFormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            GenericFormFormStatusText.Text = "要求逾時。";
        }
        finally
        {
            DeleteFormButton.IsEnabled = true;
        }
    }

    private static string? GetComboContent(ComboBox box) => (box.SelectedItem as ComboBoxItem)?.Content as string;

    private static void SetComboByContent(ComboBox box, string? content)
    {
        foreach (var obj in box.Items)
        {
            if (obj is ComboBoxItem { } item && (item.Content as string) == content)
            {
                box.SelectedItem = item;
                return;
            }
        }
        box.SelectedIndex = -1;
    }

    // ---- InGoingBankCredential / OutGoingBankCredential handlers (ported from NIBankECheckPane.xaml.cs;
    // POST/GET api/InGoing|OutGoing/SetBankCredential|GetBankCredential, routed through NIBankECheckClient).
    // ----

    private void InGoingCredentialType_Checked(object sender, RoutedEventArgs e)
    {
        if (InGoingCredentialAPanel is null || InGoingCredentialBPanel is null) return;

        InGoingCredentialAPanel.Visibility = InGoingCredentialTypeARadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        InGoingCredentialBPanel.Visibility = InGoingCredentialTypeBRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BrowseInGoingPfxButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PFX 憑證檔案|*.pfx;*.p12|所有檔案|*.*" };
        if (dialog.ShowDialog() != true) return;

        try
        {
            _inGoingPfxBytes = File.ReadAllBytes(dialog.FileName);
            _inGoingPfxFileName = Path.GetFileName(dialog.FileName);
            InGoingPfxFileNameText.Text = $"已選擇檔案：{_inGoingPfxFileName}（{_inGoingPfxBytes.Length:N0} bytes，設定後生效）";
            InGoingPfxDetailsText.Text = "尚未驗證。";
        }
        catch (IOException ex)
        {
            InGoingCredentialStatusText.Text = $"讀取檔案失敗：{ex.Message}";
        }
    }

    private void CopyInGoingPfxDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InGoingPfxDetailsText.Text)) Clipboard.SetText(InGoingPfxDetailsText.Text);
    }

    private void CopyInGoingCertDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InGoingCertDetailsText.Text)) Clipboard.SetText(InGoingCertDetailsText.Text);
    }

    private void CopyInGoingCurrentCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InGoingCurrentCredentialText.Text)) Clipboard.SetText(InGoingCurrentCredentialText.Text);
    }

    private void CopyOutGoingPfxDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutGoingPfxDetailsText.Text)) Clipboard.SetText(OutGoingPfxDetailsText.Text);
    }

    private void CopyOutGoingCertDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutGoingCertDetailsText.Text)) Clipboard.SetText(OutGoingCertDetailsText.Text);
    }

    private void CopyOutGoingCurrentCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutGoingCurrentCredentialText.Text)) Clipboard.SetText(OutGoingCurrentCredentialText.Text);
    }

    private void ValidateInGoingPfxButton_Click(object sender, RoutedEventArgs e)
    {
        if (_inGoingPfxBytes is null || _inGoingPfxBytes.Length == 0)
        {
            InGoingPfxDetailsText.Text = "請先選擇 PFX 檔案。";
            return;
        }

        try
        {
            InGoingPfxDetailsText.Text = DescribePfxCertificate(_inGoingPfxBytes, InGoingPfxPasswordInput.Password);
        }
        catch (CryptographicException ex)
        {
            InGoingPfxDetailsText.Text = $"驗證失敗（密碼錯誤或檔案損毀）：{ex.Message}";
        }
        catch (Exception ex)
        {
            InGoingPfxDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    private async void SetInGoingCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingCredentialStatusText.Text = "";

        var detached = InGoingDetachedCheckBox.IsChecked == true;
        var digestOid = ((ComboBoxItem)InGoingDigestOidCombo.SelectedItem).Tag as string ?? "2.16.840.1.101.3.4.2.1";

        var request = new BankCredential();

        if (InGoingCredentialTypeARadio.IsChecked == true)
        {
            if (_inGoingPfxBytes is null || _inGoingPfxBytes.Length == 0)
            {
                InGoingCredentialStatusText.Text = "請先選擇 PFX 檔案。";
                return;
            }

            request.bankCredentialA = new BankCredentialA
            {
                pfxBytes = _inGoingPfxBytes,
                pfxPassword = InGoingPfxPasswordInput.Password,
                detached = detached,
                digestOid = digestOid,
            };
        }
        else
        {
            var thumbprint = InGoingCertThumbprintBox.Text.Trim();
            if (string.IsNullOrEmpty(thumbprint))
            {
                InGoingCredentialStatusText.Text = "請輸入憑證指紋。";
                return;
            }

            request.bankCredentialB = new BankCredentialB
            {
                certThumbprint = thumbprint,
                storeName = Enum.Parse<StoreName>(((ComboBoxItem)InGoingStoreNameCombo.SelectedItem).Content!.ToString()!),
                storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)InGoingStoreLocationCombo.SelectedItem).Content!.ToString()!),
                detached = detached,
                digestOid = digestOid,
            };
        }

        if (!await EnsureNIBankECheckClientAsync(InGoingCredentialStatusText))
        {
            return;
        }

        InGoingSetCredentialButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InGoing/SetBankCredential", request),
                InGoingCredentialStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            InGoingCredentialStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            InGoingCredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingCredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InGoingCredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            InGoingSetCredentialButton.IsEnabled = true;
        }
    }

    private async void GetInGoingCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingCredentialStatusText.Text = "查詢中...";

        if (!await EnsureNIBankECheckClientAsync(InGoingCredentialStatusText))
        {
            return;
        }

        InGoingGetCredentialButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/InGoing/GetBankCredential"),
                InGoingCredentialStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<BankCredential>(rawBody, JsonOptions);
            InGoingCredentialStatusText.Text = "查詢成功。";
            InGoingCurrentCredentialText.Text = DescribeBankCredential(result);
        }
        catch (HttpRequestException ex)
        {
            InGoingCredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingCredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InGoingCredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            InGoingGetCredentialButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (same API as
    /// NIBankECheckPane.PromptForSigningCertificateThumbprint), but unlike that helper this one does NOT
    /// filter to private-key-bearing certificates: the store/location combo above can point at Root,
    /// CertificateAuthority, TrustedPeople, etc., where a cert legitimately has no private key, and this
    /// picker is only for referencing/identifying a cert (SetBankCredential), not for signing with it.
    /// Opens whichever store/location is currently selected in InGoingStoreNameCombo/
    /// InGoingStoreLocationCombo, and on a selection fills InGoingCertThumbprintBox - the same field the
    /// user would otherwise have to type the thumbprint into by hand.
    /// </summary>
    private void SelectInGoingCertButton_Click(object sender, RoutedEventArgs e)
    {
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)InGoingStoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)InGoingStoreLocationCombo.SelectedItem).Content!.ToString()!);

        try
        {
            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

            if (store.Certificates.Count == 0)
            {
                MessageBox.Show($"{storeLocation}\\{storeName} 中沒有任何憑證。",
                    "找不到憑證", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selected = X509Certificate2UI.SelectFromCollection(
                store.Certificates, "選擇憑證",
                $"請從 {storeLocation}\\{storeName} 選擇要作為「提示銀行憑證」的憑證：",
                X509SelectionFlag.SingleSelection);

            if (selected.Count == 0) return;

            InGoingCertThumbprintBox.Text = selected[0].Thumbprint;
        }
        catch (CryptographicException ex)
        {
            MessageBox.Show($"開啟憑證存放區失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ValidateInGoingCertButton_Click(object sender, RoutedEventArgs e)
    {
        var thumbprint = InGoingCertThumbprintBox.Text.Trim();
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)InGoingStoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)InGoingStoreLocationCombo.SelectedItem).Content!.ToString()!);

        try
        {
            InGoingCertDetailsText.Text = DescribeStoreCertificate(thumbprint, storeName, storeLocation);
        }
        catch (CryptographicException ex)
        {
            InGoingCertDetailsText.Text = $"開啟憑證存放區失敗：{ex.Message}";
        }
        catch (Exception ex)
        {
            InGoingCertDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (same API as
    /// NIBankECheckPane.PromptForSigningCertificateThumbprint), but unlike that helper this one does NOT
    /// filter to private-key-bearing certificates: the store/location combo above can point at Root,
    /// CertificateAuthority, TrustedPeople, etc., where a cert legitimately has no private key, and this
    /// picker is only for referencing/identifying a cert (SetBankCredential), not for signing with it.
    /// Opens whichever store/location is currently selected in OutGoingStoreNameCombo/
    /// OutGoingStoreLocationCombo, and on a selection fills OutGoingCertThumbprintBox - the same field the
    /// user would otherwise have to type the thumbprint into by hand.
    /// </summary>
    private void SelectOutGoingCertButton_Click(object sender, RoutedEventArgs e)
    {
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)OutGoingStoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)OutGoingStoreLocationCombo.SelectedItem).Content!.ToString()!);

        try
        {
            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

            if (store.Certificates.Count == 0)
            {
                MessageBox.Show($"{storeLocation}\\{storeName} 中沒有任何憑證。",
                    "找不到憑證", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selected = X509Certificate2UI.SelectFromCollection(
                store.Certificates, "選擇憑證",
                $"請從 {storeLocation}\\{storeName} 選擇要作為「提回銀行憑證」的憑證：",
                X509SelectionFlag.SingleSelection);

            if (selected.Count == 0) return;

            OutGoingCertThumbprintBox.Text = selected[0].Thumbprint;
        }
        catch (CryptographicException ex)
        {
            MessageBox.Show($"開啟憑證存放區失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ValidateOutGoingCertButton_Click(object sender, RoutedEventArgs e)
    {
        var thumbprint = OutGoingCertThumbprintBox.Text.Trim();
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)OutGoingStoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)OutGoingStoreLocationCombo.SelectedItem).Content!.ToString()!);

        try
        {
            OutGoingCertDetailsText.Text = DescribeStoreCertificate(thumbprint, storeName, storeLocation);
        }
        catch (CryptographicException ex)
        {
            OutGoingCertDetailsText.Text = $"開啟憑證存放區失敗：{ex.Message}";
        }
        catch (Exception ex)
        {
            OutGoingCertDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    private void OutGoingCredentialType_Checked(object sender, RoutedEventArgs e)
    {
        if (OutGoingCredentialAPanel is null || OutGoingCredentialBPanel is null) return;

        OutGoingCredentialAPanel.Visibility = OutGoingCredentialTypeARadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        OutGoingCredentialBPanel.Visibility = OutGoingCredentialTypeBRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BrowseOutGoingPfxButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PFX 憑證檔案|*.pfx;*.p12|所有檔案|*.*" };
        if (dialog.ShowDialog() != true) return;

        try
        {
            _outGoingPfxBytes = File.ReadAllBytes(dialog.FileName);
            _outGoingPfxFileName = Path.GetFileName(dialog.FileName);
            OutGoingPfxFileNameText.Text = $"已選擇檔案：{_outGoingPfxFileName}（{_outGoingPfxBytes.Length:N0} bytes，設定後生效）";
            OutGoingPfxDetailsText.Text = "尚未驗證。";
        }
        catch (IOException ex)
        {
            OutGoingCredentialStatusText.Text = $"讀取檔案失敗：{ex.Message}";
        }
    }

    private void ValidateOutGoingPfxButton_Click(object sender, RoutedEventArgs e)
    {
        if (_outGoingPfxBytes is null || _outGoingPfxBytes.Length == 0)
        {
            OutGoingPfxDetailsText.Text = "請先選擇 PFX 檔案。";
            return;
        }

        try
        {
            OutGoingPfxDetailsText.Text = DescribePfxCertificate(_outGoingPfxBytes, OutGoingPfxPasswordInput.Password);
        }
        catch (CryptographicException ex)
        {
            OutGoingPfxDetailsText.Text = $"驗證失敗（密碼錯誤或檔案損毀）：{ex.Message}";
        }
        catch (Exception ex)
        {
            OutGoingPfxDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    private async void SetOutGoingCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingCredentialStatusText.Text = "";

        var detached = OutGoingDetachedCheckBox.IsChecked == true;
        var digestOid = ((ComboBoxItem)OutGoingDigestOidCombo.SelectedItem).Tag as string ?? "2.16.840.1.101.3.4.2.1";

        var request = new BankCredential();

        if (OutGoingCredentialTypeARadio.IsChecked == true)
        {
            if (_outGoingPfxBytes is null || _outGoingPfxBytes.Length == 0)
            {
                OutGoingCredentialStatusText.Text = "請先選擇 PFX 檔案。";
                return;
            }

            request.bankCredentialA = new BankCredentialA
            {
                pfxBytes = _outGoingPfxBytes,
                pfxPassword = OutGoingPfxPasswordInput.Password,
                detached = detached,
                digestOid = digestOid,
            };
        }
        else
        {
            var thumbprint = OutGoingCertThumbprintBox.Text.Trim();
            if (string.IsNullOrEmpty(thumbprint))
            {
                OutGoingCredentialStatusText.Text = "請輸入憑證指紋。";
                return;
            }

            request.bankCredentialB = new BankCredentialB
            {
                certThumbprint = thumbprint,
                storeName = Enum.Parse<StoreName>(((ComboBoxItem)OutGoingStoreNameCombo.SelectedItem).Content!.ToString()!),
                storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)OutGoingStoreLocationCombo.SelectedItem).Content!.ToString()!),
                detached = detached,
                digestOid = digestOid,
            };
        }

        if (!await EnsureNIBankECheckClientAsync(OutGoingCredentialStatusText))
        {
            return;
        }

        OutGoingSetCredentialButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SetBankCredential", request),
                OutGoingCredentialStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            OutGoingCredentialStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            OutGoingCredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingCredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutGoingCredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            OutGoingSetCredentialButton.IsEnabled = true;
        }
    }

    private async void GetOutGoingCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingCredentialStatusText.Text = "查詢中...";

        if (!await EnsureNIBankECheckClientAsync(OutGoingCredentialStatusText))
        {
            return;
        }

        OutGoingGetCredentialButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/OutGoing/GetBankCredential"),
                OutGoingCredentialStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<BankCredential>(rawBody, JsonOptions);
            OutGoingCredentialStatusText.Text = "查詢成功。";
            OutGoingCurrentCredentialText.Text = DescribeBankCredential(result);
        }
        catch (HttpRequestException ex)
        {
            OutGoingCredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingCredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutGoingCredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            OutGoingGetCredentialButton.IsEnabled = true;
        }
    }

    // ---- Shared certificate-description helpers (ported from NIBankECheckPane.xaml.cs; used by both the
    // BankCredential and ProtectedHeader panels) ----

    private static string DescribeBankCredential(BankCredential? credential)
    {
        if (credential is null || (credential.bankCredentialA is null && credential.bankCredentialB is null))
        {
            return "尚未設定任何憑證。";
        }

        if (credential.bankCredentialA is { } a)
        {
            var summary = "類型：PFX 憑證檔（A）\n"
                + $"PFX 內容：{(a.pfxBytes?.Length ?? 0):N0} bytes（已設定，未顯示內容）\n"
                + $"密碼：{(string.IsNullOrEmpty(a.pfxPassword) ? "（未設定）" : "已設定，未顯示明碼")}\n"
                + $"Detached：{a.detached}\n"
                + $"Digest OID：{a.digestOid}";

            if (a.pfxBytes is { Length: > 0 })
            {
                try
                {
                    summary += "\n\n" + DescribePfxCertificate(a.pfxBytes, a.pfxPassword);
                }
                catch (CryptographicException ex)
                {
                    summary += $"\n\n（無法開啟伺服器目前儲存的 PFX：{ex.Message}）";
                }
            }

            return summary;
        }

        var b = credential.bankCredentialB!;
        var summaryB = "類型：憑證存放區（B）\n"
            + $"憑證指紋：{b.certThumbprint}\n"
            + $"存放區名稱：{b.storeName}\n"
            + $"存放區位置：{b.storeLocation}\n"
            + $"Detached：{b.detached}\n"
            + $"Digest OID：{b.digestOid}";

        try
        {
            summaryB += "\n\n" + DescribeStoreCertificate(b.certThumbprint, b.storeName, b.storeLocation);
        }
        catch (CryptographicException ex)
        {
            summaryB += $"\n\n（無法開啟憑證存放區：{ex.Message}）";
        }

        return summaryB;
    }

    private static string DescribeStoreCertificate(string? thumbprint, StoreName storeName, StoreLocation storeLocation)
    {
        if (string.IsNullOrWhiteSpace(thumbprint))
        {
            return "尚未輸入憑證指紋。";
        }

        using var store = new X509Store(storeName, storeLocation);
        store.Open(OpenFlags.ReadOnly);

        var matches = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint.Trim(), validOnly: false);
        try
        {
            if (matches.Count == 0)
            {
                return $"在 {storeLocation}\\{storeName} 找不到指紋為 {thumbprint} 的憑證"
                    + "（此查詢只會在執行本 WPF 程式的這台機器上尋找 - 若伺服器與用戶端不是同一台機器，"
                    + "找不到不代表伺服器端也沒有這張憑證）。";
            }

            var cert = matches[0];
            var now = DateTime.Now;
            var validity = now < cert.NotBefore ? "尚未生效"
                : now > cert.NotAfter ? "已過期"
                : "有效";

            var prefix = matches.Count > 1
                ? $"（注意：此指紋在存放區中找到 {matches.Count} 筆相符憑證，以下顯示第一筆）\n"
                : "";

            return prefix
                + "主體（Subject）：" + cert.Subject + "\n"
                + "發行者（Issuer）：" + cert.Issuer + "\n"
                + "指紋（Thumbprint）：" + cert.Thumbprint + "\n"
                + "序號（Serial Number）：" + cert.SerialNumber + "\n"
                + $"生效日期：{cert.NotBefore:yyyy-MM-dd HH:mm:ss}\n"
                + $"到期日期：{cert.NotAfter:yyyy-MM-dd HH:mm:ss}\n"
                + $"含私鑰：{cert.HasPrivateKey}\n"
                + $"目前狀態：{validity}（以目前時間 {now:yyyy-MM-dd HH:mm:ss} 比對）";
        }
        finally
        {
            foreach (var match in matches)
            {
                match.Dispose();
            }
        }
    }

    private static string DescribePfxCertificate(byte[] pfxBytes, string? password)
    {
        using var cert = new X509Certificate2(pfxBytes, password, X509KeyStorageFlags.EphemeralKeySet);

        var now = DateTime.Now;
        var validity = now < cert.NotBefore ? "尚未生效"
            : now > cert.NotAfter ? "已過期"
            : "有效";

        return "主體（Subject）：" + cert.Subject + "\n"
            + "發行者（Issuer）：" + cert.Issuer + "\n"
            + "指紋（Thumbprint）：" + cert.Thumbprint + "\n"
            + "序號（Serial Number）：" + cert.SerialNumber + "\n"
            + $"生效日期：{cert.NotBefore:yyyy-MM-dd HH:mm:ss}\n"
            + $"到期日期：{cert.NotAfter:yyyy-MM-dd HH:mm:ss}\n"
            + $"含私鑰：{cert.HasPrivateKey}\n"
            + $"目前狀態：{validity}（以目前時間 {now:yyyy-MM-dd HH:mm:ss} 比對）";
    }

    // ---------------------------------------------------------------------------------------------------
    // InGoingProtectedHeader / OutGoingProtectedHeader - ported from NIBankECheckPane's own
    // "InGoingProtectedHeader"/"OutGoingProtectedHeader" panels; routed through
    // NIBankECheckClient/EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync like the other
    // ported NIBankECheck panels above. ----

    private void ResetInGoingProtectedHeaderTimeStampButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingProtectedHeaderTimeStampBox.Text = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
    }

    private void ResetOutGoingProtectedHeaderTimeStampButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingProtectedHeaderTimeStampBox.Text = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
    }

    private async void SetInGoingProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingProtectedHeaderStatusText.Text = "";

        if (!int.TryParse(InGoingProtectedHeaderTimeStampBox.Text.Trim(), out var timeStamp))
        {
            InGoingProtectedHeaderStatusText.Text = "timeStamp 必須是整數（Unix 時間戳）。";
            return;
        }

        var request = new ProtectedHeader
        {
            typ = InGoingProtectedHeaderTypBox.Text.Trim(),
            cty = InGoingProtectedHeaderCtyBox.Text.Trim(),
            alg = InGoingProtectedHeaderAlgBox.Text.Trim(),
            timeStamp = timeStamp,
            kid = string.IsNullOrWhiteSpace(InGoingProtectedHeaderKidBox.Text) ? null : InGoingProtectedHeaderKidBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(InGoingProtectedHeaderStatusText))
        {
            return;
        }

        InGoingSetProtectedHeaderButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InGoing/SetBankProtectedHeader", request),
                InGoingProtectedHeaderStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            InGoingProtectedHeaderStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            InGoingProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InGoingProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            InGoingSetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private async void GetInGoingProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        InGoingProtectedHeaderStatusText.Text = "查詢中...";

        if (!await EnsureNIBankECheckClientAsync(InGoingProtectedHeaderStatusText))
        {
            return;
        }

        InGoingGetProtectedHeaderButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/InGoing/GetBankProtectedHeader"),
                InGoingProtectedHeaderStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            // As with GetBankCredential, treat an empty body or literal "null" as "nothing set yet" without
            // handing it to the JSON parser.
            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<ProtectedHeader>(rawBody, JsonOptions);
            InGoingProtectedHeaderStatusText.Text = "查詢成功。";
            InGoingCurrentProtectedHeaderText.Text = DescribeProtectedHeader(result);
        }
        catch (HttpRequestException ex)
        {
            InGoingProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InGoingProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InGoingProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            InGoingGetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private void CopyInGoingCurrentProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InGoingCurrentProtectedHeaderText.Text)) Clipboard.SetText(InGoingCurrentProtectedHeaderText.Text);
    }

    private async void SetOutGoingProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingProtectedHeaderStatusText.Text = "";

        if (!int.TryParse(OutGoingProtectedHeaderTimeStampBox.Text.Trim(), out var timeStamp))
        {
            OutGoingProtectedHeaderStatusText.Text = "timeStamp 必須是整數（Unix 時間戳）。";
            return;
        }

        var request = new ProtectedHeader
        {
            typ = OutGoingProtectedHeaderTypBox.Text.Trim(),
            cty = OutGoingProtectedHeaderCtyBox.Text.Trim(),
            alg = OutGoingProtectedHeaderAlgBox.Text.Trim(),
            timeStamp = timeStamp,
            kid = string.IsNullOrWhiteSpace(OutGoingProtectedHeaderKidBox.Text) ? null : OutGoingProtectedHeaderKidBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(OutGoingProtectedHeaderStatusText))
        {
            return;
        }

        OutGoingSetProtectedHeaderButton.IsEnabled = false;
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SetBankProtectedHeader", request),
                OutGoingProtectedHeaderStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            OutGoingProtectedHeaderStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            OutGoingProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutGoingProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            OutGoingSetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private async void GetOutGoingProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        OutGoingProtectedHeaderStatusText.Text = "查詢中...";

        if (!await EnsureNIBankECheckClientAsync(OutGoingProtectedHeaderStatusText))
        {
            return;
        }

        OutGoingGetProtectedHeaderButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.GetAsync("api/OutGoing/GetBankProtectedHeader"),
                OutGoingProtectedHeaderStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<ProtectedHeader>(rawBody, JsonOptions);
            OutGoingProtectedHeaderStatusText.Text = "查詢成功。";
            OutGoingCurrentProtectedHeaderText.Text = DescribeProtectedHeader(result);
        }
        catch (HttpRequestException ex)
        {
            OutGoingProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutGoingProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutGoingProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            OutGoingGetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private void CopyOutGoingCurrentProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutGoingCurrentProtectedHeaderText.Text)) Clipboard.SetText(OutGoingCurrentProtectedHeaderText.Text);
    }

    /// <summary>Formats a ProtectedHeader for display. Shared by both the InGoing and OutGoing panels above.</summary>
    private static string DescribeProtectedHeader(ProtectedHeader? header)
    {
        if (header is null)
        {
            return "尚未設定任何受保護標頭。";
        }

        var unixTime = DateTimeOffset.FromUnixTimeSeconds(header.timeStamp).ToLocalTime();
        return "typ：" + header.typ + "\n"
            + "cty：" + header.cty + "\n"
            + "alg：" + header.alg + "\n"
            + $"timeStamp：{header.timeStamp}（{unixTime:yyyy-MM-dd HH:mm:ss} 本機時間）\n"
            + "kid：" + (header.kid ?? "(未設定)");
    }

    // ---------------------------------------------------------------------------------------------------
    // API8.0 帳號戶名查詢 - ported from NIBankECheckPane's own "API8.0 帳號戶名查詢" panel; routed through
    // NIBankECheckClient/EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync like the other
    // ported NIBankECheck panels above. As in the source, this panel deliberately has no client-side
    // response model - the raw JSON the server returns is pretty-printed and shown as-is. ----

    private async void Api8SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        var request = new HoldersCheckUserUnsignedData
        {
            payeeBkCod = Api8PayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = Api8PayeeAcctInfoBox.Text.Trim(),
            payeeNo = Api8PayeeNoBox.Text.Trim(),
            payeeIdNo = Api8PayeeIdNoBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(Api8StatusText))
        {
            return;
        }

        Api8SubmitButton.IsEnabled = false;
        Api8StatusText.Text = "送出中...";
        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/OutGoing/SendEnquery", request),
                Api8StatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
            {
                Api8StatusText.Text = response.IsSuccessStatusCode
                    ? "送出成功。"
                    : $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
            }
            // Show the body either way - even a non-2xx response may carry a JSON rCode/rCodeDesc payload
            // worth seeing, not just a bare status line.
            Api8ResponseText.Text = PrettyPrintJson(rawBody);
        }
        catch (HttpRequestException ex)
        {
            Api8StatusText.Text = $"連線失敗：{ex.Message}";
            Api8ResponseText.Text = "";
        }
        catch (TaskCanceledException)
        {
            Api8StatusText.Text = "要求逾時。";
            Api8ResponseText.Text = "";
        }
        finally
        {
            Api8SubmitButton.IsEnabled = true;
        }
    }

    private void CopyApi8ResponseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Api8ResponseText.Text)) Clipboard.SetText(Api8ResponseText.Text);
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
    // ported NIBankECheck panels above. PromptForSigningCertificateThumbprint (the native cert-picker
    // dialog) and PrettyPrintJson are NOT duplicated here - they're reused from NIBankECheckPane
    // (PromptForSigningCertificateThumbprint is internal static precisely so other panes can call it) and
    // from this file's own already-ported API8.0 panel, respectively. ----

    private async void ClientSignSubmitButton_Click(object sender, RoutedEventArgs e)
    {
        ClientSignStatusText.Text = "";
        ClientSignBase64Text.Text = "尚未送出。";
        ClientSignPkcs7Text.Text = "尚未簽章。";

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

            ClientSignStatusText.Text = "請選擇簽章憑證...";
            var thumbprint = NIBankECheckPane.PromptForSigningCertificateThumbprint();
            if (thumbprint is null)
            {
                ClientSignStatusText.Text = "已取消：未選擇憑證。";
                return;
            }

            var detached = ClientSignDetachedCheckBox.IsChecked == true;
            var digestOid = (ClientSignDigestOidCombo.SelectedItem as ComboBoxItem)?.Tag as string
                             ?? "2.16.840.1.101.3.4.2.1";

            ClientSignStatusText.Text = "簽章中...";
            var pkcs7Base64 = await Task.Run(() => NIECheckCommon.Common.BouncyCastlePkcs7Signer.SignBase64WithCertificateFromStore(
                base64, thumbprint, StoreName.My, StoreLocation.CurrentUser, detached, digestOid));

            ClientSignPkcs7Text.Text = pkcs7Base64;
            ClientSignStatusText.Text = "簽章成功。";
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
            ClientSignStatusText.Text = $"簽章失敗（憑證或私鑰問題）：{ex.Message}";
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
    /// OutGoingController.cs - same endpoint the standalone Api8SubmitButton_Click above calls), keyed on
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

    /// <summary>Calls POST /api/InCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to InGoingQueryResultsGrid. Like CheckAccountInfoDBsController.QueryCheckLocal,
    /// InCheckDBExsController.QueryCheckLocal swallows exceptions and returns Ok(emptyList) either way, so
    /// "0 筆" here can mean either "no matches" or a server-side error.</summary>
    private async Task SearchInGoingAsync()
    {
        InGoingQueryStatusText.Text = "查詢中...";
        InGoingQueryResultsGrid.ItemsSource = null;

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

    /// <summary>Calls POST /api/OutCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to OutGoingQueryResultsGrid. Same caveat as SearchInGoingAsync regarding "0 筆".</summary>
    private async Task SearchOutGoingAsync()
    {
        OutGoingQueryStatusText.Text = "查詢中...";
        OutGoingQueryResultsGrid.ItemsSource = null;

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
            var tempPath = Path.Combine(Path.GetTempPath(), $"ApiTestClient_{Guid.NewGuid():N}_{fileName}");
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
            var tempPath = Path.Combine(Path.GetTempPath(), $"ApiTestClient_{Guid.NewGuid():N}_{fileName}");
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

    /// <summary>Calls POST /api/InCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to PayeeActionResultsGrid - identical query/binding to SearchInGoingAsync above, just
    /// targeting this panel's own filter boxes/grid/status text.</summary>
    private async Task SearchPayeeActionAsync()
    {
        PayeeActionStatusText.Text = "查詢中...";
        PayeeActionResultsGrid.ItemsSource = null;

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
            "背書轉讓" => new EndorsementWindow(row, NIBankECheckClient!),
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

    /// <summary>Calls POST /api/OutCheckDBExs/QueryCheckLocal and binds the results (wrapped as
    /// CheckDBExRow) to DrawerActionResultsGrid - identical query/binding to SearchOutGoingAsync above,
    /// just targeting this panel's own filter boxes/grid/status text.</summary>
    private async Task SearchDrawerActionAsync()
    {
        DrawerActionStatusText.Text = "查詢中...";
        DrawerActionResultsGrid.ItemsSource = null;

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

    // ---------------------------------------------------------------------------------------------------
    // Ingoing Msg Query / Outgoing Msg Query - ported from NIBankECheckPane's own "Ingoing Msg Query"/
    // "Outgoing Msg Query" panels; routed through NIBankECheckClient/EnsureNIBankECheckClientAsync/
    // CallNIBankECheckWithAutoRefreshAsync like the other ported NIBankECheck panels above.
    // MsgQueryDetailScrollViewer_PreviewMouseWheel is shared by both panels' RowDetailsTemplates (ported
    // once here). ----

    /// <summary>Shared PreviewMouseWheel handler for the Ingoing/Outgoing Msg Query RowDetailsTemplate's
    /// own inner ScrollViewer - see NIBankECheckPane.xaml.cs's own copy of this method for the full
    /// rationale (RadGridView's outer ScrollViewer otherwise intercepts the wheel before the nested one
    /// ever sees it).</summary>
    private void MsgQueryDetailScrollViewer_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer) return;

        if (e.Delta > 0 && scrollViewer.VerticalOffset <= 0) return;
        if (e.Delta < 0 && scrollViewer.VerticalOffset >= scrollViewer.ScrollableHeight) return;

        scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - e.Delta);
        e.Handled = true;
    }

    private void InMsgQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        InMsgQueryReqBegPicker.SelectedDate = null;
        InMsgQueryReqEndPicker.SelectedDate = null;
        InMsgQueryRepBegPicker.SelectedDate = null;
        InMsgQueryRepEndPicker.SelectedDate = null;
        InMsgQuerySourceIDBox.Text = "";
        InMsgQueryDestIDBox.Text = "";
        InMsgQueryMsgCodeBox.Text = "";
        InMsgQueryJsonRequestBox.Text = "";
        InMsgQueryJsonReplyBox.Text = "";
    }

    private void CopyInMsgQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(InMsgQueryStatusText.Text)) Clipboard.SetText(InMsgQueryStatusText.Text);
    }

    private async void InMsgQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchInMsgQueryAsync();

    /// <summary>Calls POST /api/SignedDataMsgDBsIn/QuerySignedDataMsgDB and binds the returned
    /// List&lt;SignedDataMsgDB&gt; straight to InMsgQueryResultsGrid (no wrapper row type needed - the two
    /// large JSON blobs are shown via RowDetailsTemplate instead of grid columns).</summary>
    private async Task SearchInMsgQueryAsync()
    {
        InMsgQueryStatusText.Text = "查詢中...";
        InMsgQueryResultsGrid.ItemsSource = null;

        // RequestDateTimeBegin/ReplyDateTimeBegin are taken as-picked (midnight of that day), but the
        // *End dates are pushed to the very end of that day - SignedDataMsgDBQuery's End fields are real
        // DateTime? values compared with <=, not the yyyyMMdd-string dates used elsewhere in this pane, so
        // leaving an End date at midnight would silently exclude every record from later that same day.
        var request = new NIECheckCommon.Models.SignedDataMsgDBQuery
        {
            RequestDateTimeBegin = InMsgQueryReqBegPicker.SelectedDate,
            RequestDateTimeEnd = InMsgQueryReqEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            ReplyDateTimeBegin = InMsgQueryRepBegPicker.SelectedDate,
            ReplyDateTimeEnd = InMsgQueryRepEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            sourceID = InMsgQuerySourceIDBox.Text.Trim(),
            destID = InMsgQueryDestIDBox.Text.Trim(),
            msgCode = InMsgQueryMsgCodeBox.Text.Trim(),
            msgJsonRequest = InMsgQueryJsonRequestBox.Text.Trim(),
            msgJsonReply = InMsgQueryJsonReplyBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(InMsgQueryStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/SignedDataMsgDBsIn/QuerySignedDataMsgDB", request),
                InMsgQueryStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    InMsgQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.SignedDataMsgDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                InMsgQueryStatusText.Text = "回應內容為空。";
                return;
            }

            InMsgQueryResultsGrid.ItemsSource = result;
            InMsgQueryStatusText.Text = $"共 {result.Count} 筆訊息（點選一列可展開完整 JSON 內容）。";
        }
        catch (HttpRequestException ex)
        {
            InMsgQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            InMsgQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            InMsgQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void OutMsgQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        OutMsgQueryReqBegPicker.SelectedDate = null;
        OutMsgQueryReqEndPicker.SelectedDate = null;
        OutMsgQueryRepBegPicker.SelectedDate = null;
        OutMsgQueryRepEndPicker.SelectedDate = null;
        OutMsgQuerySourceIDBox.Text = "";
        OutMsgQueryDestIDBox.Text = "";
        OutMsgQueryMsgCodeBox.Text = "";
        OutMsgQueryJsonRequestBox.Text = "";
        OutMsgQueryJsonReplyBox.Text = "";
    }

    private void CopyOutMsgQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(OutMsgQueryStatusText.Text)) Clipboard.SetText(OutMsgQueryStatusText.Text);
    }

    private async void OutMsgQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchOutMsgQueryAsync();

    /// <summary>Calls POST /api/SignedDataMsgDBsOut/QuerySignedDataMsgDB and binds the returned
    /// List&lt;SignedDataMsgDB&gt; straight to OutMsgQueryResultsGrid - same shape as
    /// SearchInMsgQueryAsync above, just targeting the Out* controller/grid/status text.</summary>
    private async Task SearchOutMsgQueryAsync()
    {
        OutMsgQueryStatusText.Text = "查詢中...";
        OutMsgQueryResultsGrid.ItemsSource = null;

        var request = new NIECheckCommon.Models.SignedDataMsgDBQuery
        {
            RequestDateTimeBegin = OutMsgQueryReqBegPicker.SelectedDate,
            RequestDateTimeEnd = OutMsgQueryReqEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            ReplyDateTimeBegin = OutMsgQueryRepBegPicker.SelectedDate,
            ReplyDateTimeEnd = OutMsgQueryRepEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            sourceID = OutMsgQuerySourceIDBox.Text.Trim(),
            destID = OutMsgQueryDestIDBox.Text.Trim(),
            msgCode = OutMsgQueryMsgCodeBox.Text.Trim(),
            msgJsonRequest = OutMsgQueryJsonRequestBox.Text.Trim(),
            msgJsonReply = OutMsgQueryJsonReplyBox.Text.Trim(),
        };

        if (!await EnsureNIBankECheckClientAsync(OutMsgQueryStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/SignedDataMsgDBsOut/QuerySignedDataMsgDB", request),
                OutMsgQueryStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    OutMsgQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.SignedDataMsgDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                OutMsgQueryStatusText.Text = "回應內容為空。";
                return;
            }

            OutMsgQueryResultsGrid.ItemsSource = result;
            OutMsgQueryStatusText.Text = $"共 {result.Count} 筆訊息（點選一列可展開完整 JSON 內容）。";
        }
        catch (HttpRequestException ex)
        {
            OutMsgQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            OutMsgQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            OutMsgQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // 單一電子支票交易歷程查詢 (Check Transaction History Query) - ported from NIBankECheckPane's own
    // "單一電子支票交易歷程查詢" panel; routed through
    // NIBankECheckClient/EnsureNIBankECheckClientAsync/CallNIBankECheckWithAutoRefreshAsync, same pattern
    // as this file's own already-existing QryCheckInfo panel (電子支票資訊查詢) above. ----

    private void QryCheckTxHistoryClearButton_Click(object sender, RoutedEventArgs e)
    {
        QryCheckTxRoleCombo.SelectedIndex = 1;
        QryCheckTxBkCodBox.Text = "";
        QryCheckTxAcctNoBox.Text = "";
        QryCheckTxCheckNoBox.Text = "";
        QryCheckTxCheckTypeBox.Text = "61";
        QryCheckTxPayingBkCodBox.Text = "";
        QryCheckTxCheckDPicker.SelectedDate = null;
        QryCheckTxDrwrAcctNoBox.Text = "";
        QryCheckTxDateTypeCombo.SelectedIndex = 0;
        QryCheckTxSummaryText.Text = "";
        QryCheckTxListGrid.ItemsSource = null;
        QryCheckEndorsementListGrid.ItemsSource = null;
        QryCheckTxHistoryStatusText.Text = "請輸入查詢人角色／銀行代號／銀行帳號與欲查詢的支票（支票號碼／種類／付款行代號／發票日／發票人帳號，均為必填）並點選查詢。";
    }

    private void CopyQryCheckTxHistoryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(QryCheckTxHistoryStatusText.Text)) Clipboard.SetText(QryCheckTxHistoryStatusText.Text);
    }

    private async void QryCheckTxHistorySearchButton_Click(object sender, RoutedEventArgs e) => await SearchQryCheckTxHistoryAsync();

    /// <summary>Calls POST api/InGoing/QueryCheck?txType=02 on NIBankECheck through NIBankECheckClient
    /// (API 7.0 查詢支票資料內容，單一支票交易歷程). checkInfo is functionally required for txType="02", though
    /// not enforced via [Required] server-side, so it's validated client-side below before sending.
    /// Response's checkTxResult has one checkBaseInfo (shown as a text summary) plus two lists
    /// (txList/endorsementList), each bound to its own grid.</summary>
    private async Task SearchQryCheckTxHistoryAsync()
    {
        var qryBkCod = QryCheckTxBkCodBox.Text.Trim();
        var qryAcctNo = QryCheckTxAcctNoBox.Text.Trim();
        var checkNo = QryCheckTxCheckNoBox.Text.Trim();
        var checkType = QryCheckTxCheckTypeBox.Text.Trim();
        var payingBkCod = QryCheckTxPayingBkCodBox.Text.Trim();
        var checkD = QryCheckTxCheckDPicker.SelectedDate?.ToString("yyyyMMdd");
        var drwrAcctNo = QryCheckTxDrwrAcctNoBox.Text.Trim();

        if (string.IsNullOrEmpty(qryBkCod) || string.IsNullOrEmpty(qryAcctNo) ||
            string.IsNullOrEmpty(checkNo) || string.IsNullOrEmpty(checkType) ||
            string.IsNullOrEmpty(payingBkCod) || checkD is null || string.IsNullOrEmpty(drwrAcctNo))
        {
            QryCheckTxHistoryStatusText.Text = "查詢人角色／銀行代號／銀行帳號與支票號碼／種類／付款行代號／發票日／發票人帳號均為必填欄位，請先填寫後再查詢。";
            return;
        }

        QryCheckTxHistoryStatusText.Text = "查詢中...";
        QryCheckTxSummaryText.Text = "";
        QryCheckTxListGrid.ItemsSource = null;
        QryCheckEndorsementListGrid.ItemsSource = null;

        var role = (QryCheckTxRoleCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "02";
        var dateType = (QryCheckTxDateTypeCombo.SelectedItem as ComboBoxItem)?.Tag as string;

        var reqUserUnsignedData = new ECheck.Models.API07.ReqUserUnsignedData
        {
            qryRole = role,
            qryBkCod = qryBkCod,
            qryAcctNo = qryAcctNo.PadLeft(16, '0'),
            qryDateType = string.IsNullOrEmpty(dateType) ? null : dateType,
            checkInfo = new ECheck.Models.API07.ReqCheckInfo
            {
                checkNo = checkNo,
                checkType = checkType,
                payingBkCod = payingBkCod,
                checkD = checkD,
                drwrAcctNo = drwrAcctNo,
            },
        };

        if (!await EnsureNIBankECheckClientAsync(QryCheckTxHistoryStatusText))
        {
            return;
        }

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/InGoing/QueryCheck?txType=02", reqUserUnsignedData),
                QryCheckTxHistoryStatusText);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    QryCheckTxHistoryStatusText.Text = $"查詢失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
                }
                return;
            }

            var result = JsonSerializer.Deserialize<ECheck.Models.API07.TxnECheckResponse>(rawBody, JsonOptions);
            if (result is null)
            {
                QryCheckTxHistoryStatusText.Text = "回應內容為空。";
                return;
            }
            if (result.rCode != "0000")
            {
                QryCheckTxHistoryStatusText.Text = $"查詢失敗：{result.rCode} {result.rCodeDesc}";
                return;
            }

            var txResult = result.checkTxResult;
            var baseInfo = txResult?.checkBaseInfo;
            QryCheckTxSummaryText.Text = baseInfo is null
                ? "（查無支票基本資訊）"
                : $"支票號碼：{baseInfo.checkNo}\n" +
                  $"發票日：{baseInfo.checkD}\n" +
                  $"支票種類：{baseInfo.checkType}\n" +
                  $"付款行代號：{baseInfo.payingBkCod}\n" +
                  $"金額：{baseInfo.Amt} {baseInfo.currCod}\n" +
                  $"發票人帳號：{baseInfo.drwrAcctNo}\n" +
                  $"發票人戶名：{baseInfo.drwrName}\n" +
                  $"發票人地址：{baseInfo.drwrPlace}\n" +
                  $"支票狀態：{baseInfo.checkStatus}";

            QryCheckTxListGrid.ItemsSource = txResult?.txList ?? new List<ECheck.Models.API07.TxListItem>();
            QryCheckEndorsementListGrid.ItemsSource = txResult?.endorsementList ?? new List<ECheck.Models.API07.EndorsementHistory>();

            QryCheckTxHistoryStatusText.Text =
                $"交易歷程 {txResult?.txList?.Count ?? 0} 筆，背書歷程 {txResult?.endorsementList?.Count ?? 0} 筆。";
        }
        catch (HttpRequestException ex)
        {
            QryCheckTxHistoryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            QryCheckTxHistoryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            QryCheckTxHistoryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }
}
