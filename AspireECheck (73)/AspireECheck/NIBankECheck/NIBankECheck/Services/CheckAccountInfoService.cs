using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Models;

namespace NIBankECheck.Services
{
    /// <summary>
    /// や布眀め戈癟 API 狝叭
    /// </summary>
    public class CheckAccountInfoService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CheckAccountInfoService> _logger;

        public CheckAccountInfoService(
            HttpClient httpClient,
            ILogger<CheckAccountInfoService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// 眔┮Τや布眀め戈癟
        /// </summary>
        public async Task<List<CheckAccountInfoDB>> GetCheckAccountInfoDBsAsync()
        {
            try
            {
                _logger.LogInformation("Fetching all check account information");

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
        /// ┰ノや布腹絏
        /// </summary>
        public async Task<string?> PullOneByAccountCodeAsync(string drwrAcctNo)
        {
            try
            {
                _logger.LogInformation("Pulling check number for account: {DrwrAcctNo}", drwrAcctNo);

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
        /// 糤ノや布计秖
        /// </summary>
        public async Task<bool> AddMoreByAccountCodeAsync(string drwrAcctNo, int count)
        {
            try
            {
                _logger.LogInformation("Adding {Count} checks to account: {DrwrAcctNo}", count, drwrAcctNo);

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

        /// <summary>
        /// 埃や布眀め
        /// </summary>
        public async Task<bool> DeleteCheckAccountInfoDBAsync(long id)
        {
            try
            {
                _logger.LogInformation("Deleting check account: {Id}", id);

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
    }
}