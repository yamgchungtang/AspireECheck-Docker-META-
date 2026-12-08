
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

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


    public class JwtMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<JwtMiddleware> _logger;

        public JwtMiddleware(RequestDelegate next, ILogger<JwtMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // BUGFIX: this used to be .Replace("Bearer ", "") (with a trailing space) - a header of
            // exactly "Bearer" (no space, no token - what a client sends when it has no cached token at
            // all, e.g. AuthenticationHeaderValue("Bearer", null)) doesn't contain "Bearer " with a
            // trailing space, so Replace() was a no-op and left token == "Bearer" itself. That's non-empty,
            // so it passed the `token != ""` check below and got handed straight to
            // JwtSecurityTokenHandler.ReadJwtToken("Bearer"), which throws SecurityTokenMalformedException
            // ("CanReadToken() returned false") - an exception this middleware never caught, crashing the
            // ENTIRE request with an unhandled 500 for every single endpoint whenever a caller had no (or a
            // malformed/expired/garbage) token, instead of just skipping best-effort claims extraction and
            // letting the request continue (any real auth/authorization requirement downstream is enforced
            // elsewhere - this middleware only opportunistically stashes username/aud into context.Items).
            var authHeader = context.Request.Headers["Authorization"].ToString();
            var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? authHeader.Substring("Bearer ".Length).Trim()
                : authHeader.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : authHeader.Trim();

            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var handler = new JwtSecurityTokenHandler();
                    if (handler.CanReadToken(token))
                    {
                        var decodedToken = handler.ReadJwtToken(token);
                        var username = decodedToken.Claims.FirstOrDefault(c => c.Type == "unique_name")?.Value;
                        var aud = decodedToken.Claims.FirstOrDefault(c => c.Type == "aud")?.Value;
                        context.Items["username"] = username;
                        context.Items["aud"] = aud;
                    }
                    else
                    {
                        _logger.LogWarning("JwtMiddleware: Authorization header did not contain a well-formed JWT - skipping best-effort claims extraction.");
                    }
                }
                catch (Exception ex)
                {
                    // Defense in depth: CanReadToken() already guards the common case, but don't let any
                    // other unexpected exception from token parsing take the whole pipeline down either.
                    _logger.LogWarning(ex, "JwtMiddleware: failed to parse Authorization token - skipping best-effort claims extraction.");
                }
            }

            await _next(context);
        }
    }

}







///  app.UseMiddleware<JwtMiddleware>();
