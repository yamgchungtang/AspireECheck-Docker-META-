using ApiTestClientBlazor.Common;
using Microsoft.JSInterop;
using System.Text.Json;

namespace ApiTestClientBlazor.Services
{
    /// <summary>Outcome of <see cref="PasskeyService.RunStepUpSigningAsync"/>: whether the
    /// browser's Face ID/Touch ID/Windows Hello approval was obtained and verified (Verified),
    /// the user has no registered passkey so there was nothing to challenge against
    /// (NotEnrolled - caller falls back to signing without a step-up gate, same as before this
    /// existed), or the ceremony itself failed (Failed - caller must NOT proceed to sign).
    /// </summary>
    public enum StepUpSignResult
    {
        Verified,
        NotEnrolled,
        Failed,
    }

    /// <summary>One row from GET api/Passkey/ListPasskeys: enough to let the user tell which
    /// passkey is which (device name, when it was registered) and pick one to remove via
    /// RemovePasskeyAsync.</summary>
    public class PasskeyInfo
    {
        public Guid Id { get; set; }
        public string? DeviceName { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    /// <summary>
    /// Passkey / WebAuthn (FIDO2) client calls to NIAdminV1's PasskeyController: registering a
    /// platform passkey (Face ID / Touch ID / Windows Hello) for the current user, and the
    /// step-up signing-intent ceremony used to gate a custodial-signing action behind a fresh
    /// local biometric/PIN check before NIAdminV1 performs the actual signature.
    ///
    /// The "options"/"attestationResponse"/"assertionResponse" values below are passed through
    /// as System.Text.Json JsonElement rather than any strongly-typed C# model, deliberately:
    /// their real shape is defined by Fido2NetLib (CredentialCreateOptions / AssertionOptions /
    /// AuthenticatorAttestationRawResponse / AuthenticatorAssertionRawResponse) on the server
    /// side, and by the browser's navigator.credentials API on the client side - this service's
    /// job is just to carry that JSON opaquely between NIAdminV1's HTTP responses, the
    /// wwwroot/js/webauthn.js JS-interop calls (IJSRuntime.InvokeAsync&lt;JsonElement&gt;), and
    /// NIAdminV1's next HTTP request, without needing its own copy of those models. This also
    /// sidesteps a real footgun: PostAsJsonAsync (used throughout this file, same as
    /// CustodialSigningService) serializes via System.Text.Json, which does not know how to
    /// serialize a Newtonsoft.Json.Linq.JObject (the type the rest of this codebase otherwise
    /// uses for ad-hoc JSON) - JsonElement is the one opaque-JSON type that both JS interop and
    /// PostAsJsonAsync already handle natively.
    /// </summary>
    public class PasskeyService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PasskeyService> _logger;
        private readonly ProtectedSessionStorageHelper _helper;
        private readonly IJSRuntime _jsRuntime;

        public PasskeyService(
            HttpClient httpClient,
            ILogger<PasskeyService> logger,
            ProtectedSessionStorageHelper helper,
            IJSRuntime jsRuntime)
        {
            _httpClient = httpClient;
            _logger = logger;
            _helper = helper;
            _jsRuntime = jsRuntime;
        }

        /// <summary>Does the current user already have a registered passkey? Maps to
        /// GET api/Passkey/HasPasskey.</summary>
        public async Task<(bool HasPasskey, string? Error)> HasPasskeyAsync()
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.GetAsync("api/Passkey/HasPasskey");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                bool hasPasskey = doc.RootElement.TryGetProperty("hasPasskey", out var prop) && prop.GetBoolean();
                return (hasPasskey, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HasPasskeyAsync failed");
                return (false, ex.Message);
            }
        }

        /// <summary>Lists the current user's registered passkeys. Maps to GET
        /// api/Passkey/ListPasskeys.</summary>
        public async Task<(List<PasskeyInfo>? Passkeys, string? Error)> ListPasskeysAsync()
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.GetAsync("api/Passkey/ListPasskeys");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, FormatError(response, body));
                }

                // NIAdminV1's AddJsonOptions sets ReferenceHandler.Preserve globally
                // (Program.cs), so a plain List<T> action result is NOT serialized as a bare
                // JSON array - it comes back wrapped as {"$id":"1","$values":[...]}. Unwrap
                // that here rather than deserializing the body straight into List<T> (which
                // throws: "JSON value could not be converted to List<PasskeyInfo>"), while
                // still accepting a bare array too in case that global option ever changes.
                using var doc = JsonDocument.Parse(body);
                JsonElement arrayElement = doc.RootElement.ValueKind == JsonValueKind.Array
                    ? doc.RootElement
                    : doc.RootElement.GetProperty("$values");

                var passkeys = JsonSerializer.Deserialize<List<PasskeyInfo>>(arrayElement.GetRawText(), new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return (passkeys ?? new List<PasskeyInfo>(), null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ListPasskeysAsync failed");
                return (null, ex.Message);
            }
        }

        /// <summary>Removes one of the current user's registered passkeys. Maps to POST
        /// api/Passkey/RemovePasskey.</summary>
        public async Task<(bool Success, string? Error)> RemovePasskeyAsync(Guid id)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/RemovePasskey", new { id });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemovePasskeyAsync failed");
                return (false, ex.Message);
            }
        }

        /// <summary>Step 1 of username-first passwordless login: maps to [AllowAnonymous] POST
        /// api/Passkey/LoginOptions. Unlike every other method in this service, this one must
        /// NOT call SetAuthorizationHeaderAsync first - there is no token yet, obtaining one is
        /// the whole point - so the Authorization header is explicitly cleared instead, in case
        /// this HttpClient instance carries a stale one from an earlier call.</summary>
        public async Task<(JsonElement? Options, string? CeremonyToken, string? Error)> GetLoginOptionsAsync(string userName)
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/LoginOptions", new { userName });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                var options = doc.RootElement.GetProperty("options").Clone();
                string? ceremonyToken = doc.RootElement.GetProperty("ceremonyToken").GetString();
                return (options, ceremonyToken, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetLoginOptionsAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Step 2 of username-first passwordless login: completes the ceremony with the
        /// browser's assertion response and, on success, returns a JWT usable exactly like one
        /// from password-based login (same Authorization: Bearer usage everywhere else in this
        /// app). Maps to [AllowAnonymous] POST api/Passkey/LoginComplete - also clears the
        /// Authorization header first, for the same reason as GetLoginOptionsAsync.</summary>
        public async Task<(string? Token, string? UserName, string? Error)> LoginCompleteAsync(
            string userName, string ceremonyToken, JsonElement assertionResponse)
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/LoginComplete", new
                {
                    userName,
                    ceremonyToken,
                    assertionResponse
                });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                string? token = doc.RootElement.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() : null;
                string? returnedUserName = doc.RootElement.TryGetProperty("userName", out var userNameProp) ? userNameProp.GetString() : null;
                return (token, returnedUserName, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LoginCompleteAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Step 1 of fully-passwordless login: maps to [AllowAnonymous] POST
        /// api/Passkey/PasswordlessLoginOptions - no username is sent at all, that is the point
        /// of this flow. Clears the Authorization header first, same reason as
        /// GetLoginOptionsAsync.</summary>
        public async Task<(JsonElement? Options, string? CeremonyToken, string? Error)> GetPasswordlessLoginOptionsAsync()
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;

            try
            {
                var response = await _httpClient.PostAsync("api/Passkey/PasswordlessLoginOptions", content: null);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                var options = doc.RootElement.GetProperty("options").Clone();
                string? ceremonyToken = doc.RootElement.GetProperty("ceremonyToken").GetString();
                return (options, ceremonyToken, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetPasswordlessLoginOptionsAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Step 2 of fully-passwordless login: maps to [AllowAnonymous] POST
        /// api/Passkey/PasswordlessLoginComplete. No username parameter - the server identifies
        /// the user from the assertion's own credential. Clears the Authorization header first,
        /// same reason as GetLoginOptionsAsync.</summary>
        public async Task<(string? Token, string? UserName, string? Error)> PasswordlessLoginCompleteAsync(
            string ceremonyToken, JsonElement assertionResponse)
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/PasswordlessLoginComplete", new
                {
                    ceremonyToken,
                    assertionResponse
                });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                string? token = doc.RootElement.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() : null;
                string? returnedUserName = doc.RootElement.TryGetProperty("userName", out var userNameProp) ? userNameProp.GetString() : null;
                return (token, returnedUserName, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PasswordlessLoginCompleteAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Starts a passkey-registration ceremony. Maps to POST
        /// api/Passkey/RegisterOptions. Returns the Fido2NetLib CredentialCreateOptions JSON
        /// (to pass into webauthn.js's webauthnRegister) and an opaque ceremonyToken (Data
        /// Protection-protected, must be echoed back unchanged to RegisterCompleteAsync).</summary>
        public async Task<(JsonElement? Options, string? CeremonyToken, string? Error)> GetRegisterOptionsAsync()
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsync("api/Passkey/RegisterOptions", content: null);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                var options = doc.RootElement.GetProperty("options").Clone();
                string? ceremonyToken = doc.RootElement.GetProperty("ceremonyToken").GetString();
                return (options, ceremonyToken, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetRegisterOptionsAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Completes a passkey-registration ceremony with the browser's attestation
        /// response. Maps to POST api/Passkey/RegisterComplete.</summary>
        public async Task<(bool Success, string? Error)> RegisterCompleteAsync(
            JsonElement attestationResponse, string ceremonyToken, string? deviceName)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/RegisterComplete", new
                {
                    attestationResponse,
                    ceremonyToken,
                    deviceName
                });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RegisterCompleteAsync failed");
                return (false, ex.Message);
            }
        }

        /// <summary>Starts a step-up signing-intent ceremony for the given payload (the business
        /// data the user is about to custodially sign - only its hash is stored server-side).
        /// Maps to POST api/Passkey/BeginSigningIntent.</summary>
        public async Task<(Guid? IntentId, JsonElement? Options, string? Error)> BeginSigningIntentAsync(string payloadJson)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/BeginSigningIntent", new { payloadJson });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (null, null, FormatError(response, body));
                }

                using var doc = JsonDocument.Parse(body);
                Guid intentId = doc.RootElement.GetProperty("intentId").GetGuid();
                var options = doc.RootElement.GetProperty("options").Clone();
                return (intentId, options, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BeginSigningIntentAsync failed");
                return (null, null, ex.Message);
            }
        }

        /// <summary>Completes a step-up signing-intent ceremony with the browser's assertion
        /// response, marking the intent Verified. Maps to POST api/Passkey/VerifySigningIntent.
        /// </summary>
        public async Task<(bool Success, string? Error)> VerifySigningIntentAsync(Guid intentId, JsonElement assertionResponse)
        {
            await _helper.SetAuthorizationHeaderAsync(_httpClient);

            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/Passkey/VerifySigningIntent", new
                {
                    intentId,
                    assertionResponse
                });
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, FormatError(response, body));
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "VerifySigningIntentAsync failed");
                return (false, ex.Message);
            }
        }

        /// <summary>Runs the full step-up signing-intent ceremony for the given payload - the
        /// exact string about to be custodially signed (e.g. the GetBase64ToSign result), so the
        /// Face ID/Touch ID/Windows Hello approval is bound to that specific content via
        /// BeginSigningIntent's server-side hash. Combines HasPasskeyAsync +
        /// BeginSigningIntentAsync + webauthnGetAssertion (wwwroot/js/webauthn.js) +
        /// VerifySigningIntentAsync into the one call a signing page needs, so each page doesn't
        /// re-implement this 4-step sequence itself - unlike RegisterPasskeyAsync's registration
        /// ceremony (only ever called from CustodialSigningSetting.razor today), this ceremony is
        /// meant to gate custodial signing from multiple pages (用戶端簽章/ClientSign.razor,
        /// 受款人作業/PayeeAction.razor, and others over time), so the JS interop lives here
        /// instead of being duplicated at each call site.
        ///
        /// Per PasskeyController.HasPasskey's own doc comment ("Client UI uses this to decide
        /// whether to offer step-up signing or fall back to today's flow"), a user with no
        /// registered passkey is NOT blocked from signing - NotEnrolled is returned so the
        /// caller proceeds exactly as it did before this gate existed. Only Failed should stop a
        /// sign-in-progress call.
        ///
        /// CAVEAT (same class of gap as PasskeyController's own "UNVERIFIED LIBRARY MEMBERS"
        /// note): this only gates the ceremony on the CLIENT. NIAdminV1's actual signing endpoint
        /// (AccountController.SignString/SignStringMul) does not yet check SigningIntent.Status
        /// itself - see PasskeyController.VerifySigningIntent's own doc comment ("the actual
        /// custodial signing endpoint...still has to re-check Status==Verified...not implemented
        /// here yet"). So today this stops an honest UI from signing without a fresh biometric
        /// check, but does not yet stop a direct API call that skips straight to SignString.
        /// Closing that gap means adding the same Status==Verified/not-expired/hash-matches
        /// check to SignString/SignStringMul server-side.</summary>
        public async Task<(StepUpSignResult Result, Guid? IntentId, string? Error)> RunStepUpSigningAsync(string payloadJson)
        {
            var (hasPasskey, hasPasskeyError) = await HasPasskeyAsync();
            // Same convention CustodialSigningSetting.razor's LoadPasskeyStatusAsync uses: any
            // error here collapses to "treat as not enrolled" rather than blocking signing on an
            // unrelated connectivity hiccup - HasPasskey only ever decides whether to OFFER the
            // gate, never whether to require it.
            if (hasPasskeyError != null || !hasPasskey)
            {
                return (StepUpSignResult.NotEnrolled, null, null);
            }

            var (intentId, options, beginError) = await BeginSigningIntentAsync(payloadJson);
            if (beginError != null || intentId == null || options == null)
            {
                return (StepUpSignResult.Failed, null, $"無法建立簽章前的身分驗證挑戰：{beginError}");
            }

            JsonElement assertionResponse;
            try
            {
                assertionResponse = await _jsRuntime.InvokeAsync<JsonElement>("webauthnGetAssertion", options.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "webauthnGetAssertion failed/cancelled");
                return (StepUpSignResult.Failed, null, $"Face ID/Touch ID/Windows Hello 驗證失敗或已取消：{ex.Message}");
            }

            // NOTE: this IntentId travels back to the caller (and from there into
            // SignString/SignStringMul's request body) PURELY so the server can look the same
            // SigningIntent row back up and consume it - the server re-verifies Status==Verified,
            // not-expired, and that DocumentHash still matches what's actually being signed
            // (AccountController.EnforceStepUpIfEnrolledAsync), so a caller cannot forge a
            // different IntentId to skip the gate; it can only replay a number that still has to
            // point at a genuinely-Verified, hash-matching, unconsumed row.
            var (success, verifyError) = await VerifySigningIntentAsync(intentId.Value, assertionResponse);
            if (!success)
            {
                return (StepUpSignResult.Failed, null, $"簽章前的身分驗證失敗：{verifyError}");
            }

            return (StepUpSignResult.Verified, intentId, null);
        }

        /// <summary>Same fallback shape as CustodialSigningService.FormatError: NIAdminV1's
        /// BadRequest(string) responses serialize as a plain JSON string, so try that first and
        /// fall back to the raw HTTP status if the body isn't one (e.g. an empty 404/401/403).
        /// </summary>
        private static string FormatError(HttpResponseMessage response, string? body)
        {
            if (!string.IsNullOrEmpty(body))
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.ValueKind == JsonValueKind.String)
                    {
                        string? unwrapped = doc.RootElement.GetString();
                        if (!string.IsNullOrEmpty(unwrapped))
                        {
                            return unwrapped;
                        }
                    }
                }
                catch
                {
                    // body wasn't a bare JSON string - fall through to the raw-status message below.
                }
            }

            return $"HTTP {(int)response.StatusCode} ({response.StatusCode})" +
                (string.IsNullOrEmpty(body) ? "" : $"：{body}");
        }
    }
}
