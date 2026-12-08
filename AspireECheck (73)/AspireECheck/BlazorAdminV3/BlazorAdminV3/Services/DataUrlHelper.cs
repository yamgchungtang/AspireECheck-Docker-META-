using ImageMagick;

namespace BlazorAdminV3.Services;

public static class DataUrlHelper
{
    public static async Task<string> ToDataUrlAsync(
        Stream input,
        string? fileName = null,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));

        if (input.CanSeek) input.Position = 0;

        var mime = !string.IsNullOrWhiteSpace(contentType)
            ? contentType
            : GetMimeTypeFromFileName(fileName);

        // PDF / Office 等：直接 Base64（非同步）
        if (!string.IsNullOrWhiteSpace(mime))
        {
            if (input.CanSeek) input.Position = 0;
            await using var ms = new MemoryStream();
            await input.CopyToAsync(ms, cancellationToken);
            return $"data:{mime};base64,{Convert.ToBase64String(ms.ToArray())}";
        }

        // 其他嘗試當圖片處理
        if (input.CanSeek) input.Position = 0;
        await using var imgMs = new MemoryStream();
        await input.CopyToAsync(imgMs, cancellationToken);

        using var image = new MagickImage(imgMs.ToArray());
        var format = image.Format == MagickFormat.Unknown ? MagickFormat.Png : image.Format;
        var bytes = image.ToByteArray(format);

        var imageMime = format switch
        {
            MagickFormat.Jpeg => "image/jpeg",
            MagickFormat.Png => "image/png",
            MagickFormat.Gif => "image/gif",
            MagickFormat.WebP => "image/webp",
            MagickFormat.Bmp => "image/bmp",
            MagickFormat.Tiff => "image/tiff",
            MagickFormat.Svg => "image/svg+xml",
            MagickFormat.Pdf => "application/pdf",
            _ => "application/octet-stream"
        };

        return $"data:{imageMime};base64,{Convert.ToBase64String(bytes)}";
    }

    private static string? GetMimeTypeFromFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            ".tif" or ".tiff" => "image/tiff",
            ".svg" => "image/svg+xml",
            _ => null
        };
    }
}