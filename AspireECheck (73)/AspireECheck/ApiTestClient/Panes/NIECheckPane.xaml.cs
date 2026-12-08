using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using ApiTestClient.Models;
using ApiTestClient.Services;
using ApiTestClient.Windows;
using Microsoft.Win32;
using NIECheckCommon.Models.ECheckModelsG.MapEx;

namespace ApiTestClient.Panes;

public partial class NIECheckPane : UserControl, ILoggedInPane
{
    /// <summary>Raised once the (best-effort) server-side logout call has finished - MainWindow swaps back to the login view.</summary>
    public event Action? LogoutRequested;

    public AuthenticatedApiClient Client { get; }

    // NIECheck's Program.cs leaves JsonSerializerOptions.ReferenceHandler at its default (the
    // ReferenceHandler.Preserve line there is commented out, unlike NIAdminV1), so responses are plain
    // JSON arrays, not a "$id"/"$values" envelope. ReferenceHandler.Preserve is still safe to set on the
    // client side either way - it only adds handling for that envelope if present, it doesn't require it -
    // so the same JsonOptions shape as NIAdminV1Pane is reused here for consistency.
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

    /// <summary>
    /// Set once the "NIBankECheck登入" panel's LoginEx call succeeds - scoped to NIBankECheck's own base
    /// URL/token (a separate service/token domain from this pane's own NIECheck Client). Mirrors
    /// NIBankECheckPane's NIECheckClient field/pattern (the mirror-image feature). Any future feature added
    /// to this pane that needs to call NIBankECheck should reuse this client rather than opening its own
    /// HttpClient.
    /// </summary>
    public AuthenticatedApiClient? NIBankECheckClient { get; private set; }

    /// <summary>Refresh token from the most recent NIBankECheck LoginEx/RefreshToken call, kept alongside
    /// NIBankECheckClient since AuthenticatedApiClient itself only holds the access token.</summary>
    private string? _nibankecheckRefreshToken;

    /// <summary>Raw bytes of the PFX file most recently picked via BrowsePfxButton_Click, held in memory
    /// only - not persisted anywhere client-side, just sent as bankCredentialA.pfxBytes on Save.</summary>
    private byte[]? _pfxBytes;
    private string? _pfxFileName;

    public NIECheckPane(AuthenticatedApiClient client)
    {
        InitializeComponent();
        Client = client;

        HeaderText.Text = $"NIECheck — 登入身分：{client.UserName}";
        BaseUrlText.Text = client.BaseUrl;
        TokenTextBox.Text = client.Token;

        BankAliasesListBox.ItemsSource = _currentAliases;

        // Default the ProtectedHeader panel's timeStamp field to "now" (Unix seconds) rather than a
        // hard-coded literal in XAML, matching ProtectedHeader.timeStamp's own default in
        // Models/ProtectedHeaderModels.cs.
        ProtectedHeaderTimeStampBox.Text = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

        IssueQueryCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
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

        // Collapse every panel first, then show only the selected one - see the identical comment/pattern
        // in NIBankECheckPane.xaml.cs's MenuList_SelectionChanged.
        UserManagementPanel.Visibility = Visibility.Collapsed;
        BankInfoPanel.Visibility = Visibility.Collapsed;
        NIBankECheckLoginPanel.Visibility = Visibility.Collapsed;
        BankCredentialPanel.Visibility = Visibility.Collapsed;
        ProtectedHeaderPanel.Visibility = Visibility.Collapsed;
        IssueQueryPanel.Visibility = Visibility.Collapsed;
        IssueMsgQueryPanel.Visibility = Visibility.Collapsed;
        PresentOneBankPanel.Visibility = Visibility.Collapsed;
        PaidOneBankPanel.Visibility = Visibility.Collapsed;
        PresentOneBankPreviewPanel.Visibility = Visibility.Collapsed;
        Ec01Panel.Visibility = Visibility.Collapsed;
        Ec02Panel.Visibility = Visibility.Collapsed;
        Ec03Panel.Visibility = Visibility.Collapsed;
        Ec04Panel.Visibility = Visibility.Collapsed;
        Ec05Panel.Visibility = Visibility.Collapsed;
        Ec06Panel.Visibility = Visibility.Collapsed;
        Ec07Panel.Visibility = Visibility.Collapsed;
        Ec08Panel.Visibility = Visibility.Collapsed;

        switch (label)
        {
            case "使用者管理":
                UserManagementPanel.Visibility = Visibility.Visible;
                ResetForm();
                break;
            case "銀行資料維護":
                BankInfoPanel.Visibility = Visibility.Visible;
                ResetBankInfoForm();
                break;
            case "NIBankECheck登入":
                NIBankECheckLoginPanel.Visibility = Visibility.Visible;
                break;
            case "銀行憑證設定":
                BankCredentialPanel.Visibility = Visibility.Visible;
                break;
            case "保護標頭設定":
                ProtectedHeaderPanel.Visibility = Visibility.Visible;
                break;
            case "簽發查詢":
                IssueQueryPanel.Visibility = Visibility.Visible;
                break;
            case "簽發訊息查詢":
                IssueMsgQueryPanel.Visibility = Visibility.Visible;
                break;
            case "單一分行提示作業(S1)":
                PresentOneBankPanel.Visibility = Visibility.Visible;
                break;
            case "單一分行提回作業(S3)":
                PaidOneBankPanel.Visibility = Visibility.Visible;
                break;
            case "單一銀行提示預覽":
                PresentOneBankPreviewPanel.Visibility = Visibility.Visible;
                break;
            case "EC01 參加銀行總行代碼":
                Ec01Panel.Visibility = Visibility.Visible;
                ResetEc01Form();
                break;
            case "EC02 參加銀行分行代碼":
                Ec02Panel.Visibility = Visibility.Visible;
                ResetEc02Form();
                break;
            case "EC03 手續費代碼":
                Ec03Panel.Visibility = Visibility.Visible;
                ResetEc03Form();
                break;
            case "EC04 交易回應代碼":
                Ec04Panel.Visibility = Visibility.Visible;
                ResetEc04Form();
                break;
            case "EC05 申購用途代碼":
                Ec05Panel.Visibility = Visibility.Visible;
                ResetEc05Form();
                break;
            case "EC06 交換區碼":
                Ec06Panel.Visibility = Visibility.Visible;
                ResetEc06Form();
                break;
            case "EC07 縣市代碼":
                Ec07Panel.Visibility = Visibility.Visible;
                ResetEc07Form();
                break;
            case "EC08 次平台業者代碼":
                Ec08Panel.Visibility = Visibility.Visible;
                ResetEc08Form();
                break;
        }
    }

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

    // ----------------------------------------------------------------------------------------------
    // BankInfoDB CRUD (api/BankInfoDBs/*) - see BankInfoDBsController.cs. Id (not Code) is the lookup
    // key for PutBankInfoDB/DeleteBankInfoDB, so _editingBankId tracks the selected row's Id rather than
    // a business-key string like the user-management section above does with _editingUserName.
    // ----------------------------------------------------------------------------------------------

    private long? _editingBankId;
    private bool _suppressBankSelectionHandling;

    /// <summary>Working copy of the selected (or new) bank's aliases, edited in-memory via
    /// BankAliasesListBox/NewAliasNameBox/Add/RemoveAliasButton, then sent whole in BuildBankInfoFromForm's
    /// listAliasDB on Save. ObservableCollection so the bound ListBox updates without manual rebinding.</summary>
    private readonly ObservableCollection<AliasDB> _currentAliases = new();

    /// <summary>
    /// listAliasDB is a nested collection (BankInfoDB's aliases) - RadGridView can't usefully
    /// auto-generate a column for it, so it's dropped from the grid entirely.
    /// </summary>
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

    /// <summary>Calls POST /api/BankInfoDBs/QueryBankInfo (BankInfoDBsController.cs) filtered by the
    /// code/name boxes and binds the rows to BankInfoResultsGrid. Unlike QueryUsers, this endpoint's
    /// success response is a bare JSON array (Ok(listBankInfoDB)) - no errorCode/message envelope.</summary>
    private async Task SearchBankAsync()
    {
        BankContentStatusText.Text = "查詢中...";
        BankInfoResultsGrid.ItemsSource = null;

        var request = new BankInfoQuery
        {
            Code = BankCodeFilterBox.Text.Trim(),
            Name = BankNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                BankContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

        _currentAliases.Clear();
        if (row.listAliasDB != null)
        {
            foreach (var alias in row.listAliasDB)
                _currentAliases.Add(new AliasDB { Id = alias.Id, Name = alias.Name, BankInfoDBId = alias.BankInfoDBId });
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
        _currentAliases.Clear();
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
        // Whole array goes to the server every Save - PutBankInfoDB syncs it against the existing rows by
        // Id (see the field's doc comment / BankInfoDBsController.PutBankInfoDB), and PostBankInfoDB just
        // adds every entry fresh since there's nothing existing to sync against yet.
        listAliasDB = _currentAliases
            .Select(a => new AliasDB { Id = a.Id, Name = a.Name, BankInfoDBId = id })
            .ToList(),
    };

    private void NewAliasNameBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) AddAliasButton_Click(sender, e);
    }

    /// <summary>Adds a new (Id=0) alias to the in-memory working list. Not sent to the server until
    /// Save (BankSaveButton_Click) is clicked.</summary>
    private void AddAliasButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NewAliasNameBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            BankFormStatusText.Text = "請輸入別名名稱。";
            return;
        }

        if (_currentAliases.Any(a => a.Name == name))
        {
            BankFormStatusText.Text = "別名名稱不可重複。";
            return;
        }

        _currentAliases.Add(new AliasDB { Id = 0, Name = name, BankInfoDBId = _editingBankId ?? 0 });
        NewAliasNameBox.Text = "";
        BankFormStatusText.Text = "";
    }

    /// <summary>Removes the selected alias from the in-memory working list. Not sent to the server until
    /// Save (BankSaveButton_Click) is clicked - an existing (non-zero Id) alias removed here simply won't
    /// be in the array PutBankInfoDB receives, which is how PutBankInfoDB's sync logic deletes it.</summary>
    private void RemoveAliasButton_Click(object sender, RoutedEventArgs e)
    {
        if (BankAliasesListBox.SelectedItem is AliasDB alias)
        {
            _currentAliases.Remove(alias);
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

    /// <summary>Calls POST /api/BankInfoDBs/PostBankInfoDB (BankInfoDBsController.cs). On success (201/200)
    /// the body is the created BankInfoDB; on failure it's a differently-shaped error object, so the raw
    /// body text is shown as-is rather than trying to parse a specific error DTO.</summary>
    private async Task AddBankInfoAsync()
    {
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
            using var response = await Client.PostAsJsonAsync("api/BankInfoDBs/PostBankInfoDB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                BankFormStatusText.Text = $"新增銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    /// <summary>Calls PUT /api/BankInfoDBs/PutBankInfoDB/{id} (BankInfoDBsController.cs). Success body is
    /// a wrapper ({ message, data, aliasCount }), not a bare BankInfoDB, so it's not deserialized here -
    /// only IsSuccessStatusCode is checked before refreshing the grid from a fresh query.</summary>
    private async Task UpdateBankInfoAsync(long id)
    {
        var request = BuildBankInfoFromForm(id);

        BankSaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/BankInfoDBs/PutBankInfoDB/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                BankFormStatusText.Text = $"更新銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    /// <summary>Calls DELETE /api/BankInfoDBs/DeleteBankInfoDB/{id} for the row loaded in the form.</summary>
    private async void BankDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingBankId is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除銀行資訊「{BankCodeBox.Text} - {BankNameBox.Text}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        BankDeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/BankInfoDBs/DeleteBankInfoDB/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                BankFormStatusText.Text = $"刪除銀行資訊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    // ---------------------------------------------------------------------------------------------------
    // NIBankECheck登入 (LoginEx / RefreshToken) - NIBankECheck.Controllers.LoginController, POST
    // /api/Login/LoginEx (same route shape as NIECheck's own LoginController). Mirror-image of
    // NIBankECheckPane's "NIECheck 登入" section. NIBankECheck is a separate service/token domain from this
    // pane's own NIECheck Client, so these calls use a fresh, unauthenticated HttpClient (LoginEx/RefreshToken
    // are both [AllowAnonymous]) rather than Client - there is no NIECheck token that would work against
    // NIBankECheck anyway.
    //
    // Persistence: per explicit instruction, the NIDictionary volume (key) these tokens are written under is
    // the logged-in NIBankECheck userName itself, NOT a fixed string like "NIBankECheckIP" used elsewhere in
    // this app - so logging in as different NIBankECheck users from this pane keeps each one's token pair in
    // its own slot rather than overwriting a single shared one. The write/read always go through THIS pane's
    // own NIECheck-scoped Client (api/NIDictionaries/HSET|HGET on NIECheck's own server), same as every other
    // pane's "persist into my own service's NIDictionary" convention.
    // ---------------------------------------------------------------------------------------------------

    private async void NIBankECheckLoginExButton_Click(object sender, RoutedEventArgs e)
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
        NIBankECheckLoginExButton.IsEnabled = false;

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
            await PersistNIBankECheckTokensAsync(userName, result);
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
            NIBankECheckLoginExButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with the current access+refresh token pair. Per NIBankECheck's
    /// LoginController.RefreshToken this only succeeds once the access token has genuinely expired - calling
    /// it too early returns errorCode "4", not a new pair.
    /// </summary>
    private async void NIBankECheckRefreshTokenButton_Click(object sender, RoutedEventArgs e)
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
        NIBankECheckRefreshTokenButton.IsEnabled = false;

        try
        {
            await RefreshNIBankECheckTokenAsync(NIBankECheckLoginStatusText);
        }
        finally
        {
            NIBankECheckRefreshTokenButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with NIBankECheckClient's current access token plus
    /// _nibankecheckRefreshToken, and on success re-applies the new pair. Shared by the manual "重新整理權杖"
    /// button and by CallNIBankECheckWithAutoRefreshAsync's automatic-on-401 path below. Uses
    /// NIBankECheckClient's own BaseUrl/UserName (not the textboxes, which the user may have since edited) so
    /// this reflects whichever login actually produced the token being refreshed, and so the persisted volume
    /// key (userName) stays consistent with the account the token actually belongs to.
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
            await PersistNIBankECheckTokensAsync(userName, result);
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
    /// Calls a NIBankECheck endpoint through NIBankECheckClient, transparently refreshing the access token and
    /// retrying once if the server reports it expired (HTTP 401) - mirrors NIBankECheckPane's
    /// CallNIECheckWithAutoRefreshAsync. NIBankECheck's own JwtBearerEvents 401 body uses the same
    /// {errorCode, message} envelope: "TOKEN_EXPIRED" is worth refreshing, anything else (or no body at all,
    /// on an older server) is not - a bad token stays bad after a refresh.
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

    /// <summary>(Re)builds NIBankECheckClient from a LoginEx/RefreshToken result and updates the token display
    /// fields. Disposes any previously-held client first (a fresh AuthenticatedApiClient is created each time
    /// since its Token is set only in the constructor, not mutable in place).</summary>
    private void ApplyNIBankECheckTokens(string baseUrl, string userName, NIBankECheckLoginResult result)
    {
        NIBankECheckClient?.Dispose();
        NIBankECheckClient = new AuthenticatedApiClient(baseUrl, userName, result.token);
        _nibankecheckRefreshToken = result.refreshToken;

        NIBankECheckAccessTokenBox.Text = result.token;
        NIBankECheckRefreshTokenBox.Text = result.refreshToken;
        NIBankECheckExpirationText.Text = string.IsNullOrEmpty(result.refreshToken)
            ? "此帳號未核發刷新權杖（僅屬於 JWTRefresh 角色的帳號才會核發）。"
            : $"刷新權杖到期時間：{result.expiration:yyyy-MM-dd HH:mm:ss} zzz";
        NIBankECheckRefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(result.refreshToken);
        NIBankECheckTestCallButton.IsEnabled = true;
    }

    /// <summary>
    /// Persists the NIBankECheck token pair into NIECheck's OWN NIDictionary (a Redis-backed key/value cache
    /// reachable at GET /api/NIDictionaries/HSET on THIS pane's own service), via Client - the
    /// AuthenticatedApiClient already scoped/authorized to NIECheck. Per explicit instruction, the volume
    /// (key) is the NIBankECheck userName itself rather than a fixed string like "NIBankECheckIP" (the
    /// convention used elsewhere in this app) - this lets multiple different NIBankECheck accounts logged
    /// into from this pane keep separate token slots instead of clobbering each other. Each field is HSET
    /// individually; failures are reported as warnings appended to the status text rather than thrown, since
    /// the login itself already succeeded - this is a best-effort mirror to the server-side cache, not a
    /// requirement for this pane to keep working.
    /// </summary>
    private async Task PersistNIBankECheckTokensAsync(string userName, NIBankECheckLoginResult result)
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
                var url = "api/NIDictionaries/HSET?key=" + Uri.EscapeDataString(userName)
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
    /// Reads a single field back from NIECheck's OWN NIDictionary (GET /api/NIDictionaries/HGET) under the
    /// same per-userName volume PersistNIBankECheckTokensAsync writes to. HGET's action returns a bare string
    /// (or JSON null) rather than a wrapped DTO, so the response body is deserialized as a raw string.
    /// </summary>
    private async Task<string?> HGetNIBankECheckDictionaryFieldAsync(string userName, string field)
    {
        var url = "api/NIDictionaries/HGET?key=" + Uri.EscapeDataString(userName)
            + "&field=" + Uri.EscapeDataString(field);
        using var response = await Client.GetAsync(url);
        if (!response.IsSuccessStatusCode) return null;

        var rawBody = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<string?>(rawBody, JsonOptions);
    }

    /// <summary>
    /// Makes sure NIBankECheckClient is populated before a NIBankECheck call, fetching the token pair from
    /// NIECheck's OWN NIDictionary (keyed by the 帳號 box's userName - see PersistNIBankECheckTokensAsync's
    /// doc comment) if it isn't already in memory - e.g. right after this WPF app is restarted, when
    /// NIBankECheckClient is null but an earlier session already persisted tokens for that same userName.
    ///
    /// Returns true once NIBankECheckClient is usable (either it already was, or it was just restored), false
    /// if there's nothing to restore - the caller should bail out with its own status message in that case (no
    /// tokens have ever been saved for that userName, or the base URL/帳號 boxes are empty).
    /// </summary>
    private async Task<bool> EnsureNIBankECheckClientAsync(TextBlock statusText)
    {
        if (NIBankECheckClient is not null) return true;

        var baseUrl = NIBankECheckBaseUrlBox.Text.Trim();
        var userName = NIBankECheckUserNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(userName))
        {
            statusText.Text = "請輸入服務位址與帳號（用於查找先前儲存的權杖）。";
            return false;
        }

        statusText.Text = "尚未登入，正在從 NIDictionary 讀取先前儲存的權杖...";

        try
        {
            var token = await HGetNIBankECheckDictionaryFieldAsync(userName, "Token");
            if (string.IsNullOrEmpty(token))
            {
                statusText.Text = "NIDictionary 中尚無此帳號已儲存的權杖，請先登入（LoginEx）。";
                return false;
            }

            var refreshToken = await HGetNIBankECheckDictionaryFieldAsync(userName, "RefreshToken");
            var expirationString = await HGetNIBankECheckDictionaryFieldAsync(userName, "RefreshTokenExpirationString");

            NIBankECheckClient = new AuthenticatedApiClient(baseUrl, userName, token);
            _nibankecheckRefreshToken = refreshToken;

            NIBankECheckAccessTokenBox.Text = token;
            NIBankECheckRefreshTokenBox.Text = refreshToken ?? "";
            NIBankECheckExpirationText.Text = string.IsNullOrEmpty(expirationString)
                ? "已從 NIDictionary 還原權杖（無到期時間資訊）。"
                : $"已從 NIDictionary 還原權杖，刷新權杖到期時間字串：{expirationString}";
            NIBankECheckRefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(refreshToken);
            NIBankECheckTestCallButton.IsEnabled = true;

            statusText.Text = "已從 NIDictionary 還原權杖。";
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            statusText.Text = $"從 NIDictionary 讀取權杖失敗：{ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Proves the bearer token actually works, not just that LoginEx returned one - calls
    /// POST /api/Login/LoginCheck ("Check Token是否還可以用(Authorize)" per its own doc comment) through
    /// NIBankECheckClient.
    /// </summary>
    private async void NIBankECheckTestCallButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await EnsureNIBankECheckClientAsync(NIBankECheckTestCallStatusText))
        {
            return;
        }

        NIBankECheckTestCallStatusText.Text = "呼叫中...";
        NIBankECheckTestCallButton.IsEnabled = false;

        try
        {
            using var response = await CallNIBankECheckWithAutoRefreshAsync(
                () => NIBankECheckClient!.PostAsJsonAsync("api/Login/LoginCheck", new { }), NIBankECheckTestCallStatusText);

            if (!response.IsSuccessStatusCode)
            {
                // For a 401, CallNIBankECheckWithAutoRefreshAsync already left a specific reason in
                // NIBankECheckTestCallStatusText - don't clobber that with a generic message.
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    NIBankECheckTestCallStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            NIBankECheckTestCallStatusText.Text = "呼叫成功：POST /api/Login/LoginCheck 回傳 2xx，權杖有效。";
        }
        catch (HttpRequestException ex)
        {
            NIBankECheckTestCallStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            NIBankECheckTestCallStatusText.Text = "要求逾時。";
        }
        finally
        {
            NIBankECheckTestCallButton.IsEnabled = true;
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

    // ---------------------------------------------------------------------------------------------------
    // BankCredential (POST /api/Issue/SetBankCredential, GET /api/Issue/GetBankCredential) -
    // IssueController.cs. Not a per-row CRUD resource like BankInfoDB: both endpoints read/write a single
    // global slot (NIDictionary key "BankCredential", field "_ExchangeCenter") used for payment processing.
    // Exactly one of bankCredentialA (a PFX file) / bankCredentialB (a certificate-store lookup by
    // thumbprint) should be populated at a time - the radio buttons pick which one gets sent, the other is
    // left null on the request.
    // ---------------------------------------------------------------------------------------------------

    /// <summary>Toggles which of CredentialAPanel/CredentialBPanel is visible based on the radio selection.
    /// Guarded against firing before InitializeComponent has connected CredentialAPanel/CredentialBPanel -
    /// CredentialTypeARadio's IsChecked="True" in XAML can raise Checked while those later-declared named
    /// elements are still null (same pitfall as NIBankECheckPane's FormStatusFilterBox - see its XAML
    /// comment).</summary>
    private void CredentialType_Checked(object sender, RoutedEventArgs e)
    {
        if (CredentialAPanel is null || CredentialBPanel is null) return;

        CredentialAPanel.Visibility = CredentialTypeARadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        CredentialBPanel.Visibility = CredentialTypeBRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BrowsePfxButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PFX 憑證檔案|*.pfx;*.p12|所有檔案|*.*" };
        if (dialog.ShowDialog() != true) return;

        try
        {
            _pfxBytes = File.ReadAllBytes(dialog.FileName);
            _pfxFileName = Path.GetFileName(dialog.FileName);
            PfxFileNameText.Text = $"已選擇檔案：{_pfxFileName}（{_pfxBytes.Length:N0} bytes，設定後生效）";
            PfxDetailsText.Text = "尚未驗證。";
        }
        catch (IOException ex)
        {
            CredentialStatusText.Text = $"讀取檔案失敗：{ex.Message}";
        }
    }

    private void CopyPfxDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(PfxDetailsText.Text)) Clipboard.SetText(PfxDetailsText.Text);
    }

    private void CopyCertDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(CertDetailsText.Text)) Clipboard.SetText(CertDetailsText.Text);
    }

    private void CopyCurrentCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(CurrentCredentialText.Text)) Clipboard.SetText(CurrentCredentialText.Text);
    }

    /// <summary>Opens the locally-selected PFX (_pfxBytes) with whatever's currently in PfxPasswordInput and
    /// shows its real certificate metadata - lets the user confirm the file/password are actually correct
    /// before sending SetBankCredential, rather than only finding out from a server-side error afterward.</summary>
    private void ValidatePfxButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pfxBytes is null || _pfxBytes.Length == 0)
        {
            PfxDetailsText.Text = "請先選擇 PFX 檔案。";
            return;
        }

        try
        {
            PfxDetailsText.Text = DescribePfxCertificate(_pfxBytes, PfxPasswordInput.Password);
        }
        catch (CryptographicException ex)
        {
            PfxDetailsText.Text = $"驗證失敗（密碼錯誤或檔案損毀）：{ex.Message}";
        }
        catch (Exception ex)
        {
            PfxDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    /// <summary>
    /// Opens a PFX as an X509Certificate2 (EphemeralKeySet - never persisted to the Windows cert store/disk,
    /// just parsed in memory) and formats its real certificate metadata: Subject/Issuer/Thumbprint/Serial
    /// Number/validity window, plus a validity verdict computed by comparing NotBefore/NotAfter against the
    /// current time. Deliberately never includes the private key material or the plaintext password itself -
    /// only publicly-visible certificate fields, which is what "validity" actually means here (whether the
    /// cert's date window covers now), not a secrecy concern.
    /// </summary>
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

    /// <summary>Looks up CertThumbprintBox/StoreNameCombo/StoreLocationCombo's current values in this
    /// machine's own certificate store, confirming a certificate with that thumbprint is actually installed
    /// there before sending SetBankCredential.</summary>
    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (same API as
    /// NIBankECheckPane.PromptForSigningCertificateThumbprint), but unlike that helper this one does NOT
    /// filter to private-key-bearing certificates: the store/location combo above can point at Root,
    /// CertificateAuthority, TrustedPeople, etc., where a cert legitimately has no private key, and this
    /// picker is only for referencing/identifying a cert (SetBankCredential), not for signing with it.
    /// Opens whichever store/location is currently selected in StoreNameCombo/StoreLocationCombo, and on a
    /// selection fills CertThumbprintBox - the same field the user would otherwise have to type the
    /// thumbprint into by hand.
    /// </summary>
    private void SelectCertButton_Click(object sender, RoutedEventArgs e)
    {
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)StoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)StoreLocationCombo.SelectedItem).Content!.ToString()!);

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
                $"請從 {storeLocation}\\{storeName} 選擇要作為「銀行憑證」的憑證：",
                X509SelectionFlag.SingleSelection);

            if (selected.Count == 0) return;

            CertThumbprintBox.Text = selected[0].Thumbprint;
        }
        catch (CryptographicException ex)
        {
            MessageBox.Show($"開啟憑證存放區失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ValidateCertButton_Click(object sender, RoutedEventArgs e)
    {
        var thumbprint = CertThumbprintBox.Text.Trim();
        var storeName = Enum.Parse<StoreName>(((ComboBoxItem)StoreNameCombo.SelectedItem).Content!.ToString()!);
        var storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)StoreLocationCombo.SelectedItem).Content!.ToString()!);

        try
        {
            CertDetailsText.Text = DescribeStoreCertificate(thumbprint, storeName, storeLocation);
        }
        catch (CryptographicException ex)
        {
            CertDetailsText.Text = $"開啟憑證存放區失敗：{ex.Message}";
        }
        catch (Exception ex)
        {
            CertDetailsText.Text = $"驗證失敗：{ex.Message}";
        }
    }

    /// <summary>
    /// Looks up a thumbprint in a Windows certificate store (always the store on the machine running THIS
    /// WPF app - see CredentialBPanel's XAML comment) and, if found, formats the same kind of real
    /// certificate metadata/validity verdict as DescribePfxCertificate. Unlike a PFX, this cert was never
    /// handed to the client as bytes - it's a pure local lookup by thumbprint, so a "not found" result here
    /// only means this machine's store doesn't have it, not that the credential itself is invalid.
    /// </summary>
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

    /// <summary>Calls POST /api/Issue/SetBankCredential with whichever credential type is selected -
    /// bankCredentialA (PFX bytes + password) if CredentialTypeARadio is checked, bankCredentialB
    /// (certificate-store thumbprint/store name/location) if CredentialTypeBRadio is checked. The other
    /// field is left null on the request, matching the server type's "only one at a time" contract.</summary>
    private async void SetCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        CredentialStatusText.Text = "";

        var detached = DetachedCheckBox.IsChecked == true;
        var digestOid = ((ComboBoxItem)DigestOidCombo.SelectedItem).Tag as string ?? "2.16.840.1.101.3.4.2.1";

        var request = new BankCredential();

        if (CredentialTypeARadio.IsChecked == true)
        {
            if (_pfxBytes is null || _pfxBytes.Length == 0)
            {
                CredentialStatusText.Text = "請先選擇 PFX 檔案。";
                return;
            }

            request.bankCredentialA = new BankCredentialA
            {
                pfxBytes = _pfxBytes,
                pfxPassword = PfxPasswordInput.Password,
                detached = detached,
                digestOid = digestOid,
            };
        }
        else
        {
            var thumbprint = CertThumbprintBox.Text.Trim();
            if (string.IsNullOrEmpty(thumbprint))
            {
                CredentialStatusText.Text = "請輸入憑證指紋。";
                return;
            }

            request.bankCredentialB = new BankCredentialB
            {
                certThumbprint = thumbprint,
                storeName = Enum.Parse<StoreName>(((ComboBoxItem)StoreNameCombo.SelectedItem).Content!.ToString()!),
                storeLocation = Enum.Parse<StoreLocation>(((ComboBoxItem)StoreLocationCombo.SelectedItem).Content!.ToString()!),
                detached = detached,
                digestOid = digestOid,
            };
        }

        SetCredentialButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Issue/SetBankCredential", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            CredentialStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            CredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            CredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            SetCredentialButton.IsEnabled = true;
        }
    }

    /// <summary>Calls GET /api/Issue/GetBankCredential and shows the (non-secret) shape of whatever's
    /// currently stored. The response has no errorCode/message envelope - it's a bare BankCredential, or a
    /// literal JSON null if nothing has ever been set (IssueController.GetBankCredential returns Ok(null)
    /// when the NIDictionary HGET comes back empty).</summary>
    private async void GetCredentialButton_Click(object sender, RoutedEventArgs e)
    {
        CredentialStatusText.Text = "查詢中...";
        GetCredentialButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/Issue/GetBankCredential");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            // Treat an empty body or a literal "null" token as "nothing set yet" without ever handing it to
            // the JSON parser - belt-and-suspenders alongside the server-side null-guard in GetBankCredential,
            // in case some other layer (buffering, a proxy, an un-rebuilt server) still produces an edge-case
            // body here.
            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<BankCredential>(rawBody, JsonOptions);
            CredentialStatusText.Text = "查詢成功。";
            CurrentCredentialText.Text = DescribeCredential(result);
        }
        catch (HttpRequestException ex)
        {
            CredentialStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            CredentialStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            CredentialStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            GetCredentialButton.IsEnabled = true;
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // ProtectedHeader - POST/GET api/Issue/SetBankProtectedHeader, api/Issue/GetBankProtectedHeader
    // (IssueController.cs). NIDictionary key "ProtectedHeader", field "_ExchangeCenter" - a single global
    // slot, same as this pane's own BankCredentialPanel above (unlike NIBankECheck's InGoing/OutGoing split).
    // ---------------------------------------------------------------------------------------------------

    private void ResetProtectedHeaderTimeStampButton_Click(object sender, RoutedEventArgs e)
    {
        ProtectedHeaderTimeStampBox.Text = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
    }

    private async void SetProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        ProtectedHeaderStatusText.Text = "";

        if (!int.TryParse(ProtectedHeaderTimeStampBox.Text.Trim(), out var timeStamp))
        {
            ProtectedHeaderStatusText.Text = "timeStamp 必須是整數（Unix 時間戳）。";
            return;
        }

        var request = new ProtectedHeader
        {
            typ = ProtectedHeaderTypBox.Text.Trim(),
            cty = ProtectedHeaderCtyBox.Text.Trim(),
            alg = ProtectedHeaderAlgBox.Text.Trim(),
            timeStamp = timeStamp,
            kid = string.IsNullOrWhiteSpace(ProtectedHeaderKidBox.Text) ? null : ProtectedHeaderKidBox.Text.Trim(),
        };

        SetProtectedHeaderButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Issue/SetBankProtectedHeader", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            ProtectedHeaderStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : "設定成功。";
        }
        catch (HttpRequestException ex)
        {
            ProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            ProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            SetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private async void GetProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        ProtectedHeaderStatusText.Text = "查詢中...";
        GetProtectedHeaderButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/Issue/GetBankProtectedHeader");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            // Treat an empty body or a literal "null" token as "nothing set yet" without ever handing it to
            // the JSON parser - belt-and-suspenders alongside the server-side null-guard in
            // GetBankProtectedHeader.
            var trimmedBody = rawBody.Trim();
            var result = string.IsNullOrEmpty(trimmedBody) || trimmedBody == "null"
                ? null
                : JsonSerializer.Deserialize<ProtectedHeader>(rawBody, JsonOptions);
            ProtectedHeaderStatusText.Text = "查詢成功。";
            CurrentProtectedHeaderText.Text = DescribeProtectedHeader(result);
        }
        catch (HttpRequestException ex)
        {
            ProtectedHeaderStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ProtectedHeaderStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            ProtectedHeaderStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            GetProtectedHeaderButton.IsEnabled = true;
        }
    }

    private void CopyCurrentProtectedHeaderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(CurrentProtectedHeaderText.Text)) Clipboard.SetText(CurrentProtectedHeaderText.Text);
    }

    /// <summary>Formats a ProtectedHeader for display.</summary>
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

    /// <summary>Formats a BankCredential for display, deliberately omitting secret material (pfxPassword's
    /// plaintext value, pfxBytes' actual content) - only non-secret metadata (byte count, thumbprint, store
    /// name/location, detached/digestOid) is shown, unlike this app's usual convention of echoing everything
    /// (e.g. bearer tokens) raw for debugging.</summary>
    private static string DescribeCredential(BankCredential? credential)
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

            // GetBankCredential's response actually includes the real pfxBytes/pfxPassword (the server
            // doesn't strip them), so the currently-stored PFX can genuinely be opened and its real
            // certificate metadata/validity shown here - not just the byte-count placeholder above.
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
    private void IssueQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        IssueQueryBegDPicker.SelectedDate = null;
        IssueQueryEndDPicker.SelectedDate = null;
        IssueQueryCheckNoBox.Text = "";
        IssueQueryPayingBkCodBox.Text = "";
        IssueQueryDrwrAcctNoBox.Text = "";
        IssueQueryCheckTypeBox.Text = "61";
        IssueQueryPayeeBkCodBox.Text = "";
        IssueQueryPayeeAcctInfoBox.Text = "";
        IssueQueryPrsnClrgDBox.Text = "";
        IssueQueryCheckStatusBox.SelectedItem = null;
        IssueQueryCheckStatusBox.Text = "";
        IssueQueryPaidStatusBox.Text = "";
    }

    private void CopyIssueQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(IssueQueryStatusText.Text)) Clipboard.SetText(IssueQueryStatusText.Text);
    }

    private async void IssueQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchIssueAsync();

    /// <summary>Calls POST /api/CheckDBExs/QueryCheckLocal (NIECheck's own CheckDBExsController.cs, not
    /// NIBankECheck's InCheckDBExsController/OutCheckDBExsController) and binds the results the same way
    /// NIBankECheckPane's SearchInGoingAsync/SearchOutGoingAsync do - same CheckDBExQuery request shape,
    /// same CheckDBEx response shape (QueryCheckLocal's declared return type is
    /// ActionResult&lt;List&lt;CheckInfoDB&gt;&gt; but it actually returns the List&lt;CheckDBEx&gt; it queried, so
    /// deserializing as List&lt;CheckDBEx&gt; here matches what's actually sent on the wire).</summary>
    private async Task SearchIssueAsync()
    {
        IssueQueryStatusText.Text = "查詢中...";
        IssueQueryResultsGrid.ItemsSource = null;

        var request = new CheckDBExQuery
        {
            inquBegD = IssueQueryBegDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            inquEndD = IssueQueryEndDPicker.SelectedDate?.ToString("yyyyMMdd") ?? "",
            checkNo = IssueQueryCheckNoBox.Text.Trim(),
            payingBkCod = IssueQueryPayingBkCodBox.Text.Trim(),
            drwrAcctNo = IssueQueryDrwrAcctNoBox.Text.Trim(),
            checkType = IssueQueryCheckTypeBox.Text.Trim(),
            payeeBkCod = IssueQueryPayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = IssueQueryPayeeAcctInfoBox.Text.Trim(),
            prsnClrgD = IssueQueryPrsnClrgDBox.Text.Trim(),
            checkStatus = IssueQueryCheckStatusBox.Text?.Trim() ?? "",
            paidstatus = IssueQueryPaidStatusBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/CheckDBExs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                IssueQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                IssueQueryStatusText.Text = "回應內容為空。";
                return;
            }

            IssueQueryResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            IssueQueryStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            IssueQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            IssueQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            IssueQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private async void PresentOneBankPreviewSearchButton_Click(object sender, RoutedEventArgs e) => await SearchPresentOneBankPreviewAsync();

    private void CopyPresentOneBankPreviewStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(PresentOneBankPreviewStatusText.Text)) Clipboard.SetText(PresentOneBankPreviewStatusText.Text);
    }

    /// <summary>Calls GET api/Issue/PresentOneBankPreview (IssueController.cs) - a read-only preview of the
    /// same List&lt;CheckDBEx&gt; that PresentOneBank itself would act on for this payeeBkCod/nextDay, without
    /// actually sending anything - and binds the results the same way SearchIssueAsync does (same
    /// CheckDBExRow wrapper, same PresentOneBankPreviewResultsGrid column/RowDetailsTemplate setup as
    /// IssueQueryResultsGrid above, since both bind the exact same List&lt;CheckDBEx&gt; shape).</summary>
    private async Task SearchPresentOneBankPreviewAsync()
    {
        var payeeBkCod = PresentOneBankPreviewPayeeBkCodBox.Text.Trim();
        if (payeeBkCod.Length != 7)
        {
            PresentOneBankPreviewStatusText.Text = "提示行代號必須為 7 碼數字（3碼銀行代碼+4碼分行代碼）。";
            return;
        }

        if (PresentOneBankPreviewNextDayPicker.SelectedDate is not { } nextDayDate)
        {
            PresentOneBankPreviewStatusText.Text = "請選擇提示交換日。";
            return;
        }
        var nextDay = nextDayDate.ToString("yyyyMMdd");

        PresentOneBankPreviewStatusText.Text = "查詢中...";
        PresentOneBankPreviewResultsGrid.ItemsSource = null;

        try
        {
            var url = "api/Issue/PresentOneBankPreview?payeeBkCod=" + Uri.EscapeDataString(payeeBkCod)
                + "&nextDay=" + Uri.EscapeDataString(nextDay);
            using var response = await Client.GetAsync(url);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                PresentOneBankPreviewStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<CheckDBEx>>(rawBody, JsonOptions);
            if (result is null)
            {
                PresentOneBankPreviewStatusText.Text = "回應內容為空。";
                return;
            }

            PresentOneBankPreviewResultsGrid.ItemsSource = result.Select(c => new CheckDBExRow(c)).ToList();
            PresentOneBankPreviewStatusText.Text = $"共 {result.Count} 筆票據（點選一列可展開所有非空欄位）。";
        }
        catch (HttpRequestException ex)
        {
            PresentOneBankPreviewStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PresentOneBankPreviewStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            PresentOneBankPreviewStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    /// <summary>Opens an "...attachFile" detail row's decoded PDF bytes (CheckDBExDetailField.PdfBytes) in
    /// the same modeless PdfViewerWindow (WebView2) that NIBankECheckPane's identically-named handler uses.
    /// sender is the Button inside the RowDetailsTemplate; its DataContext is the CheckDBExDetailField for
    /// that particular row, not the whole CheckDBExRow.</summary>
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
    /// past 40 chars for the grid row itself) in FullValueWindow. sender is the Button inside the
    /// RowDetailsTemplate; its DataContext is the CheckDBExDetailField for that particular row.</summary>
    private void ViewFullValueButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field }) return;

        var viewer = new FullValueWindow(field.Name, field.Value) { Owner = Window.GetWindow(this) };
        viewer.Show();
    }

    /// <summary>Opens an "...attachFile" detail row's decoded Excel/legacy-Office bytes
    /// (CheckDBExDetailField.ExcelBytes) by saving to a temp file and launching the OS's own default
    /// handler for that extension (UseShellExecute) - mirrors NIBankECheckPane's identically-named
    /// handler.</summary>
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

    /// <summary>Opens an "...attachFile" detail row's decoded Word bytes (CheckDBExDetailField.WordBytes -
    /// .docx or legacy .doc, see CheckDBExRow.ApplyAttachFile) the same way ViewAttachFileExcelButton_Click
    /// opens Excel bytes: saved to a temp file and launched via the OS's own default handler for that
    /// extension (UseShellExecute), since there's no built-in Word renderer to embed in-app either.</summary>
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

    // ----------------------------------------------------------------------------------------------
    // Issue Msg Query (api/SignedDataMsgDBs/QuerySignedDataMsgDB, SignedDataMsgDBsController.cs in the
    // NIECheck project) - read-only. Same SignedDataMsgDB/SignedDataMsgDBQuery model and the same Where()
    // clauses as NIBankECheckPane's "Ingoing Msg Query"/"Outgoing Msg Query" panels: RequestDateTime/
    // ReplyDateTime use >=/<=, sourceID/destID use StartsWith, and msgCode/msgJsonRequest/msgJsonReply use
    // Contains (msgCode's own doc comment claims StartsWith, but the controller code actually calls
    // .Contains() - this form follows the real behaviour). txNo and time are declared on
    // SignedDataMsgDBQuery but never wired into a Where() here either, so they're left off this form.
    //
    // NOT "using NIECheckCommon.Models;" at the top of this file - like NIBankECheckPane.xaml.cs, that
    // namespace's ProtectedHeader/CheckAccountInfoDB/BankInfoDB/AliasDB collide (CS0104) with
    // ApiTestClient.Models' own same-named DTOs already used throughout this file. SignedDataMsgDB/
    // SignedDataMsgDBQuery are fully-qualified at their call sites below instead.
    // ----------------------------------------------------------------------------------------------

    private void IssueMsgQueryClearButton_Click(object sender, RoutedEventArgs e)
    {
        IssueMsgQueryReqBegPicker.SelectedDate = null;
        IssueMsgQueryReqEndPicker.SelectedDate = null;
        IssueMsgQueryRepBegPicker.SelectedDate = null;
        IssueMsgQueryRepEndPicker.SelectedDate = null;
        IssueMsgQuerySourceIDBox.Text = "";
        IssueMsgQueryDestIDBox.Text = "";
        IssueMsgQueryMsgCodeBox.Text = "";
        IssueMsgQueryJsonRequestBox.Text = "";
        IssueMsgQueryJsonReplyBox.Text = "";
    }

    private void CopyIssueMsgQueryStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(IssueMsgQueryStatusText.Text)) Clipboard.SetText(IssueMsgQueryStatusText.Text);
    }

    private async void IssueMsgQuerySearchButton_Click(object sender, RoutedEventArgs e) => await SearchIssueMsgQueryAsync();

    /// <summary>Calls POST /api/SignedDataMsgDBs/QuerySignedDataMsgDB and binds the returned
    /// List&lt;SignedDataMsgDB&gt; straight to IssueMsgQueryResultsGrid (no wrapper row type needed -
    /// SignedDataMsgDB's own properties are already flat enough to bind directly; the two large JSON blobs
    /// are shown via RowDetailsTemplate instead of grid columns).</summary>
    private async Task SearchIssueMsgQueryAsync()
    {
        IssueMsgQueryStatusText.Text = "查詢中...";
        IssueMsgQueryResultsGrid.ItemsSource = null;

        // RequestDateTimeBegin/ReplyDateTimeBegin are taken as-picked (midnight of that day), but the
        // *End dates are pushed to the very end of that day - SignedDataMsgDBQuery's End fields are real
        // DateTime? values compared with <=, not yyyyMMdd-string dates, so leaving an End date at midnight
        // would silently exclude every record from later that same day.
        var request = new NIECheckCommon.Models.SignedDataMsgDBQuery
        {
            RequestDateTimeBegin = IssueMsgQueryReqBegPicker.SelectedDate,
            RequestDateTimeEnd = IssueMsgQueryReqEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            ReplyDateTimeBegin = IssueMsgQueryRepBegPicker.SelectedDate,
            ReplyDateTimeEnd = IssueMsgQueryRepEndPicker.SelectedDate?.Date.AddDays(1).AddTicks(-1),
            sourceID = IssueMsgQuerySourceIDBox.Text.Trim(),
            destID = IssueMsgQueryDestIDBox.Text.Trim(),
            msgCode = IssueMsgQueryMsgCodeBox.Text.Trim(),
            msgJsonRequest = IssueMsgQueryJsonRequestBox.Text.Trim(),
            msgJsonReply = IssueMsgQueryJsonReplyBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/SignedDataMsgDBs/QuerySignedDataMsgDB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                IssueMsgQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.SignedDataMsgDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                IssueMsgQueryStatusText.Text = "回應內容為空。";
                return;
            }

            IssueMsgQueryResultsGrid.ItemsSource = result;
            IssueMsgQueryStatusText.Text = $"共 {result.Count} 筆訊息（點選一列可展開完整 JSON 內容）。";
        }
        catch (HttpRequestException ex)
        {
            IssueMsgQueryStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            IssueMsgQueryStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            IssueMsgQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // PresentOneBank - calls GET api/Issue/PresentOneBank?payeeBkCod=...&nextDay=... (IssueController.cs
    // in the NIECheck project). Generates/uploads the提示交換明細檔 (clearing file) for one bank and, on
    // success, notifies that bank via SendPresentOneBank; the response body either way is
    // ECheck.Models.API09.UserUnsignedData. On a validation failure before any of that
    // (payeeBkCod missing/wrong length) the controller returns BadRequest(string) instead - a bare string
    // return type, so ASP.NET Core's StringOutputFormatter writes it as plain unquoted text rather than
    // JSON (same gotcha as NIAdminV1Pane's HGetNIBankECheckDictionaryFieldAsync) - so the error path below
    // tries to parse the body as UserUnsignedData first and falls back to showing it verbatim. ----

    private async void PresentOneBankSubmitButton_Click(object sender, RoutedEventArgs e)
    {
        PresentOneBankStatusText.Text = "";
        PresentOneBankResultText.Text = "尚未送出。";

        var payeeBkCod = PresentOneBankPayeeBkCodBox.Text.Trim();
        if (payeeBkCod.Length != 7)
        {
            PresentOneBankStatusText.Text = "提示行代號必須為 7 碼數字（3碼銀行代碼+4碼分行代碼）。";
            return;
        }

        if (PresentOneBankNextDayPicker.SelectedDate is not { } nextDayDate)
        {
            PresentOneBankStatusText.Text = "請選擇提示交換日。";
            return;
        }
        var nextDay = nextDayDate.ToString("yyyyMMdd");

        PresentOneBankSubmitButton.IsEnabled = false;
        PresentOneBankStatusText.Text = "送出中...";
        try
        {
            var url = "api/Issue/PresentOneBank?payeeBkCod=" + Uri.EscapeDataString(payeeBkCod)
                + "&nextDay=" + Uri.EscapeDataString(nextDay);
            using var response = await Client.GetAsync(url);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                PresentOneBankStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";

                // The BadRequest body is sometimes a plain string (payeeBkCod missing/wrong length) and
                // sometimes a JSON UserUnsignedData (bank not found) - see this method group's own doc
                // comment above. Try JSON first and fall back to the raw text.
                ECheck.Models.API09.UserUnsignedData? errorResult = null;
                try
                {
                    errorResult = JsonSerializer.Deserialize<ECheck.Models.API09.UserUnsignedData>(rawBody, JsonOptions);
                }
                catch (JsonException)
                {
                    // Not JSON - fall through and show rawBody as-is below.
                }
                PresentOneBankResultText.Text = errorResult is not null
                    ? DescribePresentOneBankResult(errorResult)
                    : rawBody;
                return;
            }

            var result = JsonSerializer.Deserialize<ECheck.Models.API09.UserUnsignedData>(rawBody, JsonOptions);
            PresentOneBankStatusText.Text = "送出成功。";
            PresentOneBankResultText.Text = DescribePresentOneBankResult(result);

            // ✅ 將 PresentOneBank 的回傳結果原樣當作 SendPresentOneBank 的輸入，destId 固定傳空字串。
            //if (result is not null)
            //{
            //    await SendPresentOneBankAsync(result);
            //}
        }
        catch (HttpRequestException ex)
        {
            PresentOneBankStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PresentOneBankStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            PresentOneBankStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            PresentOneBankSubmitButton.IsEnabled = true;
        }
    }

    private void CopyPresentOneBankResultButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(PresentOneBankResultText.Text)) Clipboard.SetText(PresentOneBankResultText.Text);
    }

    /// <summary>Formats PresentOneBank's ECheck.Models.API09.UserUnsignedData response for display.</summary>
    private static string DescribePresentOneBankResult(ECheck.Models.API09.UserUnsignedData? result)
    {
        if (result is null)
        {
            return "回應無法解析。";
        }

        return "提示行代號 payeeBkCod：" + result.payeeBkCod + "\n"
            + "提示交換日 prsnClrgD：" + result.prsnClrgD + "\n"
            + "應提示交換筆數 prsnClrgN：" + result.prsnClrgN + "\n"
            + "應提示交換總金額 prsnClrgTotal：" + result.prsnClrgTotal + "\n"
            + "FTP 連結 IP prsnClrgFTP：" + result.prsnClrgFTP + "\n"
            + "FTP 應提示交換明細檔 prsnClrgFile：" + result.prsnClrgFile + "\n"
            + "應提示交換明細檔時間戳記 prsnClrgFileTime：" + result.prsnClrgFileTime + "\n"
            + "附言 comment：" + (result.comment ?? "(無)");
    }

    // ---------------------------------------------------------------------------------------------------
    // PaidOneBank - calls POST api/Issue/PaidOneBank?paidBkCod=...&nextDay=... (IssueController.cs in the
    // NIECheck project). Follows "單一分行提示作業(S1)" (PresentOneBank, above) in the menu, but is NOT a
    // mechanical drop-in replacement for it - confirmed by reading PaidOneBank/PaidOneBank0/SendPaidOneBank
    // in full, three real structural differences:
    //   1. [HttpPost], not [HttpGet] - same query-string-bound string params (paidBkCod/nextDay) though, so
    //      this handler POSTs with an empty body (AuthenticatedApiClient.PostAsync's own 1-arg overload
    //      defaults content to a blank StringContent) rather than GETting.
    //   2. PaidOneBank ALREADY calls SendPaidOneBank (the bank-notification step) internally within the
    //      same request, unlike PresentOneBank, which only builds/uploads the file and leaves notifying
    //      the bank as a separate, deliberately un-chained step (see PresentOneBankSubmitButton_Click's own
    //      commented-out SendPresentOneBankAsync call above). There is no separate "send" step for this
    //      panel to trigger - one click performs the whole round trip - so the button's label says so
    //      directly instead of implying a two-call "A → B" flow the way PresentOneBank's label does.
    //   3. The response type is NIECheckCommon.Models.ECheckModelsG.PaidInfoReqResponse (sourceID/destID/
    //      seqNo/txDateTime/rCode/rCodeDesc, via its base ECheckTransferResponseBase) - NOT
    //      ECheck.Models.API09/API11's UserUnsignedData - because PaidOneBank's own declared return type is
    //      ActionResult<PaidInfoReqResponse>, and that is what every path returns except two early-exit
    //      BadRequests that instead construct a NIECheckCommon.Models.ExchangeModels.SignedData9_1ResponseMsg
    //      (rCode "0372" 提回銀行代號不存在 when paidBkCod isn't a registered bank; rCode "0125" on an
    //      exception while building the outgoing request - see PaidOneBank's own code). That second type
    //      (via its own base SignedDataResponseMsgBase0) happens to share the same JSON property names for
    //      rCode/rCodeDesc/sourceID/destID with PaidInfoReqResponse, but names its own timestamp/txn-id
    //      fields differently (time/txNo vs txDateTime/seqNo) - so PaidOneBankResultDto below declares all
    //      of those names as optional, so either shape deserializes into it with rCode/rCodeDesc always
    //      populated, rather than needing a raw-text fallback the way PresentOneBankSubmitButton_Click's own
    //      error path does for its own (unrelated) bare-string BadRequest case.
    // ---------------------------------------------------------------------------------------------------

    private async void PaidOneBankSubmitButton_Click(object sender, RoutedEventArgs e)
    {
        PaidOneBankStatusText.Text = "";
        PaidOneBankResultText.Text = "尚未送出。";

        var paidBkCod = PaidOneBankPaidBkCodBox.Text.Trim();
        if (paidBkCod.Length != 7)
        {
            PaidOneBankStatusText.Text = "提回行代號必須為 7 碼數字（3碼銀行代碼+4碼分行代碼）。";
            return;
        }

        if (PaidOneBankNextDayPicker.SelectedDate is not { } nextDayDate)
        {
            PaidOneBankStatusText.Text = "請選擇提回交換日。";
            return;
        }
        var nextDay = nextDayDate.ToString("yyyyMMdd");

        PaidOneBankSubmitButton.IsEnabled = false;
        PaidOneBankStatusText.Text = "送出中...";
        try
        {
            var url = "api/Issue/PaidOneBank?paidBkCod=" + Uri.EscapeDataString(paidBkCod)
                + "&nextDay=" + Uri.EscapeDataString(nextDay);
            using var response = await Client.PostAsync(url);
            var rawBody = await response.Content.ReadAsStringAsync();

            PaidOneBankResultDto? result = null;
            try
            {
                result = JsonSerializer.Deserialize<PaidOneBankResultDto>(rawBody, JsonOptions);
            }
            catch (JsonException)
            {
                // Not JSON - fall through and show rawBody as-is below.
            }

            if (!response.IsSuccessStatusCode)
            {
                PaidOneBankStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                PaidOneBankResultText.Text = result is not null ? DescribePaidOneBankResult(result) : rawBody;
                return;
            }

            PaidOneBankStatusText.Text = "送出成功。";
            PaidOneBankResultText.Text = result is not null ? DescribePaidOneBankResult(result) : rawBody;
        }
        catch (HttpRequestException ex)
        {
            PaidOneBankStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            PaidOneBankStatusText.Text = "要求逾時。";
        }
        finally
        {
            PaidOneBankSubmitButton.IsEnabled = true;
        }
    }

    private void CopyPaidOneBankResultButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(PaidOneBankResultText.Text)) Clipboard.SetText(PaidOneBankResultText.Text);
    }

    /// <summary>
    /// Client-side shape for PaidOneBank's response body, covering both of its two possible server-side
    /// types - see this section's own doc comment above for the full explanation. All properties are
    /// optional so either shape round-trips with at least rCode/rCodeDesc populated; txDateTime/seqNo are
    /// PaidInfoReqResponse's own field names, time/txNo are SignedData9_1ResponseMsg's - never both at once.
    /// </summary>
    private sealed class PaidOneBankResultDto
    {
        public string? sourceID { get; set; }
        public string? destID { get; set; }
        public string? seqNo { get; set; }
        public string? txDateTime { get; set; }
        public string? time { get; set; }
        public string? txNo { get; set; }
        public string? rCode { get; set; }
        public string? rCodeDesc { get; set; }
    }

    /// <summary>Formats PaidOneBank's response (see PaidOneBankResultDto) for display.</summary>
    private static string DescribePaidOneBankResult(PaidOneBankResultDto result)
    {
        var lines = new List<string>
        {
            "回應代碼 rCode：" + (result.rCode ?? "(無)"),
            "回應代碼說明 rCodeDesc：" + (result.rCodeDesc ?? "(無)"),
            "發送行代號 sourceID：" + (result.sourceID ?? "(無)"),
            "目的行代號 destID：" + (result.destID ?? "(無)"),
        };
        if (result.seqNo is not null) lines.Add("系統交易編號 seqNo：" + result.seqNo);
        if (result.txDateTime is not null) lines.Add("交易日期時間 txDateTime：" + result.txDateTime);
        if (result.txNo is not null) lines.Add("API 交易唯一編號 txNo：" + result.txNo);
        if (result.time is not null) lines.Add("訊息發送時間 time：" + result.time);
        return string.Join("\n", lines);
    }

    // ----------------------------------------------------------------------------------------------
    // EC01 參加銀行總行代碼 CRUD/查詢 (api/Ec01BankDetails/*) - see Ec01BankDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // BankCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc01Id;
    private bool _suppressEc01SelectionHandling;

    private void Ec01ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is not Telerik.Windows.Controls.GridViewDataColumn dataColumn) return;

        if (typeof(NIECheckCommon.Models.Ec01BankDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
        else if (dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec01BankDetailDB.BankCode))
        {
            // BankCode is a long (not string) so FixedWidthSerializerByteAware can zero-pad it on the way
            // out to the real EC01 batch file - but that also means the raw numeric value itself has no
            // leading zero (170089, not 0170089). Pad it back for display, same width as the [StringLength]
            // on the model (7 digits) - the stored/transmitted value is unaffected, this is formatting only.
            dataColumn.DataFormatString = "{0:D7}";
        }
    }

    private void Ec01FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc01Async();
    }

    private async void Ec01SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc01Async();

    /// <summary>Calls POST /api/Ec01BankDetails/Query (Ec01BankDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc01Async()
    {
        Ec01ContentStatusText.Text = "查詢中...";
        Ec01ResultsGrid.ItemsSource = null;

        var request = new Ec01QueryFilter
        {
            BankCode = long.TryParse(Ec01BankCodeFilterBox.Text.Trim(), out var filterBankCode) ? filterBankCode : (long?)null,
            BankName = string.IsNullOrWhiteSpace(Ec01BankNameFilterBox.Text) ? null : Ec01BankNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec01ActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec01DeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec01BankDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec01ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec01BankDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec01ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec01ResultsGrid.ItemsSource = result;
            Ec01ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec01ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec01ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec01ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec01ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc01SelectionHandling) return;

        if (Ec01ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec01BankDetailDB row)
        {
            return;
        }

        _editingEc01Id = row.Id;
        Ec01EditModeText.Text = $"編輯中：Id={row.Id}, BankCode={row.BankCode:D7}";
        Ec01BankCodeBox.Text = row.BankCode.ToString("D7");
        Ec01BankNameBox.Text = row.BankName;
        Ec01ActivateDateBox.Text = row.ActivateDate?.ToString() ?? "";
        Ec01DeactivateDateBox.Text = row.DeactivateDate?.ToString() ?? "";

        Ec01FormStatusText.Text = "";
        Ec01SaveButton.Content = "儲存";
        Ec01DeleteButton.IsEnabled = true;
    }

    private void Ec01NewButton_Click(object sender, RoutedEventArgs e) => ResetEc01Form();

    private void ResetEc01Form()
    {
        _editingEc01Id = null;
        Ec01EditModeText.Text = "新增記錄";
        Ec01BankCodeBox.Text = "";
        Ec01BankNameBox.Text = "";
        Ec01ActivateDateBox.Text = "";
        Ec01DeactivateDateBox.Text = "";
        Ec01FormStatusText.Text = "";
        Ec01SaveButton.Content = "新增";
        Ec01DeleteButton.IsEnabled = false;

        _suppressEc01SelectionHandling = true;
        Ec01ResultsGrid.SelectedItem = null;
        _suppressEc01SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec01BankDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc01FromForm(long id, out NIECheckCommon.Models.Ec01BankDetailDB? result, out string error)
    {
        error = "";
        result = null;

        if (!long.TryParse(Ec01BankCodeBox.Text.Trim(), out var bankCode))
        {
            error = "參加銀行代號(7碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var bankName = Ec01BankNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(bankName))
        {
            error = "參加銀行名稱為必填。";
            result = null;
            return false;
        }
        long? activateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec01ActivateDateBox.Text))
        {
            if (!long.TryParse(Ec01ActivateDateBox.Text.Trim(), out var activateDateParsed))
            {
                error = "啟用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            activateDate = activateDateParsed;
        }
        long? deactivateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec01DeactivateDateBox.Text))
        {
            if (!long.TryParse(Ec01DeactivateDateBox.Text.Trim(), out var deactivateDateParsed))
            {
                error = "停用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            deactivateDate = deactivateDateParsed;
        }

        result = new NIECheckCommon.Models.Ec01BankDetailDB
        {
            Id = id,
            BankCode = bankCode,
            BankName = bankName,
            ActivateDate = activateDate,
            DeactivateDate = deactivateDate,
        };
        return true;
    }

    private async void Ec01SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec01FormStatusText.Text = "";

        if (!TryBuildEc01FromForm(_editingEc01Id ?? 0, out var request, out var error) || request is null)
        {
            Ec01FormStatusText.Text = error;
            return;
        }

        if (_editingEc01Id is null)
        {
            await AddEc01Async(request);
        }
        else
        {
            await UpdateEc01Async(_editingEc01Id.Value, request);
        }
    }

    private void Ec01CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec01FormStatusText.Text)) Clipboard.SetText(Ec01FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec01BankDetails/Create (Ec01BankDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec01BankDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate BankCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc01Async(NIECheckCommon.Models.Ec01BankDetailDB request)
    {
        Ec01SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec01BankDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec01FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc01Form();
            await SearchEc01Async();
        }
        catch (HttpRequestException ex)
        {
            Ec01FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec01FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec01SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec01BankDetails/Update/{id} (Ec01BankDetailsController.cs).</summary>
    private async Task UpdateEc01Async(long id, NIECheckCommon.Models.Ec01BankDetailDB request)
    {
        Ec01SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec01BankDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec01FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc01Form();
            await SearchEc01Async();
        }
        catch (HttpRequestException ex)
        {
            Ec01FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec01FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec01SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec01BankDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec01DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc01Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec01DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec01BankDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec01FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc01Form();
            await SearchEc01Async();
        }
        catch (HttpRequestException ex)
        {
            Ec01FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec01FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec01DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC02 參加銀行分行代碼 CRUD/查詢 (api/Ec02BranchDetails/*) - see Ec02BranchDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // BranchCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc02Id;
    private bool _suppressEc02SelectionHandling;

    private void Ec02ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is not Telerik.Windows.Controls.GridViewDataColumn dataColumn) return;

        if (typeof(NIECheckCommon.Models.Ec02BranchDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
        else if (dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec02BranchDetailDB.BranchCode)
            || dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec02BranchDetailDB.HeadBankCode))
        {
            // Same reasoning as Ec01ResultsGrid_AutoGeneratingColumn's BankCode branch: both are 7-digit
            // codes stored as long, so the leading zero (e.g. 0170089) only survives as formatting, not
            // in the underlying numeric value (170089).
            dataColumn.DataFormatString = "{0:D7}";
        }
    }

    private void Ec02FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc02Async();
    }

    private async void Ec02SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc02Async();

    /// <summary>Calls POST /api/Ec02BranchDetails/Query (Ec02BranchDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc02Async()
    {
        Ec02ContentStatusText.Text = "查詢中...";
        Ec02ResultsGrid.ItemsSource = null;

        var request = new Ec02QueryFilter
        {
            BranchCode = long.TryParse(Ec02BranchCodeFilterBox.Text.Trim(), out var filterBranchCode) ? filterBranchCode : (long?)null,
            HeadBankCode = long.TryParse(Ec02HeadBankCodeFilterBox.Text.Trim(), out var filterHeadBankCode) ? filterHeadBankCode : (long?)null,
            BranchShortName = string.IsNullOrWhiteSpace(Ec02BranchShortNameFilterBox.Text) ? null : Ec02BranchShortNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec02ActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec02DeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
            ExchangeZoneCode = long.TryParse(Ec02ExchangeZoneCodeFilterBox.Text.Trim(), out var filterExchangeZoneCode) ? filterExchangeZoneCode : (long?)null,
            CityCode = long.TryParse(Ec02CityCodeFilterBox.Text.Trim(), out var filterCityCode) ? filterCityCode : (long?)null,
            SyncWithHeadBank = string.IsNullOrWhiteSpace(Ec02SyncWithHeadBankFilterBox.Text) ? null : Ec02SyncWithHeadBankFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec02BranchDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec02ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec02BranchDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec02ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec02ResultsGrid.ItemsSource = result;
            Ec02ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec02ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec02ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec02ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec02ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc02SelectionHandling) return;

        if (Ec02ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec02BranchDetailDB row)
        {
            return;
        }

        _editingEc02Id = row.Id;
        Ec02EditModeText.Text = $"編輯中：Id={row.Id}, BranchCode={row.BranchCode:D7}";
        Ec02BranchCodeBox.Text = row.BranchCode.ToString("D7");
        Ec02HeadBankCodeBox.Text = row.HeadBankCode.ToString("D7");
        Ec02BranchShortNameBox.Text = row.BranchShortName;
        Ec02ActivateDateBox.Text = row.ActivateDate?.ToString() ?? "";
        Ec02DeactivateDateBox.Text = row.DeactivateDate?.ToString() ?? "";
        Ec02ExchangeZoneCodeBox.Text = row.ExchangeZoneCode.ToString();
        Ec02CityCodeBox.Text = row.CityCode.ToString();
        Ec02SyncWithHeadBankBox.Text = row.SyncWithHeadBank;

        Ec02FormStatusText.Text = "";
        Ec02SaveButton.Content = "儲存";
        Ec02DeleteButton.IsEnabled = true;
    }

    private void Ec02NewButton_Click(object sender, RoutedEventArgs e) => ResetEc02Form();

    private void ResetEc02Form()
    {
        _editingEc02Id = null;
        Ec02EditModeText.Text = "新增記錄";
        Ec02BranchCodeBox.Text = "";
        Ec02HeadBankCodeBox.Text = "";
        Ec02BranchShortNameBox.Text = "";
        Ec02ActivateDateBox.Text = "";
        Ec02DeactivateDateBox.Text = "";
        Ec02ExchangeZoneCodeBox.Text = "";
        Ec02CityCodeBox.Text = "";
        Ec02SyncWithHeadBankBox.Text = "Y";
        Ec02FormStatusText.Text = "";
        Ec02SaveButton.Content = "新增";
        Ec02DeleteButton.IsEnabled = false;

        _suppressEc02SelectionHandling = true;
        Ec02ResultsGrid.SelectedItem = null;
        _suppressEc02SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec02BranchDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc02FromForm(long id, out NIECheckCommon.Models.Ec02BranchDetailDB? result, out string error)
    {
        error = "";
        result = null;

        if (!long.TryParse(Ec02BranchCodeBox.Text.Trim(), out var branchCode))
        {
            error = "分行代號(7碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec02HeadBankCodeBox.Text.Trim(), out var headBankCode))
        {
            error = "總行代號(7碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var branchShortName = Ec02BranchShortNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(branchShortName))
        {
            error = "分行簡稱為必填。";
            result = null;
            return false;
        }
        long? activateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec02ActivateDateBox.Text))
        {
            if (!long.TryParse(Ec02ActivateDateBox.Text.Trim(), out var activateDateParsed))
            {
                error = "啟用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            activateDate = activateDateParsed;
        }
        long? deactivateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec02DeactivateDateBox.Text))
        {
            if (!long.TryParse(Ec02DeactivateDateBox.Text.Trim(), out var deactivateDateParsed))
            {
                error = "停用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            deactivateDate = deactivateDateParsed;
        }
        if (!long.TryParse(Ec02ExchangeZoneCodeBox.Text.Trim(), out var exchangeZoneCode))
        {
            error = "交換所代號(2碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec02CityCodeBox.Text.Trim(), out var cityCode))
        {
            error = "縣市代碼(5碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var syncWithHeadBank = Ec02SyncWithHeadBankBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(syncWithHeadBank))
        {
            error = "與總行同步(Y/N)為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec02BranchDetailDB
        {
            Id = id,
            BranchCode = branchCode,
            HeadBankCode = headBankCode,
            BranchShortName = branchShortName,
            ActivateDate = activateDate,
            DeactivateDate = deactivateDate,
            ExchangeZoneCode = exchangeZoneCode,
            CityCode = cityCode,
            SyncWithHeadBank = syncWithHeadBank,
        };
        return true;
    }

    private async void Ec02SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec02FormStatusText.Text = "";

        if (!TryBuildEc02FromForm(_editingEc02Id ?? 0, out var request, out var error) || request is null)
        {
            Ec02FormStatusText.Text = error;
            return;
        }

        if (_editingEc02Id is null)
        {
            await AddEc02Async(request);
        }
        else
        {
            await UpdateEc02Async(_editingEc02Id.Value, request);
        }
    }

    private void Ec02CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec02FormStatusText.Text)) Clipboard.SetText(Ec02FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec02BranchDetails/Create (Ec02BranchDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec02BranchDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate BranchCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc02Async(NIECheckCommon.Models.Ec02BranchDetailDB request)
    {
        Ec02SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec02BranchDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec02FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc02Form();
            await SearchEc02Async();
        }
        catch (HttpRequestException ex)
        {
            Ec02FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec02FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec02SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec02BranchDetails/Update/{id} (Ec02BranchDetailsController.cs).</summary>
    private async Task UpdateEc02Async(long id, NIECheckCommon.Models.Ec02BranchDetailDB request)
    {
        Ec02SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec02BranchDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec02FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc02Form();
            await SearchEc02Async();
        }
        catch (HttpRequestException ex)
        {
            Ec02FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec02FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec02SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec02BranchDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec02DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc02Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec02DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec02BranchDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec02FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc02Form();
            await SearchEc02Async();
        }
        catch (HttpRequestException ex)
        {
            Ec02FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec02FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec02DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC03 手續費代碼 CRUD/查詢 (api/Ec03FeeCodeDetails/*) - see Ec03FeeCodeDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // FeeCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc03Id;
    private bool _suppressEc03SelectionHandling;

    private void Ec03ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec03FeeCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec03FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc03Async();
    }

    private async void Ec03SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc03Async();

    /// <summary>Calls POST /api/Ec03FeeCodeDetails/Query (Ec03FeeCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc03Async()
    {
        Ec03ContentStatusText.Text = "查詢中...";
        Ec03ResultsGrid.ItemsSource = null;

        var request = new Ec03QueryFilter
        {
            FeeCode = long.TryParse(Ec03FeeCodeFilterBox.Text.Trim(), out var filterFeeCode) ? filterFeeCode : (long?)null,
            ItemName = string.IsNullOrWhiteSpace(Ec03ItemNameFilterBox.Text) ? null : Ec03ItemNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec03ActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            Remark = string.IsNullOrWhiteSpace(Ec03RemarkFilterBox.Text) ? null : Ec03RemarkFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec03FeeCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec03ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec03FeeCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec03ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec03ResultsGrid.ItemsSource = result;
            Ec03ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec03ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec03ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec03ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec03ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc03SelectionHandling) return;

        if (Ec03ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec03FeeCodeDetailDB row)
        {
            return;
        }

        _editingEc03Id = row.Id;
        Ec03EditModeText.Text = $"編輯中：Id={row.Id}, FeeCode={row.FeeCode}";
        Ec03FeeCodeBox.Text = row.FeeCode.ToString();
        Ec03ItemNameBox.Text = row.ItemName;
        Ec03IssuerFeeSignBox.Text = row.IssuerFeeSign;
        Ec03IssuerFeeBox.Text = row.IssuerFee.ToString();
        Ec03DiscountIssuerFeeSignBox.Text = row.DiscountIssuerFeeSign;
        Ec03DiscountIssuerFeeBox.Text = row.DiscountIssuerFee.ToString();
        Ec03ReceiverFeeSignBox.Text = row.ReceiverFeeSign;
        Ec03ReceiverFeeBox.Text = row.ReceiverFee.ToString();
        Ec03DiscountReceiverFeeSignBox.Text = row.DiscountReceiverFeeSign;
        Ec03DiscountReceiverFeeBox.Text = row.DiscountReceiverFee.ToString();
        Ec03ClearingFeeSignBox.Text = row.ClearingFeeSign;
        Ec03ClearingFeeBox.Text = row.ClearingFee.ToString();
        Ec03DiscountClearingFeeSignBox.Text = row.DiscountClearingFeeSign;
        Ec03DiscountClearingFeeBox.Text = row.DiscountClearingFee.ToString();
        Ec03ActivateDateBox.Text = row.ActivateDate?.ToString() ?? "";
        Ec03RemarkBox.Text = row.Remark;

        Ec03FormStatusText.Text = "";
        Ec03SaveButton.Content = "儲存";
        Ec03DeleteButton.IsEnabled = true;
    }

    private void Ec03NewButton_Click(object sender, RoutedEventArgs e) => ResetEc03Form();

    private void ResetEc03Form()
    {
        _editingEc03Id = null;
        Ec03EditModeText.Text = "新增記錄";
        Ec03FeeCodeBox.Text = "";
        Ec03ItemNameBox.Text = "";
        Ec03IssuerFeeSignBox.Text = "+";
        Ec03IssuerFeeBox.Text = "";
        Ec03DiscountIssuerFeeSignBox.Text = "+";
        Ec03DiscountIssuerFeeBox.Text = "";
        Ec03ReceiverFeeSignBox.Text = "+";
        Ec03ReceiverFeeBox.Text = "";
        Ec03DiscountReceiverFeeSignBox.Text = "+";
        Ec03DiscountReceiverFeeBox.Text = "";
        Ec03ClearingFeeSignBox.Text = "+";
        Ec03ClearingFeeBox.Text = "";
        Ec03DiscountClearingFeeSignBox.Text = "+";
        Ec03DiscountClearingFeeBox.Text = "";
        Ec03ActivateDateBox.Text = "";
        Ec03RemarkBox.Text = "";
        Ec03FormStatusText.Text = "";
        Ec03SaveButton.Content = "新增";
        Ec03DeleteButton.IsEnabled = false;

        _suppressEc03SelectionHandling = true;
        Ec03ResultsGrid.SelectedItem = null;
        _suppressEc03SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec03FeeCodeDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc03FromForm(long id, out NIECheckCommon.Models.Ec03FeeCodeDetailDB? result, out string error)
    {
        error = "";
        result = null;

        if (!long.TryParse(Ec03FeeCodeBox.Text.Trim(), out var feeCode))
        {
            error = "手續費代號(3碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var itemName = Ec03ItemNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(itemName))
        {
            error = "交易項目名稱為必填。";
            result = null;
            return false;
        }
        var issuerFeeSign = Ec03IssuerFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(issuerFeeSign))
        {
            error = "發動行手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03IssuerFeeBox.Text.Trim(), out var issuerFee))
        {
            error = "發動行手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        var discountIssuerFeeSign = Ec03DiscountIssuerFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(discountIssuerFeeSign))
        {
            error = "折扣後發動行手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03DiscountIssuerFeeBox.Text.Trim(), out var discountIssuerFee))
        {
            error = "折扣後發動行手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        var receiverFeeSign = Ec03ReceiverFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(receiverFeeSign))
        {
            error = "接收行手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03ReceiverFeeBox.Text.Trim(), out var receiverFee))
        {
            error = "接收行手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        var discountReceiverFeeSign = Ec03DiscountReceiverFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(discountReceiverFeeSign))
        {
            error = "折扣後接收行手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03DiscountReceiverFeeBox.Text.Trim(), out var discountReceiverFee))
        {
            error = "折扣後接收行手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        var clearingFeeSign = Ec03ClearingFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(clearingFeeSign))
        {
            error = "交換所手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03ClearingFeeBox.Text.Trim(), out var clearingFee))
        {
            error = "交換所手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        var discountClearingFeeSign = Ec03DiscountClearingFeeSignBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(discountClearingFeeSign))
        {
            error = "折扣後交換所手續費正負號(+/-)為必填。";
            result = null;
            return false;
        }
        if (!long.TryParse(Ec03DiscountClearingFeeBox.Text.Trim(), out var discountClearingFee))
        {
            error = "折扣後交換所手續費為必填且必須為數字。";
            result = null;
            return false;
        }
        long? activateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec03ActivateDateBox.Text))
        {
            if (!long.TryParse(Ec03ActivateDateBox.Text.Trim(), out var activateDateParsed))
            {
                error = "啟用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            activateDate = activateDateParsed;
        }
        var remark = Ec03RemarkBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(remark))
        {
            error = "備註為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec03FeeCodeDetailDB
        {
            Id = id,
            FeeCode = feeCode,
            ItemName = itemName,
            IssuerFeeSign = issuerFeeSign,
            IssuerFee = issuerFee,
            DiscountIssuerFeeSign = discountIssuerFeeSign,
            DiscountIssuerFee = discountIssuerFee,
            ReceiverFeeSign = receiverFeeSign,
            ReceiverFee = receiverFee,
            DiscountReceiverFeeSign = discountReceiverFeeSign,
            DiscountReceiverFee = discountReceiverFee,
            ClearingFeeSign = clearingFeeSign,
            ClearingFee = clearingFee,
            DiscountClearingFeeSign = discountClearingFeeSign,
            DiscountClearingFee = discountClearingFee,
            ActivateDate = activateDate,
            Remark = remark,
        };
        return true;
    }

    private async void Ec03SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec03FormStatusText.Text = "";

        if (!TryBuildEc03FromForm(_editingEc03Id ?? 0, out var request, out var error) || request is null)
        {
            Ec03FormStatusText.Text = error;
            return;
        }

        if (_editingEc03Id is null)
        {
            await AddEc03Async(request);
        }
        else
        {
            await UpdateEc03Async(_editingEc03Id.Value, request);
        }
    }

    private void Ec03CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec03FormStatusText.Text)) Clipboard.SetText(Ec03FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec03FeeCodeDetails/Create (Ec03FeeCodeDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec03FeeCodeDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate FeeCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc03Async(NIECheckCommon.Models.Ec03FeeCodeDetailDB request)
    {
        Ec03SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec03FeeCodeDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec03FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc03Form();
            await SearchEc03Async();
        }
        catch (HttpRequestException ex)
        {
            Ec03FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec03FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec03SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec03FeeCodeDetails/Update/{id} (Ec03FeeCodeDetailsController.cs).</summary>
    private async Task UpdateEc03Async(long id, NIECheckCommon.Models.Ec03FeeCodeDetailDB request)
    {
        Ec03SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec03FeeCodeDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec03FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc03Form();
            await SearchEc03Async();
        }
        catch (HttpRequestException ex)
        {
            Ec03FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec03FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec03SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec03FeeCodeDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec03DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc03Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec03DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec03FeeCodeDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec03FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc03Form();
            await SearchEc03Async();
        }
        catch (HttpRequestException ex)
        {
            Ec03FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec03FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec03DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC04 交易回應代碼 CRUD/查詢 (api/Ec04ErrorCodeDetails/*) - see Ec04ErrorCodeDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // (TxCategoryCode, StatusCode, TxErrorCode)) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc04Id;
    private bool _suppressEc04SelectionHandling;

    private void Ec04ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec04ErrorCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec04FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc04Async();
    }

    private async void Ec04SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc04Async();

    /// <summary>Calls POST /api/Ec04ErrorCodeDetails/Query (Ec04ErrorCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc04Async()
    {
        Ec04ContentStatusText.Text = "查詢中...";
        Ec04ResultsGrid.ItemsSource = null;

        var request = new Ec04QueryFilter
        {
            TxCategoryCode = string.IsNullOrWhiteSpace(Ec04TxCategoryCodeFilterBox.Text) ? null : Ec04TxCategoryCodeFilterBox.Text.Trim(),
            StatusCode = string.IsNullOrWhiteSpace(Ec04StatusCodeFilterBox.Text) ? null : Ec04StatusCodeFilterBox.Text.Trim(),
            TxErrorCode = string.IsNullOrWhiteSpace(Ec04TxErrorCodeFilterBox.Text) ? null : Ec04TxErrorCodeFilterBox.Text.Trim(),
            Description = string.IsNullOrWhiteSpace(Ec04DescriptionFilterBox.Text) ? null : Ec04DescriptionFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec04ErrorCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec04ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec04ErrorCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec04ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec04ResultsGrid.ItemsSource = result;
            Ec04ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec04ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec04ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec04ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec04ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc04SelectionHandling) return;

        if (Ec04ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec04ErrorCodeDetailDB row)
        {
            return;
        }

        _editingEc04Id = row.Id;
        Ec04EditModeText.Text = $"編輯中：Id={row.Id}, TxCategoryCode={row.TxCategoryCode}";
        Ec04TxCategoryCodeBox.Text = row.TxCategoryCode;
        Ec04StatusCodeBox.Text = row.StatusCode;
        Ec04TxErrorCodeBox.Text = row.TxErrorCode;
        Ec04DescriptionBox.Text = row.Description;

        Ec04FormStatusText.Text = "";
        Ec04SaveButton.Content = "儲存";
        Ec04DeleteButton.IsEnabled = true;
    }

    private void Ec04NewButton_Click(object sender, RoutedEventArgs e) => ResetEc04Form();

    private void ResetEc04Form()
    {
        _editingEc04Id = null;
        Ec04EditModeText.Text = "新增記錄";
        Ec04TxCategoryCodeBox.Text = "";
        Ec04StatusCodeBox.Text = "";
        Ec04TxErrorCodeBox.Text = "";
        Ec04DescriptionBox.Text = "";
        Ec04FormStatusText.Text = "";
        Ec04SaveButton.Content = "新增";
        Ec04DeleteButton.IsEnabled = false;

        _suppressEc04SelectionHandling = true;
        Ec04ResultsGrid.SelectedItem = null;
        _suppressEc04SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec04ErrorCodeDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc04FromForm(long id, out NIECheckCommon.Models.Ec04ErrorCodeDetailDB? result, out string error)
    {
        error = "";
        result = null;

        var txCategoryCode = Ec04TxCategoryCodeBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(txCategoryCode))
        {
            error = "交易類別代碼(4碼)為必填。";
            result = null;
            return false;
        }
        var statusCode = Ec04StatusCodeBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(statusCode))
        {
            error = "狀態碼(E=error/I=info)為必填。";
            result = null;
            return false;
        }
        var txErrorCode = Ec04TxErrorCodeBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(txErrorCode))
        {
            error = "交易回應代碼(4碼)為必填。";
            result = null;
            return false;
        }
        var description = Ec04DescriptionBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            error = "交易狀況說明為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec04ErrorCodeDetailDB
        {
            Id = id,
            TxCategoryCode = txCategoryCode,
            StatusCode = statusCode,
            TxErrorCode = txErrorCode,
            Description = description,
        };
        return true;
    }

    private async void Ec04SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec04FormStatusText.Text = "";

        if (!TryBuildEc04FromForm(_editingEc04Id ?? 0, out var request, out var error) || request is null)
        {
            Ec04FormStatusText.Text = error;
            return;
        }

        if (_editingEc04Id is null)
        {
            await AddEc04Async(request);
        }
        else
        {
            await UpdateEc04Async(_editingEc04Id.Value, request);
        }
    }

    private void Ec04CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec04FormStatusText.Text)) Clipboard.SetText(Ec04FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec04ErrorCodeDetails/Create (Ec04ErrorCodeDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec04ErrorCodeDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate (TxCategoryCode, StatusCode, TxErrorCode)) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc04Async(NIECheckCommon.Models.Ec04ErrorCodeDetailDB request)
    {
        Ec04SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec04ErrorCodeDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec04FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc04Form();
            await SearchEc04Async();
        }
        catch (HttpRequestException ex)
        {
            Ec04FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec04FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec04SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec04ErrorCodeDetails/Update/{id} (Ec04ErrorCodeDetailsController.cs).</summary>
    private async Task UpdateEc04Async(long id, NIECheckCommon.Models.Ec04ErrorCodeDetailDB request)
    {
        Ec04SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec04ErrorCodeDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec04FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc04Form();
            await SearchEc04Async();
        }
        catch (HttpRequestException ex)
        {
            Ec04FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec04FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec04SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec04ErrorCodeDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec04DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc04Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec04DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec04ErrorCodeDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec04FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc04Form();
            await SearchEc04Async();
        }
        catch (HttpRequestException ex)
        {
            Ec04FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec04FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec04DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC05 申購用途代碼 CRUD/查詢 (api/Ec05PurposeCodeDetails/*) - see Ec05PurposeCodeDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // PurposeCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc05Id;
    private bool _suppressEc05SelectionHandling;

    private void Ec05ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec05PurposeCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec05FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc05Async();
    }

    private async void Ec05SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc05Async();

    /// <summary>Calls POST /api/Ec05PurposeCodeDetails/Query (Ec05PurposeCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc05Async()
    {
        Ec05ContentStatusText.Text = "查詢中...";
        Ec05ResultsGrid.ItemsSource = null;

        var request = new Ec05QueryFilter
        {
            PurposeCode = string.IsNullOrWhiteSpace(Ec05PurposeCodeFilterBox.Text) ? null : Ec05PurposeCodeFilterBox.Text.Trim(),
            PurposeName = string.IsNullOrWhiteSpace(Ec05PurposeNameFilterBox.Text) ? null : Ec05PurposeNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec05PurposeCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec05ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec05PurposeCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec05ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec05ResultsGrid.ItemsSource = result;
            Ec05ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec05ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec05ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec05ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec05ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc05SelectionHandling) return;

        if (Ec05ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec05PurposeCodeDetailDB row)
        {
            return;
        }

        _editingEc05Id = row.Id;
        Ec05EditModeText.Text = $"編輯中：Id={row.Id}, PurposeCode={row.PurposeCode}";
        Ec05PurposeCodeBox.Text = row.PurposeCode;
        Ec05PurposeNameBox.Text = row.PurposeName;

        Ec05FormStatusText.Text = "";
        Ec05SaveButton.Content = "儲存";
        Ec05DeleteButton.IsEnabled = true;
    }

    private void Ec05NewButton_Click(object sender, RoutedEventArgs e) => ResetEc05Form();

    private void ResetEc05Form()
    {
        _editingEc05Id = null;
        Ec05EditModeText.Text = "新增記錄";
        Ec05PurposeCodeBox.Text = "";
        Ec05PurposeNameBox.Text = "";
        Ec05FormStatusText.Text = "";
        Ec05SaveButton.Content = "新增";
        Ec05DeleteButton.IsEnabled = false;

        _suppressEc05SelectionHandling = true;
        Ec05ResultsGrid.SelectedItem = null;
        _suppressEc05SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec05PurposeCodeDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc05FromForm(long id, out NIECheckCommon.Models.Ec05PurposeCodeDetailDB? result, out string error)
    {
        error = "";
        result = null;

        var purposeCode = Ec05PurposeCodeBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(purposeCode))
        {
            error = "申購用途代碼(3碼)為必填。";
            result = null;
            return false;
        }
        var purposeName = Ec05PurposeNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(purposeName))
        {
            error = "申購用途名稱為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec05PurposeCodeDetailDB
        {
            Id = id,
            PurposeCode = purposeCode,
            PurposeName = purposeName,
        };
        return true;
    }

    private async void Ec05SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec05FormStatusText.Text = "";

        if (!TryBuildEc05FromForm(_editingEc05Id ?? 0, out var request, out var error) || request is null)
        {
            Ec05FormStatusText.Text = error;
            return;
        }

        if (_editingEc05Id is null)
        {
            await AddEc05Async(request);
        }
        else
        {
            await UpdateEc05Async(_editingEc05Id.Value, request);
        }
    }

    private void Ec05CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec05FormStatusText.Text)) Clipboard.SetText(Ec05FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec05PurposeCodeDetails/Create (Ec05PurposeCodeDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec05PurposeCodeDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate PurposeCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc05Async(NIECheckCommon.Models.Ec05PurposeCodeDetailDB request)
    {
        Ec05SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec05PurposeCodeDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec05FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc05Form();
            await SearchEc05Async();
        }
        catch (HttpRequestException ex)
        {
            Ec05FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec05FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec05SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec05PurposeCodeDetails/Update/{id} (Ec05PurposeCodeDetailsController.cs).</summary>
    private async Task UpdateEc05Async(long id, NIECheckCommon.Models.Ec05PurposeCodeDetailDB request)
    {
        Ec05SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec05PurposeCodeDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec05FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc05Form();
            await SearchEc05Async();
        }
        catch (HttpRequestException ex)
        {
            Ec05FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec05FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec05SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec05PurposeCodeDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec05DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc05Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec05DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec05PurposeCodeDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec05FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc05Form();
            await SearchEc05Async();
        }
        catch (HttpRequestException ex)
        {
            Ec05FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec05FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec05DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC06 交換區碼 CRUD/查詢 (api/Ec06ExchangeZoneDetails/*) - see Ec06ExchangeZoneDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // ExchangeZoneCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc06Id;
    private bool _suppressEc06SelectionHandling;

    private void Ec06ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec06ExchangeZoneDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec06FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc06Async();
    }

    private async void Ec06SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc06Async();

    /// <summary>Calls POST /api/Ec06ExchangeZoneDetails/Query (Ec06ExchangeZoneDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc06Async()
    {
        Ec06ContentStatusText.Text = "查詢中...";
        Ec06ResultsGrid.ItemsSource = null;

        var request = new Ec06QueryFilter
        {
            // CHANGE (2026-10-29): ExchangeZoneCode is now string (see Ec06QueryFilter in
            // EcCommonDataQueryModels.cs) - swapped the long.TryParse for the same
            // trim-or-null-if-blank pattern already used for ExchangeZoneName just below.
            ExchangeZoneCode = string.IsNullOrWhiteSpace(Ec06ExchangeZoneCodeFilterBox.Text) ? null : Ec06ExchangeZoneCodeFilterBox.Text.Trim(),
            ExchangeZoneName = string.IsNullOrWhiteSpace(Ec06ExchangeZoneNameFilterBox.Text) ? null : Ec06ExchangeZoneNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec06ExchangeZoneDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec06ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec06ExchangeZoneDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec06ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec06ResultsGrid.ItemsSource = result;
            Ec06ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec06ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec06ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec06ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec06ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc06SelectionHandling) return;

        if (Ec06ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec06ExchangeZoneDetailDB row)
        {
            return;
        }

        _editingEc06Id = row.Id;
        Ec06EditModeText.Text = $"編輯中：Id={row.Id}, ExchangeZoneCode={row.ExchangeZoneCode}";
        // CHANGE (2026-10-29): ExchangeZoneCode is now string - dropped the redundant .ToString()
        // (harmless on a string, but misleading leftover from when this was a long).
        Ec06ExchangeZoneCodeBox.Text = row.ExchangeZoneCode;
        Ec06ExchangeZoneNameBox.Text = row.ExchangeZoneName;

        Ec06FormStatusText.Text = "";
        Ec06SaveButton.Content = "儲存";
        Ec06DeleteButton.IsEnabled = true;
    }

    private void Ec06NewButton_Click(object sender, RoutedEventArgs e) => ResetEc06Form();

    private void ResetEc06Form()
    {
        _editingEc06Id = null;
        Ec06EditModeText.Text = "新增記錄";
        Ec06ExchangeZoneCodeBox.Text = "";
        Ec06ExchangeZoneNameBox.Text = "";
        Ec06FormStatusText.Text = "";
        Ec06SaveButton.Content = "新增";
        Ec06DeleteButton.IsEnabled = false;

        _suppressEc06SelectionHandling = true;
        Ec06ResultsGrid.SelectedItem = null;
        _suppressEc06SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec06ExchangeZoneDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc06FromForm(long id, out NIECheckCommon.Models.Ec06ExchangeZoneDetailDB? result, out string error)
    {
        error = "";
        result = null;

        // CHANGE (2026-10-29): ExchangeZoneCode is now string - validation changed from "is it a
        // valid long" to "is it exactly 2 digits", mirroring the server-side
        // [RegularExpression(@"^\d{2}$")] on Ec06ExchangeZoneDetail.ExchangeZoneCode
        // (EcCommonDataModels.cs) so a bad value is caught here instead of round-tripping to the
        // server first.
        var exchangeZoneCode = Ec06ExchangeZoneCodeBox.Text.Trim();
        if (!Regex.IsMatch(exchangeZoneCode, @"^\d{2}$"))
        {
            error = "交換區碼(2碼)為必填且必須為 2 碼數字。";
            result = null;
            return false;
        }
        var exchangeZoneName = Ec06ExchangeZoneNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(exchangeZoneName))
        {
            error = "交換區名稱為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec06ExchangeZoneDetailDB
        {
            Id = id,
            ExchangeZoneCode = exchangeZoneCode,
            ExchangeZoneName = exchangeZoneName,
        };
        return true;
    }

    private async void Ec06SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec06FormStatusText.Text = "";

        if (!TryBuildEc06FromForm(_editingEc06Id ?? 0, out var request, out var error) || request is null)
        {
            Ec06FormStatusText.Text = error;
            return;
        }

        if (_editingEc06Id is null)
        {
            await AddEc06Async(request);
        }
        else
        {
            await UpdateEc06Async(_editingEc06Id.Value, request);
        }
    }

    private void Ec06CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec06FormStatusText.Text)) Clipboard.SetText(Ec06FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec06ExchangeZoneDetails/Create (Ec06ExchangeZoneDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec06ExchangeZoneDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate ExchangeZoneCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc06Async(NIECheckCommon.Models.Ec06ExchangeZoneDetailDB request)
    {
        Ec06SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec06ExchangeZoneDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec06FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc06Form();
            await SearchEc06Async();
        }
        catch (HttpRequestException ex)
        {
            Ec06FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec06FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec06SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec06ExchangeZoneDetails/Update/{id} (Ec06ExchangeZoneDetailsController.cs).</summary>
    private async Task UpdateEc06Async(long id, NIECheckCommon.Models.Ec06ExchangeZoneDetailDB request)
    {
        Ec06SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec06ExchangeZoneDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec06FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc06Form();
            await SearchEc06Async();
        }
        catch (HttpRequestException ex)
        {
            Ec06FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec06FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec06SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec06ExchangeZoneDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec06DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc06Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec06DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec06ExchangeZoneDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec06FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc06Form();
            await SearchEc06Async();
        }
        catch (HttpRequestException ex)
        {
            Ec06FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec06FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec06DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC07 縣市代碼 CRUD/查詢 (api/Ec07CityCodeDetails/*) - see Ec07CityCodeDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // CityCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc07Id;
    private bool _suppressEc07SelectionHandling;

    private void Ec07ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec07CityCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec07FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc07Async();
    }

    private async void Ec07SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc07Async();

    /// <summary>Calls POST /api/Ec07CityCodeDetails/Query (Ec07CityCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc07Async()
    {
        Ec07ContentStatusText.Text = "查詢中...";
        Ec07ResultsGrid.ItemsSource = null;

        var request = new Ec07QueryFilter
        {
            CityCode = long.TryParse(Ec07CityCodeFilterBox.Text.Trim(), out var filterCityCode) ? filterCityCode : (long?)null,
            CityName = string.IsNullOrWhiteSpace(Ec07CityNameFilterBox.Text) ? null : Ec07CityNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec07CityCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec07ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec07CityCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec07ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec07ResultsGrid.ItemsSource = result;
            Ec07ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec07ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec07ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec07ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec07ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc07SelectionHandling) return;

        if (Ec07ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec07CityCodeDetailDB row)
        {
            return;
        }

        _editingEc07Id = row.Id;
        Ec07EditModeText.Text = $"編輯中：Id={row.Id}, CityCode={row.CityCode}";
        Ec07CityCodeBox.Text = row.CityCode.ToString();
        Ec07CityNameBox.Text = row.CityName;

        Ec07FormStatusText.Text = "";
        Ec07SaveButton.Content = "儲存";
        Ec07DeleteButton.IsEnabled = true;
    }

    private void Ec07NewButton_Click(object sender, RoutedEventArgs e) => ResetEc07Form();

    private void ResetEc07Form()
    {
        _editingEc07Id = null;
        Ec07EditModeText.Text = "新增記錄";
        Ec07CityCodeBox.Text = "";
        Ec07CityNameBox.Text = "";
        Ec07FormStatusText.Text = "";
        Ec07SaveButton.Content = "新增";
        Ec07DeleteButton.IsEnabled = false;

        _suppressEc07SelectionHandling = true;
        Ec07ResultsGrid.SelectedItem = null;
        _suppressEc07SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec07CityCodeDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc07FromForm(long id, out NIECheckCommon.Models.Ec07CityCodeDetailDB? result, out string error)
    {
        error = "";
        result = null;

        if (!long.TryParse(Ec07CityCodeBox.Text.Trim(), out var cityCode))
        {
            error = "縣市代碼(5碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var cityName = Ec07CityNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(cityName))
        {
            error = "縣市名稱為必填。";
            result = null;
            return false;
        }

        result = new NIECheckCommon.Models.Ec07CityCodeDetailDB
        {
            Id = id,
            CityCode = cityCode,
            CityName = cityName,
        };
        return true;
    }

    private async void Ec07SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec07FormStatusText.Text = "";

        if (!TryBuildEc07FromForm(_editingEc07Id ?? 0, out var request, out var error) || request is null)
        {
            Ec07FormStatusText.Text = error;
            return;
        }

        if (_editingEc07Id is null)
        {
            await AddEc07Async(request);
        }
        else
        {
            await UpdateEc07Async(_editingEc07Id.Value, request);
        }
    }

    private void Ec07CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec07FormStatusText.Text)) Clipboard.SetText(Ec07FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec07CityCodeDetails/Create (Ec07CityCodeDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec07CityCodeDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate CityCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc07Async(NIECheckCommon.Models.Ec07CityCodeDetailDB request)
    {
        Ec07SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec07CityCodeDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec07FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc07Form();
            await SearchEc07Async();
        }
        catch (HttpRequestException ex)
        {
            Ec07FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec07FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec07SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec07CityCodeDetails/Update/{id} (Ec07CityCodeDetailsController.cs).</summary>
    private async Task UpdateEc07Async(long id, NIECheckCommon.Models.Ec07CityCodeDetailDB request)
    {
        Ec07SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec07CityCodeDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec07FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc07Form();
            await SearchEc07Async();
        }
        catch (HttpRequestException ex)
        {
            Ec07FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec07FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec07SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec07CityCodeDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec07DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc07Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec07DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec07CityCodeDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec07FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc07Form();
            await SearchEc07Async();
        }
        catch (HttpRequestException ex)
        {
            Ec07FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec07FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec07DeleteButton.IsEnabled = true;
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC08 次平台業者代碼 CRUD/查詢 (api/Ec08MemberDetails/*) - see Ec08MemberDetailsController.cs. Flat record, no child collections
    // (unlike BankInfoDB's aliases), so this section is the simpler shape - closer to a plain Ec0X
    // version of the BankInfoDB CRUD pattern above, minus the alias list. Id (not the natural key
    // MemberCode) is the lookup key for Update/Delete, same reasoning as BankInfoDB's _editingBankId.
    // ----------------------------------------------------------------------------------------------

    private long? _editingEc08Id;
    private bool _suppressEc08SelectionHandling;

    private void Ec08ResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec08MemberDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec08FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc08Async();
    }

    private async void Ec08SearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc08Async();

    /// <summary>Calls POST /api/Ec08MemberDetails/Query (Ec08MemberDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc08Async()
    {
        Ec08ContentStatusText.Text = "查詢中...";
        Ec08ResultsGrid.ItemsSource = null;

        var request = new Ec08QueryFilter
        {
            MemberCode = long.TryParse(Ec08MemberCodeFilterBox.Text.Trim(), out var filterMemberCode) ? filterMemberCode : (long?)null,
            MemberName = string.IsNullOrWhiteSpace(Ec08MemberNameFilterBox.Text) ? null : Ec08MemberNameFilterBox.Text.Trim(),
            MemberTaxId = string.IsNullOrWhiteSpace(Ec08MemberTaxIdFilterBox.Text) ? null : Ec08MemberTaxIdFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec08ActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec08DeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec08MemberDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec08ContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec08MemberDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec08ContentStatusText.Text = "回應內容為空。";
                return;
            }

            Ec08ResultsGrid.ItemsSource = result;
            Ec08ContentStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec08ContentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec08ContentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec08ContentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void Ec08ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressEc08SelectionHandling) return;

        if (Ec08ResultsGrid.SelectedItem is not NIECheckCommon.Models.Ec08MemberDetailDB row)
        {
            return;
        }

        _editingEc08Id = row.Id;
        Ec08EditModeText.Text = $"編輯中：Id={row.Id}, MemberCode={row.MemberCode}";
        Ec08MemberCodeBox.Text = row.MemberCode.ToString();
        Ec08MemberNameBox.Text = row.MemberName;
        Ec08MemberTaxIdBox.Text = row.MemberTaxId;
        Ec08ActivateDateBox.Text = row.ActivateDate?.ToString() ?? "";
        Ec08DeactivateDateBox.Text = row.DeactivateDate?.ToString() ?? "";

        Ec08FormStatusText.Text = "";
        Ec08SaveButton.Content = "儲存";
        Ec08DeleteButton.IsEnabled = true;
    }

    private void Ec08NewButton_Click(object sender, RoutedEventArgs e) => ResetEc08Form();

    private void ResetEc08Form()
    {
        _editingEc08Id = null;
        Ec08EditModeText.Text = "新增記錄";
        Ec08MemberCodeBox.Text = "";
        Ec08MemberNameBox.Text = "";
        Ec08MemberTaxIdBox.Text = "";
        Ec08ActivateDateBox.Text = "";
        Ec08DeactivateDateBox.Text = "";
        Ec08FormStatusText.Text = "";
        Ec08SaveButton.Content = "新增";
        Ec08DeleteButton.IsEnabled = false;

        _suppressEc08SelectionHandling = true;
        Ec08ResultsGrid.SelectedItem = null;
        _suppressEc08SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.Ec08MemberDetailDB to send. Returns false (with
    /// a user-facing message in error) on the first invalid field instead of throwing, same style as
    /// AddBankInfoAsync's own required-field check.</summary>
    private bool TryBuildEc08FromForm(long id, out NIECheckCommon.Models.Ec08MemberDetailDB? result, out string error)
    {
        error = "";
        result = null;

        if (!long.TryParse(Ec08MemberCodeBox.Text.Trim(), out var memberCode))
        {
            error = "次平台業者代碼(7碼)為必填且必須為數字。";
            result = null;
            return false;
        }
        var memberName = Ec08MemberNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(memberName))
        {
            error = "次平台業者名稱為必填。";
            result = null;
            return false;
        }
        var memberTaxId = Ec08MemberTaxIdBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(memberTaxId))
        {
            error = "次平台業者統編為必填。";
            result = null;
            return false;
        }
        long? activateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec08ActivateDateBox.Text))
        {
            if (!long.TryParse(Ec08ActivateDateBox.Text.Trim(), out var activateDateParsed))
            {
                error = "啟用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            activateDate = activateDateParsed;
        }
        long? deactivateDate = null;
        if (!string.IsNullOrWhiteSpace(Ec08DeactivateDateBox.Text))
        {
            if (!long.TryParse(Ec08DeactivateDateBox.Text.Trim(), out var deactivateDateParsed))
            {
                error = "停用日期(yyyyMMdd)必須為數字（yyyyMMdd）或留空。";
                result = null;
                return false;
            }
            deactivateDate = deactivateDateParsed;
        }

        result = new NIECheckCommon.Models.Ec08MemberDetailDB
        {
            Id = id,
            MemberCode = memberCode,
            MemberName = memberName,
            MemberTaxId = memberTaxId,
            ActivateDate = activateDate,
            DeactivateDate = deactivateDate,
        };
        return true;
    }

    private async void Ec08SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Ec08FormStatusText.Text = "";

        if (!TryBuildEc08FromForm(_editingEc08Id ?? 0, out var request, out var error) || request is null)
        {
            Ec08FormStatusText.Text = error;
            return;
        }

        if (_editingEc08Id is null)
        {
            await AddEc08Async(request);
        }
        else
        {
            await UpdateEc08Async(_editingEc08Id.Value, request);
        }
    }

    private void Ec08CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Ec08FormStatusText.Text)) Clipboard.SetText(Ec08FormStatusText.Text);
    }

    /// <summary>Calls POST /api/Ec08MemberDetails/Create (Ec08MemberDetailsController.cs). On success the body is the created
    /// NIECheckCommon.Models.Ec08MemberDetailDB (not deserialized here - only IsSuccessStatusCode is checked before refreshing the
    /// grid, same as AddBankInfoAsync); on failure (e.g. duplicate MemberCode) the raw body text is shown
    /// as-is.</summary>
    private async Task AddEc08Async(NIECheckCommon.Models.Ec08MemberDetailDB request)
    {
        Ec08SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec08MemberDetails/Create", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec08FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc08Form();
            await SearchEc08Async();
        }
        catch (HttpRequestException ex)
        {
            Ec08FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec08FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec08SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/Ec08MemberDetails/Update/{id} (Ec08MemberDetailsController.cs).</summary>
    private async Task UpdateEc08Async(long id, NIECheckCommon.Models.Ec08MemberDetailDB request)
    {
        Ec08SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/Ec08MemberDetails/Update/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec08FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc08Form();
            await SearchEc08Async();
        }
        catch (HttpRequestException ex)
        {
            Ec08FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec08FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec08SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/Ec08MemberDetails/Delete/{id} for the row loaded in the form.</summary>
    private async void Ec08DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingEc08Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        Ec08DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/Ec08MemberDetails/Delete/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec08FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetEc08Form();
            await SearchEc08Async();
        }
        catch (HttpRequestException ex)
        {
            Ec08FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec08FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            Ec08DeleteButton.IsEnabled = true;
        }
    }
}
