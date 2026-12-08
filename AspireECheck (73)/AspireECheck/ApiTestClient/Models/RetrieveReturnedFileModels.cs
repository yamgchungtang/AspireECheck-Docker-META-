namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIBankECheck.Controllers.BuildRetrieveReturnedFileRequest (OutGoingController.cs) - the body
/// for POST api/OutGoing/BuildRetrieveReturnedFile. Sent by NIBankECheckPane.xaml.cs's
/// UD10AddProcessedButton_Click with the clicked UnsignedData10DBRow's own ReturnedDetailRecords (the
/// "退票" grid built up via PaidRecordReturnButton_Click/RetrieveReturnedCheckDetailRecordWindow).
/// DetailRecords uses the real NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord type directly
/// (not mirrored) since NIECheckCommon is already project-referenced by ApiTestClient and this is the
/// exact same type ReturnedDetailRecords already holds - no need for a second local copy.
/// </summary>
public class BuildRetrieveReturnedFileRequest
{
    /// <summary>提回行代號（7 碼）- 同時決定 SFTP 檔名（{PaidBkCod}_RET001）。</summary>
    public string PaidBkCod { get; set; } = string.Empty;

    /// <summary>控制首錄/尾錄的接收單位代號（RH-RORG / RT-RORG，9 碼）。見伺服端
    /// BuildRetrieveReturnedFileRequest.RhRorg 的欄位說明 - 這個方向（銀行 => 電子支票平台）下該填什麼代號
    /// 還待跟規格書核對，這裡先沿用 UD10AddProcessedButton_Click 原有的作法：本列 paidBkCod 補零至 9 碼的
    /// 佔位值（不是真正的代表行代號換算）。</summary>
    public string RhRorg { get; set; } = string.Empty;

    /// <summary>要寫入檔案的明細錄 - 即 UnsignedData10DBRow.ReturnedDetailRecords 當前內容。</summary>
    public List<NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord> DetailRecords { get; set; } = new();
}

/// <summary>
/// Mirrors NIBankECheck.Controllers.BuildRetrieveReturnedFileResponse (OutGoingController.cs).
/// </summary>
public class BuildRetrieveReturnedFileResponse
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string PaidInfoFTP { get; set; } = string.Empty;
    public string PaidInfoFile { get; set; } = string.Empty;
    public string PaidInfoFileTime { get; set; } = string.Empty;
    public string PaidInfoN { get; set; } = string.Empty;
    public string PaidInfoTotal { get; set; } = string.Empty;

    /// <summary>新增 (2026-10-27)：伺服端實際組出的檔案內容（控制首錄+全部明細錄+控制尾錄），只要組檔成功
    /// 就會有值，即使 SFTP 上傳本身失敗也一樣 - 呼叫端要把這個值當成「真的已經寫進 SFTP 的內容」來用之前，
    /// 仍須先檢查 Success。UD10AddProcessedButton_Click 現在改成先呼叫這個端點、成功後才把這個值存進
    /// UnsignedData10DBProcessed.content，不再是固定 null。</summary>
    public string? Content { get; set; }
}
