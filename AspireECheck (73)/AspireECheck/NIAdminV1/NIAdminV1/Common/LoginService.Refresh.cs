using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.OutputModels;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NIAdminV1.Common;

public partial class LoginService
{
    private async Task<RefreshResult_Model> IssueExtended(Custom_IdentityUser user, List<Claim> claims)
    {
        bool canRefresh = (await _userManager.GetRolesAsync(user)).Contains("JWTRefresh");
        string token = CreateToken(claims, canRefresh ? "JWTRefresh" : "JWT");
        string refresh = canRefresh ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)) : "";
        var expires = canRefresh ? RefreshExpiry() : DateTimeOffset.UtcNow;
        user.RefreshToken = refresh;
        user.RefreshTokenExpiryTime = expires;
        var saved = await _userManager.UpdateAsync(user);
        if (!saved.Succeeded) throw new InvalidOperationException("Refresh credential persistence failed.");
        return ExtendedResult(token, refresh, expires);
    }

    /// <summary>驗證簽章、發行者、對象、帳號及 Session，再以條件更新保證憑證單次使用。</summary>
    public async Task<RefreshResult_Model> RefreshToken(TokenModel? model)
    {
        if (string.IsNullOrWhiteSpace(model?.AccessToken) || string.IsNullOrWhiteSpace(model.RefreshToken))
            return Failure("3", "缺少更新憑證");
        try
        {
            string secret = _config["JWT:Secret"] ?? "";
            string issuer = _config["JWT:ValidIssuer"] ?? "";
            string audience = _config["JWT:ValidAudience"] ?? "";
            if (Encoding.UTF8.GetByteCount(secret) < 32 || issuer == "" || audience == "")
                throw new InvalidOperationException("Invalid JWT validation configuration.");
            var principal = new JwtSecurityTokenHandler().ValidateToken(model.AccessToken, new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = issuer,
                ValidateAudience = true, ValidAudience = audience,
                ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256], RequireExpirationTime = true,
                // 更新時 Access Token 可以過期；Refresh Token 本身仍必須有效。
                ValidateLifetime = false
            }, out _);
            string? username = principal.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Failure("2", "更新憑證無效");
            var user = await _userManager.FindByNameAsync(username);
            if (user is null || user.RefreshToken != model.RefreshToken || user.RefreshTokenExpiryTime <= DateTimeOffset.UtcNow ||
                !await _signInManager.CanSignInAsync(user) ||
                (_userManager.SupportsUserLockout && await _userManager.IsLockedOutAsync(user)) ||
                !((await _userManager.GetRolesAsync(user)).Contains("JWTRefresh")))
                return Failure("2", "更新憑證無效");
            if (_userManager.SupportsUserTwoFactor && await _userManager.GetTwoFactorEnabledAsync(user))
                return Failure("1", "需要雙重驗證，請重新登入");
            string? nonce = principal.FindFirst(JwtRegisteredClaimNames.Nonce)?.Value;
            // 舊的無 Session 更新憑證須重新登入，不再容許登出後繼續更新。
            if (string.IsNullOrWhiteSpace(nonce)) return Failure("2", "請重新登入");
            var claims = await CreateClaims(user);
            claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, nonce));
            string token = CreateToken(claims, "JWTRefresh");
            string replacement = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var expires = RefreshExpiry();
            var now = DateTimeOffset.UtcNow;
            // Session 檢查與憑證比較包含在同一 SQL UPDATE，防止重播／並行雙重更新。
            int count = await _context.Users.Where(u => u.Id == user.Id &&
                    u.RefreshToken == model.RefreshToken && u.RefreshTokenExpiryTime > now &&
                    _context.UserSessions.Any(s => s.UserId == u.Id && s.SessionId == nonce))
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.RefreshToken, replacement)
                    .SetProperty(u => u.RefreshTokenExpiryTime, expires));
            return count == 1 ? ExtendedResult(token, replacement, expires) : Failure("2", "更新憑證無效");
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return Failure("2", "更新憑證無效");
        }
        catch (Exception ex)
        {
            _logger.Error("LoginService.RefreshToken failed ({0}).", ex.GetType().Name);
            return Failure("9", "系統出錯，請通知管理員");
        }
    }

    private DateTimeOffset RefreshExpiry()
    {
        int days = ReadInt("JWTRefresh:RefreshTokenValidityInDays", 0);
        if (days == 0) throw new InvalidOperationException("Invalid refresh lifetime.");
        return DateTimeOffset.UtcNow.AddDays(days);
    }

    private static RefreshResult_Model ExtendedResult(string token, string refresh, DateTimeOffset expires) => new()
    {
        errorCode = "0", message = "登入成功", token = token, refreshToken = refresh,
        expiration = expires, expirationString = expires.ToString("yyyyMMddHHmmssfff")
    };
}
