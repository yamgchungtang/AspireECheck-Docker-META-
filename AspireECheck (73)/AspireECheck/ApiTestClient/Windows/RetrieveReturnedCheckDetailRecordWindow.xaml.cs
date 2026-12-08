using System;
using System.Globalization;
using System.Windows;

namespace ApiTestClient.Windows;

/// <summary>
/// Modal form for "退票" (NIBankECheckPane.xaml's UD10Panel RowDetailsTemplate nested grid,
/// PaidRecordReturnButton_Click) - collects the data for one
/// NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord against a single clicked
/// NIECheckCommon.shared.PaidFTPRecord (surfaced to this window as a
/// ApiTestClient.Models.PaidFTPRecordRow). Replaces an earlier version of this popup that built a
/// NIECheckCommon.Models.UnsignedData10DBProcessed instead - that type (RetrieveReturnedCheckControlHeaderRecord,
/// 「八、提回退票電子資料檔」控制首錄, V4 規格書 P.206) has no field identifying which check a submission
/// is for, so it couldn't carry per-check data at all; RetrieveReturnedCheckDetailRecord is that very
/// file's own 明細錄 (P.206-207) - the correct per-check record type for this feature.
///
/// Field-by-field mapping from the clicked PaidFTPRecord (see constructor below for the actual
/// assignments): rrClno/rrChtype/rrCkno map exactly in both meaning and declared width from
/// drwrAcctNo/checkType/checkNo; rrAmt copies amt directly (int -> long widening); rrPbank/rrRbank map
/// in meaning from payeeBkCod/payingBkCod but are 1 digit narrower (8 vs 9) - PadLeft('0') to fill the
/// width, the same placeholder approach (not a real 代表行代號 conversion) already used elsewhere in this
/// app (UD10AddProcessedButton_Click's rhRorg). rrRrdt (退票日) has no source field on PaidFTPRecord
/// (that record's own exDate is the check's issue date, 發票日, a different date) - defaults to today.
/// rrRres/rrPclno/rrOuco/rrNmark/rrRtype have no corresponding PaidFTPRecord field at all and are left
/// blank for the user to fill in - per 規格書 none of RetrieveReturnedCheckDetailRecord's fields are
/// marked [Required], so leaving them null is valid. rrFiller (備用, 1 byte) is not exposed on this form
/// at all - defaulted to a single space, matching this app's existing convention for filler fields it
/// doesn't ask the user about (see UD10AddProcessedButton_Click's rhFiller).
/// </summary>
public partial class RetrieveReturnedCheckDetailRecordWindow : Window
{
    /// <summary>Populated only when the user clicks "新增" (DialogResult == true); null otherwise.</summary>
    public NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord? Result { get; private set; }

    public RetrieveReturnedCheckDetailRecordWindow(ApiTestClient.Models.PaidFTPRecordRow check)
    {
        InitializeComponent();

        CheckSummaryText.Text =
            $"提示行代號(payeeBkCod)={check.payeeBkCod}　支票號碼(checkNo)={check.checkNo}\n" +
            $"付款行代號(payingBkCod)={check.payingBkCod}　發票人帳號(drwrAcctNo)={check.drwrAcctNo}\n" +
            $"票據種類(checkType)={check.checkType}　金額(amt)={check.amt}　發票日(exDate)={check.exDate}";

        RrClnoBox.Text = check.drwrAcctNo ?? "";
        RrChtypeBox.Text = check.checkType ?? "";
        RrCknoBox.Text = check.checkNo ?? "";
        RrAmtBox.Text = check.amt.ToString(CultureInfo.InvariantCulture);
        RrRrdtPicker.SelectedDate = DateTime.Today;
        // Placeholder, not a real 代表行代號 conversion - see this window's own and
        // UD10AddProcessedButton_Click's doc comments for why. payingBkCod/payeeBkCod are
        // [StringLength(8, 8)]; rrRbank/rrPbank are [StringLength(9, 9)] - PadLeft('0') is the same
        // width-filling approach already used elsewhere in this app.
        RrRbankBox.Text = (check.payingBkCod ?? "").PadLeft(9, '0');
        RrPbankBox.Text = (check.payeeBkCod ?? "").PadLeft(9, '0');
        // rrRres/rrPclno/rrOuco/rrNmark/rrRtype: no source field on PaidFTPRecord - left blank for the
        // user to fill in (see this class's own doc comment).
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        if (RrRrdtPicker.SelectedDate is not { } rrdt)
        {
            ValidationText.Text = "請選擇退票日。";
            return;
        }
        if (string.IsNullOrWhiteSpace(RrRresBox.Text) || RrRresBox.Text.Trim().Length != 2)
        {
            ValidationText.Text = "「退票理由代號（rrRres）」為必填欄位，且須為 2 碼。";
            return;
        }
        if (!long.TryParse(RrAmtBox.Text.Trim(), out var amt))
        {
            ValidationText.Text = "「票面金額（rrAmt）」須為數字。";
            return;
        }
        foreach (var (label, box, width) in new[]
        {
            ("發票人帳號（rrClno）", RrClnoBox, 9),
            ("票據種類（rrChtype）", RrChtypeBox, 2),
            ("票據號碼（rrCkno）", RrCknoBox, 7),
            ("退票行代號（rrRbank）", RrRbankBox, 9),
            ("提示行代號（rrPbank）", RrPbankBox, 9),
        })
        {
            if (box.Text.Trim().Length != width)
            {
                ValidationText.Text = $"「{label}」須為 {width} 碼（目前 {box.Text.Trim().Length} 碼）。";
                return;
            }
        }
        // rrPclno/rrOuco/rrNmark/rrRtype: optional per 規格書 (none of these are [Required] - see this
        // class's own doc comment), so an empty box is fine; only enforce the exact width when the user
        // did type something, since a half-filled optional code is more likely a mistake than intent.
        foreach (var (label, box, width) in new[]
        {
            ("提示人(行)存款帳號或代號（rrPclno）", RrPclnoBox, 14),
            ("外埠託收單位代號（rrOuco）", RrOucoBox, 2),
            ("非當日退票註記（rrNmark）", RrNmarkBox, 1),
            ("退票類型（rrRtype）", RrRtypeBox, 1),
        })
        {
            if (box.Text.Length > 0 && box.Text.Trim().Length != width)
            {
                ValidationText.Text = $"「{label}」若填寫，須為 {width} 碼（目前 {box.Text.Trim().Length} 碼）。";
                return;
            }
        }

        Result = new NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord
        {
            rrClno = RrClnoBox.Text.Trim(),
            rrChtype = RrChtypeBox.Text.Trim(),
            rrCkno = RrCknoBox.Text.Trim(),
            rrAmt = amt,
            rrRrdt = rrdt.ToString("yyyyMMdd"),
            rrRbank = RrRbankBox.Text.Trim(),
            rrRres = RrRresBox.Text.Trim(),
            rrPbank = RrPbankBox.Text.Trim(),
            rrPclno = string.IsNullOrWhiteSpace(RrPclnoBox.Text) ? null : RrPclnoBox.Text.Trim(),
            rrOuco = string.IsNullOrWhiteSpace(RrOucoBox.Text) ? null : RrOucoBox.Text.Trim(),
            rrNmark = string.IsNullOrWhiteSpace(RrNmarkBox.Text) ? null : RrNmarkBox.Text.Trim(),
            rrRtype = string.IsNullOrWhiteSpace(RrRtypeBox.Text) ? null : RrRtypeBox.Text.Trim(),
            rrFiller = " ",
        };

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
