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
/// "假處份退票"（Provisional Seizure Return）Drawer Action pop-up. Calls OutGoingController.SendAlter -
/// api/OutGoing/SendAlter - with ECheck.Models.API04.UserUnsignedData (bare, no
/// OperECheckRequest&lt;T&gt;/TransData envelope; the controller wraps it itself via
/// SendMessageWrapperAsync) and txType="08" (假處份退票, per API4.cs's OperECheckRequest.txType doc
/// comment: ... 08=假處份退票, 09=撤銷假處份). 05/06/08/09 are the Drawer Action set
/// OutGoingController.SendAlter itself handles - see RevokePaymentOrderWindow's/VoidCheckWindow's own
/// class comments for the InGoing-vs-OutGoing distinction in full.
/// Unlike RevokePaymentOrderWindow/CancelRevokePaymentOrderWindow (txType 05/06), this txType requires
/// memoList on UserUnsignedData (API4.cs: "補充記載資訊 (txType=08與09為必要，如假處分資訊)",
/// [StringLength(235, MinimumLength = 1)]) - OutGoingController's own SendAlter doc comment spells out
/// the expected content for 08 specifically: 「假處分－禁止○○○提示付款」（○○○即為經發票行查證為
/// 法院假處分裁定禁止提示付款人之姓名）。 memoList has no [Required] attribute server-side, but is
/// functionally required for this txType per that doc comment, so it's validated as non-empty here
/// client-side before sending.
/// </summary>
public partial class ProvisionalSeizureReturnWindow : Window
{
    private readonly CheckDBExRow _row;
    private readonly AuthenticatedApiClient _client;
    private readonly List<Proof> _proofs = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.Preserve,
    };

    public ProvisionalSeizureReturnWindow(CheckDBExRow row, AuthenticatedApiClient client)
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
        var memoList = MemoListBox.Text?.Trim();
        if (string.IsNullOrEmpty(memoList))
        {
            ResponseText.Text = "補充記載資訊 memoList 為必填欄位，請先填寫後再送出。";
            return;
        }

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
            memoList = memoList,
            comment = string.IsNullOrEmpty(comment) ? null : comment,
            // proofs（執票人銷帳/對帳單據）are optional - null rather than an empty list when none
            // were added, same as EndorsementWindow/RedepositWindow's own handling.
            proofs = _proofs.Count > 0 ? new List<Proof>(_proofs) : null,
        };

        SendButton.IsEnabled = false;
        ResponseText.Text = "傳送中...";
        try
        {
            using var response = await _client.PostAsJsonAsync("api/OutGoing/SendAlter?txType=08", userUnsignedData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ResponseText.Text = $"假處份退票申請失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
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
