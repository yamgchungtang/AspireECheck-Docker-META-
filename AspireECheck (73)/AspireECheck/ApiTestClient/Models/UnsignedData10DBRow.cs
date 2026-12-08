using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace ApiTestClient.Models;

/// <summary>
/// Wraps NIECheckCommon.Models.UnsignedData10DB for the "UnsignedData10DB CRUD" panel's results grid
/// (NIBankECheckPane.xaml), adding a lazily-parsed view of the row's own <c>content</c> field - the raw
/// text downloaded from SFTP in NIBankECheck's OutGoingController (API 11.0, 提回通知), which is the
/// 「五、提回交換票據資料檔」named in V4 規格書 P.204: one <see cref="NIECheckCommon.shared.PaidFTPRecord"/>
/// line per paid-back check, followed by one <see cref="NIECheckCommon.shared.PaidFTPRecordLastRecord"/>
/// trailer line with the batch's declared total count/amount. This mirrors
/// <see cref="UnsignedData8DBRow"/>'s own EnsureParsed() for the parallel 提示 (presentment) direction,
/// with two structural differences in the 提回 (paid-back) direction's own record types that this class
/// has to account for instead of just mechanically substituting "8"→"10":
///
/// <para><strong>No "ToPay"-style result column exists for PaidFTPRecord.</strong> UnsignedData8DBRow
/// maps each decoded PresentFTPRecord onto a PresentFTPRecordToPay (adds a "result"/交換結果 field, used
/// by the UD8 panel's "SendAPI10" button to build a reply file). There is no equivalent subclass of
/// PaidFTPRecord in NIECheckCommon.Models.ExchangeModels.cs, and no backend endpoint exists yet to send a
/// confirmation for the paid-info direction (grep across InGoingController.cs / NIECheck's controllers
/// found only SendPrsnClrgConf, for 提示 only) - so <see cref="PaidRecords"/> exposes the decoded
/// PaidFTPRecord values directly, read-only, with no "SendAPI10"-equivalent button in the panel.</para>
///
/// <para><strong>PaidFTPRecord.amt has no [StringLength] attribute</strong> (unlike
/// PresentFTPRecord.amt, which is [StringLength(10, MinimumLength = 10)]) - see that property's own
/// declaration in ExchangeModels.cs. NIECheckCommon.Common.FixedWidthSerializer.Serialize/Deserialize
/// (and this class's own GetRecordWidth&lt;T&gt; below, which uses the same
/// "sum [StringLength].MaximumLength over every property" rule) both skip any property with no
/// [StringLength] attribute entirely - so amt is consistently excluded from both the computed record
/// width and the serialized/deserialized byte stream on both sides, and always reads back as the
/// property's default (0), never a real value, however the record is packed - decoding is still
/// self-consistent (width matches what the real server-side serializer would also produce for this
/// type), it just means this field can never carry real data until ExchangeModels.cs's PaidFTPRecord.amt
/// is given a [StringLength(10, MinimumLength = 10)] attribute like its 提示-direction counterpart. That
/// is a shared-model fix (NIECheckCommon, used by other consumers too), out of scope for this panel -
/// left as-is here, flagged for awareness rather than silently worked around.</para>
///
/// PaidFTPRecordLastRecord really is 20 bytes - totalN(6)+totalAmt(14), no embedded "EOF" field -
/// confirmed directly against the V4 spec PDF (page 203, 「五、提回交換票據資料檔」), which gives this
/// file's trailer only 2 rows, unlike its 提出-direction siblings (page 202/204), whose own trailers
/// explicitly add a third EOF(3) row. A same-day earlier fix wrongly added an eof field here after
/// seeing real downloaded content end in a literal "EOF" ("合計金額：00000060540EOF" plus a width-mismatch
/// error) - that content was wrong, not this type: IssueController.PaidOneBank0 (the method that builds
/// this file) was accidentally serializing the WRONG trailer type (PresentFTPLastRecord, which DOES
/// carry an eof="EOF" default) instead of PaidFTPRecordLastRecord, a separate bug now fixed in
/// IssueController.cs. With that server-side fix in place, newly-generated files have a clean 20-byte
/// trailer and need no "EOF" stripping logic here, same as before either fix.
/// </summary>
public class UnsignedData10DBRow : NIECheckCommon.Models.UnsignedData10DB
{
    private bool _parsed;
    private List<NIECheckCommon.shared.PaidFTPRecord>? _paidRecords;
    private List<string>? _recordParseErrors;
    private NIECheckCommon.shared.PaidFTPRecordLastRecord? _lastRecord;
    private string? _lastRecordParseError;

    public bool HasContent => !string.IsNullOrWhiteSpace(content);

    public bool NoContent => !HasContent;

    /// <summary>Every record of <c>content</c> except the trailer, decoded as one paid-back check
    /// (PaidFTPRecord) each - what the detail template's nested (read-only) grid binds to. There is no
    /// "ToPay"/result mapping step here - see the class-level doc comment for why.</summary>
    public List<NIECheckCommon.shared.PaidFTPRecord> PaidRecords { get { EnsureParsed(); return _paidRecords!; } }

    private List<PaidFTPRecordRow>? _paidRecordRows;

    /// <summary>UI-only wrapper view of <see cref="PaidRecords"/> for the RowDetailsTemplate's nested
    /// grid - adds a per-check "退票"/"取消退票" toggle button that the plain
    /// NIECheckCommon.shared.PaidFTPRecord (a shared model used by both client and server) has no room
    /// for and shouldn't be changed to carry, since it's a pure wire-format record (see this class's own
    /// doc comment re: FixedWidthSerializer). Each wrapper keeps an Owner back-reference to this row so
    /// the click handler (NIBankECheckPane.xaml.cs's PaidRecordReturnButton_Click) can reach
    /// <see cref="ReturnedDetailRecords"/> without walking the visual tree (RowDetailsTemplate puts the
    /// button several DataContext levels below the row itself).</summary>
    public List<PaidFTPRecordRow> PaidRecordRows
    {
        get
        {
            if (_paidRecordRows == null)
            {
                _paidRecordRows = PaidRecords.Select(r => new PaidFTPRecordRow(r, this)).ToList();
            }
            return _paidRecordRows;
        }
    }

    /// <summary>The "退票" grid shown above "提回處理歷史記錄" in the RowDetailsTemplate - one
    /// NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord per check the user has marked "退票" via
    /// RetrieveReturnedCheckDetailRecordWindow (see NIBankECheckPane.xaml.cs's
    /// PaidRecordReturnButton_Click). This is a client-only staging list, not sent to the server anywhere
    /// yet - 「八、提回退票電子資料檔」(V4 規格書 P.206-207, the file RetrieveReturnedCheckDetailRecord is
    /// the per-check detail line of) has no file-assembly/parsing/SFTP send-receive logic wired up on
    /// either side yet (only the three record-type models exist - see this project's own worklist). An
    /// ObservableCollection (rather than a plain List, like PaidRecordRows) so the WPF ItemsControl this
    /// binds to updates immediately on Add/Remove, with no SearchUD10Async()-style full rebind needed -
    /// appropriate here specifically because, unlike the server-backed ListUnsignedData10DBProcesseds
    /// history, nothing here is persisted, so there is no round-trip to wait for and no refresh to survive.</summary>
    public ObservableCollection<NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord> ReturnedDetailRecords { get; } = new();

    public List<string> RecordParseErrors { get { EnsureParsed(); return _recordParseErrors!; } }

    public bool HasRecordParseErrors => RecordParseErrors.Count > 0;

    public string RecordParseErrorsText => string.Join("\n", RecordParseErrors);

    /// <summary>The trailer record of <c>content</c>, parsed as the batch's totalN/totalAmt - null if
    /// there's no content, or if that portion couldn't be parsed as PaidFTPRecordLastRecord (see
    /// LastRecordParseError).</summary>
    public NIECheckCommon.shared.PaidFTPRecordLastRecord? LastRecord { get { EnsureParsed(); return _lastRecord; } }

    public string? LastRecordParseError { get { EnsureParsed(); return _lastRecordParseError; } }

    public bool HasLastRecord => LastRecord != null;

    public string LastRecordSummaryText => LastRecord is { } r
        ? $"合計筆數：{r.totalN}　合計金額：{r.totalAmt}"
        : (LastRecordParseError ?? "(無合計列)");

    public int PaidRecordCount => PaidRecords.Count;

    private void EnsureParsed()
    {
        if (_parsed) return;
        _parsed = true;
        _paidRecords = new List<NIECheckCommon.shared.PaidFTPRecord>();
        _recordParseErrors = new List<string>();
        _lastRecord = null;
        _lastRecordParseError = null;

        if (string.IsNullOrWhiteSpace(content)) return;

        // Same "one continuous fixed-width stream, no separators" convention as
        // UnsignedData8DBRow.EnsureParsed() (see that method's own long comment for the full history of
        // why this is NOT line-based) - the 提回方向's own producer builds this file the same way, per
        // V4 規格書「五、提回交換票據資料檔」. Any stray CR/LF and a legacy trailing 0x1A (Ctrl+Z) EOF
        // marker byte are stripped defensively for the same reason as the 提示 side.
        var cleaned = content.Replace("\r", "").Replace("\n", "").TrimEnd('\x1A');
        if (cleaned.Length == 0) return;

        int paidWidth = GetRecordWidth<NIECheckCommon.shared.PaidFTPRecord>();
        int lastWidth = GetRecordWidth<NIECheckCommon.shared.PaidFTPRecordLastRecord>();

        if (cleaned.Length < lastWidth)
        {
            _lastRecordParseError = $"合計列解析失敗：內容長度 {cleaned.Length} 小於合計列寬度 {lastWidth}。";
            return;
        }

        int paidPortionLength = cleaned.Length - lastWidth;
        if (paidPortionLength % paidWidth != 0)
        {
            _recordParseErrors.Add(
                $"內容長度（扣除合計列 {lastWidth} 字元後）為 {paidPortionLength}，不是單筆提回交換票據記錄寬度 {paidWidth} 的整數倍，可能是內容截斷或格式不符。");
        }
        else
        {
            int fullRecords = paidPortionLength / paidWidth;
            for (int i = 0; i < fullRecords; i++)
            {
                var seg = cleaned.Substring(i * paidWidth, paidWidth);
                try
                {
                    var decoded = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PaidFTPRecord>(seg);
                    _paidRecords.Add(decoded);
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
            _lastRecord = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PaidFTPRecordLastRecord>(lastSeg);
        }
        catch (Exception ex)
        {
            _lastRecordParseError = $"合計列解析失敗：{ex.Message}";
        }
    }

    /// <summary>Sums the [StringLength] MaximumLength of every property on T - an independent copy of
    /// the same reflection helper already duplicated in UnsignedData8DBRow.cs,
    /// UnsignedData8DBProcessedContentConverter.cs and IssueController.cs (see UnsignedData8DBRow.cs's
    /// own doc comment for why it isn't shared).</summary>
    private static int GetRecordWidth<T>()
    {
        return typeof(T).GetProperties()
            .Select(p => p.GetCustomAttribute<StringLengthAttribute>())
            .Where(sl => sl != null)
            .Sum(sl => sl!.MaximumLength);
    }
}

/// <summary>Per-check "退票" UI wrapper around one decoded NIECheckCommon.shared.PaidFTPRecord - see
/// UnsignedData10DBRow.PaidRecordRows' and ReturnedDetailRecords' own doc comments for why this exists
/// instead of adding fields directly to PaidFTPRecord (a shared wire-format model). All the
/// payeeBkCod/checkNo/... properties below are plain pass-throughs to Record, kept read-only here
/// exactly like the original PaidRecords binding was - this class only adds state (ReturnedDetailRecord),
/// not editability, to the nested grid.</summary>
public class PaidFTPRecordRow : INotifyPropertyChanged
{
    public NIECheckCommon.shared.PaidFTPRecord Record { get; }

    /// <summary>The owning UnsignedData10DBRow - set once at construction (see PaidRecordRows), used by
    /// ReturnedDetailRecord's own setter to add/remove this check's record from Owner.ReturnedDetailRecords
    /// (the "退票" grid), and by NIBankECheckPane.xaml.cs's PaidRecordReturnButton_Click to open the popup
    /// without a visual-tree walk.</summary>
    public UnsignedData10DBRow Owner { get; }

    public PaidFTPRecordRow(NIECheckCommon.shared.PaidFTPRecord record, UnsignedData10DBRow owner)
    {
        Record = record;
        Owner = owner;
    }

    public string payeeBkCod => Record.payeeBkCod;
    public string checkNo => Record.checkNo;
    public string payingBkCod => Record.payingBkCod;
    public string drwrAcctNo => Record.drwrAcctNo;
    public string checkType => Record.checkType;
    public int amt => Record.amt;
    public string exDate => Record.exDate;

    private NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord? _returnedDetailRecord;

    /// <summary>The RetrieveReturnedCheckDetailRecord created for this check via
    /// RetrieveReturnedCheckDetailRecordWindow ("退票" button), or null if this check hasn't been marked
    /// "退票" (or has had that marking undone via "取消退票") - see NIBankECheckPane.xaml.cs's
    /// PaidRecordReturnButton_Click. Setting this also adds/removes the record from the owning row's
    /// Owner.ReturnedDetailRecords (the "退票" grid) so the two never drift out of sync - the click
    /// handler only needs to set this property, not touch the collection itself.</summary>
    public NIECheckCommon.shared.RetrieveReturnedCheckDetailRecord? ReturnedDetailRecord
    {
        get => _returnedDetailRecord;
        set
        {
            if (ReferenceEquals(_returnedDetailRecord, value)) return;

            if (_returnedDetailRecord != null)
            {
                Owner.ReturnedDetailRecords.Remove(_returnedDetailRecord);
            }
            _returnedDetailRecord = value;
            if (_returnedDetailRecord != null)
            {
                Owner.ReturnedDetailRecords.Add(_returnedDetailRecord);
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReturnedDetailRecord)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsReturned)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReturnedButtonText)));
        }
    }

    /// <summary>True once ReturnedDetailRecord has been set (i.e. this check appears in the "退票" grid).
    /// Client-only state, same reasoning as ReturnedDetailRecords - see that property's own doc comment.</summary>
    public bool IsReturned => ReturnedDetailRecord != null;

    /// <summary>Drives the per-check button's own label - "退票" when not yet marked, "取消退票" once it
    /// is, per the toggle behaviour asked for (click "退票" to mark it, click "取消退票" to undo).</summary>
    public string ReturnedButtonText => IsReturned ? "取消退票" : "退票";

    public event PropertyChangedEventHandler? PropertyChanged;
}
