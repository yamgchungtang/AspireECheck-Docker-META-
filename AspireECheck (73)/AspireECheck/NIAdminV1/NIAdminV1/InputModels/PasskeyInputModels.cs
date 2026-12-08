using Fido2NetLib;

namespace NIAdminV1.InputModels
{
    /// <summary>Body for PasskeyController.RegisterComplete.</summary>
    public class RegisterPasskeyCompleteInput
    {
        public AuthenticatorAttestationRawResponse AttestationResponse { get; set; } = null!;

        /// <summary>Opaque, server-issued token from RegisterOptions (see PasskeyController -
        /// protected with IDataProtector, not a raw session id) that the server unprotects to
        /// recover the exact CredentialCreateOptions it issued, so the client can never smuggle
        /// in a different challenge than the one the server actually generated.</summary>
        public string CeremonyToken { get; set; } = null!;

        /// <summary>User-facing label for this device, e.g. "iPhone - Face ID". Optional.</summary>
        public string? DeviceName { get; set; }
    }

    /// <summary>Body for PasskeyController.BeginSigningIntent.</summary>
    public class BeginSigningIntentInput
    {
        /// <summary>Canonical JSON of the document/payload the user is about to sign - the
        /// server hashes this (SHA-256) and binds that hash to the signing intent, so
        /// VerifySigningIntent (and later the real custodial-signing call) can confirm the
        /// document hasn't changed since the user approved it via Face ID/Touch ID.</summary>
        public string PayloadJson { get; set; } = null!;
    }

    /// <summary>Body for PasskeyController.VerifySigningIntent.</summary>
    public class VerifySigningIntentInput
    {
        public Guid IntentId { get; set; }

        public AuthenticatorAssertionRawResponse AssertionResponse { get; set; } = null!;
    }

    /// <summary>Body for PasskeyController.LoginOptions.</summary>
    public class LoginOptionsInput
    {
        public string UserName { get; set; } = null!;
    }

    /// <summary>Body for PasskeyController.LoginComplete.</summary>
    public class LoginCompleteInput
    {
        public string UserName { get; set; } = null!;

        public string CeremonyToken { get; set; } = null!;

        public AuthenticatorAssertionRawResponse AssertionResponse { get; set; } = null!;
    }

    /// <summary>Body for PasskeyController.PasswordlessLoginComplete. No UserName field, on
    /// purpose - that's the whole point of this flow: the user is identified AFTER the browser
    /// returns an assertion, from which discoverable credential it used.</summary>
    public class PasswordlessLoginCompleteInput
    {
        public string CeremonyToken { get; set; } = null!;

        public AuthenticatorAssertionRawResponse AssertionResponse { get; set; } = null!;
    }

    /// <summary>Body for PasskeyController.RemovePasskey.</summary>
    public class RemovePasskeyInput
    {
        public Guid Id { get; set; }
    }
}
