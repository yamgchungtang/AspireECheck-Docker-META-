using ECheck.Models.API01;
using NIAdminV1Client.Models;
using NIAdminV1Client.Panes;
using NIAdminV1Client.Services;
using NIECheckCommon.Common;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Map = NIECheckCommon.Models.ECheckModelsG;

namespace NIAdminV1Client.Windows;

/// <summary>
/// "背書轉讓"（Endorsement / Transfer）Payee Action pop-up (背書轉讓 row button, PayeeActionPanel in
/// NIBankECheckPane.xaml/.cs). Two-step flow, mirroring NIBankECheckPane's own "Client Sign" panel:
///
/// 1. GetBase64Button_Click builds an ECheck.Models.API01.EndorserSignedSignaturePayload (checkBaseInfo -
///    reused from the selected row, same technique RedepositWindow/VoidCheckWindow already use - plus
///    endorserInfo/endorseeInfo/exUserSignValue from this window's own form), POSTs it to
///    POST /api/InGoing/GetBase64ToSign (InGoingController.cs, via _client/NIBankECheckClient) to get the
///    Base64URL string that must be signed, then signs it server-side via the logged-in NIAdminV1 user's
///    own custodial (bound/代管) certificate - POST api/Account/SignString (via _niAdminV1Client, this
///    pane's own Client, NOT NIBankECheckClient) - same design as ApiTestClientBlazor's PayeeAction.razor
///    GetEndorseBase64AndSignAsync/CustodialSigningService.SignStringAsync. This replaces the previous
///    "pick a certificate from the operator's own Windows certificate store and sign locally with
///    BouncyCastlePkcs7Signer" design (CertificateHelpers.PromptForSigningCertificateThumbprint - still
///    used unchanged by Client Sign's own IssueCheckButton_Click flow elsewhere in this app; only this
///    window's step 1 was switched over). The private key never leaves NIAdminV1's own server-side
///    certificate store; only the resulting PKCS#7 signature (pkcs7Base64) comes back here and is
///    submitted in step 2.
///
///    NOT ported: the WebAuthn/passkey step-up ceremony PayeeAction.razor's GetEndorseBase64AndSignAsync
///    runs before SignStringAsync (PasskeyService.RunStepUpSigningAsync - a fresh Face ID/Touch ID/
///    Windows Hello check via the browser's navigator.credentials API) when the logged-in user has a
///    registered passkey. There is no WPF/desktop equivalent of that browser API, so this window always
///    calls SignString with IntentId=null - exactly the "NotEnrolled" fallback path
///    RunStepUpSigningAsync's own callers already take for an account with no registered passkey. Per
///    PasskeyService.RunStepUpSigningAsync's own doc comment, AccountController.SignString does not yet
///    enforce SigningIntent.Status server-side either, so this has no different effect today than the
///    Blazor page's own fallback would for an unenrolled account - but closing that gap later (making
///    SignString require a verified intent whenever the account has a passkey registered) would also
///    block this window's flow for such an account, with no way for a native client to supply one.
///
/// 2. SendButton_Click submits the row's own userUnsignedData (_userUnsignedData - cloned once in the
///    constructor via JsonCloner.DeepClone from the row's MapEx.UserUnsignedData to the API01 shape, same
///    technique RedepositWindow uses, since NIAdminV1Client has no AutoMapper/IMapper of its own) and POSTs
///    TransData{endorserSignedSignature = the pkcs7Base64 from step 1, userUnsignedData = _userUnsignedData}
///    to api/InGoing/EndorseCheck (InGoingController.cs), which - per its own doc comment - only reads
///    those two TransData fields, building the rest of the outer envelope
///    (sourceID/destID/seqNo/txType="02") itself.
///
/// comment/client_ip/checkInfo.client_ip are user-editable (CommentBox/ClientIpBox - one client_ip value,
/// applied to both the top-level and checkInfo copies) rather than silently defaulted, and proofs
/// (執票人銷帳/對帳單據) are editable via AddProofButton/RemoveProofButton/ProofsListBox, reusing
/// AddProofWindow - same reasoning and pattern as RedepositWindow's own equivalent section (see its class
/// comment): MapEx/API02's shape treats comment/client_ip as optional and doesn't even declare a
/// checkInfo.client_ip property at all, so the cloned values are usually missing and need *some* value
/// before API01's own [Required] will accept them.
/// </summary>
public partial class EndorsementWindow : Window
{
    private readonly CheckDBExRow _row;
    private readonly AuthenticatedApiClient _client;

    /// <summary>NIAdminV1Pane's own Client (NOT NIBankECheckClient/_client above) - used only for
    /// POST api/Account/SignString, which signs with the logged-in NIAdminV1 user's own custodial
    /// certificate. See the class comment's step 1 for why this is now a separate parameter.</summary>
    private readonly AuthenticatedApiClient _niAdminV1Client;

    /// <summary>The row's own userUnsignedData, cloned once in the constructor - null only when the row
    /// has no userUnsignedData at all, in which case EndorseCheck can't proceed.</summary>
    private readonly UserUnsignedData? _userUnsignedData;

    private readonly List<Proof> _proofs = new();

    // Same shape as NIBankECheckPane's own JsonOptions/RedepositWindow's JsonOptions field.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Set by GetBase64Button_Click once signing succeeds; SendButton_Click refuses to submit
    /// until this is populated (same "has step 1 actually completed" guard ClientSignPanel's own
    /// IssueCheckButton_Click uses against ClientSignPkcs7Text).</summary>
    private string? _pkcs7Base64;

    public EndorsementWindow(CheckDBExRow row, AuthenticatedApiClient client, AuthenticatedApiClient niAdminV1Client)
    {
        InitializeComponent();
        _row = row;
        _client = client;
        _niAdminV1Client = niAdminV1Client;

        CheckSummaryText.Text =
            $"支票號碼：{row.checkNo}\n" +
            $"發票日：{row.checkD}\n" +
            $"金額：{row.amt} {row.currCod}\n" +
            $"付款行代號：{row.payingBkCod}\n" +
            $"發票人帳號：{row.drwrAcctNo}\n" +
            $"支票種類：{row.checkType}\n" +
            $"支票狀態：{row.checkStatus}";

        // Best-effort prefill for exUserSignValue (前手簽章值): when this check hasn't been endorsed yet,
        // the "前手" is the issuer, and the issuer's own signature value is already sitting on the row as
        // a flat field (userSignedInfo.userSigndValue). Once a check has been endorsed at least once, the
        // most recent endorser's own signature value IS now stored as a flat field - the last entry in
        // userUnsignedData.endorsement, its own userSigValue (populated server-side in
        // IssueController.EndorseSignedCheck by extracting it from that endorser's own
        // endorserSignedSignature PKCS#7 envelope - see API2.cs/IssueController.cs). Previously this
        // was always left blank once endorsement history existed, with a comment claiming the value
        // "isn't stored as a flat field anywhere" - that's no longer true, so prefer it here and only
        // fall back to the issuer's own signature (no endorsements yet) or a blank box.
        var lastEndorsement = row.Check.userUnsignedData?.endorsement is { Count: > 0 } history ? history[^1] : null;
        if (!string.IsNullOrWhiteSpace(lastEndorsement?.userSigValue))
        {
            ExUserSignValueBox.Text = lastEndorsement!.userSigValue;
        }
        else if (row.Check.endorseSignedInfo is null && !string.IsNullOrWhiteSpace(row.Check.userSignedInfo?.userSigndValue))
        {
            ExUserSignValueBox.Text = row.Check.userSignedInfo!.userSigndValue;
        }

        // Prefill 背書人銀行代號/背書人往來帳號 from the check's own CheckDBEx.getPayeeBankCod()/
        // getPayeeAccount() - these already resolve to whichever of depositCheckInfo/endorseSignedInfo/
        // userSignedInfo is the most recently populated (i.e. the CURRENT holder's own bank/account -
        // the person about to perform the next action), so for this "背書轉讓" action they are exactly
        // the 背書人 (endorser, the current holder transferring the check onward)'s own identity, not
        // something that needs separate manual lookup. getPayeeAccount() already returns the stored
        // value right-padded to 16 digits, so re-padding it on submit (EndorserAcctInfoBox.Text.PadLeft
        // (16,'0')) is a harmless no-op if left untouched.
        var payeeBankCod = row.Check.getPayeeBankCod();
        if (!string.IsNullOrWhiteSpace(payeeBankCod)) EndorserBankBox.Text = payeeBankCod;
        var payeeAccount = row.Check.getPayeeAccount();
        if (!string.IsNullOrWhiteSpace(payeeAccount)) EndorserAcctInfoBox.Text = payeeAccount;

        // userUnsignedData is cloned here (not at send time) so CommentBox/ClientIpBox/the proofs list
        // below can be seeded from whatever this check's own issuance already carries - see class comment
        // for why (MapEx.UserUnsignedData -> API01.UserUnsignedData round-trip via JsonCloner).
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
            SignStatusText.Text = "請先於清單中選取要移除的單據。";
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

    // ----------------------------------------------------------------------------------------------
    // Step 1: GetBase64ToSign -> client-side cert sign.
    // ----------------------------------------------------------------------------------------------
    private class ClientSignCertStatusResult
    {
        public string? Thumbprint { get; set; }
        public DateTime? NotAfter { get; set; }
        public bool IsExpired { get; set; }
    }
    private async void GetBase64Button_Click(object sender, RoutedEventArgs e)
    {
        SignStatusText.Text = "";
        Base64Text.Text = "尚未送出。";
        Pkcs7Text.Text = "尚未簽章。";
        _pkcs7Base64 = null;

        var endorserName = EndorserNameBox.Text?.Trim() ?? "";
        var endorserBank = EndorserBankBox.Text?.Trim() ?? "";
        var endorserAcctInfoRaw = EndorserAcctInfoBox.Text?.Trim() ?? "";
        var endorseeBkCod = EndorseeBkCodBox.Text?.Trim() ?? "";
        var endorseeAcctInfoRaw = EndorseeAcctInfoBox.Text?.Trim() ?? "";
        var endorseeNo = EndorseeNoBox.Text?.Trim() ?? "";
        var endorseeIdNo = EndorseeIdNoBox.Text?.Trim() ?? "";
        var exUserSignValue = ExUserSignValueBox.Text?.Trim() ?? "";

        if (endorserName == "" || endorserBank == "" || endorserAcctInfoRaw == "")
        {
            SignStatusText.Text = "請完整輸入背書人資訊（戶名／銀行代號／往來帳號）。";
            return;
        }
        if (EndorserTrnsfDatePicker.SelectedDate is not { } trnsfDateValue)
        {
            SignStatusText.Text = "請選擇轉讓日期。";
            return;
        }
        if (endorseeBkCod == "" || endorseeAcctInfoRaw == "" || endorseeNo == "" || endorseeIdNo == "")
        {
            SignStatusText.Text = "請完整輸入被背書人資訊（銀行代號／帳號／身分識別代碼／身份資訊）。";
            return;
        }
        if (exUserSignValue == "")
        {
            SignStatusText.Text = "請輸入前手簽章值 exUserSignValue。";
            return;
        }
        // endorserAcctInfo/endorseeAcctInfo (16 碼，右靠左補 0) - same reasoning as ClientSignPanel's own
        // payeeAcctInfo handling: callers type the actual account number, not all 16 digits themselves.
        if (endorserAcctInfoRaw.Length > 16 || endorseeAcctInfoRaw.Length > 16)
        {
            SignStatusText.Text = "背書人／被背書人帳號長度不可超過 16 碼。";
            return;
        }
        var endorserAcctInfo = endorserAcctInfoRaw.PadLeft(16, '0');
        var endorseeAcctInfo = endorseeAcctInfoRaw.PadLeft(16, '0');
        var trnsfDate = trnsfDateValue.ToString("yyyyMMdd");

        var payload = new EndorserSignedSignaturePayload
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
            endorserInfo = new EndorserInfo
            {
                endorserName = endorserName,
                endorserBank = endorserBank,
                endorserAcctInfo = endorserAcctInfo,
                trnsfDate = trnsfDate,
            },
            endorseeInfo = new EndorseeInfo
            {
                endorseeBkCod = endorseeBkCod,
                endorseeAcctInfo = endorseeAcctInfo,
                endorseeNo = endorseeNo,
                endorseeIdNo = endorseeIdNo,
            },
            exUserSignValue = exUserSignValue,
        };

        GetBase64Button.IsEnabled = false;
        SignStatusText.Text = "送出中（GetBase64ToSign）...";
        try
        {
            string base64;
            using (var response = await _client.PostAsJsonAsync("api/InGoing/GetBase64ToSign", payload))
            {
                var rawBody = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    SignStatusText.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                    Base64Text.Text = rawBody;
                    return;
                }

                // GetBase64ToSign returns ActionResult<string> - the body is a plain JSON string literal
                // (quoted), not an object, so it needs unwrapping rather than being used as-is.
                base64 = JsonSerializer.Deserialize<string>(rawBody) ?? rawBody;
            }

            Base64Text.Text = base64;
            #region 綁定憑證簽章
            SignStatusText.Text = "查詢綁定憑證指紋（GetCertStatus）...";
            string thumbprint;
            using (var certStatusResponse = await _niAdminV1Client.GetAsync("api/Account/GetCertStatus"))
            {
                var certStatusRawBody = await certStatusResponse.Content.ReadAsStringAsync();
                if (!certStatusResponse.IsSuccessStatusCode)
                {
                    SignStatusText.Text = $"讀取綁定憑證狀態失敗：HTTP {(int)certStatusResponse.StatusCode} {certStatusResponse.ReasonPhrase} {certStatusRawBody}";
                    return;
                }

                var certStatus = JsonSerializer.Deserialize<ClientSignCertStatusResult>(certStatusRawBody, JsonOptions);
                if (string.IsNullOrEmpty(certStatus?.Thumbprint))
                {
                    SignStatusText.Text = "目前登入使用者尚未設定綁定憑證（請先至「憑證綁定簽章設定」匯入憑證）。";
                    return;
                }
                if (certStatus.IsExpired)
                {
                    SignStatusText.Text = $"綁定憑證已於 {certStatus.NotAfter:yyyy-MM-dd HH:mm} 過期，請先更新憑證。";
                    return;
                }

                thumbprint = certStatus.Thumbprint;
            }

            // See this method's own leading comment for why this thumbprint (from the server's own
            // GetCertStatus) must ALSO exist in this machine's own CurrentUser\My store for the next line
            // to succeed.
            SignStatusText.Text = "簽章中...";
            var detached = false;
            var digestOid = "2.16.840.1.101.3.4.2.1";
            var pkcs7Base64 = await Task.Run(() => NIECheckCommon.Common.Pkcs7Signer.SignBase64WithCertificateFromStore(
                base64, thumbprint, StoreName.My, StoreLocation.CurrentUser, detached, digestOid));
            SignStatusText.Text = pkcs7Base64;

            SignStatusText.Text = "簽章成功。";
            #endregion 綁定憑證簽章

            //SignStatusText.Text = "以代管憑證簽章中...";
            //using (var signResponse = await _niAdminV1Client.PostAsJsonAsync("api/Account/SignString", new { ToBeSign = base64, IntentId = (System.Guid?)null }))
            //{
            //    var signRawBody = await signResponse.Content.ReadAsStringAsync();
            //    if (!signResponse.IsSuccessStatusCode)
            //    {
            //        SignStatusText.Text = $"以代管憑證簽章失敗：HTTP {(int)signResponse.StatusCode} {signResponse.ReasonPhrase} {signRawBody}";
            //        return;
            //    }

            //    // Same plain-JSON-string-literal shape as GetBase64ToSign's own response above.
            //    var pkcs7Base64 = JsonSerializer.Deserialize<string>(signRawBody) ?? signRawBody;
            //    _pkcs7Base64 = pkcs7Base64;
            //    Pkcs7Text.Text = pkcs7Base64;
            //}
            SignStatusText.Text = "簽章成功。";
        }
        catch (HttpRequestException ex)
        {
            SignStatusText.Text = $"連線失敗：{ex.Message}";
        }
        catch (TaskCanceledException)
        {
            SignStatusText.Text = "要求逾時。";
        }
        catch (System.Exception ex)
        {
            SignStatusText.Text = $"簽章失敗：{ex.Message}";
        }
        finally
        {
            GetBase64Button.IsEnabled = true;
        }
    }

    private void CopyBase64Button_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Base64Text.Text)) Clipboard.SetText(Base64Text.Text);
    }

    private void CopyPkcs7Button_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(Pkcs7Text.Text)) Clipboard.SetText(Pkcs7Text.Text);
    }

    /// <summary>
    /// Looks up the endorsee's masked account name (執票人遮罩戶名) via POST api/OutGoing/SendEnquery (API
    /// 8.0, OutGoingController.cs) - same endpoint/technique as NIBankECheckPane.LookupPayeeMaskedNameAsync
    /// (Issue Check's own Client Sign panel), keyed on the 提示行代號/執票人帳號/執票人身分識別代碼/
    /// 執票人身份資訊 already entered in EndorseeBkCodBox/EndorseeAcctInfoBox/EndorseeNoBox/EndorseeIdNoBox.
    /// Never throws - any miss (incomplete fields, HTTP/JSON failure, rCode != "0000") folds into a null
    /// result and a DisplayLine, same defensive pattern as that method.
    /// </summary>
    private async Task<(string? MaskName, string DisplayLine)> LookupEndorseeMaskedNameAsync()
    {
        var rawEndorseeBkCod = EndorseeBkCodBox.Text?.Trim() ?? "";
        var endorseeAcctInfoRaw = EndorseeAcctInfoBox.Text?.Trim() ?? "";
        var endorseeNo = EndorseeNoBox.Text?.Trim() ?? "";
        var endorseeIdNo = EndorseeIdNoBox.Text?.Trim() ?? "";

        if (rawEndorseeBkCod == "" || endorseeAcctInfoRaw == "" || endorseeNo == "" || endorseeIdNo == "")
        {
            return (null, "被背書人銀行代號／帳號／身分識別代碼／身份資訊尚未完整輸入，略過執票人遮罩戶名查詢。");
        }
        if (endorseeAcctInfoRaw.Length > 16)
        {
            return (null, "被背書人帳號長度不可超過 16 碼，略過執票人遮罩戶名查詢。");
        }

        // Same 9-digit-format-minus-2-digit-prefix handling as NIBankECheckPane's own
        // LookupPayeeMaskedNameAsync: EndorseeBkCodBox (MaxLength=9, same as that method's
        // ClientSignPayeeBkCodBox) holds the 9-digit 銀行代號, but
        // HoldersCheckUserUnsignedData.payeeBkCod wants only the 7-digit 銀行代碼+分行代碼.
        var endorseeBkCod = rawEndorseeBkCod.Length == 9 ? rawEndorseeBkCod.Substring(2) : rawEndorseeBkCod;
        var endorseeAcctInfo = endorseeAcctInfoRaw.PadLeft(16, '0');

        try
        {
            var request = new HoldersCheckUserUnsignedData
            {
                payeeBkCod = endorseeBkCod,
                payeeAcctInfo = endorseeAcctInfo,
                payeeNo = endorseeNo,
                payeeIdNo = endorseeIdNo,
            };
            using var response = await _client.PostAsJsonAsync("api/OutGoing/SendEnquery", request);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (null, $"查詢執票人遮罩戶名失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            var result = JsonSerializer.Deserialize<ECheck.Models.API08.HoldersCheckResponse>(rawBody, JsonOptions);
            if (result is null || result.rCode != "0000" || string.IsNullOrWhiteSpace(result.maskName))
            {
                var reason = result is null ? "回應無法解析" : $"{result.rCode} {result.rCodeDesc}";
                return (null, $"查無執票人遮罩戶名（{reason}）。");
            }

            return (result.maskName, $"執票人遮罩戶名：{result.maskName}");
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

    // ----------------------------------------------------------------------------------------------
    // Step 2: EndorseCheck.
    // ----------------------------------------------------------------------------------------------

    private async void SendButton_Click(object sender, RoutedEventArgs e) => await SendAsync();

    private async Task SendAsync()
    {
        if (string.IsNullOrWhiteSpace(_pkcs7Base64))
        {
            ResponseText.Text = "請先完成上方「取得 Base64 並選擇憑證簽章」步驟，取得 pkcs7Base64 後再送出背書轉讓。";
            return;
        }
        if (_userUnsignedData is null)
        {
            ResponseText.Text = "此票據沒有可用的 userUnsignedData（無需簽章欄位），無法送出背書轉讓。";
            return;
        }

        // memoList（補充記載資訊）為選填欄位，但 [StringLength(235, MinimumLength = 1)] 不允許空字串
        // （長度 0）- 只接受 null 或非空字串。票據既有 userUnsignedData.memoList 可能是舊資料存成的 ""
        // （在 InGoingController.cs/OutGoingController.cs 補上 `memoList ??= " "` 這個修正之前存入
        // 的），原樣複製重送會被 EndorseCheck 的 ModelState 驗證拒絕（400："must be a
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

        // TransData.userUnsignedData.checkInfo.maskName must reflect the NEW endorsee (the person
        // this check is being transferred to), not whatever maskName the row's EXISTING
        // userUnsignedData already carried (the previous holder's, or blank) - _userUnsignedData was
        // only cloned from that existing data in the constructor and nothing else here ever touched
        // this field, so without this it would silently resubmit the stale value. Refresh it via the
        // same SendEnquery (API 8.0) lookup NIBankECheckPane.LookupPayeeMaskedNameAsync uses for Issue
        // Check's Client Sign panel, keyed on this window's own Endorsee*Box fields. Best-effort: on a
        // miss, leave whatever value was already there rather than blocking the send (this window has
        // no manual maskName entry field to fall back to).
        var (endorseeMaskName, maskNameDisplayLine) = await LookupEndorseeMaskedNameAsync();
        if (endorseeMaskName is not null && _userUnsignedData.checkInfo != null)
        {
            _userUnsignedData.checkInfo.maskName = endorseeMaskName;
        }
        else
        {
            SignStatusText.Text = maskNameDisplayLine;
        }

        var transData = new Map.TransData<UserUnsignedData>
        {
            userUnsignedData = _userUnsignedData,
            endorserSignedSignature = _pkcs7Base64,
        };

        SendButton.IsEnabled = false;
        ResponseText.Text = "傳送中...";
        try
        {
            using var response = await _client.PostAsJsonAsync("api/InGoing/EndorseCheck", transData);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ResponseText.Text = $"背書轉讓失敗（HTTP {(int)response.StatusCode}）：\n{rawBody}";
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
