using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using NLog;
using StackExchange.Redis;
using System.Diagnostics;
using NIAdminV1.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Telerik.SvgIcons;
using Microsoft.CodeAnalysis.Differencing;
using static System.Net.Mime.MediaTypeNames;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using static System.Runtime.InteropServices.JavaScript.JSType;
using String = System.String;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIAdminV1.Common
{
    public class NIController : Controller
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
    public class TraceAttribute : ActionFilterAttribute
	{
        public string Mode { get; set; } = "1";
        public string OKNote { get; set; } = "";
		public string FailNote { get; set; } = "";
		private ControllerTrace _trace = new();
		private readonly Identity_DbContext _context = new();
		private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private Stopwatch stopwatch = new Stopwatch();

        private TimeSpan startCpuTime;
        private DateTime startTime;

        private long startmemoryUsed;
        // Get other information such as working set (physical memory)
        private long startworkingSet;
        public IRedisHelper _Redis;  //   tang 20240703
		public TraceAttribute()
		{
            _Redis = new MySetting().redisHelper;
            Mode = new MySetting().traceMode;

        }

		public override void OnActionExecuting(ActionExecutingContext filterContext)
		{
            CreateTrace(filterContext);
			//////////////20240703//////////////////
			if (Mode == "0")
			{
				string key = _trace.ControllerName + "." + _trace.ActionName;
				string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
				key = str1 + "." + key;
				string value = DateTimeOffset.Now.ToString("yyyyMMddHHmmssffffff");
				_Redis.HashSet("TraceIn", key, value);
			}
			////////////////////////////////////////
			if(Mode == "1")
			{
                string str1 = System.Environment.MachineName;
                _trace.Req_LocalIP = str1;
                _trace.Index2 = "Enter";

                using (Process process = Process.GetCurrentProcess())
                {
                    // Capture the start CPU time
                    startCpuTime = process.TotalProcessorTime;
                    startTime = DateTime.UtcNow;

                    startmemoryUsed = process.PrivateMemorySize64;
                    // Get other information such as working set (physical memory)
                    startworkingSet = process.WorkingSet64;


                    string str = $"MUsed:{startmemoryUsed / 1024 / 1024}MB" +
                    $"PMem:{startworkingSet / 1024 / 1024}MB";

                    //string str = $"MUsed:{memoryUsed / 1024 / 1024}MB" +
                    //$"PMem:{workingSet / 1024 / 1024}MB" + $" CPU:{cpuUsage:F2}%";
                    ////Console.WriteLine($"CPU Usage: {cpuUsage:F2}%");
                    _trace.Req_LocalPort = str;
                }

                long startBytes = GC.GetAllocatedBytesForCurrentThread();
                _trace.Index2 = $"Enter ";
                stopwatch.Start();
                try
                {
                    _context.ControllerTraces.Add(_trace);
                    _context.SaveChanges();
                }
                catch (Exception ex)
                {
                    _logger.Error("Enter TraceMode==1 save error:" + ex.ToString());
                    //_logger.Trace

                }
            }
            if (Mode == "2")
            {
                string str1 = System.Environment.MachineName;
                string key = _trace.ControllerName + "." + _trace.ActionName;
                key = str1 + "." + key;
                string value = DateTimeOffset.Now.ToString("yyyyMMddHHmmssffffff");
                _Redis.HashSet("TraceIn", key, value);

                _trace.Req_LocalIP = str1;
                _trace.Index2 = "Enter";
                try
                {
                    _context.ControllerTraces.Add(_trace);
                    _context.SaveChanges();
                }
                catch (Exception ex)
                {
                    _logger.Error("Enter TraceMode==1 save error:" + ex.ToString());
                    //_logger.Trace

                }
            }
        }
		public override void OnResultExecuted(ResultExecutedContext filterContext)
		{
			_trace = ((NIController)filterContext.Controller)._trace;
            //////////////20240703//////////////////
            //string key = _trace.ControllerName + "." + _trace.ActionName;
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

            //////////////20240703//////////////////
            if (Mode == "0")
            {
                SaveToDB();

                string key = _trace.ControllerName + "." + _trace.ActionName;
                string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
                key = str1 + "." + key;

                var b = _Redis.HashDeleteAsync("TraceIn", key).Result;
                //var mytask = _Redis.HashDeleteAsync("TraceIn", key);
                //mytask.Wait();
            }
            else if (Mode == "1")
            {
                stopwatch.Stop();

                // Get the elapsed time in ticks (1 tick = 100 nanoseconds)
                long ticks = stopwatch.ElapsedTicks;

                // Convert ticks to nanoseconds (1 tick = 100 nanoseconds)
                long nanoseconds = ticks * (1_000_000_000 / Stopwatch.Frequency);

                //Console.WriteLine($"Time elapsed: {nanoseconds} nanoseconds");

                using (Process process = Process.GetCurrentProcess())
                {

                    // Get the memory usage (in bytes)
                    long memoryUsed = process.PrivateMemorySize64;
                    // Get other information such as working set (physical memory)
                    long workingSet = process.WorkingSet64;


                    //// Capture the start CPU time
                    //TimeSpan startCpuTime = process.TotalProcessorTime;
                    //DateTime startTime = DateTime.UtcNow;

                    //// Wait for a second (or any interval you want to measure over)
                    //Thread.Sleep(1000);

                    // Capture the end CPU time
                    TimeSpan endCpuTime = process.TotalProcessorTime;
                    DateTime endTime = DateTime.UtcNow;

                    // Calculate CPU usage as a percentage
                    double cpuUsedMs = (endCpuTime - startCpuTime).TotalMilliseconds;
                    double totalTimeMs = (endTime - startTime).TotalMilliseconds;
                    double cpuUsage = (cpuUsedMs / totalTimeMs) * 100 / Environment.ProcessorCount;

                    long memDif = memoryUsed- startmemoryUsed;

                    string str = $"MUsed:{startmemoryUsed / 1024 / 1024}MB" +
                    $"MDif:{memDif/1024}KB" +
                    $"PMem:{workingSet / 1024 / 1024}MB" + $" CPU:{cpuUsage:F2}%";

                    //string str = $"MUsed:{memoryUsed / 1024 / 1024}MB" +
                    //$"PMem:{workingSet / 1024 / 1024}MB" + $" CPU:{cpuUsage:F2}%";
                    ////Console.WriteLine($"CPU Usage: {cpuUsage:F2}%");
                    _trace.Req_LocalPort = str;
                
                    //long endBytes = GC.GetAllocatedBytesForCurrentThread();

                    //float nanosecondsFloat = (float)nanoseconds / 1000000000L;
                    float secondsFloat = (float)totalTimeMs / 1000.0f;
                    secondsFloat = MathF.Round(secondsFloat, 3);
                    _trace.Index2 += $" Exit:{secondsFloat}s";
                }

                if(_trace.ControllerTraceId !=0) _context.Entry(_trace).State = EntityState.Modified;
                else _context.Entry(_trace).State = EntityState.Added;
                //if(_trace.Req_ParamList != null && _trace.Req_ParamList.Count >0)
                //    _context.Entry(_trace.Req_ParamList).State = EntityState.Added;
                try
                {
                    //_context.ControllerTraces.Add(_trace);
                    _context.SaveChanges();
                }
                catch (Exception ex)
                {
                    _logger.Error("Complete TraceMode==1 save error:" + ex.ToString());
                }
            }
            else if (Mode == "2")
            {
                string key = _trace.ControllerName + "." + _trace.ActionName;
                string str1 = System.Environment.MachineName;  // returns the computer's NetBIOS name
                key = str1 + "." + key;

                var b = _Redis.HashDeleteAsync("TraceIn", key).Result;
                //var mytask = _Redis.HashDeleteAsync("TraceIn", key);
                //mytask.Wait();


                _trace.Index2 = "Complete";
                _context.Entry(_trace).State = EntityState.Modified;
                //if(_trace.Req_ParamList != null && _trace.Req_ParamList.Count >0)
                //    _context.Entry(_trace.Req_ParamList).State = EntityState.Added;

                try
                {
                    //_context.ControllerTraces.Add(_trace);
                    _context.SaveChanges();
                }
                catch (Exception ex)
                {
                    _logger.Error("Complete TraceMode==1 save error:" + ex.ToString());
                }
            }
            ////////////////////////////////////////////
            //try
            //{
            //    //var context = ((NIController)filterContext.Controller)._context;

            //    //var context = Identity_DbContext.Create();
            //    _context.ControllerTraces.Add(_trace);
            //    _context.SaveChanges();
            //}
            //catch (Exception ex)
            //{
            //    _logger.Error("SaveToDB:" + ex.ToString());
            //}
        }
		private void CreateTrace(ActionExecutingContext filterContext)
		{
			_trace = new()
			{
				ControllerName = filterContext.RouteData.Values["controller"]?.ToString(),
				ActionName = filterContext.RouteData.Values["action"]?.ToString(),
				RouteName = filterContext.RouteData.DataTokens["area"]?.ToString() ?? "",

				P_Name = filterContext.HttpContext.User.Identity?.Name,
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
        //
        static object lockSaveToDB = new object();
        private void SaveToDB()
		{
			lock(lockSaveToDB)
			{
				try
				{
					_context.ControllerTraces.Add(_trace);
					_context.SaveChanges();
				}
				catch (Exception ex)
				{
					_logger.Error("SaveToDB:" + ex.ToString());
					//_logger.Trace

				}
			}
		}
	}

   
    //End

}