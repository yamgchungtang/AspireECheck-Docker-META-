using Microsoft.DotNet.Scaffolding.Shared;
using NLog;
using StackExchange.Redis;

namespace NIGateV3._1.Common
{
    /// <summary>
    /// 
    /// </summary>
    public class MySetting
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly IYTBConfig _ytbConfig;
        private readonly IConfiguration _configuration;
        private string _ApiUrl = "";
        private string? IsDebug = "1";
        private IRedisHelper? _redisHelper = null;
        // Process-wide singleton - see the matching comment in NIECheck MySetting.cs: without
        // this, GetRedisHelp() opened a brand-new ConnectionMultiplexer every time a MySetting was
        // constructed (twice per TraceAttribute instance - 100+ live, never-disposed connections
        // app-wide), which is exactly what caused the socket IOException flood after this fix first
        // shipped.
        private static readonly object _redisHelperLock = new object();
        private static IRedisHelper? _sharedRedisHelper;
        private string _traceMode = "";

        private string machineName = "";  // returns the computer's NetBIOS name
        private string FQDN = "";  // By adding a domain suffix to the hostname you can resolve your computer's IP address across LANs / on the internet.

        /// <summary>
        /// Dictionary for PasswordContrains
        /// </summary>
        public Dictionary<string, string>? MapPasswordConstraints { get; set; } = new();
        /// <summary>
        /// Dictionary for UsernameContrains
        /// </summary>
        public Dictionary<string, string>? MapUsernameConstraints = new();
        /// <summary>
        /// Dictionary for AccountLockout
        /// </summary>
        public Dictionary<string, string>? MapAccountLockout = new();

        /// <summary>
        /// 
        /// </summary>
        public MySetting()
        {
            //var builder = new ConfigurationBuilder()
            //       .SetBasePath(Directory.GetCurrentDirectory())
            //       .AddJsonFile("appsettings.json");

            //_configuration = builder.Build();


            var builder = new ConfigurationBuilder()
                   .SetBasePath(Directory.GetCurrentDirectory())
                   .AddJsonFile("appsettings.json");
            _configuration = builder.Build();

            _ytbConfig = new YTBConfig(_configuration);
            //  


            GetApiUrl();
            GetPasswordConstraints();
            GetUsernameConstraints();
            GetAccountLockoutConstraints();
            GetRedisHelp();
            GetTraceMode();

            machineName = System.Environment.MachineName;  // returns the computer's NetBIOS name

            FQDN = System.Net.Dns.GetHostName();  // By adding a domain suffix to the hostname you can resolve your computer's IP address across LANs / on the internet.

            //_ytbConfig = ytbConfig;
        }
        /// <summary>
        /// 
        /// </summary>
        public string ApiUrl
        {
            get
            {
                return _ApiUrl;
            }
        }

        /// <summary>
        /// The Redis connection used by TraceAttribute (see Common/ActionFilter.cs) for its
        /// Redis-marker trace modes. Ported from NIAdminV1's MySetting, but actually wired up here
        /// (NIAdminV1's own GetRedisHelp() is commented out there, so its redisHelper is always
        /// null) since this project already has a working RedisHelper(IYTBConfig) constructor.
        /// </summary>
        public IRedisHelper? redisHelper
        {
            get
            {
                return _redisHelper;
            }
        }

        public string traceMode
        {
            get
            {
                return _traceMode;
            }
        }

        private void GetRedisHelp()
        {
            if (_sharedRedisHelper == null)
            {
                lock (_redisHelperLock)
                {
                    if (_sharedRedisHelper == null)
                    {
                        try
                        {
                            string? redisConnection = _configuration.GetConnectionString("cache")
                                                     ?? _configuration["ConnectionStrings:cache"]
                                                     ?? _configuration["RedisConnection"]
                                                     ?? _configuration["RedisIP"]
                                                     ?? _configuration["Redis:Configuration"];

                            if (string.IsNullOrWhiteSpace(redisConnection))
                            {
                                _logger.Error("MySetting.GetRedisHelp: Redis connection string not found (checked " +
                                    "ConnectionStrings:cache, RedisConnection, RedisIP, Redis:Configuration) - redisHelper left null.");
                            }
                            else
                            {
                                var options = StackExchange.Redis.ConfigurationOptions.Parse(redisConnection, true);
                                options.AllowAdmin = true;
                                IConnectionMultiplexer redis = ConnectionMultiplexer.Connect(options);
                                _sharedRedisHelper = new RedisHelper(_ytbConfig, redis);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Error("MySetting.GetRedisHelp failed: " + ex.ToString());
                        }
                    }
                }
            }
            _redisHelper = _sharedRedisHelper;
        }

        private void GetTraceMode()
        {
            _traceMode = _ytbConfig["TraceMode"];
        }

        private void GetPasswordConstraints()
        {
            if (_ytbConfig["UsingYTBConfig"] == "0")
            {
                var builder = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json");
                var config = builder.Build();
                foreach (var provider in config.Providers)
                {
                    provider.TryGet("PasswordConstraints:RequiredLength", out IsDebug);
                    MapPasswordConstraints?.Add("RequiredLength", IsDebug ?? "8");
                    provider.TryGet("PasswordConstraints:RequiredUniqueChars", out IsDebug);
                    MapPasswordConstraints?.Add("RequiredUniqueChars", IsDebug ?? "1");
                    provider.TryGet("PasswordConstraints:RequireNonAlphanumeric", out IsDebug);
                    MapPasswordConstraints?.Add("RequireNonAlphanumeric", IsDebug ?? "true");
                    provider.TryGet("PasswordConstraints:RequireLowercase", out IsDebug);
                    MapPasswordConstraints?.Add("RequireLowercase", IsDebug ?? "false");
                    provider.TryGet("PasswordConstraints:RequireUppercase", out IsDebug);
                    MapPasswordConstraints?.Add("RequireUppercase", IsDebug ?? "true");
                    provider.TryGet("PasswordContrains:RequireDigit", out IsDebug);
                    MapPasswordConstraints?.Add("RequireDigit", IsDebug ?? "true");
                }
            }
            else
            {
                MapPasswordConstraints?.Add("RequiredLength", _ytbConfig["PasswordConstraints:RequiredLength"] ?? "8");
                MapPasswordConstraints?.Add("RequiredUniqueChars", _ytbConfig["PasswordConstraints:RequiredUniqueChars"] ?? "1");
                MapPasswordConstraints?.Add("RequireNonAlphanumeric", _ytbConfig["PasswordConstraints:RequireNonAlphanumeric"] ?? "true");
                MapPasswordConstraints?.Add("RequireUppercase", _ytbConfig["PasswordConstraints:RequireUppercase"] ?? "true");
                MapPasswordConstraints?.Add("RequireLowercase", _ytbConfig["PasswordConstraints:RequireLowercase"] ?? "false");
                MapPasswordConstraints?.Add("RequireDigit", _ytbConfig["PasswordContrains:RequireDigit"] ?? "true");

            }
        }

        private void GetUsernameConstraints()
        {
            if (_ytbConfig["UsingYTBConfig"] == "0")
            {
                var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
                var config = builder.Build();



                foreach (var provider in config.Providers)
                {
                    provider.TryGet("UsernameConstraints:RequireUniqueEmail", out IsDebug);
                    MapUsernameConstraints?.Add("RequireUniqueEmail", IsDebug ?? "false");
                    provider.TryGet("UsernameConstraints:AllowedCharacters", out IsDebug);
                    MapUsernameConstraints?.Add("AllowedCharacters", IsDebug ?? "abcdefghijklmnopqrstuvwxyz");

                }
            }
            else
            {
                MapUsernameConstraints?.Add("RequireUniqueEmail", _ytbConfig["UsernameConstraints:RequireUniqueEmail"] ?? "false");
                MapUsernameConstraints?.Add("AllowedCharacters", _ytbConfig["UsernameConstraints:AllowedCharacters"] ?? "abcdefghijklmnopqrstuvwxyz");
            }
        }

        private void GetAccountLockoutConstraints()
        {
            if (_ytbConfig["UsingYTBConfig"] == "0")
            {
                var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
                var config = builder.Build();
                foreach (var provider in config.Providers)
                {
                    provider.TryGet("AccountLockout:AllowedForNewUsers", out IsDebug);
                    MapAccountLockout?.Add("AllowedForNewUsers", IsDebug ?? "true");
                    provider.TryGet("AccountLockout:DefaultLockoutTimeSpan", out IsDebug);
                    MapAccountLockout?.Add("DefaultLockoutTimeSpan", IsDebug ?? "10");
                    provider.TryGet("AccountLockout:MaxFailedAccessAttempts", out IsDebug);
                    MapAccountLockout?.Add("MaxFailedAccessAttempts", IsDebug ?? "5");


                    provider.TryGet("AccountLockout:NIMaxIdleDaysAllowed", out IsDebug);
                    MapAccountLockout?.Add("NIMaxIdleDaysAllowed", IsDebug ?? "120");
                    provider.TryGet("AccountLockout:NIDoubleLoginAllowed", out IsDebug);
                    MapAccountLockout?.Add("NIDoubleLoginAllowed", IsDebug ?? "true");

                    provider.TryGet("AccountLockout:NIJWTContainRoles", out IsDebug);
                    MapAccountLockout?.Add("NIJWTContainRoles", IsDebug ?? "true");
                    provider.TryGet("AccountLockout:NIJWTContainClaims", out IsDebug);
                    MapAccountLockout?.Add("NIJWTContainClaims", IsDebug ?? "NoNI");

                    provider.TryGet("AccountLockout:NIRepeatPasswordAllowed", out IsDebug);
                    MapAccountLockout?.Add("NIRepeatPasswordAllowed", IsDebug ?? "false");

                }
            }
            else
            {
                MapAccountLockout?.Add("AllowedForNewUsers", _ytbConfig["AccountLockout:AllowedForNewUsers"] ?? "true");
                MapAccountLockout?.Add("DefaultLockoutTimeSpan", _ytbConfig["AccountLockout:DefaultLockoutTimeSpan"] ?? "10");
                MapAccountLockout?.Add("MaxFailedAccessAttempts", _ytbConfig["AccountLockout:MaxFailedAccessAttempts"] ?? "5");
                MapAccountLockout?.Add("NIMaxIdleDaysAllowed", _ytbConfig["AccountLockout:NIMaxIdleDaysAllowed"] ?? "120");
                MapAccountLockout?.Add("NIDoubleLoginAllowed", _ytbConfig["AccountLockout:NIDoubleLoginAllowed"] ?? "true");
                MapAccountLockout?.Add("NIJWTContainRoles", _ytbConfig["AccountLockout:NIJWTContainRoles"] ?? "true");
                MapAccountLockout?.Add("NIJWTContainClaims", _ytbConfig["AccountLockout:NIJWTContainClaims"] ?? "NoNI");
                MapAccountLockout?.Add("NIRepeatPasswordAllowed", _ytbConfig["AccountLockout:NIRepeatPasswordAllowed"] ?? "false");
            }
        }

        private void GetAll()
        {
            if (_ytbConfig["UsingYTBConfig"] == "0")
            {
                var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
                var config = builder.Build();

                var sections = config.GetChildren();
                foreach (var section in sections)
                {
                    var pairs = section.AsEnumerable(true);
                    foreach (var pair in pairs)
                    {
                        var key = pair.Key;
                        var value = pair.Value;
                        MapAccountLockout?.Add(key, value);
                    }
                }
            }
            else
            {

            }
            //var section = config.GetSection("AccountLockout");
            //var pairs = section.AsEnumerable(true);
            //foreach (var pair in pairs)
            //{
            //    var key = pair.Key;
            //    var value = pair.Value;
            //    MapAccountLockout?.Add(key, value);
            //}
        }

        private void GetApiUrl()
        {
            if (_ytbConfig["UsingYTBConfig"] == "0")
            {
                var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json");
                var config = builder.Build();
                foreach (var provider in config.Providers)
                {
                    provider.TryGet("ServerIp:IsDebug", out IsDebug);
                }
                foreach (var provider in config.Providers)
                {
                    if (IsDebug == "1")
                        provider.TryGet("ServerIp:Debug", out _ApiUrl);
                    else
                        provider.TryGet("ServerIp:IIS", out _ApiUrl);
                }
                if (_ApiUrl == "")
                    _logger.Error("MySetting:找不到ApiUrl");
            }
            else
            {
                if (_ytbConfig["ServerIp:IsDebug"] == "1")
                {
                    _ApiUrl = _ytbConfig["ServerIp:Debug"];
                }
                else
                {
                    _ApiUrl = _ytbConfig["ServerIp:IIS"];
                }
            }
        }
        //End
    }
}
