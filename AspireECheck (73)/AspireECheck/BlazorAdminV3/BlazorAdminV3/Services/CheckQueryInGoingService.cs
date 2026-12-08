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
using Telerik.Windows.Documents.Spreadsheet.Expressions.Functions;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 提示銀行支票查詢服務 (InGoing QueryCheckLocal)
    /// </summary>
    public class CheckQueryInGoingService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CheckQueryInGoingService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;

       
        //private readonly ProtectedSessionStorage _protectedSessionStore;    
        public CheckQueryInGoingService(
            HttpClient httpClient,
            ILogger<CheckQueryInGoingService> logger,
            DictionaryService dic,
            ProtectedSessionStorageHelper helper,
            ProtectedSessionStorage protectedSessionStore               )
        {
            _httpClient = httpClient;
            //_protectedSessionStore = protectedSessionStore;
            _logger = logger;
            _helper = helper;
            _dic = dic;
        }

        public async Task CreateAsync()
        {
           // await _helper.SetAuthorizationHeaderAsync(_httpClient);
            await _helper.SetNIBankECheckAuthorizationHeaderAsync(_httpClient);
        }

        /// <summary>
        /// 查詢提示銀行本地支票資訊
        /// </summary>
        public async Task<List<CheckInfoDB>> QueryCheckLocalAsync(CheckInfo6_1_In searchCriteria)
        {
            await CreateAsync();
            try
            {
                _logger.LogInformation("Querying InGoing checks with criteria: CheckNo={CheckNo}, " +
                    "PayingBkCod={PayingBkCod}, DrwrAcctNo={DrwrAcctNo}, InquBegD={InquBegD}, InquEndD={InquEndD}, " +
                    "PrsnClrgD={PrsnClrgD}, TxType3_1={TxType3_1}, TxType1_1={TxType1_1}",
                    searchCriteria.checkNo, searchCriteria.payingBkCod, searchCriteria.drwrAcctNo,
                    searchCriteria.inquBegD, searchCriteria.inquEndD, searchCriteria.prsnClrgD,
                    searchCriteria.txType3_1, searchCriteria.txType1_1);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/InGoing/QueryCheckLocal",
                    searchCriteria);

                response.EnsureSuccessStatusCode();

                var strResponse = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<List<CheckInfoDB>>(strResponse);
                var result000 = await response.Content.ReadFromJsonAsync</*NIECheckCommon.Models.SignedData6_1ResponseMsg*/List<CheckInfoDB>>();
                return result;

                // var result = await response.Content.ReadFromJsonAsync<SignedData6_1ResponseMsg>();

                //_logger.LogInformation("InGoing query completed successfully. Found {Count} checks",
                //    result?.listCheckInfo?.Count ?? 0);

                //return result ?? new SignedData6_1ResponseMsg
                //{
                //    rCode = "9999",
                //    rCodeDesc = "Empty response",
                //    recordNum = "0",
                //    listCheckInfo = new List<CheckInfo6_2>()
                //};
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying InGoing checks");
                //return new SignedData6_1ResponseMsg
                //{
                //    rCode = "9999",
                //    rCodeDesc = $"System Error: {ex.Message}",
                //    recordNum = "0",
                //    listCheckInfo = new List<CheckInfo6_2>()
                //}

                return new List<CheckInfoDB>();
            }
        }

        public async Task<RefreshResult_Model> LoginEx(InputLoginDt model)
        {
           // mo token
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/Login/LoginEx",
                    model);

                response.EnsureSuccessStatusCode();

                // NOTE: deserialize with Newtonsoft only. RefreshResult_Model's [JsonProperty("errorCode")]-
                // style attributes are Newtonsoft-only - System.Text.Json (what response.Content.
                // ReadFromJsonAsync<T>() would use) ignores them entirely and, with no [JsonPropertyName]
                // attributes present either, defaults to case-SENSITIVE matching. Since the server's actual
                // JSON is lowercase ("errorCode", "token", ...) against this class's PascalCase properties,
                // ReadFromJsonAsync would silently come back with every property null/default. Do not add
                // that call back in here - see RefreshToken() below for what that caused.
                var strResponse = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<RefreshResult_Model>(strResponse);
                if (result is null)
                {
                    _logger.LogWarning("LoginEx: response body did not deserialize. Body: {Body}", strResponse);
                    return new RefreshResult_Model { ErrorCode = "9999", Message = "回應內容為空或格式錯誤" };
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying InGoing checks");
                RefreshResult_Model result = new RefreshResult_Model();
                result.ErrorCode = "9999";
                result.Message = $"System Error: {ex.Message}";
                return result;
            }
        }

        public async Task<RefreshResult_Model> RefreshToken(TokenModel? tokenModel)
        {
            // mo token
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/Login/RefreshToken",
                    tokenModel);

                response.EnsureSuccessStatusCode();

                // Same reasoning as LoginEx above: Newtonsoft only, never ReadFromJsonAsync<RefreshResult_Model>.
                var strResponse = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<RefreshResult_Model>(strResponse);
                if (result is null)
                {
                    _logger.LogWarning("RefreshToken: response body did not deserialize. Body: {Body}", strResponse);
                    return new RefreshResult_Model { ErrorCode = "9999", Message = "回應內容為空或格式錯誤" };
                }
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying InGoing checks");
                RefreshResult_Model result = new RefreshResult_Model();
                result.ErrorCode = "9999";
                result.Message = $"System Error: {ex.Message}";
                return result;
            }
        }

        public async Task<RefreshResult_Model> RefreshToken()
        {
            // mo token
            try
            {
                //await CreateAsync();

                var tokens = await _dic.GetTokenNIBankECheckAsync();
               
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
                    await _dic.UpdateTokenCacheNIBankECheckAsync(result);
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
                _logger.LogError(ex, "Error querying InGoing checks");
                RefreshResult_Model result = new RefreshResult_Model();
                result.ErrorCode = "9999";
                result.Message = $"System Error: {ex.Message}";
                return result;
            }
        }


        public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB incoming)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PutAsJsonAsync(
                    $"/api/InCheckInfoDBs/PutCheckInfoDB/{id}",
                    incoming);
                response.EnsureSuccessStatusCode();
                return new OkResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating CheckInfoDB with ID {Id}", id);
                return new StatusCodeResult(500);
            }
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

        public async Task<SignedData3_1ResponseMsg> SendAlter(UnsignedDataPayload3_1 unsignedDataPayload3_1, string txType, bool flagType = false, CancellationToken cancellationToken = default)
        {
            await CreateAsync();
            var url = $"/api/InGoing/SendAlter?txType={txType}&flagType={flagType}";
            using var response = await _httpClient.PostAsJsonAsync(url, unsignedDataPayload3_1, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Call failed: {(int)response.StatusCode} {response.ReasonPhrase}, Body: {errorBody}");
            }
            var result = await response.Content.ReadFromJsonAsync<SignedData3_1ResponseMsg>();
            return result;
        }


        public async Task<Result_Model> SetAutoPresent(string PayeeBKCod, string PayeeAccount, bool autoPresent = true)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.GetAsync(
                    $"/api/InGoing/SetAutoPresent?PayeeBKCod={PayeeBKCod}&PayeeAccount={PayeeAccount}&autoPresent={autoPresent}");
                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<Result_Model>();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting auto present for PayeeBKCod {PayeeBKCod} and PayeeAccount {PayeeAccount}", PayeeBKCod, PayeeAccount);
                Result_Model errorResult = new Result_Model
                {
                    ErrorCode = "1",
                    Message = $"System Error: {ex.Message}"
                };
                return errorResult;
            }
        }

        public async Task<bool> GetAutoPresent0(string PayeeBKCod, string PayeeAccount)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.GetAsync(
                    $"/api/InGoing/GetAutoPresent?PayeeBKCod={PayeeBKCod}&PayeeAccount={PayeeAccount}");
                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<bool>();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting auto present for PayeeBKCod {PayeeBKCod} and PayeeAccount {PayeeAccount}", PayeeBKCod, PayeeAccount);
                return false; // 預設為 false，表示查詢失敗或未設定自動提示
            }
        }

        public async Task<Result_Model> GetAutoPresent(string PayeeBKCod, string PayeeAccount)
        {
            if (string.IsNullOrWhiteSpace(PayeeBKCod) || string.IsNullOrWhiteSpace(PayeeAccount))
            {
                _logger.LogWarning("GetAutoPresent: PayeeBKCod 或 PayeeAccount 為空");
                return new Result_Model
                {
                    ErrorCode = "1",
                    Message = "PayeeBKCod 或 PayeeAccount 為空"
                };
            }

            await CreateAsync();
            try
            {
                var encodedBKCod = Uri.EscapeDataString(PayeeBKCod);
                var encodedAccount = Uri.EscapeDataString(PayeeAccount);

                var response = await _httpClient.GetAsync(
                    $"/api/InGoing/GetAutoPresent?PayeeBKCod={encodedBKCod}&PayeeAccount={encodedAccount}");

                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<Result_Model>();
                //var result = await response.Content.ReadFromJsonAsync<bool>();
                return result;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP 錯誤：GetAutoPresent PayeeBKCod={PayeeBKCod}, PayeeAccount={PayeeAccount}", PayeeBKCod, PayeeAccount);
                return new Result_Model
                {
                    ErrorCode = "2",
                    Message = $"HTTP 錯誤：{ex.Message}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting auto present for PayeeBKCod {PayeeBKCod} and PayeeAccount {PayeeAccount}", PayeeBKCod, PayeeAccount);
                return new Result_Model
                {
                    ErrorCode = "3",
                    Message = $"System Error: {ex.Message}"
                };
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

        public async Task<SignedData5_1ResponseMsg> SendPresentCheck(UnsignedDataPayload5_1 unsignedDataPayload5_1, bool flagType)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    $"/api/InGoing/SendPresentCheck?flagType={flagType}",
                    unsignedDataPayload5_1);
                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<SignedData5_1ResponseMsg>();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending present check: {Message}", ex.Message);
                return new SignedData5_1ResponseMsg
                {
                    rCode = "9999",
                    rCodeDesc = $"System Error: {ex.Message}"
                };
            }
        }

        public async Task<string> GetBase64ToSign(NIECheckCommon.Models.EndrserSignedPayload endrserSignedPayload)
        {
            await CreateAsync();
            try
            {
                var t = $"/api/InGoing/GetBase64ToSign";
                var response = await _httpClient.PostAsJsonAsync(t, endrserSignedPayload);
                response.EnsureSuccessStatusCode();
                var resultBase64 = await response.Content.ReadFromJsonAsync<string>() ?? "";
                return resultBase64;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error GetBase64ToSign");
                return "";
            }
        }

        public async Task<SignedDataMultiSignatureDto> GetInitSignedData(NIECheckCommon.Models.EndrserSignedPayload endrserSignedPayload)
        {
            await CreateAsync();
            try
            {
                //var t = $"/api/OutGoing/GetBase64ToSign";
                //var response = await _httpClient.PostAsJsonAsync(t, userSignedPayload);
                //response.EnsureSuccessStatusCode();
                //var resultBase64 = await response.Content.ReadFromJsonAsync<string>() ?? "";
                //return resultBase64;

                HttpResponseMessage responseMsg1;
                var t = $"/api/InGoing/GetInitSignedData";
                responseMsg1 = await _httpClient.PostAsJsonAsync(t, endrserSignedPayload);
                if (responseMsg1.IsSuccessStatusCode)
                {
                    string strJson = await responseMsg1.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(strJson);
                    return dto;
                }
                else
                {
                    _logger.LogError("Failed to get initial signed data. Status code: {StatusCode}", responseMsg1.StatusCode);
                    return new SignedDataMultiSignatureDto();
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving CheckAccountInfoDB with AccountCode {Code}");
                return new SignedDataMultiSignatureDto();
            }
        }
        public async Task<NIECheckCommon.Models.SignatureDto> GenerateSignature(string pkcs7Base64, string strkid = "EC-9910000-01", string alg = "PS512")
        {
            await CreateAsync();
            try
            {
                string safeBase64 = Uri.EscapeDataString(pkcs7Base64);
                var t = $"/api/InGoing/GenerateSignature?pkcs7Base64={safeBase64}&strkid=EC-{strkid}-01&alg={alg}";
                HttpResponseMessage responseMsg2;
                responseMsg2 = await _httpClient.GetAsync(t);
                if (responseMsg2.IsSuccessStatusCode)
                {
                    string strJson = await responseMsg2.Content.ReadAsStringAsync();
                    var signatureDto = JsonConvert.DeserializeObject<NIECheckCommon.Models.SignatureDto>(strJson);
                    return signatureDto;
                }
                else
                {
                    _logger.LogError("Failed to get initial signed data. ");
                    return new NIECheckCommon.Models.SignatureDto();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ");
                return new NIECheckCommon.Models.SignatureDto();
            }
        }
        public async Task<SignedDataMultiSignatureDto> AddSignatureTo(AddSignature addSignature)
        {
            await CreateAsync();
            try
            {
                HttpResponseMessage responseMsg3;
                var t = $"/api/InGoing/AddSignatureTo";
                responseMsg3 = await _httpClient.PostAsJsonAsync(t, addSignature);
                if (responseMsg3.IsSuccessStatusCode)
                {
                    string strJson = await responseMsg3.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<SignedDataMultiSignatureDto>(strJson);
                    return dto;
                }
                else
                {
                    _logger.LogError("Failed to AddSignatureTo");
                    return new SignedDataMultiSignatureDto();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving CheckAccountInfoDB with AccountCode {Code}");
                return new SignedDataMultiSignatureDto();
            }
        }
        public async Task<string> GetBase64ForTransData(SignedDataMultiSignatureDto signedData)
        {
            await CreateAsync();
            try
            {
                HttpResponseMessage responseMsg3;
                var t = $"/api/InGoing/GetBase64ForTransData";
                responseMsg3 = await _httpClient.PostAsJsonAsync(t, signedData);
                if (responseMsg3.IsSuccessStatusCode)
                {
                    var resultBase64 = await responseMsg3.Content.ReadFromJsonAsync<string>() ?? "";
                    return resultBase64;
                }
                else
                {
                    _logger.LogError("Failed GetBase64ForTransData");
                    return "";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed GetBase64ForTransData");
                return "";
            }
        }

        public async Task<string> GetBase64ForTransDataEx(AddSignature addSignature)
        {
            await CreateAsync();
            try
            {
                HttpResponseMessage responseMsg3;
                var t = $"/api/InGoing/GetBase64ForTransDataEx";
                responseMsg3 = await _httpClient.PostAsJsonAsync(t, addSignature);
                if (responseMsg3.IsSuccessStatusCode)
                {
                    var resultBase64 = await responseMsg3.Content.ReadFromJsonAsync<string>() ?? "";
                    return resultBase64;
                }
                else
                {
                    _logger.LogError("Failed GetBase64ForTransDataEx");
                    return "";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed GetBase64ForTransDataEx");
                return "";
            }
        }
        public async Task<NIECheckCommon.Models.SignedDataResponseMsg> EndorseCheck(TransData<UnsignedDataPayload1_2> transData, bool flagType = false)
       // public async Task<NIECheckCommon.Models.SignedDataResponseMsg> SendCheck(TransData<UnsignedDataPayload1_1> transData, bool flagType = false)
        {
            await CreateAsync();
            try
            {
                HttpResponseMessage responseMsg5;
                string t = $"/api/InGoing/EndorseCheck?flagType={flagType}";
                var response = await _httpClient.PostAsJsonAsync(t, transData);
                response.EnsureSuccessStatusCode();
                var signedDataResponseMsg = await response.Content.ReadFromJsonAsync<NIECheckCommon.Models.SignedDataResponseMsg>();
                return signedDataResponseMsg ?? new NIECheckCommon.Models.SignedDataResponseMsg();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EndorseCheck)");
                var ret = new NIECheckCommon.Models.SignedDataResponseMsg();
                ret.rCode = "0363";
                ret.rCodeDesc = $"System Error: {ex.Message}";
                return ret;

            }
        }


    }
}