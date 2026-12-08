using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using NIAdminV1Client.Models;
using NIAdminV1Client.Services;
using ECheck.Models.API04;
using NIECheckCommon.Common;

namespace NIAdminV1Client.Windows;

/// <summary>
/// "作廢"（Void Check）Payee Action pop-up. Calls InGoingController.SendAlter - api/InGoing/SendAlter -
/// with ECheck.Models.API04.UserUnsignedData (bare, no OperECheckRequest&lt;T&gt;/TransData envelope; the
/// controller wraps it itself via SendMessageWrapperAsync) and txType="02" (作廢, per API4.cs's
/// OperECheckRequest.txType doc comment: 01=退回, 02=作廢, 03=融資註記, 04=取消融資註記, 05=撤銷付款委託,
/// 06=取消撤銷付款委託, 07=當日提示, 08=假處份退票, 09=撤銷假處份). 01/02/03/04/07 are the
/// Payee Action set InGoingController.SendAlter itself handles (its own doc comment: "API 4.0
/// 電子支票申請作業交易類型 01:退回, 02:作廢, 03:融資註記, 04:取消融資註記, 07:當日提示"); 05/06/08/09
/// are a *different* Drawer Action set that happens to share the same method name on
/// OutGoingController (its own doc comment: "05:撤銷付款委託, 06:取消撤銷付款委託，08:假處份退票，
/// 09:撤銷假處份") - calling OutGoing's SendAlter?txType=02 (this window's original bug) hit the
/// wrong controller for 02=作廢 entirely. txType isn't [FromBody] on the controller action, so it's
/// sent as a query-string parameter on the POST URL, same as flagType is on SendPresentCheck per
/// BlazorAdminV3's existing CheckQueryInGoingService caller.
/// checkBaseInfo for API04 only has checkNo/checkD/checkType/payingBkCod/drwrAcctNo (no currCod/amt, unlike
/// API06's CheckBaseInfo) - built straight from the selected CheckDBExRow. discntInfo/proofs/memoList are
/// only required for other txType values (03 and 08/09 respectively), so they're left out here.
/// </summary>
public partial class VoidCheckWindow : Window
{
    private readonly CheckDBExRow _row;
    private readonly AuthenticatedApiClient _client;
    private readonly List<Proof> _proofs = new();

    // Same shape as NIBankECheckPane's own JsonOptions field.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.Preserve,
    };

    public VoidCheckWindow(CheckDBExRow row, AuthenticatedApiClient client)
    {
        InitializeComponent();
        _row = row;
        _client = client;

        CheckSummaryText.Text =
            $"支票號碼：{row.checkNo}\n" +
            $"發票日：{row.checkD}\n" +
            $"金額：{row.amt} {row.currCod}\n" +
            $"付款行代號：{row.payingBkCod}\n" +
            $"發票人帳號：{row.drwrAcctNo}\n" +
            $"支票種類：{row.checkType}\n" +
            $"支票狀態：{row.checkStatus}";
    }

    /// <summary>Opens AddProofWindow with the next 1-based proofNumber (_proofs.Count + 1, purely
    /// positional - same technique EndorsementWindow/RedepositWindow/IssueCheckWindow already use), and on
    /// "新增" converts the returned API01.Proof to this window's own API04.Proof shape via
    /// JsonCloner.DeepClone (both Proof classes share the same [JsonProperty] names, so a JSON round-trip
    /// reproduces the shape exactly - no AutoMapper needed, same reasoning as RedepositWindow's own class
    /// comment), appends it, and refreshes ProofsListBox. Cancelling adds nothing.</summary>
    private void AddProofButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddProofWindow(_proofs.Count + 1) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } proof)
        {
            _proofs.Add(JsonCloner.DeepClone<ECheck.Models.API01.Proof, Proof>(proof));
            RefreshProofsListBox();
        }
    }

    /// <summary>Removes the selected entry and renumbers the rest so proofNumber stays a contiguous
    /// 1-based sequence - same as EndorsementWindow/RedepositWindow/IssueCheckWindow's own
    /// RemoveProofButton_Click.</summary>
    private void RemoveProofButton_Click(object sender, RoutedEventArgs e)
    {
        var index = ProofsListBox.SelectedIndex;
        if (index < 0)
        {
            ResponseText.Text = "請先於清單中選取要移除的單據。";
            return;
        }

        _proofs.RemoveAt(index);
        for (var i = 0; i < _proofs.Count; i++)
        {
            _proofs[i].proofNumber = (i + 1).ToString();
        }
        RefreshProofsListBox();
    }

    private void RefreshProofsListBox()
    {
        ProofsListBox.ItemsSource = null;
        ProofsListBox.ItemsSource = _proofs
            .Select(p => $"{p.proofNumber}. {p.proofName}（{p.proofDate}）")
            .ToList();
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e) => await SendAsync();

    private async Task SendAsync()
    {
        var comment = CommentBox.Text?.Trim();

        var userUnsignedData = new UserUnsignedData
        {
            checkBaseInfo = new CheckBaseInfo
            {
                checkNo = _row.checkNo,
                checkD = _row.checkD,
                checkType = _row.checkType,
                payingBkCod = _row.payingBkCod,
                drwrAcctNo = _row.drwrAcctNo,
            },
            // comment has [StringLength(80, MinimumLength = 1)] server-side - an empty string would fail
            // that MinimumLength check, so omit it entirely (null) rather than send "".
            comment = string.IsNullOrEmpty(comment) ? null : comment,
            // proofs（執票人銷帳/對帳單據）are optional - null rather than an empty list when none
            // were added, same as EndorsementWindow/RedepositWindow's own handling.
            proofs = _proofs.Count > 0 ? new List<Proof>(_proofs) : null,
        };

        SendButton.IsEnabled = false;
        ResponseText.Text = "傳送中...";
        try
        {
            using var response = await _client.PostAsJsonAsync("api/InGoing/SendAlter?txType=02", userUnsignedData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ResponseText.Text = $"作廢申請失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
                return;
            }

            try
            {
                var result = JsonSerializer.Deserialize<OperECheckResponse>(rawBody, JsonOptions);
                ResponseText.Text = result is null
                    ? $"回應內容為空。\n\n原始回應：\n{rawBody}"
                    : $"rCode：{result.rCode}\n" +
                      $"rCodeDesc：{result.rCodeDesc}\n" +
                      $"支票狀態 checkStatus：{result.checkStatus}\n" +
                      $"對帳日期 bizDate：{result.bizDate}\n" +
                      $"提示交換日 prsnClrgD：{result.prsnClrgD}\n" +
                      $"發送行代號 sourceID：{result.sourceID}\n" +
                      $"目的行代號 destID：{result.destID}\n" +
                      $"系統交易編號 seqNo：{result.seqNo}\n" +
                      $"交易日期時間 txDateTime：{result.txDateTime}\n\n" +
                      $"原始回應：\n{rawBody}";
            }
            catch (JsonException)
            {
                ResponseText.Text = $"回應內容並非預期的 JSON 格式：\n{rawBody}";
            }
        }
        catch (HttpRequestException ex)
        {
            ResponseText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            ResponseText.Text = "要求逾時。";
        }
        finally
        {
            SendButton.IsEnabled = true;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
