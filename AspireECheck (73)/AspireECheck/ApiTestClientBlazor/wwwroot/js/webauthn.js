// WebAuthn (FIDO2/passkey) browser-side helpers for ApiTestClientBlazor.
//
// Called from Blazor (PasskeyService.cs + CustodialSigningSetting.razor) via
// IJSRuntime.InvokeAsync<JsonElement>("webauthnRegister", options) and
// InvokeAsync<JsonElement>("webauthnGetAssertion", options).
//
// "options" arrives here as a plain JS object - Blazor's JS interop deserializes the
// System.Text.Json JsonElement the C# side passed in. Fido2NetLib's CredentialCreateOptions /
// AssertionOptions types carry per-property [JsonConverter] attributes on their byte[] fields
// (challenge, user.id, excludeCredentials[].id, allowCredentials[].id), so even though
// NIAdminV1's PasskeyController returns the raw C# objects via Ok(...) - not by calling their
// own ToJson() - those specific fields still come across as base64url STRINGS, matching the
// WebAuthn spec's own JSON shape. Every other field (rp, user.name/displayName,
// pubKeyCredParams, authenticatorSelection, attestation, rpId, userVerification, timeout) is
// already in its final, directly-usable form.
//
// The return value of both functions below is a plain JS object matching what the
// WebAuthn spec calls the PublicKeyCredential JSON shape ({ id, rawId, type, response: {...} }),
// with every byte-array field re-encoded back to a base64url string - NIAdminV1's model binder
// (AuthenticatorAttestationRawResponse / AuthenticatorAssertionRawResponse) expects exactly
// this shape, since it is itself deserialized by the same Fido2NetLib converters.

(function () {
    function base64UrlToUint8Array(base64Url) {
        var padded = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        var padLength = (4 - (padded.length % 4)) % 4;
        padded += '='.repeat(padLength);
        var binary = window.atob(padded);
        var bytes = new Uint8Array(binary.length);
        for (var i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        return bytes;
    }

    function bufferToBase64Url(buffer) {
        var bytes = new Uint8Array(buffer);
        var binary = '';
        for (var i = 0; i < bytes.length; i++) {
            binary += String.fromCharCode(bytes[i]);
        }
        var base64 = window.btoa(binary);
        return base64.replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
    }

    // NIAdminV1's ASP.NET Core JsonOptions has ReferenceHandler.Preserve turned on globally
    // (Program.cs) - not something this file can or should change, since other controllers
    // likely rely on it for their own circular-reference handling. Two consequences for every
    // response PasskeyController sends us:
    //   1. Every plain JSON array (pubKeyCredParams, excludeCredentials, allowCredentials, and
    //      possibly others added later, e.g. hints) comes across wrapped as
    //      { "$id": "...", "$values": [...] } instead of a real array.
    //   2. A handful of optional members of those WebAuthn option dictionaries - whichever ones
    //      Fido2NetLib/the controller left at their C# default - serialize as a bare JSON null
    //      rather than being omitted (e.g. excludeCredentials for a brand-new user with no
    //      existing passkeys, or hints when nothing set it).
    // Several of those members (excludeCredentials, allowCredentials, hints, ...) are WebIDL
    // sequence<> members, and handing navigator.credentials.create()/get() anything that isn't a
    // real, iterable array for one of those - null, or the {$id,$values} wrapper object itself -
    // throws ("The object must have a callable @@iterator property"). Rather than special-case
    // every field this trips on one error at a time, sanitizePreserveWrapper() walks the whole
    // options object recursively: it unwraps every {$id,$values} array wrapper (recursing into
    // its items too), strips $id/$ref bookkeeping keys from plain objects, and - critically -
    // drops any key whose value is null/undefined entirely, so an optional member the browser
    // would otherwise see as an explicit null is simply absent instead (WebIDL then applies that
    // member's own default, e.g. [] for a sequence). Scalars (strings/numbers/booleans) pass
    // through untouched - this includes the already-base64url-string byte[] fields (challenge,
    // user.id, credential ids), since those are produced by Fido2NetLib's own [JsonConverter]
    // attributes and bypass ReferenceHandler.Preserve entirely.
    function sanitizePreserveWrapper(value) {
        if (value === null || value === undefined) {
            return undefined;
        }
        if (Array.isArray(value)) {
            return value.map(sanitizePreserveWrapper);
        }
        if (typeof value === 'object') {
            if (Array.isArray(value.$values)) {
                return value.$values.map(sanitizePreserveWrapper);
            }
            var result = {};
            Object.keys(value).forEach(function (key) {
                if (key === '$id' || key === '$ref') {
                    return;
                }
                var sanitized = sanitizePreserveWrapper(value[key]);
                if (sanitized !== undefined) {
                    result[key] = sanitized;
                }
            });
            return result;
        }
        return value;
    }

    function decodeCreationOptions(rawOptions) {
        var options = sanitizePreserveWrapper(rawOptions);
        options.challenge = base64UrlToUint8Array(options.challenge);
        if (options.user && options.user.id) {
            options.user.id = base64UrlToUint8Array(options.user.id);
        }
        if (Array.isArray(options.excludeCredentials)) {
            options.excludeCredentials.forEach(function (cred) {
                cred.id = base64UrlToUint8Array(cred.id);
            });
        }
        return options;
    }

    function decodeAssertionOptions(rawOptions) {
        var options = sanitizePreserveWrapper(rawOptions);
        options.challenge = base64UrlToUint8Array(options.challenge);
        if (Array.isArray(options.allowCredentials)) {
            options.allowCredentials.forEach(function (cred) {
                cred.id = base64UrlToUint8Array(cred.id);
            });
        }
        return options;
    }

    // Fido2NetLib's AuthenticatorAttestationRawResponse model requires both of these on the
    // wire (NIAdminV1's PasskeyController.RegisterComplete 400s with "The ClientExtensionResults
    // field is required."/"The Transports field is required." without them) - they're standard
    // WebAuthn PublicKeyCredential/AuthenticatorResponse methods, just not ones earlier versions
    // of this helper called. getClientExtensionResults() always exists and returns a plain
    // (possibly empty) object; getTransports() is newer (Safari < 16.4 lacks it), hence the guard.
    function encodeAttestationResponse(credential) {
        return {
            id: credential.id,
            rawId: bufferToBase64Url(credential.rawId),
            type: credential.type,
            response: {
                attestationObject: bufferToBase64Url(credential.response.attestationObject),
                clientDataJSON: bufferToBase64Url(credential.response.clientDataJSON),
                transports: (typeof credential.response.getTransports === 'function')
                    ? credential.response.getTransports()
                    : []
            },
            clientExtensionResults: (typeof credential.getClientExtensionResults === 'function')
                ? credential.getClientExtensionResults()
                : {}
        };
    }

    function encodeAssertionResponse(credential) {
        return {
            id: credential.id,
            rawId: bufferToBase64Url(credential.rawId),
            type: credential.type,
            response: {
                authenticatorData: bufferToBase64Url(credential.response.authenticatorData),
                clientDataJSON: bufferToBase64Url(credential.response.clientDataJSON),
                signature: bufferToBase64Url(credential.response.signature),
                userHandle: credential.response.userHandle ? bufferToBase64Url(credential.response.userHandle) : null
            },
            clientExtensionResults: (typeof credential.getClientExtensionResults === 'function')
                ? credential.getClientExtensionResults()
                : {}
        };
    }

    // Registration (passkey enrollment): options is the CredentialCreateOptions JSON from
    // NIAdminV1's PasskeyController.RegisterOptions. Throws (lets the caller's try/catch in
    // Blazor handle it) if the browser/OS has no platform authenticator, or the user cancels
    // the Face ID / Touch ID / Windows Hello prompt.
    window.webauthnRegister = async function (options) {
        var publicKey = decodeCreationOptions(options);
        var credential = await navigator.credentials.create({ publicKey: publicKey });
        return encodeAttestationResponse(credential);
    };

    // Step-up authentication (signing intent): options is the AssertionOptions JSON from
    // NIAdminV1's PasskeyController.BeginSigningIntent.
    window.webauthnGetAssertion = async function (options) {
        var publicKey = decodeAssertionOptions(options);
        var credential = await navigator.credentials.get({ publicKey: publicKey });
        return encodeAssertionResponse(credential);
    };
})();
