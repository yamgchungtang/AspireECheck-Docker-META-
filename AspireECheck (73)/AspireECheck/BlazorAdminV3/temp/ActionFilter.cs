using BorderColliePaperlessV1.Identity;
using BorderColliePaperlessV1.Identity.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using NLog;
using StackExchange.Redis;
using System.Diagnostics;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace BorderColliePaperlessV1.Common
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
                
                    long endBytes = GC.GetAllocatedBytesForCurrentThread();

                    //float nanosecondsFloat = (float)nanoseconds / 1000000000L;
                    float secondsFloat = (float)totalTimeMs / 1000.0f;
                    secondsFloat = MathF.Round(secondsFloat, 3);
                    _trace.Index2 += $" Exit:{secondsFloat}s";
                }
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