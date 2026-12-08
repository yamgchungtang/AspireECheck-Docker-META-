using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace NIECheckCommon.Models
{
      public class ControllerTraceQuery
    {
        public long? ControllerTraceId { get; set; } = null;

        //[StringLength(75)]
        public string? ControllerName { get; set; } = null;
        //[StringLength(75)]

        public string? ActionName { get; set; } = null;
        //[StringLength(75)]

        public string? RouteName { get; set; } = null;

        // P_Name for principal Name


        public string? P_Name { get; set; } = null;  // User.Identity.Name
        public bool? P_IsAuthenticated { get; set; } = null; // User.Identity.IsAuthenicated                                   

        // Index keys to help for search


        public string? Index1 { get; set; } = null;
        // Index keys to help for search
        public string? Index2 { get; set; } = null;
        // Req_Path = HttpContext.Request.HttpContext.Request.Path,

        //[StringLength(75)]

        public /*PathString*/string? Req_Path { get; set; } = null;
        //HttpContext.Request.HttpContext.Request.QueryString
        //[StringLength(75)]

        public /*QueryString*/string? Req_Query { get; set; } = null;
        //[StringLength(25)]
        //HttpContext.Request.HttpContext.Request.Protocal
        public string? Req_Protocal { get; set; } = null;

        [DataType(DataType.DateTime)]
        public DateTimeOffset? Req_TimestampBegin { get; set; } = null;// Initial datatime of the request, controller.Timestamp

        [DataType(DataType.DateTime)]
        public DateTimeOffset? Req_TimestampEnd { get; set; } = null;// Initial datatime of the request, controller.Timestamp

        //[StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.LocalIpAddress;
        public string? Req_LocalIP { get; set; } = null;
        //[StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.LocalPort;
        public string? Req_LocalPort { get; set; } = null;
        //[StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.RemoteIpAddress;
        public string? Req_RemoteIP { get; set; } = null;
        //[StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.RemotePort;
        public string? Req_RemotePort { get; set; } = null;
        //[StringLength(25)]

        public string? Req_Method { get; set; } = null;// like POST estra

        //HttpContext.Request.HttpContext.Request.Protocal
        //[StringLength(25)]

        public string? Req_Scheme { get; set; } = null; // like https estra
                                                        // HttpContext.Request.ContentType
                                                        //[StringLength(50)]

        public string? Req_ContentType { get; set; } = null;  // like Application/Json etc\
        //[StringLength(50)]

        public string? Res_Code { get; set; } = null; // like 200 for success. 200 is alwas for success
        //[StringLength(256)]
        public string? Res_Note { get; set; } = null; // anything


        public Dictionary<string, string>? Req_ParamList { get; set; } = null;

    }

    public class ControllerTraceQueryEx : ControllerTraceQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}
