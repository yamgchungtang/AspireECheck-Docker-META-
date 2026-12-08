// Shared drawing helper for porting the ERD/documentation PDF generator services off Spire.Pdf.Graphics
// (Spire.Pdf, Spire.Pdf.Graphics) onto twPDF (twSharp.text.pdf, an in-house iText 4 port). See
// ErdGeneratorServiceSingle.cs for the first port using this; the header comment there has the full context
// on why (Spire.PDF requires a paid license and doesn't run on Linux without System.Drawing/GDI+; these
// generator services are separate, live, DI-registered features unrelated to the ISpireService port).
//
// Spire.Pdf.Graphics.PdfCanvas draws with top-down Y (Y measured down from the page's top edge, like GDI+/
// screen coordinates) and addresses rectangles/text by their top-left corner. twSharp's PdfContentByte is
// raw-PDF bottom-up (Y measured up from the page's bottom edge) and addresses text by its baseline, not its
// top. This class mimics Spire's coordinate/anchor conventions so the ERD generators' existing layout math
// (which was all written assuming top-down Y) can be ported with minimal changes to the calling code — only
// the low-level drawing calls change, not the box/line/label positioning logic above them.
//
// Font handling: Spire's PdfTrueTypeFont(new Font(family, size, FontStyle.Bold)) has no equivalent bold
// selection here — twService's IFontExtra.GetBaseFont(fontFamilyName) resolves a single BaseFont per family
// name (via TWPDF_FONT_DIRS / OS font directories), with no separate bold-weight file lookup. Callers pass
// the same BaseFont for both "bold" and "regular" roles; text still renders correctly, just without the
// heavier stroke weight Spire's bold variants had. This is a cosmetic-only difference.

using twSharp.text;
using twSharp.text.pdf;
using twService;

namespace NIECheckCommon.Pdf
{
    /// <summary>Top-down-Y drawing wrapper over a twSharp <see cref="PdfContentByte"/>, mimicking
    /// Spire.Pdf.Graphics.PdfCanvas's coordinate conventions (see file header).
    /// Public rather than internal: was fine as internal when this lived inside NIECheck's own project
    /// (ErdGeneratorService.cs was in the same assembly), but now that it's shared via NIECheckCommon.Pdf,
    /// consumers in NIECheck/NIBankECheck need cross-assembly access.</summary>
    public sealed class ErdPdfCanvas
    {
        private readonly PdfContentByte _cb;

        /// <summary>Common named colors, matching the specific PdfBrushes.* / PdfRGBColor values the ported
        /// Spire.Pdf code used.</summary>
        public static readonly Color Black = new Color(0, 0, 0);
        public static readonly Color White = new Color(255, 255, 255);
        public static readonly Color Red = new Color(255, 0, 0);
        public static readonly Color Gray = new Color(128, 128, 128);
        public static readonly Color DarkBlue = new Color(0, 0, 139);

        public float PageWidth { get; }
        public float PageHeight { get; }

        /// <summary>Raw twSharp content stream, exposed for callers that need iText primitives this wrapper
        /// doesn't cover — e.g. named local destinations/links (PdfContentByte.LocalGoto/LocalDestination) for
        /// cross-page "jump to..." markers, since a real drawn line can never visually span two separate PDF
        /// pages (each page is its own independent sheet).</summary>
        public PdfContentByte ContentByte => _cb;

        public ErdPdfCanvas(PdfContentByte contentByte, float pageWidth, float pageHeight)
        {
            _cb = contentByte;
            PageWidth = pageWidth;
            PageHeight = pageHeight;
        }

        /// <summary>Converts Spire-style top-down Y (measured from the page's top edge) to twSharp/PDF's
        /// native bottom-up Y (measured from the page's bottom edge).</summary>
        public float FlipY(float topDownY) => PageHeight - topDownY;

        /// <summary>Approximates Spire's PdfTrueTypeFont.MeasureString(text) width — height is just
        /// fontSize, the same approximation already used elsewhere in this port (e.g. TwPdfService's
        /// stamp-drawing helpers).</summary>
        public float MeasureWidth(string text, BaseFont font, float fontSize)
        {
            return font == null || string.IsNullOrEmpty(text) ? 0f : font.GetWidthPoint(text, fontSize);
        }

        /// <summary>Draws text with its top-left corner at (<paramref name="x"/>, <paramref name="topDownY"/>)
        /// — matches Spire's DrawString(text, font, brush, new PointF(x, y)) anchor convention. iText/twSharp
        /// anchors text at its baseline, so this drops down by ~fontSize*0.8 (an approximation of the font's
        /// ascent) to visually match where Spire would have placed the top of the glyphs.</summary>
        public void DrawString(string text, BaseFont font, float fontSize, Color color, float x, float topDownY)
        {
            if (string.IsNullOrEmpty(text) || font == null) return;

            float y = FlipY(topDownY) - fontSize * 0.8f;
            _cb.SaveState();
            _cb.BeginText();
            _cb.SetFontAndSize(font, fontSize);
            _cb.SetColorFill(color);
            _cb.SetTextMatrix(x, y);
            _cb.ShowText(text);
            _cb.EndText();
            _cb.RestoreState();
        }

        /// <summary>Draws multiple lines of text (split on '\n'), each positioned like <see cref="DrawString"/>,
        /// stepping down by <paramref name="lineHeight"/> per line — used for Spire's DrawString(text, font,
        /// brush, RectangleF) multi-line calls, which this port only ever used for pre-formatted "\n"-joined
        /// text rather than true auto-wrap-within-bounds text.</summary>
        public void DrawMultilineString(string text, BaseFont font, float fontSize, Color color, float x, float topDownY, float lineHeight)
        {
            if (string.IsNullOrEmpty(text)) return;
            float y = topDownY;
            foreach (string line in text.Split('\n'))
            {
                DrawString(line, font, fontSize, color, x, y);
                y += lineHeight;
            }
        }

        /// <summary>Fills a rectangle whose top-left corner is at (<paramref name="x"/>, <paramref name="topDownY"/>)
        /// — matches Spire's DrawRectangle(PdfBrush, RectangleF) with a top-down RectangleF.</summary>
        public void FillRectangle(Color color, float x, float topDownY, float width, float height)
        {
            float y = FlipY(topDownY) - height;
            _cb.SaveState();
            _cb.SetColorFill(color);
            _cb.Rectangle(x, y, width, height);
            _cb.Fill();
            _cb.RestoreState();
        }

        /// <summary>Strokes a rectangle outline — matches Spire's DrawRectangle(PdfPen, RectangleF).</summary>
        public void StrokeRectangle(Color color, float lineWidth, float x, float topDownY, float width, float height)
        {
            float y = FlipY(topDownY) - height;
            _cb.SaveState();
            _cb.SetColorStroke(color);
            _cb.SetLineWidth(lineWidth);
            _cb.Rectangle(x, y, width, height);
            _cb.Stroke();
            _cb.RestoreState();
        }

        /// <summary>Strokes a line between two top-down-Y points — matches Spire's DrawLine(PdfPen, PointF, PointF).</summary>
        public void DrawLine(Color color, float lineWidth, float x1, float topDownY1, float x2, float topDownY2)
        {
            _cb.SaveState();
            _cb.SetColorStroke(color);
            _cb.SetLineWidth(lineWidth);
            _cb.MoveTo(x1, FlipY(topDownY1));
            _cb.LineTo(x2, FlipY(topDownY2));
            _cb.Stroke();
            _cb.RestoreState();
        }

        /// <summary>Fills a closed polygon given top-down-Y points — matches Spire's DrawPolygon(PdfBrush, PointF[]),
        /// used here for arrowheads.</summary>
        public void FillPolygon(Color color, params (float x, float topDownY)[] points)
        {
            if (points == null || points.Length < 2) return;

            _cb.SaveState();
            _cb.SetColorFill(color);
            _cb.MoveTo(points[0].x, FlipY(points[0].topDownY));
            for (int i = 1; i < points.Length; i++)
            {
                _cb.LineTo(points[i].x, FlipY(points[i].topDownY));
            }
            _cb.ClosePath();
            _cb.Fill();
            _cb.RestoreState();
        }
    }
}
