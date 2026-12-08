using System.Text;
using System.Text.RegularExpressions;
using Mammoth;

namespace BlazorAdminV3.Services;

public static class DocxDataUrlConverter
{
    public static async Task<string> ToHtmlAsync(string? docxDataUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(docxDataUrl))
            return string.Empty;

        var bytes = ExtractBytes(docxDataUrl);

        await using var ms = new MemoryStream(bytes);
        var result = await Task.Run(() =>
        {
            var converter = new DocumentConverter();
            return converter.ConvertToHtml(ms);
        }, cancellationToken);

        // 可依需求記錄 result.Warnings
        return result.Value ?? string.Empty;
    }

    private static byte[] ExtractBytes(string input)
    {
        var value = input.Trim();

        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var comma = value.IndexOf(',');
            if (comma < 0) throw new FormatException("無效的 Data URL。");

            var meta = value[..comma];
            var b64 = value[(comma + 1)..];

            var isDocxMime =
                meta.Contains("application/vnd.openxmlformats-officedocument.wordprocessingml.document", StringComparison.OrdinalIgnoreCase) ||
                meta.Contains("application/octet-stream", StringComparison.OrdinalIgnoreCase);

            if (!isDocxMime)
                throw new FormatException("Data URL 不是 docx MIME type。");

            return Convert.FromBase64String(b64);
        }

        // 支援純 base64
        return Convert.FromBase64String(value);
    }
}