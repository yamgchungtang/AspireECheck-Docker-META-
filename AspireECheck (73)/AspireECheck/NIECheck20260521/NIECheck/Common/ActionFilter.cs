using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NLog;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.Common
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
        public string OKNote { get; set; } = "";
        public string FailNote { get; set; } = "";
        private ControllerTrace _trace = new();
        private readonly Identity_DbContext _context = new();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {

            CreateTrace(filterContext);
        }
        public override void OnResultExecuted(ResultExecutedContext filterContext)
        {
            _trace = ((NIController)filterContext.Controller)._trace;
            int code = filterContext.HttpContext.Response.StatusCode;
            if (_trace.Res_Note == null)
            {
                _trace.Res_Code = code.ToString();
                if (code >= 200 && code < 300)
                    _trace.Res_Note = OKNote;
                else
                    _trace.Res_Note = FailNote;
            }
            SaveToDB();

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
            lock (lockSaveToDB)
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