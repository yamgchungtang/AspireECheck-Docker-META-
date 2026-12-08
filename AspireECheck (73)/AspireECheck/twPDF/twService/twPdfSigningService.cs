// Linux-friendly replacement for Spire.PDF's DigitalSign/DigitalSignBytes (see
// Common\Spire.pdf\DynamicStampService.cs), built on twPDF/iText4 + BouncyCastle (a detached PKCS#7/CMS
// signature, the standard approach classic iTextSharp uses).
//
// This does NOT reuse twService.twDocument.CreateSignature(byte[], ...) even though that method (and its
// SignPdfDetached logic, which this file's structure is modeled on) already implements this same signing
// flow. Reason: twDocument.CreateSignature(byte[] bytes, ...) does `outputStream = new MemoryStream(bytes);`
// — a MemoryStream wrapping the INPUT array directly, which has a fixed, non-expandable buffer. A signed
// PDF is always larger than its input (the signature dictionary adds several KB), so writing the signed
// output through that stream would throw NotSupportedException in practice. This class instead opens its
// own reader/stamper against a fresh, growable MemoryStream and ports the same BouncyCastle CMS logic
// directly, sidestepping that bug rather than inheriting it.
//
// extern alias note: twPDF vendors its own copy of the BouncyCastle source (the "srcbc" folder) compiled
// directly INTO twPDFV20241029.dll under the namespace Org.BouncyCastle.* — it is not a reference to the
// BouncyCastle.Cryptography NuGet package. NIECheck also pulls in the real BouncyCastle.Cryptography
// package transitively (via SSH.NET), which defines the exact same type names in the exact same namespace.
// Since twPDF's own APIs (PdfSignatureAppearance.SetCrypto, PdfSignature, etc.) were compiled against ITS
// OWN vendored copy, we must construct and pass twPDF's versions specifically — not the NuGet package's —
// or the CLR will reject them as a different, incompatible type despite the identical name. The
// NIECheck.csproj ProjectReference for twPDF carries Aliases="global,twPDF" so this file can reach the
// vendored copy unambiguously via `extern alias twPDF;` while every other file keeps using twSharp/twService
// normally through the default "global" alias.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back. Signing code is security-sensitive — please also
// test against a real certificate and verify the resulting PDF's signature validates (e.g. in Acrobat)
// before relying on this in production.

using System.Collections;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using twSharp.text;
using twSharp.text.pdf;
using RectangleF = twService.Geometry.RectangleF;

// twPDF's own vendored BouncyCastle types, reached through the extern alias — these are the types
// twPDF's PdfSignatureAppearance/PdfSignature APIs actually expect, distinct from the NuGet package's.
using BcX509Certificate = Org.BouncyCastle.X509.X509Certificate;
using BcX509CertificateEntry = Org.BouncyCastle.Pkcs.X509CertificateEntry;
using BcAsymmetricKeyEntry = Org.BouncyCastle.Pkcs.AsymmetricKeyEntry;
using BcPkcs12Store = Org.BouncyCastle.Pkcs.Pkcs12Store;
using BcDotNetUtilities = Org.BouncyCastle.Security.DotNetUtilities;
using BcCmsSignedDataGenerator = Org.BouncyCastle.Cms.CmsSignedDataGenerator;
using BcCmsSignedData = Org.BouncyCastle.Cms.CmsSignedData;
using BcCmsProcessableByteArray = Org.BouncyCastle.Cms.CmsProcessableByteArray;
using BcX509CollectionStoreParameters = Org.BouncyCastle.X509.Store.X509CollectionStoreParameters;
using BcIX509Store = Org.BouncyCastle.X509.Store.IX509Store;
using BcX509StoreFactory = Org.BouncyCastle.X509.Store.X509StoreFactory;
// RFC 3161 timestamping (GetRfc3161TimestampAsync below) - same vendored-BouncyCastle-via-"global"-alias
// pattern as everything above, just from the Tsp/Math namespaces instead of X509/Pkcs/Cms.
using BcBigInteger = Org.BouncyCastle.Math.BigInteger;
using BcTimeStampRequest = Org.BouncyCastle.Tsp.TimeStampRequest;
using BcTimeStampRequestGenerator = Org.BouncyCastle.Tsp.TimeStampRequestGenerator;
using BcTimeStampResponse = Org.BouncyCastle.Tsp.TimeStampResponse;
using BcTspAlgorithms = Org.BouncyCastle.Tsp.TspAlgorithms;

namespace NIECheck.Common.twPDF
{
    public class TwPdfSigningService
    {
        /// <summary>Reserved space (bytes) for the signature's /Contents entry. Must be large enough for
        /// the certificate chain being used; increase if signing throws for a larger chain.</summary>
        private const int EstimatedSignatureSize = 15000;

        // ---- Certificate validation (see review: this file previously had no expiry/chain/timestamp
        // checks at all - SetCrypto's CRL list was hardcoded null and an expired cert could sign silently).
        // Three independent, escalating checks, matching the three cases discussed:
        //   1) ValidateCertificateExpiry   - local NotBefore/NotAfter check, no network, always safe to run.
        //   2) ValidateCertificateChain    - builds the chain against the machine trust store, optionally
        //                                    checking revocation online; needs a trust-store/network decision,
        //                                    so it's opt-in rather than forced on every signature.
        //   3) GetRfc3161TimestampAsync    - fetches an RFC 3161 timestamp token from a TSA for arbitrary
        //                                    data (typically the signature bytes), so the signature stays
        //                                    verifiable after the cert itself expires. Returns the raw
        //                                    encoded token; embedding it into the CMS unsigned attributes of
        //                                    SignDetached's output is a further integration step, not done
        //                                    here automatically (that requires changes to the
        //                                    CmsSignedDataGenerator call below and hasn't been build-tested).
        // ------------------------------------------------------------------------------------------------

        /// <summary>Case 1: throws if <paramref name="cert"/> is not currently within its validity period.
        /// Pure local check (X509Certificate2.NotBefore/NotAfter), no network access, safe to always run.</summary>
        public static void ValidateCertificateExpiry(X509Certificate2 cert)
        {
            if (cert == null) throw new ArgumentNullException(nameof(cert));

            DateTime now = DateTime.Now; // NotBefore/NotAfter are exposed in local time by X509Certificate2
            if (now < cert.NotBefore)
                throw new InvalidOperationException(
                    $"Certificate '{cert.Subject}' is not yet valid (NotBefore: {cert.NotBefore:u}, now: {now:u}).");
            if (now > cert.NotAfter)
                throw new InvalidOperationException(
                    $"Certificate '{cert.Subject}' has expired (NotAfter: {cert.NotAfter:u}, now: {now:u}).");
        }

        /// <summary>Case 2: builds <paramref name="cert"/>'s chain against the machine's trust store and
        /// throws with the specific chain-status problems if it doesn't validate. <paramref name="revocationMode"/>
        /// controls whether CRL/OCSP is checked online (the default) - pass <see cref="X509RevocationMode.NoCheck"/>
        /// for offline/air-gapped signing environments where there's no route to a CRL/OCSP endpoint, since
        /// X509Chain.Build will otherwise report a revocation-unavailable failure there.</summary>
        public static void ValidateCertificateChain(X509Certificate2 cert,
            X509RevocationMode revocationMode = X509RevocationMode.Online,
            TimeSpan? urlRetrievalTimeout = null)
        {
            if (cert == null) throw new ArgumentNullException(nameof(cert));

            using X509Chain chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = revocationMode;
            chain.ChainPolicy.RevocationFlag = X509RevocationFlag.EntireChain;
            chain.ChainPolicy.UrlRetrievalTimeout = urlRetrievalTimeout ?? TimeSpan.FromSeconds(15);

            bool built = chain.Build(cert);
            if (!built)
            {
                var problems = chain.ChainStatus
                    .Where(s => s.Status != X509ChainStatusFlags.NoError)
                    .Select(s => $"{s.Status}: {s.StatusInformation.Trim()}");
                throw new InvalidOperationException(
                    $"Certificate chain for '{cert.Subject}' did not validate: {string.Join("; ", problems)}");
            }
        }

        /// <summary>Case 3: requests an RFC 3161 timestamp token for <paramref name="dataToTimestamp"/>
        /// (SHA-256 hashed here before sending, per RFC 3161's message-imprint requirement) from the TSA at
        /// <paramref name="tsaUrl"/>, validates the response against the request, and returns the raw
        /// DER-encoded token bytes. Pass an existing <paramref name="httpClient"/> to reuse pooled
        /// connections/DI-managed lifetime; otherwise a short-lived one is created and disposed internally.
        /// Throws on a network failure, a non-success HTTP status, or if the TSA's response doesn't match
        /// the request (wrong nonce/digest/algorithm - see <see cref="BcTimeStampResponse.Validate"/>).</summary>
        public static async Task<byte[]> GetRfc3161TimestampAsync(byte[] dataToTimestamp, string tsaUrl, HttpClient? httpClient = null)
        {
            if (dataToTimestamp == null || dataToTimestamp.Length == 0)
                throw new ArgumentException("dataToTimestamp must not be empty.", nameof(dataToTimestamp));
            if (string.IsNullOrWhiteSpace(tsaUrl))
                throw new ArgumentException("tsaUrl must not be empty.", nameof(tsaUrl));

            byte[] digest;
            using (SHA256 sha256 = SHA256.Create())
            {
                digest = sha256.ComputeHash(dataToTimestamp);
            }

            BcTimeStampRequestGenerator requestGenerator = new BcTimeStampRequestGenerator();
            requestGenerator.SetCertReq(true); // ask the TSA to include its own signing cert in the response - needed to verify the token later
            BcBigInteger nonce = BcBigInteger.ValueOf(DateTime.UtcNow.Ticks ^ Environment.TickCount);
            BcTimeStampRequest request = requestGenerator.Generate(BcTspAlgorithms.Sha256, digest, nonce);

            bool ownsClient = httpClient == null;
            httpClient ??= new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            try
            {
                using ByteArrayContent content = new ByteArrayContent(request.GetEncoded());
                content.Headers.ContentType = new MediaTypeHeaderValue("application/timestamp-query");

                HttpResponseMessage httpResponse = await httpClient.PostAsync(tsaUrl, content).ConfigureAwait(false);
                httpResponse.EnsureSuccessStatusCode();
                byte[] responseBytes = await httpResponse.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

                BcTimeStampResponse response = new BcTimeStampResponse(responseBytes);
                response.Validate(request); // throws if nonce/digest/algorithm don't match what we sent

                if (response.TimeStampToken == null)
                {
                    throw new InvalidOperationException(
                        $"TSA at '{tsaUrl}' did not return a timestamp token (status {response.Status}: {response.GetStatusString()}).");
                }

                return response.TimeStampToken.GetEncoded();
            }
            finally
            {
                if (ownsClient) httpClient.Dispose();
            }
        }

        /// <summary>
        /// Signs <paramref name="pdfFile"/> with a certificate loaded from <paramref name="certificatePath"/>
        /// (a .pfx/.p12 file), producing a detached PKCS#7/CMS signature with a visible signature box.
        /// <paramref name="nPage"/> is 0-based and <paramref name="rectangleF"/> is top-down, matching
        /// Spire's DigitalSign conventions. <paramref name="ownerPass"/> is the INPUT PDF's own
        /// owner/permission password (needed to open and modify <paramref name="pdfFile"/> if it's itself
        /// password-protected) - not to be confused with <paramref name="pass"/>, which unlocks the
        /// certificate/.pfx file being signed with; pass "" (the default) for an unprotected input PDF.
        /// <paramref name="requireValidCertificate"/> (default true) runs
        /// <see cref="ValidateCertificateExpiry"/> before signing; pass a non-null
        /// <paramref name="chainRevocationMode"/> to additionally run <see cref="ValidateCertificateChain"/>
        /// (off by default - see that method's doc for why).
        /// </summary>
        public byte[] DigitalSign(byte[] pdfFile, int nPage, string certificatePath, string pass, RectangleF rectangleF,
            string ownerPass = "", bool requireValidCertificate = true, X509RevocationMode? chainRevocationMode = null)
        {
            byte[] certBytes = File.ReadAllBytes(certificatePath);
            return SignDetached(pdfFile, nPage, certBytes, pass, rectangleF, ownerPass, requireValidCertificate, chainRevocationMode);
        }

        /// <summary>Same as <see cref="DigitalSign"/>, but the certificate is supplied as raw .pfx/.p12 bytes.</summary>
        public byte[] DigitalSignBytes(byte[] pdfFile, int nPage, byte[] byteCertificate, string pass, RectangleF rectangleF,
            string ownerPass = "", bool requireValidCertificate = true, X509RevocationMode? chainRevocationMode = null)
        {
            return SignDetached(pdfFile, nPage, byteCertificate, pass, rectangleF, ownerPass, requireValidCertificate, chainRevocationMode);
        }

        private byte[] SignDetached(byte[] pdfFile, int nPage, byte[] certBytes, string pass, RectangleF rectangleF,
            string ownerPass = "", bool requireValidCertificate = true, X509RevocationMode? chainRevocationMode = null)
        {
            MemoryStream ms = new MemoryStream(); // fresh, growable — avoids twDocument.CreateSignature's fixed-buffer bug

            // Opening the input PDF itself needs ownerPass if it's protected - previously this had no
            // password parameter at all and unconditionally did `new PdfReader(pdfFile)`, so signing a
            // protected PDF threw BadPasswordException with no way to supply the password. Same
            // retry-with-owner-password pattern (and same close-before-replace fix) as
            // twPDFService.cs's CreateSignature/OpenEdit.
            PdfReader reader = new PdfReader(pdfFile);
            PdfStamper stamper;
            try
            {
                stamper = PdfStamper.CreateSignature(reader, ms, '\0', null, false);
            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                reader.Close();
                reader = new PdfReader(pdfFile, Encoding.UTF8.GetBytes(ownerPass));
                stamper = PdfStamper.CreateSignature(reader, ms, '\0', null, false);
            }

            try
            {
                int pageIndex = nPage + 1; // Spire pages are 0-based; twSharp/iText pages are 1-based
                // Previously returned pdfFile unsigned here with no error - a caller checking only
                // "did I get bytes back" would believe signing succeeded when it silently didn't.
                if (pageIndex < 1 || pageIndex > reader.NumberOfPages)
                    throw new ArgumentOutOfRangeException(nameof(nPage), nPage,
                        $"Page {nPage} (0-based) is out of range - the PDF has {reader.NumberOfPages} page(s).");

                Rectangle pageSize = reader.GetPageSize(pageIndex);
                float ury = pageSize.Height - rectangleF.Y; // Spire's top-down Y -> PDF bottom-up Y
                Rectangle rect = new Rectangle(rectangleF.X, ury - rectangleF.Height, rectangleF.X + rectangleF.Width, ury);

                AcroFields acroFields = reader.AcroFields;
                ArrayList signatureNames = acroFields.GetSignatureNames();

                // Load the certificate + private key (PKCS#12) — .NET's own X509Certificate2 is used just to
                // read the cert/key, then handed to BouncyCastle (twPDF's vendored copy) for CMS generation.
                X509Certificate2 signerCert = new X509Certificate2(certBytes, pass);

                // Cases 1 & 2 from the cert-validation review: previously nothing here checked whether the
                // certificate was expired or chain-trusted before happily producing a signature with it.
                if (requireValidCertificate)
                    ValidateCertificateExpiry(signerCert);
                if (chainRevocationMode.HasValue)
                    ValidateCertificateChain(signerCert, chainRevocationMode.Value);

                BcX509Certificate bcSignerCert = BcDotNetUtilities.FromX509Certificate(signerCert);
                string signatureAlgorithm = bcSignerCert.SigAlgName;
                string digestOid =
                    signatureAlgorithm.Contains("SHA1") ? BcCmsSignedDataGenerator.DigestSha1 :
                    signatureAlgorithm.Contains("SHA-384") ? BcCmsSignedDataGenerator.DigestSha384 :
                    signatureAlgorithm.Contains("SHA-512") ? BcCmsSignedDataGenerator.DigestSha512 :
                    BcCmsSignedDataGenerator.DigestSha256;

                BcPkcs12Store store;
                using (MemoryStream certStream = new MemoryStream(certBytes))
                {
                    store = new BcPkcs12Store(certStream, pass.ToCharArray());
                }
                string? alias = null;
                foreach (string currentAlias in store.Aliases)
                {
                    if (store.IsKeyEntry(currentAlias)) { alias = currentAlias; break; }
                }
                if (alias == null) throw new InvalidOperationException("No private key entry found in the supplied certificate.");

                BcAsymmetricKeyEntry keyEntry = store.GetKey(alias);
                BcX509CertificateEntry[] chain = store.GetCertificateChain(alias);

                BcCmsSignedDataGenerator generator = new BcCmsSignedDataGenerator();
                generator.AddSigner(keyEntry.Key, bcSignerCert, digestOid);

                BcX509Certificate[] bcCertChain = new BcX509Certificate[chain.Length + 1];
                bcCertChain[0] = bcSignerCert;
                for (int k = 0; k < chain.Length; k++) bcCertChain[k + 1] = chain[k].Certificate;

                List<BcX509Certificate> certList = new List<BcX509Certificate>(bcCertChain);
                BcX509CollectionStoreParameters storeParams = new BcX509CollectionStoreParameters(certList);
                BcIX509Store certs = BcX509StoreFactory.Create("CERTIFICATE/COLLECTION", storeParams);
                generator.AddCertificates(certs);

                // Visible signature appearance, placed on the requested page (the twDocument reference this
                // is modeled on hardcodes page 1 here — using the actual target page instead).
                PdfSignatureAppearance appearance = stamper.SignatureAppearance;
                appearance.SetVisibleSignature(rect, pageIndex, $"Signature[{signatureNames.Count + 1}]");

                PdfSignature pdfSignature = new PdfSignature(PdfName.ADOBE_PPKLITE, PdfName.ADBE_PKCS7_DETACHED);
                pdfSignature.Reason = "Digitally Signed";
                pdfSignature.Date = new PdfDate(DateTime.UtcNow);
                appearance.CryptoDictionary = pdfSignature;

                Hashtable exclusionSizes = new Hashtable();
                exclusionSizes.Add(PdfName.CONTENTS, EstimatedSignatureSize * 2 + 2);

                appearance.SetCrypto(keyEntry.Key, bcCertChain, null, PdfName.ADOBE_PPKLITE);
                appearance.PreClose(exclusionSizes);

                byte[] rangeByte;
                using (MemoryStream rangeMs = new MemoryStream())
                {
                    Stream rangeStream = appearance.RangeStream;
                    byte[] buffer = new byte[8192];
                    int bytesRead;
                    while ((bytesRead = rangeStream.Read(buffer, 0, buffer.Length)) > 0)
                        rangeMs.Write(buffer, 0, bytesRead);
                    rangeByte = rangeMs.ToArray();
                }

                BcCmsProcessableByteArray pdfContent = new BcCmsProcessableByteArray(rangeByte);
                BcCmsSignedData signedData = generator.Generate(pdfContent, false);
                byte[] signatureBytes = signedData.GetEncoded();

                if (signatureBytes.Length > EstimatedSignatureSize)
                    throw new InvalidOperationException(
                        $"Signature ({signatureBytes.Length} bytes) exceeded the reserved space ({EstimatedSignatureSize} bytes); " +
                        "increase EstimatedSignatureSize (likely cause: a longer certificate chain than expected).");

                byte[] paddedSignature = new byte[EstimatedSignatureSize];
                Array.Copy(signatureBytes, 0, paddedSignature, 0, signatureBytes.Length);

                PdfDictionary dic2 = new PdfDictionary();
                dic2.Put(PdfName.CONTENTS, new PdfString(paddedSignature).SetHexWriting(true));
                appearance.Close(dic2);
            }
            finally
            {
                // If signing threw above (e.g. the "signature exceeded reserved space" check), the
                // PdfSignatureAppearance was PreClose()'d but never Close()'d - stamper.Close() can then
                // throw its own secondary exception, which would silently replace/mask the real signing
                // error that's already propagating. Swallow-and-log here instead so the original
                // exception (the actionable one) is what the caller actually sees.
                try { stamper.Close(); }
                catch (Exception closeEx) { Console.Error.WriteLine($"SignDetached: stamper.Close() failed during cleanup: {closeEx.Message}"); }

                try { reader.Close(); }
                catch (Exception closeEx) { Console.Error.WriteLine($"SignDetached: reader.Close() failed during cleanup: {closeEx.Message}"); }
            }

            return ms.ToArray();
        }
    }
}
