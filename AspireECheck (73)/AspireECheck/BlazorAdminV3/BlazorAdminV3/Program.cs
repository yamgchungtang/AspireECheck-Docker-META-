using BlazorAdminV3.Common;
using BlazorAdminV3.Components;
using BlazorAdminV3.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using NIECheckCommon.Common;
//using BlazorAdminV3.Services;
using NLog;
using NLog.Web;
using System.Globalization;
using Telerik.Blazor.Services;
// 在 var builder = ... 之前加上

var logger = LogManager.Setup()
                       .LoadConfigurationFromFile("nlog.config")
                       .GetCurrentClassLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);
// 加上這一行，讓 ASP.NET Core ILogger 走 NLog
builder.Logging.ClearProviders();
builder.Host.UseNLog();


builder.Services.AddControllers();
// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddServerSideBlazor(options =>
{
    options.DetailedErrors = builder.Environment.IsDevelopment();
    options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(3);
    options.DisconnectedCircuitMaxRetained = 100;
    options.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(1);
}).AddHubOptions(options => {
    options.MaximumReceiveMessageSize = null; // no limit or use a number
});

// Add localization services
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddTelerikBlazor();

builder.Services.AddScoped<DictionaryService>();
builder.Services.AddScoped<BlazorAppContext>();
builder.Services.AddScoped<ProtectedSessionStorageHelper>(); // 
builder.Services.AddHttpContextAccessor();

// Antiforgery
builder.Services.AddAntiforgery(options =>
{
    //options.HeaderName = "RequestVerificationToken";
    options.HeaderName = "X-CSRF-TOKEN";  // Or your custom header name
});


// 讀取配置
var configuration = builder.Configuration;


// HttpClient 設定, 可注入到需要的地方 NIAdmin1
builder.Services.AddHttpClient("MyApi", client =>
{
    client.BaseAddress = new Uri(new MySetting().ApiUrl);
});

    // 加在其他 AddHttpClient 的後面，AddSession 之前

    // ProtectedSessionStorageHelper（Scoped，依賴 ProtectedSessionStorage）
    builder.Services.AddScoped<ProtectedSessionStorageHelper>();

    // DictionaryService（Typed HttpClient）
    builder.Services.AddHttpClient<DictionaryService>(client =>
    {
        var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    // NIAdminV1Service（Typed HttpClient）
    builder.Services.AddHttpClient<NIAdminV1Service>(client =>
    {
        var baseUrl = builder.Configuration.GetValue<string>("NIAdminV1") ?? "https://localhost:7320";
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(60);
    });

    // NIBankECheckTokenRefreshHostedService - proactively refreshes the shared NIBankECheck token pair for
    // the lifetime of this server process (see that class's own remarks for why it replaces the old
    // page-scoped loop on /refreshex). Uses its own two NAMED HttpClients rather than the typed-client
    // pattern used above: AddHostedService<T>() registers T as a singleton, and mixing that with
    // AddHttpClient<T>()'s own (transient) registration for the same T is not a supported combination.
    builder.Services.AddHttpClient(NIBankECheckTokenRefreshHostedService.NIBankECheckHttpClientName, client =>
    {
        var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddHttpClient(NIBankECheckTokenRefreshHostedService.NIAdminV1HttpClientName, client =>
    {
        client.BaseAddress = new Uri(new MySetting().ApiUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddHostedService<NIBankECheckTokenRefreshHostedService>();

    // Reactive-on-401 (must-have, per explicit requirement): a shared DelegatingHandler per token domain,
    // wired onto every typed HttpClient below that targets NIBankECheck or NIECheck. See
    // ReactiveAuthRefreshHandlers.cs for the full design/rationale. Each handler needs its own plain,
    // undecorated named HttpClient to call that server's own RefreshToken endpoint with - reusing one of the
    // decorated typed clients here would re-enter the same handler.
    builder.Services.AddHttpClient(NIBankECheckAuthRefreshHandler.RefreshHttpClientNameConst, client =>
    {
        var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddHttpClient(NIECheckAuthRefreshHandler.RefreshHttpClientNameConst, client =>
    {
        var baseUrl = builder.Configuration.GetValue<string>("NIECheck") ?? "https://localhost:7321";
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
    builder.Services.AddTransient<NIBankECheckAuthRefreshHandler>();
    builder.Services.AddTransient<NIECheckAuthRefreshHandler>();

    builder.Services.AddHttpClient<BankCredentialService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<CheckAccountInfoService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<CheckQueryOutService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60); // Longer timeout for queries
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<CheckQueryInGoingService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<CheckQueryOutGoingService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7320";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<CheckQueryIssueService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIECheck") ?? "https://localhost:7321";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIECheckAuthRefreshHandler>();

// CheckFeelQueryService: FEEL-expression query page against CheckDBExsController.QueryCheckFeel (same NIECheck host).
builder.Services.AddHttpClient<CheckFeelQueryService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIECheck") ?? "https://localhost:7321";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIECheckAuthRefreshHandler>();

builder.Services.AddHttpClient<BankInfoService>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIBankECheck") ?? "https://localhost:7321";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();


builder.Services.AddHttpClient<BankCredentialServiceCenter>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIECheck") ?? "https://localhost:7321";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIECheckAuthRefreshHandler>();


builder.Services.AddHttpClient<BankInfoServiceCenter>(client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("NIECheck") ?? "https://localhost:7321";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.Timeout = TimeSpan.FromSeconds(60);
}).AddHttpMessageHandler<NIECheckAuthRefreshHandler>();

// 註冊 Typed HttpClient
builder.Services.AddHttpClient<GenericFormService>(client =>
{
    var baseAddress = configuration["NIBankECheck"];
    if (!string.IsNullOrEmpty(baseAddress))
    {
        client.BaseAddress = new Uri(baseAddress);
    }
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<NIBankECheckAuthRefreshHandler>();

    // 註冊 NIAdminV1Service
    //builder.Services.AddHttpClient<NIAdminV1Service>(client =>
    //{
    //    var baseAddress = configuration["NIAdminV1"];
    //    if (!string.IsNullOrEmpty(baseAddress))
    //    {
    //        client.BaseAddress = new Uri(baseAddress);
    //    }
    //    client.Timeout = TimeSpan.FromSeconds(30);
    //});

    // 註冊 Typed HttpClient
    builder.Services.AddHttpClient<TwFidoService>(client =>
{
    var baseAddress = configuration["TwFidoServic"];
    if (!string.IsNullOrEmpty(baseAddress))
    {
        client.BaseAddress = new Uri(baseAddress);
    }
    client.Timeout = TimeSpan.FromSeconds(30);
});


//Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromSeconds(1200);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
}
);
builder.Services.AddScoped<ProtectedSessionStorage>(); //20250305_博士
builder.Services.AddScoped<NavigationService>(); //20250305_博士

//builder.Services.AddAutoMapper(typeof(NIECheckCommon.Common.AutoMapperProfile));

// 方法一：指定 Profile 類別（推薦）
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<NIECheckCommon.Common.AutoMapperProfile>();
});

//builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    // define the list of cultures your app will support
    var supportedCultures = new List<CultureInfo>()
            {
                new CultureInfo("en-US"),
                new CultureInfo("de-DE"),
                new CultureInfo("bg-BG"),
                new CultureInfo("zh-TW"),
                new CultureInfo("zh-CN"),
            };

    // set the default culture
    options.DefaultRequestCulture = new RequestCulture("zh-TW");

    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

// Register Telerik localization service
// register a custom localizer for the Telerik components, after registering the Telerik services
builder.Services.AddSingleton<ITelerikStringLocalizer, SampleResxLocalizer>();

    //OIDC challenge + converge into existing session
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = "AdfsOidc";
    })
    .AddCookie(options =>
    {
        // short-lived scaffolding cookie - only carries the OIDC round-trip; the app's real
        // session state stays BlazorAppContext in ProtectedSessionStorage, same as password login
        options.Cookie.Name = "BlazorAdminV3.SsoHandoff";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddOpenIdConnect("AdfsOidc", options =>
    {
        options.Authority = builder.Configuration["Adfs:Authority"];
        options.ClientId = builder.Configuration["Adfs:ClientId"];
        options.ClientSecret = builder.Configuration["Adfs:ClientSecret"];
        options.ResponseType = "code";
        options.SaveTokens = true;              // so we can read back the id_token after the redirect
        options.CallbackPath = "/signin-adfs";   // must match the AD FS Application Group's redirect URI
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
    });
    //


    var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

//app.UseRequestLocalization(new RequestLocalizationOptions
//{
//    DefaultRequestCulture = new RequestCulture("zh-TW"),
//    SupportedCultures = new List<CultureInfo> { new CultureInfo("zh-TW") },
//    SupportedUICultures = new List<CultureInfo> { new CultureInfo("zh-TW") }
//});


#region http 
// 註冊沒有 DB 的簡單 service（使用 BaseAddress）
//builder.Services.AddHttpClient<SignedDataService>(client =>
//{
//    client.BaseAddress = new Uri("https://your-api-host/"); // 若使用相對路徑，設定 BaseAddress
//    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
//});

// 註冊有 DB 的 service（Typed client，自動注入 Identity_DbContext）
//builder.Services.AddHttpClient<SignedDataServiceWithDb>(client =>
//{
//    client.BaseAddress = new Uri("https://your-api-host/"); // 可留空，若使用 full URL 可忽略
//    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
//});

//builder.Services.AddAutoMapper(typeof(NIECheckCommon.Common.AutoMapperProfile).Assembly);

#endregion http

#region Localization

//app.UseRequestLocalization(app.Services.GetService<IOptions<RequestLocalizationOptions>>().Value);

// 🔹 Add Localization Middleware
var supportedCultures = new[]
{
     new CultureInfo("en-US"),
                new CultureInfo("de-DE"),
                new CultureInfo("bg-BG"),
                new CultureInfo("zh-TW"),
                new CultureInfo("zh-CN"),
};

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("zh-TW"), // Change default if needed
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

app.UseRequestLocalization(localizationOptions);

#endregion

app.UseHttpsRedirection();

//To enable static files from a package, make sure this is present.
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/login/adfs", () => Results.Challenge(
        new AuthenticationProperties { RedirectUri = "/login/adfs/complete" },
        new[] { "AdfsOidc" }));

app.UseAntiforgery();

app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();



app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "程式啟動失敗");
    throw;
}
finally
{
    LogManager.Shutdown();
}