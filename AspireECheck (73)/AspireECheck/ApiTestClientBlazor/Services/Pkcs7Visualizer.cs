using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Text.Json;

namespace ApiTestClientBlazor.Services;

/// <summary>
/// Server-side port of ApiTestClient (WPF)'s Windows/FullValueWindow.xaml.cs
/// ToggleBase64Button_Click / ParsePkcs7Button_Click logic, extracted into a plain static helper so it can
/// be shared by every Blazor page's "查看完整" window (see Components/FullValueViewer.razor) instead of
/// being re-implemented once per page. System.Security.Cryptography.Pkcs.SignedCms works the same
/// server-side here as it does in the WPF app - this project runs Blazor Server (InteractiveServer render
/// mode, see Program.cs), not Blazor WebAssembly, so there is no browser-sandbox restriction to work
/// around for CMS/PKCS#7 decoding.
/// </summary>
public static class Pkcs7Visualizer
{
    /// <summary>Mirrors FullValueWindow.xaml.cs's NormalizeBase64: strips a "data:...;base64," prefix,
    /// removes whitespace, swaps the URL-safe alphabet back to the standard one, and pads with '=' -
    /// the same normalization CheckDBExQueryModels.cs already applies to attachFile values, duplicated
    /// here (as the WPF original does) in case the raw field value passed in still needs it.</summary>
    public static string NormalizeBase64(string raw)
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

    /// <summary>Base64 → UTF-8 text attempt. Returns (text, null) on success, or (null, errorMessage) when
    /// the value isn't valid Base64, or decodes to bytes that aren't valid UTF-8 (most likely a binary
    /// attachment, or a PKCS#7 envelope - see TryParsePkcs7 instead).</summary>
    public static (string? Text, string? Error) TryBase64ToText(string original)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(NormalizeBase64(original));
        }
        catch (FormatException ex)
        {
            return (null, $"不是有效的 Base64：{ex.Message}");
        }

        try
        {
            // throwOnInvalidBytes: true - otherwise GetString silently replaces bad bytes with U+FFFD
            // instead of telling us this wasn't actually text.
            var text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes);
            return (text, null);
        }
        catch (DecoderFallbackException)
        {
            return (null,
                $"解碼後的 {bytes.Length:N0} bytes 不是有效的 UTF-8 文字（可能是二進位附件，如圖片/PDF/Excel，或 PKCS#7 簽章 - 可改用「解析 PKCS#7」）。");
        }
    }

    /// <summary>Parses the Base64-decoded bytes as a PKCS#7/CMS SignedData envelope and returns a
    /// human-readable summary: the embedded signed content (pretty-printed as JSON when it parses as
    /// JSON), each signer's digest algorithm and certificate (subject/issuer/serial/validity/thumbprint),
    /// and every certificate embedded in the envelope - the exact same section layout and labels as the
    /// WPF original's ParsePkcs7Button_Click, so the two apps show identical output for the same value.
    /// Returns (summary, null) on success, or (null, errorMessage) if the value isn't valid Base64 or
    /// isn't a valid PKCS#7 SignedData structure.</summary>
    public static (string? Summary, string? Error) TryParsePkcs7(string original)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(NormalizeBase64(original));
        }
        catch (FormatException ex)
        {
            return (null, $"不是有效的 Base64：{ex.Message}");
        }

        var cms = new SignedCms();
        try
        {
            cms.Decode(bytes);
        }
        catch (CryptographicException ex)
        {
            return (null, $"不是有效的 PKCS#7 SignedData（{bytes.Length:N0} bytes）：{ex.Message}");
        }

        var sb = new StringBuilder();

        sb.AppendLine("=== 內嵌內容（ContentInfo.Content）===");
        var content = cms.ContentInfo.Content;
        if (content.Length == 0)
        {
            sb.AppendLine("（無內嵌內容 - 可能是 detached 簽章）");
        }
        else
        {
            string? asText = null;
            try
            {
                asText = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                    .GetString(content);
            }
            catch (DecoderFallbackException)
            {
                // leave asText null - reported as binary content below
            }

            if (asText != null)
            {
                try
                {
                    using var doc = JsonDocument.Parse(asText);
                    sb.AppendLine(JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true }));
                }
                catch (JsonException)
                {
                    sb.AppendLine(asText); // valid UTF-8 text, just not JSON - show as-is
                }
            }
            else
            {
                sb.AppendLine($"（{content.Length:N0} bytes 二進位內容，非 UTF-8 文字）");
            }
        }

        sb.AppendLine();
        sb.AppendLine("=== 簽署者（SignerInfos）===");
        if (cms.SignerInfos.Count == 0)
        {
            sb.AppendLine("（無簽署者資訊）");
        }
        else
        {
            var i = 1;
            foreach (var signer in cms.SignerInfos)
            {
                sb.AppendLine($"[{i++}] 摘要演算法：{signer.DigestAlgorithm.FriendlyName}");
                var cert = signer.Certificate;
                if (cert != null)
                {
                    sb.AppendLine($"    憑證主體 (Subject)：{cert.Subject}");
                    sb.AppendLine($"    憑證發行者 (Issuer)：{cert.Issuer}");
                    sb.AppendLine($"    序號 (Serial Number)：{cert.SerialNumber}");
                    sb.AppendLine($"    有效期間：{cert.NotBefore:yyyy-MM-dd} ~ {cert.NotAfter:yyyy-MM-dd}");
                    sb.AppendLine($"    指紋 (Thumbprint)：{cert.Thumbprint}");
                }
                else
                {
                    sb.AppendLine("    （找不到對應憑證 - 可能未隨附於此 PKCS#7 結構中）");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("=== 內嵌憑證（Certificates）===");
        if (cms.Certificates.Count == 0)
        {
            sb.AppendLine("（無內嵌憑證）");
        }
        else
        {
            foreach (var cert in cms.Certificates)
            {
                sb.AppendLine($"- {cert.Subject}（{cert.NotBefore:yyyy-MM-dd} ~ {cert.NotAfter:yyyy-MM-dd}）");
            }
        }

        return (sb.ToString(), null);
    }
}
