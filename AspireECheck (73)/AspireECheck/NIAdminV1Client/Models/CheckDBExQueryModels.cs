using System.IO;
using System.IO.Compression;
using System.Windows.Media.Imaging;
using NIECheckCommon.Models.ECheckModelsG.MapEx;

namespace NIAdminV1Client.Models;

/// <summary>
/// One non-empty property from a CheckDBEx's full nested object graph ("checkNo",
/// "userUnsignedData.checkInfo.amt", "userSignedInfo.signedPayload.payeeInfo.payeeBkCod", etc.), for the
/// Ingoing-query grid's detail template (RowDetailsTemplate in NIBankECheckPane.xaml). Built from
/// NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBExExtensions.ToFlatDictionaryWithDisplayNames()
/// (CheckDBMapEx.cs), which already knows to skip Id/FK/back-reference navigation properties (all
/// [JsonIgnore] there, which is also what keeps it from looping on the userUnsignedData &lt;-&gt; checkDBEx
/// back-reference) and to prefer the most-derived property when a "new"-hidden member shadows a base one -
/// the same distinction this session spent a long time chasing down for CheckDBEx's own JSON serialization.
/// </summary>
public class CheckDBExDetailField
{
    /// <summary>The raw flattened property path (e.g. "userUnsignedData.checkInfo.amt"), used only to sort
    /// rows consistently - Name is what's actually shown, and may have a Chinese label appended.</summary>
    public string SortKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;

    /// <summary>Value truncated to 40 characters (plus "…") for the detail grid row - some values (a PKCS#7
    /// signature, or one of the attachFile diagnostic notes with an exception message attached) run far
    /// longer than usefully fits inline. IsTruncated drives the "查看完整" button
    /// (ViewFullValueButton_Click in NIBankECheckPane.xaml.cs), which shows the untruncated Value in
    /// FullValueWindow.</summary>
    public string DisplayValue => Value.Length > 40 ? Value[..40] + "…" : Value;
    public bool IsTruncated => Value.Length > 40;

    /// <summary>
    /// Set only for an "...attachFile" field whose decoded bytes are a recognized image format that WPF's
    /// own BitmapImage decoder could actually decode - Proof.attachFile (API01/API02.Proof, CheckDBMapEx.cs)
    /// has no separate mime-type/extension field, so there's no cheaper way to tell than trying to decode
    /// it and seeing whether that succeeds.
    /// </summary>
    public BitmapImage? Image { get; set; }
    public bool IsImage => Image != null;

    /// <summary>
    /// Set only for an "...attachFile" field whose decoded bytes start with the PDF magic number ("%PDF").
    /// Opened on demand in the existing PdfViewerWindow (WebView2's built-in PDF viewer, already used by the
    /// 通用表單編號 pane's ViewPdfButton_Click) rather than rendered inline in the grid row.
    /// </summary>
    public byte[]? PdfBytes { get; set; }
    public string? PdfFileName { get; set; }
    public bool IsPdf => PdfBytes != null;

    /// <summary>
    /// Set only for an "...attachFile" field recognized as an Excel/legacy-Office file (see
    /// CheckDBExRow.LooksLikeXlsx/LooksLikeLegacyOle). WPF/WebView2 have no built-in spreadsheet renderer
    /// (unlike PDF), so this is opened by saving to a temp file and launching whatever the OS has
    /// associated with that extension (typically Excel itself), rather than an in-app preview.
    /// </summary>
    public byte[]? ExcelBytes { get; set; }
    public string? ExcelFileName { get; set; }
    public bool IsExcel => ExcelBytes != null;

    /// <summary>
    /// Set only for an "...attachFile" field recognized as a Word document - either modern .docx (ZIP
    /// container with a word/document.xml entry) or legacy .doc (OLE2 compound file whose "WordDocument"
    /// stream name is present, distinguishing it from a legacy .xls sharing the same outer OLE2 signature -
    /// see CheckDBExRow.LooksLikeDocx/LooksLikeLegacyOleDoc). No built-in Word renderer either, so - like
    /// Excel - this is opened by saving to a temp file and launching whatever the OS has associated with
    /// that extension.
    /// </summary>
    public byte[]? WordBytes { get; set; }
    public string? WordFileName { get; set; }
    public bool IsWord => WordBytes != null;
}

/// <summary>
/// Wraps one row returned by POST api/InCheckDBExs/QueryCheckLocal (InCheckDBExsController.cs) for the
/// "Ingoing query" pane: exposes the handful of top-level scalar columns (declared directly on
/// CheckDBEx/CheckDBExEx, see CheckDBMapEx.cs) the master RadGridView binds its columns to, plus
/// DetailFields - every non-empty property anywhere in the row's full nested graph (userUnsignedData,
/// userSignedInfo, endorseSignedInfo, depositCheckInfo, returnCheckInfo, and all of their children) - for
/// the RowDetailsTemplate ("detailed template ... all non-empty properties", per the feature request).
/// </summary>
public class CheckDBExRow
{
    public CheckDBEx Check { get; }

    public long Id => Check.Id;
    public string checkNo => Check.checkNo;
    public string checkType => Check.checkType;
    public string checkD => Check.checkD;
    public long amt => Check.amt;
    public string currCod => Check.currCod;
    public string payingBkCod => Check.payingBkCod;
    public string drwrAcctNo => Check.drwrAcctNo;
    public string checkStatus => Check.checkStatus;
    public string paidstatus => Check.paidstatus;
    public string bizDate => Check.bizDate;
    public string prsnClrgD => Check.prsnClrgD;

    // ADDED (2026-11-01): CheckDBEx.getPayeeBankCod()/getPayeeAccount() are methods, not properties -
    // XAML Binding can't call a method directly, so these two forward to them as read-only properties
    // for the "受款人作業" (Payee Action) pane's RowDetailsTemplate to bind against, per the user's
    // request to show the payee's bank code/account above the detail field list. Both underlying
    // methods already fall back to "" (never null) when none of depositCheckInfo/endorseSignedInfo/
    // userSignedInfo is populated, so these are safe to bind unconditionally.
    public string payeeBankCod => Check.getPayeeBankCod();
    public string payeeAccount => Check.getPayeeAccount();

    public List<CheckDBExDetailField> DetailFields { get; }

    public CheckDBExRow(CheckDBEx check)
    {
        Check = check;
        var (values, displayNames) = check.ToFlatDictionaryWithDisplayNames();
        DetailFields = values
            .Select(kv => BuildField(kv.Key, kv.Value, displayNames.TryGetValue(kv.Key, out var d) ? d : null))
            .Where(f => f is not null)
            .Select(f => f!)
            .OrderBy(f => f.SortKey, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Builds one detail row, or null to drop it (empty value). "path" is the flattened property path
    /// (e.g. "userUnsignedData.checkInfo.amt") and doubles as the sort key; the displayed Name additionally
    /// shows the property's own [Display(Name=...)] Chinese label in parentheses when it has one (e.g.
    /// "userUnsignedData.checkInfo.amt（金額）"). "...attachFile" (Proof.attachFile - Base64, up to ~1MB, no
    /// mime-type field of its own) gets special handling - see ApplyAttachFile.
    /// </summary>
    private static CheckDBExDetailField? BuildField(string path, object? value, string? displayName)
    {
        var text = value?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return null;

        var field = new CheckDBExDetailField
        {
            SortKey = path,
            Name = string.IsNullOrEmpty(displayName) ? path : $"{path}（{displayName}）",
            Value = text,
        };

        if (path.EndsWith("attachFile", StringComparison.Ordinal))
            ApplyAttachFile(field, path, text);

        return field;
    }

    /// <summary>
    /// Decodes an attachFile's Base64 once, then branches on what the bytes actually are: PDF (magic
    /// "%PDF") sets PdfBytes for the "檢視 PDF" button; anything BitmapImage can decode sets Image for
    /// inline preview; anything else falls back to a short diagnostic note (never dumping the raw Base64,
    /// which can be up to ~1MB). NormalizeBase64 fixes the common real-world mismatches (a "data:...;
    /// base64," prefix, URL-safe alphabet, missing '=' padding, stray whitespace) that make
    /// Convert.FromBase64String reject an otherwise-valid payload.
    /// </summary>
    private static void ApplyAttachFile(CheckDBExDetailField field, string path, string base64Text)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(NormalizeBase64(base64Text));
        }
        catch (FormatException ex)
        {
            var preview = base64Text.Length > 30 ? base64Text[..30] + "..." : base64Text;
            field.Value = $"（無法解析附件，Base64 {base64Text.Length:N0} 字元 - 解碼失敗：{ex.Message}（開頭：{preview}））";
            return;
        }

        if (bytes.Length == 0)
        {
            field.Value = "（附件內容為空）";
            return;
        }

        if (LooksLikePdf(bytes))
        {
            field.PdfBytes = bytes;
            field.PdfFileName = SuggestFileName(path, "pdf");
            field.Value = $"（PDF 附件，{bytes.Length:N0} bytes，點選「檢視 PDF」開啟）";
            return;
        }

        if (LooksLikeXlsx(bytes))
        {
            field.ExcelBytes = bytes;
            field.ExcelFileName = SuggestFileName(path, "xlsx");
            field.Value = $"（Excel 附件（.xlsx），{bytes.Length:N0} bytes，點選「另存並開啟」）";
            return;
        }

        if (LooksLikeDocx(bytes))
        {
            field.WordBytes = bytes;
            field.WordFileName = SuggestFileName(path, "docx");
            field.Value = $"（Word 附件（.docx），{bytes.Length:N0} bytes，點選「另存並開啟」）";
            return;
        }

        if (LooksLikeLegacyOle(bytes))
        {
            // Old OLE compound-file container (.xls/.doc/.ppt all share this outer signature) - walking the
            // storage's own stream directory to tell them apart is more than this needs; checking for the
            // "WordDocument" stream name (present, UTF-16LE-encoded, in every legacy .doc - see
            // LooksLikeLegacyOleDoc) catches the Word case specifically. Anything else OLE-shaped falls back
            // to the prior default of .xls, since attachFile is a "單據附件" (proof attachment) and a
            // spreadsheet remains the likelier guess for whatever's left (.ppt, or an actual .xls).
            if (LooksLikeLegacyOleDoc(bytes))
            {
                field.WordBytes = bytes;
                field.WordFileName = SuggestFileName(path, "doc");
                field.Value = $"（舊版 Word 文件，暫存為 .doc 開啟，{bytes.Length:N0} bytes，點選「另存並開啟」）";
            }
            else
            {
                field.ExcelBytes = bytes;
                field.ExcelFileName = SuggestFileName(path, "xls");
                field.Value = $"（舊版 Office 文件，暫存為 .xls 開啟，{bytes.Length:N0} bytes，點選「另存並開啟」）";
            }
            return;
        }

        var (image, note) = TryDecodeImage(bytes);
        field.Image = image;
        field.Value = image != null
            ? $"（圖片附件，Base64 {base64Text.Length:N0} 字元，見上方預覽）"
            : $"（無法顯示為圖片，Base64 {base64Text.Length:N0} 字元 - {note}）";
    }

    /// <summary>PDF's own magic number - "%PDF" (0x25 0x50 0x44 0x46) - at the very start of the file.</summary>
    private static bool LooksLikePdf(byte[] bytes)
        => bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46;

    /// <summary>
    /// .xlsx is a ZIP container (starts "PK") holding an xl/workbook.xml entry - other Office formats
    /// (.docx/.pptx) are also ZIPs but with word/document.xml or ppt/presentation.xml instead, so checking
    /// for that specific entry (rather than just the ZIP signature) is what actually identifies it as Excel.
    /// </summary>
    private static bool LooksLikeXlsx(byte[] bytes)
    {
        if (bytes.Length < 2 || bytes[0] != 0x50 || bytes[1] != 0x4B) return false; // "PK"
        try
        {
            using var stream = new MemoryStream(bytes);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            return archive.Entries.Any(entry => entry.FullName == "xl/workbook.xml");
        }
        catch
        {
            return false; // not actually a valid ZIP despite the "PK" prefix
        }
    }

    /// <summary>
    /// .docx is a ZIP container (starts "PK") holding a word/document.xml entry - same reasoning as
    /// LooksLikeXlsx, checking for that specific entry (rather than just the shared ZIP signature) is what
    /// actually identifies it as a Word document rather than some other OOXML format (.pptx, etc.).
    /// </summary>
    private static bool LooksLikeDocx(byte[] bytes)
    {
        if (bytes.Length < 2 || bytes[0] != 0x50 || bytes[1] != 0x4B) return false; // "PK"
        try
        {
            using var stream = new MemoryStream(bytes);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            return archive.Entries.Any(entry => entry.FullName == "word/document.xml");
        }
        catch
        {
            return false; // not actually a valid ZIP despite the "PK" prefix
        }
    }

    /// <summary>Legacy OLE2 compound-file signature (D0 CF 11 E0 A1 B1 1A E1) - the container format shared
    /// by pre-2007 .xls/.doc/.ppt files alike.</summary>
    private static bool LooksLikeLegacyOle(byte[] bytes)
        => bytes.Length >= 8
        && bytes[0] == 0xD0 && bytes[1] == 0xCF && bytes[2] == 0x11 && bytes[3] == 0xE0
        && bytes[4] == 0xA1 && bytes[5] == 0xB1 && bytes[6] == 0x1A && bytes[7] == 0xE1;

    /// <summary>
    /// Within a legacy OLE2 compound file (LooksLikeLegacyOle already true), distinguishes a .doc from a
    /// .xls/.ppt sharing the same outer signature by looking for the compound file's own "WordDocument"
    /// stream name - stored UTF-16LE, like all OLE2 stream names, so this searches for it directly in the
    /// raw bytes rather than walking the full compound-file directory (OpenMcdf or similar isn't already a
    /// dependency here, and this simple substring check is reliable enough for sniffing an attachment's
    /// type).
    /// </summary>
    private static bool LooksLikeLegacyOleDoc(byte[] bytes)
        => bytes.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes("WordDocument")) >= 0;

    private static string SuggestFileName(string path, string extension)
    {
        var safe = new string(path.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        return $"{safe}.{extension}";
    }

    /// <summary>
    /// Hands the bytes straight to BitmapImage and lets WPF's own codecs decide whether it's a displayable
    /// image, rather than a hand-rolled file-signature check that could itself be subtly wrong. On failure,
    /// the returned "note" includes the decoder's own exception and the first 8 hex bytes, so the actual
    /// cause (e.g. a CMYK/Adobe-marker JPEG variant some WIC codecs choke on) is visible instead of a single
    /// opaque "not an image".
    /// </summary>
    private static (BitmapImage? image, string note) TryDecodeImage(byte[] bytes)
    {
        try
        {
            var image = new BitmapImage();
            using var stream = new MemoryStream(bytes);
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze(); // makes it safe to hand to the UI thread from wherever this runs
            return (image, "");
        }
        catch (Exception ex)
        {
            var header = string.Join(" ", bytes.Take(8).Select(b => b.ToString("X2")));
            return (null, $"影像解碼失敗（開頭位元組：{header}）：{ex.Message}");
        }
    }

    /// <summary>
    /// Convert.FromBase64String is strict - it rejects anything that isn't exactly the standard Base64
    /// alphabet (A-Z a-z 0-9 + /) with correct '=' padding. Real-world attachFile values (e.g. captured on
    /// a phone/pad front end via a data-URL API, or round-tripped through something URL-safe) can easily
    /// not match that exactly, which is what "The input is not a valid Base64 character" means. This fixes
    /// the three common mismatches instead of giving up on the first one:
    ///   1. a leading "data:image/jpeg;base64,..." (or similar) prefix - strips up to the first comma;
    ///   2. URL-safe Base64 ('-'/'_' instead of '+'/'/') - remaps them back;
    ///   3. missing '=' padding - pads the length back out to a multiple of 4.
    /// Embedded whitespace/newlines are stripped too, in case the value was line-wrapped somewhere upstream.
    /// </summary>
    private static string NormalizeBase64(string raw)
    {
        var s = raw.Trim();

        if (s.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIdx = s.IndexOf(',');
            if (commaIdx >= 0) s = s[(commaIdx + 1)..];
        }

        s = new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
        s = s.Replace('-', '+').Replace('_', '/');

        var mod = s.Length % 4;
        if (mod != 0) s = s.PadRight(s.Length + (4 - mod), '=');

        return s;
    }
}
