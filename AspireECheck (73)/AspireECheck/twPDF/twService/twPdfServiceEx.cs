// Linux-friendly replacement for Spire.PDF's SpireService (see Common\Spire.pdf\DynamicStampService.cs),
// built on twPDF (an in-house iText 4 / iTextSharp port). Ported incrementally, method by method, to keep
// each piece verifiable against the real twSharp/twService API rather than guessed in bulk.
//
// Progress so far (this file): ReadFromRoot, WritrToRoot, WritrToPath, UseStreamReader, AddRubberStamp
// (explicit-rectangle version), FlattenAField, DeletePDFFormField, AddSignatureField, MerggePDF,
// MakeReadonly, MakeEncrypted, AddLayerWatermark, BlankRect (simple version), GetPDFFormFieldPosition,
// IsField, GetFieldValue, GetFieldBound, GetPDFFormFields, GetPDFFormFieldCounts, AddSubmitButton,
// GetPDFFormFieldInfo, GetPDFFormFieldInfoEx, FillPDFForm (both overloads), GetPDFFormToSign, GetPDFFormToSignEx
// (both rasterize via TwPdfRasterService/SkiaSharp, not Ghostscript.NET - see their own doc comments).
// (AddRubberStampField / AddRubberStampFieldEx live in DynamicStampServiceTw.cs; DigitalSign /
// DigitalSignBytes live in TwPdfSigningService.cs; SVG-on-field + all attachment methods live in
// TwPdfSvgAttachmentService.cs ??all build-verified as of Aug 2026.)
//
// FillPDFForm notes: Spire dispatched per-field by reflecting on its own wrapper types
// (PdfTextBoxFieldWidget, PdfListBoxWidgetFieldWidget, etc.) and set values very differently per type
// (indices for list/combo/radio, "true"/"1" strings for checkboxes). iText/AcroFields addresses all of
// this through AcroFields.GetFieldType + SetField/SetListSelection instead, so the port maps Spire's
// index/bool conventions onto AcroFields' export-value-name conventions (see ExpectedTypeNameList/
// ExpectedTypeNameContainer, SetChoiceFieldByIndices, SetRadioButtonByIndex, SetCheckBox below). Two
// differences from Spire's version, both deliberate: (1) no per-field font auto-shrink step ??iText
// regenerates each field's appearance from its own DA/font automatically, so there's nothing to compute
// here; (2) Signature-type entries are skipped rather than embedding a certificate here ??use
// TwPdfSigningService.DigitalSign/DigitalSignBytes for real signing. FillPDFFormX (the Parallel.ForEach
// variant) is not ported ??Spire's own comment on it says "this is not working", and it isn't part of
// ISpireService's declared surface (only the two FillPDFForm overloads are).
//
// Intentionally NOT ported (no meaningful direct equivalent, not a gap):
//  - GetFieldPageIndex(PdfDocument, PdfField) / IsFieldInPageIndex(...): these took Spire's own
//    PdfDocument/PdfField object-identity types as parameters, used internally to find a field's page by
//    walking Spire's page list and comparing object references. twSharp's AcroFields.GetFieldPositions
//    already returns the page index directly (see GetPDFFormFieldPosition/GetFieldBound above) ??there's
//    no equivalent object graph to port these onto.
//  - GetFieldData(PdfField field): takes Spire's own PdfField as a parameter, so it can't become a
//    drop-in replacement under any twSharp signature; its logic (per-type value extraction) is already
//    folded into GetPDFFormFields/GetPDFFormFieldInfo above via AcroFields.GetField directly.
//
// Still deliberately NOT yet ported (need dedicated passes ??flagged rather than guessed):
//  - DrawSVGOnPDF (explicit rect), DrawSVGOnPDFFieldEx, DrawSVGOnPDF1: same SVG pipeline as
//    TwPdfSvgAttachmentService.DrawSVGOnPDFField, but these need the underlying transform/DPI math
//    (currently only reachable via twDocument.DrawSVGOnField's single-document, field-based path)
//    reimplemented or adapted for explicit rectangles / dual documents.
//  - ConvertPDFToJpeg*: now live in TwPdfRasterService.cs (PDFtoImage/SkiaSharp-based), not this file.
//  - CollapseRect family / RemoveRect family: CollapseRect actually re-flows page content (splits the page
//    into above/below templates and closes the gap) ??needs careful, isolated verification, not a quick port.
//  - DynamicProc, CopyFieldsFromPDF, ProcessJSOfFieldToGetAction, GetCalculateAction: driven by Spire's JS
//    calculation-action engine; twService already has a ClearScript-based JSEngine to build this on.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

// DataForSign/PageForSign/SignZone (GetPDFFormToSign/Ex) live here - a copy of the app-level SignModels was
// added to this project as twService\dbModels.cs so this library doesn't need a back-reference to
// NIECheck/NIBankECheck. RectPlacement is NOT imported from here: this file already declares its own
// twService.RectPlacement (below), and same-namespace declarations win over `using`-imported ones for
// unqualified lookups, so GetPDFFormFieldInfo's List<RectPlacement> keeps resolving to the local type.
using twService.SignModels;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;
using twService;
using twSharp.text;
using twSharp.text.pdf;
using System.IO;
using System.Collections.Concurrent;
using System.Threading;
using SkiaSharp;
using twService.Geometry;
// FieldAttribute / FieldAttributeContainer: plain POCOs, no Spire.PDF dependency ??but twService (brought in
// above) declares its own same-named classes, so these need explicit aliases rather than a wildcard using
// to avoid an ambiguous-reference error. ISpireService's FillPDFForm signatures require the Spire.pdf ones.
//using FieldAttribute = NIGateV3._1.Common.Spire.pdf.FieldAttribute;
//using FieldAttributeContainer = NIGateV3._1.Common.Spire.pdf.FieldAttributeContainer;
using RectangleF = twService.Geometry.RectangleF;
using twService.SignModels;


namespace twService
{
    public interface ITwPdfService
    {
        byte[]? ReadFromRoot(string fileName);
        int WritrToRoot(byte[] bytes, string fileName);
        int WritrToPath(byte[] bytes, string pathName);
        byte[] UseStreamReader(MemoryStream stream);

        byte[] AddRubberStamp(byte[] pdfFile, string ownerPass, string text, int nPage, RectangleF rectangle, string fontface = "標楷體");
        byte[] FlattenAField(byte[] pdfFile, string ownerPass, string fieldName);
        byte[] DeletePDFFormField(byte[] pdfFile, string ownerPass, string fieldName, string fieldType = "");
        byte[] AddSignatureField(byte[] pdfFile, string ownerPass, int nPage, string fieldName, RectangleF bound);

        byte[]? MerggePDF(List<byte[]> pdfFiles, string ownerPass = "");
        // SECURITY: "123" defaults mirror Spire's own MakeReadonly/MakeEncrypted defaults (kept for drop-in
        // compatibility, not because they're safe) - see the XML doc remarks on TwPdfService's implementations.
        byte[]? MakeReadonly(byte[] pdfFile, string ownerPass = "", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY");
        byte[]? MakeEncrypted(byte[] pdfFile, string ownerPass = "", string strPassword = "REDACTED_CONFIGURE_LOCALLY", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY");

        byte[] AddLayerWatermark(byte[] pdfFile, string ownerPass = "", float fontHeightH = 48, string watermarkText = "CONFIDENTIAL", string fontface = "新細明體");
        byte[]? BlankRect(byte[] pdfFile, string ownerPass, int nPage, RectangleF rectangle);

        RectangleF GetPDFFormFieldPosition(byte[] pdfFile, string ownerPass, string fieldName, string fieldType = "");
        bool IsField(byte[] pdfFile, string ownerPass, string fieldName);
        string GetFieldValue(byte[] pdfFile, string ownerPass, string fieldName);
        RectangleF? GetFieldBound(byte[] pdfFile, string ownerPass, string fieldName);

        List<string> GetPDFFormFields(byte[] pdfFile, string ownerPass, string fieldType = "");
        int GetPDFFormFieldCounts(byte[] pdfFile, string ownerPass, string fieldType = "");

        byte[] AddSubmitButton(byte[] pdfFile, string ownerPass, int pageIndex, RectangleF rectangle, string strURL);
        List<RectPlacement> GetPDFFormFieldInfo(byte[] pdfFile, string ownerPass, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, bool bInclusive = true, bool bExact = false);
        List<RectPlacement> GetPDFFormFieldInfoEx(byte[] pdfFile, string ownerPass, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, bool bInclusive = true);

        byte[] FillPDFForm(byte[] pdfFile, string ownerPass, List<FieldAttribute> listFields, bool forPartialFilled = false);
        byte[] FillPDFForm(byte[] pdfFile, string ownerPass, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false);

        DataForSign GetPDFFormToSign(List<byte[]> pdfFiles, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200,
            int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign");
        DataForSign GetPDFFormToSignEx(List<byte[]> pdfEmptyFiles, List<byte[]> pdfFilledFiles, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200,
            int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign");
        
    }

    /// <summary>
    /// twPDF (iText4-based) implementations of SpireService's simpler, mechanically-portable members.
    /// Signatures match ISpireService so each method is a drop-in replacement once verified; RectangleF
    /// is used only as a plain float-carrying struct here (no GDI+ rendering calls), so it stays Linux-safe.
    /// </summary>
    public class TwPdfService : ITwPdfService
    {
        private readonly IFontExtra _fontExtra;
        // Composed rather than re-implemented: GetPDFFormToSign needs attachment-name lookup (already solved
        // in TwPdfSvgAttachmentService) and page rasterization (already solved in TwPdfRasterService, built on
        // PDFtoImage/SkiaSharp - see that file's header for why, instead of the old Ghostscript.NET/
        // System.Drawing pipeline).
        private readonly TwPdfSvgAttachmentService _svgAttachmentService;
        private readonly TwPdfRasterService _rasterService;

        public TwPdfService(IFontExtra? fontExtra = null)
        {
            _fontExtra = fontExtra ?? new FontExtra();
            _svgAttachmentService = new TwPdfSvgAttachmentService(_fontExtra);
            _rasterService = new TwPdfRasterService();
        }

        // ---- File I/O passthroughs (no Spire/PDF dependency at all) --------------------------------

        /// <summary>
        /// Resolves <paramref name="fileName"/> against <paramref name="rootDir"/> and rejects the result
        /// if it escapes that root (e.g. via "..\..\" or a rooted/absolute fileName, which Path.Combine
        /// otherwise honors outright). ReadFromRoot/WritrToRoot are meant to stay confined to the app's
        /// working directory - without this check, a caller (now or once these are actually wired up to
        /// a controller) could pass a fileName that reads or overwrites an arbitrary file on the host.
        /// WritrToPath is intentionally NOT routed through this helper: its whole point is accepting a
        /// full, caller-controlled path, so root-confinement doesn't apply there.
        /// </summary>
        // internal (not private): TwPdfSvgAttachmentService.DrawSVGOnPDF1 has the exact same
        // root-escape problem and reuses this rather than duplicating the check.
        internal static string ResolveWithinRoot(string rootDir, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("fileName must not be empty.", nameof(fileName));

            string fullRoot = Path.GetFullPath(rootDir);
            string fullTarget = Path.GetFullPath(Path.Combine(fullRoot, fileName));

            bool withinRoot = fullTarget.Equals(fullRoot, StringComparison.OrdinalIgnoreCase)
                || fullTarget.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

            if (!withinRoot)
                throw new UnauthorizedAccessException($"'{fileName}' resolves outside the allowed root directory.");

            return fullTarget;
        }

        public byte[]? ReadFromRoot(string fileName)
        {
            try
            {
                string dir = Directory.GetCurrentDirectory();
                return File.ReadAllBytes(ResolveWithinRoot(dir, fileName));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"ReadFromRoot('{fileName}') failed: {ex.Message}");
                return null;
            }
        }

        public int WritrToRoot(byte[] bytes, string fileName)
        {
            try
            {
                string dir = Directory.GetCurrentDirectory();
                File.WriteAllBytes(ResolveWithinRoot(dir, fileName), bytes);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"WritrToRoot('{fileName}') failed: {ex.Message}");
                return 1;
            }
        }

        public int WritrToPath(byte[] bytes, string pathName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(pathName))
                    throw new ArgumentException("pathName must not be empty.", nameof(pathName));

                File.WriteAllBytes(pathName, bytes);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"WritrToPath('{pathName}') failed: {ex.Message}");
                return 1;
            }
        }

        /// <summary>Trivial passthrough ??kept only for ISpireService signature compatibility.</summary>
        public byte[] UseStreamReader(MemoryStream stream)
        {
            return stream.ToArray();
        }

        private PdfReader OpenReader(byte[] pdfFile, string ownerPass = "")
        {
            try
            {
                return new PdfReader(pdfFile);
            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                return new PdfReader(pdfFile, System.Text.Encoding.UTF8.GetBytes(ownerPass));
            }
        }

        // ---- Rubber stamp at an explicit rectangle (no field lookup) --------------------------------

        /// <summary>
        /// Stamps a rounded "text / ROC date" rubber stamp at an explicit rectangle on a page.
        /// <paramref name="nPage"/> and <paramref name="rectangle"/> use Spire's conventions: nPage is
        /// 0-based, and rectangle.Y is measured down from the page's top edge ??both are converted to
        /// PDF's 1-based pages / bottom-up Y here.
        /// </summary>
        public byte[] AddRubberStamp(byte[] pdfFile, string ownerPass, string text, int nPage, RectangleF rectangle, string fontface = "標楷體")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    int pageIndex = nPage + 1; // Spire pages are 0-based; twSharp/iText pages are 1-based
                    // Previously returned pdfFile unstamped with no error on an out-of-range page - a
                    // caller checking only "did I get bytes back" would believe the stamp was applied.
                    if (pageIndex < 1 || pageIndex > reader.NumberOfPages)
                        throw new ArgumentOutOfRangeException(nameof(nPage), nPage,
                            $"Page {nPage} (0-based) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                    Rectangle pageSize = reader.GetPageSize(pageIndex);
                    float ury = pageSize.Height - rectangle.Y; // Spire's top-down Y -> PDF bottom-up Y
                    Rectangle stampRect = new Rectangle(rectangle.X, ury - rectangle.Height, rectangle.X + rectangle.Width, ury);

                    DrawStamp(stamper, pageIndex, stampRect, text, fontface);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Draws the rounded-rectangle "text / ROC date" stamp used by the AddRubberStamp* family into
        /// <paramref name="stampRect"/> on <paramref name="pageIndex"/> (1-based). Shared with
        /// DynamicStampServiceTw.TwPdfStampService's field-based stamp methods conceptually, kept here as
        /// its own copy so this file has no compile-time dependency on that one (both are small).
        /// </summary>
        private void DrawStamp(PdfStamper stamper, int pageIndex, Rectangle stampRect, string text, string fontface)
        {
            string sText = text;
            DateTime dt = DateTime.Now;
            string sDate = (dt.Year - 1911) + "/" + dt.ToString("MM/dd HH:mm");

            BaseFont baseFont = _fontExtra.GetBaseFont(fontface);
            float width = stampRect.Width;
            float height = stampRect.Height;

            PdfContentByte canvas = stamper.GetOverContent(pageIndex);
            PdfTemplate template = canvas.CreateTemplate(width, height);

            Color stampColor = new Color(255, 47, 47);
            template.RoundRectangle(0, 0, width, height, 5);
            template.SetColorStroke(stampColor);
            template.SetColorFill(stampColor);
            template.Stroke();

            float fontSizeText = _fontExtra.CalculateFontSizeToFit0(sText, fontface, width, height * 0.6f, 11f, 4f);
            float fontSizeDate = _fontExtra.CalculateFontSizeToFit0(sDate, fontface, width, height * 0.4f, 7f, 3f);

            template.BeginText();
            template.SetFontAndSize(baseFont, fontSizeText);
            ColumnText.ShowTextAligned(template, Element.ALIGN_CENTER,
                new Phrase(sText, new Font(baseFont, fontSizeText, Font.BOLD)),
                width / 2, height * 0.6f, 0);
            template.SetFontAndSize(baseFont, fontSizeDate);
            template.ShowTextAligned(Element.ALIGN_CENTER, sDate, width / 2, height * 0.15f, 0);
            template.EndText();

            PdfAnnotation rubberStamp = PdfAnnotation.CreateStamp(stamper.Writer, stampRect, "", "RubberStamp");
            rubberStamp.Flags = PdfAnnotation.FLAGS_NOROTATE | PdfAnnotation.FLAGS_LOCKED | PdfAnnotation.FLAGS_PRINT;
            rubberStamp.SetAppearance(PdfAnnotation.APPEARANCE_NORMAL, template);
            stamper.AddAnnotation(rubberStamp, pageIndex);
        }

        // ---- Basic AcroForm field operations ---------------------------------------------------------

        /// <summary>
        /// Flattens (burns into the page content, removing interactivity) a single named form field.
        /// Spire's version flattens only that one field via reflection; iText's AcroFields.SetFieldProperty
        /// with "setflags"/PartialFormFlattening isn't a direct match, so this uses the field-scoped
        /// overload of PdfStamper's FormFlattening via PartialFormFlattening, which is the standard
        /// iText idiom for "flatten just this field."
        /// </summary>
        public byte[] FlattenAField(byte[] pdfFile, string ownerPass, string fieldName)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    AcroFields fields = stamper.AcroFields;
                    // Previously returned pdfFile unflattened with no error when the field name didn't
                    // exist - indistinguishable from a successful flatten to a caller that just checks
                    // "did I get bytes back".
                    if (fields == null || !fields.Fields.ContainsKey(fieldName))
                        throw new KeyNotFoundException($"Field '{fieldName}' was not found on this PDF's AcroForm.");

                    stamper.PartialFormFlattening(fieldName);
                    stamper.FormFlattening = true;
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Removes a form field by name (and, if given, restricted to fields whose runtime type name
        /// contains <paramref name="fieldType"/> ??matching Spire's loose "type name contains" filter;
        /// twSharp's AcroFields doesn't expose per-widget CLR type names the way Spire's reflection-based
        /// field wrappers do, so this ignores fieldType and just removes by name, since in the Spire
        /// version fieldType is optional and most callers pass "").
        /// </summary>
        public byte[] DeletePDFFormField(byte[] pdfFile, string ownerPass, string fieldName, string fieldType = "")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    AcroFields fields = stamper.AcroFields;
                    if (fields != null && fields.Fields.ContainsKey(fieldName))
                    {
                        fields.RemoveField(fieldName);
                    }
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Adds an (empty, unsigned) signature form field at an explicit rectangle on a page.
        /// <paramref name="nPage"/> is 0-based and <paramref name="bound"/> is top-down (Spire conventions),
        /// converted to PDF space the same way AddRubberStamp does.
        /// </summary>
        public byte[] AddSignatureField(byte[] pdfFile, string ownerPass, int nPage, string fieldName, RectangleF bound)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    int pageIndex = nPage + 1;
                    if (pageIndex < 1 || pageIndex > reader.NumberOfPages)
                        throw new ArgumentOutOfRangeException(nameof(nPage), nPage,
                            $"Page {nPage} (0-based) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                    Rectangle pageSize = reader.GetPageSize(pageIndex);
                    float ury = pageSize.Height - bound.Y;
                    Rectangle fieldRect = new Rectangle(bound.X, ury - bound.Height, bound.X + bound.Width, ury);

                    PdfFormField sigField = PdfFormField.CreateSignature(stamper.Writer);
                    sigField.FieldName = fieldName;
                    sigField.SetWidget(fieldRect, PdfAnnotation.HIGHLIGHT_OUTLINE);
                    sigField.Put(PdfName.MK, new PdfBorderDictionary(1.0f, PdfBorderDictionary.STYLE_SOLID));
                    sigField.Border = new PdfBorderArray(0, 0, 1);

                    stamper.AddAnnotation(sigField, pageIndex);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        // ---- Merge / permissions -----------------------------------------------------------------------

        /// <summary>Concatenates PDFs in order into a single output PDF, using iText's PdfCopy.</summary>
        public byte[]? MerggePDF(List<byte[]> pdfFiles, string ownerPass = "")
        {
            if (pdfFiles == null || pdfFiles.Count == 0) return null;

            MemoryStream ms = new MemoryStream();
            Document document = new Document();
            PdfCopy copy = new PdfCopy(document, ms);
            document.Open();
            try
            {
                foreach (byte[] pdfBytes in pdfFiles)
                {
                    PdfReader reader = OpenReader(pdfBytes, ownerPass);
                    try
                    {
                        for (int page = 1; page <= reader.NumberOfPages; page++)
                        {
                            copy.AddPage(copy.GetImportedPage(reader, page));
                        }
                    }
                    finally
                    {
                        reader.Close();
                    }
                }
            }
            finally
            {
                document.Close(); // flushes and closes the underlying PdfCopy/writer too
            }
            return ms.ToArray();
        }

        /// <summary>
        /// Encrypts the PDF with no user (open) password but an owner/permission password, and no
        /// permissions granted ??matches Spire's MakeReadonly (PdfPermissionsFlags.None).
        /// </summary>
        /// <remarks>
        /// SECURITY: <paramref name="strPermissionPassword"/> defaults to the well-known literal "123",
        /// matching Spire's own MakeReadonly default (Common\Spire.pdf\DynamicStampService.cs) so this stays
        /// a drop-in replacement - the default is NOT new to this port and isn't changed here to avoid
        /// silently diverging from documented Spire-compatible behavior. Callers that actually need the
        /// permission password to protect anything should pass their own value explicitly; relying on the
        /// default protects the PDF with a password anyone can guess. WarnIfWeakPassword logs (does not
        /// block) when the default/empty value reaches here, so this is visible in production logs.
        /// </remarks>
        public byte[]? MakeReadonly(byte[] pdfFile, string ownerPass = "", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY")
        {
            WarnIfWeakPassword(nameof(MakeReadonly), nameof(strPermissionPassword), strPermissionPassword);
            return EncryptInternal(pdfFile, ownerPass, "", strPermissionPassword, 0);
        }

        /// <summary>
        /// Encrypts the PDF with both a user (open) password and an owner/permission password, and no
        /// permissions granted ??matches Spire's MakeEncrypted (PdfPermissionsFlags.None).
        /// </summary>
        /// <remarks>
        /// SECURITY: see the identical remark on <see cref="MakeReadonly"/> - both password parameters
        /// default to "123" for Spire-compatibility, not because it's a safe default.
        /// </remarks>
        public byte[]? MakeEncrypted(byte[] pdfFile, string ownerPass = "", string strPassword = "REDACTED_CONFIGURE_LOCALLY", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY")
        {
            WarnIfWeakPassword(nameof(MakeEncrypted), nameof(strPassword), strPassword);
            WarnIfWeakPassword(nameof(MakeEncrypted), nameof(strPermissionPassword), strPermissionPassword);
            return EncryptInternal(pdfFile, ownerPass, strPassword, strPermissionPassword, 0);
        }

        /// <summary>Logs (does not throw/block) when a caller is about to encrypt a PDF with the well-known
        /// default password "123" or an empty password - both are effectively no protection at all.</summary>
        private static void WarnIfWeakPassword(string methodName, string paramName, string password)
        {
            if (password == "123" || string.IsNullOrEmpty(password))
            {
                Console.Error.WriteLine(
                    $"{methodName}: '{paramName}' was left at its default (\"123\"/empty). This provides no " +
                    "real protection - pass an explicit, unguessable password if this PDF actually needs to be secured.");
            }
        }

        private byte[]? EncryptInternal(byte[] pdfFile, string sourceOwnerPass, string userPassword, string ownerPassword, int permissions)
        {
            PdfReader reader = OpenReader(pdfFile, sourceOwnerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfEncryptor.Encrypt(
                    reader,
                    ms,
                    /*strength128Bits*/ true,
                    userPassword,
                    ownerPassword,
                    permissions);
            }
            finally
            {
                reader.Close();
            }
            return ms.ToArray();
        }

        // ---- Watermark -----------------------------------------------------------------------------

        /// <summary>
        /// Draws a diagonal, semi-transparent watermark across every page ??matches Spire's
        /// AddLayerWatermark, using PdfGState for the transparency instead of Spire's PdfCanvas.SetTransparency.
        /// </summary>
        public byte[] AddLayerWatermark(byte[] pdfFile, string ownerPass = "", float fontHeightH = 48, string watermarkText = "CONFIDENTIAL", string fontface = "新細明體")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    BaseFont baseFont = _fontExtra.GetBaseFont(fontface);
                    PdfGState gState = new PdfGState();
                    gState.FillOpacity = 0.4f;
                    gState.StrokeOpacity = 0.4f;

                    for (int page = 1; page <= reader.NumberOfPages; page++)
                    {
                        Rectangle pageSize = reader.GetPageSize(page);
                        PdfContentByte canvas = stamper.GetOverContent(page);

                        canvas.SaveState();
                        canvas.SetGState(gState);
                        canvas.BeginText();
                        canvas.SetFontAndSize(baseFont, fontHeightH);
                        canvas.SetColorFill(new Color(0, 0, 139)); // DarkBlue, matches PdfBrushes.DarkBlue
                        ColumnText.ShowTextAligned(canvas, Element.ALIGN_CENTER,
                            new Phrase(watermarkText, new Font(baseFont, fontHeightH)),
                            pageSize.Width / 2, pageSize.Height / 2, 45);
                        canvas.EndText();
                        canvas.RestoreState();
                    }
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        // ---- Simple redaction (white-out, no content reflow) -----------------------------------------

        /// <summary>
        /// Paints a solid white rectangle over the given area ??Spire's BlankRect went further and also
        /// called RemoveRectEx to strip the underlying content from the page (not yet ported; see the
        /// header comment), so this covers the visible-appearance part only for now. <paramref name="nPage"/>
        /// is 0-based and <paramref name="rectangle"/> is top-down, matching Spire's conventions.
        /// </summary>
        public byte[]? BlankRect(byte[] pdfFile, string ownerPass, int nPage, RectangleF rectangle)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    int pageIndex = nPage + 1;
                    if (pageIndex < 1 || pageIndex > reader.NumberOfPages)
                        throw new ArgumentOutOfRangeException(nameof(nPage), nPage,
                            $"Page {nPage} (0-based) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                    Rectangle pageSize = reader.GetPageSize(pageIndex);
                    float y = pageSize.Height - rectangle.Y - rectangle.Height; // top-down -> bottom-up

                    PdfContentByte canvas = stamper.GetOverContent(pageIndex);
                    canvas.SaveState();
                    canvas.SetColorFill(new Color(255, 255, 255));
                    canvas.Rectangle(rectangle.X, y, rectangle.Width, rectangle.Height);
                    canvas.Fill();
                    canvas.RestoreState();
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        // ---- Field inspection -------------------------------------------------------------------------

        /// <summary>
        /// Returns a field's bounding rectangle in Spire's coordinate convention (top-down: Y measured
        /// from the page's top edge), for drop-in compatibility with code that consumed Spire's
        /// GetPDFFormFieldPosition. <paramref name="fieldType"/> is accepted for signature compatibility
        /// but ignored (see DeletePDFFormField's note on why Spire's per-widget CLR type filtering doesn't
        /// have a direct twSharp/AcroFields equivalent).
        /// </summary>
        public RectangleF GetPDFFormFieldPosition(byte[] pdfFile, string ownerPass, string fieldName, string fieldType = "")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                if (fields == null || !fields.Fields.ContainsKey(fieldName))
                    return new RectangleF(0, 0, 0, 0);

                float[] pos = fields.GetFieldPositions(fieldName);
                if (pos == null || pos.Length < 5)
                    return new RectangleF(0, 0, 0, 0);

                int pageIndex = (int)pos[0];
                float llx = pos[1], lly = pos[2], urx = pos[3], ury = pos[4];
                Rectangle pageSize = reader.GetPageSize(pageIndex);

                float x = llx;
                float y = pageSize.Height - ury; // PDF bottom-up ury -> Spire top-down Y
                float width = urx - llx;
                float height = ury - lly;
                return new RectangleF(x, y, width, height);
            }
            finally
            {
                reader.Close();
            }
        }

        public bool IsField(byte[] pdfFile, string ownerPass, string fieldName)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                return fields != null && fields.Fields.ContainsKey(fieldName);
            }
            finally
            {
                reader.Close();
            }
        }

        public string GetFieldValue(byte[] pdfFile, string ownerPass, string fieldName)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                if (fields == null || !fields.Fields.ContainsKey(fieldName))
                    return "";
                return fields.GetField(fieldName) ?? "";
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>
        /// Returns a field's bounding rectangle in PDF space (bottom-up Y, unlike GetPDFFormFieldPosition's
        /// Spire-style top-down Y ??kept as PDF space here since GetFieldBound has no direct Spire-parity
        /// requirement driving a specific convention). Unlike Spire's GetFieldBound, which only returns a
        /// value for TextBox/CheckBox fields and null for every other field type (a Spire-specific
        /// limitation ??twSharp's AcroFields doesn't expose per-widget CLR type names to replicate that
        /// filter), this returns bounds for any field type.
        /// </summary>
        public RectangleF? GetFieldBound(byte[] pdfFile, string ownerPass, string fieldName)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                if (fields == null || !fields.Fields.ContainsKey(fieldName))
                    return null;

                float[] pos = fields.GetFieldPositions(fieldName);
                if (pos == null || pos.Length < 5)
                    return null;

                float llx = pos[1], lly = pos[2], urx = pos[3], ury = pos[4];
                return new RectangleF(llx, lly, urx - llx, ury - lly);
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>
        /// Lists every form field as "(fieldName): value" strings. Spire's version formats each entry as
        /// "(TypeName_fieldName): value" and filters by matching <paramref name="fieldType"/> against the
        /// field's CLR type name ??twSharp's AcroFields doesn't expose per-widget type names that way, so
        /// <paramref name="fieldType"/> is accepted but ignored here (most callers pass "").
        /// </summary>
        public List<string> GetPDFFormFields(byte[] pdfFile, string ownerPass, string fieldType = "")
        {
            List<string> outList = new List<string>();
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                if (fields == null) return outList;

                foreach (string fieldName in fields.Fields.Keys)
                {
                    string value = fields.GetField(fieldName) ?? "";
                    outList.Add("(" + fieldName + "): " + value);
                }
            }
            finally
            {
                reader.Close();
            }
            return outList;
        }

        /// <summary>Counts form fields. <paramref name="fieldType"/> is accepted for signature compatibility
        /// but ignored (see GetPDFFormFields for why).</summary>
        public int GetPDFFormFieldCounts(byte[] pdfFile, string ownerPass, string fieldType = "")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                return fields == null ? 0 : fields.Fields.Count;
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>
        /// Adds a push-button annotation that opens <paramref name="strURL"/> when clicked (a "go to URL"
        /// action, matching what Spire's AddSubmitButton actually does ??despite the name, it's a URL
        /// launcher, not a real PDF form-submit-to-server action).
        /// <paramref name="pageIndex"/> is 0-based (-1 means "last page", matching Spire), and
        /// <paramref name="rectangle"/> is top-down; Y of exactly -1 or -2 gets the same "bottom-left" /
        /// "bottom-right-ish anchored" special-casing Spire's version had, translated to PDF space.
        /// </summary>
        public byte[] AddSubmitButton(byte[] pdfFile, string ownerPass, int pageIndex, RectangleF rectangle, string strURL)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    int pageNum = pageIndex == -1 ? reader.NumberOfPages : pageIndex + 1;
                    if (pageNum < 1 || pageNum > reader.NumberOfPages)
                        throw new ArgumentOutOfRangeException(nameof(pageIndex), pageIndex,
                            $"Page {pageIndex} (0-based, -1 = last page) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                    Rectangle pageSize = reader.GetPageSize(pageNum);
                    float buttonWidth = 80f;
                    float buttonHeight = 16f;
                    float buttonX = (pageSize.Width - buttonWidth) / 2;

                    RectangleF bounds = rectangle;
                    if (bounds.Y == -1.0f) bounds = new RectangleF(buttonX, 10, buttonWidth, buttonHeight);
                    else if (bounds.Y == -2.0f) bounds = new RectangleF(buttonX, pageSize.Height - 10 - buttonHeight, buttonWidth, buttonHeight);

                    string url = string.IsNullOrEmpty(strURL) ? "https://www.chinatimes.com/?chdtv" : strURL;

                    // bounds here is already effectively PDF-space bottom-up when it came from the -1/-2
                    // special cases above; when the caller passes an explicit rectangle it's assumed to
                    // already be in PDF space too, since Spire's own special-casing only kicked in for
                    // those two sentinel values and otherwise used the rectangle as-is.
                    Rectangle buttonRect = new Rectangle(bounds.X, bounds.Y, bounds.X + bounds.Width, bounds.Y + bounds.Height);

                    PdfFormField button = PdfFormField.CreatePushButton(stamper.Writer);
                    button.FieldName = "submit_" + Guid.NewGuid().ToString("N");
                    button.SetWidget(buttonRect, PdfAnnotation.HIGHLIGHT_INVERT);
                    button.MKBackgroundColor = new Color(255, 165, 0); // matches Color.Orange in the Spire version
                    button.MKNormalCaption = "Submit";
                    button.Border = new PdfBorderArray(0, 0, 1);
                    button.SetAdditionalActions(PdfName.U, new PdfAction(url)); // "U" = mouse-up

                    stamper.AddAnnotation(button, pageNum);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Lists fields whose name starts with (or, if <paramref name="bInclusive"/> is false, does NOT
        /// start with) <paramref name="fieldNameStartWith"/> as <see cref="RectPlacement"/> DTOs ??matches
        /// Spire's GetPDFFormFieldInfo. Two differences from the Spire version, both because twSharp's
        /// AcroFields doesn't expose per-widget CLR type names or JS calculate-actions the way Spire's field
        /// wrappers do: <paramref name="fieldType"/> is accepted but ignored (<c>Description</c> is left
        /// empty instead of a type name), and <c>JSScript</c> is always empty (JS calculate-action extraction
        /// is deferred ??see DynamicProc/CopyFieldsFromPDF in the header comment). <c>Value</c> uses
        /// AcroFields.GetField directly rather than the deferred GetFieldData. The Spire version also drops
        /// flattened fields when <paramref name="bInclusive"/> is false; that has no equivalent here since a
        /// truly flattened field no longer appears in AcroFields at all.
        /// </summary>
        public List<RectPlacement> GetPDFFormFieldInfo(byte[] pdfFile, string ownerPass, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, bool bInclusive = true, bool bExact = false)
        {
            List<RectPlacement> result = new List<RectPlacement>();
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                AcroFields fields = reader.AcroFields;
                if (fields == null) return result;

                foreach (string name in fields.Fields.Keys)
                {
                    bool select = bExact
                        ? (bInclusive ? name == fieldNameStartWith : name != fieldNameStartWith)
                        : (bInclusive ? name.StartsWith(fieldNameStartWith) : !name.StartsWith(fieldNameStartWith));
                    if (!select) continue;

                    float[] pos = fields.GetFieldPositions(name);
                    if (pos == null || pos.Length < 5) continue;

                    int pageIndex = (int)pos[0];
                    float llx = pos[1], lly = pos[2], urx = pos[3], ury = pos[4];
                    Rectangle pageSize = reader.GetPageSize(pageIndex);

                    result.Add(new RectPlacement
                    {
                        Left = llx,
                        Top = pageSize.Height - ury, // PDF bottom-up ury -> Spire-style top-down Top
                        Width = urx - llx,
                        Height = ury - lly,
                        Page = pageIndex - 1, // 0-based, matching Spire's page loop
                        Chapter = nChapter,
                        Label = name,
                        VolumnName = vName,
                        Description = "",
                        Value = fields.GetField(name) ?? "",
                        JSScript = "",
                    });
                }
            }
            finally
            {
                reader.Close();
            }
            return result;
        }

        /// <summary>Runs GetPDFFormFieldInfo once per ";"-separated prefix in <paramref name="fieldNameStartWith"/>
        /// and concatenates the results ??matches Spire's GetPDFFormFieldInfoEx.</summary>
        public List<RectPlacement> GetPDFFormFieldInfoEx(byte[] pdfFile, string ownerPass, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, bool bInclusive = true)
        {
            List<RectPlacement> result = new List<RectPlacement>();
            foreach (string prefix in fieldNameStartWith.Split(';'))
            {
                result.AddRange(GetPDFFormFieldInfo(pdfFile, ownerPass, prefix, fieldType, vName, nChapter, bInclusive));
            }
            return result;
        }

        // ---- Form filling -----------------------------------------------------------------------------

        /// <summary>
        /// Fills form fields from a flat list of (name, type, value) attributes ??matches Spire's
        /// FillPDFForm(byte[], List&lt;FieldAttribute&gt;, bool). For each field actually present in the PDF,
        /// picks the first entry in <paramref name="listFields"/> whose Name matches and whose Type is either
        /// null or equal to the field's expected Spire-style type name ("TextBox", "ListBox", "ComboBox",
        /// "RadioButton", "CheckBox", "Button", "Signature") ??same lookup semantics as Spire's own
        /// List.First(...) call. See the file header for the value-convention mapping notes and what's
        /// deliberately different from Spire here (no font auto-fit step; Signature entries are skipped).
        /// </summary>
        public byte[] FillPDFForm(byte[] pdfFile, string ownerPass, List<FieldAttribute> listFields, bool forPartialFilled = false)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    AcroFields fields = stamper.AcroFields;
                    if (fields != null && listFields != null)
                    {
                        foreach (string fieldName in fields.Fields.Keys)
                        {
                            int ftype = fields.GetFieldType(fieldName);
                            string? expectedType = ExpectedTypeNameList(ftype);
                            if (expectedType == null) continue;

                            FieldAttribute? match = null;
                            foreach (FieldAttribute fa in listFields)
                            {
                                if (fa.Name == fieldName && (fa.Type == null || fa.Type == expectedType))
                                {
                                    match = fa;
                                    break;
                                }
                            }
                            if (match == null) continue;

                            ApplyFieldValue(fields, fieldName, ftype, match, forPartialFilled);
                        }
                    }
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Fills form fields from a name-keyed dictionary of attributes ??matches Spire's
        /// FillPDFForm(byte[], FieldAttributeContainer, bool). Same value-convention mapping as the
        /// List&lt;FieldAttribute&gt; overload above, except (matching Spire's own container-overload code,
        /// which used slightly different Type strings than its list-overload sibling) the expected Type
        /// name for radio buttons is "RadioButtonList" (not "RadioButton") and for signatures is
        /// "PdfSignature" (not "Signature").
        /// </summary>
        public byte[] FillPDFForm(byte[] pdfFile, string ownerPass, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    AcroFields fields = stamper.AcroFields;
                    Dictionary<string, FieldAttribute>? dic = fieldAttributeContainer?.dic;
                    if (fields != null && dic != null)
                    {
                        foreach (string fieldName in fields.Fields.Keys)
                        {
                            if (!dic.TryGetValue(fieldName, out FieldAttribute? match) || match == null) continue;

                            int ftype = fields.GetFieldType(fieldName);
                            string? expectedType = ExpectedTypeNameContainer(ftype);
                            if (expectedType == null) continue;
                            if (!(match.Type == null || match.Type == expectedType)) continue;

                            ApplyFieldValue(fields, fieldName, ftype, match, forPartialFilled);
                        }
                    }
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        public byte[] FillPDFFormEx(byte[] pdfFile, string ownerPass, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false)
        {
            // 每次呼叫使用新的文件實例，避免狀態污染
            var doc = new twDocument();
            doc.OpenEdit(pdfFile, ownerPass);
            doc.FillPDFFormTextBox(
                null,
                fieldAttributeContainer,
                false,
                8.5f,
                "細明體");

            return doc.GetFinalBytes();
        }


        private static string? ExpectedTypeNameList(int ftype)
        {
            switch (ftype)
            {
                case AcroFields.FIELD_TYPE_TEXT: return "TextBox";
                case AcroFields.FIELD_TYPE_LIST: return "ListBox";
                case AcroFields.FIELD_TYPE_COMBO: return "ComboBox";
                case AcroFields.FIELD_TYPE_RADIOBUTTON: return "RadioButton";
                case AcroFields.FIELD_TYPE_CHECKBOX: return "CheckBox";
                case AcroFields.FIELD_TYPE_PUSHBUTTON: return "Button";
                case AcroFields.FIELD_TYPE_SIGNATURE: return "Signature";
                default: return null;
            }
        }

        private static string? ExpectedTypeNameContainer(int ftype)
        {
            switch (ftype)
            {
                case AcroFields.FIELD_TYPE_TEXT: return "TextBox";
                case AcroFields.FIELD_TYPE_LIST: return "ListBox";
                case AcroFields.FIELD_TYPE_COMBO: return "ComboBox";
                case AcroFields.FIELD_TYPE_RADIOBUTTON: return "RadioButtonList";
                case AcroFields.FIELD_TYPE_CHECKBOX: return "CheckBox";
                case AcroFields.FIELD_TYPE_PUSHBUTTON: return "Button";
                case AcroFields.FIELD_TYPE_SIGNATURE: return "PdfSignature";
                default: return null;
            }
        }

        /// <summary>Applies one resolved FieldAttribute to its field, dispatching on AcroFields' own field
        /// type constant (the caller has already matched Name + Type, so no further filtering happens here).</summary>
        private void ApplyFieldValue(AcroFields fields, string fieldName, int ftype, FieldAttribute attr, bool forPartialFilled)
        {
            if (attr.Value == null) return;

            switch (ftype)
            {
                case AcroFields.FIELD_TYPE_TEXT:
                    // Spire's version skipped already-filled text fields under forPartialFilled by checking
                    // both a prior Flatten flag and a non-empty value; there's no persistent Flatten state
                    // to inspect on a freshly-loaded document here, so this checks the current value only.
                    if (forPartialFilled && !string.IsNullOrEmpty(fields.GetField(fieldName))) return;
                    fields.SetField(fieldName, attr.Value);
                    break;

                case AcroFields.FIELD_TYPE_COMBO:
                    SetChoiceFieldByIndices(fields, fieldName, attr.Value, multiSelect: false);
                    break;

                case AcroFields.FIELD_TYPE_LIST:
                    SetChoiceFieldByIndices(fields, fieldName, attr.Value, multiSelect: true);
                    break;

                case AcroFields.FIELD_TYPE_RADIOBUTTON:
                    SetRadioButtonByIndex(fields, fieldName, attr.Value);
                    break;

                case AcroFields.FIELD_TYPE_CHECKBOX:
                    SetCheckBox(fields, fieldName, attr.Value);
                    break;

                case AcroFields.FIELD_TYPE_PUSHBUTTON:
                    // Matches Spire's btnField.Text = v.Value (sets the button's caption, not its value).
                    PushbuttonField? pb = fields.GetNewPushbuttonFromField(fieldName);
                    if (pb != null)
                    {
                        pb.Text = attr.Value;
                        fields.ReplacePushbuttonField(fieldName, pb.Field);
                    }
                    break;

                case AcroFields.FIELD_TYPE_SIGNATURE:
                    // Not ported: Spire embedded a full digital signature here from a comma-joined
                    // "certPath,password[,base64Image]" value string. Use
                    // TwPdfSigningService.DigitalSign/DigitalSignBytes for real signing instead.
                    break;
            }
        }

        /// <summary>
        /// Selects list/combo options given Spire-style comma-separated zero-based option indices, mapped to
        /// each option's export value via AcroFields.GetListOptionExport (Spire addressed options by index
        /// on its own field wrapper; AcroFields addresses them by export-value string, so the mapping happens
        /// here). Combo fields use only the first index ??PDF combo fields are inherently single-select,
        /// unlike Spire's ComboBox.SelectedIndex, which oddly accepted an array.
        /// </summary>
        private void SetChoiceFieldByIndices(AcroFields fields, string fieldName, string value, bool multiSelect)
        {
            if (string.IsNullOrEmpty(value)) return;
            string[] options = fields.GetListOptionExport(fieldName);
            if (options == null || options.Length == 0) return;

            List<string> selected = new List<string>();
            foreach (string token in value.Split(','))
            {
                if (int.TryParse(token.Trim(), out int idx) && idx >= 0 && idx < options.Length)
                    selected.Add(options[idx]);
            }
            if (selected.Count == 0) return;

            if (multiSelect)
                fields.SetListSelection(fieldName, selected.ToArray());
            else
                fields.SetField(fieldName, selected[0]);
        }

        /// <summary>
        /// Selects a radio button widget by its Spire-style zero-based index within the field's /Kids array,
        /// mapped to that widget's "on" appearance-state name ??AcroFields.SetField addresses radio buttons
        /// by state name, not index.
        /// </summary>
        private void SetRadioButtonByIndex(AcroFields fields, string fieldName, string value)
        {
            if (!int.TryParse(value, out int index)) return;
            AcroFields.Item item = fields.GetFieldItem(fieldName);
            if (item == null || index < 0 || index >= item.Size) return;

            string? onState = GetWidgetOnState(item.GetWidget(index));
            if (onState == null) return;

            fields.SetField(fieldName, onState);
        }

        /// <summary>Sets/clears a checkbox using AcroFields' "Off" / on-state-name convention, from Spire's
        /// loose "true"/"1" truthy value string.</summary>
        private void SetCheckBox(AcroFields fields, string fieldName, string value)
        {
            bool isChecked = value != null && (value.ToLower() == "true" || value == "1");
            if (!isChecked)
            {
                fields.SetField(fieldName, "Off");
                return;
            }

            string onState = "Yes";
            string[] states = fields.GetAppearanceStates(fieldName);
            if (states != null)
            {
                foreach (string s in states)
                {
                    if (s != "Off") { onState = s; break; }
                }
            }
            fields.SetField(fieldName, onState);
        }

        /// <summary>Returns the non-"Off" key of a widget's /AP /N appearance-state dictionary ??i.e. the
        /// export-value name that represents that widget being "on" (checked/selected).</summary>
        private string? GetWidgetOnState(PdfDictionary widget)
        {
            PdfDictionary appDic = widget.GetAsDict(PdfName.AP);
            PdfDictionary? nDic = appDic?.GetAsDict(PdfName.N);
            if (nDic == null) return null;
            foreach (PdfName key in nDic.Keys)
            {
                string name = PdfName.DecodeName(key.ToString());
                if (name != "Off") return name;
            }
            return null;
        }

        // ---- Sign-zone extraction (page rasterization + field placement) ---------------------------------

        /// <summary>
        /// Renders every page of every chapter PDF to a JPEG data-URL and pairs each acroform field found by
        /// <see cref="GetPDFFormFieldInfo"/> with its pixel-space sign zone, for a client-side signing UI.
        /// Ported from Spire's SpireService.GetPDFFormToSign (see Common\Spire.pdf\DynamicStampService.cs on
        /// the NIECheck/NIBankECheck side) - rasterization now goes through TwPdfRasterService (PDFtoImage +
        /// SkiaSharp) instead of Spire's doc.SaveAsImage/System.Drawing, which is exactly the blocker this
        /// method was previously left un-ported for (see file header). Chapters are processed in parallel
        /// (matching Spire's own Parallel.For), then re-flattened into one continuously-numbered page list in
        /// chapter order.
        /// Kept deliberately bug-compatible with the original in one place: ImageDPIX is set twice (once to
        /// dpix, then again to dpiy) while ImageDPIY is never set - almost certainly a copy/paste typo in the
        /// original, left as-is here rather than silently changed. The per-chapter iPage++ counter is racy by
        /// construction (harmless - every page's final `page` number is overwritten by the sequential
        /// re-indexing pass below regardless). One deliberate fix vs. the original: the thumbnail-size guard
        /// was `thumbX > 10 &amp;&amp; thumbX > 10` (checking thumbX twice) - checking thumbY here instead,
        /// since that's clearly what was intended (same fix applied in GetPDFFormToSignEx below).
        /// </summary>
        public DataForSign GetPDFFormToSign(List<byte[]> pdfFiles, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200,
            int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign")
        {
            DataForSign result = new DataForSign
            {
                FieldNameStartWith = fieldNameStartWith,
                ShareID = ShareID,
                listAttachments = new List<string>()
            };

            List<PageForSign> listPageForSign = new List<PageForSign>();
            int iPage = 0;
            ConcurrentBag<List<PageForSign>> listPageForSignBag = new ConcurrentBag<List<PageForSign>>();
            object lockGetPDFFormToSign = new object();

            Parallel.For(0, pdfFiles.Count, chapter =>
            {
                int nChap = chapter;
                byte[] pdfFile;
                lock (lockGetPDFFormToSign)
                {
                    pdfFile = pdfFiles[chapter];
                }

                List<PageForSign> listPageForSignOne = new List<PageForSign>();

                List<RectPlacement> rp = GetPDFFormFieldInfo(pdfFile, /*ownerPass*/"", fieldNameStartWith, fieldType,
                    /*vName*/ vName, /*nChapter*/ nChap, bInclusive, /*bExact*/ false);
                List<string> attachments = _svgAttachmentService.GetAttachmentNames(pdfFile, /*ownerPass*/"");

                int iii = 0;
                foreach (var attachment in attachments)
                {
                    string str = $"chap{nChap}-index{iii}-{attachment}";
                    lock (lockGetPDFFormToSign) { result.listAttachments.Add(str); }
                }

                PdfReader reader = OpenReader(pdfFile, "");
                try
                {
                    int nPages = reader.NumberOfPages;
                    for (int iPage0 = 0; iPage0 < nPages; iPage0++)
                    {
                        PageForSign pageForSign = new PageForSign();
                        Rectangle pageSize = reader.GetPageSize(iPage0 + 1); // 1-based, matching GetPDFFormFieldInfo's own convention

                        using SKBitmap bitmap = _rasterService.ConvertPdfPageToImage(pdfFile, "", iPage0 + 1, dpix);

                        byte[] jpegBytes;
                        using (MemoryStream outStream = new MemoryStream())
                        {
                            bitmap.Encode(outStream, SKEncodedImageFormat.Jpeg, 90);
                            jpegBytes = outStream.ToArray();
                        }
                        pageForSign.imageData = ImageBytesToDataUrlBytes(jpegBytes);

                        if (thumbX > 10 && thumbY > 10)
                        {
                            //using SKBitmap? thumbBitmap = bitmap.Resize(new SKImageInfo(thumbX, thumbY), SKFilterQuality.High);
                            var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);
                            using SKBitmap? thumbBitmap = bitmap.Resize(new SKImageInfo(thumbX, thumbY), sampling);
                            if (thumbBitmap != null)
                            {
                                using MemoryStream thumbStream = new MemoryStream();
                                thumbBitmap.Encode(thumbStream, SKEncodedImageFormat.Jpeg, 90);
                                pageForSign.imageThumb = ImageBytesToDataUrlBytes(thumbStream.ToArray());
                            }
                        }

                        lock (lockGetPDFFormToSign) { pageForSign.page = iPage++; }
                        pageForSign.pageInChapter = iPage0;
                        pageForSign.chapter = nChap;
                        pageForSign.signZones = new List<SignZone>();

                        // 1/72 inch as unit in pdf
                        pageForSign.PDFPageWidth = pageSize.Width + 0.5f;
                        pageForSign.PDFPageHeight = pageSize.Height + 0.5f;
                        pageForSign.ImageWidth = bitmap.Width;
                        pageForSign.ImageHeight = bitmap.Height;
                        pageForSign.ImageDPIX = dpix;
                        pageForSign.ImageDPIX = dpiy; // sic - matches a copy/paste typo in the original, see summary above

                        float scaleX = pageForSign.ImageWidth / pageForSign.PDFPageWidth;
                        float scaleY = pageForSign.ImageHeight / pageForSign.PDFPageHeight;

                        var fieldList = rp.Where(e => e.Page == iPage0).ToList();
                        int fieldCount = 0;
                        foreach (var field in fieldList)
                        {
                            List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, /*ownerPass*/"", field.Label ?? "", "",
                                /*vName*/ "", /*nChapter*/ 0, /*bInclusive*/ true, /*bExact*/ true);

                            SignZone signZone = new SignZone();
                            foreach (var onePlacement in rp0)
                            {
                                signZone.Type = signZoneType; // "sign" default
                                signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                                signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                                signZone.FieldName = field.Label ?? "";
                                if (field.Top != onePlacement.Top) continue;
                                signZone.Top = (int)((field.Top ?? 0) * scaleY + 0.5);
                                if (field.Left != onePlacement.Left) continue;
                                signZone.Left = (int)((field.Left ?? 0) * scaleX + 0.5);
                                if (field.Width != onePlacement.Width) continue;
                                signZone.Width = (int)((field.Width ?? 0) * scaleX + 0.5);
                                if (field.Height != onePlacement.Height) continue;
                                signZone.Height = (int)((field.Height ?? 0) * scaleY + 0.5);
                                signZone.fieldTypeName = onePlacement.Description ?? "";
                                signZone.Value = onePlacement.Value;
                                signZone.ScaleX = scaleX;
                                signZone.ScaleY = scaleY;
                                signZone.JSScript = onePlacement.JSScript;
                                pageForSign.signZones.Add(signZone);
                            }
                            fieldCount++;
                        }

                        listPageForSignOne.Add(pageForSign);
                    }
                }
                finally
                {
                    reader.Close();
                }

                listPageForSignBag.Add(listPageForSignOne);
            });

            int pageIndex = 0;
            for (int chapter = 0; chapter < pdfFiles.Count; chapter++)
            {
                foreach (var pageList in listPageForSignBag)
                {
                    if (pageList.Count == 0) continue;
                    if (pageList[0].chapter == chapter)
                    {
                        foreach (var pageForSign1 in pageList)
                        {
                            pageForSign1.page = pageIndex;
                            foreach (var zone in pageForSign1.signZones)
                            {
                                var segs = zone.ItemID.Split('-');
                                segs[1] = $"page{pageIndex}";
                                zone.ItemID = segs[0] + "-" + segs[1] + "-" + segs[2];

                                var hintSegs = (zone.hint ?? "").Split('-');
                                if (hintSegs.Length >= 3)
                                {
                                    hintSegs[1] = $"{pageIndex}";
                                    zone.hint = hintSegs[0] + "-" + hintSegs[1] + "-" + hintSegs[2];
                                }
                            }
                            listPageForSign.Add(pageForSign1);
                            pageIndex++;
                        }
                    }
                }
            }

            result.listPageForSign = listPageForSign;
            return result;
        }

        /// <summary>
        /// Same idea as <see cref="GetPDFFormToSign"/> but for the "already-filled" signing flow: field
        /// placements come from each chapter's empty template (<paramref name="pdfEmptyFiles"/>, via
        /// GetPDFFormFieldInfoEx), while the rendered page image comes from the corresponding filled PDF
        /// (<paramref name="pdfFilledFiles"/>, paired up by list index/chapter number) so the signer sees
        /// their own entered data. Ported from Spire's SpireService.GetPDFFormToSignEx. Unlike
        /// GetPDFFormToSign this runs sequentially (matching the original, which used a plain foreach here
        /// rather than Parallel.For), so there's no re-indexing pass needed afterward - page/chapter numbers
        /// come out correctly ordered as each chapter is processed in turn.
        /// One deliberate fix vs. the original: the thumbnail-size guard was `thumbX > 10 &amp;&amp; thumbX > 10`
        /// (checking thumbX twice) in both Spire methods - checking thumbY here instead, since that's clearly
        /// what was intended. ImageDPIX being set twice (once to dpix, then again to dpiy) while ImageDPIY is
        /// never set is kept bug-compatible with the original, same as GetPDFFormToSign.
        /// </summary>
        public DataForSign GetPDFFormToSignEx(List<byte[]> pdfEmptyFiles, List<byte[]> pdfFilledFiles, string fieldNameStartWith, string fieldType = "",
            string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200,
            int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign")
        {
            DataForSign result = new DataForSign
            {
                FieldNameStartWith = fieldNameStartWith,
                ShareID = ShareID,
                listAttachments = new List<string>()
            };

            List<PageForSign> listPageForSign = new List<PageForSign>();
            int iPage = 0;
            int nChap = -1;

            foreach (var pdfFile in pdfEmptyFiles)
            {
                List<RectPlacement> rp = GetPDFFormFieldInfoEx(pdfFile, /*ownerPass*/"", fieldNameStartWith, fieldType,
                    /*vName*/ vName, /*nChapter*/ ++nChap, bInclusive);
                byte[] filledPdf = pdfFilledFiles[nChap];
                List<string> attachments = _svgAttachmentService.GetAttachmentNames(pdfFile, /*ownerPass*/"");

                int iii = 0;
                foreach (var attachment in attachments)
                {
                    string str = $"chap{nChap}-index{iii}-{attachment}";
                    result.listAttachments.Add(str);
                }

                PdfReader reader = OpenReader(pdfFile, "");
                try
                {
                    int nPages = reader.NumberOfPages;
                    for (int iPage0 = 0; iPage0 < nPages; iPage0++)
                    {
                        PageForSign pageForSign = new PageForSign();
                        Rectangle pageSize = reader.GetPageSize(iPage0 + 1); // empty pdf's page size, matching Spire's aPage = doc.Pages[iPage0]

                        using SKBitmap bitmap = _rasterService.ConvertPdfPageToImage(filledPdf, "", iPage0 + 1, dpix); // rasterize the FILLED pdf, matching Spire's docFilled.SaveAsImage

                        byte[] jpegBytes;
                        using (MemoryStream outStream = new MemoryStream())
                        {
                            bitmap.Encode(outStream, SKEncodedImageFormat.Jpeg, 90);
                            jpegBytes = outStream.ToArray();
                        }
                        pageForSign.imageData = ImageBytesToDataUrlBytes(jpegBytes);

                        if (thumbX > 10 && thumbY > 10)
                        {
                            //using SKBitmap? thumbBitmap = bitmap.Resize(new SKImageInfo(thumbX, thumbY), SKFilterQuality.High);
                            var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);
                            using SKBitmap? thumbBitmap = bitmap.Resize(new SKImageInfo(thumbX, thumbY), sampling);
                            if (thumbBitmap != null)
                            {
                                using MemoryStream thumbStream = new MemoryStream();
                                thumbBitmap.Encode(thumbStream, SKEncodedImageFormat.Jpeg, 90);
                                pageForSign.imageThumb = ImageBytesToDataUrlBytes(thumbStream.ToArray());
                            }
                        }

                        pageForSign.page = iPage++;
                        pageForSign.pageInChapter = iPage0;
                        pageForSign.chapter = nChap;
                        pageForSign.signZones = new List<SignZone>();

                        // 1/72 inch as unit in pdf
                        pageForSign.PDFPageWidth = pageSize.Width + 0.5f;
                        pageForSign.PDFPageHeight = pageSize.Height + 0.5f;
                        pageForSign.ImageWidth = bitmap.Width;
                        pageForSign.ImageHeight = bitmap.Height;
                        pageForSign.ImageDPIX = dpix;
                        pageForSign.ImageDPIX = dpiy; // sic - matches the same copy/paste typo as GetPDFFormToSign, see that method's doc comment

                        float scaleX = pageForSign.ImageWidth / pageForSign.PDFPageWidth;
                        float scaleY = pageForSign.ImageHeight / pageForSign.PDFPageHeight;

                        var fieldList = rp.Where(e => e.Page == iPage0).ToList();
                        int fieldCount = 0;
                        foreach (var field in fieldList)
                        {
                            List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, /*ownerPass*/"", field.Label ?? "", "",
                                /*vName*/ "", /*nChapter*/ 0, /*bInclusive*/ true, /*bExact*/ true);

                            SignZone signZone = new SignZone();
                            foreach (var onePlacement in rp0)
                            {
                                signZone.Type = signZoneType; // "sign" default
                                signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                                signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                                signZone.FieldName = field.Label ?? "";
                                if (field.Top != onePlacement.Top) continue;
                                signZone.Top = (int)((field.Top ?? 0) * scaleY + 0.5);
                                if (field.Left != onePlacement.Left) continue;
                                signZone.Left = (int)((field.Left ?? 0) * scaleX + 0.5);
                                if (field.Width != onePlacement.Width) continue;
                                signZone.Width = (int)((field.Width ?? 0) * scaleX + 0.5);
                                if (field.Height != onePlacement.Height) continue;
                                signZone.Height = (int)((field.Height ?? 0) * scaleY + 0.5);
                                signZone.fieldTypeName = onePlacement.Description ?? "";
                                signZone.Value = onePlacement.Value;
                                signZone.ScaleX = scaleX;
                                signZone.ScaleY = scaleY;
                                signZone.JSScript = onePlacement.JSScript;
                                pageForSign.signZones.Add(signZone);
                            }
                            fieldCount++;
                        }

                        listPageForSign.Add(pageForSign);
                    }
                }
                finally
                {
                    reader.Close();
                }
            }

            result.listPageForSign = listPageForSign;
            return result;
        }

        /// <summary>Matches Spire/UseJPEG's ImageToDataURL byte[] convention exactly ("data:image/jpg;base64,..."
        /// UTF8-encoded - note "image/jpg", not the technically-correct "image/jpeg" MIME type, kept as-is so
        /// any existing client-side parsing of PageForSign.imageData/imageThumb keeps working unchanged).</summary>
        private static byte[] ImageBytesToDataUrlBytes(byte[] jpegBytes)
        {
            string base64String = Convert.ToBase64String(jpegBytes);
            string str = "data:image/jpg;base64," + base64String;
            return System.Text.Encoding.UTF8.GetBytes(str);
        }
    }

    /// <summary>
    /// ?桐?蝪賢?????蝵?    /// </summary>
    public class RectPlacement
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// 雿蔭璅惜 靘??唾??偷摮? 撖拇鈭箇偷摮?        /// </summary>
        public string? Label { get; set; } = null!;
        /// <summary>
        /// 憿?隤芣???
        /// </summary>
        public string? Description { get; set; } = null!;
        /// <summary>
        /// The value of this field
        /// </summary>
        public string? Value { get; set; } = null!;

        public string? JSScript { get; set; } = null!;
        /// <summary>
        /// 璅∪?
        /// </summary>
        public int Mode { get; set; } = 0;
        /// <summary>
        /// ?臬?箏???        /// </summary>
        public bool Optional { get; set; } = true;

        #region Rect Position
        /// <summary>
        /// ?瑕?
        /// </summary>
        public string? VolumnName { get; set; } = null!;
        /// <summary>
        /// 蝡???        /// </summary>

        public int? Chapter { get; set; } = null!;
        /// <summary>
        /// ??        /// </summary>
        public int? Page { get; set; } = null!;
        /// <summary>
        /// ?詨??蝯?摨扳?
        /// </summary>
        public bool Relative { get; set; } = false;

        /// <summary>
        /// ?瑟敶Ｗ椰?漣璅?        /// </summary>
        public double? Left { get; set; } = 0;
        /// <summary>
        /// ?瑟敶ａ??典漣璅?        /// </summary>
        public double? Top { get; set; } = 0;
        /// <summary>
        /// ?瑟敶Ｗ祝摨?        /// </summary>
        public double? Width { get; set; } = 0;
        /// <summary>
        /// ?瑟敶ａ?摨?        /// </summary>
        public double? Height { get; set; } = 0;

        /// <summary>
        /// ?冽璅???For optimistic locking)
        /// </summary>

        [Timestamp]
        public byte[]? RowRevision { get; set; }

        #endregion Rect Position


        /// <summary>
        /// ?冽璅???For optimistic locking)
        /// </summary>


        public RectPlacement GetExamples()
        {
            return new RectPlacement()
            {
                Label = "摰Ｘ蝪賢?",
                Description = "?辣銝恥?嗥偷??雿蔭",
                Mode = 0,
                Optional = false,
                VolumnName = "ReqPathRoles",
                Chapter = null,
                Page = 123,
                Relative = false,
                Left = 100,
                Top = 360,
                Width = 200,
                Height = 60
            };
        }

    }
}

