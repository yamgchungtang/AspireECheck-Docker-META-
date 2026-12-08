using System.IdentityModel.Tokens.Jwt;

namespace NIAdminV1.Common;

/// <summary>只複製 JwtBearer 已驗證的身分，供既有稽核程式使用。</summary>
public class JwtMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Items["username"] = context.User.Identity.Name;
            context.Items["aud"] = context.User.FindFirst(JwtRegisteredClaimNames.Aud)?.Value;
            context.Items["nonce"] = context.User.FindFirst(JwtRegisteredClaimNames.Nonce)?.Value;
        }
        await next(context);
    }
}
