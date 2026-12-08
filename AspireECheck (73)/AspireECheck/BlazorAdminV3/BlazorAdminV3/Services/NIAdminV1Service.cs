using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NIECheckCommon.Common;
using NIGateV3._1.OutputModels;
using System;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TelerikBlazorApp1;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 銀行憑證管理服務
    /// </summary>
    public class NIAdminV1Service
    {
        //private readonly HttpClient _httpClient;
        //private readonly ProtectedSessionStorageHelper _helper;
        //private readonly ILogger<ProtectedSessionStorageHelper> _logger;

        private readonly HttpClient _httpClient;
        private readonly ILogger<NIAdminV1Service> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;


        public NIAdminV1Service(
        //HttpClient httpClient, 
        //    ProtectedSessionStorageHelper helper

            HttpClient httpClient,
            ILogger<NIAdminV1Service> logger,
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

            await _helper.SetAuthorizationHeaderAsync(_httpClient);
        }


        public async Task<List<ControllerTrace>> QueryControllerTrace0(ControllerTraceQuery checkinfo)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation(" QueryControllerTrace");

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BCPReport/QueryControllerTrace",
                    checkinfo);

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<List<ControllerTrace>>();

                _logger.LogInformation("Bank credential set successfully");

                return result ?? new List<ControllerTrace>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting bank credential");
                return new List<ControllerTrace>();
            }
        }

        public async Task<List<ControllerTrace>> QueryControllerTrace1(ControllerTraceQuery checkinfo)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("QueryControllerTrace");

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/BCPReport/QueryControllerTrace",
                    checkinfo);

                response.EnsureSuccessStatusCode();

                // ✅ 先讀出原始 JSON，方便除錯確認結構
                var rawJson = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("QueryControllerTrace 原始回應：{Json}", rawJson);

                // 嘗試直接反序列化為 List
                try
                {
                    var list = System.Text.Json.JsonSerializer.Deserialize<List<ControllerTrace>>(rawJson,
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return list ?? new List<ControllerTrace>();
                }
                catch
                {
                    // 若不是純陣列，嘗試從包裝物件取 Rows
                    var wrapper = System.Text.Json.JsonSerializer.Deserialize<ControllerTraceResult>(rawJson,
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    return wrapper?.Rows ?? wrapper?.Data ?? wrapper?.Items ?? new List<ControllerTrace>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error QueryControllerTrace: {Message}", ex.Message);
                return new List<ControllerTrace>();
            }
        }


        public async Task<List<ControllerTrace>> QueryControllerTrace2(ControllerTraceQuery checkinfo)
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

                // ✅ 用 Newtonsoft.Json 反序列化（支援 $id/$values 格式）
                var settings = new JsonSerializerSettings
                {
                    PreserveReferencesHandling = PreserveReferencesHandling.Objects,
                    NullValueHandling = NullValueHandling.Ignore
                };

                // 根物件格式：{ "$id":"1", "$values":[...] }
                var wrapper = JsonConvert.DeserializeObject<NewtonsoftListWrapper<ControllerTrace>>(rawJson, settings);

                var result = wrapper?.Values ?? new List<ControllerTrace>();
                _logger.LogInformation("QueryControllerTrace 共 {Count} 筆", result.Count);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error QueryControllerTrace: {Message}", ex.Message);
                return new List<ControllerTrace>();
            }
        }

        // ✅ 對應 { "$id":"1", "$values":[...] } 格式的包裝類別
        public class NewtonsoftListWrapper<T>
        {
            [JsonProperty("$id")]
            public string? Id { get; set; }

            [JsonProperty("$values")]
            public List<T>? Values { get; set; }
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


        // 包裝物件（對應 API 可能的回傳格式）
        public class ControllerTraceResult
        {
            public List<ControllerTrace>? Rows { get; set; }
            public List<ControllerTrace>? Data { get; set; }
            public List<ControllerTrace>? Items { get; set; }
            public int? Total { get; set; }
            public string? ErrorCode { get; set; }
            public string? Message { get; set; }
        }





    }
}