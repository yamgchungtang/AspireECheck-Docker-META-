using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace NIAdminV1Client.Windows;

/// <summary>
/// Modeless plain-text viewer for one Ingoing-query detail field's full, untruncated value (see
/// CheckDBExDetailField.DisplayValue/IsTruncated and NIBankECheckPane.xaml.cs's
/// ViewFullValueButton_Click) - some values (e.g. userSignedInfo.userSignedSignature, a PKCS#7 signature
/// blob, or one of the attachFile diagnostic notes with an exception message attached) run well past what
/// usefully fits inline in a detail-grid row, so this shows the whole thing in a wrapped, scrollable,
/// read-only, copyable TextBox instead. ToggleBase64Button additionally lets a Base64 value be viewed as
/// decoded UTF-8 text, and ParsePkcs7Button parses it as a PKCS#7/CMS SignedData envelope (what a
/// userSignedSignature/userSigndValue-style field actually is) and shows its embedded signed content plus
/// signer/certificate details - both switch back to the original with a second click.
/// </summary>
public partial class FullValueWindow : Window
{
    private enum ViewMode { Original, Utf8Text, Pkcs7Summary }

    private readonly string _originalValue;
    private ViewMode _mode = ViewMode.Original;

    public FullValueWindow(string fieldName, string value)
    {
        InitializeComponent();
        Title = $"完整內容 - {fieldName}";
        FieldNameText.Text = fieldName;
        _originalValue = value;
        ValueTextBox.Text = value;
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e) => Clipboard.SetText(ValueTextBox.Text);

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowOriginal()
    {
        ValueTextBox.Text = _originalValue;
        _mode = ViewMode.Original;
        ToggleBase64Button.Content = "Base64 → 文字";
        ParsePkcs7Button.Content = "解析 PKCS#7";
        DecodeStatusText.Text = "";
    }

    /// <summary>
    /// Switches ValueTextBox between the original value and a decoded-as-UTF8 attempt of it as Base64, and
    /// back. Always decodes from _originalValue (never from whatever ValueTextBox currently shows), so
    /// toggling back and forth repeatedly (or switching between this and ParsePkcs7Button) can't compound.
    /// NormalizeBase64 mirrors CheckDBExQueryModels.cs's own normalization (a "data:...;base64," prefix,
    /// URL-safe alphabet, missing '=' padding, stray whitespace) since a value here can be the exact same
    /// attachFile string that needed that there. A value that isn't valid Base64, or that decodes to bytes
    /// which aren't valid UTF-8 text (most likely a binary attachment, or a PKCS#7 envelope - see
    /// ParsePkcs7Button instead), reports why instead of silently showing garbage.
    /// </summary>
    private void ToggleBase64Button_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == ViewMode.Utf8Text)
        {
            ShowOriginal();
            return;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(NormalizeBase64(_originalValue));
        }
        catch (FormatException ex)
        {
            DecodeStatusText.Text = $"不是有效的 Base64：{ex.Message}";
            return;
        }

        string text;
        try
        {
            // throwOnInvalidBytes: true - otherwise GetString silently replaces bad bytes with U+FFFD
            // instead of telling us this wasn't actually text (e.g. a genuinely binary attachment).
            text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            DecodeStatusText.Text = $"解碼後的 {bytes.Length:N0} bytes 不是有效的 UTF-8 文字（可能是二進位附件，如圖片/PDF/Excel，或 PKCS#7 簽章 - 可改用「解析 PKCS#7」）。";
            return;
        }

        ValueTextBox.Text = text;
        _mode = ViewMode.Utf8Text;
        ToggleBase64Button.Content = "還原為 Base64";
        ParsePkcs7Button.Content = "解析 PKCS#7";
        DecodeStatusText.Text = "";
    }

    /// <summary>
    /// Parses the Base64-decoded bytes as a PKCS#7/CMS SignedData envelope (System.Security.Cryptography.
    /// Pkcs.SignedCms, .NET's own cross-platform CMS implementation - a read-only Decode, unrelated to
    /// this app's own BouncyCastlePkcs7Signer which only handles the signing side) and shows: the embedded
    /// signed content (ContentInfo.Content - pretty-printed as JSON when it parses as JSON, since that's
    /// what checkBaseInfo/payeeInfo etc. actually are here), each signer's digest algorithm and certificate
    /// (subject/issuer/serial/validity/thumbprint), and every certificate embedded in the envelope. Always
    /// parses from _originalValue - see ToggleBase64Button_Click's doc comment for why.
    /// </summary>
    private void ParsePkcs7Button_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == ViewMode.Pkcs7Summary)
        {
            ShowOriginal();
            return;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(NormalizeBase64(_originalValue));
        }
        catch (FormatException ex)
        {
            DecodeStatusText.Text = $"不是有效的 Base64：{ex.Message}";
            return;
        }

        var cms = new SignedCms();
        try
        {
            cms.Decode(bytes);
        }
        catch (CryptographicException ex)
        {
            DecodeStatusText.Text = $"不是有效的 PKCS#7 SignedData（{bytes.Length:N0} bytes）：{ex.Message}";
            return;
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
                asText = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(content);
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

        ValueTextBox.Text = sb.ToString();
        _mode = ViewMode.Pkcs7Summary;
        ParsePkcs7Button.Content = "顯示原始內容";
        ToggleBase64Button.Content = "Base64 → 文字";
        DecodeStatusText.Text = "";
    }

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
