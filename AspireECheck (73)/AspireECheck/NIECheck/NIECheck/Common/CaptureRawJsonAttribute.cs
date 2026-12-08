using Microsoft.AspNetCore.Mvc.Filters;
using System.Text;

namespace NIECheck.Common
{
    /// <summary>
    /// 在處理請求時同時保留原始 JSON 到 HttpContext.Items["RawRequestBody"]
    /// </summary>
    public class CaptureRawJsonAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var request = context.HttpContext.Request;
            if (request.Body.CanSeek)
            {
                request.Body.Position = 0;
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var bodyJson = await reader.ReadToEndAsync();
                request.Body.Position = 0;
                context.HttpContext.Items["RawRequestBody"] = bodyJson;
            }
            await next();
        }
    }
}
