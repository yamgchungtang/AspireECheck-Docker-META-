using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace NIAdminV1.Common
{
    //public class AdfsTokenValidator
    //{
    //}

    // Common/AdfsTokenValidator.cs
    public class AdfsTokenValidator
    {
        private readonly ConfigurationManager<OpenIdConnectConfiguration> _configManager;
        private readonly string _issuer;
        private readonly string _clientId;

        public AdfsTokenValidator(IConfiguration config)
        {
            var authority = config["Adfs:Authority"]!.TrimEnd('/');   // e.g. https://adfs.yourcorp.local/adfs
            _issuer = authority;
            _clientId = config["Adfs:ClientId"]!;

            _configManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                $"{authority}/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever());
        }

        public async Task<ClaimsPrincipal> ValidateAsync(string idToken)
        {
            var oidcConfig = await _configManager.GetConfigurationAsync();
            var handler = new JwtSecurityTokenHandler();
            return handler.ValidateToken(idToken, new TokenValidationParameters
            {
                ValidIssuer = _issuer,
                ValidAudience = _clientId,
                IssuerSigningKeys = oidcConfig.SigningKeys,
                ValidateLifetime = true,
            }, out _);
        }
    }
}
