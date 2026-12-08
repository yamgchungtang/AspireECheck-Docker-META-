using ApiTestClientBlazor.Common;
using ApiTestClientBlazor.Components;
using ApiTestClientBlazor.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;
using Telerik.Blazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddServerSideBlazor(options =>
{
    options.DetailedErrors = builder.Environment.IsDevelopment();
    options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(3);
    options.DisconnectedCircuitMaxRetained = 100;
    options.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(1);
}).AddHubOptions(options =>
{
    options.MaximumReceiveMessageSize = null;
});

builder.Services.AddTelerikBlazor();

builder.Services.AddHttpContextAccessor();

// Antiforgery: Login.razor sends the token back in the X-CSRF-TOKEN header, same convention as BlazorAdminV3.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// Login.razor gets a plain HttpClient via httpClientFactory.CreateClient() and wraps it itself with
// new swagger1Client(new MySetting().ApiUrl, httpClient) - same pattern as BlazorAdminV3's Login.razor.
builder.Services.AddHttpClient();

builder.Services.AddScoped<ProtectedSessionStorage>();
builder.Services.AddScoped<ProtectedSessionStorageHelper>();

// UserManagementService: the converted "使用者管理" section of ApiTestClient (WPF)'s NIAdminV1Pane.
builder.Services.AddHttpClient<UserManagementService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7130";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// NIBankECheckQueryService: the converted "提示銀行查詢" (InGoing Query) section of ApiTestClient
// (WPF)'s NIAdminV1Pane. Points at the NIBankECheck microservice - a separate backend from NIAdminV1,
// hence its own "NIBankECheck" config entry and its own HttpClient here - not the one above.
builder.Services.AddHttpClient<NIBankECheckQueryService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
});

// CustodialSigningService: "憑證代管簽章" (Custodial Signing) - NIAdminV1's AccountController
// ImportPfxToStore/SignString/SignStringMul endpoints. Same backend/config entry as
// UserManagementService above (NIAdminV1), hence the same "NIAdminV1" config key and base URL.
builder.Services.AddHttpClient<CustodialSigningService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7130";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// SequentialSigningClient: organization multi-signer (sequential) signing inbox/initiate/sign against
// NIAdminV1's SequentialSigning/Organization/Notification controllers (same "NIAdminV1" config entry).
builder.Services.AddHttpClient<SequentialSigningClient>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7130";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
});

// PasskeyService: passkey/WebAuthn (FIDO2) registration + step-up signing-intent calls to
// NIAdminV1's PasskeyController. Same backend/config entry as the two services above.
builder.Services.AddHttpClient<PasskeyService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7130";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// UserSettingService: generic per-login-user settings (AspNetUserTokens via NIAdminV1's
// SaveUserSetting/GetUserSetting) - used by e.g. ControllerTraceFeelQuery.razor's saved-FEEL-expression
// history. Same backend/config entry as the services above.
builder.Services.AddHttpClient<UserSettingService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7130";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// GridAI: IChatClient backing ControllerTraceFeelQuery.razor's Telerik Grid "AI Assistant" (Smart Box)
// feature (see GridAIAssistantService). Backend is config-selectable ("GridAI:Backend" = "OpenAI" or
// "Ollama" in appsettings.json) - the same selectable-backend idea as the FaceRecognition project's
// tools/form-llm-explorer/SettingsStore.cs (a "Backend" string picking among Claude/Ollama/OpenAI/
// Gemini there). Unlike that WPF tool (which talks to each provider's own native REST shape), this
// uses ONE client implementation for both: OpenAI's official SDK client (OpenAIClient) pointed at
// either OpenAI's real endpoint or Ollama's local OpenAI-compatible endpoint (enabled by default -
// see https://ollama.com/blog/openai-compatibility) by just swapping Endpoint/ApiKey/Model. This
// works for any other OpenAI-compatible provider (LM Studio, Groq, DeepSeek, etc.) the same way - add
// another "GridAI:<Name>" config section and a branch below, no new package needed. A genuinely
// non-OpenAI-compatible provider (Anthropic/Claude, Google Gemini) would need its own
// Microsoft.Extensions.AI IChatClient adapter package instead - not wired up here.
//
// IMPORTANT: for the "AI Assistant" natural-language mode to work at all, the selected model must
// support tool/function calling (Telerik's AddGridChatTools relies on it) - e.g. qwen2.5, llama3.1,
// mistral-nemo for Ollama, or any current OpenAI chat model. A vision-only or non-tool-calling model
// will not translate prompts into grid filter/sort/group commands.
var gridAiBackend = builder.Configuration.GetValue<string>("GridAI:Backend") ?? "OpenAI";
builder.Services.AddSingleton<IChatClient>(_ =>
{
    string endpoint, apiKey, model;
    if (string.Equals(gridAiBackend, "Ollama", StringComparison.OrdinalIgnoreCase))
    {
        endpoint = builder.Configuration.GetValue<string>("GridAI:Ollama:Endpoint") ?? "http://localhost:11434/v1";
        apiKey = "REDACTED_CONFIGURE_LOCALLY"; // Ollama ignores the key, but the OpenAI client requires a non-empty value.
        model = builder.Configuration.GetValue<string>("GridAI:Ollama:Model") ?? "qwen2.5:7b";
    }
    else
    {
        endpoint = builder.Configuration.GetValue<string>("GridAI:OpenAI:Endpoint") ?? "https://api.openai.com/v1";
        apiKey = builder.Configuration.GetValue<string>("GridAI:OpenAI:ApiKey") ?? "";
        model = builder.Configuration.GetValue<string>("GridAI:OpenAI:Model") ?? "gpt-4o-mini";
    }

    var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(endpoint) });
    return openAiClient.GetChatClient(model).AsIChatClient();
});
builder.Services.AddScoped<GridAIAssistantService>();

// DashboardService: backs the "/dashboard" page - aggregates ControllerTrace traffic stats
// (reusing NIBankECheckQueryService, no new HttpClient of its own) and does a lightweight
// reachability probe of the NIAdminV1/NIBankECheck base URLs via IHttpClientFactory.
builder.Services.AddScoped<DashboardService>();

// SSO login (Login.razor's "SSO 登入" link -> /login/adfs -> AD FS -> /login/adfs/complete):
// the OIDC challenge/callback round-trip only needs a short-lived cookie to carry the id_token
// across the redirect - AdfsLoginComplete.razor reads it once, exchanges it for a real session via
// NIAdminV1's LoginController.SsoLogin, and the app's actual session state stays BlazorAppContext in
// ProtectedSessionStorage from there on, same as password login. Same scheme name ("AdfsOidc") and
// shape as BlazorAdminV3.Program.cs; fill in real Adfs:Authority/ClientId/ClientSecret values in
// appsettings (or user secrets / environment) before this is usable, and register this app's own
// redirect URI (https://<this app's host>/signin-adfs) in the AD FS Application Group - it won't
// already be registered just because BlazorAdminV3's is.
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = "AdfsOidc";
})
.AddCookie(options =>
{
    options.Cookie.Name = "ApiTestClientBlazor.SsoHandoff";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
})
.AddOpenIdConnect("AdfsOidc", options =>
{
    options.Authority = builder.Configuration["Adfs:Authority"];
    options.ClientId = builder.Configuration["Adfs:ClientId"];
    options.ClientSecret = builder.Configuration["Adfs:ClientSecret"];
    options.ResponseType = "code";
    options.SaveTokens = true;
    options.CallbackPath = "/signin-adfs";
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/login/adfs", () => Results.Challenge(
    new AuthenticationProperties { RedirectUri = "/login/adfs/complete" },
    new[] { "AdfsOidc" }));

// Backs InGoingQuery.razor's "以檢視器開啟" (open in viewer) link for an image attachment: serves the
// bytes AttachmentImageCache stashed (see Models/CheckDBExRow.cs's ApplyAttachFileImage /
// Services/AttachmentImageCache.cs) as a real HTTP response instead of making the browser navigate
// a new tab straight to a data: URI - some Chromium-based browsers render that as a blank tab until
// the user manually refreshes it, which this endpoint exists purely to avoid. Anonymous like the
// image bytes themselves (already decoded straight out of a query result the user already fetched),
// and the id is an unguessable random Guid that only exists for entries this same app instance cached.
app.MapGet("/attachment-image/{id:guid}", (Guid id) =>
{
    return AttachmentImageCache.TryGet(id, out var bytes, out var mimeType)
        ? Results.Bytes(bytes, mimeType)
        : Results.NotFound();
});

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
