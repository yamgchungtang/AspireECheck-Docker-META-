using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ApiTestClient.Models;

/// <summary>
/// Wraps NIECheckCommon.Models.UnsignedData8DB for the "UnsignedData8DB CRUD" panel's results grid
/// (NIBankECheckPane.xaml), adding a lazily-parsed view of the row's own <c>content</c> field - the raw
/// text downloaded from SFTP in NIBankECheck's InGoingController.ConfirmPresent01 (API 9.0, 提示通知),
/// which *is* the 提出交換票據資料檔 named in the feature request: one
/// <see cref="NIECheckCommon.shared.PresentFTPRecord"/> line per presented check, followed by one
/// <see cref="NIECheckCommon.shared.PresentFTPLastRecord"/> trailer line with the batch's declared total
/// count/amount (see NIECheckCommon.Models.ExchangeModels.cs). This mirrors the same fixed-width record
/// shapes NIECheck's own IssueController.ConfirmPresent01 (~line 6131) parses for the equivalent 10.0
/// API file, but is a little more defensive about the trailer line: that existing server-side code only
/// ever calls FixedWidthSerializer.DeserializeList&lt;PresentFTPRecord&gt;(fileContent, allowIncompleteLast:
/// false) and leaves the trailer as a literal "to do" ("最後一筆是總計，若需要也可以處理") rather than
/// decoding it as PresentFTPLastRecord. Here the trailer line is parsed separately with its own record
/// width (recordWidth=23 for PresentFTPLastRecord, including its own embedded "EOF" field - see
/// EnsureParsed's own comment, 2026-10-22 - vs. 52 for PresentFTPRecord (checkNo is 7 bytes, settled
/// 2026-10-22 by decoding a real 3-record batch field-by-field - see BuildPrsnClrgConfFileContent's
/// own comment for the full decode) - DeserializeList can't mix
/// the two per line), and a bad line is reported individually rather than blanking the whole detail view.
/// Each decoded <see cref="NIECheckCommon.shared.PresentFTPRecord"/> is then mapped (field-by-field, not
/// via AutoMapper - ApiTestClient has no IMapper of its own, same convention as RedepositWindow.xaml.cs
/// etc.) into a <see cref="NIECheckCommon.shared.PresentFTPRecordToPay"/> before being exposed as
/// <see cref="PresentRecords"/>, per the feature request to show that richer type in the detail grid
/// instead of the plain record. PresentFTPRecordToPay only adds one field over PresentFTPRecord - result
/// (交換結果) - and the raw content downloaded here (the bank's own 提出交換票據資料檔) has no such field
/// in it at all, so every mapped record's result is initialized to the literal "ok" (matching
/// AutoMapperProfile.cs's own server-side mapping for the same pair of types, 2026-10-22) rather than
/// being left null, so the detail grid's 交換結果 column reads as not-yet-failed by default.
/// </summary>
public class UnsignedData8DBRow : NIECheckCommon.Models.UnsignedData8DB
{
    private bool _parsed;
    private List<NIECheckCommon.shared.PresentFTPRecordToPay>? _presentRecords;
    private List<string>? _recordParseErrors;
    private NIECheckCommon.shared.PresentFTPLastRecord? _lastRecord;
    private string? _lastRecordParseError;

    public bool HasContent => !string.IsNullOrWhiteSpace(content);

    public bool NoContent => !HasContent;

    /// <summary>Every line of <c>content</c> except the last, each parsed as one presented check
    /// (PresentFTPRecord) and then mapped into a PresentFTPRecordToPay (see the class-level doc comment
    /// for why) - this is what the detail template's nested grid binds to.</summary>
    public List<NIECheckCommon.shared.PresentFTPRecordToPay> PresentRecords { get { EnsureParsed(); return _presentRecords!; } }

    public List<string> RecordParseErrors { get { EnsureParsed(); return _recordParseErrors!; } }

    public bool HasRecordParseErrors => RecordParseErrors.Count > 0;

    public string RecordParseErrorsText => string.Join("\n", RecordParseErrors);

    /// <summary>The last line of <c>content</c>, parsed as the batch's totalN/totalAmt trailer record -
    /// null if there's no content, or if that line couldn't be parsed as PresentFTPLastRecord (see
    /// LastRecordParseError).</summary>
    public NIECheckCommon.shared.PresentFTPLastRecord? LastRecord { get { EnsureParsed(); return _lastRecord; } }

    public string? LastRecordParseError { get { EnsureParsed(); return _lastRecordParseError; } }

    public bool HasLastRecord => LastRecord != null;

    public string LastRecordSummaryText => LastRecord is { } r
        ? $"合計筆數：{r.totalN}　合計金額：{r.totalAmt}"
        : (LastRecordParseError ?? "(無合計列)");

    public int PresentRecordCount => PresentRecords.Count;

    private void EnsureParsed()
    {
        if (_parsed) return;
        _parsed = true;
        _presentRecords = new List<NIECheckCommon.shared.PresentFTPRecordToPay>();
        _recordParseErrors = new List<string>();
        _lastRecord = null;
        _lastRecordParseError = null;

        if (string.IsNullOrWhiteSpace(content)) return;

        // NIECheck's own producer of this file (IssueController.ConfirmPresent01, ~line 5398/5640)
        // builds it with a plain StringBuilder: sb.Append(strPresentFTPRecord) once per presented
        // check, then sb.Append(serialized PresentFTPLastRecord) exactly once at the end - there is
        // NO separator of any kind (no "\r\n", no "\n") between records. The whole file is one
        // continuous fixed-width character stream: N present-check records (width 52 each - see
        // BuildPrsnClrgConfFileContent's checkNo-width comment for why this is 52, not 54) followed
        // by exactly one trailer record (width 20) - see 附錄二之提出交換票據資料檔 format in
        // ExchangeModels.cs. An earlier version of this method assumed one PresentFTPRecord per text
        // line (content.Split on "\r\n"/"\n"); for real downloaded content, which has no line breaks
        // at all, that treated the entire file as a single "line" - the per-line loop (i < lines.Count
        // - 1 = i < 0) never ran, so PresentRecords stayed empty, and the trailer was parsed from just
        // the first 20 characters of the whole file (silently wrong, not thrown, because
        // FixedWidthSerializer.Deserialize tolerates/ignores trailing extra characters rather than
        // throwing) - exactly the "detail grid shows only the column header, content not decoded
        // right" symptom this version fixes. Any stray CR/LF (e.g. from a transport or editor) is
        // stripped before chunking, so this also still works if a file happens to have line breaks.
        // IssueControllerFtpHelpers.UploadStringToSftpAsync (NIECheckCommon/Common/FtpHelpers.cs) -
        // what NIECheck actually calls to put this file on the SFTP server (see
        // ConfirmPresent01/API 9.0) - used to always append exactly one trailing 0x1A (Ctrl+Z), a
        // legacy EOF marker byte. Content already sitting in the DB from before that convention
        // changed still ends in that 0x1A byte, so it is stripped here (TrimEnd), same as before.
        //
        // PresentFTPLastRecord (NIECheckCommon/Models/ExchangeModels.cs) has THREE fields - totalN
        // (6 chars), totalAmt (14 chars), eof (3 chars, literal "EOF") - so its real fixed-width
        // shape is 23 characters, not 20, and the trailer IssueController actually writes onto the
        // file (FixedWidthSerializerLeftPad.Serialize<PresentFTPLastRecord>, which serializes every
        // [StringLength] property on the type) already IS that full 23-character
        // "...<totalN><totalAmt>EOF". An earlier version of this method didn't know that: it assumed
        // PresentFTPLastRecord was only the 20-character totalN+totalAmt, with "EOF" being purely an
        // outer marker the FTP layer bolts on separately, so it manually stripped a trailing literal
        // "EOF" *and* used GetRecordWidth<PresentFTPLastRecord>() (23, eof field included) as the
        // trailer width below - subtracting the 3-character "EOF" twice over. That double
        // subtraction is exactly what produced a real "內容長度...不是...54 的整數倍" report (2026-10-21,
        // back when PresentFTPRecord's width was still 54 - checkNo has since been settled at 7 bytes,
        // making the current per-record width 52 - see BuildPrsnClrgConfFileContent's checkNo-width
        // comment; the double-subtraction bug described here, and its fix, are unaffected by that
        // later, unrelated width correction):
        // a genuine 3-record batch (3*54 + 23 = 185 characters after only the 0x1A trim) was first
        // shrunk to 182 by the manual "EOF" strip, then had a further 23 (not 20) taken off for the
        // trailer below, landing on 159 instead of the correct 162 = 3*54 - eating 3 real bytes out
        // of the last present record and garbling both it and the totalN/totalAmt read back from the
        // wrong offset. Not stripping "EOF" separately - letting GetRecordWidth<PresentFTPLastRecord>
        // (23) be the only thing that accounts for it - fixes this: FixedWidthSerializer.
        // Deserialize<PresentFTPLastRecord> below decodes totalN/totalAmt/eof from those 23
        // characters in a single pass, the same way the server wrote them.
        var cleaned = content.Replace("\r", "").Replace("\n", "").TrimEnd('\x1A');
        if (cleaned.Length == 0) return;

        int presentWidth = GetRecordWidth<NIECheckCommon.shared.PresentFTPRecord>();
        int lastWidth = GetRecordWidth<NIECheckCommon.shared.PresentFTPLastRecord>();

        if (cleaned.Length < lastWidth)
        {
            _lastRecordParseError = $"合計列解析失敗：內容長度 {cleaned.Length} 小於合計列寬度 {lastWidth}。";
            return;
        }

        int presentPortionLength = cleaned.Length - lastWidth;
        if (presentPortionLength % presentWidth != 0)
        {
            _recordParseErrors.Add(
                $"內容長度（扣除合計列 {lastWidth} 字元後）為 {presentPortionLength}，不是單筆提出交換票據記錄寬度 {presentWidth} 的整數倍，可能是內容截斷或格式不符。");
        }
        else
        {
            int fullRecords = presentPortionLength / presentWidth;
            for (int i = 0; i < fullRecords; i++)
            {
                var seg = cleaned.Substring(i * presentWidth, presentWidth);
                try
                {
                    var decoded = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PresentFTPRecord>(seg);
                    // Defensive check (2026-10-22): checkNo is now 7 digits (see BuildPrsnClrgConfFileContent's
                    // own comment for the full decode evidence), but content downloaded before the
                    // 2026-10-22 server-side AutoMapperProfile.cs fix (CreateMap<CheckInfoDB, PresentFTPRecord>
                    // etc. previously had no ForMember for checkNo, so the serializer's default "keep the
                    // leftmost N characters" truncation kept the 2-letter track-code prefix and dropped the
                    // real trailing digits) may still be sitting in the DB with a checkNo that looks like
                    // "AB00003" - 2 letters + 5 digits, still 7 characters wide so it decodes without error,
                    // but the value itself is corrupted and the 2 real digits it should have ended with are
                    // permanently gone; there is nothing here that can recover them. Flag it instead of
                    // silently carrying it forward into the "提出交換票據資料結果檔" this row's SendAPI10
                    // button will build from PresentRecords.
                    if (!System.Text.RegularExpressions.Regex.IsMatch(decoded.checkNo ?? string.Empty, @"^\d{7}$"))
                    {
                        _recordParseErrors.Add(
                            $"第 {i + 1} 筆的 checkNo（\"{decoded.checkNo}\"）不是純 7 位數字，可能是 2026-10-22 修正前產生的舊資料（曾誤將 2 碼英文字軌保留、丟掉真正的數字尾段），其真實票號後段已無法還原，請確認是否需要重新下載。");
                    }
                    _presentRecords.Add(ToPay(decoded));
                }
                catch (Exception ex)
                {
                    _recordParseErrors.Add($"第 {i + 1} 筆解析失敗：{ex.Message}");
                }
            }
        }

        var lastSeg = cleaned.Substring(cleaned.Length - lastWidth, lastWidth);
        try
        {
            _lastRecord = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PresentFTPLastRecord>(lastSeg);
        }
        catch (Exception ex)
        {
            _lastRecordParseError = $"合計列解析失敗：{ex.Message}";
        }
    }

    /// <summary>Sums the [StringLength] MaximumLength of every property on T to get its fixed-width
    /// record width - mirrors what FixedWidthSerializer.DeserializeList computes internally, but
    /// exposed here because this class needs to chunk a continuous stream containing two different
    /// record widths (PresentFTPRecord then PresentFTPLastRecord), which DeserializeList's own
    /// single-record-width assumption cannot do in one call.</summary>
    private static int GetRecordWidth<T>()
    {
        return typeof(T).GetProperties()
            .Select(p => p.GetCustomAttribute<StringLengthAttribute>())
            .Where(sl => sl != null)
            .Sum(sl => sl!.MaximumLength);
    }

    /// <summary>Maps a decoded PresentFTPRecord onto a PresentFTPRecordToPay, field by field (no
    /// AutoMapper here - ApiTestClient has none of its own; see e.g. RedepositWindow.xaml.cs for the same
    /// convention elsewhere in this project). NIECheckCommon.Common.AutoMapperProfile.cs has a
    /// server-side CreateMap&lt;PresentFTPRecord, PresentFTPRecordToPay&gt;() for the same pair of types -
    /// this is that same mapping, written out by hand since this project has no mapper to call. The only
    /// member PresentFTPRecordToPay adds over PresentFTPRecord is result (交換結果); there is nothing in
    /// the decoded fixed-width content to populate it from, so - matching that server-side map's own
    /// .ForMember(dest => dest.result, opt => opt.MapFrom(src => "ok")) (2026-10-22) - it is initialized
    /// to "ok" here too, rather than left null, so a freshly-decoded record reads as not-yet-failed by
    /// default.</summary>
    private static NIECheckCommon.shared.PresentFTPRecordToPay ToPay(NIECheckCommon.shared.PresentFTPRecord r)
    {
        return new NIECheckCommon.shared.PresentFTPRecordToPay
        {
            payingBkCod = r.payingBkCod,
            checkNo = r.checkNo,
            payeeBkCod = r.payeeBkCod,
            drwrAcctNo = r.drwrAcctNo,
            checkType = r.checkType,
            amt = r.amt,
            checkD = r.checkD,
            result = "ok",
        };
    }

    /// <summary>
    /// Builds the fixed-width content of a「提出交換票據資料結果檔」(V4 規格書 P.204「六、提出交換票據
    /// 資料結果檔」, FILE002) from a list of (possibly user-edited) PresentFTPRecordToPay - the "SendAPI10"
    /// button's own reply to the batch this row's content (PresentRecords) originally presented. One
    /// serialized record per presented check, with NO separator between them (same "one continuous
    /// fixed-width stream" convention as every other PresentFTPRecord-family file already handled
    /// elsewhere in this codebase - EnsureParsed above, and the server's own producer code in
    /// IssueController.cs), followed by exactly one trailer record.
    ///
    /// <para><strong>checkNo width (settled 2026-10-22, by decoding real data field-by-field)</strong>:
    /// this went back and forth twice before landing here. Page 204's own column table lists checkNo
    /// (支票號碼) as 7 bytes; PresentFTPRecord.checkNo's long-standing comment instead claimed 9
    /// ("前2位為英文字軌，後7位為數字" = 2 letters + 7 digits). It was changed to 7, then reverted back
    /// to 9 the same day on the strength of one data point (a downloaded batch whose length, after
    /// removing the trailer, happened to divide evenly by 54 but not by 52) - that reasoning turned out
    /// to be unreliable, because it didn't rule out the simpler explanation of stale data (rows already
    /// sitting in the DB, produced under the old, wrong 9-byte convention, now being re-parsed by
    /// updated code). The question was actually settled by decoding a real 3-record batch
    /// ("01004071AB00003...") field-by-field at both widths: at 7 bytes (52/record), every field comes
    /// out sane - checkType decodes to the literal "61" (the one documented valid value, 電子支票) and
    /// checkD decodes to three plausible, sequential dates (20261002/05/07); at 9 bytes (54/record), the
    /// same records decode to checkType "00" (not a documented value) and garbled checkD values like
    /// "26100201". That's conclusive: checkNo is 7 bytes, matching page 204, not 9. PresentFTPRecord.checkNo
    /// and PaidFTPRecord.checkNo are both <c>[StringLength(7, MinimumLength = 7)]</c> - see
    /// PresentFTPRecord.checkNo's own comment in ExchangeModels.cs for the full decode. Because
    /// IssueController.ConfirmPresent01 (NIECheck/NIECheck/Controllers/IssueController.cs ~行 6172-6183)
    /// deserializes incoming reply files via the same shared
    /// <c>FixedWidthSerializer.DeserializeList&lt;PresentFTPRecordToPay&gt;(fileContent, ...)</c> type (not
    /// a separately-declared width), and IssueController's own producer code likewise serializes via the
    /// same attribute-driven <c>FixedWidthSerializerLeftPad.Serialize&lt;PresentFTPRecord&gt;</c> (no
    /// hardcoded width anywhere), this builder and the server stay in sync automatically on whichever
    /// width the attribute declares - both now produce/expect 132-byte records (52 for PresentFTPRecord's
    /// own fields). <strong>Caveat</strong>: any "提出交換票據資料檔" content already stored in the DB
    /// from before this 2026-10-22 fix was produced under the old 9-byte convention and will no longer
    /// parse cleanly (same class of old-format-vs-new-code mismatch as the 0x1A/EOF trailer migration
    /// elsewhere in this file) - only newly-downloaded content is expected to parse correctly going
    /// forward.</para>
    ///
    /// <para><strong>Trailer</strong>: page 204's「檔案最後一筆資料」row (提出票據總張數(6) +
    /// 提出票據總金額(14) + EOF(3) = 23 bytes) is exactly the same shape as
    /// <see cref="NIECheckCommon.shared.PresentFTPLastRecord"/> (totalN+totalAmt+eof, also 23 bytes - see
    /// the 2026-10-22 "lastWidth 與手動 EOF 剝除衝突" fix above for the full history of that type's width),
    /// so it is reused here rather than declaring a separate near-duplicate type. totalN/totalAmt are
    /// pre-padded to their exact declared widths (6/14) with PadLeft(..., '0') before being handed to
    /// FixedWidthSerializerLeftPad.Serialize, for the same reason IssueController.cs's own trailer-building
    /// code does this (see the "NIECheck 端合計筆數/合計金額...被截斷" fix, 2026-10-21): totalN/totalAmt are
    /// plain <c>string</c> properties, so Serialize has no numeric type to PadLeft('0') for them itself -
    /// an over-width string gets silently truncated from the left instead, dropping the real digits and
    /// keeping only leading zeros. Pre-padding to exactly the declared width sidesteps that truncation
    /// path entirely, the same fix already applied server-side.</para>
    /// </summary>
    public static string BuildPrsnClrgConfFileContent(IReadOnlyList<NIECheckCommon.shared.PresentFTPRecordToPay> records)
    {
        var sb = new StringBuilder();
        long totalAmt = 0;
        foreach (var r in records)
        {
            // 2026-10-23 修正: 這裡原本也呼叫 FixedWidthSerializerLeftPad.Serialize<PresentFTPRecordToPay>
            // (跟 PresentFTPRecord/PresentFTPLastRecord 其他欄位一樣的雙重命名空間寫法，見下面 trailer
            // 那一段保留的註解)，但這個記錄型別裡只有 result（交換結果，[StringLength(80, MinimumLength=1)]，
            // 唯一一個非固定寬度的欄位，其餘 payingBkCod/checkNo/payeeBkCod/drwrAcctNo/checkType/amt/checkD
            // 全部是 MinimumLength==MaximumLength 的固定寬度，永遠不會真的觸發補位）真的會被補位到 80 碼。
            // FixedWidthSerializerLeftPad.Serialize 對字串欄位是 PadLeft（內容靠右、左邊補空白，例如
            // "ok" 補成 78 個空白加 "ok"），但不管是這裡讀回來顯示用的
            // UnsignedData8DBProcessedContentConverter.Decode，還是 NIECheck 端真正收這份檔案的
            // IssueController.ConfirmPresent01，兩邊解析時都是呼叫（沿用）base 的
            // FixedWidthSerializer.Deserialize，對字串欄位只做 TrimEnd()（只去掉尾端空白，不去掉開頭空白）-
            // 結果是 result 解出來的值前面會帶著一大段空白（例如 "                                                                          ok"），
            // 畫面上看起來整欄「空白」，這正是使用者回報「狀態欄位是空的」的根源，不是只有畫面顯示的問題，
            // 連 NIECheck 端 ConfirmPresent01 實際收到的 result 也會是同樣帶著開頭空白的值。改成呼叫
            // base 的 FixedWidthSerializer.Serialize（字串欄位 PadRight，內容靠左、尾端補空白，跟
            // Deserialize 的 TrimEnd() 一致）——因為其餘欄位全部固定寬度、原本就不會觸發補位，換成這個
            // serializer 不會改變它們序列化出來的位元組，只有 result 會從「補左空白」變成「補右空白」，
            // 跟兩邊的 Deserialize 邏輯一致。(FixedWidthSerializerLeftPad.Deserialize 其實也有同一個
            // 「複製貼上 TrimEnd() 沒有跟著改成 TrimStart()」的 bug，但目前整個程式庫完全沒有任何地方呼叫
            // 到它，屬於未使用的死碼，這次不去動它，只改這裡實際用到的呼叫點。)
            sb.Append(NIECheckCommon.Common.FixedWidthSerializer.Serialize<NIECheckCommon.shared.PresentFTPRecordToPay>(r));
            totalAmt += r.amt;
        }

        var trailer = new NIECheckCommon.shared.PresentFTPLastRecord
        {
            totalN = records.Count.ToString().PadLeft(6, '0'),
            totalAmt = totalAmt.ToString().PadLeft(14, '0'),
        };
        sb.Append(NIECheckCommon.Common.NIECheckCommon.Common.FixedWidthSerializerLeftPad.Serialize<NIECheckCommon.shared.PresentFTPLastRecord>(trailer));

        return sb.ToString();
    }
}
