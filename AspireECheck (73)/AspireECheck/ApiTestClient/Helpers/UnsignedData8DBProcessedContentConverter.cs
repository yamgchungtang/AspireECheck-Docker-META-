using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Data;

namespace ApiTestClient.Helpers;

/// <summary>Lazily-decoded view of one <see cref="NIECheckCommon.Models.UnsignedData8DBProcessed"/>
/// row's own <c>content</c> field, for the "UnsignedData8DB CRUD" panel's row-details template
/// (NIBankECheckPane.xaml): each entry in the parent row's <c>ListUnsignedData8DBProcesseds</c> is
/// itself a record of one past "SendAPI10" attempt, and its own <c>content</c> is the exact
/// 「提出交換票據資料結果檔」(V4 規格書 P.204「六、...」) text that
/// <see cref="UnsignedData8DBRow.BuildPrsnClrgConfFileContent"/> built and uploaded for that attempt -
/// N <see cref="NIECheckCommon.shared.PresentFTPRecordToPay"/> records (132 bytes each: 52 for
/// PresentFTPRecord's own fields + 80 for the result/交換結果 field this type adds) with no separator,
/// followed by exactly one 23-byte <see cref="NIECheckCommon.shared.PresentFTPLastRecord"/> trailer -
/// the same shape NIECheck's own IssueController.ConfirmPresent01 downloads and parses on the other
/// end (see that method's 2026-10-23 fix for the same "分段再解析" approach). This is therefore NOT the
/// same shape as <see cref="UnsignedData8DBRow"/>'s own top-level <c>content</c> (the INCOMING 提出交換
/// 票據資料檔 the bank receives, 52-byte PresentFTPRecord with no result column, separately mapped onto
/// PresentFTPRecordToPay with result defaulted to "ok") - this one already has the result column baked
/// into every record, straight from PresentFTPRecordToPay's own [StringLength] attributes, so it is
/// deserialized directly as PresentFTPRecordToPay with no field-by-field mapping step.
///
/// Written as an independent, self-contained decoder (its own private GetRecordWidth&lt;T&gt;, its own
/// copy of the clean/split/decode steps) rather than refactoring UnsignedData8DBRow.EnsureParsed() into
/// something shared - matching this codebase's existing convention of keeping each GetRecordWidth&lt;T&gt;
/// call site independent (see UnsignedData8DBRow.cs's own GetRecordWidth and
/// NIECheck/Controllers/IssueController.cs's GetRecordWidth, both with the same "not shared, each file
/// gets its own copy" comment) and avoids any risk of changing UnsignedData8DBRow's already-verified
/// behavior for an unrelated field.
///
/// Used from XAML as <c>DataContext="{Binding content, Converter={StaticResource
/// UD8ProcessedContentConverter}}"</c> on a wrapping panel, so everything inside that panel can bind
/// directly to this result's properties (PresentRecords, LastRecordSummaryText, etc.) the same way the
/// row-level detail template already binds to UnsignedData8DBRow's own identically-named properties.
/// </summary>
public sealed class UnsignedData8DBProcessedContentConverter : IValueConverter
{
    public object Convert(object? value, System.Type targetType, object? parameter, CultureInfo culture)
    {
        return UnsignedData8DBProcessedContentDecodeResult.Decode(value as string);
    }

    public object ConvertBack(object? value, System.Type targetType, object? parameter, CultureInfo culture)
        => throw new System.NotSupportedException();
}

/// <summary>Decode result for one UnsignedData8DBProcessed.content - see
/// <see cref="UnsignedData8DBProcessedContentConverter"/>'s class-level doc comment for what this
/// content actually is and why it's decoded differently from UnsignedData8DBRow's own content.</summary>
public sealed class UnsignedData8DBProcessedContentDecodeResult
{
    public System.Collections.Generic.List<NIECheckCommon.shared.PresentFTPRecordToPay> PresentRecords { get; } = new();

    public System.Collections.Generic.List<string> RecordParseErrors { get; } = new();

    public bool HasRecordParseErrors => RecordParseErrors.Count > 0;

    public string RecordParseErrorsText => string.Join("\n", RecordParseErrors);

    public NIECheckCommon.shared.PresentFTPLastRecord? LastRecord { get; set; }

    public string? LastRecordParseError { get; set; }

    public bool HasLastRecord => LastRecord != null;

    public string LastRecordSummaryText => LastRecord is { } r
        ? $"合計筆數：{r.totalN}　合計金額：{r.totalAmt}"
        : (LastRecordParseError ?? "(無合計列)");

    public bool HasContent { get; private set; }

    public bool NoContent => !HasContent;

    public static UnsignedData8DBProcessedContentDecodeResult Decode(string? content)
    {
        var result = new UnsignedData8DBProcessedContentDecodeResult
        {
            HasContent = !string.IsNullOrWhiteSpace(content)
        };

        if (!result.HasContent) return result;

        // Same cleanup as UnsignedData8DBRow.EnsureParsed(): strip any stray CR/LF and a trailing
        // legacy 0x1A (Ctrl+Z) EOF marker byte from content that may predate the "EOF" literal
        // trailer field convention - see that method's own comment for the full history.
        var cleaned = content!.Replace("\r", "").Replace("\n", "").TrimEnd('\x1A');
        if (cleaned.Length == 0) return result;

        int presentWidth = GetRecordWidth<NIECheckCommon.shared.PresentFTPRecordToPay>();
        int lastWidth = GetRecordWidth<NIECheckCommon.shared.PresentFTPLastRecord>();

        if (cleaned.Length < lastWidth)
        {
            result.LastRecordParseError = $"合計列解析失敗：內容長度 {cleaned.Length} 小於合計列寬度 {lastWidth}。";
            return result;
        }

        int presentPortionLength = cleaned.Length - lastWidth;
        if (presentPortionLength % presentWidth != 0)
        {
            result.RecordParseErrors.Add(
                $"內容長度（扣除合計列 {lastWidth} 字元後）為 {presentPortionLength}，不是單筆提出交換票據資料結果檔記錄寬度 {presentWidth} 的整數倍，可能是內容截斷或格式不符。");
        }
        else
        {
            int fullRecords = presentPortionLength / presentWidth;
            for (int i = 0; i < fullRecords; i++)
            {
                var seg = cleaned.Substring(i * presentWidth, presentWidth);
                try
                {
                    var decoded = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PresentFTPRecordToPay>(seg);
                    result.PresentRecords.Add(decoded);
                }
                catch (System.Exception ex)
                {
                    result.RecordParseErrors.Add($"第 {i + 1} 筆解析失敗：{ex.Message}");
                }
            }
        }

        var lastSeg = cleaned.Substring(cleaned.Length - lastWidth, lastWidth);
        try
        {
            result.LastRecord = NIECheckCommon.Common.FixedWidthSerializer.Deserialize<NIECheckCommon.shared.PresentFTPLastRecord>(lastSeg);
        }
        catch (System.Exception ex)
        {
            result.LastRecordParseError = $"合計列解析失敗：{ex.Message}";
        }

        return result;
    }

    /// <summary>Sums the [StringLength] MaximumLength of every property on T - an independent copy of
    /// the same reflection helper already duplicated in UnsignedData8DBRow.cs and IssueController.cs
    /// (see this class's own doc comment for why it isn't shared).</summary>
    private static int GetRecordWidth<T>()
    {
        return typeof(T).GetProperties()
            .Select(p => p.GetCustomAttribute<System.ComponentModel.DataAnnotations.StringLengthAttribute>())
            .Where(sl => sl != null)
            .Sum(sl => sl!.MaximumLength);
    }
}
