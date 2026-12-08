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
using NIECheck.Services;
using NIECheck.Services;
using NIECheckCommon.Common;
using NIECheckCommon.Data;
using NIGateV3._1.Common;
using NIGateV3._1.Common.Spire.pdf;
using NIGateV3._1.Identity;
using NLog; // ✅ 加入這個
using NLog.Web;
using Spire.Pdf.License;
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

        public static void Main(string[] args)
        {
            var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

            try
            {
                logger.Info("========================================");
                logger.Info("Application Starting Up");
                logger.Info("========================================");
               
                LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");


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
                  options.UseSqlServer());


                builder.Services.Configure<ApiBehaviorOptions>(options =>
                {
                    options.SuppressModelStateInvalidFilter = true;
                });

                builder.Services.AddSingleton<IRedisHelper, RedisHelper>();
                builder.Services.AddSingleton<BranchDataService>();

                builder.Services.AddScoped<INIDictionaryService, NIDictionaryService>();
                //builder.Services.AddScoped<INIPDFHelper, NIPDFHelper>();
                builder.Services.AddScoped<ILoginService, LoginService>();
                builder.Services.AddScoped<IAccountService, AccountService>();

                builder.Services.AddScoped<ISpireService, SpireService>();
                builder.Services.AddSingleton<IYTBConfig, YTBConfig>();

                builder.Services.AddHttpContextAccessor();

                // ✅ 第三步：註冊 NLog.Logger 為 Singleton（供 IssueController 使用）
                builder.Services.AddSingleton(NLog.LogManager.GetCurrentClassLogger());

                builder.Services.AddIdentity<Custom_IdentityUser, IdentityRole>()
               .AddEntityFrameworkStores<Identity_DbContext>()
               .AddDefaultTokenProviders();

                builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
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


                builder.Services.AddMemoryCache();
                builder.Services.AddScoped<SwaggerPdfGenerator>();

                // ✅ 註冊 ERD 生成器服務
                builder.Services.AddScoped<ErdGeneratorService>();


                builder.Services.AddScoped<ErdGeneratorServiceSingle<Identity_DbContext>>();
                // Register enhanced single DbContext version
                builder.Services.AddScoped<ErdGeneratorServiceSingleEnhanced<Identity_DbContext>>();

                // Register table view service
                builder.Services.AddScoped<ErdGeneratorServiceTableView<Identity_DbContext>>();

                // Register combined service
                builder.Services.AddScoped<ErdGeneratorServiceCombined<Identity_DbContext>>();



                // Add these settings
                builder.Services.Configure<KestrelServerOptions>(options =>
                {
                    options.Limits.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
                    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
                });


                builder.Services.AddHostedService<TokenRefreshBackgroundService>();

                builder.Services.Configure<IISServerOptions>(options =>
                {
                    options.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
                });

                var app = builder.Build();

                AddRoot(app);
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
                    
                    app.UseSwaggerUI(c =>
                    {
                        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NIECheck API V1");
                    });
                    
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