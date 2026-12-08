using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 银行信息查询和管理服务
    /// </summary>
    public class BankInfoService
    {
        //private readonly HttpClient _httpClient;
        //private readonly ProtectedSessionStorageHelper _helper;
        //private readonly ILogger<BankInfoService> _logger;
        //private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly HttpClient _httpClient;
        // BUGFIX: was ILogger<BankCredentialService> (copy-paste leftover) - every log line from this
        // service was mislabeled with the "BankCredentialService" category, which is why the log the user
        // captured for a BankInfoService.QueryBankInfoAsync call showed up tagged "BankCredentialService".
        private readonly ILogger<BankInfoService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;

        public BankInfoService(
             //HttpClient httpClient,
             //ILogger<BankInfoService> logger,
             //ProtectedSessionStorageHelper helper
             HttpClient httpClient,
            ILogger<BankInfoService> logger,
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

            var ok = await _helper.SetNIBankECheckAuthorizationHeaderAsync(_httpClient);
            if (ok != true)
            {
                // Not fatal here - let the actual API call happen and fail with a proper 401/error from the
                // server, rather than blocking the call outright. This just makes the "no NIBankECheck
                // token cached yet" case visible in the log instead of a silent, unauthenticated request.
                _logger.LogWarning("CreateAsync: NIBankECheck Authorization header was not set (no cached token yet) - the upcoming request will be unauthenticated.");
            }
        }


        //public BankInfoService(
        //    HttpClient httpClient,
        //    ProtectedSessionStorage protectedSessionStore,
        //    ILogger<BankInfoService> logger)
        //{
        //    _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        //    _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        //    _protectedSessionStore = protectedSessionStore ?? throw new ArgumentNullException(nameof(protectedSessionStore));
        //}

        /// <summary>
        /// 从 Session 获取认证 Token 并设置 HTTP 请求标头
        /// </summary>
        /// <returns>成功返回 BlazorAppContext，失败返回 null</returns>
        //private async Task<BlazorAppContext?> SetAuthorizationHeaderAsync()
        //{
        //    try
        //    {
        //        var result = await _protectedSessionStore.GetAsync<string>("BlazorAppContext");

        //        var contextJson = result.Success ? result.Value : null;
        //        if (string.IsNullOrEmpty(contextJson))
        //        {
        //            _logger.LogWarning("BlazorAppContext not found in session");
        //            return null;
        //        }

        //        var blazorAppContext = JsonConvert.DeserializeObject<BlazorAppContext>(contextJson);
        //        if (blazorAppContext?.Token == null)
        //        {
        //            _logger.LogWarning("Invalid BlazorAppContext or Token is null");
        //            return null;
        //        }

        //        _httpClient.DefaultRequestHeaders.Authorization =
        //            new AuthenticationHeaderValue("Bearer", blazorAppContext.Token);

        //        _logger.LogDebug("Authorization header set for user: {UserName}", blazorAppContext.UserName);
        //        return blazorAppContext;
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error setting authorization header");
        //        return null;
        //    }
        //}

        /// <summary>
        /// 查询银行信息
        /// </summary>
        /// <param name="bankInfo">查询条件</param>
        /// <returns>银行信息列表</returns>
        /// <exception cref="UnauthorizedAccessException">未授权</exception>
        /// <exception cref="HttpRequestException">API 请求失败</exception>
        public async Task<List<BankInfoDB>> QueryBankInfoAsync(BankInfoQuery bankInfo)
        {
            if (bankInfo == null)
                throw new ArgumentNullException(nameof(bankInfo));

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    _logger.LogWarning("Unauthorized: User not logged in");
            //    throw new UnauthorizedAccessException("未授權，請先登入");
            //}
            await CreateAsync();
            try
            {
                _logger.LogInformation("Querying bank info with criteria: {@BankInfo}", bankInfo);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BankInfoDBs/QueryBankInfo",
                    bankInfo);

                // Previously: response.EnsureSuccessStatusCode() was called first, which throws and
                // discards response.Content entirely - on a non-2xx response, whatever the server actually
                // wrote to the body (a BadRequest payload, an ASP.NET Core dev-exception-page style error
                // body, etc.) was lost, leaving only a bare "500 (Internal Server Error)" with no detail to
                // act on. Read the body first (best-effort - some 500s have no body at all) so a real
                // failure carries the server's own error text instead of just a status code.
                if (!response.IsSuccessStatusCode)
                {
                    string? bodyText = null;
                    try { bodyText = await response.Content.ReadAsStringAsync(); } catch { /* best-effort */ }

                    throw new HttpRequestException(
                        $"查詢銀行資訊失敗: HTTP {(int)response.StatusCode} {response.ReasonPhrase}" +
                        (string.IsNullOrWhiteSpace(bodyText) ? "" : $" - {bodyText}"));
                }

                var result = await response.Content.ReadFromJsonAsync<List<BankInfoDB>>();

                _logger.LogInformation("Successfully retrieved {Count} bank records", result?.Count ?? 0);
                return result ?? new List<BankInfoDB>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error querying bank info. StatusCode: {StatusCode}", ex.StatusCode);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error querying bank info");
                throw new InvalidOperationException($"查詢銀行資訊時發生錯誤: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 更新银行信息（方案 1：返回 bool）
        /// </summary>
        /// <param name="id">银行 ID</param>
        /// <param name="bankInfoDB">银行信息</param>
        /// <returns>成功返回 true，失败返回 false</returns>
        /// <exception cref="UnauthorizedAccessException">未授权</exception>
        public async Task<bool> UpdateBankInfoAsync(long id, BankInfoDB bankInfoDB)
        {
            if (bankInfoDB == null)
                throw new ArgumentNullException(nameof(bankInfoDB));

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    _logger.LogWarning("Unauthorized: User not logged in");
            //    throw new UnauthorizedAccessException("未授權，請先登入");
            //}

            await CreateAsync();

            try
            {
                _logger.LogInformation("Updating bank info. Id: {Id}, BankCode: {Code}",
                    id, bankInfoDB.Code);


                //if (bankInfoDB.listAliasDB != null && bankInfoDB.listAliasDB.Count > 0)
                //{
                //    foreach (var item in bankInfoDB.listAliasDB)
                //    {
                //        item.BankInfoDBId = id;
                //        item.bankInfoDB = bankInfoDB;
                //    }
                //}

                var response = await _httpClient.PutAsJsonAsync(
                    $"/api/BankInfoDBs/PutBankInfoDB/{id}",
                    bankInfoDB);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully updated bank info. Id: {Id}", id);
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to update bank info. Id: {Id}, StatusCode: {StatusCode}, Error: {Error}",
                        id, response.StatusCode, errorContent);
                    return false;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error updating bank info. Id: {Id}", id);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating bank info. Id: {Id}", id);
                return false;
            }
        }

        /// <summary>
        /// 更新银行信息（方案 2：返回详细结果 DTO）
        /// </summary>
        /// <param name="id">银行 ID</param>
        /// <param name="bankInfoDB">银行信息</param>
        /// <returns>操作结果</returns>
        public async Task<ServiceResult<BankInfoDB>> UpdateBankInfoDetailedAsync(long id, BankInfoDB bankInfoDB)
        {
            if (bankInfoDB == null)
                throw new ArgumentNullException(nameof(bankInfoDB));

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    return ServiceResult<BankInfoDB>.Failure("未授權，請先登入");
            //}

            await CreateAsync();

            try
            {
                _logger.LogInformation("Updating bank info. Id: {Id}, BankCode: {Code}",
                    id, bankInfoDB.Code);

                var response = await _httpClient.PutAsJsonAsync(
                    $"/api/BankInfoDBs/PutBankInfoDB/{id}",
                    bankInfoDB);

                if (response.IsSuccessStatusCode)
                {
                    var updatedBank = await response.Content.ReadFromJsonAsync<BankInfoDB>();
                    _logger.LogInformation("Successfully updated bank info. Id: {Id}", id);
                    return ServiceResult<BankInfoDB>.Success(updatedBank, "更新成功");
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to update bank info. Id: {Id}, StatusCode: {StatusCode}, Error: {Error}",
                        id, response.StatusCode, errorContent);
                    return ServiceResult<BankInfoDB>.Failure($"更新失敗 ({response.StatusCode}): {errorContent}");
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error updating bank info. Id: {Id}", id);
                return ServiceResult<BankInfoDB>.Failure($"HTTP 錯誤: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating bank info. Id: {Id}", id);
                return ServiceResult<BankInfoDB>.Failure($"未預期的錯誤: {ex.Message}");
            }
        }





        /// <summary>
        /// 删除银行信息
        /// </summary>
        /// <param name="id">银行 ID</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> DeleteBankInfoAsync(long id)
        {
            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    throw new UnauthorizedAccessException("未授權，請先登入");
            //}

            await CreateAsync();

            try
            {
                _logger.LogInformation("Deleting bank info. Id: {Id}", id);

                var response = await _httpClient.DeleteAsync($"/api/BankInfoDBs/DeleteBankInfoDB/{id}");

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully deleted bank info. Id: {Id}", id);
                    return true;
                }
                else
                {
                    _logger.LogWarning("Failed to delete bank info. Id: {Id}, StatusCode: {StatusCode}",
                        id, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting bank info. Id: {Id}", id);
                return false;
            }
        }

        /// <summary>
        /// 新增银行信息（方案 1：返回 bool）
        /// </summary>
        /// <param name="bankInfoDB">银行信息</param>
        /// <returns>成功返回 true，失败返回 false</returns>
        /// <exception cref="UnauthorizedAccessException">未授权</exception>
        /// <exception cref="ArgumentNullException">参数为空</exception>
        public async Task<bool> AddBankInfoAsync(BankInfoDB bankInfoDB)
        {
            if (bankInfoDB == null)
                throw new ArgumentNullException(nameof(bankInfoDB));

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    _logger.LogWarning("Unauthorized: User not logged in");
            //    throw new UnauthorizedAccessException("未授權，請先登入");
            //}

            await CreateAsync();

            try
            {
                _logger.LogInformation("Adding new bank info. BankCode: {Code}, BankName: {Name}",
                    bankInfoDB.Code, bankInfoDB.Name);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BankInfoDBs/PostBankInfoDB",
                    bankInfoDB);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully added bank info. BankCode: {Code}", bankInfoDB.Code);
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to add bank info. BankCode: {Code}, StatusCode: {StatusCode}, Error: {Error}",
                        bankInfoDB.Code, response.StatusCode, errorContent);
                    return false;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error adding bank info. BankCode: {Code}", bankInfoDB.Code);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error adding bank info. BankCode: {Code}", bankInfoDB.Code);
                return false;
            }
        }

        /// <summary>
        /// 新增银行信息（方案 2：返回详细结果 DTO）
        /// </summary>
        /// <param name="bankInfoDB">银行信息</param>
        /// <returns>操作结果，包含新增的银行信息（含 ID）</returns>
        public async Task<ServiceResult<BankInfoDB>> AddBankInfoDetailedAsync(BankInfoDB bankInfoDB)
        {
            if (bankInfoDB == null)
            {
                return ServiceResult<BankInfoDB>.Failure("銀行資訊不可為空", "INVALID_INPUT");
            }

            // ✅ 验证必填字段
            if (string.IsNullOrWhiteSpace(bankInfoDB.Code))
            {
                return ServiceResult<BankInfoDB>.Failure("銀行代碼不可為空", "MISSING_BANK_CODE");
            }

            if (string.IsNullOrWhiteSpace(bankInfoDB.Name))
            {
                return ServiceResult<BankInfoDB>.Failure("銀行名稱不可為空", "MISSING_BANK_NAME");
            }

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    return ServiceResult<BankInfoDB>.Failure("未授權，請先登入", "UNAUTHORIZED");
            //}
            await CreateAsync();

            try
            {
                _logger.LogInformation("Adding new bank info. BankCode: {Code}, BankName: {Name}",
                    bankInfoDB.Code, bankInfoDB.Name);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BankInfoDBs/PostBankInfoDB",
                    bankInfoDB);

                if (response.IsSuccessStatusCode)
                {
                    // ✅ 获取新增后的数据（包含服务器生成的 ID）
                    var createdBank = await response.Content.ReadFromJsonAsync<BankInfoDB>();

                    if (createdBank != null)
                    {
                        _logger.LogInformation("Successfully added bank info. BankCode: {Code}, Id: {Id}",
                            bankInfoDB.Code, createdBank.Id);
                        return ServiceResult<BankInfoDB>.Success(createdBank, "新增成功");
                    }
                    else
                    {
                        _logger.LogWarning("Bank info added but response data is null");
                        return ServiceResult<BankInfoDB>.Success(bankInfoDB, "新增成功（無法取得完整資料）");
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to add bank info. BankCode: {Code}, StatusCode: {StatusCode}, Error: {Error}",
                        bankInfoDB.Code, response.StatusCode, errorContent);

                    // ✅ 根据状态码返回友好错误信息
                    var errorMessage = response.StatusCode switch
                    {
                        System.Net.HttpStatusCode.BadRequest => "資料驗證失敗，請檢查輸入內容",
                        System.Net.HttpStatusCode.Conflict => "銀行代碼已存在",
                        System.Net.HttpStatusCode.Unauthorized => "認證失敗，請重新登入",
                        System.Net.HttpStatusCode.Forbidden => "權限不足",
                        _ => $"新增失敗 ({response.StatusCode})"
                    };

                    return ServiceResult<BankInfoDB>.Failure(
                        $"{errorMessage}: {errorContent}",
                        response.StatusCode.ToString());
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error adding bank info. BankCode: {Code}", bankInfoDB.Code);
                return ServiceResult<BankInfoDB>.Failure($"網路錯誤: {ex.Message}", "HTTP_ERROR");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "JSON error adding bank info. BankCode: {Code}", bankInfoDB.Code);
                return ServiceResult<BankInfoDB>.Failure($"資料格式錯誤: {ex.Message}", "JSON_ERROR");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error adding bank info. BankCode: {Code}", bankInfoDB.Code);
                return ServiceResult<BankInfoDB>.Failure($"未預期的錯誤: {ex.Message}", "UNKNOWN_ERROR");
            }
        }

        /// <summary>
        /// 批量新增银行信息
        /// </summary>
        /// <param name="bankInfoList">银行信息列表</param>
        /// <returns>操作结果，包含成功和失败的统计</returns>
        public async Task<ServiceResult<BatchOperationResult>> AddBankInfoBatchAsync(List<BankInfoDB> bankInfoList)
        {
            if (bankInfoList == null || !bankInfoList.Any())
            {
                return ServiceResult<BatchOperationResult>.Failure("銀行資訊列表不可為空", "INVALID_INPUT");
            }

            //var context = await SetAuthorizationHeaderAsync();
            //if (context == null)
            //{
            //    return ServiceResult<BatchOperationResult>.Failure("未授權，請先登入", "UNAUTHORIZED");
            //}

            await CreateAsync();

            var batchResult = new BatchOperationResult
            {
                TotalCount = bankInfoList.Count
            };

            _logger.LogInformation("Starting batch add for {Count} bank records", bankInfoList.Count);

            foreach (var bankInfo in bankInfoList)
            {
                try
                {
                    var result = await AddBankInfoDetailedAsync(bankInfo);

                    if (result.IsSuccess)
                    {
                        batchResult.SuccessCount++;
                        if (result.Data != null)
                        {
                            batchResult.SuccessItems.Add(result.Data);
                        }
                    }
                    else
                    {
                        batchResult.FailureCount++;
                        batchResult.Errors.Add($"{bankInfo.Code}: {result.Message}");
                    }
                }
                catch (Exception ex)
                {
                    batchResult.FailureCount++;
                    batchResult.Errors.Add($"{bankInfo.Code}: {ex.Message}");
                    _logger.LogError(ex, "Error adding bank in batch. BankCode: {Code}", bankInfo.Code);
                }
            }

            _logger.LogInformation("Batch add completed. Success: {Success}/{Total}, Failed: {Failed}",
                batchResult.SuccessCount, batchResult.TotalCount, batchResult.FailureCount);

            var message = $"批次新增完成: 成功 {batchResult.SuccessCount} 筆，失敗 {batchResult.FailureCount} 筆";
            return ServiceResult<BatchOperationResult>.Success(batchResult, message);
        }

        /// <summary>
        /// 批量操作结果
        /// </summary>
        public class BatchOperationResult
        {
            public int TotalCount { get; set; }
            public int SuccessCount { get; set; }
            public int FailureCount { get; set; }
            public List<BankInfoDB> SuccessItems { get; set; } = new();
            public List<string> Errors { get; set; } = new();
        }

    }

    /// <summary>
    /// Service 操作结果包装类
    /// </summary>
    public class ServiceResult<T>
    {
        public bool IsSuccess { get; set; }
        public T? Data { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }

        public static ServiceResult<T> Success(T? data, string? message = null)
        {
            return new ServiceResult<T>
            {
                IsSuccess = true,
                Data = data,
                Message = message ?? "操作成功"
            };
        }

        public static ServiceResult<T> Failure(string message, string? errorCode = null)
        {
            return new ServiceResult<T>
            {
                IsSuccess = false,
                Message = message,
                ErrorCode = errorCode
            };
        }
    }
}