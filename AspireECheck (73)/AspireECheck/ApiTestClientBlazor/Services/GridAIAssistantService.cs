using System.Text.Json;
using Microsoft.Extensions.AI;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Natural-language -> grid filter/sort/group translator for ControllerTraceFeelQuery.razor's
    /// custom "AI 助理" prompt box.
    ///
    /// This deliberately does NOT use Telerik's Telerik.AI.SmartComponents.Extensions package
    /// (GridAIRequest/GridAIResponse/AddGridChatTools/ExtractGridResponse). That package's own Grid
    /// "Smart Box" AI Assistant UI component was confirmed (via Debug-level Blazor circuit logging)
    /// to never invoke its own documented OnPromptRequest callback - the click is processed and the
    /// panel re-renders, but nothing further ever happens, with zero exceptions anywhere. So instead
    /// of depending on that component (or its tool-calling plumbing) at all, this asks the model, via
    /// a plain system prompt, to reply with one small fixed-shape JSON object (see AiGridCommand
    /// below) describing a filter/sort/group action. The page (ControllerTraceFeelQuery.razor) parses
    /// that JSON and applies it directly to its own TelerikGrid's GridState - a long-stable,
    /// independent Grid API, unrelated to the broken Smart Box component. This needs no
    /// tool/function-calling support from the model (unlike Telerik's AddGridChatTools path), so it
    /// also works with small local Ollama models that only support plain chat completion.
    /// </summary>
    public class GridAIAssistantService
    {
        private readonly IChatClient _chatClient;
        private readonly ILogger<GridAIAssistantService> _logger;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public GridAIAssistantService(IChatClient chatClient, ILogger<GridAIAssistantService> logger)
        {
            _chatClient = chatClient;
            _logger = logger;
        }

        public async Task<AiGridCommand> InterpretPromptAsync(
            string prompt,
            IReadOnlyList<AiGridColumn> columns,
            CancellationToken ct = default)
        {
            _logger.LogInformation("GridAI prompt received: {Prompt}", prompt);

            var columnList = string.Join("\n", columns.Select(c => $"- {c.Field} (\"{c.Title}\")"));

            var systemPrompt =
                "You translate a short natural-language request about a data grid into a single JSON " +
                "object describing one filter, one sort, and/or one group action. " +
                "Available columns (field name, then its on-screen title):\n" + columnList + "\n\n" +
                "Reply with ONLY a JSON object (no markdown fences, no explanation) matching exactly this shape:\n" +
                "{\n" +
                "  \"filterField\": string or null,\n" +
                "  \"filterOperator\": one of \"eq\",\"neq\",\"contains\",\"startswith\",\"endswith\",\"gt\",\"gte\",\"lt\",\"lte\" or null,\n" +
                "  \"filterValue\": string or null,\n" +
                "  \"sortField\": string or null,\n" +
                "  \"sortDescending\": true or false,\n" +
                "  \"groupField\": string or null,\n" +
                "  \"hideFields\": array of field names to hide/drop/remove as columns, or null,\n" +
                "  \"showFields\": array of field names to show/restore as columns again, or null,\n" +
                "  \"clear\": true or false,\n" +
                "  \"exportExcel\": true or false,\n" +
                "  \"message\": a short human-readable confirmation of what you did, in Traditional Chinese\n" +
                "}\n" +
                "filterField/sortField/groupField MUST be exactly one of the field names listed above, or null. " +
                "hideFields/showFields entries MUST each be exactly one of the field names listed above. " +
                "Set \"clear\": true (and leave the other fields null) if the request asks to clear/reset filters, sorting, grouping, or hidden columns. " +
                "Set \"exportExcel\": true if the request asks to export/download/save the results as Excel/xlsx (can be combined with a filter/hide in the same request). " +
                "If the request doesn't ask for a filter, sort, or group at all, set the corresponding fields to null and just answer in \"message\".";

            var messages = new List<ChatMessage>
            {
                new ChatMessage(new ChatRole("system"), new List<AIContent> { new TextContent(systemPrompt) }),
                new ChatMessage(new ChatRole("user"), new List<AIContent> { new TextContent(prompt) }),
            };

            try
            {
                var completion = await _chatClient.GetResponseAsync(messages, null, ct);
                var raw = completion.Text ?? "";
                _logger.LogInformation("GridAI raw model reply: {Reply}", raw);

                var json = ExtractJson(raw);
                var parsed = JsonSerializer.Deserialize<AiGridCommand>(json, JsonOptions);
                return parsed ?? new AiGridCommand { Message = "AI 沒有回傳可理解的結果。" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GridAIAssistantService.InterpretPromptAsync failed");
                return new AiGridCommand { Message = "抱歉，AI 助理目前無法回應，請稍後再試。" };
            }
        }

        public async Task<QueryConditionExtraction> ExtractQueryConditionsAsync(
            string pastedText,
            CancellationToken ct = default)
        {
            _logger.LogInformation("GridAI smart-paste extraction requested, text length {Length}", pastedText?.Length ?? 0);

            var systemPrompt =
                "You extract query filter values for a log/trace search form from a block of pasted free-form text " +
                "(e.g. a copied log line, an error message, a URL, a support ticket excerpt). " +
                "The form has these fields (field name, meaning):\n" +
                "- controllerName: MVC/API controller name\n" +
                "- actionName: MVC/API action method name\n" +
                "- routeName: route name\n" +
                "- pName: the authenticated user's name (P_Name)\n" +
                "- index1: a free-text index/tag value (Index1)\n" +
                "- index2: a second free-text index/tag value (Index2)\n" +
                "- reqPath: the HTTP request path, e.g. /api/Login/LoginEx\n" +
                "- reqMethod: the HTTP method, e.g. GET, POST\n" +
                "- reqLocalIP: the server-side (local) IP address\n" +
                "- reqRemoteIP: the client-side (remote) IP address\n" +
                "- resCode: the HTTP response status code, e.g. 200, 404\n" +
                "- reqTimestampFrom / reqTimestampTo: a date/time range the text implies, each as an ISO 8601 " +
                "string (e.g. \"2026-11-30T00:00:00\"), only when the text clearly states or implies a date/time\n\n" +
                "Reply with ONLY a JSON object (no markdown fences, no explanation) matching exactly this shape:\n" +
                "{\n" +
                "  \"controllerName\": string or null,\n" +
                "  \"actionName\": string or null,\n" +
                "  \"routeName\": string or null,\n" +
                "  \"pName\": string or null,\n" +
                "  \"index1\": string or null,\n" +
                "  \"index2\": string or null,\n" +
                "  \"reqPath\": string or null,\n" +
                "  \"reqMethod\": string or null,\n" +
                "  \"reqLocalIP\": string or null,\n" +
                "  \"reqRemoteIP\": string or null,\n" +
                "  \"resCode\": string or null,\n" +
                "  \"reqTimestampFrom\": string or null,\n" +
                "  \"reqTimestampTo\": string or null,\n" +
                "  \"message\": a short human-readable summary of what was extracted, in Traditional Chinese\n" +
                "}\n" +
                "Only set a field when the pasted text actually contains that information - leave anything you cannot " +
                "confidently find as null. Do not guess or invent values.";

            var messages = new List<ChatMessage>
            {
                new ChatMessage(new ChatRole("system"), new List<AIContent> { new TextContent(systemPrompt) }),
                new ChatMessage(new ChatRole("user"), new List<AIContent> { new TextContent(pastedText ?? string.Empty) }),
            };

            try
            {
                var completion = await _chatClient.GetResponseAsync(messages, null, ct);
                var raw = completion.Text ?? "";
                _logger.LogInformation("GridAI smart-paste raw model reply: {Reply}", raw);

                var json = ExtractJson(raw);
                var parsed = JsonSerializer.Deserialize<QueryConditionExtraction>(json, JsonOptions);
                return parsed ?? new QueryConditionExtraction { Message = "AI 沒有回傳可理解的結果。" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GridAIAssistantService.ExtractQueryConditionsAsync failed");
                return new QueryConditionExtraction { Message = "抱歉，AI 擷取目前無法使用，請稍後再試。" };
            }
        }

        private static string ExtractJson(string raw)
        {
            var text = raw.Trim();
            // Models sometimes wrap JSON in ```json ... ``` fences despite instructions not to - strip those.
            if (text.StartsWith("```"))
            {
                var firstNewline = text.IndexOf('\n');
                if (firstNewline >= 0) text = text[(firstNewline + 1)..];
                var fenceEnd = text.LastIndexOf("```", StringComparison.Ordinal);
                if (fenceEnd >= 0) text = text[..fenceEnd];
            }
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start >= 0 && end > start) text = text[start..(end + 1)];
            return text;
        }
    }

    public record AiGridColumn(string Field, string Title);

    public class AiGridCommand
    {
        public string? FilterField { get; set; }
        public string? FilterOperator { get; set; }
        public string? FilterValue { get; set; }
        public string? SortField { get; set; }
        public bool? SortDescending { get; set; }
        public string? GroupField { get; set; }
        public List<string>? HideFields { get; set; }
        public List<string>? ShowFields { get; set; }
        public bool? Clear { get; set; }
        public bool? ExportExcel { get; set; }
        public string? Message { get; set; }
    }

    // Result of ExtractQueryConditionsAsync - fields extracted from arbitrary pasted text for the
    // ControllerTraceFeelQuery.razor query form (SmartPasteButton / manual "擷取條件" button). Deliberately
    // plain and independent of Telerik.AI.SmartComponents.Extensions' SmartPasteResponse/SmartPasteFormField
    // types - we apply these values directly to the page's own bound fields instead of going through
    // TelerikSmartPasteButton.PasteAsync, so this needs no extra NuGet package.
    public class QueryConditionExtraction
    {
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        public string? Req_Path { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Res_Code { get; set; }
        public string? ReqTimestampFrom { get; set; }
        public string? ReqTimestampTo { get; set; }
        public string? Message { get; set; }
    }
}
