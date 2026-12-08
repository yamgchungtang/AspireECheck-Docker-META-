using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Utilities.Collections;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// Chained (hash-linked) multi-signature support for the sequential-signing workflow.
    ///
    /// Every signer signs the SAME encapsulated content (so every SignerInfo still verifies
    /// independently against the same payload, which is what the clearing-house verification of
    /// TransData.userSignedSignature expects). The chain lives in a SIGNED attribute of each
    /// SignerInfo: signer k's signed attributes carry (index k, SHA-256 of signer k-1's signature
    /// value). Signer 0 carries 32 zero bytes. Because the attribute is covered by that signer's own
    /// signature, signer k cryptographically commits to "I signed after exactly that signature", so the
    /// order and the presence of every earlier signature cannot be altered afterwards.
    ///
    /// NOTE: DER SET OF sorts its members, so the SignerInfo order inside a merged CMS is NOT the
    /// signing order. Verification therefore walks the chain via the hash links, never via position.
    ///
    /// CAVEAT: written without a compiler in the authoring environment (no dotnet SDK available).
    /// BouncyCastle member names follow BouncyCastle.Cryptography 2.x; fix any signature mismatch the
    /// IDE reports - the approach is sound either way.
    /// </summary>
    public static class ChainedPkcs7Signer
    {
        /// <summary>
        /// Private-use OID for the chain attribute. Placeholder under a private-enterprise arc - replace
        /// with an OID registered to the organisation before production use.
        /// </summary>
        public const string ChainAttributeOid = "1.3.6.1.4.1.99999.2.1";

        public static readonly byte[] GenesisHash = new byte[32];

        /// <summary>
        /// Produces this signer's SOLO encapsulated CMS (plain Base64) over <paramref name="toBeSigned"/>,
        /// with the chain attribute (index, previous signature hash) in its signed attributes, using the
        /// certificate (with exportable RSA key) found by thumbprint in the given store.
        /// </summary>
        public static string SignChainedFromStore(
            string toBeSigned,
            string thumbprint,
            int index,
            byte[]? previousSignatureHash,
            StoreName storeName = StoreName.My,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            string digestOid = "2.16.840.1.101.3.4.2.1")
        {
            using var store = new X509Store(storeName, storeLocation);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint.Replace(" ", ""), false);
            if (found.Count == 0) throw new Exception("找不到憑證");
            return SignChained(toBeSigned, found[0], index, previousSignatureHash, digestOid);
        }

        /// <summary>Same as <see cref="SignChainedFromStore"/> but with the certificate (exportable RSA key) supplied directly.</summary>
        public static string SignChained(
            string toBeSigned,
            X509Certificate2 winCert,
            int index,
            byte[]? previousSignatureHash,
            string digestOid = "2.16.840.1.101.3.4.2.1")
        {
            if (string.IsNullOrWhiteSpace(toBeSigned)) throw new ArgumentNullException(nameof(toBeSigned));
            previousSignatureHash ??= GenesisHash;
            if (previousSignatureHash.Length != 32)
                throw new ArgumentException("previousSignatureHash must be a SHA-256 value (32 bytes).", nameof(previousSignatureHash));

            var bcCert = Org.BouncyCastle.Security.DotNetUtilities.FromX509Certificate(winCert);
            var rsa = winCert.GetRSAPrivateKey() ?? throw new Exception("憑證沒有可用的 RSA 私鑰。");
            var keyPair = Org.BouncyCastle.Security.DotNetUtilities.GetKeyPair(rsa);

            // DerSequence is both an Asn1Encodable and an IReadOnlyCollection<Asn1Encodable>, which makes
            // new DerSet(sequence) ambiguous - hand DerSet an explicit single Asn1Encodable.
            Asn1Encodable chainValue = new DerSequence(new DerInteger(index), new DerOctetString(previousSignatureHash));
            var attr = new Org.BouncyCastle.Asn1.Cms.Attribute(
                new DerObjectIdentifier(ChainAttributeOid),
                new DerSet(chainValue));
            var vec = new Asn1EncodableVector();
            vec.Add(attr);
            var signedAttrs = new DefaultSignedAttributeTableGenerator(new AttributeTable(vec));

            var generator = new CmsSignedDataGenerator();
            generator.AddSigner(keyPair.Private, bcCert, digestOid, signedAttrs, null);
            generator.AddCertificates(CollectionUtilities.CreateStore(new List<X509Certificate> { bcCert }));

            byte[] data = Encoding.UTF8.GetBytes(toBeSigned);
            CmsSignedData signed = generator.Generate(new CmsProcessableByteArray(data), true);
            return Convert.ToBase64String(signed.GetEncoded());
        }

        /// <summary>SHA-256 of the (single) signer's signature value in a SOLO CMS - the value the next signer chains to.</summary>
        public static byte[] GetSoloSignatureHash(string soloPkcs7Base64)
        {
            var cms = new CmsSignedData(Convert.FromBase64String(soloPkcs7Base64));
            var signers = cms.GetSignerInfos().GetSigners().ToList();
            if (signers.Count != 1) throw new InvalidOperationException("預期 solo CMS 只含一位簽署人。");
            return SHA256.HashData(signers[0].GetSignature());
        }

        /// <summary>
        /// Verifies a merged CMS: the embedded content equals <paramref name="expectedContent"/>, every
        /// SignerInfo verifies, every SignerInfo carries the chain attribute, and the chain is one
        /// unbroken line (genesis -> 0 -> 1 -> ... -> n-1) with each signer's index matching its position
        /// and each previous-hash equal to SHA-256 of the previous signature value.
        /// Returns the signature hashes in chain order.
        /// </summary>
        public static bool TryVerifyChain(
            string mergedPkcs7Base64,
            byte[] expectedContent,
            int expectedSignerCount,
            out string error,
            out List<byte[]> signatureHashesInOrder)
        {
            error = "";
            signatureHashesInOrder = new List<byte[]>();
            try
            {
                var cms = new CmsSignedData(Convert.FromBase64String(mergedPkcs7Base64));
                if (cms.SignedContent == null) { error = "PKCS#7 未內嵌原始內容。"; return false; }
                byte[] actual;
                using (var ms = new MemoryStream()) { cms.SignedContent.Write(ms); actual = ms.ToArray(); }
                if (!actual.AsSpan().SequenceEqual(expectedContent)) { error = "PKCS#7 內嵌內容與預期不符。"; return false; }

                var certs = cms.GetCertificates();
                var oid = new DerObjectIdentifier(ChainAttributeOid);
                var byPrev = new Dictionary<string, (SignerInformation Si, int Index)>();
                foreach (SignerInformation si in cms.GetSignerInfos().GetSigners())
                {
                    var match = certs.EnumerateMatches(si.SignerID).FirstOrDefault();
                    if (match == null) { error = "找不到簽署人憑證。"; return false; }
                    if (!si.Verify(match)) { error = "簽章驗證失敗。"; return false; }

                    var a = si.SignedAttributes?[oid];
                    if (a == null || a.AttrValues.Count != 1) { error = "簽章缺少鏈結屬性。"; return false; }
                    var seq = Asn1Sequence.GetInstance(a.AttrValues[0]);
                    int idx = DerInteger.GetInstance(seq[0]).IntValueExact;
                    byte[] prev = Asn1OctetString.GetInstance(seq[1]).GetOctets();
                    string key = Convert.ToHexString(prev);
                    if (!byPrev.TryAdd(key, (si, idx))) { error = "簽章鏈出現分叉或重複。"; return false; }
                }

                if (byPrev.Count != expectedSignerCount) { error = $"簽署人數 {byPrev.Count} 與預期 {expectedSignerCount} 不符。"; return false; }

                byte[] cursor = GenesisHash;
                for (int i = 0; i < expectedSignerCount; i++)
                {
                    if (!byPrev.TryGetValue(Convert.ToHexString(cursor), out var node)) { error = $"簽章鏈在第 {i} 位中斷。"; return false; }
                    if (node.Index != i) { error = $"第 {i} 位簽署人的序號屬性為 {node.Index}。"; return false; }
                    cursor = SHA256.HashData(node.Si.GetSignature());
                    signatureHashesInOrder.Add(cursor);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
