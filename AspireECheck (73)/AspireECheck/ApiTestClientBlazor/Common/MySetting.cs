using Microsoft.Extensions.Configuration;

namespace ApiTestClientBlazor.Common
{
    /// <summary>
    /// Simplified stand-in for BlazorAdminV3.Common.MySetting: resolves the NIAdminV1 base URL from
    /// appsettings.json's "NIAdminV1" key. The original class's password/username/account-lockout
    /// constraint plumbing (YTBConfig-backed) is not needed by anything in this project and was left out.
    /// </summary>
    public class MySetting
    {
        private readonly string _apiUrl;

        public MySetting()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .AddEnvironmentVariables()
                .Build();

            _apiUrl = config["NIAdminV1"] ?? "https://localhost:7130";
        }

        public string ApiUrl => _apiUrl;
    }
}
