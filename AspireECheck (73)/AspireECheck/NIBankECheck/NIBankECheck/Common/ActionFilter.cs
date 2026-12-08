using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.CodeAnalysis.Differencing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using Newtonsoft.Json.Linq;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NLog;
using RoyT.TrueType.Tables.Kern;
using StackExchange.Redis;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using Telerik.Blazor.Components.MultiSelect;
using static System.Net.Mime.MediaTypeNames;
using static System.Runtime.InteropServices.JavaScript.JSType;
using String = System.String;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.Common
{
    public partial class NIController : Controller
    {
        public ControllerTrace _trace = new();

        protected void SaveTrace(int? retcode, string? note = null)
        {
            if (retcode != null) _trace.Res_Code = retcode.ToString();
            _trace.Res_Note = note;
        }
        protected void Add(string tag, string value)
        {
            URLParam param = new()
            {
                tag = tag,
                value = value
            };

            List<URLParam> list = _trace.Req_ParamList.Where(e => e.tag == tag).ToList();
            foreach (var item in list)
            {
                list.Remove(item);
            }
            try
            {
                _trace.Req_ParamList.Add(param);
            }
            catch
            {

			}
		}

        #region QueryFilter

        protected void QueryFilter<T1, T2>(T1 inData, ref IQueryable<T2> query)
        {
            // Retrieve all properties of the input data type
            var properties = typeof(T1).GetProperties();

            foreach (var property in properties)
            {
                var value = property.GetValue(inData);
                if (value == null) continue; // Skip null values

                string modelPropertyName = property.Name;

                if (value is string stringValue && !string.IsNullOrEmpty(stringValue))
                {
                    // Handle special case for numeric string filters
                    modelPropertyName = HandleNumberFilter(property, ref query, stringValue, modelPropertyName);

                    // Apply string filtering if not a StartNum or EndNum property
                    //if (!property.Name.Contains("StartNum") && !property.Name.Contains("EndNum"))
                    //if(String.IsNullOrEmpty(modelPropertyName))
                    //if (!string.IsNullOrWhiteSpace(modelPropertyName))
                    //{
                    //    query = query.Where(e => EF.Property<string>(e, modelPropertyName) == stringValue);
                    //}
                }
                else if (value is int intValue)
                {
                    if (int.MinValue != intValue)
                    {
                        // Apply integer filtering
                        query = query.Where(e => EF.Property<int>(e, modelPropertyName) == intValue);
                    }
                }
                else if (value is DateTimeOffset dateTimeValue && dateTimeValue <= DateTime.Now)
                {
                    // Adjust the property name for StartTime and EndTime filtering
                    modelPropertyName = HandleDateTimeFilter(property, modelPropertyName);

                    // Apply datetime filtering
                    query = AddDateTimeFilter(query, modelPropertyName, dateTimeValue, property.Name.Contains("EndTime"));
                }
            }
        }

        /// <summary>
        /// Handles number filtering for properties containing "StartNum" or "EndNum" suffixes.
        /// </summary>
        private string HandleNumberFilter<T2>(PropertyInfo property, ref IQueryable<T2> query, string stringValue, string propertyName)
        {
            //propertyName = "";
            if (property.Name.Contains("StartNum") || property.Name.Contains("EndNum"))
            {
                string suffix = property.Name.Contains("StartNum") ? "StartNum" : "EndNum";
                propertyName = propertyName.Replace(suffix, "");
                propertyName = propertyName.Trim();
                bool isStart = suffix == "StartNum";

                var match = Regex.Match(property.Name, @"StartNum(\d+)");  //StartNum42 StartNum007 StartNum0
                var match1 = Regex.Match(property.Name, @"EndNum(\d+)");
                var match2 = Regex.Match(property.Name, @"StartNum(\d+)L(\d+)");  //"StartNum12345L15"
                var match3 = Regex.Match(property.Name, @"EndNum(\d+)L(\d+)");  //"StartNum12345L15"
                if (match3.Success)
                {
                    int firstNum = int.Parse(match.Groups[1].Value);  // 12345
                    int secondNum = int.Parse(match.Groups[2].Value); // 15

                    // Remove the matched portion
                    string strNew = Regex.Replace(property.Name, @"EndNum(\d+)L(\d+)", "");
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName).Substring(firstNum, secondNum)))<= Convert.ToInt32(stringValue));
                    return propertyName;
                }

                if (match2.Success)
                {
                    int firstNum = int.Parse(match.Groups[1].Value);  // 12345
                    int secondNum = int.Parse(match.Groups[2].Value); // 15
                                                                      // Remove the matched portion
                    string strNew = Regex.Replace(property.Name, @"StartNum(\d+)L(\d+)", "");
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName).Substring(firstNum, secondNum)))>= Convert.ToInt32(stringValue));
                    return propertyName;
                }

                if (match1.Success)
                {
                    int number = int.Parse(match.Groups[1].Value);
                    string strNew = Regex.Replace(property.Name, @"EndNum\d+", ""); // removes the matched part
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName).Substring(number))) <= Convert.ToInt32(stringValue));

                    return propertyName;
                }

                if (match.Success)
                {
                    int number = int.Parse(match.Groups[1].Value);
                    string strNew = Regex.Replace(property.Name, @"StartNum\d+", ""); // removes the matched part
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName).Substring(number))) >= Convert.ToInt32(stringValue));

                    return propertyName;
                }

                if (isStart)
                {
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName))) >= Convert.ToInt32(stringValue));

                    return propertyName;
                }
                else
                {
                    query = query.Where(e => Convert.ToInt32((EF.Property<string>(e, propertyName))) <= Convert.ToInt32(stringValue));

                    return propertyName;
                }
            }

            if (property.Name.Contains("StartStr") || property.Name.Contains("EndStr"))
            {
                string suffix = property.Name.Contains("StartStr") ? "StartStr" : "EndStr";
                propertyName = propertyName.Replace(suffix, "");
                propertyName = propertyName.Trim();
                bool isStart = suffix == "StartStr";

                var match = Regex.Match(property.Name, @"StartStr(\d+)");  //StartStr42 StartStr007 StartStr0
                var match1 = Regex.Match(property.Name, @"EndStr(\d+)");
                var match2 = Regex.Match(property.Name, @"StartStr(\d+)L(\d+)");  //"StartStr12345L15"
                var match3 = Regex.Match(property.Name, @"EndStr(\d+)L(\d+)");  //"StartStr12345L15"
                if (match3.Success)
                {
                    int firstNum = int.Parse(match.Groups[1].Value);  // 12345
                    int secondNum = int.Parse(match.Groups[2].Value); // 15

                    // Remove the matched portion
                    string strNew = Regex.Replace(property.Name, @"EndStr(\d+)L(\d+)", "");
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => (EF.Property<string>(e, propertyName).Substring(firstNum, secondNum)).CompareTo(stringValue)<=0);
                    return propertyName;
                }

                if (match2.Success)
                {
                    int firstNum = int.Parse(match.Groups[1].Value);  // 12345
                    int secondNum = int.Parse(match.Groups[2].Value); // 15
                                                                      // Remove the matched portion
                    string strNew = Regex.Replace(property.Name, @"StartStr(\d+)L(\d+)", "");
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => (EF.Property<string>(e, propertyName).Substring(firstNum, secondNum)).CompareTo(stringValue) >= 0);
                    return propertyName;
                }

                if (match1.Success)
                {
                    int number = int.Parse(match.Groups[1].Value);
                    string strNew = Regex.Replace(property.Name, @"EndStr\d+", ""); // removes the matched part
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => (EF.Property<string>(e, propertyName).Substring(number)).CompareTo(stringValue) <= 0);

                    return propertyName;
                }

                if (match.Success)
                {
                    int number = int.Parse(match.Groups[1].Value);
                    string strNew = Regex.Replace(property.Name, @"StartStr\d+", ""); // removes the matched part
                    propertyName = strNew.Trim(); // optional: remove leading/trailing spaces
                    query = query.Where(e => (EF.Property<string>(e, propertyName).Substring(number)).CompareTo(stringValue) >= 0);

                    return propertyName;
                }

                if (isStart)
                {
                    query = query.Where(e => (EF.Property<string>(e, propertyName)).CompareTo(stringValue) >= 0);

                    return propertyName;
                }
                else
                {
                    query = query.Where(e => (EF.Property<string>(e, propertyName)).CompareTo(stringValue) <= 0);

                    return propertyName;
                }
            }

            if (property.Name.Contains("StartsWithStr"))
            {
                string suffix = "StartsWithStr";
                propertyName = propertyName.Replace(suffix, "");
                propertyName = propertyName.Trim();
                // Apply string range filtering
                query = query.Where(e => EF.Property<string>(e, propertyName).StartsWith(stringValue));
                return propertyName;
            }

            if (property.Name.Contains("EndsWithStr"))
            {
                string suffix = "EndsWithStr";
                propertyName = propertyName.Replace(suffix, "");
                propertyName = propertyName.Trim();
                // Apply string range filtering
                query = query.Where(e => EF.Property<string>(e, propertyName).EndsWith(stringValue));
                return propertyName;
            }

            if (property.Name.Contains("ContainsStr"))
            {
                string suffix = "ContainsStr";
                propertyName = propertyName.Replace(suffix, "");
                propertyName = propertyName.Trim();
                // Apply string range filtering
                query = query.Where(e => EF.Property<string>(e, propertyName).Contains(stringValue));
                return propertyName;
            }
            else
            {
                //propertyName = property.Name;
                query = query.Where(e => EF.Property<string>(e, propertyName).Equals(stringValue));
            }

           // return "";
            return null;
        }

        /// <summary>
        /// Adjusts the property name for DateTime filtering when suffixes "StartTime" or "EndTime" are present.
        /// </summary>
        private string HandleDateTimeFilter(PropertyInfo property, string propertyName)
        {
            if (property.Name.Contains("StartTime") || property.Name.Contains("EndTime"))
            {
                string suffix = property.Name.Contains("StartTime") ? "StartTime" : "EndTime";
                propertyName = propertyName.Replace(suffix, "");
            }
            return propertyName;
        }

        /// <summary>
        /// Adds filtering for DateTimeOffset properties, ensuring correct handling of start and end times.
        /// </summary>
        private IQueryable<T2> AddDateTimeFilter<T2>(IQueryable<T2> query, string propertyName, DateTimeOffset dateTimeValue, bool isEndTime)
        {
            return query.Where(e => isEndTime
                ? EF.Property<DateTimeOffset>(e, propertyName) <= dateTimeValue
                : EF.Property<DateTimeOffset>(e, propertyName) >= dateTimeValue);
        }


        #endregion QueryFilter

        #region ControllerTrace Filter
        protected void ControllerTraceFilter<T>(T inData, ref IQueryable<ControllerTrace> query)
        {
            var properties = typeof(T).GetProperties();
            foreach (var property in properties)
            {
                var value = property.GetValue(inData);
                if (value == null) continue;

                string modelPropertyName = property.Name;
                if (value is string stringValue && !string.IsNullOrEmpty(stringValue))
                {
                    if (property.Name.Contains("StartNum") || property.Name.Contains("EndNum"))
                    {
                        string suffix = property.Name.Contains("StartNum") ? "StartNum" : "EndNum";
                        modelPropertyName = modelPropertyName.Replace(suffix, "");
                        bool isStart = suffix == "StartNum";

                        query = query.Where(e =>
                        e.Req_ParamList != null ?
                        isStart ? e.Req_ParamList.Where(x => x.tag == modelPropertyName && Convert.ToInt32(x.value) >= Convert.ToInt32((stringValue))).Count() > 0
                        : e.Req_ParamList.Where(x => x.tag == modelPropertyName && Convert.ToInt32(x.value) <= Convert.ToInt32((stringValue))).Count() > 0
                        : true);
                    }
                    else if (!property.Name.Contains("StartNum") && !property.Name.Contains("EndNum"))
                    {
                        query = query.Where(e => e.Req_ParamList != null ? e.Req_ParamList.Where(x => x.tag == modelPropertyName && x.value == stringValue).Count() > 0 : true);
                    }
                }
                else if (value is int intValue)
                {
                    query = query.Where(e => e.Req_ParamList != null ? e.Req_ParamList.Where(x => x.tag == modelPropertyName && x.value == intValue.ToString()).Count() > 0 : true);

                }
                else if (value is DateTimeOffset dateTimeValue && dateTimeValue <= DateTime.Now)
                {
                    query = query.Where(e => property.Name.Contains("StartTime") ? dateTimeValue <= e.Req_Timestamp : dateTimeValue >= e.Req_Timestamp);
                }
            }
        }
        #endregion ControllerTrace Filter
    }
    // Trace modes read from the "TraceMode" config key (see appsettings.json's own
    // "0: redis 1: tracecontroller 2: both 3:none" comment, which documents all four values -
    // "3: none" existed in that comment from the start but was never actually implemented below
    // until this fix; any config value outside these four now falls back to None with a one-time
    // warning logged from TraceAttribute's constructor, instead of the previous silent total loss
    // of tracing for every unrecognized value.
    public enum TraceMode
    {
        /// <summary>"0" - Redis in-flight marker only while the request runs; the ControllerTrace
        /// row is written once, at the end (OnResultExecuted), via SaveToDB.</summary>
        RedisMarkerDeferredSave = 0,

        /// <summary>"1" - No Redis; a ControllerTrace row is written immediately on enter and
        /// updated on exit, with CPU/memory/elapsed-time metrics attached. The heaviest mode: a DB
        /// round trip plus a Process snapshot on both enter and exit of every single request.</summary>
        PersistWithPerfMetrics = 1,

        /// <summary>"2" - Redis in-flight marker AND a ControllerTrace row written on enter and
        /// updated on exit, but without Mode 1's perf metrics.</summary>
        RedisMarkerAndPersist = 2,

        /// <summary>"3" - Tracing disabled entirely.</summary>
        None = 3,
    }

    public class TraceAttribute : ActionFilterAttribute
    {
        public TraceMode Mode { get; set; } = TraceMode.PersistWithPerfMetrics;
        public string OKNote { get; set; } = "";
        public string FailNote { get; set; } = "";
        private ControllerTrace _trace = new();
        // BUGFIX: this used to be "private readonly Identity_DbContext _context = new();" - a bare
        // parameterless new(), which uses Identity_DbContext's empty ctor (no DbContextOptions passed to
        // the base IdentityDbContext, and OnConfiguring is commented out) instead of the DI-registered one
        // (AddDbContext<Identity_DbContext>(...) in Program.cs only wires up the DbContextOptions<...>
        // constructor). Attribute-based filters like this one are instantiated by MVC's filter pipeline via
        // Activator.CreateInstance, completely outside DI, so that field initializer always produced a
        // context with "No database provider has been configured" - every single request threw this
        // constructing/using _context, caught by the surrounding try/catch and logged, but silently losing
        // every controller trace record. Resolve a properly-configured instance from the current request's
        // DI container instead, at the point of use in each method below (same fix already applied in
        // NIBankECheck's ActionFilter.cs).
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        // BUGFIX: these used to be plain instance fields (stopwatch/startCpuTime/startTime/
        // startmemoryUsed), but MVC's filter pipeline shares a single TraceAttribute instance across
        // CONCURRENT requests to the same action (see the lockSaveToDB comment further down) - a
        // second request's OnActionExecuting could overwrite these before a first, still in-flight
        // request's OnResultExecuted read them back, silently corrupting Mode.PersistWithPerfMetrics's
        // CPU%/memory/elapsed-time numbers under real concurrent load. Stashed per-request on
        // HttpContext.Items instead (same per-request-scoping idea as NIBankECheck.JwtTokenExpired
        // elsewhere in this app).
        private const string ItemsKeyStopwatch = "NIBankECheck.TracePerf.Stopwatch";
        private const string ItemsKeyStartCpuTime = "NIBankECheck.TracePerf.StartCpuTime";
        private const string ItemsKeyStartTime = "NIBankECheck.TracePerf.StartTime";
        private const string ItemsKeyStartMemoryUsed = "NIBankECheck.TracePerf.StartMemoryUsed";

        // BUGFIX: used to be "public IRedisHelper _Redis;" - public and mutable, unlike every other
        // field here, with no reason for anything outside this class to read or reassign it (every
        // Redis call now goes through TryRedisHashSet/TryRedisHashDelete below). Tightened to match
        // this class's own convention.
        private readonly IRedisHelper _Redis;

        public TraceAttribute()
        {
            _Redis = new MySetting().redisHelper;

            string rawTraceMode = new MySetting().traceMode;
            if (!string.IsNullOrWhiteSpace(rawTraceMode)
                && Enum.TryParse<TraceMode>(rawTraceMode, out var parsedMode)
                && Enum.IsDefined(typeof(TraceMode), parsedMode))
            {
                Mode = parsedMode;
            }
            else
            {
                // BUGFIX: an unrecognized TraceMode value used to fall through every Mode check in
                // both OnActionExecuting and OnResultExecuted silently - no Redis marker, no DB write,
                // no log line, nothing - so a typo'd, blank, or future config value quietly discarded
                // every controller trace for that action with zero indication anything was wrong.
                // Falling back to TraceMode.None is the same net behavior, but now it's an explicit,
                // named case below instead of an accidental one, and it's logged once here instead of
                // never.
                _logger.Warn($"TraceAttribute: unrecognized TraceMode config value '{rawTraceMode}' - " +
                    "falling back to TraceMode.None (tracing disabled for this action); see " +
                    "appsettings.json's \"TraceMode\" comment for valid values (0/1/2/3).");
                Mode = TraceMode.None;
            }
        }

        // BUGFIX: the DB writes below are already wrapped in try/catch, but these Redis calls
        // (Mode.RedisMarkerDeferredSave/RedisMarkerAndPersist's in-flight "TraceIn" marker) were not -
        // an unavailable or misconfigured Redis would throw straight out of the filter pipeline,
        // turning a telemetry failure into a 500 for what should have been a successful business
        // request. Tracing must never be able to fail the request it's instrumenting, so both are now
        // best-effort: logged and swallowed.
        private void TryRedisHashSet(string key, string value)
        {
            try
            {
                _Redis.HashSet("TraceIn", key, value);
            }
            catch (Exception ex)
            {
                _logger.Error($"TraceAttribute Redis HashSet failed for key '{key}': " + ex.ToString());
            }
        }

        private void TryRedisHashDelete(string key)
        {
            try
            {
                _ = _Redis.HashDeleteAsync("TraceIn", key).Result;
            }
            catch (Exception ex)
            {
                _logger.Error($"TraceAttribute Redis HashDelete failed for key '{key}': " + ex.ToString());
            }
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            CreateTrace(filterContext);

            //string X_sourceID = filterContext.HttpContext?.Request?.Headers?["X-sourceID"]??"";

            string X_sourceID = filterContext.HttpContext?.Request?.Headers["X-sourceID"].ToString() ?? "";
            //string X_seqNo = filterContext.HttpContext?.Request?.Headers?["X-seqNo"]??"";
            string X_seqNo = filterContext.HttpContext?.Request?.Headers["X-seqNo"].ToString() ?? "";
            string actor = filterContext.HttpContext?.Request?.Headers["actor"].ToString() ?? "";

            if (!string.IsNullOrWhiteSpace(X_sourceID))
            {
                URLParam param = new()
                { tag = "X_sourceID", value = X_sourceID };
                _trace.Req_ParamList.Add(param);
            }
            if (!string.IsNullOrWhiteSpace(X_seqNo))
            {
                URLParam param2 = new()
                { tag = "X_seqNo", value = X_seqNo };
                _trace.Req_ParamList.Add(param2);
            }

            if (!string.IsNullOrWhiteSpace(actor))
            {
                URLParam param3 = new()
                { tag = "actor", value = actor };
                _trace.Req_ParamList.Add(param3);
            }

            var context = filterContext.HttpContext.RequestServices.GetRequiredService<Identity_DbContext>();

            switch (Mode)
            {
                case TraceMode.RedisMarkerDeferredSave:
                    {
                        string key = _trace.ControllerName + "." + _trace.ActionName;
                        string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
                        key = str1 + "." + key;
                        string value = DateTimeOffset.Now.ToString("yyyyMMddHHmmssffffff");
                        TryRedisHashSet(key, value);
                        break;
                    }

                case TraceMode.PersistWithPerfMetrics:
                    {
                        string str1 = System.Environment.MachineName;
                        _trace.Req_LocalIP = str1;
                        _trace.Index2 = "Enter";

                        using (Process process = Process.GetCurrentProcess())
                        {
                            // Capture the start CPU time
                            TimeSpan startCpuTime = process.TotalProcessorTime;
                            DateTime startTime = DateTime.UtcNow;

                            long startmemoryUsed = process.PrivateMemorySize64;
                            // Get other information such as working set (physical memory) - only used
                            // in this method's own "Enter" string below, never read back in
                            // OnResultExecuted, so it stays a plain local rather than needing
                            // HttpContext.Items round-tripping too.
                            long startworkingSet = process.WorkingSet64;

                            filterContext.HttpContext.Items[ItemsKeyStartCpuTime] = startCpuTime;
                            filterContext.HttpContext.Items[ItemsKeyStartTime] = startTime;
                            filterContext.HttpContext.Items[ItemsKeyStartMemoryUsed] = startmemoryUsed;

                            string str = $"MUsed:{startmemoryUsed / 1024 / 1024}MB" +
                            $"PMem:{startworkingSet / 1024 / 1024}MB";

                            _trace.Req_LocalPort = str;
                        }

                        _trace.Index2 = $"Enter ";
                        // Fresh instance per request (see the field-removal comment above) instead of
                        // calling .Start() on a shared one, which would also have let ElapsedTicks
                        // accumulate across every past request this shared TraceAttribute instance
                        // ever handled.
                        var stopwatch = Stopwatch.StartNew();
                        filterContext.HttpContext.Items[ItemsKeyStopwatch] = stopwatch;
                        try
                        {
                            context.ControllerTraces.Add(_trace);
                            context.SaveChanges();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Enter Trace Mode=={Mode} save error:" + ex.ToString());
                        }
                        break;
                    }

                case TraceMode.RedisMarkerAndPersist:
                    {
                        string str1 = System.Environment.MachineName;
                        string key = _trace.ControllerName + "." + _trace.ActionName;
                        key = str1 + "." + key;
                        string value = DateTimeOffset.Now.ToString("yyyyMMddHHmmssffffff");
                        TryRedisHashSet(key, value);

                        _trace.Req_LocalIP = str1;
                        _trace.Index2 = "Enter";
                        try
                        {
                            context.ControllerTraces.Add(_trace);
                            context.SaveChanges();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Enter Trace Mode=={Mode} save error:" + ex.ToString());
                        }
                        break;
                    }

                case TraceMode.None:
                default:
                    // Tracing intentionally disabled (or, for any value Enum.IsDefined wouldn't
                    // accept here despite the constructor's guard, defensively treated the same way).
                    break;
            }
        }

        public override void OnResultExecuted(ResultExecutedContext filterContext)
        {
            _trace = ((NIController)filterContext.Controller)._trace;
            var context = filterContext.HttpContext.RequestServices.GetRequiredService<Identity_DbContext>();
            string str2 = System.Environment.MachineName;
            _trace.Req_LocalIP = str2;

            int code = filterContext.HttpContext.Response.StatusCode;
            if (_trace.Res_Note == null)
            {
                _trace.Res_Code = code.ToString();
                if (code >= 200 && code < 300)
                    _trace.Res_Note = OKNote;
                else
                    _trace.Res_Note = FailNote;
            }

            switch (Mode)
            {
                case TraceMode.RedisMarkerDeferredSave:
                    {
                        SaveToDB(context);

                        string key = _trace.ControllerName + "." + _trace.ActionName;
                        string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
                        key = str1 + "." + key;

                        TryRedisHashDelete(key);
                        break;
                    }

                case TraceMode.PersistWithPerfMetrics:
                    {
                        // Retrieve the per-request values OnActionExecuting stashed on
                        // HttpContext.Items (see the comment on the Items key consts above) instead
                        // of reading them off instance fields that MVC's filter pipeline shares
                        // across concurrent requests.
                        var stopwatch = filterContext.HttpContext.Items[ItemsKeyStopwatch] as Stopwatch;
                        TimeSpan startCpuTime = filterContext.HttpContext.Items[ItemsKeyStartCpuTime] as TimeSpan? ?? TimeSpan.Zero;
                        DateTime startTime = filterContext.HttpContext.Items[ItemsKeyStartTime] as DateTime? ?? DateTime.UtcNow;
                        long startmemoryUsed = filterContext.HttpContext.Items[ItemsKeyStartMemoryUsed] as long? ?? 0L;

                        stopwatch?.Stop();

                        using (Process process = Process.GetCurrentProcess())
                        {
                            // Get the memory usage (in bytes)
                            long memoryUsed = process.PrivateMemorySize64;
                            // Get other information such as working set (physical memory)
                            long workingSet = process.WorkingSet64;

                            // Capture the end CPU time
                            TimeSpan endCpuTime = process.TotalProcessorTime;
                            DateTime endTime = DateTime.UtcNow;

                            // Calculate CPU usage as a percentage
                            double cpuUsedMs = (endCpuTime - startCpuTime).TotalMilliseconds;
                            double totalTimeMs = (endTime - startTime).TotalMilliseconds;
                            double cpuUsage = (cpuUsedMs / totalTimeMs) * 100 / Environment.ProcessorCount;

                            long memDif = memoryUsed - startmemoryUsed;

                            string str = $"MUsed:{startmemoryUsed / 1024 / 1024}MB" +
                            $"MDif:{memDif / 1024}KB" +
                            $"PMem:{workingSet / 1024 / 1024}MB" + $" CPU:{cpuUsage:F2}%";

                            _trace.Req_LocalPort = str;

                            float secondsFloat = (float)totalTimeMs / 1000.0f;
                            secondsFloat = MathF.Round(secondsFloat, 3);
                            _trace.Index2 += $" Exit:{secondsFloat}s";
                        }

                        if (_trace.ControllerTraceId != 0) context.Entry(_trace).State = EntityState.Modified;
                        else context.Entry(_trace).State = EntityState.Added;
                        try
                        {
                            context.SaveChanges();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Complete Trace Mode=={Mode} save error:" + ex.ToString());
                        }
                        break;
                    }

                case TraceMode.RedisMarkerAndPersist:
                    {
                        string key = _trace.ControllerName + "." + _trace.ActionName;
                        string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
                        key = str1 + "." + key;

                        TryRedisHashDelete(key);

                        _trace.Index2 = "Complete";
                        context.Entry(_trace).State = EntityState.Modified;

                        try
                        {
                            context.SaveChanges();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Complete Trace Mode=={Mode} save error:" + ex.ToString());
                        }
                        break;
                    }

                case TraceMode.None:
                default:
                    break;
            }
        }

        private void CreateTrace(ActionExecutingContext filterContext)
        {
            //string actor = "";
            //if (filterContext.HttpContext.User.Identity?.IsAuthenticated == false)
            //{
            //    actor = filterContext.HttpContext.Request.Headers["actor"];
            //}
            _trace = new()
            {
                ControllerName = filterContext.RouteData.Values["controller"]?.ToString(),
                ActionName = filterContext.RouteData.Values["action"]?.ToString(),
                RouteName = filterContext.RouteData.DataTokens["area"]?.ToString() ?? "",

                P_Name = filterContext.HttpContext.User.Identity?.Name?? "",
                P_IsAuthenticated = filterContext.HttpContext.User.Identity?.IsAuthenticated,

                Index1 = "",
                Index2 = "",

                Req_Path = filterContext.HttpContext.Request.HttpContext.Request.Path.ToString(),
                Req_Query = filterContext.HttpContext.Request.HttpContext.Request.QueryString.ToString(),
                Req_Protocal = filterContext.HttpContext.Request.HttpContext.Request.Protocol,
                Req_Timestamp = DateTime.Now,
                Req_LocalIP = filterContext.HttpContext.Connection.LocalIpAddress?.ToString(),
                Req_LocalPort = filterContext.HttpContext.Connection.LocalPort.ToString(),
                Req_RemoteIP = filterContext.HttpContext.Connection.RemoteIpAddress?.ToString(),
                Req_RemotePort = filterContext.HttpContext.Connection.RemotePort.ToString(),
                Req_Method = filterContext.HttpContext.Request.HttpContext.Request.Method?.ToString(),
                Req_Scheme = filterContext.HttpContext.Request.Scheme?.ToString(),
                Req_ContentType = filterContext.HttpContext.Request.ContentType?.ToString(),

                Res_Code = "200",
                Res_Note = ""
            };
            ((NIController)filterContext.Controller)._trace = _trace;
        }

        static object lockSaveToDB = new object();
        private void SaveToDB(Identity_DbContext context)
        {
            lock (lockSaveToDB)
            {
                try
                {
                    context.ControllerTraces.Add(_trace);
                    context.SaveChanges();
                }
                catch (Exception ex)
                {
                    _logger.Error("SaveToDB:" + ex.ToString());
                }
            }
        }
    }

   
    //End

}