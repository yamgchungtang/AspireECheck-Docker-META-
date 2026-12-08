//using crypto;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;
using ProtectedHeader = NIECheckCommon.Models.ProtectedHeader;


namespace NIECheckCommon.Common
{
    /// <summary>
    /// Provides a reusable service for sending HTTP POST requests with JSON-serialized payloads and deserializing the
    /// responses into specified types.
    /// </summary>
    /// <remarks>This service simplifies the process of making HTTP POST requests by handling JSON
    /// serialization and deserialization internally. It supports both relative URLs (using the base address of the
    /// provided <see cref="HttpClient"/>) and absolute URLs. The service ensures that the response status code
    /// indicates success before attempting to deserialize the response content.
    /// •	若你要使用 HttpClient 的 BaseAddress + 相對路徑，呼叫 PostAsync("api/Issue/SendCheck", req).
    ///•	若你要直接呼叫外部或完整路徑，呼叫 PostToUrlAsync("https://api.example.com/api/Issue/SendCheck", req)。
    ///•	兩個方法行為一致（序列化/反序列化、HTTP headers、失敗時會拋出例外）。需要改成回傳更詳細錯誤或不拋例外時我可以調整。

    /// </remarks>
    // 簡單、可重用的 POST 服務：將物件序列化為 JSON，POST，並反序列化回指定回應型別
    public class SignedDataService
    {
        private readonly HttpClient _http;

        public SignedDataService(HttpClient http) => _http = http;

        ///// <summary>
        ///// without signature
        ///// </summary>
        ///// <typeparam name = "TRequest" ></ typeparam >
        ///// < typeparam name="TResponse"></typeparam>
        ///// <param name = "relativeUrl" ></ param >
        ///// < param name="request"></param>
        ///// <param name = "ct" ></ param >
        ///// < returns ></ returns >
        //public async Task<TResponse?> PostAsync<TRequest, TResponse>(string relativeUrl, TRequest request, CancellationToken ct = default)
        //    where TRequest : class
        //    where TResponse : class
        //{
        //    var json = JsonConvert.SerializeObject(request);
        //    using var content = new StringContent(json, Encoding.UTF8, "application/json");
        //    using var httpReq = new HttpRequestMessage(HttpMethod.Post, relativeUrl) { Content = content };
        //    httpReq.Headers.Accept.ParseAdd("application/json");

        //    using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);

        //    // 若你要更細的錯誤處理，可檢查 resp.StatusCode
        //    resp.EnsureSuccessStatusCode();

        //    var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        //    return JsonConvert.DeserializeObject<TResponse>(respJson);
        //}


        public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string relativeUrl,
        TRequest request,
        string? token = null, // Added token parameter
        CancellationToken ct = default)
        where TRequest : class
        where TResponse : class
        {
            var json = JsonConvert.SerializeObject(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var httpReq = new HttpRequestMessage(HttpMethod.Post, relativeUrl) { Content = content };

            httpReq.Headers.Accept.ParseAdd("application/json");

            // Add Authorization Header if token is provided
            if (!string.IsNullOrEmpty(token))
            {
                httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<TResponse>(respJson);
        }

        /// <summary>
        /// without signature
        /// </summary>
        /// <typeparam name="TRequest"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="fullUrl"></param>
        /// <param name="request"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        //public async Task<TResponse?> PostToUrlAsync<TResponse>(string fullUrl, object request, CancellationToken ct = default)
        //    where TResponse : class
        //{
        //    if (string.IsNullOrWhiteSpace(fullUrl))
        //        throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrl));

        //    // 保留與 PostAsync 相同的序列化與 header 行為
        //    var json = JsonConvert.SerializeObject(request);
        //    using var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    // 直接傳入完整 URL（絕對 URI）
        //    using var httpReq = new HttpRequestMessage(HttpMethod.Post, fullUrl) { Content = content };
        //    httpReq.Headers.Accept.ParseAdd("application/json");

        //    using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);

        //    resp.EnsureSuccessStatusCode();

        //    var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        //    return JsonConvert.DeserializeObject<TResponse>(respJson);
        //}

        public async Task<TResponse?> PostToUrlAsync<TRequest, TResponse>(
          string fullUrl, 
          TRequest request,
          string? token = null, // Added token parameter
          CancellationToken ct = default)
          where TRequest : class
          where TResponse : class
        {
            if (string.IsNullOrWhiteSpace(fullUrl))
                throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrl));

            // 保留與 PostAsync 相同的序列化與 header 行為
            var json = JsonConvert.SerializeObject(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            // 直接傳入完整 URL（絕對 URI）
            using var httpReq = new HttpRequestMessage(HttpMethod.Post, fullUrl) { Content = content };
            httpReq.Headers.Accept.ParseAdd("application/json");

            if (!string.IsNullOrEmpty(token))
            {
                httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);

            resp.EnsureSuccessStatusCode();

            var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<TResponse>(respJson);
        }


        //public async Task<TResponse?> PostToUrlAsync<T, TResponse>(string fullUrl, Request<T> request, BankCredential bankCredential, ProtectedHeader protectedHeader, CancellationToken ct = default)
        //where T : class
        //where TResponse : class
        //{
        //    if (string.IsNullOrWhiteSpace(fullUrl))
        //        throw new ArgumentException("fullUrl must be a non-empty absolute URL.", nameof(fullUrl));
        //    if (request == null)
        //        throw new ArgumentNullException(nameof(request));

        //    // 取得已簽章的 SignedDataMultiSignature<Request<T>>
        //    var requestOut = request.GetSignedDataMultiSignatureEx(bankCredential, protectedHeader);
        //    if (requestOut == null)
        //        throw new InvalidOperationException("Signing failed: no valid BankCredential or protectedHeader provided.");
        //    // 序列化並送出 requestOut（不是原始 request）
        //    var json = JsonConvert.SerializeObject(requestOut);
        //    using var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    // 直接傳入完整 URL（絕對 URI）
        //    using var httpReq = new HttpRequestMessage(HttpMethod.Post, fullUrl) { Content = content };
        //    httpReq.Headers.Accept.ParseAdd("application/json");

        //    using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);

        //    resp.EnsureSuccessStatusCode();

        //    var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        //    return JsonConvert.DeserializeObject<TResponse>(respJson);
        //}


        /// <summary>
        /// with signature
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="fullUrlOrRelative"></param>
        /// <param name="request"></param>
        /// <param name="bankCredential"></param>
        /// <param name="protectedHeader"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<TResponse?> PostSignedToUrlAsync<T, TResponse>(
            string fullUrlOrRelative, 
            Request<T> request, 
            BankCredential bankCredential, 
            ProtectedHeader protectedHeader,
            string? token = null, // Added token parameter
            CancellationToken ct = default)
        where T : class
        where TResponse : class
        {
            if (string.IsNullOrWhiteSpace(fullUrlOrRelative))
                throw new ArgumentException("fullUrlOrRelative must be a non-empty URL or relative path.", nameof(fullUrlOrRelative));
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            // Resolve absolute Uri: accept absolute URL or relative path combined with HttpClient.BaseAddress
            Uri requestUri;
            if (Uri.TryCreate(fullUrlOrRelative, UriKind.Absolute, out var absUri))
            {
                requestUri = absUri;
            }
            else
            {
                if (_http.BaseAddress == null)
                    throw new InvalidOperationException("HttpClient.BaseAddress is null; cannot resolve relative URL. Set BaseAddress or provide an absolute URL.");
                // ensure relative path does not accidentally remove BaseAddress segments
                requestUri = new Uri(_http.BaseAddress, fullUrlOrRelative);
            }

            // 取得已簽章的 SignedDataMultiSignature<Request<T>>
            var requestOut = request.GetSignedDataMultiSignatureEx(bankCredential, protectedHeader);
            if (requestOut == null)
                throw new InvalidOperationException("Signing failed: no valid BankCredential or protectedHeader provided.");

            // 序列化並送出 requestOut（不是原始 request）
            var json = JsonConvert.SerializeObject(requestOut);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content };
            httpReq.Headers.Accept.ParseAdd("application/json");
            if (!string.IsNullOrEmpty(token))
            {
                httpReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            using var resp = await _http.SendAsync(httpReq, ct).ConfigureAwait(false);

            resp.EnsureSuccessStatusCode();

            var respJson = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<TResponse>(respJson);
        }
    }

    /// <summary>
    /// 表示使用 PFX 憑證存取銀行服務的一組憑證。
    /// </summary>
    /// <remarks>This class encapsulates the certificate data, password, and related cryptographic settings
    /// required for authentication with banking APIs that use PFX certificates. Property values should be set according
    /// to the requirements of the target banking system.</remarks>
    public class BankCredentialA
    {
        public byte[] pfxBytes { get; set; }
        public string pfxPassword { get; set; }
        public bool detached { get; set; } = true;
        public string digestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
    }

    /// <summary>
    /// 表示從憑證儲存中存取銀行憑證所需的憑證。
    /// </summary>
    /// <remarks>This class encapsulates information needed to locate and use a certificate for bank-related
    /// operations, including the certificate's thumbprint, store location, and cryptographic settings. It is typically
    /// used when configuring secure communication or digital signing with banking systems.</remarks>
    public class BankCredentialB
    {
        /// <summary>
        /// 取得或設定用於身份驗證或加密的憑證的指紋。
        /// </summary>
        public string certThumbprint { get; set; }
        /// <summary>
        /// 取得或設定要開啟的 X.509 憑證儲存的名稱。
        /// </summary>
        public System.Security.Cryptography.X509Certificates.StoreName storeName { get; set; } = System.Security.Cryptography.X509Certificates.StoreName.My;
        public System.Security.Cryptography.X509Certificates.StoreLocation storeLocation { get; set; } = System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser;
        public bool detached { get; set; } = true;
        public string digestOid { get; set; } = "2.16.840.1.101.3.4.2.1";
    }


    /// <summary>
    /// 表示使用多種受支援的憑證類型之一存取銀行帳戶的一組憑證。
    /// </summary>
    /// <remarks>Use this class to provide authentication details for bank integrations that may require
    /// different credential formats. Only one credential type should be set at a time. The specific credential property
    /// to use depends on the requirements of the target bank or integration.</remarks>
    public class BankCredential
    {
        public BankCredentialA? bankCredentialA { get; set; } = null;
        public BankCredentialB? bankCredentialB { get; set; } = null;
    }
}