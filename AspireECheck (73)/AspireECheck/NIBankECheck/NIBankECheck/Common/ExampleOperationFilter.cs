using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

using Swashbuckle.AspNetCore.SwaggerGen;

namespace NIBankECheck.Common
{
    /// <summary>
    /// 修復 OpenAPI v3.0 中 IOpenApiMediaType.Example 只讀屬性的過濾器
    /// </summary>
    public class ExampleOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            //// 檢查是否有請求體
            //if (operation.RequestBody?.Content != null)
            //{
            //    foreach (var mediaType in operation.RequestBody.Content.Values)
            //    {
            //        // 改用 Examples 集合而不是 Example 屬性
            //        if (mediaType.Example != null)
            //        {
            //            mediaType.Examples = new Dictionary<string, OpenApiExample>
            //            {
            //                { "example1", new OpenApiExample { Value = mediaType.Example } }
            //            };
            //        }
            //    }
            //}

            //// 檢查所有回應
            //if (operation.Responses != null)
            //{
            //    foreach (var response in operation.Responses.Values)
            //    {
            //        if (response.Content != null)
            //        {
            //            foreach (var mediaType in response.Content.Values)
            //            {
            //                // 改用 Examples 集合而不是 Example 屬性
            //                if (mediaType.Example != null)
            //                {
            //                    mediaType.Examples = new Dictionary<string, OpenApiExample>
            //                    {
            //                        { "example1", new OpenApiExample { Value = mediaType.Example } }
            //                    };
            //                }
            //            }
            //        }
            //    }
            //}
        }
    }
}