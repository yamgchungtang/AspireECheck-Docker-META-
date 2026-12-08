using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace NIGateV3._1.Identity.Models
{
#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
    [Table("ControllerTrace")]
    [Index("Index1", Name = "IX_ControllerTraceId_Index1")]
    [Index("Index2", Name = "IX_ControllerTraceId_Index2")]
    public class ControllerTrace
    {
        public long ControllerTraceId { get; set; }

        [StringLength(75)]
        public string? ControllerName { get; set; }
        [StringLength(75)]

        public string? ActionName { get; set; }
        [StringLength(75)]

        public string? RouteName { get; set; }

        // P_Name for principal Name
        // Widened from 75 alongside the other fields below - the JWT "unique_name"/username claim isn't
        // guaranteed to fit in 75 chars either (e.g. an email-address-style username).
        [StringLength(200)]

        public string? P_Name { get; set; }  // User.Identity.Name
        public bool? P_IsAuthenticated { get; set; } = null; // User.Identity.IsAuthenicated                                   

        // Index keys to help for search


        public string? Index1 { get; set; } = null;
        // Index keys to help for search
        public string? Index2 { get; set; } = null;
        // Req_Path = HttpContext.Request.HttpContext.Request.Path,

        public List<URLParam> Req_ParamList { get; set; } = new();

        // BUGFIX: was [StringLength(75)] - Req_Path/Req_Query are populated from the raw request path and
        // full query string (HttpContext.Request...Path / ...QueryString), not some short fixed-format
        // value. A query string carrying a token or a few filter params (e.g. NIDictionariesController's
        // HSET/HGET ?key=...&field=...&value=<token>) routinely exceeds 75 characters, and every single
        // request through this global [Trace] filter tries to save one of these rows - so any request with
        // a long-enough path/query string threw DbUpdateException ("String or binary data would be
        // truncated") on save. Widened generously since this is best-effort audit data, not something with
        // a real-world length guarantee.
        [StringLength(500)]

        public /*PathString*/string? Req_Path { get; set; }
        //HttpContext.Request.HttpContext.Request.QueryString
        [StringLength(2000)]

        public /*QueryString*/string? Req_Query { get; set; }
        [StringLength(25)]


        //HttpContext.Request.HttpContext.Request.Protocal
        public string? Req_Protocal { get; set; }

        [DataType(DataType.DateTime)]
        public DateTimeOffset? Req_Timestamp { get; set; }  // Initial datatime of the request, controller.Timestamp

        [StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.LocalIpAddress;
        public string? Req_LocalIP { get; set; }
        [StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.LocalPort;
        public string? Req_LocalPort { get; set; }
        [StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.RemoteIpAddress;
        public string? Req_RemoteIP { get; set; }
        [StringLength(50)]

        // HttpContext.Request.HTTPContext.Connection.RemotePort;
        public string? Req_RemotePort { get; set; }
        [StringLength(25)]

        public string? Req_Method { get; set; }  // like POST estra

        //HttpContext.Request.HttpContext.Request.Protocal
        [StringLength(25)]

        public string? Req_Scheme { get; set; }  // like https estra
                                                 // HttpContext.Request.ContentType
        // Widened from 50 - a multipart/form-data upload's Content-Type includes a generated boundary
        // string ("multipart/form-data; boundary=----WebKitFormBoundaryXXXXXXXXXXXXXXXX") that alone can
        // exceed 50 characters.
        [StringLength(300)]

        public string? Req_ContentType { get; set; }  // like Application/Json etc\
        [StringLength(50)]

        public string? Res_Code { get; set; }  // like 200 for success. 200 is alwas for success
        // Widened from 256 for headroom - best-effort diagnostic text, not worth risking another
        // truncation crash over.
        [StringLength(1000)]
        public string? Res_Note { get; set; }  // anything
        public void Add(string tag, string value)
        {
            var v = new URLParam()
            {
                tag = tag,
                value = value
            };

            var rlist = Req_ParamList.FindAll(e => e.tag == tag);
            foreach (var r in rlist)
            {
                rlist.Remove(r);
            }
            Req_ParamList.Add(v);
        }
    }
}
