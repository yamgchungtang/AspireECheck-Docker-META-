extern alias twPDF;
/*! \mainpage BorderCollie 邊牧身份驗證權限管理及審核軌跡系統

	BorderCollie被設計為 Web API 伺服器。 API 遵循 OpenAPI 標準。 其特點：
    \par
    (1) 認證
         1.支持jwt令牌。 每次成功登入都會傳回一個 jwt 令牌，必須將其新增至後續 HTTP 請求的「Authorize」標頭中。
         2.密碼約束包括：
             「密碼限制」：{
                 "RequiredLength"：“8”，
                 "RequiredUniqueChars"”：“1”，
                 "RequireNonAlphanumeric": "true",
                 "RequireLowercase": "false",
                 "RequireUppercase": "true",
                 "RequireDigit”：“true”
               },
          3. 使用者名稱限制包括
             「使用者名稱限制」：{
                 "RequireUniqueEmail": "false",
                 "AllowedCharacters：“abcdefghijklmnopqrstuvwxyz”
               },
          4. 帳戶鎖定限制包括
             「帳戶鎖定」：{
                 "AllowedForNewUsers": "true",
                 "預設鎖定時間跨度": "10",
                 “最大失敗訪問嘗試次數”：“5」，

                 "NIMaxIdleDaysAllowed": "120", // "0" 表示無限
                 "NIDoubleLoginAllowed": "false",
                 "NIJWTContainRoles": "true",
                 "NIJWTContainClaims": "NoNI", // 全部、無、NI、NoNI
                 "NIRepeatPasswordAllowed”：“false”
               }
        6. 這些約束可以在appsettins.json檔案中配置
    \par
    （二）授權
         1. 支援基於角色的授權和基於聲明的授權。
         2. 支援基於角色的url路徑約束，例如：
             「新增角色」：{
                 "uu": "super", // 新增 "uu" 角色需要主體具有 "super" 角色。
                 “用戶”：“uu”
               },

               「刪除角色」：{
                 “uu”：“超級”，
                 “用戶”：“uu”
               },

               「ReqPath角色」：{
                 "/Api/Account/RemoveUserClaim": "uu",
                 "/Api/Account/AddUser": "uu",
                 "/Api/Account/Add*": "uu",
                 “/API/登入/登入”：“”
               }
    \par
    (3) 審計追踪
         1. 提供 {Trace} 控制器操作過濾器以向該操作新增審核追蹤。
         2. 在操作中，任意數量的 URLParam，即 標籤值對，可以加入路徑。
	
*/

#region using at the template
using AutoMapper;
using MicroElements.Swashbuckle.FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
//using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.MicrosoftExtensions;
using Newtonsoft.Json;
using NIAdminV1.Common;
using NIBankECheck.Common;
using NIBankECheck.Controllers;
using NIBankECheck.Filters;
using NIBankECheck.MyHub;
using NIBankECheck.Services;
using NIECheck;
using NIECheckCommon.Common;
using NIECheckCommon.Data;
using NIECheckCommon.Pdf;
using NIECheckCommon.Models;
using NIECheckCommon.Services;
using NIGateV3._1.Common;
//using NIGateV3._1.Common.Spire.pdf;
using NIGateV3._1.Identity;
using NLog.Web;
using Quartz;
//using Spire.Pdf.License;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.Filters;
using System.Configuration;
using System.Reflection;
using System.Text;
//using System.Text.Json;
using System.Text.Json.Serialization;
using YTBUserInfo;
using NIECheck.Services;
using twPDF::twService;
#endregion using at the template

#region Add additional using in this region
#endregion Add additional using in this region

namespace NIGateV3._1
{
    /// <summary>
    /// 
    /// </summary>
    public class Program
    {
        //public static void Main(string[] args)
        public static async Task Main(string[] args)
        {
            //LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");

            var connectionIn = LoadDBString.LoadDBConection("YTDB_Connection");
            var connectionOut = LoadDBString.LoadDBConection("YTDB_ConnectionOut");
            var connectionFlow = LoadDBString.LoadDBConection("YTDB_ConnectionFlow");

            MySetting mySetting = new();

            //var builder1 = WebApplication.CreateBuilder(args);
            //var app1 = builder1.Build();
            //app1.UseMiddleware<JwtMiddleware>();
            //app1.Run();

            var builder = WebApplication.CreateBuilder(args);

            

            //builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
            //    options.UseSqlServer(connectionIn, sqlServerOptionsAction: sqlOptions =>
            //    {
            //        sqlOptions.EnableRetryOnFailure(
            //            maxRetryCount: 5,
            //            maxRetryDelay: TimeSpan.FromSeconds(30),
            //            errorNumbersToAdd: null);
            //        sqlOptions.CommandTimeout(60);
            //    }));

            //builder.Services.AddDbContextFactory<Identity_DbContextOut>(options =>
            //   options.UseSqlServer(connectionOut, sqlServerOptionsAction: sqlOptions =>
            //   {
            //       sqlOptions.EnableRetryOnFailure(
            //           maxRetryCount: 5,
            //           maxRetryDelay: TimeSpan.FromSeconds(30),
            //           errorNumbersToAdd: null);
            //       sqlOptions.CommandTimeout(60);
            //   }));

            //builder.Services.AddDbContext<Identity_DbContext>(options =>
            //    options.UseSqlServer(connectionIn, sqlServerOptionsAction: sqlOptions =>
            //    {
            //        sqlOptions.EnableRetryOnFailure(
            //            maxRetryCount: 5,
            //            maxRetryDelay: TimeSpan.FromSeconds(30),
            //            errorNumbersToAdd: null);
            //        sqlOptions.CommandTimeout(60);
            //    }));

            //builder.Services.AddDbContext<Identity_DbContextOut>(options =>
            //   options.UseSqlServer(connectionOut, sqlServerOptionsAction: sqlOptions =>
            //   {
            //       sqlOptions.EnableRetryOnFailure(
            //           maxRetryCount: 5,
            //           maxRetryDelay: TimeSpan.FromSeconds(30),
            //           errorNumbersToAdd: null);
            //       sqlOptions.CommandTimeout(60);
            //   }));

            // ✅ Factory 註冊（用於 AddRoot、背景任務、手動管理生命週期）
            //builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
            //    options.UseSqlServer(connectionIn, sqlServerOptionsAction: sqlOptions =>
            //    {
            //        sqlOptions.EnableRetryOnFailure(
            //            maxRetryCount: 5,
            //            maxRetryDelay: TimeSpan.FromSeconds(30),
            //            errorNumbersToAdd: null);
            //        sqlOptions.CommandTimeout(60);
            //    }));

            //builder.Services.AddDbContextFactory<Identity_DbContextOut>(options =>
            //   options.UseSqlServer(connectionOut, sqlServerOptionsAction: sqlOptions =>
            //   {
            //       sqlOptions.EnableRetryOnFailure(
            //           maxRetryCount: 5,
            //           maxRetryDelay: TimeSpan.FromSeconds(30),
            //           errorNumbersToAdd: null);
            //       sqlOptions.CommandTimeout(60);
            //   }));


            // DIAGNOSTIC (dev-only): the database is compatibility level 120 (SQL Server 2014), which
            // predates the detailed "String or binary data would be truncated in table 'X', column 'Y'.
            // Truncated value: 'Z'." message SQL Server started giving at compatibility level 150+ - so a
            // truncation error here only ever surfaces as the old, columnless "字串或二進位資料會被截斷"
            // regardless of how many DataAnnotations-driven EntityStringLengthClamp.ClampStringLengths
            // call sites already guard against it (a field can only be clamped if it actually carries a
            // [StringLength]/[MaxLength] attribute to reflect on). EnableSensitiveDataLogging() makes EF
            // Core log the actual parameterized SQL text WITH parameter values (via the existing NLog
            // sinks already used to cross-reference requests/responses elsewhere in this codebase) right
            // before it executes - so the very next truncation failure will have its real INSERT/UPDATE
            // statement, with every parameter's actual value, sitting in the debug log immediately above
            // the exception. That turns "which field, and how long is the value" from a guess into a
            // direct read. Gated to Development so parameter values (which can include signed payloads,
            // account numbers, etc.) never get logged outside a dev/test run.
            var enableEfSensitiveLogging = builder.Environment.IsDevelopment();

            builder.Services.AddDbContext<Identity_DbContext>(options =>
            {
                options.UseSqlServer(connectionIn, sqlServerOptionsAction: sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sqlOptions.CommandTimeout(60);
                });
                if (enableEfSensitiveLogging) options.EnableSensitiveDataLogging();
            }, ServiceLifetime.Scoped);

            // SeqNoGenerator needs its own, fully isolated Identity_DbContext instance - see the matching
            // comment in NIECheck's Program.cs for why (sharing the scoped context let unrelated save
            // failures elsewhere in the request's unit of work masquerade as seqNo-generation failures).
            // Registered as Scoped, not the AddDbContextFactory default of Singleton: AddDbContext above
            // already registers DbContextOptions<Identity_DbContext> as Scoped (via TryAdd, the factory's
            // own options registration is a no-op), so a Singleton factory would end up depending on that
            // Scoped options instance - which ASP.NET Core's DI validator rejects at startup. A Scoped
            // factory still hands out a brand-new, independent DbContext on every CreateDbContext() call.
            builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
            {
                options.UseSqlServer(connectionIn, sqlServerOptionsAction: sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sqlOptions.CommandTimeout(60);
                });
                if (enableEfSensitiveLogging) options.EnableSensitiveDataLogging();
            }, ServiceLifetime.Scoped);

            builder.Services.AddDbContext<Identity_DbContextOut>(options =>
            {
                options.UseSqlServer(connectionOut, sqlServerOptionsAction: sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sqlOptions.CommandTimeout(60);
                });
                if (enableEfSensitiveLogging) options.EnableSensitiveDataLogging();
            }, ServiceLifetime.Scoped);

            builder.Services.AddDbContext<Identity_DbContextFlow>(options =>
            {
                options.UseSqlServer(connectionFlow, sqlServerOptionsAction: sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sqlOptions.CommandTimeout(60);
                });
                if (enableEfSensitiveLogging) options.EnableSensitiveDataLogging();
            }, ServiceLifetime.Scoped);

            #region DI of cinfigurtion 20230614
            var config = builder.Configuration;
            builder.Services.AddSingleton<IConfiguration>(config);
            #endregion  DI of cinfigurtion
            //var str = builder.Configuration.GetConnectionString("Identity_Connection");
            //builder.Services.AddDbContext<Identity_DbContext>(options =>
            //  options.UseSqlServer());
            //builder.Services.AddDbContext<Identity_DbContextOut>(options =>
            //  options.UseSqlServer());

            //builder.Services.AddDbContext<Identity_DbContext>(options =>
            //    options.UseSqlServer(config.GetConnectionString("YTDB_Connection")));
            //builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
            //options.UseSqlServer(config.GetConnectionString("YTDB_Connection")));

            //builder.Services.AddDbContextFactory<Identity_DbContextOut>(options =>
            //options.UseSqlServer(config.GetConnectionString("YTDB_ConnectionOut")));

            //// 若有第二個 DbContextOut，亦同樣註冊（範例）
            //builder.Services.AddDbContextFactory<Identity_DbContextOut>(options =>
            //    options.UseSqlServer(config.GetConnectionString("YTDB_ConnectionOut")));

            //builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
            // options.UseSqlServer(config.GetConnectionString("YTDB_Connection")));
            //builder.Services.AddDbContext<Identity_DbContext>(options =>
            //    options.UseSqlServer(config.GetConnectionString("YTDB_Connection")));

            //builder.Services.AddDbContextFactory<Identity_DbContextOut>(options =>
            // options.UseSqlServer(config.GetConnectionString("YTDB_ConnectionOut")));

            //builder.Services.AddDbContext<Identity_DbContextOut>(options =>
            //    options.UseSqlServer(config.GetConnectionString("YTDB_ConnectionOut")));

            builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                var config = sp.GetRequiredService<IConfiguration>();

                // 嘗試多個常見配置路徑（優先順序視需要可調）
                var redisConnection = config.GetConnectionString("cache")
                                     ?? config["ConnectionStrings:cache"]
                                     ?? config["RedisConnection"]
                                     ?? config["RedisIP"]
                                     ?? config["Redis:Configuration"];

                if (string.IsNullOrWhiteSpace(redisConnection))
                {
                    throw new InvalidOperationException("Redis connection string not found. Configure one of: ConnectionStrings:cache, RedisConnection, RedisIP in appsettings.json or user secrets.");
                }

                // 解析並連線（允許管理命令，可視情況移除 AllowAdmin）
                var options = StackExchange.Redis.ConfigurationOptions.Parse(redisConnection, true);
                options.AllowAdmin = true;
                return ConnectionMultiplexer.Connect(options);
            });

            //builder.Services.AddScoped<DisableModelStateValidationFilter>();
            // 集中處理模型驗證失敗：不再逐一 Controller 手動檢查 ModelState.IsValid（先前每個 Action
            // 各自複製一份幾乎相同、且對「型別繫結失敗」訊息處理不完整的邏輯，容易遺漏或不一致）。
            // 改為保留 ASP.NET Core 內建的自動驗證短路機制（SuppressModelStateInvalidFilter = false，
            // 即 [ApiController] 預設行為：驗證失敗時，Action 方法本體完全不會執行），並透過
            // InvalidModelStateResponseFactory 統一產生符合本專案 OpenAPI 規格之回應信封
            // （sourceID／destID／bizDate／rCode／rCodeDesc），取代框架預設的 ValidationProblemDetails
            // 格式，同時修正「型別轉換錯誤時 ErrorMessage 為空字串」的已知問題（fallback 至
            // Exception.Message）。
            builder.Services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = false;
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errorDetails = context.ModelState
                        .Where(kvp => kvp.Value != null && kvp.Value.Errors.Count > 0)
                        .SelectMany(kvp => kvp.Value.Errors.Select(e =>
                        {
                            // ModelError.ErrorMessage 對「型別繫結失敗」（例如 JSON 字串塞進 int 欄位、
                            // 日期格式不符）常常是空字串，真正訊息在 Exception.Message；
                            // DataAnnotations 驗證錯誤（[Required]、[StringLength] 等）則 ErrorMessage
                            // 本身就有清楚說明，優先使用。
                            var message = !string.IsNullOrWhiteSpace(e.ErrorMessage)
                                ? e.ErrorMessage
                                : (e.Exception?.Message ?? "格式不符或無法繫結（未提供詳細訊息）");
                            var field = string.IsNullOrEmpty(kvp.Key) ? "(root)" : kvp.Key;
                            return $"[{field}] {message}";
                        }))
                        .ToList();

                    try
                    {
                        NLog.LogManager.GetCurrentClassLogger().Warn(
                            "{0} 資料驗證失敗，共 {1} 項：{2}",
                            context.ActionDescriptor?.DisplayName ?? "(unknown action)",
                            errorDetails.Count,
                            string.Join(" | ", errorDetails));
                    }
                    catch { /* 記錄失敗不應影響回應 */ }

                    var response = new
                    {
                        sourceID = "0000000",
                        destID = "0000000",
                        bizDate = DateTimeOffset.Now.ToString("yyyyMMdd"),
                        rCode = "0400",
                        rCodeDesc = $"資料驗證失敗（共 {errorDetails.Count} 項）: {string.Join(" | ", errorDetails)}"
                    };

                    return new BadRequestObjectResult(response);
                };
            });

           
            builder.Services.AddSingleton<BranchDataService>();

            builder.Services.AddScoped<CheckStatusMonitorService>();
            builder.Services.AddScoped<NIBankECheck.Common.PendingConfirmationScheduler>();
            builder.Services.AddScoped<NIBankECheck.Common.EcCommonDataImportService>();
            builder.Services.AddScoped<InGoingController>();

            builder.Services.AddScoped<InCheckInfoDBsController>();
            builder.Services.AddScoped<OutCheckInfoDBsController>();
            builder.Services.AddScoped<OutCheckDBExsController>();
            builder.Services.AddScoped<InCheckDBExsController>();
           
            builder.Services.AddScoped<IPayeeService, PayeeService>();
            builder.Services.AddScoped<IRedisHelper, RedisHelper>();

            builder.Services.AddScoped<INIPDFHelper, NIPDFHelper>();

            builder.Services.AddScoped<ILoginService, LoginService>();
            builder.Services.AddScoped<IAccountService, AccountService>();

            //builder.Services.AddScoped<ISpireService, SpireService>();



            // 若你也有需要直接注入 scoped DbContext（Controller 或 scoped 服务），可同時保留：
            //builder.Services.AddDbContext<Identity_DbContext>(options =>
            // options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));
            builder.Services.AddScoped<INIDictionaryServiceeEx, NIDictionaryServiceEx>();
            builder.Services.AddScoped<INIDictionaryService, NIDictionaryService>();
            builder.Services.AddSingleton<IYTBConfig, YTBConfig>();

            builder.Services.AddHttpContextAccessor();

            builder.Services.AddIdentity<Custom_IdentityUser, IdentityRole>()
           .AddEntityFrameworkStores<Identity_DbContext>()
           .AddDefaultTokenProviders();

            // builder.Services.AddIdentity<>() just above already called AddAuthentication(IdentityConstants.
            // ApplicationScheme) internally, which sets AuthenticationOptions.DefaultScheme to Identity's own
            // cookie scheme ("Identity.Application"). This second AddAuthentication(...) call only overrides
            // DefaultAuthenticateScheme below (to JwtBearer) - DefaultChallengeScheme is left unset, so it was
            // silently falling back to that cookie DefaultScheme. Result: every bare [Authorize] action
            // authenticates fine against a valid JWT, but the moment authentication FAILS (missing/expired/
            // invalid access token), ASP.NET Core challenges using the COOKIE scheme instead of JwtBearer -
            // which redirects to "/Account/Login?ReturnUrl=..." (forced to a bare HTTP 401 for API-style
            // requests, but still carrying that Location header) and never runs JwtBearerEvents.OnChallenge
            // below. That is why affected calls got a bare, bodyless 401 with no {errorCode,message} envelope
            // no matter what the client's token-refresh/self-heal logic tried - the JWT challenge handler that
            // writes that envelope was never invoked in the first place. Nothing in this project actually
            // relies on cookie-scheme authorization (no Razor Views; AddIdentity/SignInManager here are only
            // used for password verification before issuing a JWT), so it's safe to pin every default scheme
            // to JwtBearer explicitly.
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,

                    ValidAudience = builder.Configuration["JWT:ValidAudience"],
                    ValidIssuer = builder.Configuration["JWT:ValidIssuer"],
                    // ✅ 修正 Null 警告
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(builder.Configuration["JWT:Secret"]
                            ?? throw new InvalidOperationException("JWT:Secret configuration is missing")))
                };

                // Makes a 401 tell the caller WHY, specifically whether the access token is simply expired
                // (the caller should call RefreshToken) versus missing/malformed/bad-signature (refreshing an
                // invalid token is pointless - the caller needs to log in again via LoginEx). Without this,
                // every [Authorize]-protected action just returns a bare 401 with no body, so a client can't
                // tell those two cases apart short of guessing - which is exactly what ApiTestClient's and
                // BlazorAdminV3's "refresh on 401" logic need to know before deciding what to do next.
                options.Events = new JwtBearerEvents
                {
                    // Fires when token validation itself throws (e.g. SecurityTokenExpiredException for an
                    // expired token, SecurityTokenInvalidSignatureException for a bad/forged one). Stashed on
                    // HttpContext.Items as a fallback for OnChallenge below, in case AuthenticateFailure isn't
                    // populated on every code path.
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception is SecurityTokenExpiredException)
                        {
                            context.HttpContext.Items["NIBankECheck.JwtTokenExpired"] = true;
                        }
                        return Task.CompletedTask;
                    },

                    // Fires when the request is ultimately rejected as unauthenticated/unauthorized and the
                    // framework is about to write the 401 - this is the one that actually controls the
                    // response body, unlike OnAuthenticationFailed above.
                    OnChallenge = context =>
                    {
                        // Suppress the framework's own empty 401 response; we're writing our own instead.
                        context.HandleResponse();

                        var isExpired = context.AuthenticateFailure is SecurityTokenExpiredException
                            || (context.HttpContext.Items.TryGetValue("NIBankECheck.JwtTokenExpired", out var flag) && flag is true);

                        // Reuses this API's existing errorCode/message envelope shape (NIGateV3._1.
                        // OutputModels.Result_Model - the same one LoginController's own actions return) so
                        // existing clients that already check response.errorCode/.message keep working
                        // uniformly, success or failure. errorCode here is deliberately non-numeric (unlike
                        // LoginController's business-rule codes such as "4"/"6") since this is an
                        // authentication-middleware-level response shared by every [Authorize]-protected
                        // action, not any one controller action's own numbered error list.
                        var result = new NIGateV3._1.OutputModels.Result_Model
                        {
                            errorCode = isExpired ? "TOKEN_EXPIRED" : "TOKEN_INVALID",
                            message = isExpired
                                ? "存取權杖已過期，請使用 RefreshToken 換發新權杖。"
                                : "未授權：存取權杖缺失或無效，請重新登入。",
                        };

                        context.Response.StatusCode = 401;
                        context.Response.ContentType = "application/json; charset=utf-8";
                        // RFC 6750-style header too, for any caller that inspects WWW-Authenticate instead of
                        // (or in addition to) the JSON body.
                        context.Response.Headers["WWW-Authenticate"] = isExpired
                            ? "Bearer error=\"invalid_token\", error_description=\"The token expired\""
                            : "Bearer error=\"invalid_token\", error_description=\"The token is missing or invalid\"";

                        return context.Response.WriteAsync(JsonConvert.SerializeObject(result));
                    },
                };
            });
            //builder.Services.AddControllers();

            //// this is to avoid looping in Json serralization
            //builder.Services.AddControllers().AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve);
            //// choose onr, we use NewtonsoftJson
            builder.Services.AddControllers()
                //.AddJsonOptions(opts =>
                //{
                //    opts.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve;
                //    opts.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
                //})
                .AddNewtonsoftJson(opts =>
                {
                    opts.SerializerSettings.NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore;
                    opts.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
                    // 其他 Newtonsoft 設定可放這裡
                });

            builder.Services.AddSwaggerGenNewtonsoftSupport(); // 需安裝 Swashbuckle.AspNetCore.Newtonsoft
            //Session related
            builder.Services.AddControllers().AddSessionStateTempDataProvider();
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                //options.Cookie.Name = ".AdventureWorks.Session";
                options.IdleTimeout = TimeSpan.FromSeconds(1200);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });
            //Session related end



            builder.Services.Configure<IdentityOptions>(opts =>
            {
                var v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequiredLength").Value;
                opts.Password.RequiredLength = int.Parse(v ?? "8");//8;
                v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequiredUniqueChars").Value;
                if (v != null) opts.Password.RequiredUniqueChars = int.Parse(v ?? "");//1;
                v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequireNonAlphanumeric").Value;
                opts.Password.RequireNonAlphanumeric = v == "true";// ? true : false;//true;

                v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequireLowercase").Value;
                opts.Password.RequireLowercase = v == "true";//? true : false;//true;//false;
                v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequireUppercase").Value;
                opts.Password.RequireUppercase = v == "true";// ? true : false;
                v = mySetting.MapPasswordConstraints?.First(e => e.Key == "RequireDigit").Value;
                opts.Password.RequireDigit = v == "true"; // ? true : false;

                //opts.SignIn.RequireConfirmedEmail = true;

                v = mySetting.MapAccountLockout?.First(e => e.Key == "AllowedForNewUsers").Value;
                opts.Lockout.AllowedForNewUsers = v == "true"; //; true;
                v = mySetting.MapAccountLockout?.First(e => e.Key == "DefaultLockoutTimeSpan").Value;
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(int.Parse(v ?? "10"));  // TimeSpan.FromMinutes(10);
                v = mySetting.MapAccountLockout?.First(e => e.Key == "MaxFailedAccessAttempts").Value;
                opts.Lockout.MaxFailedAccessAttempts = int.Parse(v ?? "5");

                v = mySetting.MapUsernameConstraints?.First(e => e.Key == "RequireUniqueEmail").Value;
                opts.User.RequireUniqueEmail = v == "true";
                v = mySetting.MapUsernameConstraints?.First(e => e.Key == "AllowedCharacters").Value;
                opts.User.AllowedUserNameCharacters = v ?? "";
            });


            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            //builder.Services.AddSwaggerGen();

            //builder.Services.AddSwaggerGen(c =>
            //{
            //    c.SwaggerDoc("v1", new OpenApiInfo
            //    {
            //        Version = "Rev 1.0",
            //        Title = "NIBankECheck API",
            //        Description = "NIBankECheck 銀行終端，包括身份驗證，權限管理，審核軌跡，簽發支票管理，兌現支票管理 20251104"
            //    });
            //    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            //    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            //    c.IncludeXmlComments(xmlPath);

            //    c.OperationFilter<AppendAuthorizeToSummaryOperationFilter>();  // 20230327
            //    c.OperationFilter<SecurityRequirementsOperationFilter>(true, "Bearer");
            //    //c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            //    //{
            //    //    Description = "Standard Authorization header using the Bearer scheme (JWT). Example: \"bearer {token}\"",
            //    //    Name = "Authorization",
            //    //    In = ParameterLocation.Header,
            //    //    Type = SecuritySchemeType.ApiKey,
            //    //    Scheme = "Bearer"
            //    //});
            //    c.ExampleFilters();

            //    c.AddSecurityDefinition("Bearer",
            //    new OpenApiSecurityScheme
            //    {
            //        Name = "Authorization",
            //        Type = SecuritySchemeType.ApiKey,
            //        Scheme = "Bearer",
            //        BearerFormat = "JWT",
            //        In = ParameterLocation.Header,
            //        Description = "JWT Authorization"
            //    });

            //    c.AddSecurityRequirement(
            //    new OpenApiSecurityRequirement
            //    {
            //        {
            //            new OpenApiSecurityScheme
            //            {
            //                Reference = new OpenApiReference
            //                {
            //                    Type = ReferenceType.SecurityScheme,
            //                    Id = "Bearer"
            //                }
            //            },
            //            new string[] {}
            //        }
            //    });

            //});
            // Replace the existing AddSwaggerGen(...) block with this (keeps your security & example filters)
            //builder.Services.AddSwaggerGen(c =>
            //{
            //    c.CustomSchemaIds(type =>
            //                    type.FullName!.Replace("+", "_"));

            //    c.SwaggerDoc("v1", new OpenApiInfo
            //    {
            //        Version = "Rev 1.0",
            //        Title = "銀行電子支票平台 NIBankECheck API",
            //        Description = "NIBankECheck 銀行電子支票平台，包括身份驗證，權限管理，審核軌跡，簽發支票管理，兌現支票管理，網路介接架構，等等 20251104.. (開啟UI https://editor.swagger.io/)"
            //    });

            //    var basePath = AppContext.BaseDirectory;

            //    // API project XML (this assembly)
            //    var apiXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            //    var apiXmlPath = Path.Combine(basePath, apiXml);
            //    if (File.Exists(apiXmlPath))
            //    {
            //        c.IncludeXmlComments(apiXmlPath, includeControllerXmlComments: true);
            //    }
            //    // If you have shared libraries with XML docs (e.g. NIECheckCommon), include them too
            //    var sharedXml = Path.Combine(AppContext.BaseDirectory, "NIECheckCommon.xml");
            //    if (File.Exists(sharedXml))
            //    {
            //        c.IncludeXmlComments(sharedXml, includeControllerXmlComments: true);
            //    }

            //    //var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            //    //var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            //    //c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

            //    // Shared model project XML (NIECheckCommon)
            //    // 使用一個型別來取得共用專案的組件
            //    var commonAssembly = typeof(NIECheckCommon.Models.SignedData).Assembly;
            //    var commonXml = $"{commonAssembly.GetName().Name}.xml";
            //    var commonXmlPath = Path.Combine(basePath, commonXml);
            //    if (File.Exists(commonXmlPath))
            //    {
            //        c.IncludeXmlComments(commonXmlPath);
            //    }

            //    c.OperationFilter<AppendAuthorizeToSummaryOperationFilter>();  // 20230327
            //    c.OperationFilter<SecurityRequirementsOperationFilter>(true, "Bearer");
            //    c.ExampleFilters();

            //    // ✅ 使用 SecuritySchemeType / ParameterLocation（Microsoft.OpenApi v2.x 正確名稱）
            //    c.AddSecurityDefinition("Bearer",
            //        new OpenApiSecurityScheme
            //        {
            //            Name = "Authorization",
            //            Type = SecuritySchemeType.ApiKey,      // ✅ 原名，來自 using Microsoft.OpenApi
            //            Scheme = "Bearer",
            //            BearerFormat = "JWT",
            //            In = ParameterLocation.Header,          // ✅ 原名，來自 using Microsoft.OpenApi
            //            Description = "JWT Authorization"
            //        });

            //    c.TagActionsBy(api => new[] { api.ActionDescriptor.RouteValues["controller"] });
            //    c.OrderActionsBy(apiDesc => apiDesc.ActionDescriptor.RouteValues["controller"] + ":" + apiDesc.RelativePath);

            //    // ✅ OpenApiReference 在 v2.x 被移除，AddSecurityRequirement 整段刪除
            //    // SecurityRequirementsOperationFilter 已處理 per-operation 安全需求
            //    // ✅ 添加這個操作過濾器以修復 .Example 只讀屬性問題
            //    //c.OperationFilter<ExampleOperationFilter>();
            //    // ✅ 加入這行：忽略沒有 HTTP 動詞的 action，避免 SwaggerGeneratorException
            //    c.DocInclusionPredicate((docName, apiDesc) =>
            //        apiDesc.HttpMethod != null);


            //    // ✅ 修復：用完整型別名稱（含命名空間）作為 schemaId，避免同名衝突
            //    c.CustomSchemaIds(type =>
            //    {
            //        // 使用完整命名空間 + 類別名稱，確保唯一
            //        return type.FullName!
            //            .Replace("+", ".")          // 處理巢狀類別
            //            .Replace("`1", "")          // 處理泛型 T1
            //            .Replace("`2", "");         // 處理泛型 T2
            //    });

            //});
            builder.Services.AddSwaggerGen(c =>
            {
                c.CustomSchemaIds(type =>
                                type.FullName!.Replace("+", "_"));

                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Version = "Rev 1.0",
                    Title = "銀行電子支票平台 NIBankECheck API",
                    Description = "NIBankECheck 銀行電子支票平台，包括身份驗證，權限管理，審核軌跡，簽發支票管理，兌現支票管理，網路介接架構，等等 20251104.. (開啟UI https://editor.swagger.io/)"
                });

                var basePath = AppContext.BaseDirectory;

                // API project XML (this assembly)
                var apiXml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var apiXmlPath = Path.Combine(basePath, apiXml);
                if (File.Exists(apiXmlPath))
                {
                    c.IncludeXmlComments(apiXmlPath, includeControllerXmlComments: true);
                }
                // If you have shared libraries with XML docs (e.g. NIECheckCommon), include them too
                var sharedXml = Path.Combine(AppContext.BaseDirectory, "NIECheckCommon.xml");
                if (File.Exists(sharedXml))
                {
                    c.IncludeXmlComments(sharedXml, includeControllerXmlComments: true);
                }

                //var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                //var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                //c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

                // Shared model project XML (NIECheckCommon)
                // 使用一個型別來取得共用專案的組件
                var commonAssembly = typeof(NIECheckCommon.Models.SignedData).Assembly;
                var commonXml = $"{commonAssembly.GetName().Name}.xml";
                var commonXmlPath = Path.Combine(basePath, commonXml);
                if (File.Exists(commonXmlPath))
                {
                    c.IncludeXmlComments(commonXmlPath);
                }

                c.OperationFilter<AppendAuthorizeToSummaryOperationFilter>();  // 20230327
                c.OperationFilter<SecurityRequirementsOperationFilter>(true, "Bearer");
                c.ExampleFilters();

                // ✅ 使用 SecuritySchemeType / ParameterLocation（Microsoft.OpenApi v2.x 正確名稱）
                c.AddSecurityDefinition("Bearer",
                    new OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = SecuritySchemeType.ApiKey,      // ✅ 原名，來自 using Microsoft.OpenApi
                        Scheme = "Bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,          // ✅ 原名，來自 using Microsoft.OpenApi
                        Description = "JWT Authorization"
                    });

                c.TagActionsBy(api => new[] { api.ActionDescriptor.RouteValues["controller"] });
                c.OrderActionsBy(apiDesc => apiDesc.ActionDescriptor.RouteValues["controller"] + ":" + apiDesc.RelativePath);

                // ✅ OpenApiReference 在 v2.x 被移除，AddSecurityRequirement 整段刪除
                // SecurityRequirementsOperationFilter 已處理 per-operation 安全需求
                // ✅ 添加這個操作過濾器以修復 .Example 只讀屬性問題
                //c.OperationFilter<ExampleOperationFilter>();
                // ✅ 加入這行：忽略沒有 HTTP 動詞的 action，避免 SwaggerGeneratorException
                // Swagger 白名單（2026-11-11）：appsettings.json 的 "SwaggerPublicPaths" 有設定時，
                // Swagger 只顯示名單上的 API（不分大小寫，忽略開頭的 /）；
                // 未設定或為空陣列時顯示全部 API（內部開發用）。
                // 注意：這只影響 Swagger 文件，不會阻擋 API 的實際呼叫。
                var swaggerPublicPaths = builder.Configuration.GetSection("SwaggerPublicPaths").Get<string[]>() ?? Array.Empty<string>();
                c.DocInclusionPredicate((docName, apiDesc) =>
                {
                    if (apiDesc.HttpMethod == null) return false;   // 忽略沒有 HTTP 動詞的 action，避免 SwaggerGeneratorException
                    if (swaggerPublicPaths.Length == 0) return true;
                    var path = (apiDesc.RelativePath ?? string.Empty).Split('?')[0].TrimStart('/');
                    // 比對規則：完全相同（例如 "api/OutGoing/SendCheck" 不會連帶公開 SendCheckFull），
                    // 或名單項目以 / 結尾時視為整個路徑前綴（例如 "ECHECK_API/V1/"）。
                    return swaggerPublicPaths.Any(p =>
                    {
                        var item = (p ?? string.Empty).Trim().TrimStart('/');
                        if (item.Length == 0) return false;
                        return item.EndsWith('/')
                            ? path.StartsWith(item, StringComparison.OrdinalIgnoreCase)
                            : path.Equals(item, StringComparison.OrdinalIgnoreCase);
                    });
                });


                // ✅ 修復：用完整型別名稱（含命名空間）作為 schemaId，避免同名衝突
                c.CustomSchemaIds(type =>
                {
                    // 使用完整命名空間 + 類別名稱，確保唯一
                    return type.FullName!
                        .Replace("+", ".")          // 處理巢狀類別
                        .Replace("`1", "")          // 處理泛型 T1
                        .Replace("`2", "");         // 處理泛型 T2
                });

            });
            builder.Services.AddSwaggerExamplesFromAssemblies(Assembly.GetEntryAssembly());

            object value = builder.Services.AddFluentValidationRulesToSwagger();

            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(
                    policy =>
                    {
                        policy.AllowAnyOrigin()
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    });
            });

            // 註冊沒有 DB 的簡單 service（使用 BaseAddress）
            builder.Services.AddHttpClient<SignedDataService>(client =>
            {
                client.BaseAddress = new Uri("https://your-api-host/"); // 若使用相對路徑，設定 BaseAddress
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            });

            // 註冊有 DB 的 service（Typed client，自動注入 Identity_DbContext）
            builder.Services.AddHttpClient<SignedDataServiceWithDb>(client =>
            {
                client.BaseAddress = new Uri("https://your-api-host/"); // 可留空，若使用 full URL 可忽略
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            });

            // ✅ AutoMapper 13.0+ 整合 DI，使用 Assembly 多載
            builder.Services.AddAutoMapper(cfg =>
                cfg.AddMaps(typeof(NIECheckCommon.Common.AutoMapperProfile).Assembly));


            builder.Services.AddScoped<NIBankECheck.Common.ISignedDataHelper, NIBankECheck.Common.SignedDataHelper>();

            // ✅ 註冊 IUserConnectionRegistry（Singleton：需跨 Request 共享連線狀態）
            builder.Services.AddSingleton<NIBankECheck.Services.IUserConnectionRegistry, NIBankECheck.Services.UserConnectionRegistry>();

            // ✅ 註冊 DecisionService
            builder.Services.AddScoped<NIGateV3._1.Common.IDecisionService, NIGateV3._1.Common.DecisionService>();

            builder.Services.AddMemoryCache();
            builder.Services.AddScoped(_ => new SwaggerPdfGenerator("NIBankECheck"));
            builder.Services.AddScoped<SbomGenerator>();
            // OSV.dev 弱點掃描：獨立的 typed HttpClient，逾時設寬一點（一次掃描可能對 OSV.dev 發出
            // 多個請求：批次查詢 + 每個查到的弱點各一次詳細內容查詢）。
            builder.Services.AddHttpClient<SbomVulnerabilityScanner>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("NIBankECheck-SbomVulnerabilityScanner/1.0 (+https://osv.dev)");
            });
            builder.Services.AddScoped<MethodFlowDiagramGenerator>();

            // ✅ 註冊 ERD 生成器服務
            builder.Services.AddScoped<ErdGeneratorService>();


            builder.Services.AddScoped<ErdGeneratorServiceSingle<Identity_DbContext>>();
            // Register enhanced single DbContext version
            builder.Services.AddScoped<ErdGeneratorServiceSingleEnhanced<Identity_DbContext>>();

            // Register table view service
            builder.Services.AddScoped<ErdGeneratorServiceTableView<Identity_DbContext>>();

            // Register combined service
            builder.Services.AddScoped<ErdGeneratorServiceCombined<Identity_DbContext>>();


            builder.Services.AddScoped<ErdGeneratorServiceSingle<Identity_DbContextOut>>();
            // Register enhanced single DbContext version
            builder.Services.AddScoped<ErdGeneratorServiceSingleEnhanced<Identity_DbContextOut>>();

            // Register table view service
            builder.Services.AddScoped<ErdGeneratorServiceTableView<Identity_DbContextOut>>();

            // Register combined service
            builder.Services.AddScoped<ErdGeneratorServiceCombined<Identity_DbContextOut>>();

            builder.Services.AddSingleton<IFidoRequestReplyService, FidoRequestReplyService>();


            // 其他 services 註冊附近加入
            builder.Services.AddHttpClient("BankApi", client =>
            {
                client.BaseAddress = new Uri(/*"https://your-bank-api-host/"*/builder.Configuration["BankApiBaseUrl"]);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            });

            // 加入快取包裝器（如果需要）
            //builder.Services.Decorate<SwaggerPdfGenerator>((inner, provider) =>
            //{
            //    var cache = provider.GetRequiredService<IMemoryCache>();
            //    return new CachedSwaggerPdfGenerator(inner, cache);
            //});

            // Add this in your Program.cs

            //builder.Services.AddScoped(sp => new HttpClient 
            //{ 
            //    BaseAddress = new Uri(builder.Configuration.GetValue<string>("ApiBaseUrl") ?? "https://localhost:7001") 
            //});

            //builder.Services.AddScoped<CheckAccountInfoService>();


            builder.Services.AddHttpClient<CheckAccountInfoService>(client =>
            {
                var baseUrl = builder.Configuration.GetValue<string>("ApiBaseUrl") ?? "https://localhost:7001";
                client.BaseAddress = new Uri(baseUrl);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                client.Timeout = TimeSpan.FromSeconds(30);
            });

            builder.Services.AddQuartz(options =>
            {
                options.SchedulerId = "NIBankECheckScheduler";
                options.SchedulerName = "NIBankECheck Scheduler";
            });

            builder.Services.AddQuartzHostedService(options =>
            {
                options.WaitForJobsToComplete = true;
            });

            builder.Services.AddScoped<TokenRefreshService>();

            //builder.Services.AddHostedService<SchedulerInitializationService>();
            builder.Services.AddScoped<ISeqNoGenerator, SeqNoGenerator>();
            builder.Services.AddScoped<ITwPdfService, TwPdfService>();
            builder.Services.AddScoped<TwPdfRasterService>();
            
            builder.Services.AddHostedService<SchedulerInitializationService>();
            // Add Telerik Blazor
            builder.Services.AddTelerikBlazor();
            builder.Services.AddSignalR();


            var app = builder.Build();

            //AddRoot(app);
            await AddRootAsync(app);

            // Configure the HTTP request pipeline.
            //if (app.Environment.IsDevelopment())
            //{
            //    app.UseStaticFiles(); // 確保 wwwroot 中的靜態檔案可被存取
            //    app.UseSwagger();
            //    //app.UseSwaggerUI();
            //    //app.UseSwaggerUI(c =>
            //    //{
            //    //    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIBankECheck API v1");
            //    //    // 注入自訂 CSS 覆蓋深色背景
            //    //    c.InjectStylesheet("/swagger-custom.css");
            //    //});

            //    app.UseSwaggerUI(c => 
            //    {
            //        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIBankECheck API V1");
            //        c.ConfigObject.AdditionalItems["showExtensions"] = true;
            //        c.ConfigObject.AdditionalItems["displayRequestDuration"] = true;
            //    });  //https://localhost:<port>/swagger/v1/swagger.json to see the errors
            //}

            // Configure the HTTP request pipeline.
            // Swagger：Development 環境，或 appsettings.json 設定 "EnableSwagger": true 時開啟
            // （例如測試主機以正式模式執行時，可透過 https://<主機>:<port>/swagger 檢視 API）。
            var enableSwagger = app.Environment.IsDevelopment()
                || app.Configuration.GetValue<bool>("EnableSwagger");
            if (enableSwagger)
            {
                app.UseStaticFiles(); // 確保 wwwroot 中的靜態檔案可被存取
                app.UseSwagger();
                //app.UseSwaggerUI();
                //app.UseSwaggerUI(c =>
                //{
                //    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIBankECheck API v1");
                //    // 注入自訂 CSS 覆蓋深色背景
                //    c.InjectStylesheet("/swagger-custom.css");
                //});

                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIBankECheck API V1");
                    c.DefaultModelsExpandDepth(-1);   // 隱藏頁面底部的 Schemas 區塊（各 API 展開後的 Schema 頁籤不受影響）
                    c.ConfigObject.AdditionalItems["showExtensions"] = true;
                    c.ConfigObject.AdditionalItems["displayRequestDuration"] = true;
                });  //https://localhost:<port>/swagger/v1/swagger.json to see the errors
            }



            /* app.UseStaticFiles();*/// 20231210 Tang

            app.UseHttpsRedirection();

            app.UseAuthentication();

            app.UseMiddleware<JwtMiddleware>();

            app.UseAuthorization();
            app.UseSession();

            app.UseCors();
            // 重點：同時映射 Hub 與 Controllers
            app.MapHub<FidoHub>("/fidohub"); // 供瀏覽器連線
            app.MapControllers();


            app.Run();
        }

        private static async Task AddRootAsync(WebApplication app)
        {
            // Explicit opt-in; the password must come from the deployment environment.
            if (!app.Configuration.GetValue<bool>("AdminBootstrap:Enabled"))
            {
                return;
            }

            using var scope = app.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();

            try
            {
                if (await userManager.FindByNameAsync("admin") != null)
                {
                    app.Logger.LogInformation("Admin bootstrap skipped: admin already exists. Disable AdminBootstrap:Enabled after initialization.");
                    return;
                }

                var password = Environment.GetEnvironmentVariable("NIADMIN_BOOTSTRAP_PASSWORD");
                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException("Admin bootstrap requires the NIADMIN_BOOTSTRAP_PASSWORD environment variable.");
                }

                // Roll back all Identity changes if any initialization step fails.
                await using var transaction = await db.Database.BeginTransactionAsync();
                string[] roles = { "user", "uu", "super", "JWTRefresh" };
                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        EnsureBootstrapSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), "create role " + role);
                    }
                }

                //var user = new Custom_IdentityUser
                //{
                //    UserName = "admin",
                //    Uid = "admin",
                //    Uname = "admin"
                //};

                var accessor = app.Services.GetRequiredService<IHttpContextAccessor>();
                Custom_IdentityUser user = new()
                {
                    //UserName = userData.UserName,
                    //Email = "skfldsjf",
                    Uname = "admin",
                    Uid = "admin",
                    UserName = "admin",
                    //Ugroup = userData.roles,
                    Companycode = /*userData.branch*/"__00",
                    Udate = DateTime.Now.ToString("yyyyMMdd"),/*.ToShortDateString(),*/
                    Utime = DateTime.Now.ToString("HHmmss"), // yyyyMMddHHmmss
                    Ubuild = /*accessor.HttpContext.User.Identity?.Name ?? ""*/"AddRootAsync"
                };

                EnsureBootstrapSucceeded(await userManager.CreateAsync(user, password), "create admin");
                EnsureBootstrapSucceeded(await userManager.AddToRolesAsync(user, roles), "assign admin roles");
                await transaction.CommitAsync();
                app.Logger.LogInformation("Admin bootstrap completed. Disable AdminBootstrap:Enabled and remove NIADMIN_BOOTSTRAP_PASSWORD from the environment.");
            }
            catch (Exception)
            {
                // Do not log exception details that could include deployment secrets.
                app.Logger.LogError("Admin bootstrap failed; application startup has been stopped.");
                throw;
            }
        }

        private static void EnsureBootstrapSucceeded(IdentityResult result, string operation)
        {
            if (!result.Succeeded)
            {
                var codes = string.Join(", ", result.Errors.Select(error => error.Code));
                throw new InvalidOperationException($"Admin bootstrap could not {operation}. Identity error codes: {codes}");
            }
        }





        static private void AddRoot(WebApplication app)
        {
            try
            {
                var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
                using (var scope = scopeFactory.CreateScope())
                {
                    var _roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                    var _userManager = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();

                    // 先測試資料庫連線
                    var dbContext = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
                    if (!dbContext.Database.CanConnect())
                    {
                        Console.WriteLine("警告: 無法連接到資料庫，跳過初始化。");
                        return;
                    }

                    // 檢查使用者是否已存在
                    var existingUser = _userManager.FindByNameAsync("admin").Result;
                    if (existingUser != null)
                    {
                        Console.WriteLine("管理員使用者已存在，跳過建立。");
                    }
                    else
                    {
                        // Now you can use userManager to manage users (e.g., create, update, delete).
                        // For example:
                        var NewUser = new Custom_IdentityUser
                        {
                            UserName = "admin",
                            Uid = "admin",
                            Uname = "admin"

                            // Set other properties as needed
                        };
                        var v = _userManager.CreateAsync(NewUser, "REDACTED_CONFIGURE_LOCALLY").Result;
                        if (!v.Succeeded)
                        {
                            Console.WriteLine($"建立使用者失敗: {string.Join(", ", v.Errors.Select(e => e.Description))}");
                            return;
                        }
                        existingUser = _userManager.FindByNameAsync(NewUser.UserName).Result;
                    }

                    //增加roles
                    string[] roleNames = { "user", "super", "uu", "JWTRefresh" };
                    foreach (var roleName in roleNames)
                    {
                        bool userRoleExists = _roleManager.RoleExistsAsync(roleName).Result;
                        if (!userRoleExists)
                        {
                            var result = _roleManager.CreateAsync(new IdentityRole
                            {
                                Name = roleName,
                                NormalizedName = roleName.ToUpper()
                            }).Result;

                            if (!result.Succeeded)
                            {
                                Console.WriteLine($"建立角色 {roleName} 失敗: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                            }
                        }
                    }

                    //給使用者Roles
                    if (existingUser != null)
                    {
                        foreach (var roleName in roleNames)
                        {
                            var isInRole = _userManager.IsInRoleAsync(existingUser, roleName).Result;
                            if (!isInRole)
                            {
                                var r = _userManager.AddToRoleAsync(existingUser, roleName).Result;
                                if (!r.Succeeded)
                                {
                                    Console.WriteLine($"新增角色 {roleName} 到使用者失敗: {string.Join(", ", r.Errors.Select(e => e.Description))}");
                                }
                            }
                        }
                    }

                    Console.WriteLine("資料庫初始化完成。");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AddRoot 發生錯誤: {ex.Message}");
                Console.WriteLine("應用程式將繼續啟動，但資料庫可能未正確初始化。");
                // 不要拋出異常，讓應用程式繼續啟動
            }
        }


        //static private void AddRoot(WebApplication app)
        //{
        //    var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
        //    using (var scope = scopeFactory.CreateScope())
        //    {
        //        var _roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        //        var _userManager = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();

        //        // 先測試資料庫連線
        //        var dbContext = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
        //        if (!dbContext.Database.CanConnect())
        //        {
        //            Console.WriteLine("警告: 無法連接到資料庫，跳過初始化。");
        //            return;
        //        }


        //        // Now you can use userManager to manage users (e.g., create, update, delete).
        //        // For example:
        //        var NewUser = new Custom_IdentityUser
        //        {
        //            UserName = "admin",
        //            Uid = "admin",
        //            Uname = "admin"

        //            // Set other properties as needed
        //        };
        //        var v = _userManager.CreateAsync(NewUser, "REDACTED_CONFIGURE_LOCALLY").Result;
        //        string ssp = "REDACTED_CONFIGURE_LOCALLY";
        //        Custom_IdentityUser user = _userManager.FindByNameAsync(NewUser.UserName).Result;
        //        //增加roles
        //        bool userRoleExists = _roleManager.RoleExistsAsync("user").Result;
        //        if (!userRoleExists)
        //        {
        //            var task = _roleManager.CreateAsync(new IdentityRole
        //            {
        //                Name = "user",
        //                NormalizedName = "user"
        //            });
        //            task.Wait();
        //        }
        //        userRoleExists = _roleManager.RoleExistsAsync("super").Result;
        //        if (!userRoleExists)
        //        {
        //            var task = _roleManager.CreateAsync(new IdentityRole
        //            {
        //                Name = "super",
        //                NormalizedName = "super"
        //            });
        //            task.Wait();
        //        }
        //        userRoleExists = _roleManager.RoleExistsAsync("uu").Result;
        //        if (!userRoleExists)
        //        {
        //            var task = _roleManager.CreateAsync(new IdentityRole
        //            {
        //                Name = "uu",
        //                NormalizedName = "uu"
        //            });
        //            task.Wait();
        //        }
        //        userRoleExists = _roleManager.RoleExistsAsync("JWTRefresh").Result;
        //        if (!userRoleExists)
        //        {
        //            var task = _roleManager.CreateAsync(new IdentityRole
        //            {
        //                Name = "JWTRefresh",
        //                NormalizedName = "JWTRefresh"
        //            });
        //            task.Wait();
        //        }

        //        //給使用者Roles
        //        var r = _userManager.AddToRoleAsync(user, "user").Result;
        //        r = _userManager.AddToRoleAsync(user, "uu").Result;
        //        r = _userManager.AddToRoleAsync(user, "super").Result;
        //        r = _userManager.AddToRoleAsync(user, "JWTRefresh").Result;
        //        //變更密碼
        //        // _userManager.RemovePasswordAsync(user);
        //        //await _userManager.AddPasswordAsync(user, Password);
        //    }
        //}

        static private void AddRoot1(WebApplication app)
        {
            var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
            using (var scope = scopeFactory.CreateScope())
            {
                var _roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var _userManager = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();
                bool userRoleExists = _roleManager.RoleExistsAsync("user").Result;
                if (!userRoleExists)
                {
                    var task = _roleManager.CreateAsync(new IdentityRole
                    {
                        Name = "user",
                        NormalizedName = "user"
                    });
                    task.Wait();
                }
                userRoleExists = _roleManager.RoleExistsAsync("super").Result;
                if (!userRoleExists)
                {
                    var task = _roleManager.CreateAsync(new IdentityRole
                    {
                        Name = "super",
                        NormalizedName = "super"
                    });
                    task.Wait();
                }
                userRoleExists = _roleManager.RoleExistsAsync("uu").Result;
                if (!userRoleExists)
                {
                    var task = _roleManager.CreateAsync(new IdentityRole
                    {
                        Name = "uu",
                        NormalizedName = "uu"
                    });
                    task.Wait();
                }
                userRoleExists = _roleManager.RoleExistsAsync("JWTRefresh").Result;
                if (!userRoleExists)
                {
                    var task = _roleManager.CreateAsync(new IdentityRole
                    {
                        Name = "JWTRefresh",
                        NormalizedName = "JWTRefresh"
                    });
                    task.Wait();
                }
            }
        }
    }
}

