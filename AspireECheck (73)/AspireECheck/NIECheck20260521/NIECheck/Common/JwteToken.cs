
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;

namespace NIGateV3._1.Common
{
    //public class JwteToken
    //{
    //}

    //public class JwtMiddleware : IMiddleware
    //{
    //	public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    //	//public async Task InvokeAsync(HttpContext context, Func<Task> next)
    //	{
    //		var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    //		var handler = new JwtSecurityTokenHandler();
    //		var decodedToken = handler.ReadJwtToken(token);
    //		var username = decodedToken.Claims.FirstOrDefault(c => c.Type == "username")?.Value;
    //		context.Items["username"] = username;
    //		await next();
    //	}
    //}


    //public class JwtMiddleware
    //{
    //    private readonly RequestDelegate _next;

    //    public JwtMiddleware(RequestDelegate next)
    //    {
    //        _next = next;
    //    }

    //    public async Task InvokeAsync(HttpContext context)
    //    {
    //        var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    //        if (token != "")
    //        {
    //            var handler = new JwtSecurityTokenHandler();
    //            var decodedToken = handler.ReadJwtToken(token);
    //            var username = decodedToken.Claims.FirstOrDefault(c => c.Type == "unique_name")?.Value;
    //            var aud = decodedToken.Claims.FirstOrDefault(c => c.Type == "aud")?.Value;
    //            context.Items["username"] = username;
    //            context.Items["aud"] = aud;
    //        }
    //        await _next(context);
    //    }
    //}


    public class JwtMiddleware
    {
        private readonly RequestDelegate _next;

        public JwtMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // ✅ 加入診斷 logging
            var logger = context.RequestServices.GetRequiredService<ILogger<JwtMiddleware>>();
            logger.LogInformation("JwtMiddleware: Processing request {Method} {Path}",
                context.Request.Method, context.Request.Path);

            var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            if (token != "")
            {
                try
                {
                    var handler = new JwtSecurityTokenHandler();
                    var decodedToken = handler.ReadJwtToken(token);
                    var username = decodedToken.Claims.FirstOrDefault(c => c.Type == "unique_name")?.Value;
                    var aud = decodedToken.Claims.FirstOrDefault(c => c.Type == "aud")?.Value;
                    context.Items["username"] = username;
                    context.Items["aud"] = aud;

                    logger.LogDebug("JWT decoded: User={Username}, Aud={Aud}", username, aud);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "JWT decoding failed but allowing request to continue");
                    // ⚠️ 重要：即使失敗也要繼續！
                }
            }
            else
            {
                logger.LogDebug("No Authorization header found");
            }

            // ✅ 確保總是呼叫下一個 middleware
            logger.LogDebug("JwtMiddleware: Calling next middleware");
            await _next(context);

            logger.LogInformation("JwtMiddleware: Request completed with status {StatusCode}",
                context.Response.StatusCode);
        }
    }

}







///  app.UseMiddleware<JwtMiddleware>();
