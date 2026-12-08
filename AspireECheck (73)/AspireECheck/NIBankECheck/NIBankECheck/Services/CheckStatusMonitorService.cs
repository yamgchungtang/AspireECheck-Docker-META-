using AutoMapper;
using Azure;
using ECheck.Models.API03;
using ECheck.Models.API06;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIBankECheck.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.OutputModels;
using NLog;
using System;
using System.ComponentModel.Design;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telerik.SvgIcons;
using Telerik.Windows.Documents.Spreadsheet.Expressions.Functions;
using Map = NIECheckCommon.Models.ECheckModelsG.MapEx;
/// <summary>
/// 支票狀態監控服務
/// 功能：讀取 checkDBEx，等待 30 秒後檢查 checkStatus，
/// 若以「等待確認」結尾則發送 API 3.0 請求
/// 
/// ❌ 修正前：依賴 InGoingController（違反分層架構）
/// ✅ 修正後：純 Service 層設計，無 Controller 依賴
/// </summary>
public class CheckStatusMonitorService
{
    private readonly Identity_DbContext _context;
    private readonly Identity_DbContextOut _contextOut;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly Logger _logger = LogManager.GetCurrentClassLogger();
    private readonly ISignedDataHelper _helper;
    private readonly ISeqNoGenerator _seqNoGenerator;
    private readonly IMapper _mapper;
    private readonly INIDictionaryService _dictionaryService;

    public CheckStatusMonitorService(
        Identity_DbContext context,
        Identity_DbContextOut contextOut,
        ISignedDataHelper helper,
        ISeqNoGenerator seqNoGenerator,
        IMapper mapper,
        INIDictionaryService dictionaryService,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _contextOut = contextOut;
        _helper = helper;
        _seqNoGenerator = seqNoGenerator;
        _mapper = mapper;
        _dictionaryService = dictionaryService;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// P4 sweep ("電子支票OpenAPI介接規格說明書銀行版" 肆-二-(一)-1-D「P4發生及解除」): finds every
    /// CheckDBEx record still sitting in a "...等待確認" status whose 30-second wait for P3 (the
    /// platform's HTTP Request 3 result notification) has elapsed, and sends a P4 query (HTTP Request 4 /
    /// QryTxResult) for each. Called on a recurring schedule by PendingConfirmationScheduler
    /// (Common/PendingConfirmationScheduler.cs) rather than a per-request Task.Delay: a per-request delayed
    /// task doesn't survive an app restart mid-wait and only ever checks once, whereas this sweep runs
    /// independently of any particular request and keeps re-querying every tick until the record resolves
    /// (checkStatus stops ending in "等待確認") - matching the spec's "應定時發送HTTP Request 4...直到取得
    /// 交易結果" (send Request 4 periodically...until the result is obtained).
    /// </summary>
    public async Task SweepPendingConfirmationsAsync(CancellationToken ct = default)
    {
        const string WAITING_CONFIRM = "等待確認";
        var cutoff = DateTimeOffset.UtcNow.AddSeconds(-30);

        List<CheckDBEx> pending;
        try
        {
            pending = await _context.CheckDBExs
                .Where(c => c.checkStatus != null
                    && c.checkStatus.EndsWith(WAITING_CONFIRM)
                    && c.p3PendingSince != null
                    && c.p3PendingSince <= cutoff
                    && (c.lastP4QueryAt == null || c.lastP4QueryAt <= cutoff))
                .ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.Error($"P4 sweep: failed to query pending confirmations: {ex.Message}");
            return;
        }

        if (pending.Count == 0)
            return;

        _logger.Info($"P4 sweep: {pending.Count} record(s) past their 30s P3 window, querying platform for each.");

        foreach (var record in pending)
        {
            if (ct.IsCancellationRequested)
                return;

            try
            {
                // Record the attempt before sending, so a slow/failing query doesn't cause this record to
                // be re-picked-up (and re-queried) again on the very next sweep tick.
                record.lastP4QueryAt = DateTimeOffset.UtcNow;
                await _context.SaveChangesAsync(ct);

                var userUnsignedData0 = new ECheck.Models.API03.UserUnsignedData
                {
                    orgSeqNo = record.orgSeqNo,
                    orgSourceID = record.orgSourceID,
                    orgTxDateTime = record.orgTxDateTime,
                };

                // The bankUrl parameter is accepted by SendQryTxResultAsync for API-shape consistency but
                // not actually used internally - it re-derives the platform's URL itself from BankInfoDB.
                await SendQryTxResultAsync(record, string.Empty, userUnsignedData0, ct);
            }
            catch (Exception ex)
            {
                _logger.Error($"P4 sweep: query failed for checkNo={record.checkNo}: {ex.Message}");
                // Continue with the rest of the batch - one bad record shouldn't block the others, and
                // this record will simply be picked up again on a later sweep tick.
            }
        }
    }

    /// <summary>
    /// PendingIssuance 逾期掃描 - 找出所有仍在 AwaitingSignatures 狀態、且已超過
    /// ExpiresAt 的 PendingIssuanceDB，將其 Status 標記為 Expired，並補上一筆 "Expired"
    /// 稽核事件 - 與 OutGoingController.SubmitSignature 內建的 lazy 逾期檢查（呼叫端剛好
    /// 在逾期後才送出簽名時觸發）採用完全相同的欄位異動，差別只在於這裡是
    /// 主動、定期掃描，不必等到有人呼叫 SubmitSignature 才會被發現／標記。
    /// 使用 Identity_DbContextOut（而非這個 Service 其他方法使用的 Identity_DbContext），
    /// 因為 PendingIssuanceDB 屬於前者。
    /// </summary>
    public async Task SweepExpiredPendingIssuancesAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        List<PendingIssuanceDB> expiring;
        try
        {
            expiring = await _contextOut.PendingIssuanceDBs
                .Include(p => p.listPendingIssuanceEventDB)
                .Where(p => p.Status == PendingIssuanceStatus.AwaitingSignatures && p.ExpiresAt < now)
                .ToListAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.Error($"PendingIssuance 逾期掃描：查詢失敗: {ex.Message}");
            return;
        }

        if (expiring.Count == 0)
            return;

        _logger.Info($"PendingIssuance 逾期掃描：{expiring.Count} 筆已逾期，標記為 Expired。");

        foreach (var pending in expiring)
        {
            if (ct.IsCancellationRequested)
                return;

            pending.Status = PendingIssuanceStatus.Expired;
            pending.listPendingIssuanceEventDB.Add(new PendingIssuanceEventDB
            {
                At = now,
                Action = "Expired",
            });
        }

        try
        {
            await _contextOut.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.Error($"PendingIssuance 逾期掃描：SaveChangesAsync 失敗: {ex.Message}");
        }
    }

    /// <summary>
    /// ✅ 修正：發送 API 3.0 查詢交易結果請求 (Request 4 - QryTxResult)
    /// 
    /// 業務流程：
    /// - Response 2：銀行回復成功
    /// - 等待 30 秒
    /// - 若未收到 Request 3（平台確認），則發送 Request 4（查詢交易結果）
    /// </summary>
    private async Task SendQryTxResultAsync(
        CheckDBEx checkDBEx,
        string bankUrl,
        ECheck.Models.API03.UserUnsignedData userUnsignedData0,
        CancellationToken ct = default)
    {
        try
        {
            // 構建 API 3.0 查詢交易結果 (QryTxResult) 請求
            QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>  request 
                = new QryTxResultRequest<ECheck.Models.API03.UserUnsignedData>
            {
                destID = "9990000",                      // 本行代號
                sourceID = checkDBEx.getPayeeBankCod(),            // 付款行代號
                seqNo = await _seqNoGenerator.GenerateAsync(),
                txDateTime = DateTime.Now.ToString("yyyyMMddHHmmss"),
              
            };
            request.TransData = new();
            request.TransData.userUnsignedData = new();

            request.TransData.userUnsignedData.orgSeqNo = userUnsignedData0.orgSeqNo;
            request.TransData.userUnsignedData.orgSourceID = userUnsignedData0.orgSourceID;
            request.TransData.userUnsignedData.orgTxDateTime = userUnsignedData0.orgTxDateTime;
            request.TransData.userUnsignedData.comment = userUnsignedData0.comment;

            {
                QryTxResultResponse qryTxResultResponse = new();
                    //CreateResponseFromRequest<QryTxResultResponse>(request,
                    //   /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
                try
                {
                    
                    // 取得目標銀行 URL（若有）
                    var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                    string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                    if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                        fullUrlOrRelativePath = "https://localhost:7321";

                    fullUrlOrRelativePath += "/ECHECK_API/V1/inquiry/qryTxResult";


                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        // TPayload must be the raw unsigned-data type, not QryTxResultRequest<...> itself -
                        // see the matching fix/comment on OutGoingController's SendEnquery1 (API08) for why
                        // this wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload"
                        // expect a doubly-wrapped Request<QryTxResultRequest<UserUnsignedData>> that `request`
                        // could never satisfy (CS1503).
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API03.UserUnsignedData, Identity_DbContext, QryTxResultResponse>
                                (
                                fullUrlOrRelativePath,
                                _context,
                                request/*unsignedDataPayload7_1*/,
                                userSignedSignature: null,
                                endrserSignature: null,
                                maxAttempts: 1,
                                ct: /*CancellationToken.None*/cts.Token);

                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is QryTxResultResponse createdData0)
                        {
                            qryTxResultResponse = createdData0;

                        }
                        else if (outgoingResult.Result is OkObjectResult ok && ok.Value is QryTxResultResponse okData)
                        {
                            qryTxResultResponse = okData;
                        }
                        else if (outgoingResult.Value is QryTxResultResponse directData)
                        {
                            qryTxResultResponse = directData;
                        }
                        else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is QryTxResultResponse badData)
                        {
                            // 失敗：400
                            var error = bad.Value;
                            qryTxResultResponse.rCode = badData.rCode;
                            qryTxResultResponse.rCodeDesc = badData.rCodeDesc;
                            return /*BadRequest(qryTxResultResponse)*/;
                        }
                        else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                        {
                            // 其他 2xx 成功碼
                            var data = obj.Value;
                        }
                        else
                        {
                            // 其他失敗情況（404/500...）
                            // 失敗：400
                            //var error = bad.Value;
                            qryTxResultResponse.rCode = "A306";
                            qryTxResultResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                            return /*BadRequest(qryTxResultResponse)*/;
                        }
                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is BadRequestObjectResult badReq)
                        {
                            qryTxResultResponse.rCode = "0176";
                            qryTxResultResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0176");
                            return /*BadRequest(qryTxResultResponse)*/;
                        }
                        await UpdateCheckStatusAsync(checkDBEx, ct);
                        return /*Ok(qryTxResultResponse)*/;
                    }
                    else
                    {
                        qryTxResultResponse.rCode = "0136";
                        qryTxResultResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0136");
                        return /*BadRequest(qryTxResultResponse)*/;
                    }

                }
                catch (Exception ex)
                {
                    qryTxResultResponse.rCode = "0131";
                    qryTxResultResponse.rCodeDesc = "System Error: " + ex.Message;
                    return /*BadRequest(qryTxResultResponse)*/;
                }
            }

        }
        catch (HttpRequestException httpEx)
        {
            _logger.Error($"HTTP 請求異常 [{checkDBEx.checkNo}]: {httpEx.Message}");
        }
        catch (Exception ex)
        {
            _logger.Error($"發送 API 3.0 查詢請求失敗: {ex.Message}\n{ex.StackTrace}");
        }
    }


    private async Task<ChgECheckClrDResponse> SendPresentCheckAsync(
       CheckDBEx checkDBEx,
       string bankUrl,
       ECheck.Models.API06.UserUnsignedData userUnsignedData0,
       CancellationToken ct = default)
    {
        ChgECheckClrDResponse chgECheckClrDResponse = new();
        try
        {
            // 構建 API 3.0 查詢交易結果 (QryTxResult) 請求
            ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData> request
                = new ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData>
                {
                    destID = "9990000",                      // 本行代號
                    sourceID = checkDBEx.getPayeeBankCod(),            // 付款行代號
                    seqNo = await _seqNoGenerator.GenerateAsync(),
                    txDateTime = DateTime.Now.ToString("yyyyMMddHHmmss"),

                };
            request.TransData = new();
            request.TransData.userUnsignedData = userUnsignedData0;
            {
                
                //CreateResponseFromRequest<QryTxResultResponse>(request,
                //   /*string rCode =*/ "0000", /*string rCodeDesc =*/ "Success");
                try
                {

                    // 取得目標銀行 URL（若有）
                    var bank = await _context.Set<BankInfoDB>().FirstOrDefaultAsync(b => b.Code == request.destID);
                    string fullUrlOrRelativePath = bank?.WebIP ?? string.Empty;

                    if (string.IsNullOrEmpty(fullUrlOrRelativePath))
                        fullUrlOrRelativePath = "https://localhost:7321";

                    fullUrlOrRelativePath += "/ECHECK_API/V1/apply/chgECheckClrD";


                    // 若找得到 URL，呼叫外送 helper 並 await 結果（非同步，檢查回傳狀態）
                    if (!string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                    {

                        // TPayload must be the raw unsigned-data type, not ChgECheckClrDRequest<...> itself -
                        // see the matching fix/comment on OutGoingController's SendEnquery1 (API08) for why
                        // this wrapper-typed TPayload made SendPayloadXXSave1Async's "Request<T> overload"
                        // expect a doubly-wrapped Request<ChgECheckClrDRequest<UserUnsignedData>> that
                        // `request` could never satisfy (CS1503).
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        var outgoingResult = await _helper.SendPayloadXXSave1Async<ECheck.Models.API06.UserUnsignedData, Identity_DbContext, ChgECheckClrDResponse>
                                (
                                fullUrlOrRelativePath,
                                _context,
                                request/*unsignedDataPayload7_1*/,
                                userSignedSignature: null,
                                endrserSignature: null,
                                maxAttempts: 1,
                                ct: /*CancellationToken.None*/cts.Token);

                        // 若外送失敗 (BadRequest 或其它)，可選擇記錄或回傳警告；此處僅記 log 沒中斷後續流程
                        if (outgoingResult.Result is CreatedAtActionResult created0 && created0.Value is ChgECheckClrDResponse createdData0)
                        {
                            chgECheckClrDResponse = createdData0;

                        }
                        else if (outgoingResult.Result is OkObjectResult ok && ok.Value is ChgECheckClrDResponse okData)
                        {
                            chgECheckClrDResponse = okData;
                        }
                        else if (outgoingResult.Value is ChgECheckClrDResponse directData)
                        {
                            chgECheckClrDResponse = directData;
                        }
                        else if (outgoingResult.Result is BadRequestObjectResult bad && bad.Value is ChgECheckClrDResponse badData)
                        {
                            // 失敗：400
                            var error = bad.Value;
                            chgECheckClrDResponse.rCode = badData.rCode;
                            chgECheckClrDResponse.rCodeDesc = badData.rCodeDesc;
                            return chgECheckClrDResponse;
                        }
                        else if (outgoingResult.Result is ObjectResult obj && obj.StatusCode is >= 200 and < 300)
                        {
                            // 其他 2xx 成功碼
                            var data = obj.Value;
                        }
                        else
                        {
                            // 其他失敗情況（404/500...）
                            // 失敗：400
                            //var error = bad.Value;
                            chgECheckClrDResponse.rCode = "A306";
                            chgECheckClrDResponse.rCodeDesc = "交易收受單位回應訊息錯誤";
                            return chgECheckClrDResponse;
                        }
                        await UpdateCheckStatusAsync(checkDBEx, ct);
                        return chgECheckClrDResponse;
                    }
                    else
                    {
                        chgECheckClrDResponse.rCode = "0136";
                        chgECheckClrDResponse.rCodeDesc = TransactionStatusCodes.GetDescription("0136");
                        return chgECheckClrDResponse;
                    }

                }
                catch (Exception ex)
                {
                    chgECheckClrDResponse.rCode = "0131";
                    chgECheckClrDResponse.rCodeDesc = "System Error: " + ex.Message;
                    return chgECheckClrDResponse;
                }
            }

        }
        catch (Exception ex)
        {
            _logger.Error($"發送 API 3.0 查詢請求失敗: {ex.Message}\n{ex.StackTrace}");
            chgECheckClrDResponse.rCode = "0131";
            chgECheckClrDResponse.rCodeDesc = "System Error: " + ex.Message;
            return chgECheckClrDResponse;
        }
    }
   

    /// <summary>
    /// 更新 checkStatus 狀態
    /// </summary>
    private async Task UpdateCheckStatusAsync(
        CheckDBEx checkDBEx,
        CancellationToken ct = default)
    {
        try
        {
            var record = await _context.CheckDBExs
                .FirstOrDefaultAsync(c =>
                    c.checkNo == checkDBEx.checkNo
                    && c.payingBkCod == checkDBEx.payingBkCod
                    && c.checkD == checkDBEx.checkD,
                cancellationToken: ct);

            var detailedRecord = await GetCheckDBEx(record.Id); 

            if (detailedRecord != null)
            {
                const string suffix = "等待確認";

                if (record.checkStatus.EndsWith(suffix))
                {
                    record.checkStatus = detailedRecord.checkStatus[..^suffix.Length];
                    record.bizDate = DateTimeOffset.Now.ToString("yyyyMMdd");
                    // Resolved via a successful P4 query - stop the P4 sweep from picking this record up again.
                    record.p3PendingSince = null;
                    record.lastP4QueryAt = null;
                }
                await _context.SaveChangesAsync(ct);
                _logger.Info($"checkStatus 已更新為: {detailedRecord.checkStatus}");


                var autoPresentResult = await GetAutoPresent(detailedRecord.getPayeeBankCod(), detailedRecord.getPayeeAccount());
                if (autoPresentResult != null && autoPresentResult.errorCode == "0" && autoPresentResult.message == "true")
                {
                    ECheck.Models.API06.UserUnsignedData userUnsignedData1 = _mapper.Map<ECheck.Models.API06.UserUnsignedData>(detailedRecord);
                    userUnsignedData1.prsnClrgD = DateTime.Now.ToString("yyyyMMdd");
                    var response = await SendPresentCheckAsync(detailedRecord, "", userUnsignedData1, ct);
                }

                // event fire
            }
        }
        catch (Exception ex)
        {
            _logger.Error($"更新 checkStatus 失敗: {ex.Message}");
        }
    }

    /// <summary>
    /// 生成 7 位數交易序號
    /// </summary>
    private string GenerateSeqNo()
    {
        return DateTime.Now.Ticks.ToString().Substring(0, 7);
    }

    public async Task<Result_Model> GetAutoPresent(string PayeeBKCod, string PayeeAccount)
    {
        var res = await _dictionaryService.HGET("AutoPresent", $"{PayeeBKCod}_{PayeeAccount.TrimStart('0')}");

        Result_Model result = new();

        if (res == null)
        {
            result.errorCode = "1";
            result.message = "未找到指定收款人帳戶的設定。.";
        }
        else if (res == "true")
        {
            result.errorCode = "0";
            result.message = "true";
        }
        else
        {
            result.errorCode = "0";
            result.message = "false";
        }
        return result;
    }
    public async Task<Map.CheckDBEx> GetCheckDBEx(long id)
    {

        // 在 GetCheckDBEx(long id) 方法中：

        var checkDBEx = await _context.CheckDBExs

            // ── userUnsignedData ──────────────────────────────────────────
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.checkInfo)
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.bonds)
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.bankCheck)
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.proofs)
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.endorsement!)
                    .ThenInclude(e => e.endorserInfo)
            .Include(x => x.userUnsignedData)
                .ThenInclude(u => u.endorsement!)
                    .ThenInclude(e => e.endorseeInfo)

            // ── userSignedInfo ────────────────────────────────────────────
            .Include(x => x.userSignedInfo)
                .ThenInclude(u => u.signedPayload)
                    .ThenInclude(p => p.checkBaseInfo)
            .Include(x => x.userSignedInfo)
                .ThenInclude(u => u.signedPayload)
                    .ThenInclude(p => p.payeeInfo)

            // ── endorseSignedInfo ─────────────────────────────────────────
            .Include(x => x.endorseSignedInfo)
                .ThenInclude(u => u.signedPayload)
                    .ThenInclude(p => p.checkBaseInfo)
            .Include(x => x.endorseSignedInfo)
                .ThenInclude(u => u.signedPayload)
                    .ThenInclude(p => p.endorserInfo)
            .Include(x => x.endorseSignedInfo)
                .ThenInclude(u => u.signedPayload)
                    .ThenInclude(p => p.endorseeInfo)

            // ── depositCheckInfo ──────────────────────────────────────────
            .Include(x => x.depositCheckInfo)
                .ThenInclude(u => u.checkBaseInfo)
            .Include(x => x.depositCheckInfo)
                .ThenInclude(u => u.holderInfo)

            // ── returnCheckInfo ───────────────────────────────────────────
            .Include(x => x.returnCheckInfo)
                .ThenInclude(u => u.checkBaseInfo)
            .Include(x => x.returnCheckInfo)
                .ThenInclude(u => u.returnInfo)

            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (checkDBEx == null)
            return null;

        return checkDBEx;

    }

}
