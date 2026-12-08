using ApiTestClientBlazor.Models;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Backs the "/dashboard" page: aggregates ControllerTrace API traffic (last 24h, Option A -
    /// client-side aggregation from the same QueryCheckLocalThenFeel endpoint ControllerTraceFeelQuery.razor
    /// already uses, no backend changes) and does a lightweight reachability probe of the two backends this
    /// app is configured to talk to (NIAdminV1, NIBankECheck - see appsettings.json). This is NOT a real
    /// health check: neither backend currently calls AddServiceDefaults()/MapDefaultEndpoints() (confirmed
    /// by grepping their Program.cs - NIAdminV1's call is present but commented out, NIBankECheck has none
    /// at all), so there is no "/health" endpoint to hit yet. Instead this just does a plain GET against the
    /// service's base URL and treats ANY HTTP response (even 401/404) as "up" - only a connection
    /// failure/timeout counts as "down". Wiring up real health checks on those two services is a follow-up,
    /// not something this service depends on.
    /// </summary>
    public class DashboardService
    {
        private readonly NIBankECheckQueryService _traceService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DashboardService> _logger;

        // Client-side aggregation cap (Option A): pull at most this many pages of PageSize rows each
        // (2500 rows total) for the requested time range, rather than every matching row - keeps the
        // dashboard responsive even over a busy 24h window. ControllerTraceStats.IsPossiblyTruncated is
        // set when this cap is hit, so the page can show a caveat instead of silently under-counting.
        private const int PageSize = 500;
        private const int MaxPages = 5;

        public DashboardService(
            NIBankECheckQueryService traceService,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<DashboardService> logger)
        {
            _traceService = traceService;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<(ControllerTraceStats? Stats, string? Error)> GetControllerTraceStatsAsync(
            DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
        {
            var allRows = new List<NIBankECheckControllerTrace>();
            var truncated = false;

            for (var page = 1; page <= MaxPages; page++)
            {
                ct.ThrowIfCancellationRequested();

                var filter = new ControllerTraceQueryFilterEx
                {
                    ReqTimestampFrom = from,
                    ReqTimestampTo = to,
                    Page = page,
                    PageSize = PageSize,
                };

                var (rows, _, error) = await _traceService.QueryControllerTraceThenFeelAsync(filter, strFeel: null);
                if (error is not null)
                {
                    _logger.LogWarning("Dashboard ControllerTrace query failed on page {Page}: {Error}", page, error);
                    return (null, error);
                }

                if (rows is null || rows.Count == 0)
                {
                    break;
                }

                allRows.AddRange(rows);

                if (rows.Count < PageSize)
                {
                    break;
                }

                if (page == MaxPages)
                {
                    truncated = true;
                }
            }

            return (BuildStats(allRows, from, to, truncated), null);
        }

        private static ControllerTraceStats BuildStats(
            List<NIBankECheckControllerTrace> rows, DateTimeOffset from, DateTimeOffset to, bool truncated)
        {
            var stats = new ControllerTraceStats
            {
                From = from,
                To = to,
                SampleCount = rows.Count,
                IsPossiblyTruncated = truncated,
            };

            foreach (var row in rows)
            {
                var codeClass = ClassifyResponseCode(row.Res_Code);
                stats.ByResponseCodeClass[codeClass] = stats.ByResponseCodeClass.GetValueOrDefault(codeClass) + 1;

                var controllerKey = string.IsNullOrEmpty(row.ControllerName) ? "(未知)" : row.ControllerName;
                stats.ByController[controllerKey] = stats.ByController.GetValueOrDefault(controllerKey) + 1;

                var actionName = string.IsNullOrEmpty(row.ActionName) ? "(未知)" : row.ActionName;
                var actionKey = $"{controllerKey}.{actionName}";
                stats.ByAction[actionKey] = stats.ByAction.GetValueOrDefault(actionKey) + 1;

                if (row.Req_Timestamp.HasValue)
                {
                    var utc = row.Req_Timestamp.Value.UtcDateTime;
                    var bucket = new DateTimeOffset(utc.Date.AddHours(utc.Hour), TimeSpan.Zero);
                    stats.HourlyBuckets[bucket] = stats.HourlyBuckets.GetValueOrDefault(bucket) + 1;
                }
            }

            return stats;
        }

        private static string ClassifyResponseCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return "(無代碼)";
            }

            return code.Trim()[0] switch
            {
                '2' => "2xx 成功",
                '3' => "3xx 轉向",
                '4' => "4xx 用戶端錯誤",
                '5' => "5xx 伺服器錯誤",
                _ => "其他",
            };
        }

        public async Task<List<ServiceHealthStatus>> GetServiceHealthAsync(CancellationToken ct = default)
        {
            var targets = new (string Name, string ConfigKey, string DefaultUrl)[]
            {
                ("NIAdminV1", "NIAdminV1", "https://localhost:7130"),
                ("NIBankECheck", "NIBankECheck", "https://localhost:7320"),
            };

            var results = new List<ServiceHealthStatus>();
            foreach (var (name, configKey, defaultUrl) in targets)
            {
                var baseUrl = _configuration.GetValue<string>(configKey) ?? defaultUrl;
                results.Add(await PingAsync(name, baseUrl, ct));
            }

            return results;
        }

        private async Task<ServiceHealthStatus> PingAsync(string name, string baseUrl, CancellationToken ct)
        {
            var client = _httpClientFactory.CreateClient();

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                using var response = await client.GetAsync(baseUrl, cts.Token);

                return new ServiceHealthStatus
                {
                    Name = name,
                    BaseUrl = baseUrl,
                    IsUp = true,
                    StatusDescription = $"HTTP {(int)response.StatusCode}",
                    CheckedAt = DateTimeOffset.Now,
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Dashboard health probe failed for {Name} ({BaseUrl})", name, baseUrl);
                return new ServiceHealthStatus
                {
                    Name = name,
                    BaseUrl = baseUrl,
                    IsUp = false,
                    StatusDescription = ex.Message,
                    CheckedAt = DateTimeOffset.Now,
                };
            }
        }
    }

    public class ControllerTraceStats
    {
        public DateTimeOffset From { get; set; }
        public DateTimeOffset To { get; set; }
        public int SampleCount { get; set; }
        public bool IsPossiblyTruncated { get; set; }
        public Dictionary<string, int> ByResponseCodeClass { get; set; } = new();
        public Dictionary<string, int> ByController { get; set; } = new();
        public Dictionary<string, int> ByAction { get; set; } = new();
        public Dictionary<DateTimeOffset, int> HourlyBuckets { get; set; } = new();
    }

    public class ServiceHealthStatus
    {
        public string Name { get; set; } = "";
        public string BaseUrl { get; set; } = "";
        public bool IsUp { get; set; }
        public string StatusDescription { get; set; } = "";
        public DateTimeOffset CheckedAt { get; set; }
    }
}
