using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using ApiTestClient.Models;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using ApiTestClient.Services;
using ApiTestClient.Windows;
using Microsoft.Win32;
// NOT "using NIECheckCommon.Common;" - that namespace also defines BankCredential/BankCredentialA/
// BankCredentialB, colliding (CS0104) with ApiTestClient.Models' own same-named DTOs already used
// throughout this file (InGoingBankCredential/OutGoingBankCredential panels). BouncyCastlePkcs7Signer
// (Client Sign panel) is fully-qualified at its one call site instead.
// Likewise NOT "using NIECheckCommon.Models;" - it also defines ProtectedHeader/CheckAccountInfoDB/
// BankInfoDB/AliasDB, colliding (CS0104) with ApiTestClient.Models' own same-named DTOs. SignedDataMsgDB/
// SignedDataMsgDBQuery (Ingoing Msg Query panel) are fully-qualified at their call sites instead.

namespace ApiTestClient.Panes;

public partial class NIBankECheckPane : UserControl, ILoggedInPane
{
    /// <summary>Raised once the (best-effort) server-side logout call has finished - MainWindow swaps back to the login view.</summary>
    public event Action? LogoutRequested;

    public AuthenticatedApiClient Client { get; }

    // NIBankECheck's Program.cs leaves JsonSerializerOptions.ReferenceHandler at its default (the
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

    /// <summary>Role name currently loaded into the 角色資料維護 claims panel, or null when none is selected.</summary>
    private string? _selectedRoleName;

    /// <summary>
    /// The full record (including RowRevision and sub-collections) most recently loaded via
    /// GetGenericForm/{id} into the 通用表單編號 form, or null when the form is in "New form" (Add) mode.
    /// Sub-collections from this object are round-tripped as-is on Save (see SaveFormButton_Click) since
    /// PutGenericForm appears to sync/replace whatever is sent, including turning an omitted/null
    /// collection into an empty one - so silently dropping the loaded approve-log history on an unrelated
    /// edit is a real risk this deliberately avoids.
    /// </summary>
    private GenericFormCodeDto? _currentForm;

    private byte[]? _pdfBytes;
    private string? _pdfFileName;

    /// <summary>
    /// Set once the "NIECheck 登入" panel's LoginEx call succeeds - scoped to NIECheck's own base URL/token
    /// (a separate service/token domain from this pane's own NIBankECheck Client). Mirrors NIAdminV1Pane's
    /// NIBankECheckClient field/pattern. Any future feature added to this pane that needs to call NIECheck
    /// should reuse this client rather than opening its own HttpClient.
    /// </summary>
    public AuthenticatedApiClient? NIECheckClient { get; private set; }

    /// <summary>Refresh token from the most recent NIECheck LoginEx/RefreshToken call, kept alongside
    /// NIECheckClient since AuthenticatedApiClient itself only holds the access token.</summary>
    private string? _niecheckRefreshToken;

    /// <summary>Raw bytes of the PFX file most recently picked for the InGoingBankCredential /
    /// OutGoingBankCredential panels, held in memory only - not persisted client-side, just sent as
    /// bankCredentialA.pfxBytes on Save. Separate per panel since they're independent forms.</summary>
    private byte[]? _inGoingPfxBytes;
    private string? _inGoingPfxFileName;
    private byte[]? _outGoingPfxBytes;
    private string? _outGoingPfxFileName;

    public NIBankECheckPane(AuthenticatedApiClient client)
    {
        InitializeComponent();
        Client = client;

        HeaderText.Text = $"NIBankECheck — 登入身分：{client.UserName}";
        BaseUrlText.Text = client.BaseUrl;
        TokenTextBox.Text = client.Token;

        BankAliasesListBox.ItemsSource = _currentBankAliases;
        SignerRosterListBox.ItemsSource = _currentSigners;

        // Set here (not via SelectedIndex="0" in XAML) so the SelectionChanged handler it triggers only
        // runs after InitializeComponent has finished connecting every named field - see the XAML comment
        // on FormStatusFilterBox for why setting it there caused a NullReferenceException.
        FormStatusFilterBox.SelectedIndex = 0;

        // Default both ProtectedHeader panels' timeStamp fields to "now" (Unix seconds) rather than a
        // hard-coded literal in XAML, matching ProtectedHeader.timeStamp's own default in
        // Models/ProtectedHeaderModels.cs.
        var nowUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        InGoingProtectedHeaderTimeStampBox.Text = nowUnixSeconds;
        OutGoingProtectedHeaderTimeStampBox.Text = nowUnixSeconds;

        InQueryCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        OutQueryCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        PayeeActionCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;
        DrawerActionCheckStatusBox.ItemsSource = ApiTestClient.Helpers.CheckStatusOptions.All;

        // Same reasoning as FormStatusFilterBox.SelectedIndex above: set here, not via IsChecked="True"
        // in XAML, which fired PayeeActionRadio_Checked synchronously while InitializeComponent was still
        // connecting later-declared named elements (PayeeActionResultsGrid didn't exist yet).
        PayeeActionRadioEndorse.IsChecked = true;
        DrawerActionRadioRevokePaymentOrder.IsChecked = true;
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

        // ADDED (2026-10-29): the window's title bar never reflected which menu item/section was
        // currently open - it stayed on the static "AspireECheck API 測試工具" set once in
        // MainWindow.xaml, for the whole session. Prefixing the selected item's own label (the same
        // text CopyMenuItemName_Click already copies to the clipboard) makes the currently-open
        // section visible at a glance from the title bar/taskbar, without bringing the window to the
        // front first. See MainWindow.xaml.cs's ShowPane()/ReturnToLogin() for where this gets reset
        // back to the static title (new pane shown / logged out).
        if (Window.GetWindow(this) is Window window)
        {
            window.Title = $"{label} — AspireECheck API 測試工具";
        }

        // ADDED (2026-10-29): HeaderText (the bold line at the very top of the page, inside the
        // content area itself) was set once in the constructor to the fixed "NIBankECheck — 登入身分：
        // {UserName}" and never touched again afterward - unlike the window title above, it never
        // reflected which menu item was selected, no matter how many sections you clicked through.
        // Swap in the selected item's own label here too, in the same place the fixed pane name used
        // to sit, so the page's own headline always matches what's actually showing below it.
        HeaderText.Text = $"{label} — 登入身分：{Client.UserName}";

        // Collapse every panel first, then show only the selected one - avoids repeating every other
        // panel's "Collapsed" assignment in each case (which is how this used to be written, and which
        // silently forgets to collapse newly-added panels unless every existing case is also touched).
        UserManagementPanel.Visibility = Visibility.Collapsed;
        BankInfoPanel.Visibility = Visibility.Collapsed;
        CheckAccountInfoPanel.Visibility = Visibility.Collapsed;
        RoleManagementPanel.Visibility = Visibility.Collapsed;
        GenericFormPanel.Visibility = Visibility.Collapsed;
        NIECheckLoginPanel.Visibility = Visibility.Collapsed;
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
        QryCheckInfoPanel.Visibility = Visibility.Collapsed;
        QryCheckTxHistoryPanel.Visibility = Visibility.Collapsed;
        Ec01QPanel.Visibility = Visibility.Collapsed;
        Ec02QPanel.Visibility = Visibility.Collapsed;
        Ec03QPanel.Visibility = Visibility.Collapsed;
        Ec04QPanel.Visibility = Visibility.Collapsed;
        Ec05QPanel.Visibility = Visibility.Collapsed;
        Ec06QPanel.Visibility = Visibility.Collapsed;
        Ec07QPanel.Visibility = Visibility.Collapsed;
        Ec08QPanel.Visibility = Visibility.Collapsed;
        UD8Panel.Visibility = Visibility.Collapsed;
        UD10Panel.Visibility = Visibility.Collapsed;
        AutoPresentPanel.Visibility = Visibility.Collapsed;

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
            case "支票帳戶資料維護":
                CheckAccountInfoPanel.Visibility = Visibility.Visible;
                ResetCheckAccountForm();
                break;
            case "角色資料維護":
                RoleManagementPanel.Visibility = Visibility.Visible;
                _ = LoadRolesAsync();
                break;
            case "通用表單編號":
                GenericFormPanel.Visibility = Visibility.Visible;
                ResetFormEditor();
                _ = LoadFormsAsync();
                break;
            case "NIECheck 登入":
                NIECheckLoginPanel.Visibility = Visibility.Visible;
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
            case "電子支票資訊查詢":
                QryCheckInfoPanel.Visibility = Visibility.Visible;
                break;
            case "單一電子支票交易歷程查詢":
                QryCheckTxHistoryPanel.Visibility = Visibility.Visible;
                break;
            case "EC01 參加銀行總行代碼":
                Ec01QPanel.Visibility = Visibility.Visible;
                break;
            case "EC02 參加銀行分行代碼":
                Ec02QPanel.Visibility = Visibility.Visible;
                break;
            case "EC03 手續費代碼":
                Ec03QPanel.Visibility = Visibility.Visible;
                break;
            case "EC04 交易回應代碼":
                Ec04QPanel.Visibility = Visibility.Visible;
                break;
            case "EC05 申購用途代碼":
                Ec05QPanel.Visibility = Visibility.Visible;
                break;
            case "EC06 交換區碼":
                Ec06QPanel.Visibility = Visibility.Visible;
                break;
            case "EC07 縣市代碼":
                Ec07QPanel.Visibility = Visibility.Visible;
                break;
            case "EC08 次平台業者代碼":
                Ec08QPanel.Visibility = Visibility.Visible;
                break;
            case "提示交換處理(S2)":
                UD8Panel.Visibility = Visibility.Visible;
                ResetUD8Form();
                break;
            case "提回交換處理(S4)":
                UD10Panel.Visibility = Visibility.Visible;
                ResetUD10Form();
                break;
            case "設定提示方式":
                AutoPresentPanel.Visibility = Visibility.Visible;
                break;
            case "用戶端簽章":
                ClientSignPanel.Visibility = Visibility.Visible;
                // Only default to today on first visit - don't stomp on a date the user already picked
                // if they navigate away and back to this panel.
                ClientSignCheckDPicker.SelectedDate ??= DateTime.Today;
                break;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // BankInfoDB CRUD (api/BankInfoDBs/*) - see BankInfoDBsController.cs. Id (not Code) is the lookup
    // key for PutBankInfoDB/DeleteBankInfoDB, so _editingBankId tracks the selected row's Id rather than
    // a business-key string like the user-management section above does with _editingUserName. Ported
    // verbatim from NIECheckPane's own "BankInfoDB CRUD" panel - NIBankECheck.Controllers.BankInfoDBsController
    // is essentially the same controller mirrored into this project, with the same routes/DTOs.
    // ----------------------------------------------------------------------------------------------

    private long? _editingBankId;
    private bool _suppressBankSelectionHandling;

    /// <summary>Working copy of the selected (or new) bank's aliases, edited in-memory via
    /// BankAliasesListBox/NewAliasNameBox/Add/RemoveAliasButton, then sent whole in BuildBankInfoFromForm's
    /// listAliasDB on Save. ObservableCollection so the bound ListBox updates without manual rebinding.</summary>
    private readonly ObservableCollection<AliasDB> _currentBankAliases = new();

    /// <summary>Loaded from GetAccountRequiredSigners / edited in place / sent whole via
    /// SetAccountRequiredSigners on Save - mirrors _currentBankAliases's sub-collection pattern rather
    /// than CheckAccountInfo CRUD's row-level Post/Put, since SetAccountRequiredSigners always replaces
    /// the WHOLE roster atomically in one call. ObservableCollection so SignerRosterListBox updates
    /// without manual rebinding.</summary>
    private readonly ObservableCollection<AccountRequiredSignerDto> _currentSigners = new();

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
        // Whole array goes to the server every Save - PutBankInfoDB syncs it against the existing rows by
        // Id (see the field's doc comment / BankInfoDBsController.PutBankInfoDB), and PostBankInfoDB just
        // adds every entry fresh since there's nothing existing to sync against yet.
        listAliasDB = _currentBankAliases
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

        if (_currentBankAliases.Any(a => a.Name == name))
        {
            BankFormStatusText.Text = "別名名稱不可重複。";
            return;
        }

        _currentBankAliases.Add(new AliasDB { Id = 0, Name = name, BankInfoDBId = _editingBankId ?? 0 });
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

    // ----------------------------------------------------------------------------------------------
    // CheckAccountInfo CRUD (api/CheckAccountInfoDBs/*) - see CheckAccountInfoDBsController.cs. Id is the
    // lookup key for PutCheckAccountInfoDB/DeleteCheckAccountInfoDB, so _editingCheckAccountId tracks the
    // selected row's Id, mirroring _editingBankId above. Search goes through QueryCheckLocal (POST) rather
    // than a plain GET-all, per the user's explicit instruction; NOTE QueryCheckLocal swallows exceptions
    // and returns Ok(emptyList) either way (see CheckAccountInfoDBsController.QueryCheckLocal), so "0 筆"
    // here can mean either "no matches" or a server-side error - not distinguishable from the HTTP
    // response alone.
    // ----------------------------------------------------------------------------------------------

    private long? _editingCheckAccountId;
    private bool _suppressCheckAccountSelectionHandling;

    /// <summary>RowRevision (SQL Server rowversion concurrency token) of the row currently loaded into the
    /// edit form, round-tripped silently: captured from the selected grid row, sent back unchanged on Save
    /// so PutCheckAccountInfoDB's concurrency check sees the value it was loaded with. Null in Add mode.</summary>
    private byte[]? _currentCheckAccountRowRevision;

    /// <summary>
    /// RowRevision is a byte[] rowversion - not useful rendered in the grid (and not meant to be hand-edited),
    /// so it's dropped from the auto-generated columns entirely, matching how listAliasDB is dropped above.
    /// </summary>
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

    /// <summary>Calls POST /api/CheckAccountInfoDBs/QueryCheckLocal (CheckAccountInfoDBsController.cs)
    /// filtered by the 發票人帳號/付款行代號/提示行代號 boxes and binds the rows to
    /// CheckAccountInfoResultsGrid. Like QueryBankInfo, the success response is a bare JSON array.</summary>
    private async Task SearchCheckAccountAsync()
    {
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
            using var response = await Client.PostAsJsonAsync("api/CheckAccountInfoDBs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountContentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    /// <summary>Calls POST /api/CheckAccountInfoDBs/PostCheckAccountInfoDB (CheckAccountInfoDBsController.cs).
    /// On success (201) the body is the created CheckAccountInfoDB; on failure it's a generic
    /// BadRequest("Error creating entity.") with no further detail, so the raw body text is shown as-is.</summary>
    private async Task AddCheckAccountInfoAsync()
    {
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
            using var response = await Client.PostAsJsonAsync("api/CheckAccountInfoDBs/PostCheckAccountInfoDB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountFormStatusText.Text = $"新增支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    /// <summary>Calls PUT /api/CheckAccountInfoDBs/PutCheckAccountInfoDB/{id} (CheckAccountInfoDBsController.cs).
    /// Success body is empty (bare Ok()), so only IsSuccessStatusCode is checked before refreshing the grid
    /// from a fresh query. A 404 means the id no longer exists; a DbUpdateConcurrencyException that isn't a
    /// missing-row case propagates as a 500 - either way the raw body is shown as-is.</summary>
    private async Task UpdateCheckAccountInfoAsync(long id)
    {
        var request = BuildCheckAccountInfoFromForm(id);

        CheckAccountSaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/CheckAccountInfoDBs/PutCheckAccountInfoDB/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountFormStatusText.Text = $"更新支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    /// <summary>Calls DELETE /api/CheckAccountInfoDBs/DeleteCheckAccountInfoDB/{id} for the row loaded in the form.</summary>
    private async void CheckAccountDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingCheckAccountId is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除支票戶「{CheckDrwrAcctNoBox.Text} - {CheckPayingBkNameBox.Text}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        CheckAccountDeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/CheckAccountInfoDBs/DeleteCheckAccountInfoDB/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountFormStatusText.Text = $"刪除支票戶失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    // ---------------------------------------------------------------------------------------------------
    // AccountRequiredSigners subpane (embedded in CheckAccountInfo CRUD's edit form) -
    // OutGoingController.GetAccountRequiredSigners / SetAccountRequiredSigners. Shows/edits the roster
    // for whichever account is currently loaded in the form above (CheckPayingBkCodBox/CheckDrwrAcctNoBox),
    // auto-refreshed by CheckAccountInfoResultsGrid_SelectionChanged whenever a different account row is
    // selected. AccountId is NOT drwrAcctNo alone - see the doc comment on SetAccountRequiredSignersRequest
    // (Models/AccountRequiredSignerModels.cs) for why SignerComposeAccountId concatenates both boxes
    // rather than exposing a separate free-text AccountId field. Status messages share
    // CheckAccountFormStatusText above rather than a separate status box, matching how BankInfoDB CRUD's
    // 別名 sub-collection editor shares BankFormStatusText - unlike that alias editor though, 儲存名冊
    // stays its OWN explicit action rather than riding along with CheckAccountSaveButton_Click, since
    // SetAccountRequiredSigners is a wholly separate endpoint/table (no FK to CheckAccountInfoDB) that
    // always replaces the WHOLE roster atomically in one call (old active rows deactivated, not edited
    // in place).
    // ---------------------------------------------------------------------------------------------------

    private string SignerComposeAccountId() => CheckPayingBkCodBox.Text.Trim() + CheckDrwrAcctNoBox.Text.Trim();

    private async void SignerQueryButton_Click(object sender, RoutedEventArgs e) => await QuerySignerRosterAsync();

    /// <summary>Calls GET api/OutGoing/GetAccountRequiredSigners?accountId=... (OutGoingController.cs) and
    /// loads the active roster (already ordered by Order server-side) into _currentSigners for editing.
    /// Called automatically by CheckAccountInfoResultsGrid_SelectionChanged whenever the selected account
    /// row changes, and manually by SignerQueryButton_Click ("重新查詢名冊") if 付款行代號/發票人帳號
    /// above were hand-edited without reselecting a grid row.</summary>
    private async Task QuerySignerRosterAsync()
    {
        if (string.IsNullOrWhiteSpace(CheckDrwrAcctNoBox.Text.Trim()))
        {
            _currentSigners.Clear();
            return;
        }

        var accountId = SignerComposeAccountId();
        try
        {
            using var response = await Client.GetAsync($"api/OutGoing/GetAccountRequiredSigners?accountId={Uri.EscapeDataString(accountId)}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountFormStatusText.Text = $"查詢簽署人名冊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    /// <summary>Order shown here is provisional/display-only - SetAccountRequiredSigners always
    /// recomputes the real Order server-side from RequiredSigners' array position on Save.
    /// AccountRequiredSignerDto doesn't implement INotifyPropertyChanged, so Items.Refresh() is needed
    /// to make the ListBox redraw each item's now-changed Display text.</summary>
    private void RenumberSigners()
    {
        for (var i = 0; i < _currentSigners.Count; i++) _currentSigners[i].Order = i;
        SignerRosterListBox.Items.Refresh();
    }

    private async void SignerSaveButton_Click(object sender, RoutedEventArgs e) => await SaveSignerRosterAsync();

    /// <summary>Calls POST api/OutGoing/SetAccountRequiredSigners (OutGoingController.cs) - replaces the
    /// WHOLE active roster for AccountId in one call (existing active rows deactivated, not edited in
    /// place); RequiredSigners[i] becomes the new Order=i server-side. On success, reloads from
    /// GetAccountRequiredSigners so CreatedAt/UpdatedByKid reflect what the server actually stored, rather
    /// than trusting this panel's own provisional/unsaved values.</summary>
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
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SetAccountRequiredSigners", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                CheckAccountFormStatusText.Text = $"儲存名冊失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    // ---------------------------------------------------------------------------------------------------
    // NIECheck 登入 (LoginEx / RefreshToken) - NIECheck.Controllers.LoginController, POST /api/Login/LoginEx
    // (same route shape as NIBankECheck's own LoginController - NOT AdministrationExController's LoginEx,
    // which despite its similar name is a bank-code-lookup proxy that forwards to a bank's own WebIP rather
    // than logging into NIECheck itself, and whose actual route is /api/AdministrationEx/LoginEx anyway, not
    // /api/Administration/LoginEx - the 404 this section originally hit before being corrected). Ported from
    // NIAdminV1Pane's "NIBankECheck 登入" panel. NIECheck is a separate service/token domain from this pane's
    // own NIBankECheck Client, so these calls use a fresh, unauthenticated HttpClient (LoginEx/RefreshToken
    // are both [AllowAnonymous]) rather than Client - there is no NIBankECheck token that would work against
    // NIECheck anyway.
    // ---------------------------------------------------------------------------------------------------

    private async void NIECheckLoginExButton_Click(object sender, RoutedEventArgs e)
    {
        var baseUrl = NIECheckBaseUrlBox.Text.Trim();
        var userName = NIECheckUserNameBox.Text.Trim();
        var password = NIECheckPasswordInput.Password;

        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            NIECheckLoginStatusText.Text = "請輸入服務位址、帳號與密碼。";
            return;
        }

        NIECheckLoginStatusText.Text = "登入中...";
        NIECheckLoginExButton.IsEnabled = false;

        try
        {
            using var http = CreateNIECheckHttpClient(baseUrl);
            var request = new NIECheckLoginRequest { UserName = userName, Password = password };
            using var response = await http.PostAsJsonAsync("api/Login/LoginEx", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                NIECheckLoginStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<NIECheckLoginResult>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                NIECheckLoginStatusText.Text = result is null
                    ? "回應內容為空。"
                    : $"登入失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return;
            }

            ApplyNIECheckTokens(baseUrl, userName, result);
            NIECheckLoginStatusText.Text = "登入成功，已取得存取權杖與刷新權杖。\n"
                + "之後呼叫遇到 401（TOKEN_EXPIRED）時將自動刷新重試，屬被動式，非背景定時刷新。";
            await PersistNIECheckTokensAsync(result);
        }
        catch (HttpRequestException ex)
        {
            NIECheckLoginStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            NIECheckLoginStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            NIECheckLoginStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            NIECheckLoginExButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with the current access+refresh token pair. Per NIECheck's
    /// LoginController.RefreshToken this only succeeds once the access token has genuinely expired - calling
    /// it too early returns errorCode "4", not a new pair (same behavior as NIBankECheck's own RefreshToken).
    /// </summary>
    private async void NIECheckRefreshTokenButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await EnsureNIECheckClientAsync(NIECheckLoginStatusText))
        {
            return;
        }

        if (string.IsNullOrEmpty(_niecheckRefreshToken))
        {
            NIECheckLoginStatusText.Text = "此帳號沒有可用的刷新權杖（僅屬於 JWTRefresh 角色的帳號才會核發），請重新登入（LoginEx）。";
            return;
        }

        NIECheckLoginStatusText.Text = "刷新中...";
        NIECheckRefreshTokenButton.IsEnabled = false;

        try
        {
            await RefreshNIECheckTokenAsync(NIECheckLoginStatusText);
        }
        finally
        {
            NIECheckRefreshTokenButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls POST /api/Login/RefreshToken with NIECheckClient's current access token plus
    /// _niecheckRefreshToken, and on success re-applies the new pair. Shared by the manual "重新整理權杖"
    /// button and by CallNIECheckWithAutoRefreshAsync's automatic-on-401 path below. Uses NIECheckClient's own
    /// BaseUrl/UserName (not the textboxes, which the user may have since edited) so this reflects whichever
    /// login actually produced the token being refreshed.
    /// </summary>
    private async Task<bool> RefreshNIECheckTokenAsync(TextBlock statusText)
    {
        if (NIECheckClient is null || string.IsNullOrEmpty(_niecheckRefreshToken))
        {
            statusText.Text = "沒有可用的存取權杖/刷新權杖可供刷新，請先登入（LoginEx）。";
            return false;
        }

        var baseUrl = NIECheckClient.BaseUrl;
        var userName = NIECheckClient.UserName;

        try
        {
            using var http = CreateNIECheckHttpClient(baseUrl);
            var request = new NIECheckTokenModel
            {
                AccessToken = NIECheckClient.Token,
                RefreshToken = _niecheckRefreshToken,
            };
            using var response = await http.PostAsJsonAsync("api/Login/RefreshToken", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                statusText.Text = $"刷新失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return false;
            }

            var result = JsonSerializer.Deserialize<NIECheckLoginResult>(rawBody, JsonOptions);
            if (result is null || result.errorCode != "0")
            {
                statusText.Text = result is null
                    ? "刷新失敗：回應內容為空。"
                    : $"刷新失敗（錯誤代碼={result.errorCode}）：{result.message}";
                return false;
            }

            ApplyNIECheckTokens(baseUrl, userName, result);
            statusText.Text = "權杖已刷新。";
            await PersistNIECheckTokensAsync(result);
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
    /// Calls a NIECheck endpoint through NIECheckClient, transparently refreshing the access token and
    /// retrying once if the server reports it expired (HTTP 401) - mirrors NIAdminV1Pane's
    /// CallNIBankECheckWithAutoRefreshAsync. NIECheck's own JwtBearerEvents 401 body uses the same
    /// {errorCode, message} envelope: "TOKEN_EXPIRED" is worth refreshing, anything else (or no body at all,
    /// on an older server) is not - a bad token stays bad after a refresh.
    /// </summary>
    private async Task<HttpResponseMessage> CallNIECheckWithAutoRefreshAsync(
        Func<Task<HttpResponseMessage>> call, TextBlock statusText)
    {
        var response = await call();
        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
        {
            return response;
        }

        NIECheckAuthChallengeResult? challenge = null;
        try
        {
            var rawBody = await response.Content.ReadAsStringAsync();
            challenge = JsonSerializer.Deserialize<NIECheckAuthChallengeResult>(rawBody, JsonOptions);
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

        if (!await RefreshNIECheckTokenAsync(statusText))
        {
            statusText.Text += " 自動刷新失敗，請重新登入（LoginEx）。";
            return await call(); // let the caller see/report the original 401 the normal way
        }

        return await call();
    }

    /// <summary>(Re)builds NIECheckClient from a LoginEx/RefreshToken result and updates the token display
    /// fields. Disposes any previously-held client first (a fresh AuthenticatedApiClient is created each time
    /// since its Token is set only in the constructor, not mutable in place).</summary>
    private void ApplyNIECheckTokens(string baseUrl, string userName, NIECheckLoginResult result)
    {
        NIECheckClient?.Dispose();
        NIECheckClient = new AuthenticatedApiClient(baseUrl, userName, result.token);
        _niecheckRefreshToken = result.refreshToken;

        NIECheckAccessTokenBox.Text = result.token;
        NIECheckRefreshTokenBox.Text = result.refreshToken;
        NIECheckExpirationText.Text = string.IsNullOrEmpty(result.refreshToken)
            ? "此帳號未核發刷新權杖（僅屬於 JWTRefresh 角色的帳號才會核發）。"
            : $"刷新權杖到期時間：{result.expiration:yyyy-MM-dd HH:mm:ss} zzz";
        NIECheckRefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(result.refreshToken);
        NIECheckTestCallButton.IsEnabled = true;
    }

    /// <summary>
    /// Persists the NIECheck token pair into NIBankECheck's OWN NIDictionary (a Redis-backed key/value cache
    /// reachable at GET /api/NIDictionaries/HSET on THIS pane's own service), via Client - the
    /// AuthenticatedApiClient already scoped/authorized to NIBankECheck - not NIAdminV1's. This is a
    /// deliberately different choice from NIAdminV1Pane's PersistNIBankECheckTokensAsync (which writes to
    /// NIAdminV1's own NIDictionary via that pane's NIAdminV1-scoped Client): here, the NIECheck token
    /// obtained from THIS pane belongs to NIBankECheck's own cache, since NIBankECheck is the service that
    /// will actually be attaching/refreshing it on calls out to NIECheck.
    ///
    /// Mirrors BlazorAdminV3's DictionaryService.UpdateTokenCacheNIECheckAsync, written under the same
    /// volumn it uses: "NIECheckIP". Each field is HSET individually; failures are reported as warnings
    /// appended to the status text rather than thrown, since the login itself already succeeded - this is a
    /// best-effort mirror to the server-side cache, not a requirement for this pane to keep working.
    /// </summary>
    private async Task PersistNIECheckTokensAsync(NIECheckLoginResult result)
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
                var url = "api/NIDictionaries/HSET?key=" + Uri.EscapeDataString("NIECheckIP")
                    + "&field=" + Uri.EscapeDataString(field)
                    + "&value=" + Uri.EscapeDataString(value ?? "");
                using var response = await Client.GetAsync(url);
                var rawBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    NIECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 失敗：HTTP {(int)response.StatusCode}）";
                    continue;
                }

                var dicResult = JsonSerializer.Deserialize<NIDictionaryResult>(rawBody, JsonOptions);
                if (dicResult is not null && dicResult.errorCode != "0")
                {
                    NIECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 失敗：{dicResult.message}）";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                NIECheckLoginStatusText.Text += $"（警告：寫入 NIDictionary 欄位 {field} 時發生例外：{ex.Message}）";
            }
        }
    }

    /// <summary>
    /// Reads a single field back from NIBankECheck's OWN NIDictionary (GET /api/NIDictionaries/HGET) under the
    /// same volumn PersistNIECheckTokensAsync writes to ("NIECheckIP"). HGET's action returns a bare string
    /// (or JSON null) rather than a wrapped DTO, so the response body is deserialized as a raw string.
    /// </summary>
    private async Task<string?> HGetNIECheckDictionaryFieldAsync(string field)
    {
        var url = "api/NIDictionaries/HGET?key=" + Uri.EscapeDataString("NIECheckIP")
            + "&field=" + Uri.EscapeDataString(field);
        using var response = await Client.GetAsync(url);
        if (!response.IsSuccessStatusCode) return null;

        var rawBody = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<string?>(rawBody, JsonOptions);
    }

    /// <summary>
    /// Makes sure NIECheckClient is populated before a NIECheck call, fetching the token pair from
    /// NIBankECheck's OWN NIDictionary if it isn't already in memory - e.g. right after this WPF app is
    /// restarted, when NIECheckClient is null but an earlier session already persisted tokens via
    /// PersistNIECheckTokensAsync. Mirrors NIAdminV1Pane's EnsureNIBankECheckClientAsync exactly, just against
    /// NIBankECheck's own NIDictionary/Client instead of NIAdminV1's.
    ///
    /// Returns true once NIECheckClient is usable (either it already was, or it was just restored), false if
    /// there's nothing to restore - the caller should bail out with its own status message in that case (no
    /// tokens have ever been saved, or the base URL box is empty).
    /// </summary>
    private async Task<bool> EnsureNIECheckClientAsync(TextBlock statusText)
    {
        if (NIECheckClient is not null) return true;

        var baseUrl = NIECheckBaseUrlBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            statusText.Text = "請輸入服務位址。";
            return false;
        }

        statusText.Text = "尚未登入，正在從 NIDictionary 讀取先前儲存的權杖...";

        try
        {
            var token = await HGetNIECheckDictionaryFieldAsync("Token");
            if (string.IsNullOrEmpty(token))
            {
                statusText.Text = "NIDictionary 中尚無已儲存的權杖，請先登入（LoginEx）。";
                return false;
            }

            var refreshToken = await HGetNIECheckDictionaryFieldAsync("RefreshToken");
            var expirationString = await HGetNIECheckDictionaryFieldAsync("RefreshTokenExpirationString");

            var userName = NIECheckUserNameBox.Text.Trim();
            NIECheckClient = new AuthenticatedApiClient(baseUrl, userName, token);
            _niecheckRefreshToken = refreshToken;

            NIECheckAccessTokenBox.Text = token;
            NIECheckRefreshTokenBox.Text = refreshToken ?? "";
            NIECheckExpirationText.Text = string.IsNullOrEmpty(expirationString)
                ? "已從 NIDictionary 還原權杖（無到期時間資訊）。"
                : $"已從 NIDictionary 還原權杖，刷新權杖到期時間字串：{expirationString}";
            NIECheckRefreshTokenButton.IsEnabled = !string.IsNullOrEmpty(refreshToken);
            NIECheckTestCallButton.IsEnabled = true;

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
    /// POST /api/Login/LoginCheck ("Check Token是否還可以用(Authorize)" per its own doc comment - purpose-built
    /// for exactly this, unlike GetRoles which is [AllowAnonymous] on NIECheck and so proves nothing about the
    /// token) through NIECheckClient.
    /// </summary>
    private async void NIECheckTestCallButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await EnsureNIECheckClientAsync(NIECheckTestCallStatusText))
        {
            return;
        }

        NIECheckTestCallStatusText.Text = "呼叫中...";
        NIECheckTestCallButton.IsEnabled = false;

        try
        {
            using var response = await CallNIECheckWithAutoRefreshAsync(
                () => NIECheckClient!.PostAsJsonAsync("api/Login/LoginCheck", new { }), NIECheckTestCallStatusText);

            if (!response.IsSuccessStatusCode)
            {
                // For a 401, CallNIECheckWithAutoRefreshAsync already left a specific reason in
                // NIECheckTestCallStatusText - don't clobber that with a generic message.
                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                {
                    NIECheckTestCallStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                }
                return;
            }

            NIECheckTestCallStatusText.Text = "呼叫成功：POST /api/Login/LoginCheck 回傳 2xx，權杖有效。";
        }
        catch (HttpRequestException ex)
        {
            NIECheckTestCallStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            NIECheckTestCallStatusText.Text = "要求逾時。";
        }
        finally
        {
            NIECheckTestCallButton.IsEnabled = true;
        }
    }

    /// <summary>Same cert-bypass/60s-timeout reasoning as MainWindow.Http/AuthenticatedApiClient - this app
    /// only ever talks to localhost ASP.NET Core dev-cert HTTPS endpoints.</summary>
    private static HttpClient CreateNIECheckHttpClient(string baseUrl) => new(new HttpClientHandler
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

    // ---------------------------------------------------------------------------------------------------
    // 角色資料維護 (Role management) - AccountController's GetRoles/AddRole/DeleteRole/GetRoleClaims/
    // AddRoleClaim/RemoveRoleClaim actions, ported from BlazorNICheck's Role.razor.
    // ---------------------------------------------------------------------------------------------------

    /// <summary>Calls GET /api/Account/GetRoles and binds the result to RoleGrid.</summary>
    private async Task LoadRolesAsync()
    {
        RoleStatusText.Text = "查詢中...";
        RoleGrid.ItemsSource = null;
        ClearRoleClaimsSelection();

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

    private void RefreshRolesButton_Click(object sender, RoutedEventArgs e) => _ = LoadRolesAsync();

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
            await LoadRolesAsync();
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
        if (_selectedRoleName is null) return;

        var confirm = MessageBox.Show($"確定要刪除角色「{_selectedRoleName}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        var request = new RoleClaimRequest { roles = _selectedRoleName };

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

            ClearRoleClaimsSelection();
            await LoadRolesAsync();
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
            ClearRoleClaimsSelection();
            return;
        }

        _selectedRoleName = role.value;
        SelectedRoleText.Text = $"目前角色：{role.value}" + (string.IsNullOrEmpty(role.text) ? "" : $"（{role.text}）");
        ClaimTypeBox.Text = "";
        ClaimValueBox.Text = "";
        _ = LoadRoleClaimsAsync(role.value);
    }

    private void ClearRoleClaimsSelection()
    {
        _selectedRoleName = null;
        SelectedRoleText.Text = "請先於上方選取一個角色。";
        ClaimTypeBox.Text = "";
        ClaimValueBox.Text = "";
        RoleClaimsGrid.ItemsSource = null;
    }

    /// <summary>Calls POST /api/Account/GetRoleClaims for the given role and binds the result to RoleClaimsGrid.</summary>
    private async Task LoadRoleClaimsAsync(string roleName)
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

    /// <summary>Calls POST /api/Account/AddRoleClaim for the currently-selected role.</summary>
    private async void AddRoleClaimButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRoleName is null)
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

        var request = new RoleClaimRequest { roles = _selectedRoleName, type = type, value = value };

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
            await LoadRoleClaimsAsync(_selectedRoleName);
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

    /// <summary>
    /// Calls POST /api/Account/RemoveRoleClaim for RoleClaimsGrid.SelectedItem (the "ClaimType : ClaimValue"
    /// string is split back into its two parts on the first " : " - matches how GetRoleClaims formats it).
    /// </summary>
    private async void RemoveRoleClaim_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRoleName is null) return;
        if (RoleClaimsGrid.SelectedItem is not ComboboxDataDto claim) return;

        var parts = claim.value.Split(" : ", 2);
        if (parts.Length != 2) return;

        var confirm = MessageBox.Show($"確定要移除聲明「{claim.value}」嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        var request = new RoleClaimRequest { roles = _selectedRoleName, type = parts[0], value = parts[1] };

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

            await LoadRoleClaimsAsync(_selectedRoleName);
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

    /// <summary>View-full-value buttons for RoleGrid/RoleClaimsGrid's CellTemplate (see NIBankECheckPane.xaml)
    /// - each column's Tag carries its own (possibly long) bound string; the shared ShowFullValue helper
    /// just opens it in FullValueWindow, same as GridColumnHelpers.ApplyTruncatedValueTemplate does for the
    /// auto-generated grids elsewhere in this pane.</summary>
    private void ViewFullRoleNameButton_Click(object sender, RoutedEventArgs e) => ShowFullValue(sender, "角色名稱");
    private void ViewFullRoleDescriptionButton_Click(object sender, RoutedEventArgs e) => ShowFullValue(sender, "角色描述");
    private void ViewFullRoleClaimButton_Click(object sender, RoutedEventArgs e) => ShowFullValue(sender, "聲明 (類型 : 值)");

    private static void ShowFullValue(object sender, string displayName)
    {
        if (sender is not FrameworkElement { Tag: string value } element) return;
        var window = new ApiTestClient.Windows.FullValueWindow(displayName, value) { Owner = Window.GetWindow(element) };
        window.Show();
    }

    // ---------------------------------------------------------------------------------------------------
    // 通用表單編號 (Generic form) - NIBankECheck.Controllers.GenericFormCodesController, ported from
    // BlazorNICheck's FormCode.razor/FormCodePM.razor/FormCodeManager.razor as a single combined
    // list+form panel (see the panel's XAML comment for why the three Blazor pages were merged into one).
    // ---------------------------------------------------------------------------------------------------

    private bool _suppressFormGridSelection;

    /// <summary>Calls GET /api/GenericFormCodes/GetGenericForms and binds the (client-side status-filtered)
    /// result to FormGrid. The list endpoint doesn't Include() sub-collections/RowRevision - selecting a row
    /// re-fetches the full record via GetGenericForm/{id} (see FormGrid_SelectionChanged).</summary>
    private async Task LoadFormsAsync()
    {
        GenericFormStatusText.Text = "查詢中...";
        FormGrid.ItemsSource = null;

        try
        {
            using var response = await Client.GetAsync("api/GenericFormCodes/GetGenericForms");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                GenericFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    /// <summary>
    /// FormFileContent (a byte[] PDF, often large), and the two sub-collection navigation properties, are
    /// not useful as auto-generated grid columns - cancel them. RowRevision (also byte[]) is likewise noise.
    /// </summary>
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

    /// <summary>Calls GET /api/GenericFormCodes/GetGenericForm/{id} for the full record (sub-collections +
    /// RowRevision included) and populates the edit form from it.</summary>
    private async Task LoadFormDetailAsync(long id)
    {
        GenericFormFormStatusText.Text = "";

        try
        {
            using var response = await Client.GetAsync($"api/GenericFormCodes/GetGenericForm/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                GenericFormFormStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var form = JsonSerializer.Deserialize<GenericFormCodeDto>(rawBody, JsonOptions);
            if (form is null)
            {
                GenericFormFormStatusText.Text = "回應內容為空。";
                return;
            }

            _currentForm = form;
            _pdfBytes = null; // Only set again if the user picks a *new* file to replace the loaded one.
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
        AgentCodeBox.Text = Client.UserName;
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

    /// <summary>Opens the currently-loaded/selected PDF bytes in a modeless PdfViewerWindow (WebView2's
    /// built-in PDF viewer). Prefers the not-yet-saved _pdfBytes (a file just picked via BrowsePdfButton)
    /// over the server-loaded _currentForm.FormFileContent, matching SavePdfButton_Click/Save's precedence.</summary>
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

    /// <summary>
    /// Parses PropertiesBox's "Tag=Value; Tag2=Value2" text into a properties list, reusing each existing
    /// property's Id when its Tag still appears (an update) so CollectionSyncHelper treats it as a scalar
    /// update rather than a delete+insert; a Tag with no match becomes Id=0 (insert); any originally-loaded
    /// Tag no longer present in the text box is naturally dropped from the list (delete).
    /// </summary>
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

        var status = GetComboContent(FormStatusBox) ?? "暫存草稿";
        var approveContent = ApproveContentBox.Text.Trim();

        // Always round-trip the previously-loaded approve-log history (plus one new entry if the user
        // filled in 本次審核意見) rather than ever sending null/empty - PutGenericForm appears to sync
        // whatever collection value it receives, including turning an omitted one into empty, so sending
        // null here risks silently wiping the form's approval history on an unrelated field edit.
        var approveLogs = new List<GenericFormApproveLogDto>(_currentForm?.listGenericFormApproveLogs ?? new());
        if (approveContent.Length > 0)
        {
            approveLogs.Add(new GenericFormApproveLogDto
            {
                Id = 0,
                GenericFormCodeId = _currentForm?.Id ?? 0,
                ApproveStep = status,
                ApproverCode = Client.UserName,
                ApproverName = Client.UserName,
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
                    AgentCode = Client.UserName,
                    Status = status,
                    ApprovePath = ApprovePathBox.Text.Trim(),
                    FormFileContent = _pdfBytes,
                    FormFileName = _pdfFileName,
                    listGenericFormProperties = ParsePropertiesFromTextBox(),
                    listGenericFormApproveLogs = approveLogs,
                };
                response = await Client.PostAsJsonAsync("api/GenericFormCodes/PostGenericForm", request);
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
                response = await Client.PutAsJsonAsync($"api/GenericFormCodes/PutGenericForm/{_currentForm.Id}", request);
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

        DeleteFormButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/GenericFormCodes/DeleteGenericForm/{_currentForm.Id}");

            if (!response.IsSuccessStatusCode)
            {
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

    // ---------------------------------------------------------------------------------------------------
    // InGoingBankCredential (POST /api/InGoing/SetBankCredential, GET /api/InGoing/GetBankCredential) -
    // InGoingController.cs - and OutGoingBankCredential (POST /api/OutGoing/SetBankCredential, GET
    // /api/OutGoing/GetBankCredential) - OutGoingController.cs. Same shape/pattern as NIECheckPane's
    // BankCredential panel: not per-row CRUD, each pair of endpoints reads/writes its own global slot in
    // NIDictionary (key "BankCredential") - InGoing (payee/收款行 side) uses field "_PayeeBank",
    // OutGoing (payer/付款行 side) uses field "_PayingBank". These were previously both hard-coded to
    // "_PayingBank" (a copy-paste bug that silently made InGoing clobber/read OutGoing's credential) - fixed
    // server-side in InGoingController.SetBankCredential/GetBankCredential, so the two panels below are now
    // genuinely independent.
    //
    // Exactly one of bankCredentialA (a PFX file) / bankCredentialB (a certificate-store lookup by
    // thumbprint) should be populated at a time on each Set call - the radio buttons pick which one is sent.
    // ---------------------------------------------------------------------------------------------------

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

    /// <summary>Opens the locally-selected PFX (_inGoingPfxBytes) with whatever's currently in
    /// InGoingPfxPasswordInput and shows its real certificate metadata, confirming the file/password are
    /// correct before sending SetBankCredential.</summary>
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

        InGoingSetCredentialButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/InGoing/SetBankCredential", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
        InGoingGetCredentialButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/InGoing/GetBankCredential");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            // Treat an empty body or a literal "null" token as "nothing set yet" without ever handing it to
            // the JSON parser - belt-and-suspenders alongside the server-side null-guard in GetBankCredential.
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

    /// <summary>Looks up InGoingCertThumbprintBox/InGoingStoreNameCombo/InGoingStoreLocationCombo's current
    /// values in this machine's own certificate store, confirming a certificate with that thumbprint is
    /// actually installed there before sending SetBankCredential.</summary>
    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (same API as
    /// PromptForSigningCertificateThumbprint above), but unlike that helper this one does NOT filter to
    /// private-key-bearing certificates: the store/location combo above can point at Root,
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

    /// <summary>Looks up OutGoingCertThumbprintBox/OutGoingStoreNameCombo/OutGoingStoreLocationCombo's current
    /// values in this machine's own certificate store, confirming a certificate with that thumbprint is
    /// actually installed there before sending SetBankCredential.</summary>
    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (same API as
    /// PromptForSigningCertificateThumbprint above), but unlike that helper this one does NOT filter to
    /// private-key-bearing certificates: the store/location combo above can point at Root,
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

    /// <summary>Opens the locally-selected PFX (_outGoingPfxBytes) with whatever's currently in
    /// OutGoingPfxPasswordInput and shows its real certificate metadata, confirming the file/password are
    /// correct before sending SetBankCredential.</summary>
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

        OutGoingSetCredentialButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SetBankCredential", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
        OutGoingGetCredentialButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/OutGoing/GetBankCredential");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingCredentialStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            // Treat an empty body or a literal "null" token as "nothing set yet" without ever handing it to
            // the JSON parser - belt-and-suspenders alongside the server-side null-guard in GetBankCredential.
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

    // ---------------------------------------------------------------------------------------------------
    // InGoingProtectedHeader / OutGoingProtectedHeader - POST/GET .../SetBankProtectedHeader,
    // .../GetBankProtectedHeader (InGoingController.cs / OutGoingController.cs). NIDictionary key
    // "ProtectedHeader", field "_PayeeBank" (InGoing) / "_PayingBank" (OutGoing) - each direction now has
    // its own slot (previously both controllers hard-coded "_PayingBank", the same collision bug
    // BankCredential had; fixed server-side in InGoingController).
    // ---------------------------------------------------------------------------------------------------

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

        InGoingSetProtectedHeaderButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/InGoing/SetBankProtectedHeader", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
        InGoingGetProtectedHeaderButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/InGoing/GetBankProtectedHeader");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            // As with GetBankCredential, treat an empty body or literal "null" as "nothing set yet" without
            // handing it to the JSON parser - belt-and-suspenders alongside the server-side null-guard now
            // in GetBankProtectedHeader.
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

        OutGoingSetProtectedHeaderButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SetBankProtectedHeader", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
        OutGoingGetProtectedHeaderButton.IsEnabled = false;

        try
        {
            using var response = await Client.GetAsync("api/OutGoing/GetBankProtectedHeader");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingProtectedHeaderStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
    // API8.0 帳號戶名查詢 - POST api/OutGoing/SendEnquery (OutGoingController.cs). Body is
    // ECheck.Models.API08.UserUnsignedData directly; response is HoldersCheckResponse. Unlike the other
    // panels in this file, this one deliberately has no client-side response model - the raw JSON the
    // server returns is pretty-printed and shown as-is, since the ask for this panel was a thin request/
    // response tester rather than a parsed summary.
    // ---------------------------------------------------------------------------------------------------

    private async void Api8SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        var request = new HoldersCheckUserUnsignedData
        {
            payeeBkCod = Api8PayeeBkCodBox.Text.Trim(),
            payeeAcctInfo = Api8PayeeAcctInfoBox.Text.Trim(),
            payeeNo = Api8PayeeNoBox.Text.Trim(),
            payeeIdNo = Api8PayeeIdNoBox.Text.Trim(),
        };

        Api8SubmitButton.IsEnabled = false;
        Api8StatusText.Text = "送出中...";
        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SendEnquery", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            Api8StatusText.Text = response.IsSuccessStatusCode
                ? "送出成功。"
                : $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
            // text - e.g. maskName "賴○德" would redisplay here as "賴○德". This is purely
            // a display re-serialization for the test client (not going into HTML), so it's safe to
            // relax the encoder to pass CJK and other non-ASCII characters through unescaped.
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

    /// <summary>Formats a BankCredential for display, deliberately omitting secret material (pfxPassword's
    /// plaintext value, pfxBytes' actual content) - only non-secret metadata is shown. Shared by both the
    /// InGoing and OutGoing panels above.</summary>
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

    /// <summary>
    /// Looks up a thumbprint in a Windows certificate store (always the store on the machine running THIS
    /// WPF app) and, if found, formats real certificate metadata/a validity verdict - same shape as
    /// DescribePfxCertificate below, but via a store lookup rather than opening PFX bytes directly. Shared by
    /// both the InGoing and OutGoing panels.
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

    /// <summary>
    /// Opens a PFX as an X509Certificate2 (EphemeralKeySet - never persisted to the Windows cert store/disk,
    /// just parsed in memory) and formats its real certificate metadata: Subject/Issuer/Thumbprint/Serial
    /// Number/validity window, plus a validity verdict computed by comparing NotBefore/NotAfter against the
    /// current time. Deliberately never includes the private key material or the plaintext password itself -
    /// only publicly-visible certificate fields, which is what "validity" actually means here (whether the
    /// cert's date window covers now), not a secrecy concern. Shared by both the InGoing and OutGoing panels.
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

    // ----------------------------------------------------------------------------------------------
    // Client Sign: builds ECheck.Models.API01.UserSignedSignaturePayload from the form, calls
    // POST /api/OutGoing/GetBase64ToSign (OutGoingController.cs) to get the Base64URL string to sign,
    // then signs it client-side against a certificate picked from the Windows cert store via
    // NIECheckCommon.Common.BouncyCastlePkcs7Signer - unlike every other panel in this app, this one
    // needs NIECheckCommon directly (not just HTTP), since the private key/signing operation has to
    // happen in this process against the user's own cert store, not on the server.
    // ----------------------------------------------------------------------------------------------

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

        ClientSignSubmitButton.IsEnabled = false;
        ClientSignStatusText.Text = "送出中（GetBase64ToSign）...";
        try
        {
            string base64;
            using (var response = await Client.PostAsJsonAsync("api/OutGoing/GetBase64ToSign", payload))
            {
                var rawBody = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    ClientSignStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                    ClientSignBase64Text.Text = PrettyPrintJson(rawBody);
                    return;
                }

                // GetBase64ToSign returns ActionResult<string> - the body is a plain JSON string literal
                // (quoted), not an object, so it needs unwrapping rather than being used as-is.
                base64 = JsonSerializer.Deserialize<string>(rawBody) ?? rawBody;
            }

            ClientSignBase64Text.Text = base64;

            ClientSignStatusText.Text = "請選擇簽章憑證...";
            var thumbprint = PromptForSigningCertificateThumbprint();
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

    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (the same one IE/Edge show for client-cert
    /// auth) over CurrentUser\My, restricted to certificates that actually carry a private key (anything
    /// else can't be used to sign). Returns the selected certificate's thumbprint, or null if the user
    /// cancelled or the store has no signable certificates.
    ///
    /// internal (not private) so Windows/EndorsementWindow.xaml.cs can reuse it for its own 背書轉讓
    /// signing step, instead of duplicating this dialog logic.
    /// </summary>
    internal static string? PromptForSigningCertificateThumbprint()
    {
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

        var signable = new X509Certificate2Collection();
        foreach (var cert in store.Certificates)
        {
            if (cert.HasPrivateKey) signable.Add(cert);
        }

        if (signable.Count == 0)
        {
            MessageBox.Show("目前使用者的憑證存放區（CurrentUser\\My）中找不到含私鑰的憑證。",
                "找不到可用憑證", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        var selected = X509Certificate2UI.SelectFromCollection(
            signable, "選擇簽章憑證", "請選擇要用來簽章 GetBase64ToSign 回傳內容的憑證（需含私鑰）：",
            X509SelectionFlag.SingleSelection);

        return selected.Count == 0 ? null : selected[0].Thumbprint;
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
    /// 付款行代號 already entered in ClientSignPayingBkCodBox. BankInfoDB.bankPlace/.Name/.bankTel map 1:1 onto
    /// IssueCheckWindow's 付款地/付款行名稱/付款行電話 fields (bankPlace/payingPlace both use the same 戶役政地區代碼
    /// scheme per BankInfoDB's own doc comment), so the result becomes that window's pre-filled initial
    /// values. DisplayLine is rendered into ClientSignBankInfoText by the caller (above the SendCheck
    /// response box) alongside LookupPayeeBankInfoAsync's and LookupDrawerInfoAsync's own lines, so the
    /// translation is visible even before/without opening the dialog.
    ///
    /// 付款行代號 is 9 digits: 2 碼交換區碼 + 3 碼銀行代碼 + 4 碼分行代碼 (see e.g. ECheckLoginData.cs's payingBkCod doc
    /// comment) - only the trailing 7 digits (銀行代碼+分行代碼) match BankInfoDB.Code's own 7-digit format
    /// ("0170089"-style). The leading 2-digit clearing-zone prefix is stripped before querying; without this
    /// the 9-digit value could never match a 7-digit stored Code via QueryBankInfo's StartsWith filter.
    ///
    /// QueryBankInfo itself still matches via StartsWith, so an exact match on the derived 7-digit code is
    /// preferred over the first prefix hit when several codes share a prefix. Never throws - on any miss
    /// (empty code box, no match, HTTP/JSON failure) DisplayLine explains why and PayingPlace/PayingBkName/
    /// PayingBkTel come back null, leaving IssueCheckWindow to open with those fields blank rather than
    /// blocking the flow.
    /// </summary>
    private async Task<(string? PayingPlace, string? PayingBkName, string? PayingBkTel, string DisplayLine)> LookupPayingBankInfoAsync()
    {
        var rawCode = ClientSignPayingBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(rawCode))
        {
            return (null, null, null, "尚未輸入付款行代號，略過付款行資訊查詢。");
        }

        // Drop the 2-digit 交換區碼 prefix when present so we query on the 7-digit 銀行代碼+分行代碼 that
        // BankInfoDB.Code actually stores (e.g. "011234567" -> "1234567").
        var code = rawCode.Length == 9 ? rawCode.Substring(2) : rawCode;

        try
        {
            var request = new BankInfoQuery { Code = code };
            using var response = await Client.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request);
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
    /// ClientSignPayeeBkCodBox. Same 9-digit-format-minus-2-digit-clearing-zone-prefix handling as
    /// LookupPayingBankInfoAsync (see that method's doc comment) - only the trailing 7 digits match
    /// BankInfoDB.Code. Purely informational: ECheck.Models.API01.CheckInfo has no 提示行所在地/提示行名稱 field of
    /// its own to pre-fill (only 付款行 gets one), so this only produces a DisplayLine for
    /// ClientSignBankInfoText and never returns data to prefill IssueCheckWindow. Never throws - on any miss
    /// (empty code box, no match, HTTP/JSON failure) DisplayLine explains why.
    /// </summary>
    private async Task<string> LookupPayeeBankInfoAsync()
    {
        var rawCode = ClientSignPayeeBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(rawCode))
        {
            return "尚未輸入提示行代號，略過提示行資訊查詢。";
        }

        var code = rawCode.Length == 9 ? rawCode.Substring(2) : rawCode;

        try
        {
            var request = new BankInfoQuery { Code = code };
            using var response = await Client.PostAsJsonAsync("api/BankInfoDBs/QueryBankInfo", request);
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
    /// OutGoingController.cs - same endpoint the standalone Api8SubmitButton_Click below calls), keyed on
    /// the 提示行代號/執票人帳號/執票人身分識別代碼/執票人身份資訊 already entered in ClientSignPayeeBkCodBox/
    /// ClientSignPayeeAcctInfoBox/ClientSignPayeeNoBox/ClientSignPayeeIdNoBox. Only called from
    /// IssueCheckButton_Click when ClientSignGetMaskedNameCheckBox is checked - unlike the other Lookup*
    /// methods here, this one hits a real cross-institution API call (not a local DB lookup), so it's opt-in
    /// rather than automatic. Per HoldersCheckResponse's own IValidatableObject rule, maskName is only
    /// guaranteed present when rCode == "0000"; any other rCode (query rejected/查無戶名/etc.) is treated as
    /// a miss, not an error - the DisplayLine explains why and the caller falls back to manual entry rather
    /// than blocking the Issue Check flow. Never throws - same defensive pattern as the other Lookup*
    /// methods (empty required box, HTTP/JSON failure) all fold into a DisplayLine instead.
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
        // LookupPayeeBankInfoAsync (see those methods) - ClientSignPayeeBkCodBox holds the 9-digit 提示行代號
        // (e.g. "010040071"), but ECheck.Models.API08.UserUnsignedData.payeeBkCod is [RegularExpression(@"^\d{7}$")]
        // - it wants only the 7-digit 銀行代碼+分行代碼 (e.g. "0040071"), same as Api8PayeeBkCodBox (MaxLength=7)
        // on the standalone API 8.0 panel below.
        var payeeBkCod = rawPayeeBkCod.Length == 9 ? rawPayeeBkCod.Substring(2) : rawPayeeBkCod;

        // Same 右靠左補0至16碼 handling as ClientSignSubmitButton_Click's own payeeAcctInfo (see that method's
        // comment right above its own PadLeft(16, '0') call) - UserUnsignedData.payeeAcctInfo is
        // [StringLength(16,16)] + [RegularExpression(@"^\d{16}$")], so the typed account number (normally
        // shorter than 16 digits) has to be zero-padded, not sent as-is. This was the second thing missing
        // here (the first was payeeBkCod above) - both caused the same 400 before OutGoingController.
        // SendEnquery's body ever ran, which is why nothing about either miss ever showed up server-side.
        var payeeAcctInfo = payeeAcctInfoRaw.PadLeft(16, '0');

        try
        {
            var request = new HoldersCheckUserUnsignedData
            {
                payeeBkCod = payeeBkCod,
                payeeAcctInfo = payeeAcctInfo,
                payeeNo = payeeNo,
                payeeIdNo = payeeIdNo,
            };
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SendEnquery", request);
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
    /// api/CheckAccountInfoDBs/QueryCheckLocal (CheckAccountInfoDBsController.cs - same endpoint/model as the
    /// "CheckAccountInfo CRUD" panel above), keyed on the 發票人帳號 already entered in
    /// ClientSignDrwrAcctNoBox. CheckAccountInfoDB.drwr/.drwrPlace map 1:1 onto IssueCheckWindow's 發票人戶名
    /// /發票地 fields. DisplayLine is rendered into ClientSignBankInfoText by the caller alongside
    /// LookupPayingBankInfoAsync's/LookupPayeeBankInfoAsync's own lines. QueryCheckLocal matches drwrAcctNo
    /// exactly (both an equality and a StartsWith condition are applied server-side, so effectively exact),
    /// so the first result is used as-is. Never throws - on any miss (empty account box, no match, HTTP/JSON
    /// failure) DisplayLine explains why and Drwr/DrwrPlace come back null, leaving IssueCheckWindow to open
    /// with those fields blank rather than blocking the flow.
    /// </summary>
    private async Task<(string? Drwr, string? DrwrPlace, string DisplayLine)> LookupDrawerInfoAsync()
    {
        var drwrAcctNo = ClientSignDrwrAcctNoBox.Text.Trim();
        if (string.IsNullOrEmpty(drwrAcctNo))
        {
            return (null, null, "尚未輸入發票人帳號，略過發票人戶名／發票地查詢。");
        }

        try
        {
            var request = new CheckAccountInfoQuery { drwrAcctNo = drwrAcctNo };
            using var response = await Client.PostAsJsonAsync("api/CheckAccountInfoDBs/QueryCheckLocal", request);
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
    /// above (SendCheck only reads TransData.userSignedSignature/userUnsignedData - see its own doc comment
    /// in OutGoingController.cs - everything else is filled in server-side).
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

        IssueCheckButton.IsEnabled = false;
        ClientSignStatusText.Text = "送出中（SendCheck）...";
        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutGoing/SendCheck", transData);
            var rawBody = await response.Content.ReadAsStringAsync();

            ClientSignStatusText.Text = response.IsSuccessStatusCode
                ? "支票簽發成功。"
                : $"SendCheck 失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    // ----------------------------------------------------------------------------------------------
    // Ingoing query (api/InCheckDBExs/QueryCheckLocal) - read-only. InCheckDBExsController.QueryCheckLocal
    // takes a NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBExQuery body (every field optional; only
    // non-empty ones become filters - see that controller for the exact Where() clauses) and returns a bare
    // JSON array of CheckDBEx, fully populated (userUnsignedData/userSignedInfo/endorseSignedInfo/
    // depositCheckInfo/returnCheckInfo and their children) via the same AsSplitQuery() Include chain used by
    // GetCheckDBEx. checkD is declared on CheckDBExQuery but QueryCheckLocal never applies it as a filter,
    // so it's deliberately left off this form - a box for it would silently do nothing.
    // ----------------------------------------------------------------------------------------------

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
    /// CheckDBExRow - see Models/CheckDBExQueryModels.cs) to InGoingQueryResultsGrid. Like
    /// CheckAccountInfoDBsController.QueryCheckLocal, InCheckDBExsController.QueryCheckLocal swallows
    /// exceptions and returns Ok(emptyList) either way, so "0 筆" here can mean either "no matches" or a
    /// server-side error - not distinguishable from the HTTP response alone.</summary>
    private async Task SearchInGoingAsync()
    {
        InGoingQueryStatusText.Text = "查詢中...";
        InGoingQueryResultsGrid.ItemsSource = null;

        var request = new CheckDBExQuery
        {
            // CheckDBExQuery/QueryCheckLocal both take inquBegD/inquEndD as plain yyyyMMdd strings (see
            // InCheckDBExsController.QueryCheckLocal's own TryParseExact("yyyyMMdd", ...) parsing), so a
            // picked DateTime is formatted to that shape here; no selection means "no filter" (empty string).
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/InCheckDBExs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InGoingQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    // ----------------------------------------------------------------------------------------------
    // Outgoing query (api/OutCheckDBExs/QueryCheckLocal) - read-only. Same form/grid/detail-template shape
    // as Ingoing query above (OutCheckDBExsController.QueryCheckLocal takes the same CheckDBExQuery body and
    // applies the exact same Where() clauses field-for-field, including the payeeAcctInfo quirk and checkD
    // never being wired up), just querying CheckDBExs for the outgoing/paying side instead - see
    // OutCheckDBExsController.cs to confirm.
    // ----------------------------------------------------------------------------------------------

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
    /// CheckDBExRow - see Models/CheckDBExQueryModels.cs) to OutGoingQueryResultsGrid. Like
    /// InCheckDBExsController.QueryCheckLocal, OutCheckDBExsController.QueryCheckLocal swallows exceptions
    /// and returns Ok(emptyList) either way, so "0 筆" here can mean either "no matches" or a server-side
    /// error - not distinguishable from the HTTP response alone.</summary>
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutCheckDBExs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutGoingQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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
            OutGoingQueryStatusText.Text = "要求逗時。";
        }
        catch (JsonException)
        {
            OutGoingQueryStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    /// <summary>Opens an "...attachFile" detail row's decoded PDF bytes (CheckDBExDetailField.PdfBytes) in
    /// the same modeless PdfViewerWindow (WebView2) that 通用表單編號's ViewPdfButton_Click already uses.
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

    /// <summary>Opens an "...attachFile" detail row's decoded Excel/legacy-Office bytes
    /// (CheckDBExDetailField.ExcelBytes) by saving to a temp file and launching the OS's own default
    /// handler for that extension (UseShellExecute) - there's no built-in spreadsheet renderer to embed
    /// in-app the way PdfViewerWindow embeds WebView2's PDF viewer. The temp file is left for the OS's own
    /// temp-folder cleanup, since (unlike PdfViewerWindow) there's no window-Closed event here to hook a
    /// delete onto - the external app owns it once launched.</summary>
    /// <summary>Opens a detail row's full, untruncated Value (CheckDBExDetailField.DisplayValue truncates
    /// past 40 chars for the grid row itself) in FullValueWindow. sender is the Button inside the
    /// RowDetailsTemplate; its DataContext is the CheckDBExDetailField for that particular row.</summary>
    private void ViewFullValueButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckDBExDetailField field }) return;

        var viewer = new FullValueWindow(field.Name, field.Value) { Owner = Window.GetWindow(this) };
        viewer.Show();
    }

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
    // Payee Action - copied from Ingoing query above (same POST api/InCheckDBExs/QueryCheckLocal query),
    // plus a "選擇動作" radio-button row and a "動作" grid column. PayeeActionRadio_Checked (one shared
    // handler for all seven RadioButtons) just sets PayeeActionResultsGrid.Tag to whichever button's
    // Content was checked; the column's CellTemplate button binds its own Content back to that Tag via
    // RelativeSource, so every row's button label follows the current selection automatically. Each of the
    // seven pop-up windows below is a placeholder for now - see Windows/EndorsementWindow.xaml.cs and its
    // six siblings ("later we work on these panes").
    // ----------------------------------------------------------------------------------------------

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

    /// <summary>Calls POST /api/InCheckDBExs/QueryCheckLocal and binds the results (wrapped as CheckDBExRow
    /// - see Models/CheckDBExQueryModels.cs) to PayeeActionResultsGrid - identical query/binding to
    /// SearchInGoingAsync above, just targeting this panel's own filter boxes/grid/status text.</summary>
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/InCheckDBExs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                PayeeActionStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    /// <summary>Shared Checked handler for all seven action RadioButtons - just copies the checked button's
    /// own Content (its Chinese label) onto PayeeActionResultsGrid.Tag, which the grid's "動作" column
    /// CellTemplate binds back via RelativeSource for every row's button label.</summary>
    private void PayeeActionRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Content: string label } && PayeeActionResultsGrid is not null)
            PayeeActionResultsGrid.Tag = label;
    }

    /// <summary>Opens the pop-up window for whichever action is currently selected (PayeeActionResultsGrid.Tag),
    /// for the row the clicked button belongs to. sender is the Button inside the "動作" column's
    /// CellTemplate; its DataContext is the CheckDBExRow for that particular row. Each window below is a
    /// placeholder pending its own business logic - this only wires up which one opens and what row it
    /// gets.
    ///
    /// Wired to the button's PreviewMouseLeftButtonDown rather than Click - RadGridView's own row/cell
    /// selection handling swallows the routed Click event on a row's first click (it just selects the row
    /// and scrolls it into view), so the popup only opened on the second click. The tunneling
    /// PreviewMouseLeftButtonDown reaches this button before RadGridView gets a chance to intercept it, so
    /// the popup now opens on the very first click, with no intermediate scroll-into-view step.</summary>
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

        Window? popup = action switch
        {
            "背書轉讓" => new EndorsementWindow(row, Client),
            "改存" => new RedepositWindow(row, Client),
            "退回" => new ReturnCheckWindow(row, Client),
            "作廢" => new VoidCheckWindow(row, Client),
            "融資註記" => new FinancingMarkWindow(row, Client),
            "取消融資註記" => new FinancingMarkCancelWindow(row, Client),
            "變更提示日" => new ChangePresentationDateWindow(row, Client),
            "當日提示" => new SameDayPresentWindow(row, Client),
            _ => null,
        };
        if (popup is null) return;

        popup.Owner = Window.GetWindow(this);
        popup.Show();
    }

    /// <summary>Handles the "刪除" Payee Action: confirms, then calls DELETE
    /// api/InCheckDBExs/DeleteCheckDBEx/{id} for the row (InCheckDBExsController.cs - the payee/holder
    /// side CheckDBEx table this panel's own PayeeActionResultsGrid is querying), and re-runs the
    /// current search on success - same confirm/call/refresh pattern as BankDeleteButton_Click above,
    /// just against this panel's own grid/status text instead of a dedicated delete button.</summary>
    private async Task DeletePayeeActionRowAsync(CheckDBExRow row)
    {
        var confirm = MessageBox.Show($"確定要刪除支票「{row.checkNo}」（Id={row.Id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var response = await Client.DeleteAsync($"api/InCheckDBExs/DeleteCheckDBEx/{row.Id}");
            if (!response.IsSuccessStatusCode)
            {
                var rawBody = await response.Content.ReadAsStringAsync();
                PayeeActionStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    // ----------------------------------------------------------------------------------------------
    // Drawer Action - copied from OutGoing query above (same POST api/OutCheckDBExs/QueryCheckLocal
    // query - the drawer/paying side, unlike Payee Action's api/InCheckDBExs/QueryCheckLocal above),
    // plus a "選擇動作" radio-button row and a "動作" grid column, same pattern as Payee Action.
    // DrawerActionRadio_Checked (one shared handler for all four RadioButtons) just sets
    // DrawerActionResultsGrid.Tag to whichever button's Content was checked; the column's CellTemplate
    // button binds its own Content back to that Tag via RelativeSource, so every row's button label
    // follows the current selection automatically. The four actions are API4.cs's OperECheckRequest.txType
    // 05/06/08/09 (撤銷付款委託/取消撤銷付款委託/假處份退票/撤銷假處份) - each pop-up window below is a
    // placeholder for now, same as Payee Action's siblings were before being filled in one at a time
    // ("later we work on these panes").
    // ----------------------------------------------------------------------------------------------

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

    /// <summary>Calls POST /api/OutCheckDBExs/QueryCheckLocal and binds the results (wrapped as CheckDBExRow
    /// - see Models/CheckDBExQueryModels.cs) to DrawerActionResultsGrid - identical query/binding to
    /// SearchOutGoingAsync above, just targeting this panel's own filter boxes/grid/status text.</summary>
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutCheckDBExs/QueryCheckLocal", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                DrawerActionStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    /// <summary>Shared Checked handler for all four action RadioButtons - just copies the checked button's
    /// own Content (its Chinese label) onto DrawerActionResultsGrid.Tag, which the grid's "動作" column
    /// CellTemplate binds back via RelativeSource for every row's button label.</summary>
    private void DrawerActionRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Content: string label } && DrawerActionResultsGrid is not null)
            DrawerActionResultsGrid.Tag = label;
    }

    /// <summary>Opens the pop-up window for whichever action is currently selected (DrawerActionResultsGrid.Tag),
    /// for the row the clicked button belongs to. sender is the Button inside the "動作" column's
    /// CellTemplate; its DataContext is the CheckDBExRow for that particular row. Each window below is a
    /// placeholder pending its own business logic - this only wires up which one opens and what row it
    /// gets. Wired to PreviewMouseLeftButtonDown for the same reason as PayeeActionRowButton_Click above -
    /// see that method's own comment.</summary>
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

        Window? popup = action switch
        {
            "撤銷付款委託" => new RevokePaymentOrderWindow(row, Client),
            "取消撤銷付款委託" => new CancelRevokePaymentOrderWindow(row, Client),
            "假處份退票" => new ProvisionalSeizureReturnWindow(row, Client),
            "撤銷假處份" => new CancelProvisionalSeizureWindow(row, Client),
            _ => null,
        };
        if (popup is null) return;

        popup.Owner = Window.GetWindow(this);
        popup.Show();
    }

    /// <summary>Handles the "刪除" Drawer Action: confirms, then calls DELETE
    /// api/OutCheckDBExs/DeleteCheckDBEx/{id} for the row (OutCheckDBExsController.cs - the
    /// drawer/paying side CheckDBEx table this panel's own DrawerActionResultsGrid is querying), and
    /// re-runs the current search on success - same pattern as DeletePayeeActionRowAsync above, just
    /// against the Out* controller/grid/status text instead of the In* one.</summary>
    private async Task DeleteDrawerActionRowAsync(CheckDBExRow row)
    {
        var confirm = MessageBox.Show($"確定要刪除支票「{row.checkNo}」（Id={row.Id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var response = await Client.DeleteAsync($"api/OutCheckDBExs/DeleteCheckDBEx/{row.Id}");
            if (!response.IsSuccessStatusCode)
            {
                var rawBody = await response.Content.ReadAsStringAsync();
                DrawerActionStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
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

    // ----------------------------------------------------------------------------------------------
    // Ingoing Msg Query (api/SignedDataMsgDBsIn/QuerySignedDataMsgDB) - read-only. Queries SignedDataMsgDB,
    // the raw request/reply log for inbound bank-to-bank messages. See SignedDataMsgDBsInController.cs for
    // the exact Where() clauses this mirrors: RequestDateTime/ReplyDateTime use >=/<=, sourceID/destID use
    // StartsWith, and msgCode/msgJsonRequest/msgJsonReply use Contains (msgCode's own doc comment claims
    // StartsWith, but the controller code actually calls .Contains() - this form follows the real
    // behaviour). txNo and time are declared on SignedDataMsgDBQuery but never wired into a Where() there,
    // so - same convention as CheckDBExQuery.checkD elsewhere in this pane - they're left off this form.
    // ----------------------------------------------------------------------------------------------

    /// <summary>Shared PreviewMouseWheel handler for the Ingoing/Outgoing Msg Query RowDetailsTemplate's
    /// own inner ScrollViewer (wraps msgCode/msgJsonRequest/msgJsonReply - msgJsonRequest/msgJsonReply can
    /// be long pretty-printed JSON that regularly exceeds that ScrollViewer's Border's MaxHeight=320).
    /// RadGridView owns an outer ScrollViewer of its own for scrolling between ROWS, and by default it
    /// intercepts PreviewMouseWheel before a nested plain ScrollViewer ever sees it - every wheel notch
    /// over the row-details area just scrolls/collapses the ROW instead of the JSON text inside it, so
    /// the tail end of a long msgJsonRequest/msgJsonReply was never reachable by mouse wheel (only by
    /// dragging the easy-to-miss scrollbar thumb directly). This scrolls the inner ScrollViewer itself and
    /// marks the event Handled so it stops bubbling up to the grid - except right at this content's own
    /// top/bottom edge, where letting the event continue bubbling preserves the grid's normal
    /// scroll-between-rows behaviour.</summary>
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
    /// List&lt;SignedDataMsgDB&gt; straight to InMsgQueryResultsGrid (no wrapper row type - unlike
    /// CheckDBExRow, SignedDataMsgDB's own properties are already flat enough to bind directly; the two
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/SignedDataMsgDBsIn/QuerySignedDataMsgDB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                InMsgQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    // ----------------------------------------------------------------------------------------------
    // Outgoing Msg Query (api/SignedDataMsgDBsOut/QuerySignedDataMsgDB) - read-only. Queries SignedDataMsgDB,
    // the raw request/reply log for outbound bank-to-bank messages. See SignedDataMsgDBsOutController.cs for
    // the exact Where() clauses this mirrors: RequestDateTime/ReplyDateTime use >=/<=, sourceID/destID use
    // StartsWith, and msgCode/msgJsonRequest/msgJsonReply use Contains (msgCode's own doc comment claims
    // StartsWith, but the controller code actually calls .Contains() - this form follows the real
    // behaviour). txNo and time are declared on SignedDataMsgDBQuery but never wired into a Where() there,
    // so - same convention as CheckDBExQuery.checkD elsewhere in this pane - they're left off this form.
    // ----------------------------------------------------------------------------------------------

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
    /// List&lt;SignedDataMsgDB&gt; straight to OutMsgQueryResultsGrid (no wrapper row type - unlike
    /// CheckDBExRow, SignedDataMsgDB's own properties are already flat enough to bind directly; the two
    /// large JSON blobs are shown via RowDetailsTemplate instead of grid columns).</summary>
    private async Task SearchOutMsgQueryAsync()
    {
        OutMsgQueryStatusText.Text = "查詢中...";
        OutMsgQueryResultsGrid.ItemsSource = null;

        // RequestDateTimeBegin/ReplyDateTimeBegin are taken as-picked (midnight of that day), but the
        // *End dates are pushed to the very end of that day - SignedDataMsgDBQuery's End fields are real
        // DateTime? values compared with <=, not the yyyyMMdd-string dates used elsewhere in this pane, so
        // leaving an End date at midnight would silently exclude every record from later that same day.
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/SignedDataMsgDBsOut/QuerySignedDataMsgDB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                OutMsgQueryStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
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

    // ----------------------------------------------------------------------------------------------
    // 電子支票資訊查詢 / 單一電子支票交易歷程查詢 (API 7.0 InGoingController.QueryCheck, txType=01/02).
    // Both POST a bare ECheck.Models.API07.ReqUserUnsignedData (the controller wraps it itself via
    // SendMessageWrapperAsync, same convention as SendAlter's UserUnsignedData) - txType goes on the query
    // string, same as every other SendAlter/QueryCheck caller in this pane. ECheck.Models.API07 types are
    // fully-qualified rather than adding a "using ECheck.Models.API07;" - this file already avoids blanket
    // usings that could collide (see GridColumnHelpers.cs's JsonPrettyConverter doc comment on the same
    // convention, which points back here).
    // ----------------------------------------------------------------------------------------------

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

    /// <summary>Calls POST api/InGoing/QueryCheck?txType=01 (InGoingController.QueryCheck - API 7.0 查詢支票
    /// 資料內容). Binds the returned qryCheckResult.checkList straight to QryCheckInfoResultsGrid via dotted
    /// binding paths - QryCheckListItem's own nested shape (API7.cs) is already flat enough that no wrapper
    /// row type is needed, same reasoning as the Msg Query panels' own SignedDataMsgDB binding.</summary>
    private async Task SearchQryCheckInfoAsync()
    {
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

        // qryAcctNo is 9~16 碼，右靠左補 0（API7.cs's own doc comment on ReqUserUnsignedData.qryAcctNo） -
        // same zero-pad-to-16 convention as discntAcctNo (FinancingMarkWindow) and holders-check callers
        // elsewhere in this pane.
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
            using var response = await Client.PostAsJsonAsync("api/InGoing/QueryCheck?txType=01", reqUserUnsignedData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                QryCheckInfoStatusText.Text = $"查詢失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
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

    /// <summary>Calls POST api/InGoing/QueryCheck?txType=02 (InGoingController.QueryCheck - API 7.0 查詢支票
    /// 資料內容，單一支票交易歷程). checkInfo is functionally required for txType="02"
    /// (ReqUserUnsignedData.checkInfo's own doc comment, API7.cs), though not enforced via [Required]
    /// there, so it's validated client-side below before sending - same approach as
    /// ProvisionalSeizureReturnWindow's memoList check. Response's checkTxResult has one checkBaseInfo
    /// (there's only ever one, so it's shown as a text summary rather than a one-row grid) plus two lists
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
        // 查詢日期類型 - functionally optional (same as QryCheckInfoPanel's own qryDateType combo), but
        // unlike that panel this one's own checkD/checkNo/checkType/payingBkCod/drwrAcctNo already pin
        // down a single check, so inquBegD/inquEndD (a date *range*) wouldn't mean anything here - only
        // qryDateType itself is exposed, per what was asked for (依支票日期查詢／依提示日期查詢).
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

        try
        {
            using var response = await Client.PostAsJsonAsync("api/InGoing/QueryCheck?txType=02", reqUserUnsignedData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                QryCheckTxHistoryStatusText.Text = $"查詢失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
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

    // ----------------------------------------------------------------------------------------------
    // EC01 參加銀行總行代碼 查詢 (api/Ec01BankDetails/Query) - see Ec01BankDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec01 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec01QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is not Telerik.Windows.Controls.GridViewDataColumn dataColumn) return;

        if (typeof(NIECheckCommon.Models.Ec01BankDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
        else if (dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec01BankDetailDB.BankCode))
        {
            // BankCode is a long (not string), so the leading zero (0170089) only survives as display
            // formatting, not in the underlying numeric value (170089) - same reasoning as the matching
            // branch in NIECheckPane.xaml.cs's own Ec01ResultsGrid_AutoGeneratingColumn.
            dataColumn.DataFormatString = "{0:D7}";
        }
    }

    private void Ec01QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc01QAsync();
    }

    private async void Ec01QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc01QAsync();

    private void Ec01QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec01QBankCodeFilterBox.Text = "";
        Ec01QBankNameFilterBox.Text = "";
        Ec01QActivateDateFilterBox.Text = "";
        Ec01QDeactivateDateFilterBox.Text = "";
        Ec01QResultsGrid.ItemsSource = null;
        Ec01QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec01BankDetails/Query (Ec01BankDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc01QAsync()
    {
        Ec01QStatusText.Text = "查詢中...";
        Ec01QResultsGrid.ItemsSource = null;

        var request = new Ec01QueryFilter
        {
            BankCode = long.TryParse(Ec01QBankCodeFilterBox.Text.Trim(), out var filterBankCode) ? filterBankCode : (long?)null,
            BankName = string.IsNullOrWhiteSpace(Ec01QBankNameFilterBox.Text) ? null : Ec01QBankNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec01QActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec01QDeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec01BankDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec01QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec01BankDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec01QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec01QResultsGrid.ItemsSource = result;
            Ec01QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec01QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec01QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec01QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC02 參加銀行分行代碼 查詢 (api/Ec02BranchDetails/Query) - see Ec02BranchDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec02 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec02QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is not Telerik.Windows.Controls.GridViewDataColumn dataColumn) return;

        if (typeof(NIECheckCommon.Models.Ec02BranchDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
        else if (dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec02BranchDetailDB.BranchCode)
            || dataColumn.UniqueName == nameof(NIECheckCommon.Models.Ec02BranchDetailDB.HeadBankCode))
        {
            // Same reasoning as Ec01QResultsGrid_AutoGeneratingColumn's BankCode branch above.
            dataColumn.DataFormatString = "{0:D7}";
        }
    }

    private void Ec02QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc02QAsync();
    }

    private async void Ec02QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc02QAsync();

    private void Ec02QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec02QBranchCodeFilterBox.Text = "";
        Ec02QHeadBankCodeFilterBox.Text = "";
        Ec02QBranchShortNameFilterBox.Text = "";
        Ec02QActivateDateFilterBox.Text = "";
        Ec02QDeactivateDateFilterBox.Text = "";
        Ec02QExchangeZoneCodeFilterBox.Text = "";
        Ec02QCityCodeFilterBox.Text = "";
        Ec02QSyncWithHeadBankFilterBox.Text = "";
        Ec02QResultsGrid.ItemsSource = null;
        Ec02QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec02BranchDetails/Query (Ec02BranchDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc02QAsync()
    {
        Ec02QStatusText.Text = "查詢中...";
        Ec02QResultsGrid.ItemsSource = null;

        var request = new Ec02QueryFilter
        {
            BranchCode = long.TryParse(Ec02QBranchCodeFilterBox.Text.Trim(), out var filterBranchCode) ? filterBranchCode : (long?)null,
            HeadBankCode = long.TryParse(Ec02QHeadBankCodeFilterBox.Text.Trim(), out var filterHeadBankCode) ? filterHeadBankCode : (long?)null,
            BranchShortName = string.IsNullOrWhiteSpace(Ec02QBranchShortNameFilterBox.Text) ? null : Ec02QBranchShortNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec02QActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec02QDeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
            ExchangeZoneCode = long.TryParse(Ec02QExchangeZoneCodeFilterBox.Text.Trim(), out var filterExchangeZoneCode) ? filterExchangeZoneCode : (long?)null,
            CityCode = long.TryParse(Ec02QCityCodeFilterBox.Text.Trim(), out var filterCityCode) ? filterCityCode : (long?)null,
            SyncWithHeadBank = string.IsNullOrWhiteSpace(Ec02QSyncWithHeadBankFilterBox.Text) ? null : Ec02QSyncWithHeadBankFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec02BranchDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec02QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec02BranchDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec02QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec02QResultsGrid.ItemsSource = result;
            Ec02QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec02QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec02QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec02QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC03 手續費代碼 查詢 (api/Ec03FeeCodeDetails/Query) - see Ec03FeeCodeDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec03 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec03QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec03FeeCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec03QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc03QAsync();
    }

    private async void Ec03QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc03QAsync();

    private void Ec03QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec03QFeeCodeFilterBox.Text = "";
        Ec03QItemNameFilterBox.Text = "";
        Ec03QActivateDateFilterBox.Text = "";
        Ec03QRemarkFilterBox.Text = "";
        Ec03QResultsGrid.ItemsSource = null;
        Ec03QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec03FeeCodeDetails/Query (Ec03FeeCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc03QAsync()
    {
        Ec03QStatusText.Text = "查詢中...";
        Ec03QResultsGrid.ItemsSource = null;

        var request = new Ec03QueryFilter
        {
            FeeCode = long.TryParse(Ec03QFeeCodeFilterBox.Text.Trim(), out var filterFeeCode) ? filterFeeCode : (long?)null,
            ItemName = string.IsNullOrWhiteSpace(Ec03QItemNameFilterBox.Text) ? null : Ec03QItemNameFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec03QActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            Remark = string.IsNullOrWhiteSpace(Ec03QRemarkFilterBox.Text) ? null : Ec03QRemarkFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec03FeeCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec03QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec03FeeCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec03QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec03QResultsGrid.ItemsSource = result;
            Ec03QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec03QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec03QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec03QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC04 交易回應代碼 查詢 (api/Ec04ErrorCodeDetails/Query) - see Ec04ErrorCodeDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec04 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec04QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec04ErrorCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec04QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc04QAsync();
    }

    private async void Ec04QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc04QAsync();

    private void Ec04QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec04QTxCategoryCodeFilterBox.Text = "";
        Ec04QStatusCodeFilterBox.Text = "";
        Ec04QTxErrorCodeFilterBox.Text = "";
        Ec04QDescriptionFilterBox.Text = "";
        Ec04QResultsGrid.ItemsSource = null;
        Ec04QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec04ErrorCodeDetails/Query (Ec04ErrorCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc04QAsync()
    {
        Ec04QStatusText.Text = "查詢中...";
        Ec04QResultsGrid.ItemsSource = null;

        var request = new Ec04QueryFilter
        {
            TxCategoryCode = string.IsNullOrWhiteSpace(Ec04QTxCategoryCodeFilterBox.Text) ? null : Ec04QTxCategoryCodeFilterBox.Text.Trim(),
            StatusCode = string.IsNullOrWhiteSpace(Ec04QStatusCodeFilterBox.Text) ? null : Ec04QStatusCodeFilterBox.Text.Trim(),
            TxErrorCode = string.IsNullOrWhiteSpace(Ec04QTxErrorCodeFilterBox.Text) ? null : Ec04QTxErrorCodeFilterBox.Text.Trim(),
            Description = string.IsNullOrWhiteSpace(Ec04QDescriptionFilterBox.Text) ? null : Ec04QDescriptionFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec04ErrorCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec04QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec04ErrorCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec04QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec04QResultsGrid.ItemsSource = result;
            Ec04QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec04QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec04QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec04QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC05 申購用途代碼 查詢 (api/Ec05PurposeCodeDetails/Query) - see Ec05PurposeCodeDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec05 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec05QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec05PurposeCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec05QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc05QAsync();
    }

    private async void Ec05QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc05QAsync();

    private void Ec05QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec05QPurposeCodeFilterBox.Text = "";
        Ec05QPurposeNameFilterBox.Text = "";
        Ec05QResultsGrid.ItemsSource = null;
        Ec05QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec05PurposeCodeDetails/Query (Ec05PurposeCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc05QAsync()
    {
        Ec05QStatusText.Text = "查詢中...";
        Ec05QResultsGrid.ItemsSource = null;

        var request = new Ec05QueryFilter
        {
            PurposeCode = string.IsNullOrWhiteSpace(Ec05QPurposeCodeFilterBox.Text) ? null : Ec05QPurposeCodeFilterBox.Text.Trim(),
            PurposeName = string.IsNullOrWhiteSpace(Ec05QPurposeNameFilterBox.Text) ? null : Ec05QPurposeNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec05PurposeCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec05QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec05PurposeCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec05QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec05QResultsGrid.ItemsSource = result;
            Ec05QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec05QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec05QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec05QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC06 交換區碼 查詢 (api/Ec06ExchangeZoneDetails/Query) - see Ec06ExchangeZoneDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec06 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec06QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec06ExchangeZoneDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec06QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc06QAsync();
    }

    private async void Ec06QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc06QAsync();

    private void Ec06QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec06QExchangeZoneCodeFilterBox.Text = "";
        Ec06QExchangeZoneNameFilterBox.Text = "";
        Ec06QResultsGrid.ItemsSource = null;
        Ec06QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec06ExchangeZoneDetails/Query (Ec06ExchangeZoneDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc06QAsync()
    {
        Ec06QStatusText.Text = "查詢中...";
        Ec06QResultsGrid.ItemsSource = null;

        var request = new Ec06QueryFilter
        {
            // CHANGE (2026-10-29): ExchangeZoneCode is now string (see Ec06QueryFilter in
            // EcCommonDataQueryModels.cs) - swapped the long.TryParse for the same
            // trim-or-null-if-blank pattern already used for ExchangeZoneName just below.
            ExchangeZoneCode = string.IsNullOrWhiteSpace(Ec06QExchangeZoneCodeFilterBox.Text) ? null : Ec06QExchangeZoneCodeFilterBox.Text.Trim(),
            ExchangeZoneName = string.IsNullOrWhiteSpace(Ec06QExchangeZoneNameFilterBox.Text) ? null : Ec06QExchangeZoneNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec06ExchangeZoneDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec06QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec06ExchangeZoneDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec06QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec06QResultsGrid.ItemsSource = result;
            Ec06QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec06QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec06QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec06QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC07 縣市代碼 查詢 (api/Ec07CityCodeDetails/Query) - see Ec07CityCodeDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec07 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec07QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec07CityCodeDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec07QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc07QAsync();
    }

    private async void Ec07QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc07QAsync();

    private void Ec07QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec07QCityCodeFilterBox.Text = "";
        Ec07QCityNameFilterBox.Text = "";
        Ec07QResultsGrid.ItemsSource = null;
        Ec07QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec07CityCodeDetails/Query (Ec07CityCodeDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc07QAsync()
    {
        Ec07QStatusText.Text = "查詢中...";
        Ec07QResultsGrid.ItemsSource = null;

        var request = new Ec07QueryFilter
        {
            CityCode = long.TryParse(Ec07QCityCodeFilterBox.Text.Trim(), out var filterCityCode) ? filterCityCode : (long?)null,
            CityName = string.IsNullOrWhiteSpace(Ec07QCityNameFilterBox.Text) ? null : Ec07QCityNameFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec07CityCodeDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec07QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec07CityCodeDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec07QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec07QResultsGrid.ItemsSource = result;
            Ec07QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec07QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec07QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec07QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }


    // ----------------------------------------------------------------------------------------------
    // EC08 次平台業者代碼 查詢 (api/Ec08MemberDetails/Query) - see Ec08MemberDetailsController.cs. Read-only mirror of NIECheckPane's own
    // full Ec08 CRUD panel - this pane only needed query, so there's no add/edit/delete form, selected-
    // row tracking, or Id field here at all.
    // ----------------------------------------------------------------------------------------------

    private void Ec08QResultsGrid_AutoGeneratingColumn(object sender, Telerik.Windows.Controls.GridViewAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is Telerik.Windows.Controls.GridViewDataColumn dataColumn
            && typeof(NIECheckCommon.Models.Ec08MemberDetailDB).GetProperty(dataColumn.UniqueName)?.PropertyType == typeof(string))
        {
            ApiTestClient.Helpers.GridColumnHelpers.ApplyTruncatedValueTemplate(dataColumn);
        }
    }

    private void Ec08QFilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchEc08QAsync();
    }

    private async void Ec08QSearchButton_Click(object sender, RoutedEventArgs e) => await SearchEc08QAsync();

    private void Ec08QClearButton_Click(object sender, RoutedEventArgs e)
    {
        Ec08QMemberCodeFilterBox.Text = "";
        Ec08QMemberNameFilterBox.Text = "";
        Ec08QMemberTaxIdFilterBox.Text = "";
        Ec08QActivateDateFilterBox.Text = "";
        Ec08QDeactivateDateFilterBox.Text = "";
        Ec08QResultsGrid.ItemsSource = null;
        Ec08QStatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/Ec08MemberDetails/Query (Ec08MemberDetailsController.cs). Success body is a bare JSON array
    /// (Ok(result)) - no errorCode/message envelope, same convention as BankInfoDB's QueryBankInfo.</summary>
    private async Task SearchEc08QAsync()
    {
        Ec08QStatusText.Text = "查詢中...";
        Ec08QResultsGrid.ItemsSource = null;

        var request = new Ec08QueryFilter
        {
            MemberCode = long.TryParse(Ec08QMemberCodeFilterBox.Text.Trim(), out var filterMemberCode) ? filterMemberCode : (long?)null,
            MemberName = string.IsNullOrWhiteSpace(Ec08QMemberNameFilterBox.Text) ? null : Ec08QMemberNameFilterBox.Text.Trim(),
            MemberTaxId = string.IsNullOrWhiteSpace(Ec08QMemberTaxIdFilterBox.Text) ? null : Ec08QMemberTaxIdFilterBox.Text.Trim(),
            ActivateDate = long.TryParse(Ec08QActivateDateFilterBox.Text.Trim(), out var filterActivateDate) ? filterActivateDate : (long?)null,
            DeactivateDate = long.TryParse(Ec08QDeactivateDateFilterBox.Text.Trim(), out var filterDeactivateDate) ? filterDeactivateDate : (long?)null,
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/Ec08MemberDetails/Query", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Ec08QStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<NIECheckCommon.Models.Ec08MemberDetailDB>>(rawBody, JsonOptions);
            if (result is null)
            {
                Ec08QStatusText.Text = "回應內容為空。";
                return;
            }

            Ec08QResultsGrid.ItemsSource = result;
            Ec08QStatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            Ec08QStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            Ec08QStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            Ec08QStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    // ----------------------------------------------------------------------------------------------
    // UnsignedData8DB CRUD/查詢 (api/UnsignedData8DBs/*) - see UnsignedData8DBsController.cs. The only
    // full CRUD surface for UnsignedData8DB in this pane (unlike the EC01-EC08 "...Q" sections above,
    // which only mirror NIECheckPane's read side) - modeled on NIECheckPane's EC02 CRUD panel pattern
    // (query form + grid + add/edit form). Id is the lookup key for Put/Delete, same reasoning as
    // BankInfoDB's _editingBankId. UD8ResultsGrid's ItemsSource is List<UnsignedData8DBRow>
    // (Models/UnsignedData8DBRow.cs) rather than the raw NIECheckCommon.Models.UnsignedData8DB the API
    // returns, so the detail template (RowDetailsTemplate in NIBankECheckPane.xaml) can bind to its
    // lazily-parsed PresentRecords/LastRecord - the row's own content field, i.e. the 提出交換票據
    // 資料檔 named in the feature request - without a separate per-row parse step here. NIECheckCommon's
    // own UnsignedData8DB/UnsignedData8DBQuery types are used directly (fully qualified, not "using"'d,
    // to avoid colliding with ApiTestClient.Models.BankInfoDB the way EcCommonDataQueryModels.cs's own
    // header comment explains) since ApiTestClient already project-references NIECheckCommon.
    // ----------------------------------------------------------------------------------------------

    private long? _editingUD8Id;
    private bool _suppressUD8SelectionHandling;

    private void UD8FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchUD8Async();
    }

    private async void UD8SearchButton_Click(object sender, RoutedEventArgs e) => await SearchUD8Async();

    private void UD8ClearButton_Click(object sender, RoutedEventArgs e)
    {
        UD8ProcessDateBeginPicker.SelectedDate = null;
        UD8ProcessDateEndPicker.SelectedDate = null;
        UD8ReceiveDateBeginPicker.SelectedDate = null;
        UD8ReceiveDateEndPicker.SelectedDate = null;
        UD8PayeeBkCodFilterBox.Text = "";
        UD8PrsnClrgDFilterBox.Text = "";
        UD8PrsnClrgNFilterBox.Text = "";
        UD8PrsnClrgTotalFilterBox.Text = "";
        UD8PrsnClrgFileFilterBox.Text = "";
        UD8PrsnClrgFTPFilterBox.Text = "";
        UD8CommentFilterBox.Text = "";
        UD8ResultsGrid.ItemsSource = null;
        UD8StatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/UnsignedData8DBs/QueryUnsignedData8DB (UnsignedData8DBsController.cs)
    /// with NIECheckCommon.Models.UnsignedData8DBQuery. Success body is a bare JSON array - same
    /// convention as the EC0x panels' own Query calls - deserialized directly into
    /// List&lt;UnsignedData8DBRow&gt; so the grid's detail template has its parsed-content view ready
    /// without an extra pass over the results here.</summary>
    private async Task SearchUD8Async()
    {
        UD8StatusText.Text = "查詢中...";
        UD8ResultsGrid.ItemsSource = null;

        var request = new NIECheckCommon.Models.UnsignedData8DBQuery
        {
            ProcessDateBegin = UD8ProcessDateBeginPicker.SelectedDate.HasValue ? new DateTimeOffset(UD8ProcessDateBeginPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ProcessDateEnd = UD8ProcessDateEndPicker.SelectedDate.HasValue ? new DateTimeOffset(UD8ProcessDateEndPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDateBegin = UD8ReceiveDateBeginPicker.SelectedDate.HasValue ? new DateTimeOffset(UD8ReceiveDateBeginPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDateEnd = UD8ReceiveDateEndPicker.SelectedDate.HasValue ? new DateTimeOffset(UD8ReceiveDateEndPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            payeeBkCod = string.IsNullOrWhiteSpace(UD8PayeeBkCodFilterBox.Text) ? null : UD8PayeeBkCodFilterBox.Text.Trim(),
            prsnClrgD = string.IsNullOrWhiteSpace(UD8PrsnClrgDFilterBox.Text) ? null : UD8PrsnClrgDFilterBox.Text.Trim(),
            prsnClrgN = string.IsNullOrWhiteSpace(UD8PrsnClrgNFilterBox.Text) ? null : UD8PrsnClrgNFilterBox.Text.Trim(),
            prsnClrgTotal = string.IsNullOrWhiteSpace(UD8PrsnClrgTotalFilterBox.Text) ? null : UD8PrsnClrgTotalFilterBox.Text.Trim(),
            prsnClrgFile = string.IsNullOrWhiteSpace(UD8PrsnClrgFileFilterBox.Text) ? null : UD8PrsnClrgFileFilterBox.Text.Trim(),
            prsnClrgFTP = string.IsNullOrWhiteSpace(UD8PrsnClrgFTPFilterBox.Text) ? null : UD8PrsnClrgFTPFilterBox.Text.Trim(),
            comment = string.IsNullOrWhiteSpace(UD8CommentFilterBox.Text) ? null : UD8CommentFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/UnsignedData8DBs/QueryUnsignedData8DB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD8StatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}：{rawBody}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<UnsignedData8DBRow>>(rawBody, JsonOptions);
            if (result == null)
            {
                UD8StatusText.Text = "回應內容為空。";
                return;
            }

            UD8ResultsGrid.ItemsSource = result;
            UD8StatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            UD8StatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD8StatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            UD8StatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void CopyUD8StatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(UD8StatusText.Text)) Clipboard.SetText(UD8StatusText.Text);
    }

    private void UD8ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressUD8SelectionHandling) return;

        if (UD8ResultsGrid.SelectedItem is not UnsignedData8DBRow row)
        {
            return;
        }

        _editingUD8Id = row.Id;
        UD8EditModeText.Text = $"編輯中：Id={row.Id}";
        UD8ProcessDateBox.SelectedDate = row.ProcessDate?.DateTime;
        UD8ReceiveDateBox.SelectedDate = row.ReceiveDate?.DateTime;
        UD8ProcessStatusBox.Text = row.ProcessStatus ?? "";
        UD8PayeeBkCodBox.Text = row.payeeBkCod ?? "";
        UD8PrsnClrgDBox.Text = row.prsnClrgD ?? "";
        UD8PrsnClrgNBox.Text = row.prsnClrgN ?? "";
        UD8PrsnClrgTotalBox.Text = row.prsnClrgTotal ?? "";
        UD8PrsnClrgFTPBox.Text = row.prsnClrgFTP ?? "";
        UD8PrsnClrgFileBox.Text = row.prsnClrgFile ?? "";
        UD8PrsnClrgFileTimeBox.Text = row.prsnClrgFileTime ?? "";
        UD8CommentBox.Text = row.comment ?? "";
        UD8ContentBox.Text = row.content ?? "";

        UD8FormStatusText.Text = "";
        UD8SaveButton.Content = "儲存";
        UD8DeleteButton.IsEnabled = true;
    }

    private void UD8NewButton_Click(object sender, RoutedEventArgs e) => ResetUD8Form();

    private void ResetUD8Form()
    {
        _editingUD8Id = null;
        UD8EditModeText.Text = "新增記錄";
        UD8ProcessDateBox.SelectedDate = null;
        UD8ReceiveDateBox.SelectedDate = null;
        UD8ProcessStatusBox.Text = "00";
        UD8PayeeBkCodBox.Text = "";
        UD8PrsnClrgDBox.Text = "";
        UD8PrsnClrgNBox.Text = "";
        UD8PrsnClrgTotalBox.Text = "";
        UD8PrsnClrgFTPBox.Text = "";
        UD8PrsnClrgFileBox.Text = "";
        // 2026-10-23 更新（第二次）：ECheck.Models.API09.UserUnsignedData.prsnClrgFileTime
        // 的 StringLength(14,14) 本來就是對的、使用者已確認必須保持，打錯的其實是原本的
        // RegularExpression（已改成跟 StringLength(14,14) 一致的 14 碼純數字格式
        // yyyyMMddHHmmss，詳見 API9.cs 同步的修正說明）。這裡的預設值同步改回同一個格式，
        // 方便測試，欄位本身仍是自由文字框、可手動改。
        UD8PrsnClrgFileTimeBox.Text = DateTime.Now.ToString("yyyyMMddHHmmss");
        UD8CommentBox.Text = "";
        UD8ContentBox.Text = "";
        UD8FormStatusText.Text = "";
        UD8SaveButton.Content = "新增";
        UD8DeleteButton.IsEnabled = false;

        _suppressUD8SelectionHandling = true;
        UD8ResultsGrid.SelectedItem = null;
        _suppressUD8SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.UnsignedData8DB to
    /// send. Returns false (with an error message) if validation fails. prsnClrgN/prsnClrgTotal/
    /// prsnClrgD/prsnClrgFTP/prsnClrgFile/prsnClrgFileTime are CheckInfo8_1's own [Required] string
    /// fields - kept as free text here rather than re-validated client-side beyond "not empty", since
    /// the server already runs ValidationHelper.ValidateModelRecursive on Post/Put and reports the real
    /// error back into UD8FormStatusText on failure.</summary>
    private bool TryBuildUD8FromForm(long id, out NIECheckCommon.Models.UnsignedData8DB? result, out string error)
    {
        result = null;
        error = "";

        var payeeBkCod = UD8PayeeBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(payeeBkCod))
        {
            error = "提示行代號為必填。";
            return false;
        }

        var prsnClrgN = UD8PrsnClrgNBox.Text.Trim();
        var prsnClrgTotal = UD8PrsnClrgTotalBox.Text.Trim();
        var prsnClrgD = UD8PrsnClrgDBox.Text.Trim();
        var prsnClrgFTP = UD8PrsnClrgFTPBox.Text.Trim();
        var prsnClrgFile = UD8PrsnClrgFileBox.Text.Trim();
        var prsnClrgFileTime = UD8PrsnClrgFileTimeBox.Text.Trim();

        if (string.IsNullOrEmpty(prsnClrgN) || string.IsNullOrEmpty(prsnClrgTotal) || string.IsNullOrEmpty(prsnClrgD)
            || string.IsNullOrEmpty(prsnClrgFTP) || string.IsNullOrEmpty(prsnClrgFile) || string.IsNullOrEmpty(prsnClrgFileTime))
        {
            error = "提示交換筆數、提示交換總金額、提示交換日、FTP連結IP、交換明細檔、明細檔時間戳記皆為必填（CheckInfo8_1 的 [Required] 欄位）。";
            return false;
        }

        result = new NIECheckCommon.Models.UnsignedData8DB
        {
            Id = id,
            prsnClrgN = prsnClrgN,
            prsnClrgTotal = prsnClrgTotal,
            prsnClrgD = prsnClrgD,
            payeeBkCod = payeeBkCod,
            prsnClrgFTP = prsnClrgFTP,
            prsnClrgFile = prsnClrgFile,
            prsnClrgFileTime = prsnClrgFileTime,
            comment = string.IsNullOrWhiteSpace(UD8CommentBox.Text) ? null : UD8CommentBox.Text.Trim(),
            ProcessDate = UD8ProcessDateBox.SelectedDate.HasValue ? new DateTimeOffset(UD8ProcessDateBox.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDate = UD8ReceiveDateBox.SelectedDate.HasValue ? new DateTimeOffset(UD8ReceiveDateBox.SelectedDate.Value) : (DateTimeOffset?)null,
            content = string.IsNullOrEmpty(UD8ContentBox.Text) ? null : UD8ContentBox.Text,
            ProcessStatus = string.IsNullOrWhiteSpace(UD8ProcessStatusBox.Text) ? null : UD8ProcessStatusBox.Text.Trim(),
        };
        return true;
    }

    private async void UD8SaveButton_Click(object sender, RoutedEventArgs e)
    {
        UD8FormStatusText.Text = "";

        if (!TryBuildUD8FromForm(_editingUD8Id ?? 0, out var request, out var error) || request is null)
        {
            UD8FormStatusText.Text = error;
            return;
        }

        if (_editingUD8Id is null)
        {
            await AddUD8Async(request);
        }
        else
        {
            await UpdateUD8Async(_editingUD8Id.Value, request);
        }
    }

    private void UD8CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(UD8FormStatusText.Text)) Clipboard.SetText(UD8FormStatusText.Text);
    }

    /// <summary>
    /// "SendAPI10" (2026-10-22 新增, NIBankECheckPane.xaml's RowDetailsTemplate). Sends back a reply to
    /// this row's originally-presented batch (PresentRecords, each already decoded by
    /// UnsignedData8DBRow.EnsureParsed and possibly just re-marked ok/reject via the ComboBox added in
    /// the same change): builds a「提出交換票據資料結果檔」(V4 規格書 P.204「六、提出交換票據資料結果
    /// 檔」, FILE002 - see UnsignedData8DBRow.BuildPrsnClrgConfFileContent for the full field-width/trailer
    /// rationale), uploads it to CenterSFTP via the new InGoingController.UploadPrsnClrgConfFile helper
    /// endpoint (ApiTestClient itself has no SFTP capability of its own - every other screen in this app
    /// only ever calls HTTP APIs), then calls InGoingController.SendPrsnClrgConf - the existing,
    /// already-production production endpoint that signs and sends the real 10.0 API (prsnClrgConf) to
    /// NIECheck's ConfirmPresent (/ECHECK_API/V1/msg/prsnClrgConf) - with the matching
    /// ECheck.Models.API10.UserUnsignedData. The two HTTP calls happen in sequence (upload must land on
    /// the SFTP server before NIECheck's ConfirmPresent01 tries to download it back by the same filename).
    /// </summary>
    private async void UD8SendAPI10Button_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not UnsignedData8DBRow row)
        {
            return;
        }

        var records = row.PresentRecords;
        if (records.Count == 0)
        {
            MessageBox.Show("這一列沒有任何已解析的提示交換紀錄（PresentRecords 為空），無法組出回覆檔。",
                "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            // prsnClrgConfR（FTP 提示確認回覆檔名，14 碼）跟 prsnClrgConfTime（確認回覆檔時間戳記，
            // yyyyMMddHHmmss，14 碼）用同一個時間戳：ConfirmPresent01 把 prsnClrgConfR 原樣當 SFTP
            // remotePath 使用（沒有另外的檔名規則可循，見 BuildPrsnClrgConfFileContent 的文件註解），
            // 用目前時間產生的 14 碼字串剛好同時滿足兩個欄位各自的長度限制與用途。
            var ts = DateTime.Now.ToString("yyyyMMddHHmmss");
            var content = UnsignedData8DBRow.BuildPrsnClrgConfFileContent(records);

            using var uploadResponse = await Client.PostAsJsonAsync("api/InGoing/UploadPrsnClrgConfFile",
                new { RemoteFileName = ts, Content = content });
            var uploadBody = await uploadResponse.Content.ReadAsStringAsync();
            if (!uploadResponse.IsSuccessStatusCode)
            {
                MessageBox.Show($"上傳提出交換票據資料結果檔失敗（HTTP {(int)uploadResponse.StatusCode}）：{uploadBody}",
                    "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var totalAmt = records.Sum(r => (long)r.amt);
            var userUnsignedData = new ECheck.Models.API10.UserUnsignedData
            {
                prsnClrgConfN = records.Count.ToString(),
                prsnClrgConfTotal = totalAmt.ToString(),
                prsnClrgD = row.prsnClrgD,
                prsnClrgBkCod = row.payeeBkCod,
                prsnClrgConfR = ts,
                prsnClrgConfTime = ts,
                comment = "ApiTestClient SendAPI10",
            };

            using var confirmResponse = await Client.PostAsJsonAsync("api/InGoing/SendPrsnClrgConf", userUnsignedData);
            var confirmBody = await confirmResponse.Content.ReadAsStringAsync();
            if (!confirmResponse.IsSuccessStatusCode)
            {
                MessageBox.Show($"呼叫 prsnClrgConf（10.0 API）失敗（HTTP {(int)confirmResponse.StatusCode}）：{confirmBody}",
                    "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var confirmResult = JsonSerializer.Deserialize<ECheck.Models.API10.PrsnClrgConfResponse>(confirmBody, JsonOptions);
            if (confirmResult is null)
            {
                MessageBox.Show("prsnClrgConf 回應內容為空。", "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (confirmResult.rCode != "0000")
            {
                MessageBox.Show($"prsnClrgConf 回覆失敗：rCode={confirmResult.rCode}，{confirmResult.rCodeDesc}",
                    "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                MessageBox.Show($"已送出 {records.Count} 筆交換結果回覆，prsnClrgConf 回應成功（rCode=0000）。",
                    "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (HttpRequestException ex)
        {
            MessageBox.Show($"連線失敗：{ex.Message}", "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (TaskCanceledException)
        {
            MessageBox.Show("要求逾時。", "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (JsonException)
        {
            MessageBox.Show("回應內容並非預期的 JSON 格式。", "SendAPI10", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }


    /// <summary>
    /// "新增處理記錄" (2026-10-23 新增, 同一個 RowDetailsTemplate，緊接在 "SendAPI10" 按鈕之後)。跟
    /// UD8SendAPI10Button_Click 一樣讀目前這一列的 PresentRecords（含每筆剛剛透過 ComboBox 選的
    /// ok/reject），用同一個 UnsignedData8DBRow.BuildPrsnClrgConfFileContent 組出「提出交換票據資料結果檔」
    /// 內容，但這裡**不**呼叫 SFTP 上傳、**不**呼叫真正的 10.0 API（prsnClrgConf）——純粹把這份內容包成一筆
    /// 新的 NIECheckCommon.Models.UnsignedData8DBProcessed，加進這一列的 ListUnsignedData8DBProcesseds，
    /// 再呼叫既有的 PUT /api/UnsignedData8DBs/PutUnsignedData8DB/{id} 把整列（含這筆新的子項目）存回資料庫，
    /// 等於是「只記一筆本地快照、不對外送出」的版本。prsnClrgConfN/prsnClrgConfTotal/prsnClrgD/
    /// prsnClrgBkCod/prsnClrgConfR/prsnClrgConfTime 這幾個 API10.UserUnsignedData 繼承來的 [Required] 欄位
    /// 一樣要填（PutUnsignedData8DB 會對整個物件圖做 ValidationHelper.ValidateModelRecursive，子集合裡的
    /// 必填欄位空白會讓整個 PUT 回 400），填法照抄 UD8SendAPI10Button_Click 送真正 10.0 API 時組
    /// ECheck.Models.API10.UserUnsignedData 用的同一套邏輯（筆數/總金額加總、prsnClrgD/prsnClrgBkCod 取自
    /// row 自己的欄位、prsnClrgConfR/prsnClrgConfTime 共用同一個時間戳）——這裡沒有抽成共用方法，因為兩邊
    /// 建的是不同型別（ECheck.Models.API10.UserUnsignedData vs NIECheckCommon.Models.UnsignedData8DBProcessed），
    /// 共用程度不足以值得為此耦合兩個原本獨立的方法。
    ///
    /// PutAsJsonAsync 的參數刻意宣告成 NIECheckCommon.Models.UnsignedData8DB（不是 UnsignedData8DBRow）——
    /// 跟 UpdateUD8Async 的 request 參數同一個理由：System.Text.Json 依編譯期的宣告型別決定序列化哪些屬性，
    /// 宣告成基底型別才不會把 PresentRecords/HasContent 等這個畫面自己加的衍生屬性也送進 PUT 的請求本文。
    /// </summary>
    private async void UD8AddProcessedButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not UnsignedData8DBRow row)
        {
            return;
        }

        var records = row.PresentRecords;
        if (records.Count == 0)
        {
            MessageBox.Show("這一列沒有任何已解析的提示交換紀錄（PresentRecords 為空），無法組出內容。",
                "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            var ts = DateTime.Now.ToString("yyyyMMddHHmmss");
            var content = UnsignedData8DBRow.BuildPrsnClrgConfFileContent(records);
            var totalAmt = records.Sum(r => (long)r.amt);

            var processed = new NIECheckCommon.Models.UnsignedData8DBProcessed
            {
                ProcessDate = DateTimeOffset.Now,
                content = content,
                ProcessStatus = "00",
                prsnClrgConfN = records.Count.ToString(),
                prsnClrgConfTotal = totalAmt.ToString(),
                prsnClrgD = row.prsnClrgD,
                prsnClrgBkCod = row.payeeBkCod,
                prsnClrgConfR = ts,
                prsnClrgConfTime = ts,
                comment = "ApiTestClient 新增處理記錄（本地快照，未送出 SFTP/10.0 API）",
            };

            row.ListUnsignedData8DBProcesseds ??= new List<NIECheckCommon.Models.UnsignedData8DBProcessed>();
            row.ListUnsignedData8DBProcesseds.Add(processed);

            NIECheckCommon.Models.UnsignedData8DB updateRequest = row;
            using var response = await Client.PutAsJsonAsync($"api/UnsignedData8DBs/PutUnsignedData8DB/{row.Id}", updateRequest);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // 更新失敗就把剛剛本地加的這筆拿掉，避免畫面上出現一筆其實沒存進資料庫的「幻影」記錄。
                row.ListUnsignedData8DBProcesseds.Remove(processed);

                // 2026-10-23 新增: WPF 的 MessageBox 文字沒辦法用滑鼠選取/複製（使用者回報過這個問題），
                // 錯誤內容（含剛剛伺服器端新增的 innerException 診斷欄位）先整段複製到剪貼簿，再彈出
                // MessageBox 提示已經複製——這樣使用者至少可以直接貼上完整錯誤內容，不用手動抄。
                try { Clipboard.SetText(rawBody); } catch { /* 剪貼簿偶爾會被其他程式鎖住，複製失敗不影響主流程 */ }
                MessageBox.Show($"新增處理記錄失敗（HTTP {(int)response.StatusCode}），完整錯誤內容已複製到剪貼簿：\n\n{rawBody}",
                    "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show($"已依目前 {records.Count} 筆提示交換紀錄新增一筆處理記錄，並更新資料庫。",
                "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Information);

            // 重新查詢一次，讓這一列的 ListUnsignedData8DBProcesseds 換成資料庫實際存的內容（含剛剛那筆
            // 新記錄真正的 Id）——跟 AddUD8Async/UpdateUD8Async 成功後都呼叫 SearchUD8Async() 是同一個慣例。
            await SearchUD8Async();
        }
        catch (HttpRequestException ex)
        {
            MessageBox.Show($"連線失敗：{ex.Message}", "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (TaskCanceledException)
        {
            MessageBox.Show("要求逾時。", "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    /// <summary>2026-10-23 新增: "SendAPI10 歷史記錄（ListUnsignedData8DBProcesseds）" 選擇器
    /// (NIBankECheckPane.xaml 裡的 UD8ProcessedHistorySelector ComboBox) 的 Loaded 事件。
    /// ComboBox 本身在 XAML 已經用 ItemsSource="{Binding ListUnsignedData8DBProcesseds}" 綁好
    /// 全部歷史記錄，這裡只負責預設選中「最後一筆」（最新加入的那筆），而不是 WPF 預設的
    /// 第一筆——每次 RowDetailsTemplate 重新產生視覺元素（第一次展開某一列，或是
    /// SearchUD8Async() 重新查詢後整列被換成新的物件）都會重新觸發一次 Loaded，所以新增完
    /// 一筆記錄、畫面刷新後，選擇器一樣會自動跳到新加入的那一筆，不需要使用者自己手動選。</summary>
    private void UD8ProcessedHistorySelector_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Items.Count > 0)
        {
            comboBox.SelectedIndex = comboBox.Items.Count - 1;
        }
    }

    /// <summary>Calls POST /api/UnsignedData8DBs/PostUnsignedData8DB (UnsignedData8DBsController.cs).
    /// On success the body is the created record wrapped in CreatedAtAction - not deserialized here,
    /// only IsSuccessStatusCode is checked before refreshing the grid (same convention as Ec02's own
    /// AddEc02Async in NIECheckPane.xaml.cs).</summary>
    private async Task AddUD8Async(NIECheckCommon.Models.UnsignedData8DB request)
    {
        UD8SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/UnsignedData8DBs/PostUnsignedData8DB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD8FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD8Form();
            await SearchUD8Async();
        }
        catch (HttpRequestException ex)
        {
            UD8FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD8FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD8SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/UnsignedData8DBs/PutUnsignedData8DB/{id} (UnsignedData8DBsController.cs).
    /// The controller wraps a success response as {message, data}; failure bodies (400/404/409/500) are
    /// shown as raw text, same convention as every other Update handler in this file.</summary>
    private async Task UpdateUD8Async(long id, NIECheckCommon.Models.UnsignedData8DB request)
    {
        UD8SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/UnsignedData8DBs/PutUnsignedData8DB/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD8FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD8Form();
            await SearchUD8Async();
        }
        catch (HttpRequestException ex)
        {
            UD8FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD8FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD8SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/UnsignedData8DBs/DeleteUnsignedData8DB/{id} for the row loaded in the
    /// form.</summary>
    private async void UD8DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingUD8Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        UD8DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/UnsignedData8DBs/DeleteUnsignedData8DB/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD8FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD8Form();
            await SearchUD8Async();
        }
        catch (HttpRequestException ex)
        {
            UD8FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD8FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD8DeleteButton.IsEnabled = true;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // UnsignedData10DB CRUD/查詢 (api/UnsignedData10DBs/*) - see UnsignedData10DBsController.cs. 跟上面
    // UnsignedData8DB CRUD 的「提示」方向對應的「提回」方向面板，欄位對應（已逐一核對
    // ECheck.Models.API09/API11.UserUnsignedData 兩邊的欄位定義）：prsnClrgN→paidInfoN、
    // prsnClrgTotal→paidInfoTotal、prsnClrgD→paidInfoD、payeeBkCod→paidBkCod、
    // prsnClrgFTP→paidInfoFTP、prsnClrgFile→paidInfoFile、prsnClrgFileTime→paidInfoFileTime，
    // comment 不變。UnsignedData10DBsController.QueryUnsignedData10DB 的篩選邏輯跟 UD8 的
    // QueryUnsignedData8DB 不是逐欄位機械對應 - UD8 的 prsnClrgD/prsnClrgN/prsnClrgTotal 三個用
    // == 完全比對，UD10 對應的 paidInfoD/paidInfoN/paidInfoTotal 三個全部改成 StartsWith（跟其餘
    // paidBkCod/paidInfoFile/paidInfoFileTime/paidInfoFTP 一樣），只有 comment 仍是 Contains - 下面
    // SearchUD10Async 送出的篩選條件、以及 NIBankECheckPane.xaml 裡 UD10Panel 的篩選徽章，都是照
    // controller 實際的 Where() 邏輯寫的，不是沿用 UD8Panel 的徽章。UD10ResultsGrid 的 ItemsSource 是
    // List&lt;UnsignedData10DBRow&gt;（Models/UnsignedData10DBRow.cs），原因跟 UnsignedData8DBRow 一樣 -
    // 讓 RowDetailsTemplate 可以直接綁它的 PaidRecords/LastRecord（本列 content 的延遲解析結果）。
    //
    // 這個方向沒有「UD8SendAPI10Button_Click」的對應按鈕 - 那個按鈕組「提出交換票據資料結果檔」
    // 並呼叫 InGoingController 的 SendPrsnClrgConf（送出真正的 10.0 API prsnClrgConf）,
    // 但後端目前沒有對應的「送出提回確認」API（已搜尋 InGoingController.cs / NIECheck 的 controllers,
    // 只找到 SendPrsnClrgConf，沒有提回方向的對應項），也沒有像 PresentFTPRecordToPay 那樣帶
    // 「交換結果」欄位的 PaidFTPRecord 子類別可以組出對應的回覆檔，所以這裡不勉強做一個假的
    // "SendAPI10"-equivalent 按鈕。「新增處理記錄」(UD10AddProcessedButton_Click) 還是保留，但改成
    // 寫入 UnsignedData10DBProcessed 真正的基底欄位（RetrieveReturnedCheckControlHeaderRecord 的
    // rhBof/rhCdata/rhTdate/rhTtime/rhSorg/rhRorg/rhFiller，V4 規格書 P.206「提回退票電子資料檔
    // 控制首錄」），而不是硬套用 UD8 對應的 prsnClrgConfN/prsnClrgConfTotal/prsnClrgConfTime - 這是
    // 2026-10-24 跟使用者確認過的作法（保留歷史記錄區，改用 rh* 欄位，而不是整個拿掉這個子功能）。
    // ----------------------------------------------------------------------------------------------

    private long? _editingUD10Id;
    private bool _suppressUD10SelectionHandling;

    private void UD10FilterBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) _ = SearchUD10Async();
    }

    private async void UD10SearchButton_Click(object sender, RoutedEventArgs e) => await SearchUD10Async();

    private void UD10ClearButton_Click(object sender, RoutedEventArgs e)
    {
        UD10ProcessDateBeginPicker.SelectedDate = null;
        UD10ProcessDateEndPicker.SelectedDate = null;
        UD10ReceiveDateBeginPicker.SelectedDate = null;
        UD10ReceiveDateEndPicker.SelectedDate = null;
        UD10PaidBkCodFilterBox.Text = "";
        UD10PaidInfoDFilterBox.Text = "";
        UD10PaidInfoNFilterBox.Text = "";
        UD10PaidInfoTotalFilterBox.Text = "";
        UD10PaidInfoFileFilterBox.Text = "";
        UD10PaidInfoFTPFilterBox.Text = "";
        UD10CommentFilterBox.Text = "";
        UD10ResultsGrid.ItemsSource = null;
        UD10StatusText.Text = "請輸入查詢條件並點選查詢（留空以查詢所有記錄）。";
    }

    /// <summary>Calls POST /api/UnsignedData10DBs/QueryUnsignedData10DB (UnsignedData10DBsController.cs)
    /// with NIECheckCommon.Models.UnsignedData10DBQuery. Success body is a bare JSON array, deserialized
    /// directly into List&lt;UnsignedData10DBRow&gt; - same convention as SearchUD8Async.</summary>
    private async Task SearchUD10Async()
    {
        UD10StatusText.Text = "查詢中...";
        UD10ResultsGrid.ItemsSource = null;

        var request = new NIECheckCommon.Models.UnsignedData10DBQuery
        {
            ProcessDateBegin = UD10ProcessDateBeginPicker.SelectedDate.HasValue ? new DateTimeOffset(UD10ProcessDateBeginPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ProcessDateEnd = UD10ProcessDateEndPicker.SelectedDate.HasValue ? new DateTimeOffset(UD10ProcessDateEndPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDateBegin = UD10ReceiveDateBeginPicker.SelectedDate.HasValue ? new DateTimeOffset(UD10ReceiveDateBeginPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDateEnd = UD10ReceiveDateEndPicker.SelectedDate.HasValue ? new DateTimeOffset(UD10ReceiveDateEndPicker.SelectedDate.Value) : (DateTimeOffset?)null,
            paidBkCod = string.IsNullOrWhiteSpace(UD10PaidBkCodFilterBox.Text) ? null : UD10PaidBkCodFilterBox.Text.Trim(),
            paidInfoD = string.IsNullOrWhiteSpace(UD10PaidInfoDFilterBox.Text) ? null : UD10PaidInfoDFilterBox.Text.Trim(),
            paidInfoN = string.IsNullOrWhiteSpace(UD10PaidInfoNFilterBox.Text) ? null : UD10PaidInfoNFilterBox.Text.Trim(),
            paidInfoTotal = string.IsNullOrWhiteSpace(UD10PaidInfoTotalFilterBox.Text) ? null : UD10PaidInfoTotalFilterBox.Text.Trim(),
            paidInfoFile = string.IsNullOrWhiteSpace(UD10PaidInfoFileFilterBox.Text) ? null : UD10PaidInfoFileFilterBox.Text.Trim(),
            paidInfoFTP = string.IsNullOrWhiteSpace(UD10PaidInfoFTPFilterBox.Text) ? null : UD10PaidInfoFTPFilterBox.Text.Trim(),
            comment = string.IsNullOrWhiteSpace(UD10CommentFilterBox.Text) ? "" : UD10CommentFilterBox.Text.Trim(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/UnsignedData10DBs/QueryUnsignedData10DB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD10StatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}：{rawBody}";
                return;
            }

            var result = JsonSerializer.Deserialize<List<UnsignedData10DBRow>>(rawBody, JsonOptions);
            if (result == null)
            {
                UD10StatusText.Text = "回應內容為空。";
                return;
            }

            UD10ResultsGrid.ItemsSource = result;
            UD10StatusText.Text = $"共 {result.Count} 筆記錄。";
        }
        catch (HttpRequestException ex)
        {
            UD10StatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD10StatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            UD10StatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
    }

    private void CopyUD10StatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(UD10StatusText.Text)) Clipboard.SetText(UD10StatusText.Text);
    }

    private void UD10ResultsGrid_SelectionChanged(object sender, Telerik.Windows.Controls.SelectionChangeEventArgs e)
    {
        if (_suppressUD10SelectionHandling) return;

        if (UD10ResultsGrid.SelectedItem is not UnsignedData10DBRow row)
        {
            return;
        }

        _editingUD10Id = row.Id;
        UD10EditModeText.Text = $"編輯中：Id={row.Id}";
        UD10ProcessDateBox.SelectedDate = row.ProcessDate?.DateTime;
        UD10ReceiveDateBox.SelectedDate = row.ReceiveDate?.DateTime;
        UD10ProcessStatusBox.Text = row.ProcessStatus ?? "";
        UD10PaidBkCodBox.Text = row.paidBkCod ?? "";
        UD10PaidInfoDBox.Text = row.paidInfoD ?? "";
        UD10PaidInfoNBox.Text = row.paidInfoN ?? "";
        UD10PaidInfoTotalBox.Text = row.paidInfoTotal ?? "";
        UD10PaidInfoFTPBox.Text = row.paidInfoFTP ?? "";
        UD10PaidInfoFileBox.Text = row.paidInfoFile ?? "";
        UD10PaidInfoFileTimeBox.Text = row.paidInfoFileTime ?? "";
        UD10CommentBox.Text = row.comment ?? "";
        UD10ContentBox.Text = row.content ?? "";

        UD10FormStatusText.Text = "";
        UD10SaveButton.Content = "儲存";
        UD10DeleteButton.IsEnabled = true;
    }

    private void UD10NewButton_Click(object sender, RoutedEventArgs e) => ResetUD10Form();

    private void ResetUD10Form()
    {
        _editingUD10Id = null;
        UD10EditModeText.Text = "新增記錄";
        UD10ProcessDateBox.SelectedDate = null;
        UD10ReceiveDateBox.SelectedDate = null;
        UD10ProcessStatusBox.Text = "00";
        UD10PaidBkCodBox.Text = "";
        UD10PaidInfoDBox.Text = "";
        UD10PaidInfoNBox.Text = "";
        UD10PaidInfoTotalBox.Text = "";
        UD10PaidInfoFTPBox.Text = "";
        UD10PaidInfoFileBox.Text = "";
        // ECheck.Models.API11.UserUnsignedData.paidInfoFileTime 是 [StringLength(14,14)] +
        // [RegularExpression(@"^\d{14}$")]（yyyyMMddHHmmss），跟 UD8 對應的 prsnClrgFileTime 修正後的
        // 格式一致 - 預設值同樣填目前時間方便測試，欄位本身仍是自由文字框。
        UD10PaidInfoFileTimeBox.Text = DateTime.Now.ToString("yyyyMMddHHmmss");
        UD10CommentBox.Text = "";
        UD10ContentBox.Text = "";
        UD10FormStatusText.Text = "";
        UD10SaveButton.Content = "新增";
        UD10DeleteButton.IsEnabled = false;

        _suppressUD10SelectionHandling = true;
        UD10ResultsGrid.SelectedItem = null;
        _suppressUD10SelectionHandling = false;
    }

    /// <summary>Validates the add/edit form and builds the NIECheckCommon.Models.UnsignedData10DB to
    /// send. Returns false (with an error message) if validation fails. paidInfoN/paidInfoTotal/
    /// paidInfoD/paidInfoFTP/paidInfoFile/paidInfoFileTime are ECheck.Models.API11.UserUnsignedData's
    /// own [Required] string fields (confirmed by direct inspection of API11.cs, same as UD8's
    /// TryBuildUD8FromForm did for API9.cs) - kept as free text here rather than re-validated
    /// client-side beyond "not empty", since the server already runs
    /// ValidationHelper.ValidateModelRecursive on Post/Put and reports the real error back into
    /// UD10FormStatusText on failure.</summary>
    private bool TryBuildUD10FromForm(long id, out NIECheckCommon.Models.UnsignedData10DB? result, out string error)
    {
        result = null;
        error = "";

        var paidBkCod = UD10PaidBkCodBox.Text.Trim();
        if (string.IsNullOrEmpty(paidBkCod))
        {
            error = "提回行代號為必填。";
            return false;
        }

        var paidInfoN = UD10PaidInfoNBox.Text.Trim();
        var paidInfoTotal = UD10PaidInfoTotalBox.Text.Trim();
        var paidInfoD = UD10PaidInfoDBox.Text.Trim();
        var paidInfoFTP = UD10PaidInfoFTPBox.Text.Trim();
        var paidInfoFile = UD10PaidInfoFileBox.Text.Trim();
        var paidInfoFileTime = UD10PaidInfoFileTimeBox.Text.Trim();

        if (string.IsNullOrEmpty(paidInfoN) || string.IsNullOrEmpty(paidInfoTotal) || string.IsNullOrEmpty(paidInfoD)
            || string.IsNullOrEmpty(paidInfoFTP) || string.IsNullOrEmpty(paidInfoFile) || string.IsNullOrEmpty(paidInfoFileTime))
        {
            error = "提回付款筆數、提回付款總金額、提回交換日、FTP連結IP、提回付款明細檔、明細檔時間戳記皆為必填（ECheck.Models.API11.UserUnsignedData 的 [Required] 欄位）。";
            return false;
        }

        result = new NIECheckCommon.Models.UnsignedData10DB
        {
            Id = id,
            paidInfoN = paidInfoN,
            paidInfoTotal = paidInfoTotal,
            paidInfoD = paidInfoD,
            paidBkCod = paidBkCod,
            paidInfoFTP = paidInfoFTP,
            paidInfoFile = paidInfoFile,
            paidInfoFileTime = paidInfoFileTime,
            comment = string.IsNullOrWhiteSpace(UD10CommentBox.Text) ? null : UD10CommentBox.Text.Trim(),
            ProcessDate = UD10ProcessDateBox.SelectedDate.HasValue ? new DateTimeOffset(UD10ProcessDateBox.SelectedDate.Value) : (DateTimeOffset?)null,
            ReceiveDate = UD10ReceiveDateBox.SelectedDate.HasValue ? new DateTimeOffset(UD10ReceiveDateBox.SelectedDate.Value) : (DateTimeOffset?)null,
            content = string.IsNullOrEmpty(UD10ContentBox.Text) ? null : UD10ContentBox.Text,
            ProcessStatus = string.IsNullOrWhiteSpace(UD10ProcessStatusBox.Text) ? null : UD10ProcessStatusBox.Text.Trim(),
        };
        return true;
    }

    private async void UD10SaveButton_Click(object sender, RoutedEventArgs e)
    {
        UD10FormStatusText.Text = "";

        if (!TryBuildUD10FromForm(_editingUD10Id ?? 0, out var request, out var error) || request is null)
        {
            UD10FormStatusText.Text = error;
            return;
        }

        if (_editingUD10Id is null)
        {
            await AddUD10Async(request);
        }
        else
        {
            await UpdateUD10Async(_editingUD10Id.Value, request);
        }
    }

    private void UD10CopyFormStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(UD10FormStatusText.Text)) Clipboard.SetText(UD10FormStatusText.Text);
    }

    /// <summary>
    /// "新增處理記錄" (NIBankECheckPane.xaml's UD10Panel RowDetailsTemplate) - the UD10 equivalent of
    /// UD8AddProcessedButton_Click, adapted for UnsignedData10DBProcessed's actual base class
    /// (RetrieveReturnedCheckControlHeaderRecord, 提回退票電子資料檔 控制首錄, V4 規格書 P.206) rather
    /// than mechanically reusing UD8's prsnClrgConfN/prsnClrgConfTotal/prsnClrgConfTime fields, which
    /// simply don't exist on this type - confirmed by direct inspection of XChangeDBModels.cs and
    /// ExchangeModels.cs (see UnsignedData10DBRow.cs's own class-level doc comment for the full field
    /// mapping, and the 2026-10-24 clarification with the user that resolved this mismatch: keep this
    /// history section, but populate it with rhBof/rhCdata/rhTdate/rhTtime/rhSorg/rhRorg instead).
    ///
    /// rhBof/rhCdata/rhSorg are left at the class's own defaults ("BOF"/"RC01"/"019990000" - these are
    /// fixed per V4 規格書, not something ApiTestClient should override). rhTdate/rhTtime are filled
    /// from the current time. rhRorg (接收單位代號, [StringLength(9, MinimumLength = 9)]) should be the
    /// receiving bank's own 代表行代號, but the only candidate value on this row is paidBkCod
    /// ([StringLength(7, MinimumLength = 7)] on ECheck.Models.API11.UserUnsignedData) - 7 digits, 2
    /// short of the 9 the field requires. PadLeft('0') to 9 digits here is a width-filling placeholder,
    /// not a real 代表行代號 conversion - flagged so it isn't mistaken for one when this direction's
    /// real control-header/detail-record/SFTP logic is eventually wired up. rhFiller (41 chars, not
    /// [Required] but [StringLength(41, 41)] if set) is filled with 41 spaces to be a valid fixed-width
    /// value rather than left null. content is left null - unlike UD8's content (built from
    /// PresentRecords via BuildPrsnClrgConfFileContent), there is no defined reply-file format for this
    /// direction yet (RetrieveReturnedCheckControlHeaderRecord's own doc comment: "目前只有資料模型，
    /// 尚未接上實際的檔案組裝/解析/SFTP收送邏輯") - rather than inventing one, this leaves content empty.
    /// </summary>
    private async void UD10AddProcessedButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not UnsignedData10DBRow row)
        {
            return;
        }

        var records = row.PaidRecords;
        if (records.Count == 0)
        {
            MessageBox.Show("這一列沒有任何已解析的提回交換紀錄（PaidRecords 為空），無法新增處理記錄。",
                "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            // BUG FIX (2026-10-27): now runs BEFORE the UnsignedData10DBProcessed PUT below (used to run
            // after it, as an independent, failure-tolerant step - see BuildAndUploadRetrieveReturnedFileAsync's
            // own doc comment, now updated to match). processed.content is meant to hold the actual "八、
            // 提回退票電子資料檔" file text that got written to SFTP (same convention as the sibling
            // UD8AddProcessedButton_Click/UnsignedData8DBRow.BuildPrsnClrgConfFileContent - content is the
            // real file text, not just its filename), which only exists once this call has actually run, so
            // the ordering is now a real data dependency, not just a convenience reordering.
            var (retrieveReturnedSuccess, retrieveReturnedMessage, retrieveReturnedContent) =
                await BuildAndUploadRetrieveReturnedFileAsync(row);
            if (!retrieveReturnedSuccess)
            {
                // 跟之前「獨立、失敗不影響既有 PUT」不同 - content 的意義就是「確實寫進 SFTP 的內容」，
                // 上傳本身真的失敗時沒有這份內容可記，所以這裡中止，不建立處理記錄、不呼叫 PUT。本列沒有
                // 任何「退票」標記（DetailRecords 為空）時 BuildAndUploadRetrieveReturnedFileAsync 回傳的是
                // Success=true、Content=null（見該方法），不會走到這裡 - 只有真正上傳失敗時才會中止。
                MessageBox.Show($"新增處理記錄已中止：{retrieveReturnedMessage}",
                    "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var processed = new NIECheckCommon.Models.UnsignedData10DBProcessed
            {
                ProcessDate = DateTimeOffset.Now,
                content = retrieveReturnedContent,
                ProcessStatus = "00",
                rhTdate = DateTime.Now.ToString("yyyyMMdd"),
                rhTtime = DateTime.Now.ToString("HHmmss"),
                rhRorg = (row.paidBkCod ?? "").PadLeft(9, '0'),
                rhFiller = new string(' ', 41),
            };

            row.ListUnsignedData10DBProcesseds ??= new List<NIECheckCommon.Models.UnsignedData10DBProcessed>();
            row.ListUnsignedData10DBProcesseds.Add(processed);

            NIECheckCommon.Models.UnsignedData10DB updateRequest = row;
            using var response = await Client.PutAsJsonAsync($"api/UnsignedData10DBs/PutUnsignedData10DB/{row.Id}", updateRequest);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                row.ListUnsignedData10DBProcesseds.Remove(processed);
                try { Clipboard.SetText(rawBody); } catch { /* 剪貼簿偶爾會被其他程式鎖住，複製失敗不影響主流程 */ }
                MessageBox.Show($"新增處理記錄失敗（HTTP {(int)response.StatusCode}），完整錯誤內容已複製到剪貼簿：\n\n{rawBody}",
                    "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(
                "已依目前提回交換票據資料檔內容新增一筆處理記錄（控制首錄欄位），並更新資料庫。\n\n" + retrieveReturnedMessage,
                "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Information);

            await SearchUD10Async();
        }
        catch (HttpRequestException ex)
        {
            MessageBox.Show($"連線失敗：{ex.Message}", "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (TaskCanceledException)
        {
            MessageBox.Show("要求逾時。", "新增處理記錄", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    /// <summary>
    /// 依 row.ReturnedDetailRecords（畫面上「退票」grid 目前累積的 RetrieveReturnedCheckDetailRecord 清單，
    /// 由 PaidRecordReturnButton_Click/RetrieveReturnedCheckDetailRecordWindow 建立）呼叫
    /// POST api/OutGoing/BuildRetrieveReturnedFile（OutGoingController.cs），組出「八、提回退票電子資料檔」
    /// 內容並上傳至 SFTP。
    ///
    /// BUG FIX (2026-10-27)：呼叫自 UD10AddProcessedButton_Click，**改成在**既有的
    /// UnsignedData10DBProcessed PUT **之前**呼叫（原本是之後補做、彼此獨立、這個步驟失敗不影響前面的
    /// PUT）。改成先做的原因：processed.content 現在要記錄的是這次實際上傳到 SFTP 的檔案內容（見呼叫端
    /// 本身的註解），這份內容只有在這個方法真正跑過一次之後才存在，所以現在是真正的資料相依關係，不是單純
    /// 排序方便 - 回傳值也因此從單一說明字串改成 (Success, Message, Content) 三元組，讓呼叫端可以依
    /// Success 決定要不要繼續、並把 Content 塞進 processed.content。
    ///
    /// 本列沒有任何「退票」標記（ReturnedDetailRecords 為空）時直接跳過，回傳 (true, 說明文字, null) 而非
    /// 視為錯誤 - 不是每次新增處理記錄都一定有退票要送，使用者也可能只是單純登錄提回交換處理的歷史記錄；
    /// Success=true 讓呼叫端照常繼續，只是 Content 維持 null（跟改動前的既有行為一致）。
    ///
    /// RhRorg 沿用這顆按鈕原本（UnsignedData10DBProcessed.rhRorg）就已經在用的佔位值做法：本列 paidBkCod
    /// 補零至 9 碼，不是真正的代表行代號換算 - 跟上面主流程同一個已知限制（見該建構式旁的註解），不是這次
    /// 新增的缺口。</summary>
    private async Task<(bool Success, string Message, string? Content)> BuildAndUploadRetrieveReturnedFileAsync(UnsignedData10DBRow row)
    {
        var detailRecords = row.ReturnedDetailRecords;
        if (detailRecords.Count == 0)
        {
            return (true, "（本列目前沒有任何「退票」標記，未組「八、提回退票電子資料檔」。）", null);
        }

        var request = new BuildRetrieveReturnedFileRequest
        {
            PaidBkCod = row.paidBkCod ?? "",
            RhRorg = (row.paidBkCod ?? "").PadLeft(9, '0'),
            DetailRecords = detailRecords.ToList(),
        };

        try
        {
            using var response = await Client.PostAsJsonAsync("api/OutGoing/BuildRetrieveReturnedFile", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (false, $"「八、提回退票電子資料檔」上傳失敗（HTTP {(int)response.StatusCode}）：{rawBody}", null);
            }

            var result = JsonSerializer.Deserialize<BuildRetrieveReturnedFileResponse>(rawBody, JsonOptions);
            if (result is not { Success: true })
            {
                return (false, $"「八、提回退票電子資料檔」上傳失敗：{result?.ErrorMessage ?? rawBody}", null);
            }

            return (true,
                $"「八、提回退票電子資料檔」已上傳：{result.PaidInfoFile}（{result.PaidInfoN} 筆，合計 {result.PaidInfoTotal}）。",
                result.Content);
        }
        catch (HttpRequestException ex)
        {
            return (false, $"「八、提回退票電子資料檔」上傳連線失敗：{ex.Message}", null);
        }
        catch (TaskCanceledException)
        {
            return (false, "「八、提回退票電子資料檔」上傳要求逾時。", null);
        }
    }

    /// <summary>"退票"/"取消退票" toggle button on one check row inside the UD10Panel RowDetailsTemplate's
    /// nested grid (NIBankECheckPane.xaml, Grid.Column="7" in the PaidRecordRows ItemTemplate).
    ///
    /// Not yet marked (check.IsReturned == false, button reads "退票"): opens
    /// RetrieveReturnedCheckDetailRecordWindow pre-filled from the clicked
    /// ApiTestClient.Models.PaidFTPRecordRow; on "新增", setting check.ReturnedDetailRecord to the result
    /// both marks the check and adds it to the owning row's "退票" grid (its setter does both - see that
    /// property's own doc comment in UnsignedData10DBRow.cs).
    ///
    /// Already marked (button reads "取消退票"): setting check.ReturnedDetailRecord back to null both
    /// unmarks the check and removes it from the "退票" grid, same setter, no popup needed.
    ///
    /// No server round-trip either way - unlike UD10AddProcessedButton_Click (which PUTs a
    /// NIECheckCommon.Models.UnsignedData10DBProcessed), this is purely client-side bookkeeping (see
    /// UnsignedData10DBRow.ReturnedDetailRecords' own doc comment for why: there's no file-assembly/
    /// SFTP logic for 「八、提回退票電子資料檔」wired up on either side yet to send this to).</summary>
    private void PaidRecordReturnButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not PaidFTPRecordRow check)
        {
            return;
        }

        if (check.IsReturned)
        {
            check.ReturnedDetailRecord = null;
            return;
        }

        var window = new RetrieveReturnedCheckDetailRecordWindow(check) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() != true || window.Result is not { } detail)
        {
            return;
        }

        check.ReturnedDetailRecord = detail;
    }

    /// <summary>"提回處理歷史記錄（ListUnsignedData10DBProcesseds）" 選擇器
    /// (NIBankECheckPane.xaml 裡的 UD10ProcessedHistorySelector ComboBox) 的 Loaded 事件 - 跟
    /// UD8ProcessedHistorySelector_Loaded 邏輯相同，預設選中最後一筆（最新加入的那筆）。</summary>
    private void UD10ProcessedHistorySelector_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Items.Count > 0)
        {
            comboBox.SelectedIndex = comboBox.Items.Count - 1;
        }
    }

    /// <summary>Calls POST /api/UnsignedData10DBs/PostUnsignedData10DB (UnsignedData10DBsController.cs).
    /// On success the body is the created record - not deserialized here, only IsSuccessStatusCode is
    /// checked before refreshing the grid (same convention as AddUD8Async).</summary>
    private async Task AddUD10Async(NIECheckCommon.Models.UnsignedData10DB request)
    {
        UD10SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PostAsJsonAsync("api/UnsignedData10DBs/PostUnsignedData10DB", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD10FormStatusText.Text = $"新增失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD10Form();
            await SearchUD10Async();
        }
        catch (HttpRequestException ex)
        {
            UD10FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD10FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD10SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls PUT /api/UnsignedData10DBs/PutUnsignedData10DB/{id} (UnsignedData10DBsController.cs).
    /// Same success/failure body convention as UpdateUD8Async.</summary>
    private async Task UpdateUD10Async(long id, NIECheckCommon.Models.UnsignedData10DB request)
    {
        UD10SaveButton.IsEnabled = false;
        try
        {
            using var response = await Client.PutAsJsonAsync($"api/UnsignedData10DBs/PutUnsignedData10DB/{id}", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD10FormStatusText.Text = $"更新失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD10Form();
            await SearchUD10Async();
        }
        catch (HttpRequestException ex)
        {
            UD10FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD10FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD10SaveButton.IsEnabled = true;
        }
    }

    /// <summary>Calls DELETE /api/UnsignedData10DBs/DeleteUnsignedData10DB/{id} for the row loaded in
    /// the form.</summary>
    private async void UD10DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingUD10Id is not long id) return;

        var confirm = MessageBox.Show($"確定要刪除此筆記錄（Id={id}）嗎？此動作無法復原。",
            "確認刪除", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        UD10DeleteButton.IsEnabled = false;
        try
        {
            using var response = await Client.DeleteAsync($"api/UnsignedData10DBs/DeleteUnsignedData10DB/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                UD10FormStatusText.Text = $"刪除失敗（HTTP {(int)response.StatusCode}）：{rawBody}";
                return;
            }

            ResetUD10Form();
            await SearchUD10Async();
        }
        catch (HttpRequestException ex)
        {
            UD10FormStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            UD10FormStatusText.Text = "要求逾時。";
        }
        finally
        {
            UD10DeleteButton.IsEnabled = true;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // 設定提示方式 AutoPresent (api/InGoing/SetAutoPresent, api/InGoing/GetAutoPresent) - see
    // InGoingController.cs. Both actions are [HttpGet] with query-string parameters (PayeeBKCod,
    // PayeeAccount, and for SetAutoPresent also autoPresent), not POST bodies, so the query string is
    // built directly here with Uri.EscapeDataString - same convention as GetAccountRequiredSigners
    // elsewhere in this file. Both actions respond with a bare Result_Model-shaped body
    // ({errorCode, message}), deserialized here as ApiResultResponse (already used by the
    // ProtectedHeader/BankCredential handlers above for the same response shape).
    // ----------------------------------------------------------------------------------------------

    private async void AutoPresentSetButton_Click(object sender, RoutedEventArgs e)
    {
        AutoPresentStatusText.Text = "";

        var payeeBKCod = AutoPresentPayeeBKCodBox.Text.Trim();
        var payeeAccount = AutoPresentPayeeAccountBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(payeeBKCod) || string.IsNullOrWhiteSpace(payeeAccount))
        {
            AutoPresentStatusText.Text = "收款行代號、收款帳號皆為必填。";
            return;
        }

        var autoPresent = AutoPresentModeAutoRadio.IsChecked == true;
        var url = "api/InGoing/SetAutoPresent?PayeeBKCod=" + Uri.EscapeDataString(payeeBKCod)
            + "&PayeeAccount=" + Uri.EscapeDataString(payeeAccount)
            + "&autoPresent=" + (autoPresent ? "true" : "false");

        AutoPresentSetButton.IsEnabled = false;
        try
        {
            using var response = await Client.GetAsync(url);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                AutoPresentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            AutoPresentStatusText.Text = result is null || result.errorCode != "0"
                ? $"設定失敗（錯誤代碼={result?.errorCode}）：{result?.message}"
                : $"設定成功：{payeeBKCod} / {payeeAccount} 的提示方式已設為「{(autoPresent ? "自動提示" : "逐張支票設定提示日")}」。";
        }
        catch (HttpRequestException ex)
        {
            AutoPresentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            AutoPresentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            AutoPresentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            AutoPresentSetButton.IsEnabled = true;
        }
    }

    private async void AutoPresentGetButton_Click(object sender, RoutedEventArgs e)
    {
        AutoPresentStatusText.Text = "查詢中...";

        var payeeBKCod = AutoPresentPayeeBKCodBox.Text.Trim();
        var payeeAccount = AutoPresentPayeeAccountBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(payeeBKCod) || string.IsNullOrWhiteSpace(payeeAccount))
        {
            AutoPresentStatusText.Text = "收款行代號、收款帳號皆為必填。";
            return;
        }

        var url = "api/InGoing/GetAutoPresent?PayeeBKCod=" + Uri.EscapeDataString(payeeBKCod)
            + "&PayeeAccount=" + Uri.EscapeDataString(payeeAccount);

        AutoPresentGetButton.IsEnabled = false;
        try
        {
            using var response = await Client.GetAsync(url);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                AutoPresentStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                return;
            }

            var result = JsonSerializer.Deserialize<ApiResultResponse>(rawBody, JsonOptions);
            if (result is null)
            {
                AutoPresentStatusText.Text = "回應內容為空。";
                return;
            }

            if (result.errorCode != "0")
            {
                // GetAutoPresent 回傳 errorCode="1" 代表這個收款行代號/收款帳號組合從未被設定過
                // （見 InGoingController.GetAutoPresent），不是連線或格式錯誤。
                AutoPresentStatusText.Text = $"查詢結果：{result.message}";
                return;
            }

            var isEnabled = result.message == "true";
            AutoPresentModeAutoRadio.IsChecked = isEnabled;
            AutoPresentModePerCheckRadio.IsChecked = !isEnabled;
            AutoPresentStatusText.Text = $"查詢成功：目前為「{(isEnabled ? "自動提示" : "逐張支票設定提示日")}」。";
        }
        catch (HttpRequestException ex)
        {
            AutoPresentStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            AutoPresentStatusText.Text = "要求逾時。";
        }
        catch (JsonException)
        {
            AutoPresentStatusText.Text = "回應內容並非預期的 JSON 格式。";
        }
        finally
        {
            AutoPresentGetButton.IsEnabled = true;
        }
    }
}
