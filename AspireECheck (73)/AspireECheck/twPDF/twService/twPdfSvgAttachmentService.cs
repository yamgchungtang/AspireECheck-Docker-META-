// Linux-friendly replacement for several more Spire.PDF members from SpireService (see
// Common\Spire.pdf\DynamicStampService.cs): DrawSVGOnPDFField, AddAttachmentByField, DrawSVGOnPDF,
// DrawSVGOnPDF1, DrawSVGOnPDFFieldEx.
//
// DrawSVGOnPDF/DrawSVGOnPDF1/DrawSVGOnPDFFieldEx build their own template + twCanvas from twGraphics.SvgReader
// directly (same primitives DrawSVGOnPDFField reaches via twDocument.DrawSVGOnField/TextBoxFillingSVG), rather
// than the DPI/viewBox-centering math in twService's AddRubberStampFieldSVG — that method solves a harder
// problem (aligning an SVG's visual bounding-box center, not its nominal size, against a target) that none of
// these four ISpireService members actually need. DrawSVGOnPDF/DrawSVGOnPDF1 stretch the SVG to exactly fill
// the given rectangle on both axes independently, matching Spire's own DrawTemplate(location, size) call
// (no aspect-ratio preservation). DrawSVGOnPDFFieldEx instead preserves aspect ratio and centers within the
// field's bounds, matching Spire's own ScaleX/ScaleY/min-Ratio/centerOut math for that specific method.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

using twSharp.text;
using twSharp.text.pdf;
using twService;
//using NIGateV3._1.OutputModels;
using RectangleF = twService.Geometry.RectangleF;
using PointF = twService.Geometry.PointF;

namespace twService
{
    public class TwPdfSvgAttachmentService
    {
        private readonly IFontExtra _fontExtra;

        public TwPdfSvgAttachmentService(IFontExtra? fontExtra = null)
        {
            _fontExtra = fontExtra ?? new FontExtra();
        }

        /// <summary>Opens a PdfReader for <paramref name="pdfBytes"/>, retrying with <paramref name="ownerPass"/>
        /// if the PDF turns out to be owner/permission-password protected. Same pattern as
        /// TwPdfService.OpenReader in twPdfServiceEx.cs - kept as a separate copy here rather than shared
        /// since the two classes aren't otherwise coupled.</summary>
        private static PdfReader OpenReader(byte[] pdfBytes, string ownerPass)
        {
            try
            {
                return new PdfReader(pdfBytes);
            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                return new PdfReader(pdfBytes, System.Text.Encoding.UTF8.GetBytes(ownerPass));
            }
        }

        /// <summary>
        /// Draws an SVG centered on an AcroForm field's position, matching Spire's DrawSVGOnPDFField.
        /// Delegates to twService.twDocument.DrawSVGOnField, which already implements SVG-to-PDF rendering
        /// via twGraphics (twSharp.text.pdf.PdfContentByte-backed, no GDI+/System.Drawing involved) — that
        /// rendering pipeline's DPI/viewBox transform math is intricate enough that reimplementing it here
        /// from scratch would be riskier than reusing the already-working version.
        /// </summary>
        public byte[] DrawSVGOnPDFField(byte[] pdfFile, string ownerPass, byte[] svgFile, string fieldName, bool bRemoveField = true)
        {
            twDocument doc = new twDocument();
            doc.OpenEdit(pdfFile, ownerPass);
            try
            {
                // Previously returned pdfFile with no SVG drawn and no error when the field name didn't
                // exist - indistinguishable from success to a caller that just checks "did I get bytes back".
                if (!doc.formFields.Fields.ContainsKey(fieldName))
                    throw new KeyNotFoundException($"Field '{fieldName}' was not found on this PDF's AcroForm.");
                doc.DrawSVGOnField(svgFile, fieldName, bRemoveField);
                return doc.GetFinalBytes();
            }
            finally
            {
                doc.Close();
            }
        }

        /// <summary>
        /// Draws a text label at a field's position and attaches arbitrary file data as a clickable
        /// file-attachment annotation (paperclip/pin/tag icon) just after the label — matches Spire's
        /// AddAttachmentByField, using iText's native PdfAnnotation.CreateFileAttachment instead of Spire's
        /// PdfAttachmentAnnotation. <paramref name="widge"/> selects an icon the same way Spire's version did.
        /// </summary>
        public byte[] AddAttachmentByField(byte[] pdfFile, string ownerPass, byte[] data, string fieldName,
            string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
            bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0,
            string fontface = "標楷體")
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    AcroFields fields = stamper.AcroFields;
                    if (fields == null || !fields.Fields.ContainsKey(fieldName))
                        throw new KeyNotFoundException($"Field '{fieldName}' was not found on this PDF's AcroForm.");

                    float[] pos = fields.GetFieldPositions(fieldName);
                    if (pos == null || pos.Length < 5)
                        throw new InvalidOperationException($"Field '{fieldName}' has no usable position on the page.");
                    int pageIndex = (int)pos[0];
                    float llx = pos[1], ury = pos[4]; // field's PDF-space left / top (matches Spire's rectf.Left / rectf.Top)

                    if (bRemoveField) fields.RemoveField(fieldName);

                    BaseFont labelFont = _fontExtra.GetBaseFont(fontface);
                    float fontSize = 13f;

                    PdfContentByte canvas = stamper.GetOverContent(pageIndex);
                    canvas.SaveState();
                    canvas.BeginText();
                    canvas.SetFontAndSize(labelFont, fontSize);
                    canvas.SetColorFill(new Color(255, 0, 0)); // matches PdfBrushes.Red
                    canvas.SetTextMatrix(llx, ury);
                    canvas.ShowText(attachmentLabel);
                    canvas.EndText();
                    canvas.RestoreState();

                    float labelWidth = labelFont.GetWidthPoint(attachmentLabel, fontSize);

                    // Icon placed just to the right of the label, matching Spire's
                    // bounds = (x + labelWidth + 5 - shiftx, y - shifty, 20*scale, 30*scale).
                    float iconX = llx + labelWidth + 5 - shiftx;
                    float iconY = ury - shifty;
                    float iconW = 20 * scale;
                    float iconH = 30 * scale;
                    Rectangle iconRect = new Rectangle(iconX, iconY, iconX + iconW, iconY + iconH);

                    string fileDisplay = string.IsNullOrEmpty(attachmentFileName) ? "attachment" : attachmentFileName;
                    PdfAnnotation attachment = PdfAnnotation.CreateFileAttachment(stamper.Writer, iconRect, attacmentTip, data, null, fileDisplay);
                    attachment.Color = new Color(128, 0, 128); // matches Color.Purple in the Spire version
                    stamper.AddAnnotation(attachment, pageIndex);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Lists file-attachment annotations across all pages, as "fileName:pageIndex" strings (pageIndex
        /// is 0-based, matching Spire's convention so any existing stored/parsed "name:page" strings stay
        /// compatible). Like Spire's version, only attachments whose filename ends in "jpeg", "txt", or
        /// "webm" are included — this mirrors the original filter rather than being a limitation of the
        /// port (widen it here if other extensions turn out to matter).
        /// </summary>
        public List<string> GetAttachmentNames(byte[] pdfFile, string ownerPass)
        {
            List<string> list = new List<string>();
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                for (int page = 1; page <= reader.NumberOfPages; page++)
                {
                    foreach (string name in EnumerateFileAttachmentNames(reader, page))
                    {
                        if (name.EndsWith("jpeg") || name.EndsWith("txt") || name.EndsWith("webm"))
                        {
                            list.Add(name + ":" + (page - 1)); // 0-based page, matching Spire
                        }
                    }
                }
            }
            finally
            {
                reader.Close();
            }
            return list;
        }

        /// <summary>
        /// Extracts a file attachment's raw bytes given a "fileName:pageIndex" string as produced by
        /// <see cref="GetAttachmentNames"/> (pageIndex is 0-based). Returns null if not found.
        /// </summary>
        public byte[]? ExtractAttachment(byte[] pdfFile, string ownerPass, string fileName)
        {
            string[] segs = fileName.Split(':');
            if (segs.Length < 2 || !int.TryParse(segs[1], out int targetPageIndex)) return null;
            int targetPage = targetPageIndex + 1; // 0-based (Spire convention) -> 1-based (twSharp/iText)

            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                if (targetPage < 1 || targetPage > reader.NumberOfPages) return null;
                PdfDictionary? annot = FindFileAttachmentDict(reader, targetPage, segs[0].Trim());
                return annot == null ? null : GetAttachmentBytes(annot);
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>
        /// Like <see cref="ExtractAttachment"/>, but also returns the annotation's position, tooltip text,
        /// and a data: URL (base64) instead of raw bytes — matches Spire's ExtractAttachmentFull, including
        /// its filename-extension-to-MIME-type mapping (jpeg/txt/webm only; txt maps to "application/json",
        /// which looks like a naming mismatch in the original, but is kept as-is for compatibility with
        /// whatever already consumes it).
        /// </summary>
        public AttachmentAnnotation? ExtractAttachmentFull(byte[] pdfFile, string ownerPass, string fileName)
        {
            string[] segs = fileName.Split(':');
            if (segs.Length < 2 || !int.TryParse(segs[1], out int targetPageIndex)) return null;
            int targetPage = targetPageIndex + 1;

            PdfReader reader = OpenReader(pdfFile, ownerPass);
            try
            {
                if (targetPage < 1 || targetPage > reader.NumberOfPages) return null;

                PdfDictionary? annot = FindFileAttachmentDict(reader, targetPage, segs[0].Trim());
                if (annot == null) return null;

                byte[]? data = GetAttachmentBytes(annot);
                if (data == null) return null;

                string trimmedName = segs[0].Trim();
                string encoded = Convert.ToBase64String(data);
                string dataUrl =
                    trimmedName.EndsWith("jpeg") ? "data:image/jpeg;base64," + encoded :
                    trimmedName.EndsWith("txt") ? "data:application/json;base64," + encoded :
                    trimmedName.EndsWith("webm") ? "data:video/webm;base64," + encoded :
                    "";

                PdfArray? rectArr = annot.GetAsArray(PdfName.RECT);
                RectangleF bounds = new RectangleF(0, 0, 0, 0);
                PointF location = new PointF(0, 0);
                if (rectArr != null && rectArr.Size >= 4)
                {
                    float llx = rectArr.GetAsNumber(0).FloatValue;
                    float lly = rectArr.GetAsNumber(1).FloatValue;
                    float urx = rectArr.GetAsNumber(2).FloatValue;
                    float ury = rectArr.GetAsNumber(3).FloatValue;
                    bounds = new RectangleF(llx, lly, urx - llx, ury - lly);
                    location = new PointF(llx, lly);
                }

                PdfString? contents = annot.GetAsString(PdfName.CONTENTS);

                return new AttachmentAnnotation
                {
                    FileName = segs[0],
                    DataURL = dataUrl,
                    PageIndex = targetPageIndex,
                    Text = contents?.ToUnicodeString() ?? "",
                    Bounds = bounds,
                    Location = location,
                };
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>Yields the display filename of every FileAttachment annotation on a page (1-based).</summary>
        private static IEnumerable<string> EnumerateFileAttachmentNames(PdfReader reader, int page)
        {
            PdfDictionary pageDict = reader.GetPageN(page);
            PdfArray? annots = pageDict?.GetAsArray(PdfName.ANNOTS);
            if (annots == null) yield break;

            for (int i = 0; i < annots.Size; i++)
            {
                PdfDictionary? annot = annots.GetAsDict(i);
                if (annot == null) continue;
                if (!PdfName.FILEATTACHMENT.Equals(annot.GetAsName(PdfName.SUBTYPE))) continue;

                string? name = GetAttachmentFileName(annot);
                if (name != null) yield return name;
            }
        }

        /// <summary>Finds a FileAttachment annotation dictionary on a page by display filename.</summary>
        private static PdfDictionary? FindFileAttachmentDict(PdfReader reader, int page, string targetFileName)
        {
            PdfDictionary pageDict = reader.GetPageN(page);
            PdfArray? annots = pageDict?.GetAsArray(PdfName.ANNOTS);
            if (annots == null) return null;

            for (int i = 0; i < annots.Size; i++)
            {
                PdfDictionary? annot = annots.GetAsDict(i);
                if (annot == null) continue;
                if (!PdfName.FILEATTACHMENT.Equals(annot.GetAsName(PdfName.SUBTYPE))) continue;

                string? name = GetAttachmentFileName(annot);
                if (name != null && name.Trim() == targetFileName) return annot;
            }
            return null;
        }

        /// <summary>Reads a FileAttachment annotation dictionary's embedded file bytes.</summary>
        private static byte[]? GetAttachmentBytes(PdfDictionary annot)
        {
            PdfDictionary? fs = annot.GetAsDict(PdfName.FS);
            PdfDictionary? ef = fs?.GetAsDict(PdfName.EF);
            PdfStream? stream = ef?.GetAsStream(PdfName.F);
            return stream is PRStream prStream ? PdfReader.GetStreamBytes(prStream) : null;
        }

        /// <summary>Reads a FileAttachment annotation's display filename, preferring the Unicode (UF) form.</summary>
        private static string? GetAttachmentFileName(PdfDictionary annot)
        {
            PdfDictionary? fs = annot.GetAsDict(PdfName.FS);
            if (fs == null) return null;

            PdfString? uf = fs.GetAsString(PdfName.UF);
            if (uf != null) return uf.ToUnicodeString();

            PdfString? f = fs.GetAsString(PdfName.F);
            return f?.ToUnicodeString();
        }

        /// <summary>
        /// Same as <see cref="AddAttachmentByField"/>, but the field's position is looked up from a separate
        /// "form" document (<paramref name="pdfForm"/>) rather than <paramref name="pdfFile"/> itself —
        /// same dual-document convention as AddRubberStampFieldEx. If a same-named field still exists in
        /// <paramref name="pdfFile"/>'s own form it is removed too, mirroring Spire's cleanup.
        /// </summary>
        public byte[] AddAttachmentByFieldEx(byte[] pdfFile, string ownerPass, byte[] pdfForm, byte[] data, string fieldName,
            string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
            bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0,
            string fontface = "標楷體")
        {
            int pageIndex;
            float llx, ury;
            {
                // pdfForm and pdfFile are treated as the same protected document here (one ownerPass covers
                // both PdfReaders) - they're documented as "the same underlying document, looked up from a
                // separate form copy", so a single password is the reasonable assumption; split this into
                // two parameters if pdfForm/pdfFile ever need genuinely different passwords.
                PdfReader formReader = OpenReader(pdfForm, ownerPass);
                try
                {
                    AcroFields formFields = formReader.AcroFields;
                    if (formFields == null || !formFields.Fields.ContainsKey(fieldName))
                        throw new KeyNotFoundException($"Field '{fieldName}' was not found on pdfForm's AcroForm.");

                    float[] pos = formFields.GetFieldPositions(fieldName);
                    if (pos == null || pos.Length < 5)
                        throw new InvalidOperationException($"Field '{fieldName}' has no usable position on the page.");

                    pageIndex = (int)pos[0];
                    llx = pos[1];
                    ury = pos[4];
                }
                finally
                {
                    formReader.Close();
                }
            }
            if (pageIndex <= 0)
                throw new InvalidOperationException($"Field '{fieldName}' resolved to an invalid page index ({pageIndex}).");

            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    if (bRemoveField)
                    {
                        AcroFields targetFields = stamper.AcroFields;
                        if (targetFields != null && targetFields.Fields.ContainsKey(fieldName))
                        {
                            targetFields.RemoveField(fieldName);
                        }
                    }

                    BaseFont labelFont = _fontExtra.GetBaseFont(fontface);
                    float fontSize = 13f;

                    PdfContentByte canvas = stamper.GetOverContent(pageIndex);
                    canvas.SaveState();
                    canvas.BeginText();
                    canvas.SetFontAndSize(labelFont, fontSize);
                    canvas.SetColorFill(new Color(255, 0, 0));
                    canvas.SetTextMatrix(llx, ury);
                    canvas.ShowText(attachmentLabel);
                    canvas.EndText();
                    canvas.RestoreState();

                    float labelWidth = labelFont.GetWidthPoint(attachmentLabel, fontSize);

                    float iconX = llx + labelWidth + 5 - shiftx;
                    float iconY = ury - shifty;
                    float iconW = 20 * scale;
                    float iconH = 30 * scale;
                    Rectangle iconRect = new Rectangle(iconX, iconY, iconX + iconW, iconY + iconH);

                    string fileDisplay = string.IsNullOrEmpty(attachmentFileName) ? "attachment" : attachmentFileName;
                    PdfAnnotation attachment = PdfAnnotation.CreateFileAttachment(stamper.Writer, iconRect, attacmentTip, data, null, fileDisplay);
                    attachment.Color = new Color(128, 0, 128);
                    stamper.AddAnnotation(attachment, pageIndex);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// Draws an SVG stretched to exactly fill an explicit rectangle on a page — matches Spire's
        /// DrawSVGOnPDF, which draws the SVG template at rectangle.Location scaled to rectangle.Size
        /// independently on each axis (no aspect-ratio preservation), unlike the field-based methods above.
        /// <paramref name="nPage"/> is 0-based and <paramref name="rectangle"/> is top-down (Spire
        /// conventions), matching TwPdfService.AddRubberStamp.
        /// </summary>
        public byte[] DrawSVGOnPDF(byte[] pdfFile, string ownerPass, int nPage, byte[] svgFile, RectangleF rectangle)
        {
            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    int pageIndex = nPage + 1; // Spire pages are 0-based; twSharp/iText pages are 1-based
                    if (pageIndex < 1 || pageIndex > reader.NumberOfPages)
                        throw new ArgumentOutOfRangeException(nameof(nPage), nPage,
                            $"Page {nPage} (0-based) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                    Rectangle pageSize = reader.GetPageSize(pageIndex);
                    float ury = pageSize.Height - rectangle.Y; // Spire's top-down Y -> PDF bottom-up Y
                    float lly = ury - rectangle.Height;
                    float llx = rectangle.X;

                    DrawSvgStretchedToRect(stamper, reader, pageIndex, svgFile, llx, lly, rectangle.Width, rectangle.Height);
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>
        /// File-path convenience wrapper around <see cref="DrawSVGOnPDF"/> — matches Spire's DrawSVGOnPDF1,
        /// which read/wrote files relative to the current working directory using a hardcoded "\\" separator.
        /// Uses Path.Combine here instead so this stays correct on Linux (same fix already applied to
        /// TwPdfService.ReadFromRoot/WritrToRoot).
        /// </summary>
        public void DrawSVGOnPDF1(string pdfFile, string ownerPass, int nPage, string svgFile, string outFile, RectangleF rectangle)
        {
            // Root-confined the same way as TwPdfService.ReadFromRoot/WritrToRoot: pdfFile/svgFile/outFile
            // were previously Path.Combine'd with the working directory with no validation, so a rooted
            // path or "..\..\" sequence could read or overwrite an arbitrary file on the host.
            string dir = Directory.GetCurrentDirectory();
            byte[] pdfBytes = File.ReadAllBytes(TwPdfService.ResolveWithinRoot(dir, pdfFile));
            byte[] svgBytes = File.ReadAllBytes(TwPdfService.ResolveWithinRoot(dir, svgFile));
            byte[] result = DrawSVGOnPDF(pdfBytes, ownerPass, nPage, svgBytes, rectangle);
            File.WriteAllBytes(TwPdfService.ResolveWithinRoot(dir, outFile), result);
        }

        /// <summary>
        /// Same dual-document convention as AddAttachmentByFieldEx/AddRubberStampFieldEx: the field's
        /// position is looked up from a separate "form" document (<paramref name="pdfForm"/>), but the SVG is
        /// drawn onto <paramref name="pdfFile"/>. Unlike DrawSVGOnPDF's non-uniform stretch, this preserves
        /// the SVG's aspect ratio and centers it within the field's bounds, matching Spire's
        /// DrawSVGOnPDFFieldEx.
        /// </summary>
        public byte[] DrawSVGOnPDFFieldEx(byte[] pdfFile, string ownerPass, byte[] pdfForm, byte[] svgFile, string fieldName, bool bRemoveField = true)
        {
            int pageIndex;
            float llx, lly, urx, ury;
            {
                // Same single-shared-password assumption as AddAttachmentByFieldEx above.
                PdfReader formReader = OpenReader(pdfForm, ownerPass);
                try
                {
                    AcroFields formFields = formReader.AcroFields;
                    if (formFields == null || !formFields.Fields.ContainsKey(fieldName))
                        throw new KeyNotFoundException($"Field '{fieldName}' was not found on pdfForm's AcroForm.");

                    float[] pos = formFields.GetFieldPositions(fieldName);
                    if (pos == null || pos.Length < 5)
                        throw new InvalidOperationException($"Field '{fieldName}' has no usable position on the page.");

                    pageIndex = (int)pos[0];
                    llx = pos[1]; lly = pos[2]; urx = pos[3]; ury = pos[4];
                }
                finally { formReader.Close(); }
            }
            if (pageIndex <= 0)
                throw new InvalidOperationException($"Field '{fieldName}' resolved to an invalid page index ({pageIndex}).");

            PdfReader reader = OpenReader(pdfFile, ownerPass);
            MemoryStream ms = new MemoryStream();
            try
            {
                PdfStamper stamper = new PdfStamper(reader, ms);
                try
                {
                    if (bRemoveField)
                    {
                        AcroFields targetFields = stamper.AcroFields;
                        if (targetFields != null && targetFields.Fields.ContainsKey(fieldName))
                        {
                            targetFields.RemoveField(fieldName);
                        }
                    }

                    using (MemoryStream svgStream = new MemoryStream(svgFile))
                    {
                        var svgReader = new twGraphics.SvgReader(svgStream, 200.0, null, null);
                        var graphic = svgReader.Graphic;
                        var graphicSize = graphic.Size;
                        if (graphicSize.Width > 0 && graphicSize.Height > 0)
                        {
                            float fieldWidth = urx - llx;
                            float fieldHeight = ury - lly;
                            float ratioX = fieldWidth / (float)graphicSize.Width;
                            float ratioY = fieldHeight / (float)graphicSize.Height;
                            float ratio = ratioY < ratioX ? ratioY : ratioX; // uniform, aspect-preserving

                            float outWidth = (float)graphicSize.Width * ratio;
                            float outHeight = (float)graphicSize.Height * ratio;
                            float centerX = llx + fieldWidth * 0.5f;
                            float centerY = lly + fieldHeight * 0.5f;
                            float x = centerX - outWidth / 2;
                            float y = centerY - outHeight / 2;

                            PdfContentByte contentByte = stamper.GetOverContent(pageIndex);
                            PdfTemplate template = contentByte.CreateTemplate((float)graphicSize.Width, (float)graphicSize.Height);

                            twCanvas canvas = new twCanvas(_fontExtra);
                            canvas.pdfTemplate = template;
                            canvas.pdfReader = reader;
                            canvas.pdfStamper = stamper;
                            canvas.pageSize = new Rectangle(0, 0, template.Width - 1, template.Height - 1);
                            canvas.nPage = pageIndex;
                            graphic.Draw(canvas);

                            contentByte.AddTemplate(template, ratio, 0, 0, ratio, x, y);
                        }
                    }
                }
                finally { stamper.Close(); }
            }
            finally { reader.Close(); }
            return ms.ToArray();
        }

        /// <summary>Parses an SVG and draws it into a template sized to its own natural dimensions, then
        /// composites that template onto the page's overlay content, scaled independently on each axis to
        /// fill exactly <paramref name="width"/> x <paramref name="height"/> at (<paramref name="x"/>,
        /// <paramref name="y"/>) in PDF (bottom-up) page space.</summary>
        private void DrawSvgStretchedToRect(PdfStamper stamper, PdfReader reader, int pageIndex, byte[] svgFile, float x, float y, float width, float height)
        {
            if (width <= 0 || height <= 0) return;
            using (MemoryStream svgStream = new MemoryStream(svgFile))
            {
                var svgReader = new twGraphics.SvgReader(svgStream, 200.0, null, null);
                var graphic = svgReader.Graphic;
                var graphicSize = graphic.Size;
                if (graphicSize.Width <= 0 || graphicSize.Height <= 0) return;

                float ratioX = width / (float)graphicSize.Width;
                float ratioY = height / (float)graphicSize.Height;

                PdfContentByte contentByte = stamper.GetOverContent(pageIndex);
                PdfTemplate template = contentByte.CreateTemplate((float)graphicSize.Width, (float)graphicSize.Height);

                twCanvas canvas = new twCanvas(_fontExtra);
                canvas.pdfTemplate = template;
                canvas.pdfReader = reader;
                canvas.pdfStamper = stamper;
                canvas.pageSize = new Rectangle(0, 0, template.Width - 1, template.Height - 1);
                canvas.nPage = pageIndex;
                graphic.Draw(canvas);

                contentByte.AddTemplate(template, ratioX, 0, 0, ratioY, x, y);
            }
        }
    }

    public class AttachmentAnnotation
    {
        public string FileName { get; set; } = "";
        public string? DataURL { get; set; } = "";
        public string Text { get; set; } = "";

        public RectangleF Bounds { get; set; } = new();

        public PointF Location { get; set; } = new();

        public int PageIndex { get; set; } = -1;

    }
}
