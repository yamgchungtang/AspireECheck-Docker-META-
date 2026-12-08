using QRCoder;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Collections.Generic;
using ZXing;
using ZXing.ImageSharp;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// QR code generation ("Pay Me") and decoding ("Pay You") helpers for the two menu items added
    /// under "憑證代管簽章" per the user's own direction. Generation uses QRCoder (already a
    /// transitive dependency of this project via NIECheckCommon's own PackageReferences - see
    /// ApiTestClientBlazor.csproj's comment on the NIECheckCommon ProjectReference - now also
    /// referenced directly since this class uses its types itself). Decoding uses ZXing.Net plus its
    /// ImageSharp binding, so a PNG byte array can be decoded without any OS-specific imaging library
    /// (no System.Drawing, cross-platform) - all QR logic stays in C#, matching this project's
    /// existing house style of keeping custom JS to a minimum (see wwwroot/js/webauthn.js's own doc
    /// comment): wwwroot/js/qrscan.js only grabs camera frames onto a &lt;canvas&gt; and hands the
    /// PNG bytes here for decoding.
    ///
    /// CAVEAT: this environment has no local NuGet/dotnet restore or compiler available (see the
    /// csproj's own comment on the package versions added for this feature), so the exact
    /// ZXing.Net.Bindings.ImageSharp API surface used below (BarcodeReader&lt;Rgba32&gt; / its
    /// Options property) could not be compiled/verified here. If NuGet Package Manager/IntelliSense
    /// flags a mismatch after restoring in Visual Studio, check that package's own README/sample for
    /// the current constructor/Options shape - the decoding *approach* (ZXing.Net decoding an
    /// ImageSharp-loaded PNG) is sound either way, only exact member names are at risk.
    /// </summary>
    public static class QrCodeHelper
    {
        /// <summary>Renders <paramref name="content"/> (typically a JSON-serialized
        /// ECheck.Models.API01.UserSignedSignaturePayload for "Pay Me") as a PNG QR code image.</summary>
        public static byte[] GeneratePng(string content, int pixelsPerModule = 10)
        {
            using var generator = new QRCodeGenerator();
            using var qrCodeData = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            var pngQr = new PngByteQRCode(qrCodeData);
            return pngQr.GetGraphic(pixelsPerModule);
        }

        /// <summary>Decodes a QR code out of a browser-supplied "data:image/png;base64,...." URL (as
        /// produced by wwwroot/js/qrscan.js's qrScanCaptureFrame). Returns null if the frame contains
        /// no decodable QR code - the normal/expected case for most frames while scanning, and for any
        /// frame that fails to parse as a PNG at all - rather than throwing; callers (PayYou.razor's
        /// scan loop) are expected to just try again on the next captured frame.</summary>
        public static string? TryDecodeFromDataUrl(string dataUrl)
        {
            if (string.IsNullOrEmpty(dataUrl)) return null;

            const string marker = "base64,";
            var markerIndex = dataUrl.IndexOf(marker, StringComparison.Ordinal);
            if (markerIndex < 0) return null;
            var base64 = dataUrl.Substring(markerIndex + marker.Length);

            byte[] pngBytes;
            try
            {
                pngBytes = Convert.FromBase64String(base64);
            }
            catch (System.FormatException)
            {
                return null;
            }

            try
            {
                using var image = Image.Load<Rgba32>(pngBytes);
                var reader = new ZXing.ImageSharp.BarcodeReader<Rgba32>
                {
                    Options = new ZXing.Common.DecodingOptions
                    {
                        PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE },
                        TryHarder = true,
                    },
                };
                var result = reader.Decode(image);
                return result?.Text;
            }
            catch (Exception)
            {
                // Not a decodable image/no QR code in this frame - expected most of the time while
                // the camera is still lining up on the code, so swallow rather than surfacing an error.
                return null;
            }
        }
    }
}
