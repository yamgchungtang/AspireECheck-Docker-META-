using System.IO;
using System.Windows;

namespace NIAdminV1Client.Windows;

/// <summary>
/// Modeless PDF preview window backed by WebView2 (Chromium/Edge's built-in PDF viewer). WebView2 has no
/// simple in-memory byte[]-navigation API for PDFs specifically, so the bytes are written to a temp file
/// and navigated to via a file:// Uri instead. The temp file is best-effort deleted on Closed - if
/// WebView2's renderer process still has it open at that exact moment the delete silently fails, and the
/// OS's own temp-folder cleanup picks it up eventually instead.
/// </summary>
public partial class PdfViewerWindow : Window
{
    private readonly string _tempFilePath;

    public PdfViewerWindow(byte[] pdfBytes, string? fileName)
    {
        InitializeComponent();

        var displayName = string.IsNullOrEmpty(fileName) ? "(未命名 PDF)" : fileName;
        TitleText.Text = $"{displayName}（{pdfBytes.Length:N0} bytes）";
        Title = $"PDF 檢視 - {displayName}";

        _tempFilePath = Path.Combine(Path.GetTempPath(), $"NIAdminV1Client_{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(_tempFilePath, pdfBytes);

        Loaded += PdfViewerWindow_Loaded;
        Closed += PdfViewerWindow_Closed;
    }

    private async void PdfViewerWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await Viewer.EnsureCoreWebView2Async();
            Viewer.CoreWebView2.Navigate(new Uri(_tempFilePath).AbsoluteUri);
        }
        catch (Exception ex)
        {
            // Most likely cause: the WebView2 Runtime isn't installed on this machine. Report it inline
            // instead of letting an unhandled exception crash the whole NIAdminV1Client app.
            TitleText.Text = $"無法載入 PDF 檢視器（可能尚未安裝 WebView2 執行階段）：{ex.Message}";
        }
    }

    private void PdfViewerWindow_Closed(object? sender, EventArgs e)
    {
        try
        {
            if (File.Exists(_tempFilePath)) File.Delete(_tempFilePath);
        }
        catch (IOException)
        {
            // Best-effort cleanup only - see class-level doc comment.
        }
    }
}
