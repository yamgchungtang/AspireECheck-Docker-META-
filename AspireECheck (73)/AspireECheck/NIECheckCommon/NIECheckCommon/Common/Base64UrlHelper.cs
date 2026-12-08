using System;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// Base64URL (RFC 4648 §5, no padding) encode/decode helpers.
    ///
    /// 電子支票OpenAPI介接規格說明書銀行版 肆-四「JWS 訊息簽章」explicitly requires BASE64URL
    /// encoding (須採用BASE64URL編碼) for the JWS "payload", "protected", and "signature"
    /// values. Standard Base64 (System.Convert.ToBase64String) can emit '+', '/', and '='
    /// which are not valid in Base64URL and are not guaranteed to be accepted/round-tripped
    /// by a strictly spec-conformant counterpart (e.g. the production 票據交換所 platform,
    /// or another bank's independently built system).
    /// </summary>
    public static class Base64UrlHelper
    {
        /// <summary>
        /// Encodes bytes as unpadded Base64URL.
        /// </summary>
        public static string Encode(byte[] bytes)
        {
            if (bytes == null) return null;
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        /// <summary>
        /// Converts an already-computed standard Base64 string (as produced by
        /// <see cref="Convert.ToBase64String(byte[])"/>) to Base64URL, without a decode/re-encode
        /// round trip. Useful when a lower-level API (e.g. a PKCS#7 signer) only knows how to
        /// produce standard Base64, but the caller needs to place the result into a spec field
        /// that requires Base64URL (e.g. a JWS "signature" member).
        /// </summary>
        public static string ToBase64Url(string standardBase64)
        {
            if (string.IsNullOrEmpty(standardBase64)) return standardBase64;
            return standardBase64.TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>
        /// Decodes Base64URL. Tolerant: also accepts standard Base64 (with '+'/'/'/'=')
        /// so it can safely read data produced by older, non-compliant senders, or by
        /// counterparts that use standard Base64 despite the spec.
        /// </summary>
        public static byte[] Decode(string value)
        {
            if (string.IsNullOrEmpty(value)) return Array.Empty<byte>();

            string s = value.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
                case 1: throw new FormatException("Invalid Base64/Base64URL string length.");
            }
            return Convert.FromBase64String(s);
        }
    }
}
