using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 支票查詢服務 (QueryCheckLocal)
    /// </summary>
    public class CheckQueryOutService
    {
        //private readonly HttpClient _httpClient;
        //private readonly ILogger<CheckQueryOutService> _logger;
        //private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly HttpClient _httpClient;
        private readonly ILogger<BankCredentialService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;

        public CheckQueryOutService(
             //HttpClient httpClient,
             //ILogger<CheckQueryOutService> logger,
             //ProtectedSessionStorage protectedSessionStore
             HttpClient httpClient,
                ILogger<BankCredentialService> logger,
                DictionaryService dic,
                ProtectedSessionStorageHelper helper
            )
        {
            //_httpClient = httpClient;
            //_logger = logger;
            //_protectedSessionStore = protectedSessionStore;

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
        /// 查詢本地支票資訊
        /// </summary>
        public async Task<SignedData6_1ResponseMsgLLocal> QueryCheckLocalAsync(CheckInfo6_1 searchCriteria)
        {

            await CreateAsync();
            try
            {
                _logger.LogInformation("Querying checks with criteria: CheckNo={CheckNo}, PayingBkCod={PayingBkCod}, " +
                    "DrwrAcctNo={DrwrAcctNo}, InquBegD={InquBegD}, InquEndD={InquEndD}",
                    searchCriteria.checkNo, searchCriteria.payingBkCod, searchCriteria.drwrAcctNo,
                    searchCriteria.inquBegD, searchCriteria.inquEndD);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/OutGoing/QueryCheckLocal",
                    searchCriteria);

                response.EnsureSuccessStatusCode();
                var strResponse = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<List<CheckInfoDB>>(strResponse);

                //var result = await response.Content.ReadFromJsonAsync<SignedData6_1ResponseMsg>();

                _logger.LogInformation("Query completed successfully. Found {Count} checks",
                    result?.Count ?? 0);

                return new SignedData6_1ResponseMsgLLocal
                {
                    rCode = "9999",
                    rCodeDesc = "Empty response",
                    recordNum = "0",
                    listCheckInfo = result
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying checks");
                return new SignedData6_1ResponseMsgLLocal
                {
                    rCode = "9999",
                    rCodeDesc = $"System Error: {ex.Message}",
                    recordNum = "0",
                    listCheckInfo = new List<CheckInfoDB>()
                };
            }
        }
    }
}