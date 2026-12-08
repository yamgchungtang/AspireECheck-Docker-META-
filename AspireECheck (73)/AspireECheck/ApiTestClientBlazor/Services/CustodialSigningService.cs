using ApiTestClientBlazor.Common;
using Newtonsoft.Json;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// "憑證代管簽章" (Custodial Signing): calls NIAdminV1's AccountController custodial-signing
    /// endpoints - ImportPfxToStore (匯入 .pfx 並存入伺服器端憑證存放區，指紋記錄於目前登入使用者的
    /// AspNetUserTokens，LoginProvider="NIAdminV1" / Name="ECheck") and SignString/SignStringMul
    /// (以該憑證在伺服器端代為簽章).
    ///
    /// Calls these endpoints with a plain HttpClient rather than the NSwag-generated swagger1Client
    /// (deliberately, not because the generated client is unavailable - OpenAPIs/swagger1.json has in
    /// fact been refreshed and swagger1Client does expose ImportPfxToStoreAsync/SignStringAsync/
    /// SignStringMulAsync). Reason: the server's StoreName/StoreLocation enums have no x-enumNames in
    /// the OpenAPI spec, so NSwag generated its own client-side StoreName/StoreLocation enums with
    /// synthetic, positional member names (_1, _2, ...) instead of My/CurrentUser/etc. - usable (passing
    /// null for all three lets the server fall back to its own defaults), but fragile enough that this
    /// service goes back to raw HttpClient + explicit query strings instead, matching how the original
    /// WPF ApiTestClient talked to NIAdminV1 before swagger1Client existed (see UserManagementService's
    /// class remarks for that history).
    ///
    /// byte[]/string parameters round-trip as plain JSON (PostAsJsonAsync serializes byte[] as a Base64
    /// JSON string, matching the [FromBody] byte[]/string model binding on the controller side); the
    /// other ImportPfxToStore parameters (storeName/storeLocation/exportable) are left at their
    /// server-side defaults (My/CurrentUser/true) by simply not sending them.
    /// </summary>
    /// <summary>單一已綁定的支票帳戶，鏡射 NIAdminV1 AccountController.CheckAccountBinding 的回應形狀。
    /// IsDefault 表示這是否為使用者目前的預設/使用中帳戶。payingBkCod 為 null/空值代表該筆不可作為付款
    /// (發票人)帳戶使用；payeeBkCod 為 null/空值代表該筆不可作為提示(執票人)帳戶使用 - 兩者至少會有一個有值
    /// （與 CheckAccountInfoDBs 的資料不變式一致）。</summary>
    public class CheckAccountBinding
    {
        public string? payingBkCod { get; set; }
        public string drwrAcctNo { get; set; } = "";
        public string? drwr { get; set; }
        public string? drwrPlace { get; set; }
        public bool isDefault { get; set; }
        public string? payeeBkCod { get; set; }
    }

    /// <summary>GetCertStatusAsync 的回應形狀，鏡射 NIAdminV1 AccountController.CertStatusResult：
    /// 目前登入使用者名下代管(綁定)憑證的狀態。Thumbprint 為 null 代表尚未匯入/綁定憑證；此時
    /// NotAfter 亦為 null，IsExpired 固定為 false（沒有憑證就無所謂「到期」，呼叫端應改以 Thumbprint
    /// 是否為 null 判斷「尚未設定」）。</summary>
    public class CertStatusResult
    {
        public string? Thumbprint { get; set; }
        public DateTime? NotAfter { get; set; }
        public bool IsExpired { get; set; }
    }

    public class CustodialSigningService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CustodialSigningService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;

        /// <summary>
        /// NIAdminV1 NIDictionary 的 volumn 名稱，用來記錄系統目前使用的「父憑證」(Parent / CA
        /// Certificate) 指紋/主體名稱 - 與 ImportPfxToStore 把指紋存入「目前登入使用者」的
        /// AspNetUserTokens（LoginProvider="NIAdminV1", Name="ECheck"）不同，這裡是系統層級、不分
        /// 使用者的單一設定，供之後簽發子憑證
        /// （NIECheckCommon.Common.PfxExporter.CreateChildCertificateInStore）時查詢使用。
        /// </summary>
        private const string ParentCertDictVolumn = "CustodialSigningParentCert";

        public CustodialSigningService(
            HttpClient httpClient,
            ILogger<CustodialSigningService> logger,
            ProtectedSessionStorageHelper helper)
        {
            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
        }

        /// <summary>
        /// 將 .pfx 憑證匯入 NIAdminV1 伺服器端憑證存放區，並將回傳的指紋記錄於目前登入使用者名下，供
        /// 後續 SignString / SignStringMul 代管簽章使用。對應 POST api/Account/ImportPfxToStore。
        /// </summary>
        public async Task<(string? Thumbprint, string? Error)> ImportPfxToStoreAsync(byte[] pfxBytes, string password, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = $"api/Account/ImportPfxToStore?password={Uri.EscapeDataString(password)}";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"&username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, pfxBytes);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (UnwrapJsonString(body), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ImportPfxToStoreAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>
        /// 將指定的憑證指紋（通常來自剛以 <see cref="ImportPfxToStoreAsync"/> 匯入伺服器端憑證存放區的
        /// 憑證）記錄為系統目前使用的「父憑證」，連同其主體名稱（僅供畫面顯示用）一併寫入 NIAdminV1 的
        /// NIDictionary（volumn="CustodialSigningParentCert"）。對應 NIAdminV1 的
        /// api/NIDictionaries/HSET（HttpGet，key/field/value 皆為 query string）。
        /// </summary>
        public async Task<(bool Success, string? Error)> SetParentCertThumbprintAsync(string thumbprint, string? subject = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                string url = $"api/NIDictionaries/HSET?key={Uri.EscapeDataString(ParentCertDictVolumn)}" +
                             $"&field=Thumbprint&value={Uri.EscapeDataString(thumbprint)}";
                var response = await _httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                // HSET 這個端點本身永遠回 HTTP 200（Task<Result_Model> 直接回傳，不是 ActionResult），
                // 成功/失敗要看 body 裡的 errorCode（"0" 代表成功），不能只看 HTTP 狀態碼。
                var result = JsonConvert.DeserializeObject<HsetResult>(body);
                if (result == null || result.errorCode != "0")
                {
                    return (false, result?.message ?? "HSET 回應格式不正確");
                }

                if (!string.IsNullOrEmpty(subject))
                {
                    // 主體名稱僅供畫面顯示，寫入失敗不影響指紋本身是否已成功設定為父憑證。
                    string subjectUrl = $"api/NIDictionaries/HSET?key={Uri.EscapeDataString(ParentCertDictVolumn)}" +
                                         $"&field=Subject&value={Uri.EscapeDataString(subject)}";
                    await _httpClient.GetAsync(subjectUrl);
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SetParentCertThumbprintAsync({Thumbprint}) failed", thumbprint);
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前設定的「父憑證」指紋與主體名稱（見 <see cref="SetParentCertThumbprintAsync"/>），對應
        /// NIAdminV1 的 api/NIDictionaries/HGET。尚未設定過時，Thumbprint/Subject 皆為 null，Error 也為
        /// null（不視為錯誤 - 單純還沒有人匯入過父憑證）。
        /// </summary>
        public async Task<(string? Thumbprint, string? Subject, string? Error)> GetParentCertInfoAsync()
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                string thumbprintUrl = $"api/NIDictionaries/HGET?key={Uri.EscapeDataString(ParentCertDictVolumn)}&field=Thumbprint";
                var response = await _httpClient.GetAsync(thumbprintUrl);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                string? thumbprint = UnwrapJsonString(body);
                if (string.IsNullOrEmpty(thumbprint))
                {
                    return (null, null, null);
                }

                string subjectUrl = $"api/NIDictionaries/HGET?key={Uri.EscapeDataString(ParentCertDictVolumn)}&field=Subject";
                var subjectResponse = await _httpClient.GetAsync(subjectUrl);
                string? subject = subjectResponse.IsSuccessStatusCode
                    ? UnwrapJsonString(await subjectResponse.Content.ReadAsStringAsync())
                    : null;

                return (thumbprint, subject, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetParentCertInfoAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>
        /// 以目前設定的父憑證（見 <see cref="SetParentCertThumbprintAsync"/>／<see cref="GetParentCertInfoAsync"/>）
        /// 自動簽發一張子憑證並匯入伺服器端憑證存放區，然後把其指紋記錄到目前登入使用者名下，供後續
        /// SignString / SignStringMul 代管簽章使用 - 等同於「自動版」的 <see cref="ImportPfxToStoreAsync"/>，
        /// 不需要使用者自備 .pfx 檔案。對應 POST api/Account/CreateChildCertificateFromParentAndBind。
        /// </summary>
        public async Task<(string? Thumbprint, string? Error)> CreateChildCertificateFromParentAndBindAsync(string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = "api/Account/CreateChildCertificateFromParentAndBind";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"?username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsync(url, null);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (UnwrapJsonString(body), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateChildCertificateFromParentAndBindAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>對應 POST api/Account/SignString：以代管憑證簽章字串，回傳 Base64 PKCS#7。intentId
        /// 為此帳號已註冊 Passkey/Face ID 時，簽章前已完成之步進身分驗證 SigningIntent（見
        /// PasskeyService.RunStepUpSigningAsync） - 尚未註冊 Passkey 的帳號可省略（null），伺服器端
        /// 會自行判斷是否需要（AccountController.EnforceStepUpIfEnrolledAsync）。</summary>
        public async Task<(string? Signature, string? Error)> SignStringAsync(string toBeSign, Guid? intentId = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Account/SignString", new { ToBeSign = toBeSign, IntentId = intentId });
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (UnwrapJsonString(body), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SignStringAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>對應 POST api/Account/SignStringMul：在既有的 PKCS#7 Base64 字串上追加代管簽章。intentId -
        /// 同 SignStringAsync 的 intentId 參數。</summary>
        public async Task<(string? Signature, string? Error)> SignStringMulAsync(string pkcs7Base64, string toBeSign, Guid? intentId = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            var body = new { Pkcs7Base64 = pkcs7Base64, ToBeSign = toBeSign, IntentId = intentId };

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Account/SignStringMul", body);
                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (UnwrapJsonString(responseBody), null);
                }

                return (null, FormatError(response, responseBody));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SignStringMulAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>
        /// 將一個具名設定值（如 payingBkCod、drwrAcctNo）存入目前登入使用者的 AspNetUserTokens
        /// （LoginProvider="NIAdminV1"，Name=name）。對應 POST api/Account/SaveUserSetting。
        /// </summary>
        public async Task<(bool Success, string? Error)> SaveUserSettingAsync(string name, string value, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = $"api/Account/SaveUserSetting?name={Uri.EscapeDataString(name)}";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"&username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, value);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                return (false, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SaveUserSettingAsync({Name}) failed", name);
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者的 AspNetUserTokens（LoginProvider="NIAdminV1"，Name=name）中的設定值。
        /// 對應 GET api/Account/GetUserSetting。
        /// </summary>
        public async Task<(string? Value, string? Error)> GetUserSettingAsync(string name, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = $"api/Account/GetUserSetting?name={Uri.EscapeDataString(name)}";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"&username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (UnwrapJsonString(body), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUserSettingAsync({Name}) failed", name);
                return (null, ex.Message);
            }
        }

        /// <summary>
        /// 檢查 username 是否為真實已註冊的 NIAdminV1 使用者，同時回傳目前登入使用者本身的帳號
        /// （CurrentUserName，取自 ProtectedSessionStorageHelper.SetAuthorizationHeaderAsync 回傳的
        /// BlazorAppContext.UserName），供呼叫端在輸入無效帳號時用來顯示警告並還原欄位內容。對應 GET
        /// api/Account/UserExists。username 為空白時直接視為「有效」（代表套用到自己），不會真的呼叫
        /// 伺服器 - 這與 ResolveActingUserAsync 的語意一致。
        /// </summary>
        public async Task<(bool Exists, string? CurrentUserName, string? Error)> CheckUsernameAsync(string username)
        {
            var context = await _helper.SetAuthorizationHeaderAsync(_httpClient);
            string? currentUserName = context?.UserName;

            if (string.IsNullOrWhiteSpace(username))
            {
                return (true, currentUserName, null);
            }

            try
            {
                string url = $"api/Account/UserExists?username={Uri.EscapeDataString(username)}";
                var response = await _httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    bool exists = JsonConvert.DeserializeObject<bool>(body);
                    return (exists, currentUserName, null);
                }

                return (false, currentUserName, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CheckUsernameAsync({Username}) failed", username);
                return (false, currentUserName, ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者名下代管(綁定)憑證的狀態（指紋、到期時間、是否已過期）。對應 GET
        /// api/Account/GetCertStatus。尚未匯入憑證時 Thumbprint/NotAfter 皆為 null，IsExpired 為
        /// false - 呼叫端（例如選單是否要隱藏「用戶端簽章」）應以 Thumbprint 是否為 null 判斷「尚未
        /// 設定」，而不是只看 IsExpired。
        /// </summary>
        public async Task<(string? Thumbprint, DateTime? NotAfter, bool IsExpired, string? Error)> GetCertStatusAsync(string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = "api/Account/GetCertStatus";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"?username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<CertStatusResult>(body);
                    return (result?.Thumbprint, result?.NotAfter, result?.IsExpired ?? false, null);
                }

                return (null, null, false, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetCertStatusAsync failed");
                return (null, null, false, ex.Message);
            }
        }

        /// <summary>
        /// 新增或更新目前登入使用者的一個支票帳戶綁定（使用者可同時綁定多個）。對應 POST
        /// api/Account/SaveCheckAccountBinding。setAsDefault 為 true，或這是使用者第一個綁定時，伺服器端
        /// 會同時將其設為預設/使用中帳戶 - 回傳的 Binding.isDefault 會反映實際結果。
        /// </summary>
        public async Task<(CheckAccountBinding? Binding, string? Error)> SaveCheckAccountBindingAsync(
            string? payingBkCod, string drwrAcctNo, string? drwr, string? drwrPlace, bool setAsDefault = false, string? payeeBkCod = null, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            var requestBody = new { payingBkCod, drwrAcctNo, drwr, drwrPlace, setAsDefault, payeeBkCod };
            string url = "api/Account/SaveCheckAccountBinding";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"?username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, requestBody);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (JsonConvert.DeserializeObject<CheckAccountBinding>(body), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SaveCheckAccountBindingAsync({PayingBkCod},{DrwrAcctNo}) failed", payingBkCod, drwrAcctNo);
                return (null, ex.Message);
            }
        }

        /// <summary>
        /// 讀取目前登入使用者所有已綁定的支票帳戶。對應 GET api/Account/GetCheckAccountBindings。
        /// </summary>
        public async Task<(List<CheckAccountBinding>? Bindings, string? Error)> GetCheckAccountBindingsAsync(string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            string url = "api/Account/GetCheckAccountBindings";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"?username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (JsonConvert.DeserializeObject<List<CheckAccountBinding>>(body) ?? new List<CheckAccountBinding>(), null);
                }

                return (null, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetCheckAccountBindingsAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>
        /// 移除目前登入使用者的一個支票帳戶綁定。對應 POST api/Account/DeleteCheckAccountBinding。
        /// </summary>
        public async Task<(bool Success, string? Error)> DeleteCheckAccountBindingAsync(string? payingBkCod, string drwrAcctNo, string? payeeBkCod = null, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            // payingBkCod/payeeBkCod 須與新增（SaveCheckAccountBindingAsync）時提供的一致，才能在伺服器端
            // 還原出同一個 AspNetUserTokens Name 來定位到同一筆綁定 - 其中一個為 null 時就不附加該查詢參數。
            string url = $"api/Account/DeleteCheckAccountBinding?drwrAcctNo={Uri.EscapeDataString(drwrAcctNo)}";
            if (!string.IsNullOrEmpty(payingBkCod)) url += $"&payingBkCod={Uri.EscapeDataString(payingBkCod)}";
            if (!string.IsNullOrEmpty(payeeBkCod)) url += $"&payeeBkCod={Uri.EscapeDataString(payeeBkCod)}";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"&username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsync(url, null);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                return (false, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteCheckAccountBindingAsync({PayingBkCod},{DrwrAcctNo}) failed", payingBkCod, drwrAcctNo);
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// 將使用者的其中一個已綁定支票帳戶設為預設/使用中帳戶。對應 POST
        /// api/Account/SetDefaultCheckAccountBinding。
        /// </summary>
        public async Task<(bool Success, string? Error)> SetDefaultCheckAccountBindingAsync(string? payingBkCod, string drwrAcctNo, string? payeeBkCod = null, string? targetUsername = null)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            // 同 DeleteCheckAccountBindingAsync 上方的說明：payingBkCod/payeeBkCod 須與新增時提供的一致。
            string url = $"api/Account/SetDefaultCheckAccountBinding?drwrAcctNo={Uri.EscapeDataString(drwrAcctNo)}";
            if (!string.IsNullOrEmpty(payingBkCod)) url += $"&payingBkCod={Uri.EscapeDataString(payingBkCod)}";
            if (!string.IsNullOrEmpty(payeeBkCod)) url += $"&payeeBkCod={Uri.EscapeDataString(payeeBkCod)}";
            if (!string.IsNullOrWhiteSpace(targetUsername)) url += $"&username={Uri.EscapeDataString(targetUsername)}";

            try
            {
                var response = await _httpClient.PostAsync(url, null);
                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                return (false, FormatError(response, body));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SetDefaultCheckAccountBindingAsync({PayingBkCod},{DrwrAcctNo}) failed", payingBkCod, drwrAcctNo);
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// ActionResult&lt;string&gt;'s Ok(string)/BadRequest(string) both serialize the string as a
        /// quoted JSON literal (e.g. "ABC123") given the controller's [Produces("application/json")].
        /// Unwrap that back to a plain string; fall back to the raw body if it isn't actually JSON.
        /// </summary>
        /// <summary>
        /// NIAdminV1 NIDictionariesController.HSET 回應的 Result_Model 形狀（{errorCode, message}）- 只取
        /// 用得到的兩個欄位，不需要整個 OutputModels.Result_Model 型別。
        /// </summary>
        private class HsetResult
        {
            public string? errorCode { get; set; }
            public string? message { get; set; }
        }

        private static string? UnwrapJsonString(string? body)
        {
            if (string.IsNullOrEmpty(body)) return body;

            try
            {
                return JsonConvert.DeserializeObject<string>(body);
            }
            catch
            {
                return body;
            }
        }

        /// <summary>
        /// Builds an error message for a non-success response. If the body carries an actual message
        /// (the usual case for this controller's BadRequest(string) responses), use that; otherwise
        /// fall back to the raw HTTP status - an empty body with e.g. a 404 means the route itself
        /// doesn't exist on the server yet (NIAdminV1 needs a rebuild/restart to pick up new endpoints),
        /// and a 401/403 means the bearer token is missing or expired - either way this makes that
        /// visible instead of silently showing an empty error message.
        /// </summary>
        private static string FormatError(HttpResponseMessage response, string? body)
        {
            string? unwrapped = UnwrapJsonString(body);
            if (!string.IsNullOrEmpty(unwrapped))
            {
                return unwrapped;
            }

            return $"HTTP {(int)response.StatusCode} ({response.StatusCode})" +
                (string.IsNullOrEmpty(body) ? "" : $"：{body}");
        }
    }
}
