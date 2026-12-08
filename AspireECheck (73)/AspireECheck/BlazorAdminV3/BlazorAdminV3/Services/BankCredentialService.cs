using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Common;
using NIGateV3._1.OutputModels;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 銀行憑證管理服務
    /// </summary>
    public class BankCredentialService
    {
        //private readonly HttpClient _httpClient;
        //private readonly ProtectedSessionStorageHelper _helper;
        //private readonly ILogger<ProtectedSessionStorageHelper> _logger;

        private readonly HttpClient _httpClient;
        private readonly ILogger<BankCredentialService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;


        public BankCredentialService(
        //HttpClient httpClient, 
        //    ProtectedSessionStorageHelper helper

            HttpClient httpClient,
            ILogger<BankCredentialService> logger,
            DictionaryService dic,
            ProtectedSessionStorageHelper helper  
            )
        {
            //_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            //_helper = helper;

            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
            _dic = dic;
        }
       
        public async Task CreateAsync()
        {
            //await _helper.SetAuthorizationHeaderAsync(_httpClient);

            await _helper.SetNIBankECheckAuthorizationHeaderAsync(_httpClient);
        }
        /// <summary>
        /// 設定銀行憑證。direction 對應 NIBankECheck 中的 controller 名稱
        /// （"InGoing" 呼叫 InGoingController、"OutGoing" 呼叫 OutGoingController），
        /// 兩者各自持有獨立的 NIDictionary 憑證欄位（InGoing 用 "_PayeeBank"，OutGoing 用 "_PayingBank"）。
        /// </summary>
        public async Task<Result_Model> SetBankCredentialAsync(BankCredential bankCredential, string direction)
        {
            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    _logger.LogWarning("Unauthorized: User not logged in");
            //    throw new UnauthorizedAccessException("未授權，請先登入");
            //}

            await CreateAsync();
            try
            {
                _logger.LogInformation("Setting bank credential for {Direction}", direction);

                var response = await _httpClient.PostAsJsonAsync(
                    $"/api/{direction}/SetBankCredential",
                    bankCredential);

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<Result_Model>();

                _logger.LogInformation("Bank credential set successfully for {Direction}", direction);

                return result ?? new Result_Model { ErrorCode = "0", message = "Empty response" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting bank credential for {Direction}", direction);
                return new Result_Model { ErrorCode = "0", message = ex.Message };
            }
        }

        /// <summary>
        /// 查詢目前已儲存的銀行憑證（GetBankCredential）。direction 同 SetBankCredentialAsync。
        /// 尚未設定過憑證時，伺服器會回傳空/字面 "null" 的內容，此時回傳 null 而不丟例外。
        /// </summary>
        public async Task<BankCredential?> GetBankCredentialAsync(string direction)
        {
            await CreateAsync();

            var response = await _httpClient.GetAsync($"/api/{direction}/GetBankCredential");
            response.EnsureSuccessStatusCode();

            var raw = await response.Content.ReadAsStringAsync();
            var trimmed = raw?.Trim();

            if (string.IsNullOrEmpty(trimmed) || trimmed == "null")
            {
                return null;
            }

            return JsonConvert.DeserializeObject<BankCredential>(trimmed);
        }

        /// <summary>
        /// 驗證 PFX 憑證是否有效
        /// </summary>
        public bool ValidatePfxCertificate(byte[] pfxBytes, string password)
        {
           
            try
            {
                var cert = new System.Security.Cryptography.X509Certificates.X509Certificate2(pfxBytes, password);
                return cert != null && cert.HasPrivateKey;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 驗證憑證指紋是否存在
        /// </summary>
        public bool ValidateCertificateThumbprint(string thumbprint,
            System.Security.Cryptography.X509Certificates.StoreName storeName,
            System.Security.Cryptography.X509Certificates.StoreLocation storeLocation)
        {
           
            try
            {
                using var store = new System.Security.Cryptography.X509Certificates.X509Store(storeName, storeLocation);
                store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadOnly);

                var certs = store.Certificates.Find(
                    System.Security.Cryptography.X509Certificates.X509FindType.FindByThumbprint,
                    thumbprint,
                    false);

                return certs.Count > 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
