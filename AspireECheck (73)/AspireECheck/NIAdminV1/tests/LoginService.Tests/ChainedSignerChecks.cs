using NIECheckCommon.Common;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

/// <summary>
/// Checks for the hash-chained multi-signature CMS used by sequential signing. Uses in-memory self-signed
/// certificates (no certificate store, no database). Same convention as ControllerChecks: returns the
/// number of passed checks and throws on the first failure.
/// </summary>
static class ChainedSignerChecks
{
    static X509Certificate2 NewCert(string cn)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest($"CN={cn}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var tmp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        // Re-import so the private key is exportable the way DotNetUtilities.GetKeyPair needs.
        return new X509Certificate2(tmp.Export(X509ContentType.Pfx, "t"), "t", X509KeyStorageFlags.Exportable);
    }

    static void Check(bool ok, string message, ref int n)
    {
        if (!ok) throw new Exception("FAIL " + message);
        n++; Console.WriteLine("PASS " + message);
    }

    public static int Run()
    {
        int n = 0;
        string content = "eyJjaGVja0Jhc2VJbmZvIjp7ImNoZWNrTm8iOiJBQjEyMzQ1NiJ9fQ"; // stands in for UnsignedPayloadBase64
        byte[] contentBytes = Encoding.UTF8.GetBytes(content);
        using var a = NewCert("agent"); using var b = NewCert("supervisor"); using var c = NewCert("ceo");

        // Sign in order, each committing to the previous signature.
        string s0 = ChainedPkcs7Signer.SignChained(content, a, 0, null);
        byte[] h0 = ChainedPkcs7Signer.GetSoloSignatureHash(s0);
        string s1 = ChainedPkcs7Signer.SignChained(content, b, 1, h0);
        byte[] h1 = ChainedPkcs7Signer.GetSoloSignatureHash(s1);
        string s2 = ChainedPkcs7Signer.SignChained(content, c, 2, h1);

        string m01 = BouncyCastlePkcs7Signer.MergeSignedData(new[] { s0, s1 });
        string m012 = BouncyCastlePkcs7Signer.MergeSignedData(new[] { m01, s2 });

        Check(ChainedPkcs7Signer.TryVerifyChain(s0, contentBytes, 1, out _, out var hs0) && hs0.Count == 1, "chain: single signer verifies", ref n);
        Check(ChainedPkcs7Signer.TryVerifyChain(m012, contentBytes, 3, out var err, out var hs) && hs.Count == 3,
              "chain: three-signer merged CMS verifies (" + err + ")", ref n);
        Check(hs[0].AsSpan().SequenceEqual(h0) && hs[1].AsSpan().SequenceEqual(h1), "chain: returned hashes match each signer's solo hash", ref n);

        // Order of the merge input must not matter (DER SET OF re-sorts SignerInfos); the chain is walked via hashes.
        string mShuffled = BouncyCastlePkcs7Signer.MergeSignedData(new[] { s2, s0, s1 });
        Check(ChainedPkcs7Signer.TryVerifyChain(mShuffled, contentBytes, 3, out _, out _), "chain: merge order is irrelevant", ref n);

        // Wrong content.
        Check(!ChainedPkcs7Signer.TryVerifyChain(m012, Encoding.UTF8.GetBytes(content + "x"), 3, out _, out _), "chain: altered content is rejected", ref n);

        // Missing middle signer -> chain breaks.
        string noMiddle = BouncyCastlePkcs7Signer.MergeSignedData(new[] { s0, s2 });
        Check(!ChainedPkcs7Signer.TryVerifyChain(noMiddle, contentBytes, 2, out _, out _), "chain: skipping a signer is rejected", ref n);

        // Wrong signer count expectation.
        Check(!ChainedPkcs7Signer.TryVerifyChain(m01, contentBytes, 3, out _, out _), "chain: too few signers is rejected", ref n);

        // A signature that chains to the wrong predecessor (signer 1 signed against genesis instead of h0).
        string bad1 = ChainedPkcs7Signer.SignChained(content, b, 1, null);
        string forked = BouncyCastlePkcs7Signer.MergeSignedData(new[] { s0, bad1 });
        Check(!ChainedPkcs7Signer.TryVerifyChain(forked, contentBytes, 2, out _, out _), "chain: fork / wrong predecessor is rejected", ref n);

        // Same payload, same signers, but replayed signature from another document does not fit.
        string other = "b3RoZXItcGF5bG9hZA";
        string o0 = ChainedPkcs7Signer.SignChained(other, a, 0, null);
        string mixed = BouncyCastlePkcs7Signer.MergeSignedData(new[] { s0, o0 });
        Check(!ChainedPkcs7Signer.TryVerifyChain(mixed, contentBytes, 2, out _, out _), "chain: signature over a different document is rejected", ref n);
        return n;
    }
}
