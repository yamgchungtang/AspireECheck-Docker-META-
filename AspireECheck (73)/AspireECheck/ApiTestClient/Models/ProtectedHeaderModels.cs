namespace ApiTestClient.Models;

/// <summary>
/// Mirrors NIECheckCommon.Models.ProtectedHeader / ProtectedHeaderBase (NIECheckCommon\Models\
/// ExchangeModels.cs) - the body for POST .../SetBankProtectedHeader and the response shape of
/// GET .../GetBankProtectedHeader on both InGoingController and OutGoingController. Represents the
/// (unencoded) JWS Protected Header used when signing/verifying exchanged messages.
/// </summary>
public class ProtectedHeader
{
    public string typ { get; set; } = "JOSE+JSON";
    public string cty { get; set; } = "JSON";
    public string alg { get; set; } = "PS512";
    public int timeStamp { get; set; } = (int)System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public string? kid { get; set; }
}
