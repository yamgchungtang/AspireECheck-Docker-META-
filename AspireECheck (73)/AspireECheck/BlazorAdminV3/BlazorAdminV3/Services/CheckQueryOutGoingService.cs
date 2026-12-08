using BlazorAdminV3.Common;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModels;
using Org.BouncyCastle.Asn1.Cmp;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Telerik.SvgIcons;
using TelerikBlazorApp1;
using static BlazorAdminV3.Components.Shared.ECheck.CheckFormImageViewer;
using static BlazorAdminV3.Components.Shared.ECheck.CheckImageViewer;
using static QRCoder.PayloadGenerator;
using CheckInfo6_2 = NIECheckCommon.Models.CheckInfo6_2;
using CheckInfoDB = NIECheckCommon.Models.CheckInfoDB;
using SignedData6_1ResponseMsg = NIECheckCommon.Models.SignedData6_1ResponseMsg;

namespace BlazorAdminV3.Services
{
    /// <summary>
    /// 付款銀行支票查詢服務 (OutGoing QueryCheckLocalEx)
    /// </summary>
    public class CheckQueryOutGoingService
    {
        //private readonly HttpClient _httpClient;
        //private readonly ILogger<CheckQueryOutGoingService> _logger;
        //private readonly ProtectedSessionStorage _protectedSessionStore;

        private readonly HttpClient _httpClient;
        private readonly ILogger<CheckQueryOutGoingService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly DictionaryService _dic;


        public CheckQueryOutGoingService(
             //HttpClient httpClient,
             //ILogger<CheckQueryOutGoingService> logger,
             //ProtectedSessionStorage protectedSessionStore
             HttpClient httpClient,
            ILogger<CheckQueryOutGoingService> logger,
            DictionaryService dic,
            ProtectedSessionStorageHelper helper,
            ProtectedSessionStorage protectedSessionStore

            )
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
            await _helper.SetNIBankECheckAuthorizationHeaderAsync(_httpClient);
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
                    "/api/OutGoing/QueryCheckLocal",
                    searchCriteria);

                response.EnsureSuccessStatusCode();

                var strResponse = await response.Content.ReadAsStringAsync();
                //var result = JsonConvert.DeserializeObject<NIECheckCommon.Models.SignedData6_1ResponseMsg>(strResponse);
                // NOTE: deserialize with Newtonsoft only - a second response.Content.ReadFromJsonAsync<...>()
                // call used to sit here (result discarded as unused "result000"). Harmless here since it was
                // never used, but it's the exact same dead-code shape that, in CheckQueryInGoingService.
                // RefreshToken(), turned out to be live and got used instead of the correct Newtonsoft
                // result - silently caching null tokens. Removed rather than left as a landmine.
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


        public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB incoming)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PutAsJsonAsync(
                    $"/api/OutCheckInfoDBs/PutCheckInfoDB/{id}",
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
        public async Task<NIECheckCommon.Models.CheckAccountInfoDB> GetCheckAccountInfoByAccountCode(string code)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.GetAsync($"/api/CheckAccountInfoDBs/GetCheckAccountInfoByAccountCode/{code}");
                response.EnsureSuccessStatusCode();
                var checkAccount = await response.Content.ReadFromJsonAsync<NIECheckCommon.Models.CheckAccountInfoDB>();
                return checkAccount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving CheckAccountInfoDB with AccountCode {Code}", code);
                return new NIECheckCommon.Models.CheckAccountInfoDB();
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
        public async Task<SignedDataResponseMsg7_1> SendEnquery(NIECheckCommon.Models.UnsignedDataPayload7_1 unsignedDataPayload7_1,
             CancellationToken ct = default)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "/api/OutGoing/SendEnquery",
                    unsignedDataPayload7_1);
                var raw = await response.Content.ReadAsStringAsync(ct);

                if (response.IsSuccessStatusCode)
                {
                    SignedDataResponseMsg7_1? okBody = null;

                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        okBody = System.Text.Json.JsonSerializer.Deserialize<SignedDataResponseMsg7_1>(
                            raw,
                            new System.Text.Json.JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });
                    }

                    return okBody;
                    //return ApiCallResult<SignedDataResponseMsg7_3>.FromSuccess(
                    //    response.StatusCode,
                    //    okBody,
                    //    raw);
                }
                //if (response.StatusCode == HttpStatusCode.BadRequest)
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    SignedDataResponseMsg7_1? errorBody = null;

                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        try
                        {
                            errorBody = System.Text.Json.JsonSerializer.Deserialize<SignedDataResponseMsg7_1>(
                                raw,
                                new System.Text.Json.JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                });
                        }
                        catch
                        {
                            // 若不是預期 JSON 格式，保留 raw 供外層顯示
                        }
                    }
                    return errorBody;
                    //return ApiCallResult<SignedDataResponseMsg7_3>.FromFailure(
                    //    response.StatusCode,
                    //    errorBody,
                    //    raw);
                }



                //response.EnsureSuccessStatusCode();

                //if (response.IsSuccessStatusCode)
                //{
                //    var Response = await response.Content.ReadFromJsonAsync<SignedDataResponseMsg7_1>();
                //    return Response ?? new SignedDataResponseMsg7_1
                //    {
                //        rCode = "9999",
                //        rCodeDesc = "Empty response",
                //    };
                //}
                //else
                //{
                //    return new SignedDataResponseMsg7_1
                //    {
                //        rCode = "9999",
                //        rCodeDesc = "Empty response",
                //    };
                //}

                throw new Exception() { };

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending enquiry");
                return new SignedDataResponseMsg7_1
                {
                    rCode = "9999",
                    rCodeDesc = $"System Error: {ex.Message}",
                };
            }
        }


        public async Task<List<PayeeReference>> GetSuggestions(
           string acct, string? bank = null, string? name = null)
        {

            await CreateAsync();
            try
            {
                var queryParams = new Dictionary<string, string>
                {
                    { "acct", acct }
                };
                if (!string.IsNullOrWhiteSpace(bank))
                    queryParams.Add("bank", bank);
                if (!string.IsNullOrWhiteSpace(name))
                    queryParams.Add("name", name);
                var queryString = string.Join("&", queryParams.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value)}"));
                var response = await _httpClient.GetAsync($"/api/Payee/candidates?{queryString}");
                response.EnsureSuccessStatusCode();
                var suggestions = await response.Content.ReadFromJsonAsync<List<PayeeReference>>();
                return suggestions ?? new List<PayeeReference>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving payee reference suggestions for acct {Acct}", acct);
                return new List<PayeeReference>();

            }
        }

        public async Task<string> GetBase64ToSign(NIECheckCommon.Models.UserSignedPayload userSignedPayload)
        {
            await CreateAsync();
            try
            {
                var t = $"/api/OutGoing/GetBase64ToSign";
                var response = await _httpClient.PostAsJsonAsync(t, userSignedPayload);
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

        public async Task<SignedDataMultiSignatureDto> GetInitSignedData(NIECheckCommon.Models.UserSignedPayload userSignedPayload)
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
                var t = $"/api/OutGoing/GetInitSignedData";
                responseMsg1 = await _httpClient.PostAsJsonAsync(t, userSignedPayload);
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
                var t = $"/api/OutGoing/GenerateSignature?pkcs7Base64={safeBase64}&strkid=EC-{strkid}-01&alg={alg}";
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
                var t = $"/api/OutGoing/AddSignatureTo";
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
                var t = $"/api/OutGoing/GetBase64ForTransData";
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
                var t = $"/api/OutGoing/GetBase64ForTransDataEx";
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


        public async Task<PayeeReference> Add(PayeeReference payee)
        {
            await CreateAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/Payee", payee);
                response.EnsureSuccessStatusCode();
                var createdPayee = await response.Content.ReadFromJsonAsync<PayeeReference>();
                return createdPayee ?? new PayeeReference();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error Add(PayeeReference payee)");
                return new PayeeReference();
            }
        }

        public async Task<NIECheckCommon.Models.SignedDataResponseMsg> SendCheck(TransData<UnsignedDataPayload1_1> transData, bool flagType = false)
        {
            await CreateAsync();
            try
            {
                HttpResponseMessage responseMsg5;
                string t = $"/api/OutGoing/SendCheck?flagType={flagType}";
                var response = await _httpClient.PostAsJsonAsync(t, transData);
                response.EnsureSuccessStatusCode();
                var signedDataResponseMsg = await response.Content.ReadFromJsonAsync<NIECheckCommon.Models.SignedDataResponseMsg>();
                return signedDataResponseMsg ?? new NIECheckCommon.Models.SignedDataResponseMsg();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendCheck)");
                var ret = new NIECheckCommon.Models.SignedDataResponseMsg();
                    ret.rCode = "0363";
                    ret.rCodeDesc = $"System Error: {ex.Message}";
                    return ret;
               
            }
        }

        public async Task<MultipleImageDataUrlResponse> FillCheckFormAsImagesDataUrlAsync(
         FormFillingDTO formFillingDTO,
         string format = "png",
         CancellationToken cancellationToken = default)
        {
            await CreateAsync(); // 你現有的 Bearer Token 設定

            var url = $"/api/OutGoing/FillCheckFormAsImagesDataUrl?format={Uri.EscapeDataString(format)}";

            using var response = await _httpClient.PostAsJsonAsync(url, formFillingDTO, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Call failed: {(int)response.StatusCode} {response.ReasonPhrase}, Body: {errorBody}");
            }
            //var result = await response.Content.ReadFromJsonAsync<ImageDataUrlResponse>();
            var result = await response.Content.ReadFromJsonAsync<MultipleImageDataUrlResponse>(cancellationToken: cancellationToken);
            return result ?? new MultipleImageDataUrlResponse();
        }

        public async Task<CheckImageResponse> FillCheckFormAsImagesBase64(
           [FromBody] FormFillingDTO formFillingDTO,
           [FromQuery] string format = "png",
           CancellationToken cancellationToken = default)
        {
            await CreateAsync(); // 你現有的 Bearer Token 設定
            var url = $"/api/OutGoing/FillCheckFormAsImagesBase64?format={Uri.EscapeDataString(format)}";
            using var response = await _httpClient.PostAsJsonAsync(url, formFillingDTO);
            if (!response.IsSuccessStatusCode)
            {
               
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Call failed: {(int)response.StatusCode} {response.ReasonPhrase}, Body: {errorBody}");
            }
            var result = await response.Content.ReadFromJsonAsync<CheckImageResponse>();
            return result ?? new CheckImageResponse();
        }


        public async Task<byte[]?> FillCheckForm(FormFillingDTO formFillingDTO, CancellationToken cancellationToken = default)
        {
            await CreateAsync();
            var url = $"/api/OutGoing/FillCheckForm";
            using var response = await _httpClient.PostAsJsonAsync(url, formFillingDTO, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Call failed: {(int)response.StatusCode} {response.ReasonPhrase}, Body: {errorBody}");
            }
            var result = await response.Content.ReadFromJsonAsync<byte[]>();
            return result;
        }

        public async Task<SignedData3_1ResponseMsg> SendAlter(UnsignedDataPayload3_1 unsignedDataPayload3_1, string txType, bool flagType = false, CancellationToken cancellationToken = default)
        {
            await CreateAsync();
            var url = $"/api/OutGoing/SendAlter?txType={txType}&flagType={flagType}";
            using var response = await _httpClient.PostAsJsonAsync(url, unsignedDataPayload3_1, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Call failed: {(int)response.StatusCode} {response.ReasonPhrase}, Body: {errorBody}");
            }
            var result = await response.Content.ReadFromJsonAsync<SignedData3_1ResponseMsg>();
            return result;
        }



    }
}