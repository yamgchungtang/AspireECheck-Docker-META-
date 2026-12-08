using ApiTestClientBlazor.Services;
using NIECheckCommon.Models.ECheckModelsG.MapEx;

namespace ApiTestClientBlazor.Models
{
    /// <summary>
    /// One non-empty property from a CheckDBEx's full nested object graph ("checkNo",
    /// "userUnsignedData.checkInfo.amt", "userSignedInfo.signedPayload.payeeInfo.payeeBkCod", etc.), for
    /// InGoingQuery.razor's row-detail view.
    ///
    /// Trimmed down from ApiTestClient (WPF)'s own CheckDBExDetailField: image attachments now render
    /// (see ImageDataUri below), but PDF/Excel/Word attachment detection still isn't ported - those need
    /// their own open/download design (no built-in browser preview the way an &lt;img&gt; gives images
    /// for free) and haven't been asked for yet.
    /// </summary>
    public class CheckDBExDetailField
    {
        /// <summary>The raw flattened property path (e.g. "userUnsignedData.checkInfo.amt"), used only to
        /// sort rows consistently - Name is what's actually shown, with the property's own
        /// [Display(Name=...)] Chinese label appended in parentheses when it has one.</summary>
        public string SortKey { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;

        /// <summary>Value truncated to 200 characters (plus "…") for the detail list. Longer than the WPF
        /// original's 40 chars, since this renders as wrapped text in a web page rather than a fixed-width
        /// grid column. InGoingQuery.razor's "查看完整" button (IsTruncated) shows the untruncated Value in
        /// a TelerikWindow - same role as the WPF original's FullValueWindow.</summary>
        public string DisplayValue => Value.Length > 200 ? Value[..200] + "…" : Value;
        public bool IsTruncated => Value.Length > 200;

        /// <summary>
        /// Set only for an "...attachFile" field whose decoded bytes are a recognized image format
        /// (sniffed by magic bytes - see CheckDBExRow.SniffImageMimeType) - a data: URI the browser can
        /// render directly with a plain &lt;img&gt;, no server-side image decode needed (simpler than the
        /// WPF original's BitmapImage route). Null for anything else (a non-image attachment, or a
        /// property that isn't an attachment at all).
        /// </summary>
        public string? ImageDataUri { get; set; }
        public bool IsImage => ImageDataUri != null;

        /// <summary>
        /// Set alongside ImageDataUri for the same recognized-image attachment: a real, server-routed
        /// URL ("/attachment-image/{guid}", via AttachmentImageCache + Program.cs's matching
        /// app.MapGet) that InGoingQuery.razor's "以檢視器開啟" link opens in a new tab. ImageDataUri
        /// itself is still what the inline &lt;img&gt; thumbnail uses - only the "open in viewer" link
        /// needed to change, because some Chromium-based browsers render a data: URI opened via a
        /// target="_blank" top-level navigation as a blank tab until the user manually refreshes it; a
        /// real GET endpoint doesn't have that problem.
        /// </summary>
        public string? ImageViewUrl { get; set; }
    }

    /// <summary>
    /// Wraps one row returned by POST api/InCheckDBExs/QueryCheckLocal (NIBankECheck's
    /// InCheckDBExsController.QueryCheckLocal) for InGoingQuery.razor: exposes the handful of top-level
    /// scalar columns the results grid binds its columns to, plus DetailFields - every non-empty property
    /// anywhere in the row's full nested graph (userUnsignedData, userSignedInfo, endorseSignedInfo,
    /// depositCheckInfo, returnCheckInfo, and all of their children), via NIECheckCommon's own
    /// CheckDBExExtensions.ToFlatDictionaryWithDisplayNames() (CheckDBMapEx.cs) - the same source
    /// ApiTestClient (WPF)'s own CheckDBExRow uses, so this always matches the real backend contract
    /// without re-deriving CheckDBEx's model graph by hand.
    ///
    /// Still trimmed from the WPF original: no PDF/Excel/Word attachment detection (see
    /// CheckDBExDetailField's doc comment). payeeBankCod/payeeAccount (forwarding to
    /// CheckDBEx.getPayeeBankCod()/getPayeeAccount()) are ported below, for InGoingQuery.razor's
    /// detail-view summary line.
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

        /// <summary>Forward to CheckDBEx's own getPayeeBankCod()/getPayeeAccount() - both already fall
        /// back to "" (never null) when none of depositCheckInfo/endorseSignedInfo/userSignedInfo is
        /// populated, so these are safe to bind unconditionally. Ported from ApiTestClient (WPF)'s own
        /// CheckDBExRow.payeeBankCod/payeeAccount - same summary-line use in InGoingQuery.razor's
        /// DetailTemplate as the WPF original's RowDetailsTemplate.</summary>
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

        /// <summary>Builds one detail row, or null to drop it (empty value). "path" is the flattened
        /// property path and doubles as the sort key; the displayed Name additionally shows the property's
        /// own [Display(Name=...)] Chinese label in parentheses when it has one. An "...attachFile" field
        /// (Proof.attachFile - Base64, no mime-type field of its own) gets a decode attempt so a
        /// recognized image can render inline - see ApplyAttachFileImage.</summary>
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
            {
                ApplyAttachFileImage(field, text);
            }

            return field;
        }

        /// <summary>
        /// Decodes an attachFile's Base64 (NormalizeBase64 fixes the common real-world mismatches - a
        /// "data:...;base64," prefix, URL-safe alphabet, missing '=' padding, embedded whitespace) and, if
        /// the bytes sniff as a recognized image format, sets ImageDataUri to a clean data: URI built from
        /// the re-encoded bytes (not the original possibly-malformed text) and shortens Value to a short
        /// note. Anything that isn't Base64 at all, decodes to zero bytes, or isn't a recognized image
        /// format is left completely alone - still shows as its own (possibly truncated) text, same as any
        /// other field.
        /// </summary>
        private static void ApplyAttachFileImage(CheckDBExDetailField field, string base64Text)
        {
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(NormalizeBase64(base64Text));
            }
            catch (FormatException)
            {
                return;
            }

            if (bytes.Length == 0) return;

            var mimeType = SniffImageMimeType(bytes);
            if (mimeType is null) return;

            field.ImageDataUri = $"data:{mimeType};base64,{Convert.ToBase64String(bytes)}";
            field.Value = $"（圖片附件，{bytes.Length:N0} bytes，見「預覽」欄）";

            var imageId = AttachmentImageCache.Store(bytes, mimeType);
            field.ImageViewUrl = $"/attachment-image/{imageId}";
        }

        /// <summary>Identifies PNG/JPEG/GIF/BMP/WebP by their leading magic bytes - the same handful of
        /// formats a browser's &lt;img&gt; tag can render directly, so nothing beyond this needs decoding
        /// server-side (unlike the WPF original's BitmapImage, which had to fully decode the bytes just to
        /// find out whether they were a displayable image at all).</summary>
        private static string? SniffImageMimeType(byte[] bytes)
        {
            if (bytes.Length >= 8
                && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
                && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            {
                return "image/png";
            }

            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                return "image/jpeg";
            }

            if (bytes.Length >= 6
                && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38
                && (bytes[4] == 0x37 || bytes[4] == 0x39) && bytes[5] == 0x61)
            {
                return "image/gif";
            }

            if (bytes.Length >= 2 && bytes[0] == 0x42 && bytes[1] == 0x4D)
            {
                return "image/bmp";
            }

            if (bytes.Length >= 12
                && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
            {
                return "image/webp";
            }

            return null;
        }

        /// <summary>
        /// Convert.FromBase64String is strict - it rejects anything that isn't exactly the standard Base64
        /// alphabet (A-Z a-z 0-9 + /) with correct '=' padding. Real-world attachFile values can easily not
        /// match that exactly. This fixes the three common mismatches instead of giving up on the first
        /// one: 1) a leading "data:image/jpeg;base64,..." prefix - strips up to the first comma;
        /// 2) URL-safe Base64 ('-'/'_' instead of '+'/'/') - remaps them back; 3) missing '=' padding -
        /// pads the length back out to a multiple of 4. Embedded whitespace/newlines are stripped too.
        /// Ported from ApiTestClient (WPF)'s own CheckDBExRow.NormalizeBase64.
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
}
