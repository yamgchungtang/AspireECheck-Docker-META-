using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NIBankECheck.Filters
{
    /// <summary>
    /// 禁用特定 Action 的自動 ModelState 驗證
    /// </summary>
    public class DisableModelStateValidationFilter : IAlwaysRunResultFilter
    {
        public void OnResultExecuting(ResultExecutingContext context)
        {
            // 在結果執行前移除自動驗證錯誤
            if (context.Result is BadRequestObjectResult badRequestResult)
            {
                if (badRequestResult.Value is ValidationProblemDetails)
                {
                    // 取消自動驗證的 BadRequest，讓 Action 繼續執行
                    context.Result = null;
                }
            }
        }

        public void OnResultExecuted(ResultExecutedContext context)
        {
            // 不做任何事
        }
    }
}