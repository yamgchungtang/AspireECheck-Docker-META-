using Microsoft.AnalysisServices;
using Microsoft.Extensions.Configuration;
using NIGateV3._1.OutputModels;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace NIBankAttendance.Services
{
    public class AuthService
    {
        private readonly HttpClient _http = new();
        private readonly TokenStorage _storage = new();
        private readonly string _apiBase;
        private readonly IConfiguration _config;
        public AuthService(IConfiguration configuration)
        {
            _config = configuration;
            _apiBase = _config["NIBankECheck"];
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            try
            {
                string uid = "";
                var response = await _http.PostAsJsonAsync($"{_apiBase}/api/Login/LoginEx", new
                {
                    uid,
                    username,
                    password
                });

                if (!response.IsSuccessStatusCode) return false;

                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result is null) return false;


                string companycode = await GetProperyValue(username, "companycode");

                //var response1 = await _http.PostAsJsonAsync($"{_apiBase}/api/Login/LoginEx", new
                //{
                //    uid,
                //    username,
                //    password
                //});

                _storage.SaveTokens(
                    result.token,
                    result.refreshToken,
                    result.expiration.DateTime,
                    username,
                    companycode
                    );

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string?> GetValidAccessTokenAsync()
        {
            if (!_storage.IsAccessTokenExpired())
                return _storage.LoadTokens()?.AccessToken;

            RefreshResult_Model? res = await RefreshAsync();

            return res?.token ?? null;
        }

        public async Task<RefreshResult_Model?> RefreshAsync()
        {
            var data = _storage.LoadTokens();
            if (data is null) return null;

            try
            {
                var response = await _http.PostAsJsonAsync($"{_apiBase}/api/Login/RefreshToken", new
                {
                    accessToken = data.AccessToken,
                    refreshToken = data.RefreshToken
                });

                if (!response.IsSuccessStatusCode)
                {
                    _storage.ClearTokens();
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<RefreshResult_Model>();
                if (result is null) return null;
                string companycode = await GetProperyValue(data.Username, "companycode");
                //_storage.SaveTokens(
                //    result.AccessToken,
                //    result.RefreshToken,
                //    DateTime.UtcNow.AddSeconds(result.ExpiresIn));
                if (result.errorCode == "0")
                {
                    _storage.SaveTokens(
                   result.token,
                   result.refreshToken,
                   result.expiration.DateTime,
                   data.Username,
                   companycode
                   );
                }
                return result;
            }
            catch
            {
                return null;
            }
        }

        public void Logout() => _storage.ClearTokens();

        public bool HasStoredTokens() => _storage.LoadTokens() is not null;

        public async Task<TokenData?> LoadTokensAsync()
        {
            var data = _storage.LoadTokens();
            if (data is null) return null;
            return data;
        }

        public class LoginResponse : RefreshResult_Model
        {
            //public string AccessToken { get; set; } = string.Empty;
            //public string RefreshToken { get; set; } = string.Empty;
            //public int ExpiresIn { get; set; }
        }

        public async Task<string?> GetProperyValue(string username, string propertyName)
        {
            var data = _storage.LoadTokens();
            if (data is null) return null;
            try
            {
                var response = await _http.GetAsync($"{_apiBase}/api/User/GetProperty?username={username}&propertyName={propertyName}");
                if (!response.IsSuccessStatusCode) return null;
                var result = await response.Content.ReadFromJsonAsync<string>();
                return result;
            }
            catch
            {
                return null;
            }
        }


        public async Task CreateAsync()
        {
            var data = _storage.LoadTokens();

            _http.DefaultRequestHeaders.Authorization =
                   new AuthenticationHeaderValue("Bearer", data.AccessToken);

        }
    }

    
}
