using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace NIAdminV1Client.Windows;

/// <summary>
/// Modal form collecting one ECheck.Models.API01.Proof entry (執票人所需之對帳及銷帳單據資料陣列 - one item of
/// UserUnsignedData.proofs) for IssueCheckWindow's "新增單據（Add Proof）" button. Per what was asked for:
/// - attachFile is a full data URL string ("data:<mime>;base64,<...>"), not bare base64 - built here from
///   the file the user picks via BrowseFileButton_Click.
/// - proofName defaults to the picked file's name (still editable, since the model's own [StringLength(80)]
///   can be shorter than some real file names).
/// - proofNumber is the 1-based sequential index of this entry among the ones already added in
///   IssueCheckWindow - passed in by the caller (not user-entered) and shown read-only here.
/// proofDate has no equivalent in the ask but is [Required] server-side (8-digit yyyyMMdd) - defaulted to
/// today via ProofDatePicker so the form doesn't block on a field nobody asked about, while still letting it
/// be changed.
/// </summary>
public partial class AddProofWindow : Window
{
    private byte[]? _fileBytes;
    private string? _fileMimeType;

    /// <summary>Populated only when the user clicks "新增" (DialogResult == true); null otherwise.</summary>
    public ECheck.Models.API01.Proof? Result { get; private set; }

    /// <param name="proofNumber">1-based sequential index of this entry (IssueCheckWindow's current
    /// proof count + 1) - purely positional, matching what was asked for ("proofNumber is the seq
    /// index"), so it is shown read-only rather than collected from the user.</param>
    public AddProofWindow(int proofNumber)
    {
        InitializeComponent();
        ProofNumberText.Text = proofNumber.ToString();
        ProofDatePicker.SelectedDate = DateTime.Today;
    }

    private void BrowseFileButton_Click(object sender, RoutedEventArgs e)
    {
        // Filter left open ("所有檔案") - a 對帳/銷帳單據 attachment is as likely to be a scanned PDF as an
        // image of a receipt, and the server side has no file-type restriction on attachFile beyond the
        // ~1MB base64-encoded size hinted at in Proof.attachFile's own doc comment.
        var dialog = new OpenFileDialog
        {
            Filter = "所有檔案|*.*|PDF 檔案|*.pdf|圖片檔案|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;*.tiff"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            _fileBytes = File.ReadAllBytes(dialog.FileName);
            _fileMimeType = GetMimeType(Path.GetExtension(dialog.FileName));
            var fileName = Path.GetFileName(dialog.FileName);

            SelectedFileText.Text = $"已選擇檔案：{fileName}（{_fileBytes.Length:N0} bytes）";
            // proofName defaults to the selected file's name, per what was asked for ("proofName is the
            // selected file name") - only auto-fills when still blank so re-browsing doesn't clobber a name
            // the user already typed over it.
            if (string.IsNullOrWhiteSpace(ProofNameBox.Text))
            {
                ProofNameBox.Text = fileName.Length > 80 ? fileName[..80] : fileName;
            }
            ValidationText.Text = "";
        }
        catch (IOException ex)
        {
            _fileBytes = null;
            _fileMimeType = null;
            SelectedFileText.Text = "尚未選擇檔案。";
            ValidationText.Text = $"讀取檔案失敗：{ex.Message}";
        }
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        if (_fileBytes is null)
        {
            ValidationText.Text = "請先選擇單據附件檔案。";
            return;
        }
        if (string.IsNullOrWhiteSpace(ProofNameBox.Text))
        {
            ValidationText.Text = "「單據名稱」為必要欄位。";
            return;
        }
        if (ProofDatePicker.SelectedDate is not { } proofD)
        {
            ValidationText.Text = "請選擇單據日期。";
            return;
        }

        var attachFile = $"data:{_fileMimeType};base64,{Convert.ToBase64String(_fileBytes)}";

        Result = new ECheck.Models.API01.Proof
        {
            proofName = ProofNameBox.Text.Trim(),
            proofNumber = ProofNumberText.Text,
            proofDate = proofD.ToString("yyyyMMdd"),
            attachFile = attachFile,
        };

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    /// <summary>Minimal extension-to-MIME lookup for the data URL prefix - covers the common cases a
    /// scanned/photographed 對帳單據 is likely to be. Falls back to application/octet-stream (still a valid
    /// data URL, just without a specific type) rather than guessing or blocking the upload.</summary>
    private static string GetMimeType(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        ".tif" or ".tiff" => "image/tiff",
        ".txt" => "text/plain",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream",
    };
}
