using NLog;

namespace FCB_BroadCast_Api.Common
{
    public class MySetting
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private string _ApiUrl = "";
        private string _RedisUrl = "";
        public MySetting()
        {
            GetApiUrl();
            GetRedisUrl();
        }

        public string ApiUrl
        {
            get
            {
                return _ApiUrl;
            }
        }

        public string RedisUrl
        {
            get
            {
                return _RedisUrl;

            }
        }
        private void GetApiUrl()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json");
            var config = builder.Build();
            foreach (var provider in config.Providers)
            {
                provider.TryGet("ServerIp:Jboss", out _ApiUrl);
            }
            if (_ApiUrl == "")
                _logger.Error("MySetting:找不到ApiUrl");
        }

        private void GetRedisUrl()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json");
            var config = builder.Build();
            foreach (var provider in config.Providers)
            {
                provider.TryGet("ServerIp:Redis", out _RedisUrl);
            }
            if (_ApiUrl == "")
                _logger.Error("MySetting:找不到RedisUrl");
        }
        //End
    }
}
