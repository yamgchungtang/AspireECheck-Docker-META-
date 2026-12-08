using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Models;
using ControllerTraceQuery = global::BlazorAdminV3.ControllerTraceQuery;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TelerikBlazorApp1;
using CheckInfo6_2 = NIECheckCommon.Models.CheckInfo6_2;
using CheckInfoDB = NIECheckCommon.Models.CheckInfoDB;
using SignedData6_1ResponseMsg = NIECheckCommon.Models.SignedData6_1ResponseMsg;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 付款銀行支票查詢服務 (OutGoing QueryCheckLocalEx)
    /// </summary>
    public class CheckQueryIssueService
    {
        //private readonly HttpClient _httpClient;
        //private readonly ILogger<CheckQueryIssueService> _logger;
        //private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly HttpClient _httpClient;
        private readonly ILogger<CheckQueryInGoingService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;

        public CheckQueryIssueService(
            //HttpClient httpClient,
            //ILogger<CheckQueryIssueService> logger,
            //ProtectedSessionStorage protectedSessionStore
            HttpClient httpClient,
            ILogger<CheckQueryInGoingService> logger,
            DictionaryService dic,
            ProtectedSessionStorageHelper helper,
            ProtectedSessionStorage protectedSessionStore)
        {
            //_httpClient = httpClient;
            //_logger = logger;
            //_protectedSessionStore = protectedSessionStore;

            _httpClient = httpClient;
            //_protectedSessionStore = protectedSessionStore;
            _logger = logger;
            _helper = helper;
            _dic = dic;
        }


        public async Task CreateAsync()
        {
            // await _helper.SetAuthorizationHeaderAsync(_httpClient);
            await _helper.SetNIECheckAuthorizationHeaderAsync(_httpClient);


        }

        /// <summary>
        /// 查詢付款銀行本地支票資訊 (Extended version with more search criteria)
        /// </summary>List<CheckInfoDB>
        //public async Task<NIECheckCommon.Models.SignedData6_1ResponseMsg> QueryCheckLocalExAsync(CheckInfo6_1_In searchCriteria)
        public async Task<List<CheckInfoDB>> QueryCheckLocalExAsync(CheckInfo6_1_In searchCriteria)
        {
            await CreateAsync();

            try
            {
                _logger.LogInformation("Querying OutGoing checks (Extended) with criteria: CheckNo={CheckNo}, " +
                    "PayingBkCod={PayingBkCod}, DrwrAcctNo={DrwrAcctNo}, InquBegD={InquBegD}, InquEndD={InquEndD}, " +
                    "PrsnClrgD={PrsnClrgD}, TxType3_1={TxType3_1}, TxType1_1={TxType1_1}",
                    searchCriteria.checkNo, searchCriteria.payingBkCod, searchCriteria.drwrAcctNo,
                    searchCriteria.inquBegD, searchCriteria.inquEndD, searchCriteria.prsnClrgD,
                    searchCriteria.txType3_1, searchCriteria.txType1_1);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/Issue/QueryCheckLocal",
                    searchCriteria);

                response.EnsureSuccessStatusCode();

                var strResponse = await response.Content.ReadAsStringAsync();
                //var result = JsonConvert.DeserializeObject<NIECheckCommon.Models.SignedData6_1ResponseMsg>(strResponse);
                // NOTE: deserialize with Newtonsoft only - see CheckQueryOutGoingService.cs's QueryCheckLocalAsync
                // for why the second (unused) response.Content.ReadFromJsonAsync<...>() call was removed here too.
                var result = JsonConvert.DeserializeObject</*NIECheckCommon.Models.SignedData6_1ResponseMsg*/List<CheckInfoDB>>(strResponse);

                //_logger.LogInformation("OutGoing Extended query completed successfully. Found {Count} checks",
                //    result?.listCheckInfo?.Count ?? 0);
                return result;
                //return result ?? new NIECheckCommon.Models.SignedData6_1ResponseMsg
                //{
                //    rCode = "9999",
                //    rCodeDesc = "Empty response",
                //    recordNum = "0",
                //    listCheckInfo = new List<CheckInfo6_2>()
                //};
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "Error querying OutGoing checks (Extended)");
                //return new SignedData6_1ResponseMsg
                //{
                //    rCode = "9999",
                //    rCodeDesc = $"System Error: {ex.Message}",
                //    recordNum = "0",
                //    listCheckInfo = new List<CheckInfo6_2>()
                //};

                return new List<CheckInfoDB>();
            }
        }


        //public async Task<ActionResult<UnsignedDataPayload8_1?>> PresentOneBank(string payeeBkCod, string nextDay)
        //{
        //    try
        //    {
        //        var response = await _httpClient.GetAsync(
        //              $"/api/Issue/PresentOneBank?payeeBkCod={payeeBkCod}&nextDay={nextDay}");
        //        response.EnsureSuccessStatusCode();
        //        var strResponse = await response.Content.ReadAsStringAsync();
        //        var result = JsonConvert.DeserializeObject<UnsignedDataPayload8_1>(strResponse);

        //        return result;
        //    }
        //    catch (Exception ex)
        //    {
        //        return null;
        //    }
        //}

        /// <summary>
        /// 為指定提示銀行產生提示檔案（PKCS#7 簽章的票據提示資料）
        /// </summary>
        /// <param name="payeeBkCod">提示銀行代號（收款銀行代號，6 碼）</param>
        /// <param name="nextDay">提示日期（YYYYMMDD 格式）</param>
        /// <returns>未簽章的票據提示資料 Payload，包含檔案內容和路徑</returns>
        /// <remarks>
        /// <para><strong>功能說明：</strong></para>
        /// <list type="bullet">
        ///   <item>查詢該銀行待提示的所有支票</item>
        ///   <item>產生固定寬度格式的提示檔案</item>
        ///   <item>準備 PKCS#7 簽章</item>
        /// </list>
        /// <para><strong>錯誤處理：</strong></para>
        /// <list type="bullet">
        ///   <item>HTTP 錯誤：記錄詳細訊息並回傳 null</item>
        ///   <item>JSON 解析錯誤：記錄錯誤內容</item>
        ///   <item>網路逾時：自動重試一次</item>
        /// </list>
        /// </remarks>
        /// <exception cref="ArgumentException">當銀行代號或日期格式無效時拋出</exception>
        public async Task<UnsignedDataPayload8_1?> PresentOneBank(
            string payeeBkCod,
            string nextDay)
        {
            // ✅ 參數驗證
            //if (string.IsNullOrWhiteSpace(payeeBkCod))
            //{
            //    _logger.LogWarning("PresentOneBank: payeeBkCod is null or empty");
            //    throw new ArgumentException("銀行代號不可為空", nameof(payeeBkCod));
            //}

            if (string.IsNullOrWhiteSpace(nextDay) || nextDay.Length != 8 || !int.TryParse(nextDay, out _))
            {
                _logger.LogWarning("PresentOneBank: Invalid date format. Expected YYYYMMDD, got {Date}", nextDay);
                throw new ArgumentException("日期格式錯誤，必須為 YYYYMMDD", nameof(nextDay));
            }

            const int maxRetries = 2;
            int attempt = 0;

            while (attempt < maxRetries)
            {
                attempt++;
                HttpResponseMessage? response = null;

                try
                {
                    _logger.LogInformation(
                        "PresentOneBank 請求 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    // ✅ 設定超時時間
                    using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30)))
                    {
                        response = await _httpClient.GetAsync(
                            $"/api/Issue/PresentOneBank?payeeBkCod={payeeBkCod}&nextDay={nextDay}",
                            cts.Token);
                    }

                    // ✅ 檢查 HTTP 狀態碼
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        _logger.LogWarning(
                            "PresentOneBank 失敗: HTTP {StatusCode}. " +
                            "payeeBkCod={BankCode}, nextDay={Date}, ErrorContent={Error}",
                            response.StatusCode, payeeBkCod, nextDay, errorContent);

                        // ✅ 如果是 404 或 400，不重試
                        if (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                            response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                        {
                            return null;
                        }

                        // ✅ 如果是 5xx 錯誤，可以重試
                        if ((int)response.StatusCode >= 500 && attempt < maxRetries)
                        {
                            _logger.LogInformation("伺服器錯誤，準備重試...");
                            await System.Threading.Tasks.Task.Delay(1000); // 等待 1 秒後重試
                            continue;
                        }

                        return null;
                    }

                    // ✅ 讀取響應內容
                    var strResponse = await response.Content.ReadAsStringAsync();

                    // ✅ 檢查響應是否為空
                    if (string.IsNullOrWhiteSpace(strResponse))
                    {
                        _logger.LogWarning(
                            "PresentOneBank 回應為空: payeeBkCod={BankCode}, nextDay={Date}",
                            payeeBkCod, nextDay);
                        return null;
                    }

                    // ✅ 反序列化 JSON
                    UnsignedDataPayload8_1? result = null;

                    try
                    {
                        result = JsonConvert.DeserializeObject<UnsignedDataPayload8_1>(strResponse);
                    }
                    catch (JsonException jsonEx)
                    {
                        _logger.LogError(jsonEx,
                            "JSON 反序列化失敗: payeeBkCod={BankCode}, nextDay={Date}. " +
                            "ResponseLength={Length}, FirstChars={FirstChars}",
                            payeeBkCod, nextDay, strResponse.Length,
                            strResponse.Substring(0, Math.Min(100, strResponse.Length)));

                        return null;
                    }

                    // ✅ 檢查反序列化結果
                    if (result == null)
                    {
                        _logger.LogWarning(
                            "PresentOneBank 反序列化結果為 null: payeeBkCod={BankCode}, nextDay={Date}",
                            payeeBkCod, nextDay);
                        return null;
                    }

                    return result;
                }
                catch (System.Threading.Tasks.TaskCanceledException timeoutEx)
                {
                    _logger.LogWarning(timeoutEx,
                        "PresentOneBank 超時 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(2000); // 等待 2 秒後重試
                        continue;
                    }

                    return null;
                }
                catch (HttpRequestException httpEx)
                {
                    _logger.LogError(httpEx,
                        "HTTP 請求錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(1000);
                        continue;
                    }

                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "未預期的錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    return null;
                }
                finally
                {
                    // ✅ 確保 HttpResponseMessage 被正確釋放
                    response?.Dispose();
                }
            }

            return null;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="checkInfoDBList"></param>
        /// <param name="payeeBkCod"></param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public async Task<UnsignedDataPayload8_1> PresentOneBankList(List<CheckInfoDB> checkInfoDBList, 
            string payeeBkCod, string nextDay)
        {
            if (string.IsNullOrWhiteSpace(nextDay) || nextDay.Length != 8 || !int.TryParse(nextDay, out _))
            {
                _logger.LogWarning("PresentOneBankList: Invalid date format. Expected YYYYMMDD, got {Date}", nextDay);
                throw new ArgumentException("日期格式錯誤，必須為 YYYYMMDD", nameof(nextDay));
            }

            const int maxRetries = 2;
            int attempt = 0;

            while (attempt < maxRetries)
            {
                attempt++;
                HttpResponseMessage? response = null;

                try
                {
                    _logger.LogInformation(
                        "PresentOneBankList 請求 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    // ✅ 設定超時時間
                    using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(60)))
                    {
                        //response = await _httpClient.PostAsJsonAsync<List<CheckInfoDB>>(
                        //    $"/api/Issue/PresentOneBankList?payeeBkCod={payeeBkCod}&nextDay={nextDay}", checkInfoDBList,
                        //    cts.Token);

                        response = await _httpClient.PostAsJsonAsync(
                        $"/api/Issue/PresentOneBankList/{payeeBkCod}/{nextDay}",  // ✅ 路由參數
                        checkInfoDBList,
                        cts.Token);

                    }

                    // ✅ 檢查 HTTP 狀態碼
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        _logger.LogWarning(
                            "PresentOneBankList 失敗: HTTP {StatusCode}. " +
                            "payeeBkCod={BankCode}, nextDay={Date}, ErrorContent={Error}",
                            response.StatusCode, payeeBkCod, nextDay, errorContent);

                        // ✅ 如果是 404 或 400，不重試
                        if (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                            response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                        {
                            return null;
                        }

                        // ✅ 如果是 5xx 錯誤，可以重試
                        if ((int)response.StatusCode >= 500 && attempt < maxRetries)
                        {
                            _logger.LogInformation("伺服器錯誤，準備重試...");
                            await System.Threading.Tasks.Task.Delay(1000); // 等待 1 秒後重試
                            continue;
                        }

                        return null;
                    }

                    // ✅ 讀取響應內容
                    var strResponse = await response.Content.ReadAsStringAsync();

                    // ✅ 檢查響應是否為空
                    if (string.IsNullOrWhiteSpace(strResponse))
                    {
                        _logger.LogWarning(
                            "PresentOneBankList 回應為空: payeeBkCod={BankCode}, nextDay={Date}",
                            payeeBkCod, nextDay);
                        return null;
                    }

                    // ✅ 反序列化 JSON
                    UnsignedDataPayload8_1? result = null;

                    try
                    {
                        result = JsonConvert.DeserializeObject<UnsignedDataPayload8_1>(strResponse);
                    }
                    catch (JsonException jsonEx)
                    {
                        _logger.LogError(jsonEx,
                            "JSON 反序列化失敗: payeeBkCod={BankCode}, nextDay={Date}. " +
                            "ResponseLength={Length}, FirstChars={FirstChars}",
                            payeeBkCod, nextDay, strResponse.Length,
                            strResponse.Substring(0, Math.Min(100, strResponse.Length)));

                        return null;
                    }

                    // ✅ 檢查反序列化結果
                    if (result == null)
                    {
                        _logger.LogWarning(
                            "PresentOneBankList 反序列化結果為 null: payeeBkCod={BankCode}, nextDay={Date}",
                            payeeBkCod, nextDay);
                        return null;
                    }

                    return result;
                }
                catch (System.Threading.Tasks.TaskCanceledException timeoutEx)
                {
                    _logger.LogWarning(timeoutEx,
                        "PresentOneBankList 超時 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(2000); // 等待 2 秒後重試
                        continue;
                    }

                    return null;
                }
                catch (HttpRequestException httpEx)
                {
                    _logger.LogError(httpEx,
                        "HTTP 請求錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(1000);
                        continue;
                    }

                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "未預期的錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    return null;
                }
                finally
                {
                    // ✅ 確保 HttpResponseMessage 被正確釋放
                    response?.Dispose();
                }
            }

            return null;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="payeeBkCod"></param>
        /// <param name="nextDay"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public async Task<List<CheckInfoDB>?> PresentOneBankPreview(
          string payeeBkCod,
          string nextDay)
        {
            if (string.IsNullOrWhiteSpace(nextDay) || nextDay.Length != 8 || !int.TryParse(nextDay, out _))
            {
                _logger.LogWarning("PresentOneBank: Invalid date format. Expected YYYYMMDD, got {Date}", nextDay);
                throw new ArgumentException("日期格式錯誤，必須為 YYYYMMDD", nameof(nextDay));
            }

            const int maxRetries = 2;
            int attempt = 0;

            while (attempt < maxRetries)
            {
                attempt++;
                HttpResponseMessage? response = null;

                try
                {
                    _logger.LogInformation(
                        "PresentOneBankPreview 請求 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    // ✅ 設定超時時間
                    using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30)))
                    {
                        response = await _httpClient.GetAsync(
                            $"/api/Issue/PresentOneBankPreview?payeeBkCod={payeeBkCod}&nextDay={nextDay}",
                            cts.Token);
                    }

                    // ✅ 檢查 HTTP 狀態碼
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        _logger.LogWarning(
                            "PresentOneBank 失敗: HTTP {StatusCode}. " +
                            "payeeBkCod={BankCode}, nextDay={Date}, ErrorContent={Error}",
                            response.StatusCode, payeeBkCod, nextDay, errorContent);

                        // ✅ 如果是 404 或 400，不重試
                        if (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                            response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                        {
                            return null;
                        }

                        // ✅ 如果是 5xx 錯誤，可以重試
                        if ((int)response.StatusCode >= 500 && attempt < maxRetries)
                        {
                            _logger.LogInformation("伺服器錯誤，準備重試...");
                            await System.Threading.Tasks.Task.Delay(1000); // 等待 1 秒後重試
                            continue;
                        }

                        return null;
                    }

                    // ✅ 讀取響應內容
                   
                    var result000 = await response.Content.ReadFromJsonAsync<List<CheckInfoDB>>();

                    // ✅ 檢查響應是否為空
                    return result000;

                }
                catch (System.Threading.Tasks.TaskCanceledException timeoutEx)
                {
                    _logger.LogWarning(timeoutEx,
                        "PresentOneBank 超時 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(2000); // 等待 2 秒後重試
                        continue;
                    }

                    return null;
                }
                catch (HttpRequestException httpEx)
                {
                    _logger.LogError(httpEx,
                        "HTTP 請求錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    if (attempt < maxRetries)
                    {
                        await System.Threading.Tasks.Task.Delay(1000);
                        continue;
                    }

                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "未預期的錯誤 (嘗試 {Attempt}/{MaxRetries}): payeeBkCod={BankCode}, nextDay={Date}",
                        attempt, maxRetries, payeeBkCod, nextDay);

                    return null;
                }
                finally
                {
                    // ✅ 確保 HttpResponseMessage 被正確釋放
                    response?.Dispose();
                }
               
            }
            return null;
        }

        public async Task<List<NIECheckCommon.Models.BankInfoDB>> GetBankInfoByCode(string code)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.GetAsync($"/api/BankInfoDBs/GetBankInfoByCode/{code}");
                response.EnsureSuccessStatusCode();
                var bankInfoDBs = await response.Content.ReadFromJsonAsync<List<NIECheckCommon.Models.BankInfoDB>>();
                return bankInfoDBs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving CheckAccountInfoDB with AccountCode {Code}", code);
                return new List<NIECheckCommon.Models.BankInfoDB>();
            }
        }

        public async Task<List<ControllerTrace>> QueryControllerTrace(ControllerTraceQuery checkinfo)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("QueryControllerTrace");

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BCPReport/QueryControllerTrace",
                    checkinfo);

                response.EnsureSuccessStatusCode();

                var rawJson = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("QueryControllerTrace 原始回應長度：{Length}", rawJson.Length);

                // ✅ 直接反序列化成 List<T>，Newtonsoft 自動處理 $id/$values 格式
                var settings = new JsonSerializerSettings
                {
                    PreserveReferencesHandling = PreserveReferencesHandling.Objects,
                    NullValueHandling = NullValueHandling.Ignore
                };

                var result = JsonConvert.DeserializeObject<List<ControllerTrace>>(rawJson, settings)
                             ?? new List<ControllerTrace>();

                _logger.LogInformation("QueryControllerTrace 共 {Count} 筆", result.Count);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error QueryControllerTrace: {Message}", ex.Message);
                return new List<ControllerTrace>();
            }
        }

        public async Task<RefreshResult_Model> RefreshToken()
        {
            // mo token
            try
            {
                //await CreateAsync();

                // BUGFIX: this used to read/write the NIBankECheck cache (GetTokenNIBankECheckAsync /
                // UpdateTokenCacheNIBankECheckAsync below) - a leftover from copying this method from
                // CheckQueryInGoingService.RefreshToken() (NIBankECheck's own refresh) without updating the
                // cache calls to match. This service (_httpClient's BaseAddress = Configuration["NIECheck"])
                // posts to NIECheck's own /api/Login/RefreshToken, so it must read/write NIECheck's cached
                // token pair, not NIBankECheck's - otherwise it sends NIBankECheck's refresh token to
                // NIECheck's endpoint (wrong domain, would be rejected or silently useless) and, before that
                // even happens, throws whenever NIBankECheck's own token was never cached (a 204/"no value"
                // from NIAdminV1's HGET, surfaced as an opaque ErrorCode=9999 "System Error").
                var tokens = await _dic.GetTokenNIECheckAsync();

                TokenModel tokenModel = new TokenModel
                {
                    AccessToken = tokens?["Token"],
                    RefreshToken = tokens?["RefreshToken"]
                };

                if (!DateTimeOffset.TryParseExact(
                        tokens?["RefreshTokenExpirationString"],
                        "yyyyMMddHHmmssfff",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeLocal,
                        out var dtExpire))
                {
                    throw new Exception($"Invalid RefreshTokenExpirationString format: {tokens?["RefreshTokenExpirationString"]}");
                }

                DateTimeOffset dtNow = DateTimeOffset.Now;

                if (dtExpire > dtNow)
                {
                    _logger.LogWarning("Refresh token has not expired. Expiration: {Expiration}, Now: {Now}",
                        dtExpire, dtNow);
                    RefreshResult_Model result0 = new RefreshResult_Model();
                    result0.ErrorCode = "9998";
                    result0.Message = $"Refresh token has not expired. Expiration: {dtExpire}, Now: {dtNow}";
                    return result0;
                }

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/Login/RefreshToken",
                    tokenModel);

                response.EnsureSuccessStatusCode();

                // BUGFIX: this used to deserialize a second time via response.Content.ReadFromJsonAsync
                // <RefreshResult_Model>() (System.Text.Json) into a "result000" and cache/return THAT
                // instead of the Newtonsoft-deserialized "result" below. RefreshResult_Model only carries
                // Newtonsoft [JsonProperty("errorCode")]-style attributes (no System.Text.Json
                // [JsonPropertyName] ones), and ReadFromJsonAsync with no explicit JsonSerializerOptions
                // defaults to case-SENSITIVE matching - so against the server's actual lowercase JSON
                // ("errorCode", "token", "refreshToken", ...) every property on that second copy came back
                // null. That null Token/RefreshToken/ExpirationString was then written straight into the
                // NIDictionary cache via UpdateTokenCacheNIBankECheckAsync, silently wiping out the good
                // cached tokens on every auto-refresh cycle. Use the Newtonsoft-deserialized "result" only.
                var strResponse = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<RefreshResult_Model>(strResponse);
                if (result is null)
                {
                    _logger.LogWarning("RefreshToken(): response body did not deserialize. Body: {Body}", strResponse);
                    return new RefreshResult_Model { ErrorCode = "9999", Message = "回應內容為空或格式錯誤" };
                }

                // Only overwrite the cache on a genuine success - EnsureSuccessStatusCode() only guards
                // against non-2xx HTTP responses, but LoginController can return HTTP 200 with a logical
                // failure (e.g. errorCode "4" - access token not yet expired). Caching that would be just as
                // destructive as the null-writing bug this replaces.
                if (result.ErrorCode == "0")
                {
                    await _dic.UpdateTokenCacheNIECheckAsync(result);
                }
                else
                {
                    _logger.LogWarning("RefreshToken(): server returned errorCode={ErrorCode}, message={Message} - not updating cache.",
                        result.ErrorCode, result.Message);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing NIECheck token");
                RefreshResult_Model result = new RefreshResult_Model();
                result.ErrorCode = "9999";
                result.Message = $"System Error: {ex.Message}";
                return result;
            }
        }

    }


}