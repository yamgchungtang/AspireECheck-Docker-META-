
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
using Fido2NetLib;
using MicroElements.Swashbuckle.FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
//using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MongoDB.Driver;
using Newtonsoft.Json;
using NIAdminV1.Common;
//using NIAdminV1.Common.Spire.pdf;
using NIAdminV1.Controllers;
using NIAdminV1.Identity;
using NLog.Web;
using Quartz;
using Spire.Pdf.License;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;
using System.Text;
//using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using YTBUserInfo;
#endregion using at the template

#region Add additional using in this region
#endregion Add additional using in this region

namespace NIAdminV1
{
    /// <summary>
    /// 
    /// </summary>
    public class Program
    {
        public static async Task Main(string[] args)
        {
            LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");


            MySetting mySetting = new();

            //var builder1 = WebApplication.CreateBuilder(args);
            //var app1 = builder1.Build();
            //app1.UseMiddleware<JwtMiddleware>();
            //app1.Run();

            var builder = WebApplication.CreateBuilder(args);

            //// ========== 加入 Aspire ServiceDefaults ==========
            //builder.AddServiceDefaults();

            #region quartz schedule 
            // Add Quartz services
            builder.Services.AddQuartz(q =>
                {
                    // Add the job and trigger
                    //q.UseMicrosoftDependencyInjectionJobFactory(); // no need
                    //----------//----------//----------//----------//
                    //var jobKey = new JobKey("LogOffJob");


                    //q.AddJob<NIAdminV1.Common.LogOffJob>(opts => opts.WithIdentity(jobKey));

                    //q.AddTrigger(opts => opts.ForJob(jobKey) // Link to the LogOffJob
                    //                         .WithIdentity("LogOffJobTrigger").WithSimpleSchedule(schedule => schedule.WithIntervalInMinutes(10)
                    //                                                                                                  .RepeatForever()));
                }
            );

            builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

            // Register the ScheduledJob with DI
            builder.Services.AddScoped<ScheduledJob>();

            // Register your controllers or services
            builder.Services.AddScoped<LoginController>(); // Replace with your actual controller
            //builder.Services.AddScoped<erdsController>();
            #endregion quartz schedule 

            #region DI of cinfigurtion 20230614
            var config = builder.Configuration;
            builder.Services.AddSingleton<IConfiguration>(config);
            #endregion  DI of cinfigurtion
            //var str = builder.Configuration.GetConnectionString("Identity_Connection");


            builder.Services.AddDbContext<Identity_DbContext>(options =>
              options.UseSqlServer());
            //builder.Services.AddDbContext<MegaContext>(options =>
            //  options.UseSqlServer()); //20250223_博士
            //builder.Services.AddDbContext<MegaContext>(options =>
            //  options.UseSqlServer()); //20250223_博士


            //builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
            //{
            //    var config = sp.GetRequiredService<IConfiguration>();
            //    var redisConnection = config.GetConnectionString("cache"); // or "Cache"
            //    return ConnectionMultiplexer.Connect(redisConnection);
            //});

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





            //mongo  inject by aspire
            var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDb");
            builder.Services.AddSingleton<IMongoClient>(sp =>
            {
                return new MongoClient(mongoConnectionString);
            });
            // Optional: register a repository service
            builder.Services.AddScoped<IUserRepository, MongoUserRepository>();
            //mongo

            //keydb for caching
            //var host = builder.Configuration["KeyDb:Host"];
            //var port = builder.Configuration["KeyDb:Port"];
            //var password = builder.Configuration["KeyDb:Password"];

            //builder.Services.AddStackExchangeRedisCache(options =>
            //{
            //    options.Configuration = $"{host}:{port},password={password}";
            //});
            // inject IDistributedCache
            // <no caching>

            //builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
            //{
            //    var config = builder.Configuration;
            //    var host = config["KeyDb:Host"];
            //    var port = config["KeyDb:Port"];
            //    var password = config["KeyDb:Password"];

            //    var options = ConfigurationOptions.Parse($"{host}:{port}");
            //    options.Password = password;
            //    options.AllowAdmin = true;

            //    return ConnectionMultiplexer.Connect(options);
            //});
            //inject IConnectionMultiplexer

            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";
            });

            builder.Services.AddScoped<IRedisHelper, RedisHelper>();
            //builder.Services.AddTransient<INICacheSynonymClient, NICacheSynonymClient>();
            builder.Services.AddScoped<INIDictionaryService, NIDictionaryService>();
            //builder.Services.AddScoped<INIPDFHelper, NIPDFHelper>();
            builder.Services.AddScoped<ILoginService, LoginService>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            //builder.Services.AddScoped<IDecisionService, DecisionService>(); //20240820_David
            
            //builder.Services.AddScoped<IInboundShared, InboundShared>();


            //builder.Services.AddScoped<ISpireService, SpireService>();

            //builder.Services.AddScoped<INISoftRequestService, NISoftRequestService>();

            builder.Services.AddSingleton<IYTBConfig, YTBConfig>();

            builder.Services.AddHttpContextAccessor();

            builder.Services.AddIdentity<Custom_IdentityUser, IdentityRole>()
           .AddEntityFrameworkStores<Identity_DbContext>()
           .AddDefaultTokenProviders();

            // FIDO2/passkey registration + step-up authentication (see Identity/Models/
            // WebAuthnCredential.cs and SigningIntent.cs). Config under the "Fido2"
            // section of appsettings.json.
            builder.Services.AddFido2(options =>
            {
                options.ServerDomain = builder.Configuration["Fido2:ServerDomain"];
                options.ServerName = builder.Configuration["Fido2:ServerName"];
                options.Origins = builder.Configuration.GetSection("Fido2:Origins").Get<HashSet<string>>() ?? new HashSet<string>();
            });

            // Same ordering issue as NIBankECheck/Program.cs: AddIdentity<>() just above already called
            // AddAuthentication(IdentityConstants.ApplicationScheme) internally, claiming DefaultScheme for
            // Identity's own cookie scheme. This AddAuthentication(...) call only set DefaultAuthenticateScheme
            // to JwtBearer, leaving DefaultChallengeScheme unset (so it fell back to that cookie DefaultScheme).
            // Result: a valid token authenticates fine, but the moment it fails (missing/expired/invalid), the
            // challenge went through the COOKIE scheme instead of JwtBearer - a redirect to "/Account/Login"
            // (forced to a bare 401 for API-style requests, Location header intact) that never runs
            // JwtBearerEvents.OnChallenge below, so the {errorCode,message} envelope callers rely on for
            // refresh-vs-relogin decisions was never sent. This is why some controllers here (LoginController,
            // OrganizationController, PasskeyController, SequentialSigningController) already pin
            // [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] explicitly - but
            // AccountController's bare [Authorize] actions were left exposed to the same bug. No Razor
            // Views/cookie-based authorization exist in this project (AddIdentity/SignInManager are only used
            // for password verification before issuing a JWT), so it's safe to pin every default scheme to
            // JwtBearer explicitly instead of patching each bare [Authorize] individually.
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
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Secret"]))
                };
                // 允許從 HttpOnly Cookie 讀取 JWT
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        // SignalR browser clients cannot set headers on a WebSocket: accept access_token on the hub path only.
                        if (string.IsNullOrWhiteSpace(context.Request.Headers.Authorization)
                            && context.HttpContext.Request.Path.StartsWithSegments(SigningHub.Path)
                            && context.Request.Query.TryGetValue("access_token", out var hubToken)
                            && !string.IsNullOrWhiteSpace(hubToken))
                        {
                            context.Token = hubToken;
                            context.HttpContext.Items["AuthTokenSource"] = "Query";
                            return Task.CompletedTask;
                        }

                        // 預設：先吃 Authorization Bearer
                        if (!string.IsNullOrWhiteSpace(context.Request.Headers.Authorization))
                        {
                            context.HttpContext.Items["AuthTokenSource"] = "Header";
                            return Task.CompletedTask;
                        }

                        // 無 Header 時，改吃 Cookie
                        if (context.Request.Cookies.TryGetValue("bc_access_token", out var cookieToken) &&
                            !string.IsNullOrWhiteSpace(cookieToken))
                        {
                            context.Token = cookieToken;
                            context.HttpContext.Items["AuthTokenSource"] = "Cookie";
                        }
                        else
                        {
                            context.HttpContext.Items["AuthTokenSource"] = "None";
                        }

                        return Task.CompletedTask;
                    },

                    // Same "make a 401 say why" behavior added to NIBankECheck's Program.cs - see that file
                    // for the full rationale. Added here as additional handlers on the SAME JwtBearerEvents
                    // instance (not a second options.Events = new JwtBearerEvents{...} assignment), since that
                    // would silently replace the OnMessageReceived cookie-fallback logic above.
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception is SecurityTokenExpiredException)
                        {
                            context.HttpContext.Items["NIAdminV1.JwtTokenExpired"] = true;
                        }
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();

                        var isExpired = context.AuthenticateFailure is SecurityTokenExpiredException
                            || (context.HttpContext.Items.TryGetValue("NIAdminV1.JwtTokenExpired", out var flag) && flag is true);

                        var result = new NIAdminV1.OutputModels.Result_Model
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
            builder.Services.AddControllers();

            // this is to avoid looping in Json serralization
            builder.Services.AddControllers().AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve);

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

            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Version = "Rev 1.0",
                    Title = "BorderCollie Admin API",
                    Description = "BorderCollie行政管理系統，包括身份驗證，權限管理，審核軌跡 202308010"
                });
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                c.IncludeXmlComments(xmlPath);

                c.OperationFilter<AppendAuthorizeToSummaryOperationFilter>();  // 20230327
                c.OperationFilter<SecurityRequirementsOperationFilter>(true, "Bearer");
                //c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                //{
                //    Description = "Standard Authorization header using the Bearer scheme (JWT). Example: \"bearer {token}\"",
                //    Name = "Authorization",
                //    In = ParameterLocation.Header,
                //    Type = SecuritySchemeType.ApiKey,
                //    Scheme = "Bearer"
                //});
                c.ExampleFilters();

                c.AddSecurityDefinition("Bearer",
                new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization"
                });

                c.AddSecurityRequirement(
                new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] {}
                    }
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

            builder.Services.AddHostedService<SchedulerInitializationService>();

            builder.Services.AddSingleton<AdfsTokenValidator>();

            // Sequential (multi-signer) organization signing: service, notifications (in-app + SignalR + e-mail),
            // bank hand-off client and the periodic expiry/reminder job.
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<ISigningNotifier, SigningNotifier>();
            builder.Services.AddScoped<SequentialSigningService>();
            // Was AddHostedService<SigningMaintenanceService>() (self-looping BackgroundService) - now a
            // plain scoped service, invoked externally via InternalMaintenanceController so niadminv1-api
            // can be scaled to multiple replicas without duplicate-firing the sweep. See
            // SigningNotifications.cs's SigningMaintenanceService for the full explanation.
            builder.Services.AddScoped<SigningMaintenanceService>();
            builder.Services.AddHttpClient("BankECheck", c =>
            {
                string baseUrl = builder.Configuration["BankECheck:BaseUrl"]
                    ?? throw new InvalidOperationException("缺少設定 BankECheck:BaseUrl（NIBankECheck 的基底網址）。");
                c.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                c.Timeout = TimeSpan.FromSeconds(60);
            });

            var app = builder.Build();

           

            await AddRootAsync(app);


            // Schedule jobs based on annotations
            //var scheduler = app.Services.GetRequiredService<ISchedulerFactory>().GetScheduler().Result;
            //var task = SchedulerHelper.ScheduleAnnotatedMethods(scheduler);
            //task.Wait();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();  // swagger ui may be slow. ignore it in production 
                app.UseSwaggerUI();
            }
            // 1. Must be early in the pipeline
            var forwardedOptions = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };
            // Uncomment if using Docker/external proxy:
            // forwardedOptions.KnownNetworks.Clear();
            // forwardedOptions.KnownProxies.Clear();

            app.UseForwardedHeaders(forwardedOptions);

            /* app.UseStaticFiles();*/// 20231210 Tang

            app.UseHttpsRedirection();

            app.UseAuthentication();

            app.UseMiddleware<JwtMiddleware>();

            app.UseAuthorization();
            app.UseSession();

            app.UseCors();
            app.MapControllers();
            app.MapHub<SigningHub>(SigningHub.Path);
            await app.RunAsync();

           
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
    }
}