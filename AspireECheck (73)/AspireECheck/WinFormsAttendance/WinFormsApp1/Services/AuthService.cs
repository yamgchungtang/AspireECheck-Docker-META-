using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;

namespace WinFormsApp1.Services
{
    public class AuthService
    {
        private readonly HttpClient _http = new();
        private readonly TokenStorage _storage = new();
        private readonly string _apiBase;

        public AuthService(string apiBase)
        {
            _apiBase = apiBase;
        }

        public async Task<bool> LoginAsync(string username, string password)
        {
            try
            {
                var response = await _http.PostAsJsonAsync($"{_apiBase}/auth/login", new
                {
                    username,
                    password
                });

                if (!response.IsSuccessStatusCode) return false;

                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result is null) return false;

                _storage.SaveTokens(
                    result.AccessToken,
                    result.RefreshToken,
                    DateTime.UtcNow.AddSeconds(result.ExpiresIn));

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

            return await RefreshAsync();
        }

        private async Task<string?> RefreshAsync()
        {
            var data = _storage.LoadTokens();
            if (data is null) return null;

            try
            {
                var response = await _http.PostAsJsonAsync($"{_apiBase}/auth/refresh", new
                {
                    refreshToken = data.RefreshToken
                });

                if (!response.IsSuccessStatusCode)
                {
                    _storage.ClearTokens();
                    return null;
                }

                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result is null) return null;

                _storage.SaveTokens(
                    result.AccessToken,
                    result.RefreshToken,
                    DateTime.UtcNow.AddSeconds(result.ExpiresIn));

                return result.AccessToken;
            }
            catch
            {
                return null;
            }
        }

        public void Logout() => _storage.ClearTokens();

        public bool HasStoredTokens() => _storage.LoadTokens() is not null;
    }

    public class LoginResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
    }
}
