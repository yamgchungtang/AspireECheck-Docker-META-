using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using NIAdminV1Client.Models;
using NIAdminV1Client.Services;
using ECheck.Models.API06;

namespace NIAdminV1Client.Windows;

/// <summary>
/// "變更提示日"（Change Presentation Date）Payee Action pop-up. Unlike its six sibling placeholder windows
/// (EndorsementWindow etc. - see their own comments, "later we work on these panes"), this one is fully
/// wired up: it lets the user pick a new 提示日 (prsnClrgD) via a DatePicker, builds an
/// ECheck.Models.API06.UserUnsignedData from the selected check row plus that date, POSTs it - bare, no
/// Request&lt;T&gt;/TransData envelope, since InGoingController.SendPresentCheck itself wraps it via
/// SendMessageWrapperAsync (same "client sends the bare inner payload" convention already used by the other
/// NIBankECheck action endpoints, e.g. Api8HoldersCheckPanel) - to api/InGoing/SendPresentCheck, and shows
/// the returned ChgECheckClrDResponse (or the raw response body on failure) back to the user.
/// </summary>
public partial class ChangePresentationDateWindow : Window
{
    private readonly CheckDBExRow _row;
    private readonly AuthenticatedApiClient _client;

    // Same shape as NIBankECheckPane's own JsonOptions field - see that field's comment for why
    // ReferenceHandler.Preserve is kept even though NIBankECheck's own JSON output isn't wrapped in a
    // "$id"/"$values" envelope (it only adds handling for that envelope if present, so it's harmless either way).
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.Preserve,
    };

    public ChangePresentationDateWindow(CheckDBExRow row, AuthenticatedApiClient client)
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
            $"支票狀態：{row.checkStatus}\n" +
            $"目前提示交換日：{row.prsnClrgD}";

        // Default the picker to the check's existing prsnClrgD when it parses as a real yyyyMMdd date -
        // it can also legitimately be the sentinel "99999999" ("暫不提示"), which isn't a real date and
        // falls through to today instead.
        NewPrsnClrgDPicker.SelectedDate =
            DateTime.TryParseExact(row.prsnClrgD, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var existing)
                ? existing
                : DateTime.Today;
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e) => await SendAsync();

    private async Task SendAsync()
    {
        if (NewPrsnClrgDPicker.SelectedDate is not DateTime newDate)
        {
            ResponseText.Text = "請選擇新提示日期。";
            return;
        }

        var userUnsignedData = new UserUnsignedData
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
            prsnClrgD = newDate.ToString("yyyyMMdd"),
            comment = CommentBox.Text?.Trim() ?? "",
        };

        SendButton.IsEnabled = false;
        ResponseText.Text = "傳送中...";
        try
        {
            using var response = await _client.PostAsJsonAsync("api/InGoing/SendPresentCheck", userUnsignedData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ResponseText.Text = $"變更提示日申請失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
                return;
            }

            try
            {
                var result = JsonSerializer.Deserialize<ChgECheckClrDResponse>(rawBody, JsonOptions);
                ResponseText.Text = result is null
                    ? $"回應內容為空。\n\n原始回應：\n{rawBody}"
                    : $"rCode：{result.rCode}\n" +
                      $"rCodeDesc：{result.rCodeDesc}\n" +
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
