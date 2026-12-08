using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using NIAdminV1Client.Models;
using NIAdminV1Client.Services;
using ECheck.Models.API01;
using NIECheckCommon.Common;
using Map = NIECheckCommon.Models.ECheckModelsG;

namespace NIAdminV1Client.Windows;

/// <summary>
/// "改存"（Redeposit）Payee Action pop-up. Calls InGoingController.DepositCheck -
/// api/InGoing/DepositCheck - with a Map.TransData&lt;ECheck.Models.API01.UserUnsignedData&gt; (Map =
/// NIECheckCommon.Models.ECheckModelsG, same alias the controller itself uses).
///
/// userUnsignedData is round-tripped from the selected row's own stored
/// CheckDBEx.userUnsignedData (NIECheckCommon.Models.ECheckModelsG.MapEx.UserUnsignedData) via
/// JsonCloner.DeepClone rather than rebuilt field-by-field - NIAdminV1Client has no AutoMapper/IMapper of its
/// own (that only lives server-side), and the MapEx types already carry the same [JsonPropertyName] contract
/// as their ECheck.Models.API0x counterparts (see NIECheckCommon's own
/// CreateMap&lt;API01.UserUnsignedData, MapEx.UserUnsignedData&gt;().ReverseMap() in AutoMapperProfile.cs),
/// so a JSON round-trip reproduces the original API01 shape without needing AutoMapper at all. The clone
/// happens once, in the constructor (_userUnsignedData), rather than at send time - CommentBox/ClientIpBox/
/// the proofs list below are seeded from it, and user edits are written back onto the same object just
/// before SendAsync submits it.
///
/// comment/client_ip/checkInfo.client_ip are user-editable (CommentBox/ClientIpBox - one client_ip value,
/// applied to both the top-level and checkInfo copies, since this window only asked for "two inputs":
/// comment and client_ip, unlike IssueCheckWindow's own form which keeps those as two separate boxes)
/// rather than silently defaulted. MapEx/API02's shape treats comment/client_ip as optional and doesn't
/// even declare a checkInfo.client_ip property at all, so the cloned values are usually missing and need
/// *some* value before API01's own [Required] will accept them. Same reasoning for proofs (執票人銷帳/對帳
/// 單據) being editable via AddProofButton/RemoveProofButton/ProofsListBox, mirroring IssueCheckWindow's
/// own "新增單據" section and reusing the same AddProofWindow dialog - any proofs the clone already carries
/// are pre-loaded so they aren't silently dropped, and new ones can still be added.
///
/// depositCheckInfo is NOT read off the row - the row is an *ingoing* check that hasn't been redeposited yet
/// (its own depositCheckInfo is normally still null at this point), and what IS there is API02-shaped
/// (MapEx.DepositCheckInfo : ECheck.Models.API02.DepositCheckInfo) where DepositCheck needs the API01 shape
/// instead. It's built fresh here: checkBaseInfo from the row's own scalar columns, plus holderinfo from
/// this window's own form (who the check is being redeposited to). checkBaseInfo is required even though
/// depositCheckInfo itself isn't marked [Required] on the DTO - InGoingController.DepositCheck1's
/// ToCheckBaseInfoForDeposit(_mapper) dereferences transData.depositCheckInfo.checkBaseInfo unconditionally
/// (Request.cs), so a missing depositCheckInfo would NRE server-side.
///
/// userSignedSignature/userSignedInfo/endorseSignedInfo are left null - DepositCheck itself only ever reads
/// transData.userUnsignedData and transData.depositCheckInfo off the incoming parameter (its own body sets
/// request.TransData.userUnsignedData = transData.userUnsignedData, request.TransData.depositCheckInfo =
/// transData.depositCheckInfo, and explicitly nulls endorserSignedSignature), so sending those three fields
/// would accomplish nothing.
/// </summary>
public partial class RedepositWindow : Window
{
    private readonly CheckDBExRow _row;
    private readonly AuthenticatedApiClient _client;

    /// <summary>The row's own userUnsignedData, cloned once in the constructor (see class comment) - null
    /// only when the row has no userUnsignedData at all, in which case Redeposit can't proceed.</summary>
    private readonly UserUnsignedData? _userUnsignedData;

    private readonly List<Proof> _proofs = new();

    // Same shape as NIBankECheckPane's own JsonOptions field.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.Preserve,
    };

    public RedepositWindow(CheckDBExRow row, AuthenticatedApiClient client)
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

        _userUnsignedData = row.Check.userUnsignedData is null
            ? null
            : JsonCloner.DeepClone<NIECheckCommon.Models.ECheckModelsG.MapEx.UserUnsignedData, UserUnsignedData>(row.Check.userUnsignedData);

        // Same placeholders IssueCheckWindow's own form defaults CommentBox/ClientIpBox to - see class
        // comment above for why the cloned value is usually missing.
        CommentBox.Text = string.IsNullOrWhiteSpace(_userUnsignedData?.comment) ? "n/a" : _userUnsignedData!.comment;
        ClientIpBox.Text = string.IsNullOrWhiteSpace(_userUnsignedData?.client_ip) ? "127.0.0.1" : _userUnsignedData!.client_ip;

        if (_userUnsignedData?.proofs is { Count: > 0 })
        {
            _proofs.AddRange(_userUnsignedData.proofs);
            RefreshProofsListBox();
        }
    }

    /// <summary>Opens AddProofWindow with the next 1-based proofNumber (_proofs.Count + 1, purely
    /// positional - same technique/reasoning as IssueCheckWindow's own AddProofButton_Click), and on "新增"
    /// appends the returned Proof and refreshes ProofsListBox. Cancelling adds nothing.</summary>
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
    /// 1-based sequence - same as IssueCheckWindow's own RemoveProofButton_Click.</summary>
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
        if (_userUnsignedData is null)
        {
            ResponseText.Text = "此票據沒有可用的 userUnsignedData（無需簽章欄位），無法送出改存。";
            return;
        }

        var holderName = HolderNameBox.Text?.Trim() ?? "";
        var holderNo = HolderNoBox.Text?.Trim() ?? "";
        var holderBkCod = HolderBkCodBox.Text?.Trim() ?? "";
        // 16 碼，右靠左補 0（規格 API1.HolderInfo.holderAcctInfo）- 使用者只需輸入實際帳號。
        var holderAcctInfoRaw = HolderAcctInfoBox.Text?.Trim() ?? "";
        var holderAcctInfo = holderAcctInfoRaw.PadLeft(16, '0');

        if (holderName == "" || holderNo == "" || holderBkCod == "" || holderAcctInfoRaw == "")
        {
            ResponseText.Text = "請完整輸入改存後執票人資訊（戶名／統編或身分證／銀行代號／帳號）。";
            return;
        }

        // memoList（補充記載資訊）為選填欄位，但 [StringLength(235, MinimumLength = 1)] 不允許空字串
        // （長度 0）- 只接受 null 或非空字串。票據既有 userUnsignedData.memoList 可能是舊資料存成的 ""
        // （在 InGoingController.cs/OutGoingController.cs 補上 `memoList ??= " "` 這個修正之前存入
        // 的），原樣複製重送會被 DepositCheck 的 ModelState 驗證拒絕（400："must be a
        // string with a minimum length of 1"）。沿用同一套路（單一空白字元）正規化掉這個landmine。
        if (string.IsNullOrEmpty(_userUnsignedData.memoList))
        {
            _userUnsignedData.memoList = " ";
        }

        // Write the editable comment/client_ip/proofs fields back onto the cloned userUnsignedData - see
        // class comment above for why these need a real value, not just whatever (if anything) the clone
        // itself carried.
        _userUnsignedData.comment = string.IsNullOrWhiteSpace(CommentBox.Text) ? "n/a" : CommentBox.Text.Trim();
        var clientIp = string.IsNullOrWhiteSpace(ClientIpBox.Text) ? "127.0.0.1" : ClientIpBox.Text.Trim();
        _userUnsignedData.client_ip = clientIp;
        if (_userUnsignedData.checkInfo != null) _userUnsignedData.checkInfo.client_ip = clientIp;
        _userUnsignedData.proofs = _proofs.Count > 0 ? new List<Proof>(_proofs) : null;

        var transData = new Map.TransData<UserUnsignedData>
        {
            userUnsignedData = _userUnsignedData,
            depositCheckInfo = new DepositCheckInfo
            {
                checkBaseInfo = new CheckBaseInfo
                {
                    checkNo = _row.checkNo,
                    checkD = _row.checkD,
                    currCod = string.IsNullOrWhiteSpace(_row.currCod) ? "TWD" : _row.currCod,
                    amt = _row.amt,
                    checkType = _row.checkType,
                    payingBkCod = _row.payingBkCod,
                    drwrAcctNo = _row.drwrAcctNo,
                },
                holderinfo = new HolderInfo
                {
                    holderName = holderName,
                    holderNo = holderNo,
                    holderBkCod = holderBkCod,
                    holderAcctInfo = holderAcctInfo,
                },
            },
        };

        SendButton.IsEnabled = false;
        ResponseText.Text = "傳送中...";
        try
        {
            using var response = await _client.PostAsJsonAsync("api/InGoing/DepositCheck", transData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ResponseText.Text = $"改存申請失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
                return;
            }

            try
            {
                var result = JsonSerializer.Deserialize<ECheckTransferResponse>(rawBody, JsonOptions);
                ResponseText.Text = result is null
                    ? $"回應內容為空。\n\n原始回應：\n{rawBody}"
                    : $"rCode：{result.rCode}\n" +
                      $"rCodeDesc：{result.rCodeDesc}\n" +
                      $"支票狀態 checkStatus：{result.checkStatus}\n" +
                      $"對帳日期 bizDate：{result.bizDate}\n" +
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
