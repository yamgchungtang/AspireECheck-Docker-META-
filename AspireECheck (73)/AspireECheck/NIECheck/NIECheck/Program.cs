/*! \mainpage BorderCollie 邊牧身份驗證權限管理及審核軌跡系統

	BorderCollie被設計為 Web API 伺服器。 API 遵循 OpenAPI 標準。 其特點：
    \par
    (1) 認證
         1.支持jwt令牌。 每次成功登入都會傳回一個 jwt 令牌，必須將其新增至後續 HTTP 請求的「Authorize」標頭中。
         2.密碼約束包括：
             「密碼限制」：{
                 "RequiredLength"：“8”，
                 "RequiredUniqueChars"”：“1"，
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
                 “最大失敗訪問嘗試次數”：“5”，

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
using MicroElements.Swashbuckle.FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
//using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
//using Microsoft.OpenApi.Models;
using Newtonsoft.Json;
using NIECheck.Common;
using NIECheck.Controllers;
using NIECheck.Services;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Pdf;
using NIECheckCommon.Data;
using NIECheckCommon.Services;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NLog; // ✅ 加入這個
using NLog.Web;
//using Spire.Pdf.License;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;
using System.Text;
//using System.Text.Json;
using System.Text.Json.Serialization;
using YTBUserInfo;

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
            var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

            try
            {
                logger.Info("========================================");
                logger.Info("Application Starting Up");
                logger.Info("========================================");
               
                //LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");


                MySetting mySetting = new();

                //var builder1 = WebApplication.CreateBuilder(args);
                //var app1 = builder1.Build();
                //app1.UseMiddleware<JwtMiddleware>();
                //app1.Run();

                var builder = WebApplication.CreateBuilder(args);
                //builder.Services.AddDbContext<NIECheckContext>(options =>
                //    options.UseSqlServer(builder.Configuration.GetConnectionString("NIECheckContext") ?? throw new InvalidOperationException("Connection string 'NIECheckContext' not found.")));
                // ✅ 第二步：清除預設 logging providers 並註冊 NLog
                builder.Logging.ClearProviders();
                builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace);
                builder.Host.UseNLog(); // ✅ 關鍵：註冊 NLog
                #region DI of cinfigurtion 20230614
                var config = builder.Configuration;
                builder.Services.AddSingleton<IConfiguration>(config);
                #endregion  DI of cinfigurtion
                //var str = builder.Configuration.GetConnectionString("Identity_Connection");


                builder.Services.AddDbContext<Identity_DbContext>(options =>
                    options.UseSqlServer(
                        builder.Configuration.GetConnectionString("Identity_Connection"),
                        sqlOptions =>
                        {
                            sqlOptions.CommandTimeout(120); // ✅ 改為 120 秒
                            // See Identity_DbContext.OnConfiguring for why: matches NIBankECheck's existing
                            // EnableRetryOnFailure setup so transient SQL Server drops are retried instead of
                            // surfacing as an "already closed connection" InvalidOperationException.
                            sqlOptions.EnableRetryOnFailure(
                                maxRetryCount: 5,
                                maxRetryDelay: TimeSpan.FromSeconds(30),
                                errorNumbersToAdd: null);
                        }
                    ));

                // SeqNoGenerator needs its own, fully isolated Identity_DbContext instance - not the
                // one shared/scoped per-request above. It used to take the shared context, and its own
                // SaveChangesAsync() (EF Core has no per-entity partial flush) ended up also flushing
                // whatever the calling controller method had already staged on that same context (e.g.
                // IssueController building an EndorsementHistory row before asking for a seqNo) - so an
                // unrelated NOT NULL violation elsewhere in the unit of work surfaced as a seqNo-generation
                // DbUpdateException and got misdiagnosed as retry contention. A separate factory-created
                // context means GenerateAsync's transaction/SaveChanges only ever touches DailySeqCounter.
                // Registered as Scoped (not the default Singleton): AddDbContext<Identity_DbContext>
                // above already registers DbContextOptions<Identity_DbContext> as Scoped, and
                // AddDbContextFactory's own internal registration of that same options type only uses
                // TryAdd, so it's a no-op here - the factory would otherwise end up as a Singleton
                // depending on that pre-existing Scoped DbContextOptions, which ASP.NET Core's DI
                // validator rejects at startup ("Cannot consume scoped service ... from singleton ...").
                // A Scoped factory still hands out a brand-new, independent DbContext on every
                // CreateDbContext() call - it's just the factory object itself that's now per-request
                // instead of app-lifetime, which is fine since it's cheap to construct.
                builder.Services.AddDbContextFactory<Identity_DbContext>(options =>
                    options.UseSqlServer(
                        builder.Configuration.GetConnectionString("Identity_Connection"),
                        sqlOptions =>
                        {
                            sqlOptions.CommandTimeout(120);
                            sqlOptions.EnableRetryOnFailure(
                                maxRetryCount: 5,
                                maxRetryDelay: TimeSpan.FromSeconds(30),
                                errorNumbersToAdd: null);
                        }
                    ), ServiceLifetime.Scoped);


                // 集中處理模型驗證失敗：與 NIBankECheck 採用相同作法（見該專案 Program.cs 同名區塊）。
                // 保留 [ApiController] 預設的自動驗證短路機制（SuppressModelStateInvalidFilter = false，
                // 驗證失敗時 Action 本體完全不會執行），並透過 InvalidModelStateResponseFactory 統一
                // 產生符合本專案 OpenAPI 規格之回應信封（sourceID／destID／bizDate／rCode／rCodeDesc），
                // 同時修正「型別轉換錯誤時 ErrorMessage 為空字串」的已知問題（fallback 至
                // Exception.Message）。注意：IssueController 等多數 Action 先前完全沒有任何
                // ModelState 檢查（SuppressModelStateInvalidFilter=true 時無效驗證會被完全忽略），
                // 此變更會讓這些 Action 第一次真正擋下格式不符的請求，屬於預期中的行為修正。
                builder.Services.Configure<ApiBehaviorOptions>(options =>
                {
                    options.SuppressModelStateInvalidFilter = false;
                    options.InvalidModelStateResponseFactory = context =>
                    {
                        var errorDetails = context.ModelState
                            .Where(kvp => kvp.Value != null && kvp.Value.Errors.Count > 0)
                            .SelectMany(kvp => kvp.Value.Errors.Select(e =>
                            {
                                var message = !string.IsNullOrWhiteSpace(e.ErrorMessage)
                                    ? e.ErrorMessage
                                    : (e.Exception?.Message ?? "格式不符或無法繫結（未提供詳細訊息）");
                                var field = string.IsNullOrEmpty(kvp.Key) ? "(root)" : kvp.Key;
                                return $"[{field}] {message}";
                            }))
                            .ToList();

                        try
                        {
                            LogManager.GetCurrentClassLogger().Warn(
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

                builder.Services.AddSingleton<IRedisHelper, RedisHelper>();
                builder.Services.AddSingleton<BranchDataService>();

                builder.Services.AddScoped<INIDictionaryService, NIDictionaryService>();
                //builder.Services.AddScoped<INIPDFHelper, NIPDFHelper>();
                builder.Services.AddScoped<ILoginService, LoginService>();
                builder.Services.AddScoped<IAccountService, AccountService>();

                builder.Services.AddSingleton<IYTBConfig, YTBConfig>();

                builder.Services.AddHttpContextAccessor();

                // ✅ 第三步：註冊 NLog.Logger 為 Singleton（供 IssueController 使用）
                builder.Services.AddSingleton(NLog.LogManager.GetCurrentClassLogger());

                builder.Services.AddIdentity<Custom_IdentityUser, IdentityRole>()
               .AddEntityFrameworkStores<Identity_DbContext>()
               .AddDefaultTokenProviders();

                // Same ordering issue as NIBankECheck/Program.cs: AddIdentity<>() just above already called
                // AddAuthentication(IdentityConstants.ApplicationScheme) internally, claiming DefaultScheme for
                // Identity's own cookie scheme. This AddAuthentication(...) call only set DefaultAuthenticateScheme
                // to JwtBearer, leaving DefaultChallengeScheme unset (so it fell back to that cookie DefaultScheme).
                // Result: a valid token authenticates fine, but the moment it fails (missing/expired/invalid), the
                // challenge went through the COOKIE scheme instead of JwtBearer - a redirect to "/Account/Login"
                // (forced to a bare 401 for API-style requests, Location header intact) that never runs
                // JwtBearerEvents.OnChallenge below, so the {errorCode,message} envelope callers rely on for
                // refresh-vs-relogin decisions was never sent. No Razor Views/cookie-based authorization exist in
                // this project (AddIdentity/SignInManager are only used for password verification before issuing a
                // JWT), so it's safe to pin every default scheme to JwtBearer explicitly.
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
                        ValidAudience = builder.Configuration["JWT:ValidAudience"],
                        ValidIssuer = builder.Configuration["JWT:ValidIssuer"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Secret"]))
                    };

                    // Same "make a 401 say why" behavior added to NIBankECheck's and NIAdminV1's Program.cs -
                    // see NIBankECheck/Program.cs for the full rationale. This project's TokenValidationParameters
                    // above doesn't explicitly set ValidateLifetime, but that defaults to true on
                    // TokenValidationParameters itself, so expired tokens still fail validation with
                    // SecurityTokenExpiredException the same way, and this still applies.
                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            if (context.Exception is SecurityTokenExpiredException)
                            {
                                context.HttpContext.Items["NIECheck.JwtTokenExpired"] = true;
                            }
                            return Task.CompletedTask;
                        },
                        OnChallenge = context =>
                        {
                            context.HandleResponse();

                            var isExpired = context.AuthenticateFailure is SecurityTokenExpiredException
                                || (context.HttpContext.Items.TryGetValue("NIECheck.JwtTokenExpired", out var flag) && flag is true);

                            var result = new NIGateV3._1.OutputModels.Result_Model
                            {
                                errorCode = isExpired ? "TOKEN_EXPIRED" : "TOKEN_INVALID",
                                message = isExpired
                                    ? "存取權杖已過期，請使用 RefreshToken 換發新權杖。"
                                    : "未授權：存取權杖缺失或無效，請重新登入。",
                            };

                            context.Response.StatusCode = 401;
                            context.Response.ContentType = "application/json; charset=utf-8";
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
                //        Title = "NIECheck API",
                //        Description = "NIECheck 交換中心，包括身份驗證，權限管理，審核軌跡 202308010"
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
                // Replace the existing AddSwaggerGen(...) block with this (keeps your security & example filters)
                builder.Services.AddSwaggerGen(c =>
                {
                    c.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Version = "Rev 1.0",
                        Title = "票交所電子支票平台 NIECheck API",
                        Description = "NIECheck 票交所電子支票平台，包括身份驗證，權限管理，審核軌跡，電子支票管理，網路介接架構，等等 20251115 (開啟UI https://editor.swagger.io/)"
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

                    // ✅ 加入這行：忽略沒有 HTTP 動詞的 action，避免 SwaggerGeneratorException
                    c.DocInclusionPredicate((docName, apiDesc) =>
                        apiDesc.HttpMethod != null);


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
                builder.Services.AddSwaggerGenNewtonsoftSupport(); // 需安裝 Swashbuckle.AspNetCore.Newtonsoft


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

                //builder.Services.AddAutoMapper(typeof(NIECheckCommon.Common.AutoMapperProfile).Assembly);

                // ✅ AutoMapper 13.0+ 整合 DI，使用 Assembly 多載
                builder.Services.AddAutoMapper(cfg =>
                    cfg.AddMaps(typeof(NIECheckCommon.Common.AutoMapperProfile).Assembly));

                // 註冊 helper 與其相依
                builder.Services.AddScoped<ISignedDataHelper, SignedDataHelper>();

                // On-demand per-bank JWT refresh (SignedDataHelper's refreshTokenAsync delegate on a 401) -
                // separate from the periodic TokenRefreshBackgroundService registered below, see
                // BankTokenRefreshService's own doc comment for why both exist.
                builder.Services.AddScoped<NIECheck.Common.BankTokenRefreshService>();


                builder.Services.AddMemoryCache();
                builder.Services.AddScoped(_ => new SwaggerPdfGenerator("NIECheck"));
                builder.Services.AddScoped<SbomGenerator>();
                // OSV.dev 弱點掃描：獨立的 typed HttpClient，逾時設寬一點（一次掃描可能對 OSV.dev 發出
                // 多個請求：批次查詢 + 每個查到的弱點各一次詳細內容查詢）。
                builder.Services.AddHttpClient<SbomVulnerabilityScanner>(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("NIECheck-SbomVulnerabilityScanner/1.0 (+https://osv.dev)");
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

                builder.Services.AddScoped<ISeqNoGenerator, SeqNoGenerator>();


                // Add these settings
                builder.Services.Configure<KestrelServerOptions>(options =>
                {
                    options.Limits.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
                    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
                });


                builder.Services.AddHostedService<TokenRefreshBackgroundService>();

                // 同時註冊為單例並轉接到 IHostedService，而不是直接 AddHostedService<EcBatchFileExportService>()：
                // 這樣 EcBatchExportController 才能用建構子注入拿到「同一個」執行中的 EcBatchFileExportService
                // 實例，呼叫它的 RunNowAsync() 立即觸發一次匯出（不必等排定的每日時間），兩者共用同一個
                // _runLock，不會互相重疊執行。見 EcBatchFileExportService.cs／EcBatchExportController.cs 的說明。
                builder.Services.AddSingleton<EcBatchFileExportService>();
                builder.Services.AddHostedService(sp => sp.GetRequiredService<EcBatchFileExportService>());

                // 背景工作佇列（IssueController.UsrSigndCheck 送出的 P3／MsgECheck 通知用這個，讓它不必
                // 卡在 Response 1 送出之前——見 BackgroundTaskQueue.cs／QueuedHostedService.cs 的說明）。
                builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
                builder.Services.AddHostedService<QueuedHostedService>();

                builder.Services.Configure<IISServerOptions>(options =>
                {
                    options.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
                });

                builder.Services.AddScoped<CheckDBExsController>();

                var app = builder.Build();

                await SeedEc01Async(app);
                await SeedEc02Async(app);
                await SeedEc04Async(app);
                await SeedEc06Async(app);
                await SeedEc07Async(app);
                await AddRootAsync(app);
                //AddRoot(app);
                //AddRoot1(app);
                app.Use(async (context, next) =>
                {
                    context.Request.EnableBuffering();
                    await next();
                });
                app.Use(async (context, next) =>
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogInformation("Incoming request: {Method} {Path}", context.Request.Method, context.Request.Path);

                    await next();

                    logger.LogInformation("Response status: {StatusCode}", context.Response.StatusCode);
                });
                app.UseMiddleware<JwtMiddleware>();


                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();  // Just use default
                    
                    //app.UseSwaggerUI(c =>
                    //{
                    //    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIECheck API V1");
                    //});

                    app.UseSwaggerUI(c =>
                    {
                        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIECheck API V1");
                        c.ConfigObject.AdditionalItems["showExtensions"] = true;
                        c.ConfigObject.AdditionalItems["displayRequestDuration"] = true;
                    });   //https://localhost:<port>/swagger/v1/swagger.json to see the errors

                    // ✅ Add developer exception page
                    app.UseDeveloperExceptionPage();
                }

                /* app.UseStaticFiles();*/// 20231210 Tang

                app.UseHttpsRedirection();

                app.UseAuthentication();
                app.UseAuthorization();
                app.UseSession();
                app.UseCors();

                app.MapControllers();


                app.Run();
            }
            catch (Exception ex)
            {
                // NLog: catch setup errors
                var logger1 = NLog.LogManager.GetCurrentClassLogger();
                logger1.Error(ex, "Application stopped because of exception");
                throw;
            }
            finally
            {
                // Ensure to flush and stop internal timers/threads before application-exit (Avoid segmentation fault on Linux)
                NLog.LogManager.Shutdown();
            }

            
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

        /// <summary>
        /// Idempotent startup seed for EC01（參加銀行總行代碼檔）：從 BankInfoDB（本平台實際參加銀行清冊）
        /// 衍生頭行代碼，補進 Ec01BankDetails 裡尚未存在的自然鍵（BankCode）。衍生邏輯與
        /// <see cref="EcCommonDataGenerators.BuildEc01"/> 完全相同——BankCode 取每筆 BankInfoDB.Code
        /// （7 碼數字）的前 3 碼 + "0000"，同一個頭行代碼只留一筆；BankName 查
        /// <see cref="TaiwanBankData.GetFullBankList"/>，查不到時用 3 碼代碼頂著——只是這裡寫進 DB，
        /// 不是直接產生批次檔字串。只新增缺的那幾筆，不覆蓋已存在的記錄：ActivateDate/DeactivateDate
        /// 等欄位若已經透過 ApiTestClient 的 EC01 CRUD 面板手動補上，不會被這裡蓋掉。
        /// </summary>
        private static async Task SeedEc01Async(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var logger = app.Logger;

            try
            {
                var banks = await db.BankInfoDBs.ToListAsync();
                var fullBankList = TaiwanBankData.GetFullBankList();

                var headBankCodes = banks
                    .Where(b => !string.IsNullOrWhiteSpace(b.Code) && b.Code.Length == 7 && b.Code.All(char.IsDigit))
                    .Select(b => b.Code.Substring(0, 3))
                    .Distinct();

                var existing = new HashSet<long>(await db.Ec01BankDetails.Select(e => e.BankCode).ToListAsync());

                var missing = headBankCodes
                    .Select(code3 => new
                    {
                        BankCode = long.Parse(code3 + "0000"),
                        BankName = fullBankList.TryGetValue(code3, out var name) ? name : code3,
                    })
                    .Where(x => !existing.Contains(x.BankCode))
                    .Select(x => new Ec01BankDetailDB
                    {
                        BankCode = x.BankCode,
                        BankName = x.BankName,
                        ActivateDate = null,
                        DeactivateDate = null,
                    })
                    .ToList();

                if (missing.Count > 0)
                {
                    db.Ec01BankDetails.AddRange(missing);
                    await db.SaveChangesAsync();
                    logger.LogInformation("EC01 seed: inserted {Count} missing head-bank row(s) derived from BankInfoDB.", missing.Count);
                }
                else
                {
                    logger.LogInformation("EC01 seed: all head-bank codes derived from BankInfoDB already present, nothing to insert.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "EC01 seed failed; Ec01BankDetails may be incomplete.");
            }
        }

        /// <summary>
        /// Idempotent startup seed for EC02（參加銀行分行代碼檔）：把 BankInfoDB 裡每一筆 7 碼 Code 衍生成
        /// 一筆 EC02 分行明細，補進 Ec02BranchDetails 裡尚未存在的自然鍵（BranchCode）。衍生邏輯與
        /// <see cref="EcCommonDataGenerators.BuildEc02"/> 完全相同：HeadBankCode 取 Code 前 3 碼 + "0000"，
        /// BranchShortName 直接用 BankInfoDB.Name（超過 Ec02BranchDetails.BranchShortName 實際欄寬
        /// （nvarchar(40)，40 個字元）時裁短——BankInfoDB.Name 本身可以到 80 個字元，但
        /// [StringLength(40)] 對 FixedWidthSerializerByteAware 來說是「40 bytes」，EF 遷移卻直接拿它
        /// 當 nvarchar(40)（40 個字元）的欄寬，兩者不是同一回事），ExchangeZoneCode／CityCode 透過
        /// <see cref="BankCodeConverter.TryConvert5To2"/> 從 BankInfoDB.bankPlace（5 碼縣市代碼）轉換，
        /// 轉換失敗（bankPlace 空白、或屬於金門/連江等未定義交換區的縣市）時兩者都是 0，
        /// SyncWithHeadBank 固定 "Y"。只新增缺的那幾筆，不覆蓋已存在的記錄。
        /// </summary>
        /// <remarks>
        /// 逐筆 SaveChangesAsync，不是整批 AddRange 後一次 SaveChangesAsync：BankInfoDB.Code 不像
        /// Ec02BranchDetails.BranchCode 一樣有唯一索引保證不重複，若清冊裡恰好有兩筆相同 7 碼 Code（或
        /// 任何一筆資料本身有問題，例如名稱逼近欄寬上限），整批一次送出會讓那一筆的例外（唯一索引衝突、
        /// SQL 字串截斷等）讓整個交易回滾，其餘本來沒問題的分行也會一筆都沒進去——這正是先前
        /// "ec02 rows are empty" 的成因。逐筆送出讓單一筆壞資料只跳過它自己，記錄到 log 供後續排查，
        /// 不會拖累其他本來可以成功的分行。
        /// </remarks>
        private static async Task SeedEc02Async(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var logger = app.Logger;

            try
            {
                var banks = await db.BankInfoDBs.ToListAsync();
                var existing = new HashSet<long>(await db.Ec02BranchDetails.Select(e => e.BranchCode).ToListAsync());

                // 同一個 7 碼 Code 若在 BankInfoDB 清冊裡重複出現，只取第一筆——避免兩筆相同 BranchCode
                // 一起送出時撞上 Ec02BranchDetails 的唯一索引。
                var candidates = banks
                    .Where(b => !string.IsNullOrWhiteSpace(b.Code) && b.Code.Length == 7 && b.Code.All(char.IsDigit))
                    .GroupBy(b => b.Code)
                    .Select(g => g.First())
                    .Where(b => !existing.Contains(long.Parse(b.Code)))
                    .ToList();

                var inserted = 0;
                foreach (var b in candidates)
                {
                    var headCode3 = b.Code.Substring(0, 3);

                    long cityCode = 0;
                    long exchangeZoneCode = 0;
                    if (!string.IsNullOrWhiteSpace(b.bankPlace) && long.TryParse(b.bankPlace, out var parsedCity))
                    {
                        cityCode = parsedCity;
                        if (BankCodeConverter.TryConvert5To2(b.bankPlace, out var twoDigit) && !string.IsNullOrEmpty(twoDigit) && long.TryParse(twoDigit, out var parsedZone))
                            exchangeZoneCode = parsedZone;
                    }

                    var branchShortName = b.Name ?? "";
                    if (branchShortName.Length > 40)
                    {
                        branchShortName = branchShortName.Substring(0, 40);
                    }

                    var entity = new Ec02BranchDetailDB
                    {
                        BranchCode = long.Parse(b.Code),
                        HeadBankCode = long.Parse(headCode3 + "0000"),
                        BranchShortName = branchShortName,
                        ActivateDate = null,
                        DeactivateDate = null,
                        ExchangeZoneCode = exchangeZoneCode,
                        CityCode = cityCode,
                        SyncWithHeadBank = "Y",
                    };

                    db.Ec02BranchDetails.Add(entity);
                    try
                    {
                        await db.SaveChangesAsync();
                        inserted++;
                    }
                    catch (Exception rowEx)
                    {
                        db.Entry(entity).State = EntityState.Detached;
                        logger.LogError(rowEx, "EC02 seed: skipped BankInfoDB.Code={Code} (BranchCode={BranchCode}) - {Message}", b.Code, entity.BranchCode, rowEx.Message);
                    }
                }

                if (candidates.Count == 0)
                {
                    logger.LogInformation("EC02 seed: all branch codes derived from BankInfoDB already present, nothing to insert.");
                }
                else if (inserted == candidates.Count)
                {
                    logger.LogInformation("EC02 seed: inserted {Count} missing branch row(s) derived from BankInfoDB.", inserted);
                }
                else
                {
                    logger.LogWarning("EC02 seed: inserted {Inserted} of {Total} candidate row(s) derived from BankInfoDB; see preceding per-row errors for the rest.", inserted, candidates.Count);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "EC02 seed failed; Ec02BranchDetails may be incomplete.");
            }
        }

        /// <summary>
        /// Idempotent startup seed for EC04（交易回應代碼檔）：把 <see cref="EcMessageCodeSeedData.All"/>
        /// 裡尚未存在於 Ec04ErrorCodeDetails 資料表的筆數（以自然鍵 TxCategoryCode+StatusCode+TxErrorCode
        /// 判斷）補進去。每次啟動都安全可重複執行；EcMessageCodeSeedData.All 之後若新增筆數，下次啟動會
        /// 自動補上新的那幾筆，不會動到既有資料列（Id 等 EF 欄位）。
        /// </summary>
        private static async Task SeedEc04Async(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var logger = app.Logger;

            try
            {
                var existingKeys = await db.Ec04ErrorCodeDetails
                    .Select(e => new { e.TxCategoryCode, e.StatusCode, e.TxErrorCode })
                    .ToListAsync();
                var existing = new HashSet<string>(
                    existingKeys.Select(e => $"{e.TxCategoryCode}|{e.StatusCode}|{e.TxErrorCode}"));

                var missing = EcMessageCodeSeedData.All
                    .Where(entry => !existing.Contains($"{entry.TxCategoryCode}|{entry.StatusCode}|{entry.TxErrorCode}"))
                    .Select(entry => new Ec04ErrorCodeDetailDB
                    {
                        TxCategoryCode = entry.TxCategoryCode,
                        StatusCode = entry.StatusCode,
                        TxErrorCode = entry.TxErrorCode,
                        Description = entry.Description,
                    })
                    .ToList();

                if (missing.Count > 0)
                {
                    db.Ec04ErrorCodeDetails.AddRange(missing);
                    await db.SaveChangesAsync();
                    logger.LogInformation("EC04 seed: inserted {Count} missing row(s) out of {Total} in EcMessageCodeSeedData.All.", missing.Count, EcMessageCodeSeedData.All.Count);
                }
                else
                {
                    logger.LogInformation("EC04 seed: all {Total} row(s) already present, nothing to insert.", EcMessageCodeSeedData.All.Count);
                }
            }
            catch (Exception ex)
            {
                // Do not stop application startup because of a seeding failure; log and continue.
                logger.LogError(ex, "EC04 seed failed; Ec04ErrorCodeDetails may be incomplete.");
            }
        }

        /// <summary>
        /// Idempotent startup seed for EC06（交換區碼檔）：把 <see cref="EcZoneAndCitySeedData.ExchangeZones"/>
        /// 裡尚未存在於 Ec06ExchangeZoneDetails 資料表的筆數（以自然鍵 (ExchangeZoneCode, ExchangeZoneName)
        /// 複合鍵判斷）補進去。每次啟動都安全可重複執行；與 <see cref="SeedEc04Async"/> 同一套做法。
        /// </summary>
        private static async Task SeedEc06Async(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var logger = app.Logger;

            try
            {
                // BUG FIX (2026-10-29, updated again): EcZoneAndCitySeedData.ExchangeZones is now one
                // row PER CITY, so the same ExchangeZoneCode legitimately repeats across several rows
                // (e.g. "01" appears 4 times) - the natural key was widened to the composite
                // (ExchangeZoneCode, ExchangeZoneName) in Identity_DbContext.OnModelCreating (matching
                // Ec06ExchangeZoneDetailsController's own Create/Update duplicate checks). This
                // dedup check was still keying `existing` on ExchangeZoneCode alone - once the DB has
                // ONE row for code "01", existing.Contains("01") would have been true for every OTHER
                // "01" city too, so they'd be wrongly treated as "already present" and silently never
                // seeded. Switched to a HashSet of (Code, Name) tuples so dedup matches the real natural
                // key; EcZoneAndCitySeedData.ExchangeZones has no duplicate (Code, Name) pairs itself,
                // so this also means AddRange+SaveChangesAsync below no longer violates the composite
                // unique index on a first run.
                var existing = new HashSet<(string Code, string Name)>(
                    (await db.Ec06ExchangeZoneDetails
                        .Select(e => new { e.ExchangeZoneCode, e.ExchangeZoneName })
                        .ToListAsync())
                    .Select(e => (e.ExchangeZoneCode, e.ExchangeZoneName)));

                var missing = EcZoneAndCitySeedData.ExchangeZones
                    .Where(zone => !existing.Contains((zone.Code, zone.Name)))
                    .Select(zone => new Ec06ExchangeZoneDetailDB
                    {
                        ExchangeZoneCode = zone.Code,
                        ExchangeZoneName = zone.Name,
                    })
                    .ToList();

                if (missing.Count > 0)
                {
                    db.Ec06ExchangeZoneDetails.AddRange(missing);
                    await db.SaveChangesAsync();
                    logger.LogInformation("EC06 seed: inserted {Count} missing row(s) out of {Total} in EcZoneAndCitySeedData.ExchangeZones.", missing.Count, EcZoneAndCitySeedData.ExchangeZones.Count);
                }
                else
                {
                    logger.LogInformation("EC06 seed: all {Total} row(s) already present, nothing to insert.", EcZoneAndCitySeedData.ExchangeZones.Count);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "EC06 seed failed; Ec06ExchangeZoneDetails may be incomplete.");
            }
        }

        /// <summary>
        /// Idempotent startup seed for EC07（縣市代碼檔）：把 <see cref="EcZoneAndCitySeedData.Cities"/>
        /// 裡尚未存在於 Ec07CityCodeDetails 資料表的筆數（以自然鍵 CityCode 判斷）補進去。
        /// 每次啟動都安全可重複執行；與 <see cref="SeedEc04Async"/> 同一套做法。
        /// </summary>
        private static async Task SeedEc07Async(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Identity_DbContext>();
            var logger = app.Logger;

            try
            {
                var existing = new HashSet<long>(
                    await db.Ec07CityCodeDetails.Select(e => e.CityCode).ToListAsync());

                var missing = EcZoneAndCitySeedData.Cities
                    .Where(city => !existing.Contains(city.Code))
                    .Select(city => new Ec07CityCodeDetailDB
                    {
                        CityCode = city.Code,
                        CityName = city.Name,
                    })
                    .ToList();

                if (missing.Count > 0)
                {
                    db.Ec07CityCodeDetails.AddRange(missing);
                    await db.SaveChangesAsync();
                    logger.LogInformation("EC07 seed: inserted {Count} missing row(s) out of {Total} in EcZoneAndCitySeedData.Cities.", missing.Count, EcZoneAndCitySeedData.Cities.Count);
                }
                else
                {
                    logger.LogInformation("EC07 seed: all {Total} row(s) already present, nothing to insert.", EcZoneAndCitySeedData.Cities.Count);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "EC07 seed failed; Ec07CityCodeDetails may be incomplete.");
            }
        }






        static private void AddRoot(WebApplication app)
        {
            var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
            using (var scope = scopeFactory.CreateScope())
            {
                var _roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var _userManager = scope.ServiceProvider.GetRequiredService<UserManager<Custom_IdentityUser>>();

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
                string ssp = "REDACTED_CONFIGURE_LOCALLY";
                Custom_IdentityUser user = _userManager.FindByNameAsync(NewUser.UserName).Result;
                //增加roles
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

                //給使用者Roles
                var r = _userManager.AddToRoleAsync(user, "user").Result;
                r = _userManager.AddToRoleAsync(user, "uu").Result;
                r = _userManager.AddToRoleAsync(user, "super").Result;
                r = _userManager.AddToRoleAsync(user, "JWTRefresh").Result;
                //變更密碼
                // _userManager.RemovePasswordAsync(user);
                //await _userManager.AddPasswordAsync(user, Password);
            }
        }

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