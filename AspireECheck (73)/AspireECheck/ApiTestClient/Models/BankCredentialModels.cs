using System.Security.Cryptography.X509Certificates;

namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIECheckCommon.Common.BankCredentialA (NIECheckCommon\Common\SignedDataService.cs) - a PFX-file-
/// based credential. pfxBytes round-trips as a base64 string in JSON (System.Text.Json's default byte[]
/// handling), matching how the server's Newtonsoft.Json model binder (NIECheck's Program.cs configures
/// AddNewtonsoftJson) also treats byte[] by default.
/// </summary>
public class BankCredentialA
{
    public byte[]? pfxBytes { get; set; }
    public string? pfxPassword { get; set; }
    public bool detached { get; set; } = true;
    public string digestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
}

/// <summary>
/// Mirrors NIECheckCommon.Common.BankCredentialB - a certificate-store-based credential. storeName/
/// storeLocation reuse the real System.Security.Cryptography.X509Certificates enums (available client-side
/// too, since this is a Windows WPF app) rather than re-declaring them as strings/ints - both Newtonsoft
/// (server) and System.Text.Json (client) default to serializing an unconverted enum as its underlying int
/// value, so using the actual enum type here guarantees the wire values line up with the server's without
/// having to hand-map names to numbers.
/// </summary>
public class BankCredentialB
{
    public string? certThumbprint { get; set; }
    public StoreName storeName { get; set; } = StoreName.My;
    public StoreLocation storeLocation { get; set; } = StoreLocation.CurrentUser;
    public bool detached { get; set; } = true;
    public string digestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
}

/// <summary>
/// Mirrors NIECheckCommon.Common.BankCredential - the body for POST /api/Issue/SetBankCredential and the
/// response shape of GET /api/Issue/GetBankCredential (IssueController.cs). Only one of bankCredentialA/
/// bankCredentialB should be set at a time per the server type's doc comment; both endpoints operate on a
/// single global slot (NIDictionary key "BankCredential", field "_ExchangeCenter") - there's no per-bank
/// selector, unlike BankInfoDB.
/// </summary>
public class BankCredential
{
    public BankCredentialA? bankCredentialA { get; set; }
    public BankCredentialB? bankCredentialB { get; set; }
}
