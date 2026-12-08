using System.Windows;

namespace NIAdminV1Client.Windows;

/// <summary>
/// Modal form collecting the scalar fields of ECheck.Models.API01.UserUnsignedData (plus its required
/// checkInfo's own scalar fields) for the "Issue Check" (SendCheck) flow in NIBankECheckPane's Client Sign
/// panel. Non-scalar, optional sub-objects bonds/bankCheck are intentionally left out - Result leaves them
/// null. proofs IS collected, one entry at a time via AddProofWindow (see AddProofButton_Click) - each
/// entry's proofNumber is this window's own running count (a purely positional 1-based index), not
/// user-entered.
/// </summary>
public partial class IssueCheckWindow : Window
{
    private readonly List<ECheck.Models.API01.Proof> _proofs = new();

    /// <summary>Populated only when the user clicks "確定並簽發" (DialogResult == true); null otherwise.</summary>
    public ECheck.Models.API01.UserUnsignedData? Result { get; private set; }

    /// <summary>
    /// </summary>
    /// <param name="initialPayingPlace">Pre-fills 付款地 (a 5-digit 戶役政地區代碼) - typically the
    /// BankInfoDB.bankPlace looked up server-side for the paying bank's code via QueryBankInfo. Left as the
    /// XAML default (empty) when null/blank so the user can still type it in manually.</param>
    /// <param name="initialPayingBkName">Pre-fills 付款行名稱 from BankInfoDB.Name (same QueryBankInfo lookup).</param>
    /// <param name="initialPayingBkTel">Pre-fills 付款行電話 from BankInfoDB.bankTel (same QueryBankInfo lookup).</param>
    /// <param name="initialDrwr">Pre-fills 發票人戶名 from CheckAccountInfoDB.drwr, looked up via
    /// api/CheckAccountInfoDBs/QueryCheckLocal keyed on the drawer's account number (drwrAcctNo).</param>
    /// <param name="initialDrwrPlace">Pre-fills 發票地 from CheckAccountInfoDB.drwrPlace (same QueryCheckLocal lookup).</param>
    /// <param name="initialMaskName">Pre-fills 執票人遮罩戶名 from HoldersCheckResponse.maskName, looked up via
    /// api/OutGoing/SendEnquery (API 8.0) when ClientSignGetMaskedNameCheckBox is checked. Left as the XAML
    /// default (empty) when null/blank - either the checkbox was off, or the lookup itself came back empty
    /// (a miss, an error, rCode != "0000") - so the user can still type it in manually either way.</param>
    public IssueCheckWindow(string? initialPayingPlace = null, string? initialPayingBkName = null,
        string? initialPayingBkTel = null, string? initialDrwr = null, string? initialDrwrPlace = null,
        string? initialMaskName = null)
    {
        InitializeComponent();

        if (!string.IsNullOrWhiteSpace(initialPayingPlace)) PayingPlaceBox.Text = initialPayingPlace;
        if (!string.IsNullOrWhiteSpace(initialPayingBkName)) PayingBkNameBox.Text = initialPayingBkName;
        if (!string.IsNullOrWhiteSpace(initialPayingBkTel)) PayingBkTelBox.Text = initialPayingBkTel;
        if (!string.IsNullOrWhiteSpace(initialDrwr)) DrwrBox.Text = initialDrwr;
        if (!string.IsNullOrWhiteSpace(initialDrwrPlace)) DrwrPlaceBox.Text = initialDrwrPlace;
        if (!string.IsNullOrWhiteSpace(initialMaskName)) MaskNameBox.Text = initialMaskName;
    }

    /// <summary>Opens AddProofWindow with the next 1-based proofNumber (_proofs.Count + 1, purely
    /// positional - see this class's own doc comment), and on "新增" appends the returned Proof and
    /// refreshes ProofsListBox. Cancelling adds nothing.</summary>
    private void AddProofButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddProofWindow(_proofs.Count + 1) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } proof)
        {
            _proofs.Add(proof);
            RefreshProofsListBox();
        }
    }

    /// <summary>Removes the selected entry and renumbers the rest so proofNumber stays a contiguous
    /// 1-based sequence (matching what AddProofWindow will hand out for the next new entry) - without this,
    /// deleting entry 2 out of 3 would leave proofNumber "1","3" instead of "1","2".</summary>
    private void RemoveProofButton_Click(object sender, RoutedEventArgs e)
    {
        var index = ProofsListBox.SelectedIndex;
        if (index < 0)
        {
            ValidationText.Text = "請先於清單中選取要移除的單據。";
            return;
        }

        _proofs.RemoveAt(index);
        for (var i = 0; i < _proofs.Count; i++)
        {
            _proofs[i].proofNumber = (i + 1).ToString();
        }
        RefreshProofsListBox();
        ValidationText.Text = "";
    }

    private void RefreshProofsListBox()
    {
        ProofsListBox.ItemsSource = null;
        ProofsListBox.ItemsSource = _proofs
            .Select(p => $"{p.proofNumber}. {p.proofName}（{p.proofDate}）")
            .ToList();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        // Required per ECheck.Models.API01.CheckInfo / UserUnsignedData - mirrors the server-side
        // [Required] attributes closely enough to catch an obviously-incomplete form before a round trip,
        // without re-implementing every StringLength/RegularExpression rule client-side.
        var required = new (string Label, string Value)[]
        {
            ("付款地", PayingPlaceBox.Text),
            ("付款行名稱", PayingBkNameBox.Text),
            ("付款行電話", PayingBkTelBox.Text),
            ("發票人戶名", DrwrBox.Text),
            ("發票地", DrwrPlaceBox.Text),
            ("執票人遮罩戶名", MaskNameBox.Text),
            ("checkInfo 操作者 IP", CheckInfoClientIpBox.Text),
            ("附言欄", CommentBox.Text),
            ("操作者 IP", ClientIpBox.Text),
        };

        foreach (var (label, value) in required)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                ValidationText.Text = $"「{label}」為必要欄位。";
                return;
            }
        }

        Result = new ECheck.Models.API01.UserUnsignedData
        {
            checkInfo = new ECheck.Models.API01.CheckInfo
            {
                payeeOnly = PayeeOnlyCheckBox.IsChecked == true,
                payingPlace = PayingPlaceBox.Text.Trim(),
                payingBkName = PayingBkNameBox.Text.Trim(),
                payingBkTel = PayingBkTelBox.Text.Trim(),
                drwr = DrwrBox.Text.Trim(),
                drwrPlace = DrwrPlaceBox.Text.Trim(),
                maskName = MaskNameBox.Text.Trim(),
                client_ip = CheckInfoClientIpBox.Text.Trim(),
                // bonds/bankCheck intentionally left null - not scalar, not collected here.
            },
            comment = CommentBox.Text.Trim(),
            client_ip = ClientIpBox.Text.Trim(),
            proofs = _proofs.Count > 0 ? new List<ECheck.Models.API01.Proof>(_proofs) : null,
            // bonds/bankCheck intentionally left null - not scalar, not collected here.
        };

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
