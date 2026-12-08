// Linux-friendly replacement for Spire.PDF's rasterization members from SpireService (see
// NIECheck\NIECheck\Common\Spire.pdf\DynamicStampService.cs on the NIECheck side): ConvertPDFToJpeg (both
// overloads) and ConvertPDFToJpegs. Also includes ConvertPdfToImage, a bonus method matching this same
// project's twPDFService.ConvertPdfToImage signature (see twPDFService.cs) but Ghostscript-free.
//
// Moved here from NIECheck\NIECheck\Common\twPDF\TwPdfRasterService.cs (namespace NIECheck.Common.twPDF) into
// twPDF\twService (namespace twService) so it lives alongside twDocument/TwPdfService/FontExtra etc. as a
// first-class part of this library rather than a NIECheck-side wrapper — same relocation direction as
// twPdfSigningService.cs / twPdfSvgAttachmentService.cs / twPdfServiceEx.cs.
//
// Every method in this file is built on PDFtoImage (PDFium + SkiaSharp) rather than Ghostscript.NET:
// PDFtoImage is MIT-licensed (PDFium itself is BSD-3-Clause), so there's no AGPL/commercial licensing
// question the way there is with Ghostscript.NET 1.3.x, and its native binaries ship as ordinary per-RID
// NuGet runtime assets (including linux-x64) — nothing extra needed in the Dockerfile or a native-library
// lookup to configure at runtime, unlike Ghostscript.NET's GhostscriptVersionInfo discovery story.
// twPDFV20241029.csproj references PDFtoImage 5.3.0. The Ghostscript.NET package reference and its
// GhostscriptRasterizer-based ConvertPdfToImage methods have been removed from this project entirely — this
// file's PDFtoImage-based methods were the last thing depending on it, so there's no remaining Ghostscript
// usage anywhere in twPDF (checked: no GhostscriptRasterizer/GhostscriptProcessor/GhostscriptVersionInfo
// references left in any .cs file).
//
// PDFtoImage's page indices are 0-based (confirmed from its own source: `pages ??= Enumerable.Range(0,
// pdfDocument.PageSizes.Count)`), which conveniently matches Spire's own 0-based nPage convention directly —
// no off-by-one conversion needed anywhere in this file.
//
// ownerPass parameters follow the same convention established in twPdfServiceEx.cs's ITwPdfService (pass
// <see langword="null"/> or <see cref="string.Empty"/> for unencrypted PDFs; normalized to null internally
// since PDFtoImage expects null, not empty string, for "no password").
//
// GetPDFFormToSign / GetPDFFormToSignEx (which also generate thumbnails) are NOT ported yet — they're a much
// larger method built on top of this same rasterization primitive; left for a dedicated pass.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back. In particular, the exact public overload signatures
// of PDFtoImage.Conversion.ToImages (parameter names/order for pdfStream/password/options/pages) were
// confirmed against the library's internal implementation and RenderOptions.cs source, not the public overload
// file itself (couldn't be located during research) — double-check this first if the compiler complains here.

using SkiaSharp;

namespace twService
{
    public class TwPdfRasterService
    {
        /// <summary>JPEG encode quality used by every method below (0-100), matching a reasonable default
        /// since Spire's ImageFormat.Jpeg save didn't expose one either.</summary>
        private const int JpegQuality = 90;

        /// <summary>Rasterization DPI used when a page index alone is given (no explicit dpi in
        /// ISpireService's signatures here) — matches the 200 dpi this project's own ConvertPdfToImage used.</summary>
        private const int DefaultDpi = 200;

        /// <summary>Normalizes an owner/document password string to what PDFtoImage expects: <see langword="null"/>
        /// for unencrypted PDFs rather than an empty string.</summary>
        private static string? NormalizePassword(string ownerPass) => string.IsNullOrEmpty(ownerPass) ? null : ownerPass;

        /// <summary>Parses a format name (case-insensitive, with or without a leading dot, e.g. "jpg"/".JPEG"/"png")
        /// into the matching <see cref="SKEncodedImageFormat"/>. Covers the formats SkiaSharp can actually
        /// encode to (see <see cref="SKBitmap.Encode(Stream, SKEncodedImageFormat, int)"/>) - Heif/Avif/Jpegxl
        /// are decode-only in SkiaSharp and are intentionally not accepted here. Falls back to Jpeg for an
        /// unrecognized or empty string rather than throwing, matching this file's existing "never throw for a
        /// bad input, just return something sensible" style (see ConvertPDFToJpeg's out-of-range handling).</summary>
        private static SKEncodedImageFormat ParseImageFormat(string? format) => format?.Trim().TrimStart('.').ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => SKEncodedImageFormat.Jpeg,
            "png" => SKEncodedImageFormat.Png,
            "bmp" => SKEncodedImageFormat.Bmp,
            "gif" => SKEncodedImageFormat.Gif,
            "webp" => SKEncodedImageFormat.Webp,
            "ico" => SKEncodedImageFormat.Ico,
            "wbmp" => SKEncodedImageFormat.Wbmp,
            _ => SKEncodedImageFormat.Jpeg,
        };

        ///// <summary>
        ///// Converts a single page of a PDF (given as bytes) to JPEG bytes — matches Spire's
        ///// ConvertPDFToJpeg(byte[], int), plus an added <paramref name="ownerPass"/> for password-protected
        ///// PDFs (pass <see langword="null"/> or <see cref="string.Empty"/> if unencrypted). <paramref name="nPage"/>
        ///// is 0-based, matching both Spire's own doc.SaveAsImage(nPage, ...) convention and PDFtoImage's own
        ///// page-index convention directly (see the file header — no conversion needed). Returns an empty
        ///// array if nPage is out of range.
        ///// </summary>
        //public byte[] ConvertPDFToJpeg(byte[] pdfFile, string ownerPass, int nPage)
        //{
        //    using MemoryStream pdfStream = new MemoryStream(pdfFile);
        //    PDFtoImage.RenderOptions options = new PDFtoImage.RenderOptions(Dpi: DefaultDpi);
        //    string? password = NormalizePassword(ownerPass);

        //    List<SKBitmap> pages;
        //    try
        //    {
        //        pages = PDFtoImage.Conversion.ToImages(pdfStream, password: password, options: options, pages: new[] { nPage }).ToList();
        //    }
        //    catch
        //    {
        //        return Array.Empty<byte>(); // nPage out of range, wrong password, or an unreadable PDF
        //    }
        //    if (pages.Count == 0) return Array.Empty<byte>();

        //    using SKBitmap bitmap = pages[0];
        //    using MemoryStream outStream = new MemoryStream();
        //    bitmap.Encode(outStream, SKEncodedImageFormat.Jpeg, JpegQuality);
        //    return outStream.ToArray();
        //}

        /// <summary>
        /// Converts a single page of a PDF (given as bytes) to encoded image bytes — matches Spire's
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="ownerPass"></param>
        /// <param name="nPage"></param>
        /// <param name="format"></param>
        /// <param name="dpi"></param>
        /// <returns></returns>
        public byte[] ConvertPDFToJpeg(byte[] pdfFile, string ownerPass, int nPage, string format, int dpi = 200)
        {
            using MemoryStream pdfStream = new MemoryStream(pdfFile);
            PDFtoImage.RenderOptions options = new PDFtoImage.RenderOptions(Dpi: dpi);
            string? password = NormalizePassword(ownerPass);
            SKEncodedImageFormat encodeFormat = ParseImageFormat(format);

            List<SKBitmap> pages;
            try
            {
                pages = PDFtoImage.Conversion.ToImages(
                    pdfStream,
                    password: password,
                    options: options,
                    pages: new[] { nPage }).ToList();
            }
            catch
            {
                return Array.Empty<byte>(); // nPage out of range, wrong password, or unreadable PDF
            }

            if (pages.Count == 0) return Array.Empty<byte>();

            using SKBitmap bitmap = pages[0];
            using MemoryStream outStream = new MemoryStream();
            bitmap.Encode(outStream, encodeFormat, JpegQuality); // png/bmp 等格式會忽略 quality，屬正常
            return outStream.ToArray();
        }

        // 向後相容（舊呼叫不改）
        public byte[] ConvertPDFToJpeg(byte[] pdfFile, string ownerPass, int nPage)
            => ConvertPDFToJpeg(pdfFile, ownerPass, nPage, "jpeg");

        /// <summary>
        /// Converts every page of a PDF (given as bytes) to a list of encoded image byte arrays, in page
        /// order — matches Spire's ConvertPDFToJpegs, plus an added <paramref name="ownerPass"/> for
        /// password-protected PDFs (pass <see langword="null"/> or <see cref="string.Empty"/> if unencrypted)
        /// and a <paramref name="format"/> so callers aren't locked into JPEG (name kept for drop-in
        /// compatibility with the original Spire-derived call sites). Accepts any format SkiaSharp can
        /// encode to - see <see cref="ParseImageFormat"/> for the supported list; unrecognized or empty
        /// values fall back to JPEG rather than throwing.
        /// </summary>
        public List<byte[]> ConvertPDFToJpegs(byte[] pdfFile, string ownerPass, string format, int dpi = 200)
        {
            List<byte[]> result = new List<byte[]>();

            using MemoryStream pdfStream = new MemoryStream(pdfFile);
            PDFtoImage.RenderOptions options = new PDFtoImage.RenderOptions(Dpi: dpi);
            string? password = NormalizePassword(ownerPass);
            SKEncodedImageFormat encodeFormat = ParseImageFormat(format);

            foreach (SKBitmap bitmap in PDFtoImage.Conversion.ToImages(pdfStream, password: password, options: options))
            {
                using (bitmap)
                {
                    using MemoryStream outStream = new MemoryStream();
                    bitmap.Encode(outStream, encodeFormat, JpegQuality); // quality is ignored by lossless encoders (png/bmp/gif) - harmless to pass regardless
                    result.Add(outStream.ToArray());
                }
            }
            return result;
        }

        /// <summary>
        /// File-path convenience wrapper — matches Spire's ConvertPDFToJpeg(string, string) signature, plus an
        /// added <paramref name="ownerPass"/> for password-protected PDFs (pass <see langword="null"/> or
        /// <see cref="string.Empty"/> if unencrypted). Also fixes what looks like a genuine bug in Spire's own
        /// implementation: Spire's version ignored <paramref name="outFile"/> entirely and always wrote a
        /// hardcoded "output.jpg" in the current directory (<c>image.Save("output.jpg", ImageFormat.Jpeg)</c>).
        /// This writes to <paramref name="outFile"/> as the signature implies it should.
        /// </summary>
        public void ConvertPDFToJpeg(string pdfFile, string ownerPass, string outFile)
        {
            byte[] pdfBytes = File.ReadAllBytes(pdfFile);
            File.WriteAllBytes(outFile, ConvertPDFToJpeg(pdfBytes, ownerPass, 0)); // first page, matching Spire's SaveAsImage(0, ...)
        }

        /// <summary>
        /// Rasterizes every page of a PDF to an <see cref="SKBitmap"/> array, one per page in order — same
        /// signature/intent as this project's own twPDFService.ConvertPdfToImage(byte[], int dpi = 200), but
        /// returning SKBitmap[] instead of System.Drawing.Image[] and built on PDFtoImage instead of
        /// Ghostscript.NET (see the file header). <paramref name="ownerPass"/> is passed straight through to
        /// PDFium as the document password (PDFium doesn't distinguish user/owner passwords when opening for
        /// rendering — either unlocks the document); pass <see langword="null"/> or <see cref="string.Empty"/>
        /// for unencrypted PDFs. Callers own the returned bitmaps and are responsible for disposing them.
        /// </summary>
        public SKBitmap[] ConvertPdfToImage(byte[] pdfFile, string ownerPass, int dpi = 200)
        {
            using MemoryStream pdfStream = new MemoryStream(pdfFile);
            PDFtoImage.RenderOptions options = new PDFtoImage.RenderOptions(Dpi: dpi);
            string? password = NormalizePassword(ownerPass);
            return PDFtoImage.Conversion.ToImages(pdfStream, password: password, options: options).ToArray();
        }

        /// <summary>
        /// Rasterizes a single page of a PDF to an <see cref="SKBitmap"/> — same signature/intent as this
        /// project's own twPDFService.ConvertPdfToImage(byte[], int nPage = 1, int dpi = 200), but returning
        /// SKBitmap instead of System.Drawing.Image and built on PDFtoImage instead of Ghostscript.NET (see
        /// the file header). <paramref name="nPage"/> is 1-based, matching that sibling overload's own
        /// convention (default 1 = first page) — note this is the opposite of every other method in this
        /// file, which use Spire/PDFtoImage's native 0-based convention, so the -1 adjustment happens here.
        /// <paramref name="ownerPass"/> follows the same convention as the rest of this file (pass
        /// <see langword="null"/> or <see cref="string.Empty"/> for unencrypted PDFs). Caller owns the
        /// returned bitmap and is responsible for disposing it.
        /// </summary>
        public SKBitmap ConvertPdfPageToImage(byte[] pdfFile, string ownerPass, int nPage = 1, int dpi = 200)
        {
            using MemoryStream pdfStream = new MemoryStream(pdfFile);
            PDFtoImage.RenderOptions options = new PDFtoImage.RenderOptions(Dpi: dpi);
            string? password = NormalizePassword(ownerPass);
            int pageIndex = nPage - 1; // 1-based (this overload's convention) -> 0-based (PDFtoImage's convention)

            // Unlike every sibling method in this file (ConvertPDFToJpeg, ConvertPDFToJpegs), this was
            // previously an unguarded .First() - an out-of-range nPage, wrong password, or unreadable PDF
            // would surface as a bare "Sequence contains no elements" InvalidOperationException (or a raw
            // PDFium/PDFtoImage exception) with no context about which of those actually happened, and no
            // indication of what nPage/dpi were passed. This return type is a single non-nullable SKBitmap
            // (there's no "empty" to fall back to the way ConvertPDFToJpeg returns Array.Empty<byte>()), so
            // the fix here is a clearer, actionable exception rather than a silent fallback.
            try
            {
                return PDFtoImage.Conversion.ToImages(pdfStream, password: password, options: options, pages: new[] { pageIndex }).First();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Could not rasterize page {nPage} (1-based) at {dpi} DPI - the page may be out of range, " +
                    $"the PDF may need a password, or the PDF may be unreadable.", ex);
            }
        }
    }
}
