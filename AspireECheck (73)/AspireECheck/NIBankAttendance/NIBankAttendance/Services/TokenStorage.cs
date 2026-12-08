using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace NIBankAttendance.Services
{
    /// <summary>
    /// 使用 Windows DPAPI 加密儲存 Token
    /// 加密資料只有同一 Windows 使用者才能解密
    /// </summary>
    public class TokenStorage
    {
        private static readonly string StoragePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AttendanceApp", "tokens.dat");

        // ── 儲存 ─────────────────────────────────────────────────
        public void SaveTokens(string accessToken, string refreshToken, DateTime expiresAt, string userName, string? companyCode)
        {
            var data = new TokenData
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt,
                Username = userName,
               Companycode = companyCode
            };

            var json = JsonSerializer.Serialize(data);
            var plainBytes = Encoding.UTF8.GetBytes(json);

            // ✅ 移除具名參數 entropy，改用位置參數
            var encrypted = ProtectedData.Protect(
                plainBytes,
                null,
                DataProtectionScope.CurrentUser);

            Directory.CreateDirectory(Path.GetDirectoryName(StoragePath)!);
            File.WriteAllBytes(StoragePath, encrypted);
        }

        // ── 讀取 ─────────────────────────────────────────────────
        public TokenData? LoadTokens()
        {
            if (!File.Exists(StoragePath)) return null;

            try
            {
                var encrypted = File.ReadAllBytes(StoragePath);

                // ✅ 移除具名參數 entropy，改用位置參數
                var plainBytes = ProtectedData.Unprotect(
                    encrypted,
                    null,
                    DataProtectionScope.CurrentUser);

                var json = Encoding.UTF8.GetString(plainBytes);
                return JsonSerializer.Deserialize<TokenData>(json);
            }
            catch
            {
                // 檔案損毀或被其他使用者存取 → 清除
                ClearTokens();
                return null;
            }
        }

        // ── 清除（登出時使用）────────────────────────────────────
        public void ClearTokens()
        {
            if (File.Exists(StoragePath))
                File.Delete(StoragePath);
        }

        // ── Access Token 是否過期 ────────────────────────────────
        public bool IsAccessTokenExpired()
        {
            var data = LoadTokens();
            if (data is null) return true;
            return DateTime.UtcNow >= data.ExpiresAt.AddMinutes(-1); // 提前 1 分鐘更新
        }
    }

    public class TokenData
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Companycode { get; set; } = string.Empty;
    }
}
