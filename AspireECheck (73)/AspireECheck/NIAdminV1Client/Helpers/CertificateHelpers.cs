using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows;

namespace NIAdminV1Client.Helpers;

/// <summary>
/// Windows certificate-store helpers shared across panes/windows. Relocated here from the original
/// multi-service ApiTestClient's NIBankECheckPane (PromptForSigningCertificateThumbprint) when this
/// project was extracted to be NIAdminV1-only and NIBankECheckPane was removed - EndorsementWindow
/// still needs it for its own 背書轉讓 signing step, but there is no longer a NIBankECheckPane class in
/// this project to host it on.
/// </summary>
internal static class CertificateHelpers
{
    /// <summary>
    /// Pops up the native Windows certificate-selection dialog (the same one IE/Edge show for client-cert
    /// auth) over CurrentUser\My, restricted to certificates that actually carry a private key (anything
    /// else can't be used to sign). Returns the selected certificate's thumbprint, or null if the user
    /// cancelled or the store has no signable certificates.
    /// </summary>
    internal static string? PromptForSigningCertificateThumbprint()
    {
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

        var signable = new X509Certificate2Collection();
        foreach (var cert in store.Certificates)
        {
            if (cert.HasPrivateKey) signable.Add(cert);
        }

        if (signable.Count == 0)
        {
            MessageBox.Show("目前使用者的憑證存放區（CurrentUser\\My）中找不到含私鑰的憑證。",
                "找不到可用憑證", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        var selected = X509Certificate2UI.SelectFromCollection(
            signable, "選擇簽章憑證", "請選擇要用來簽章 GetBase64ToSign 回傳內容的憑證（需含私鑰）：",
            X509SelectionFlag.SingleSelection);

        return selected.Count == 0 ? null : selected[0].Thumbprint;
    }
}
