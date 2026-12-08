
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;

namespace NIAdminV1.Common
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

        public JwtMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            if (token != "")
            {
                var handler = new JwtSecurityTokenHandler();
                var decodedToken = handler.ReadJwtToken(token);
                var username = decodedToken.Claims.FirstOrDefault(c => c.Type == "unique_name")?.Value;
                var aud = decodedToken.Claims.FirstOrDefault(c => c.Type == "aud")?.Value;
                var nonce = decodedToken.Claims.FirstOrDefault(c => c.Type == "nonce")?.Value;
                context.Items["username"] = username;
                context.Items["aud"] = aud;
                context.Items["nonce"] = nonce;
            }
            await _next(context);
        }
    }

}







///  app.UseMiddleware<JwtMiddleware>();
