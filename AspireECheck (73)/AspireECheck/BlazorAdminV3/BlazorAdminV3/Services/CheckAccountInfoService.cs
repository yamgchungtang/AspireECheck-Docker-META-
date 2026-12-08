using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Principal;
using System.Threading.Tasks;

namespace BlazorAdminV3.Services
{
    public class DateTimeRange
    {
        public DateTimeOffset? Begin { get; set; }
        public DateTimeOffset? End { get; set; }
    }
    public record AddCheckData(string code, int nCount);
    /// <summary>
    /// 支票帳戶資訊 API 服務
    /// </summary>
    public class CheckAccountInfoService
    {

        //private readonly HttpClient _httpClient;
        //private readonly ProtectedSessionStorageHelper _helper;
        //private readonly ILogger<CheckAccountInfoService> _logger;
        //private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly HttpClient _httpClient;
        private readonly ILogger<BankCredentialService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;

        public CheckAccountInfoService(
             //HttpClient httpClient,
             //ILogger<CheckAccountInfoService> logger,
             //ProtectedSessionStorageHelper helper
             HttpClient httpClient,
            ILogger<BankCredentialService> logger,
            DictionaryService dic,
            ProtectedSessionStorageHelper helper
            )
        {
            //_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            //_helper = helper;
            //_logger = logger ?? throw new ArgumentNullException(nameof(logger));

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
        /// 取得所有支票帳戶資訊
        /// </summary>
        public async Task<List<CheckAccountInfoDB>> GetCheckAccountInfoDBsAsync()
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Fetching all check account information");
                await CreateAsync();
                var response = await _httpClient.GetAsync("/api/CheckAccountInfoDBs/GetCheckAccountInfoDBs");
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<List<CheckAccountInfoDB>>();
                
                _logger.LogInformation("Successfully fetched {Count} check accounts", result?.Count ?? 0);
                
                return result ?? new List<CheckAccountInfoDB>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching check account list");
                throw;
            }
        }

        /// <summary>
        /// 拉取下一個可用支票號碼
        /// </summary>
        public async Task<string?> PullOneByAccountCodeAsync(string drwrAcctNo)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Pulling check number for account: {DrwrAcctNo}", drwrAcctNo);
                await CreateAsync();
                var response = await _httpClient.GetAsync($"/api/CheckAccountInfoDBs/PullOneByAccountCode/{drwrAcctNo}");
                response.EnsureSuccessStatusCode();

                var checkNo = await response.Content.ReadAsStringAsync();
                
                _logger.LogInformation("Successfully pulled check number: {CheckNo}", checkNo);

                return checkNo?.Trim('"'); // Remove JSON quotes
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pulling check number for account {DrwrAcctNo}", drwrAcctNo);
                throw;
            }
        }

        /// <summary>
        /// 增加可用支票數量
        /// </summary>
        public async Task<bool> AddMoreByAccountCodeAsync(string drwrAcctNo, int count)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Adding {Count} checks to account: {DrwrAcctNo}", count, drwrAcctNo);
                await CreateAsync();
                var response = await _httpClient.PostAsync(
                    $"/api/CheckAccountInfoDBs/AddMoreByAccountCode/{drwrAcctNo}/{count}",
                    null);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully added {Count} checks to account: {DrwrAcctNo}", 
                        count, drwrAcctNo);
                    return true;
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to add checks: {Error}", error);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding checks to account {DrwrAcctNo}", drwrAcctNo);
                throw;
            }
        }

        public async Task<string> AddMoreByAccountCodePending(string drwrAcctNo, int count)
        {
            await CreateAsync();
            try
            {
                AddCheckData userData = new AddCheckData(drwrAcctNo, count);

                _logger.LogInformation("Adding {Count} checks to account: {DrwrAcctNo}", count, drwrAcctNo);

                var response = await _httpClient.PostAsJsonAsync(
                    $"/api/CheckAccountInfoDBs/AddMoreByAccountCodePending",
                    userData);

                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();

                    _logger.LogInformation("Successfully added {Count} checks to account: {DrwrAcctNo}",
                        count, drwrAcctNo);
                    return responseBody;
                }

                _logger.LogWarning("Failed [{StatusCode}] URL={BaseAddress}api/CheckAccountInfoDBs/AddMoreByAccountCodePending ",
                    (int)response.StatusCode,
                    _httpClient.BaseAddress);
                return string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding checks to account {DrwrAcctNo}", drwrAcctNo);
                throw;
            }
        }

        public async Task<bool> ApproveAddMoreByAccountCodePending(string strPendingResult)
        {
            await CreateAsync();
            try
            {
                // [FromBody] string 需要 JSON 字串（帶引號），PostAsJsonAsync 會自動序列化加上引號
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/CheckAccountInfoDBs/ApproveAddMoreByAccountCodePending",
                    strPendingResult);

                if (response.IsSuccessStatusCode) return true;

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Approve failed [{StatusCode}]: {Error}", (int)response.StatusCode, error);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving pending");
                return false;
            }
        }

        public async Task<bool> DiscardAddMoreByAccountCodePending(string strPendingResult)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/CheckAccountInfoDBs/DiscardAddMoreByAccountCodePending",
                    strPendingResult);

                if (response.IsSuccessStatusCode) return true;

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Discard failed [{StatusCode}]: {Error}", (int)response.StatusCode, error);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error discarding pending");
                return false;
            }
        }


        public async Task<StringList_Result_Model?> GetAddMoreByAccountCodePending(DateTimeRange dtRange)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/CheckAccountInfoDBs/GetAddMoreByAccountCodePending",
                    dtRange);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<StringList_Result_Model>();
                    return result;
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("GetAddMoreByAccountCodePending failed [{StatusCode}]: {Error}",
                    (int)response.StatusCode, error);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching pending add-more list");
                return null;
            }
        }


        /// <summary>
        /// 刪除支票帳戶
        /// </summary>
        public async Task<bool> DeleteCheckAccountInfoDBAsync(long id)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Deleting check account: {Id}", id);
                await CreateAsync();
                var response = await _httpClient.DeleteAsync(
                    $"/api/CheckAccountInfoDBs/DeleteCheckAccountInfoDB/{id}");

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully deleted check account: {Id}", id);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting check account {Id}", id);
                throw;
            }
        }

        /// <summary>
        /// 建立新的支票帳戶
        /// </summary>
        public async Task<bool> CreateCheckAccountAsync(CheckAccountInfoDB account)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Creating check account: {DrwrAcctNo}", account.drwrAcctNo);
                await CreateAsync();
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/CheckAccountInfoDBs/PostCheckAccountInfoDB",
                    account);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully created check account: {DrwrAcctNo}", account.drwrAcctNo);
                    return true;
                }

                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to create check account: {Error}", error);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating check account {DrwrAcctNo}", account.drwrAcctNo);
                throw;
            }
        }

        /// <summary>
        /// 更新支票帳戶
        /// </summary>
        public async Task<bool> UpdateCheckAccountAsync(CheckAccountInfoDB account)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Updating check account: {Id}", account.Id);
                await CreateAsync();
                var response = await _httpClient.PutAsJsonAsync(
                    $"/api/CheckAccountInfoDBs/PutCheckAccountInfoDB/{account.Id}",
                    account);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully updated account: {Id}", account.Id);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating check account {Id}", account.Id);
                throw;
            }
        }


        public async Task<List<CheckAccountInfoDB>?> QueryCheckLocal(CheckAccountInfoQuery checkinfo)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("QueryCheckLocal");
                await CreateAsync();
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/CheckAccountInfoDBs/QueryCheckLocal",
                    checkinfo);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<List<CheckAccountInfoDB>>();
                    return result;
                }
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to create check account: {Error}", error);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating check account");
                return null;
            }
        }
    }
}