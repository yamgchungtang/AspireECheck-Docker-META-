using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver.Linq;
using Newtonsoft.Json;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
//using NIAdminV1.SignModels;
using NLog;
using System.ComponentModel.DataAnnotations;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code
namespace NIAdminV1.Controllers
{
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class BCPReportController : NIController/*ControllerBase*/
    {
        #region initial
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _dictionary;

        public BCPReportController(UserManager<Custom_IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<Custom_IdentityUser> signInManager,
            IConfiguration config,
            Identity_DbContext context,
            IRedisHelper redis,
            INIDictionaryService niDic)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _config = config;
            _context = context;
            _Redis = redis;
            _dictionary = niDic;
        }
        #endregion initial

        /// <summary>
        /// 報表查詢 - 使用者登 出/入 明細表
        /// </summary>
        /// <param name="bCPQueryInput3"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 識別號, 分行別, 登 出/入 類別, 登 出/入 日期(西元)(起/迄)
        /// 輸出欄位: ID, 序號, 識別號, 姓名, 分行別, 登 出/入 類別, 登 出/入 日期/時間, 登 出/入 IP Address
        /// </remarks>
        //[HttpPost]
        //public async Task<List<BCPLogReport3>> BCPQueryLogin([FromBody] BCPQueryInput3 bCPQueryInput3, bool Flag)
        //{
        //    List<BCPLogReport3> outList = new();


        //    try
        //    {
        //        var query = _context.ControllerTraces.Where(e => 1 == 1);
        //        var query2 = _context.Users.Where(e => 1 == 1); //20231215_David_補上缺的查詢條件(分行別)


        //        query = query.Include(e => e.Req_ParamList);
        //        query = query.Where(e => ((e.ControllerName == "Login") && ((e.ActionName == "Login") || (e.ActionName == "Logout"))));
        //        if (!string.IsNullOrEmpty(bCPQueryInput3.p_ID)) //識別號(20231215_David_補上缺的查詢條件)
        //        {
        //            if (Flag)
        //                query = query.Where(e => (e.Index1.Contains(bCPQueryInput3.p_ID) || e.P_Name.Contains(bCPQueryInput3.p_ID))); //20231215_David_模糊查詢(LIKE)
        //            else
        //                query = query.Where(e => ((e.Index1 == bCPQueryInput3.p_ID) || (e.P_Name == bCPQueryInput3.p_ID)));
        //        }
        //        //if (!string.IsNullOrEmpty(bCPQueryInput3.p_Name)) //姓名
        //        //{
        //            //if (Flag)
        //                //query = query.Where(e => e.P_Name.Contains(bCPQueryInput3.p_Name)); //20231215_David_模糊查詢(LIKE)
        //            //else
        //                //query = query.Where(e => e.P_Name == bCPQueryInput3.p_Name);
        //        //}
        //        if (!string.IsNullOrEmpty(bCPQueryInput3.LogType)) //登 出/入 類別(20231215_David_補上缺的查詢條件)
        //            query = query.Where(e => e.ActionName == bCPQueryInput3.LogType);
        //        if (!string.IsNullOrEmpty(bCPQueryInput3.LogDateStart.ToString())) //登 出/入 日期(西元年)(起)
        //            query = query.Where(e => ((e.Req_Timestamp.Value.Year * 10000) + (e.Req_Timestamp.Value.Month * 100) + e.Req_Timestamp.Value.Day) >= ((bCPQueryInput3.LogDateStart.Value.Year * 10000) + (bCPQueryInput3.LogDateStart.Value.Month * 100) + bCPQueryInput3.LogDateStart.Value.Day));
        //        if (!string.IsNullOrEmpty(bCPQueryInput3.LogDateEnd.ToString())) //登 出/入 日期(西元年)(迄)
        //            query = query.Where(e => ((e.Req_Timestamp.Value.Year * 10000) + (e.Req_Timestamp.Value.Month * 100) + e.Req_Timestamp.Value.Day) <= ((bCPQueryInput3.LogDateEnd.Value.Year * 10000) + (bCPQueryInput3.LogDateEnd.Value.Month * 100) + bCPQueryInput3.LogDateEnd.Value.Day));
        //        //if (!string.IsNullOrEmpty(bCPQueryInput3.LogIP)) //登 出/入 IP Address
        //        //{
        //            ////query = query.Where(e => e.Req_RemoteIP == bCPQueryInput3.LogIP);
        //            //query = query.Where(e => e.Req_RemoteIP.Contains(bCPQueryInput3.LogIP)); //20231215_David_模糊查詢(LIKE)
        //        //}
        //        query = query.OrderByDescending(e => e.Req_Timestamp);
        //        //----------//----------//----------//----------//----------//
        //        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(query);
        //        var list2 = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(query2); //20231215_David_補上缺的查詢條件(分行別)
        //        //----------
        //        int seq = 1;


        //        foreach (var trace in list)
        //        {
        //            BCPLogReport3 lg = new()
        //            {
        //                Id = trace.ControllerTraceId,
        //                //----------
        //                seqNum = seq, //序號
        //                //----------
        //                p_ID = trace.P_Name == null ? trace.Index1 : trace.P_Name, //識別號
        //                LogType = trace.ActionName == null ? "Login" : trace.ActionName, //登 出/入 類別
        //                LogTime = (trace.Req_Timestamp) ?? DateTimeOffset.Now, //登 出/入 日期/時間
        //                LogIP = trace.Req_RemoteIP, //登 出/入 IP
        //            };
        //            //----------
        //            string userNameStr = "";
        //            string companyCodeStr = "";
        //            //----------
        //            bool flag = false; //20231215_David_補上缺的查詢條件(分行別)


        //            foreach (var user in list2) //20231215_David_補上缺的查詢條件(分行別)
        //            {
        //                if (user.Uid == lg.p_ID)
        //                {
        //                    if (user.Uname != null)
        //                        userNameStr = "" + user.Uname;
        //                    if (user.Companycode != null)
        //                        companyCodeStr = "" + user.Companycode;
        //                    //----------
        //                    if (bCPQueryInput3.BankBranchCode != null)
        //                    {
        //                        if (user.Companycode != null)
        //                        {
        //                            if (Flag)
        //                            {
        //                                if (user.Companycode.Contains(bCPQueryInput3.BankBranchCode)) //20231215_David_模糊查詢(LIKE)
        //                                    flag = true;
        //                            }
        //                            else
        //                            {
        //                                if (user.Companycode == bCPQueryInput3.BankBranchCode)
        //                                    flag = true;
        //                            }
        //                        }
        //                    }
        //                    else
        //                        flag = true;

        //                    break;
        //                }
        //            }

        //            if (flag) //20231215_David_補上缺的查詢條件(分行別)
        //            {
        //                if (!string.IsNullOrEmpty(userNameStr))
        //                {
        //                    if (!string.IsNullOrEmpty(userNameStr.Trim()))
        //                        lg.p_Name = "" + userNameStr; //姓名
        //                    else
        //                        lg.p_Name = null; //姓名
        //                }
        //                else
        //                    lg.p_Name = null; //姓名
        //                if (!string.IsNullOrEmpty(companyCodeStr))
        //                {
        //                    if (!string.IsNullOrEmpty(companyCodeStr.Trim()))
        //                        lg.BankBranchCode = "" + companyCodeStr; //分行別
        //                    else
        //                        lg.BankBranchCode = null; //分行別
        //                }
        //                else
        //                    lg.BankBranchCode = null; //分行別

        //                seq += 1;

        //                outList.Add(lg);
        //            }
        //        }

        //        SaveTrace(int.Parse("0"), "成功");


        //        return outList;
        //    }
        //    catch //(Exception ex)
        //    {
        //        SaveTrace(int.Parse("1"), "失敗");


        //        return outList;
        //    }
        //    return outList;
        //}

        /// <summary>
        /// Queries controller trace records based on the provided filter criteria.
        /// </summary>
        /// <param name="checkinfo">The query filter containing optional criteria for filtering controller traces.</param>
        /// <returns>A list of controller trace records matching the specified criteria, or an empty list if an error occurs.</returns>
        [HttpPost]
        public async Task<ActionResult<List<ControllerTrace>>> QueryControllerTrace(ControllerTraceQuery checkinfo, CancellationToken ct = default)
        {
            List<ControllerTrace> listCheckInfoDB = new();
            try
            {
                var query = _context.ControllerTraces
                    .Include(c => c.Req_ParamList)
                    .AsQueryable();

                if (checkinfo.Req_TimestampBegin != null)
                    query = query.Where(e => e.Req_Timestamp >= checkinfo.Req_TimestampBegin);

                if (checkinfo.Req_TimestampEnd != null)
                    query = query.Where(e => e.Req_Timestamp <= checkinfo.Req_TimestampEnd);

                if (!string.IsNullOrEmpty(checkinfo.ActionName))
                    query = query.Where(c => c.ActionName.StartsWith(checkinfo.ActionName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Query))
                    query = query.Where(c => c.Req_Query.StartsWith(checkinfo.Req_Query));

                if (!string.IsNullOrEmpty(checkinfo.ControllerName))
                    query = query.Where(c => c.ControllerName.StartsWith(checkinfo.ControllerName));

                if (!string.IsNullOrEmpty(checkinfo.P_Name))          // ✅ 只保留一次
                    query = query.Where(c => c.P_Name.StartsWith(checkinfo.P_Name));

                if (!string.IsNullOrEmpty(checkinfo.Index1))
                    query = query.Where(c => c.Index1.StartsWith(checkinfo.Index1));

                if (!string.IsNullOrEmpty(checkinfo.Index2))
                    query = query.Where(c => c.Index2.StartsWith(checkinfo.Index2));

                if (checkinfo.P_IsAuthenticated != null)
                    query = query.Where(c => c.P_IsAuthenticated == checkinfo.P_IsAuthenticated);

                if (!string.IsNullOrEmpty(checkinfo.Req_ContentType))
                    query = query.Where(c => c.Req_ContentType.Equals(checkinfo.Req_ContentType));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalIP))
                    query = query.Where(c => c.Req_LocalIP.StartsWith(checkinfo.Req_LocalIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_LocalPort))
                    query = query.Where(c => c.Req_LocalPort.StartsWith(checkinfo.Req_LocalPort));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemoteIP))
                    query = query.Where(c => c.Req_RemoteIP.StartsWith(checkinfo.Req_RemoteIP));

                if (!string.IsNullOrEmpty(checkinfo.Req_RemotePort))
                    query = query.Where(c => c.Req_RemotePort.StartsWith(checkinfo.Req_RemotePort));

                if (!string.IsNullOrEmpty(checkinfo.Res_Code))
                    query = query.Where(c => c.Res_Code.StartsWith(checkinfo.Res_Code));

                if (!string.IsNullOrEmpty(checkinfo.Res_Note))
                    query = query.Where(c => c.Res_Note.StartsWith(checkinfo.Res_Note));

                if (!string.IsNullOrEmpty(checkinfo.RouteName))
                    query = query.Where(c => c.RouteName.StartsWith(checkinfo.RouteName));

                if (!string.IsNullOrEmpty(checkinfo.Req_Scheme))
                    query = query.Where(c => c.Req_Scheme.StartsWith(checkinfo.Req_Scheme));


                if(checkinfo.Req_ParamList!=null)
                {
                    foreach (var param in checkinfo.Req_ParamList)
                    {
                        if (!string.IsNullOrEmpty(param.Key) && !string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key) && d.value.StartsWith(param.Value)));
                        }
                        else if (!string.IsNullOrEmpty(param.Key))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.tag.Equals(param.Key)));
                        }
                        else if (!string.IsNullOrEmpty(param.Value))
                        {
                            query = query.Where(c => c.Req_ParamList.Any(d => d.value.StartsWith(param.Value)));
                        }
                    }
                }

                //query = query.Where(c => c.Req_ParamList != null && (c.Req_ParamList.Where(d=>d.tag)));


                listCheckInfoDB = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                                    .ToListAsync(query, ct);
                return Ok(listCheckInfoDB);
            }
            catch (Exception ex)
            {
                return Ok(listCheckInfoDB);
            }
        }
        /// <summary>
        /// 報表查詢 - 使用者登 出/入 明細表
        /// </summary>
        /// <param name="bCPQueryInput3"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 識別號, 分行別, 登 出/入 類別, 登 出/入 日期(西元)(起/迄)
        /// 輸出欄位: ID, 序號, 識別號, 姓名, 分行別, 登 出/入 類別, 登 出/入 日期/時間, 登 出/入 IP Address
        /// </remarks>
        [HttpPost]
        public async Task<List<BCPLogReport3>> BCPQueryLogin([FromBody] BCPQueryInput3 bCPQueryInput3, bool Flag, CancellationToken ct = default)
        {
            List<BCPLogReport3> outList = new();


            try
            {
                var query = _context.ControllerTraces.Where(e => 1 == 1);
                var query2 = _context.Users.Where(e => 1 == 1); //20231215_David_補上缺的查詢條件(分行別)


                query = query.Include(e => e.Req_ParamList);
                query = query.Where(e => ((e.ControllerName == "Login") && ((e.ActionName == "Login") || (e.ActionName == "Logout"))));
                if (!string.IsNullOrEmpty(bCPQueryInput3.p_ID)) //識別號(20231215_David_補上缺的查詢條件)
                {
                    if (Flag)
                        query = query.Where(e => (e.Index1.Contains(bCPQueryInput3.p_ID) || e.P_Name.Contains(bCPQueryInput3.p_ID))); //20231215_David_模糊查詢(LIKE)
                    else
                        query = query.Where(e => ((e.Index1 == bCPQueryInput3.p_ID) || (e.P_Name == bCPQueryInput3.p_ID)));
                }
                //if (!string.IsNullOrEmpty(bCPQueryInput3.p_Name)) //姓名
                //{
                //if (Flag)
                //query = query.Where(e => e.P_Name.Contains(bCPQueryInput3.p_Name)); //20231215_David_模糊查詢(LIKE)
                //else
                //query = query.Where(e => e.P_Name == bCPQueryInput3.p_Name);
                //}
                if (!string.IsNullOrEmpty(bCPQueryInput3.LogType)) //登 出/入 類別(20231215_David_補上缺的查詢條件)
                    query = query.Where(e => e.ActionName == bCPQueryInput3.LogType);
                if (!string.IsNullOrEmpty(bCPQueryInput3.LogDateStart.ToString())) //登 出/入 日期(西元年)(起)
                    query = query.Where(e => ((e.Req_Timestamp.Value.Year * 10000) + (e.Req_Timestamp.Value.Month * 100) + e.Req_Timestamp.Value.Day) >= ((bCPQueryInput3.LogDateStart.Value.Year * 10000) + (bCPQueryInput3.LogDateStart.Value.Month * 100) + bCPQueryInput3.LogDateStart.Value.Day));
                if (!string.IsNullOrEmpty(bCPQueryInput3.LogDateEnd.ToString())) //登 出/入 日期(西元年)(迄)
                    query = query.Where(e => ((e.Req_Timestamp.Value.Year * 10000) + (e.Req_Timestamp.Value.Month * 100) + e.Req_Timestamp.Value.Day) <= ((bCPQueryInput3.LogDateEnd.Value.Year * 10000) + (bCPQueryInput3.LogDateEnd.Value.Month * 100) + bCPQueryInput3.LogDateEnd.Value.Day));
                //if (!string.IsNullOrEmpty(bCPQueryInput3.LogIP)) //登 出/入 IP Address
                //{
                ////query = query.Where(e => e.Req_RemoteIP == bCPQueryInput3.LogIP);
                //query = query.Where(e => e.Req_RemoteIP.Contains(bCPQueryInput3.LogIP)); //20231215_David_模糊查詢(LIKE)
                //}
                query = query.OrderByDescending(e => e.Req_Timestamp);
                //----------//----------//----------//----------//----------//
                // Fully-qualified like the ToListAsync call above (line ~296-297) - both
                // Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions and MongoDB.Driver.Linq
                // (the latter used elsewhere in this controller for actual Mongo operations) declare an
                // identical-signature ToListAsync<TSource>(IQueryable<TSource>, CancellationToken), so an
                // unqualified query.ToListAsync() is ambiguous (CS0121) wherever both usings are in scope -
                // even though query/query2 here are plain EF Core queries (_context.ControllerTraces /
                // _context.Users), never Mongo.
                var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(query, ct);
                var list2 = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(query2, ct); //20231215_David_補上缺的查詢條件(分行別)
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    BCPLogReport3 lg = new()
                    {
                        Id = trace.ControllerTraceId,
                        //----------
                        seqNum = seq, //序號
                        //----------
                        p_ID = trace.P_Name == null ? trace.Index1 : trace.P_Name, //識別號
                        LogType = trace.ActionName == null ? "Login" : trace.ActionName, //登 出/入 類別
                        LogTime = (trace.Req_Timestamp) ?? DateTimeOffset.Now, //登 出/入 日期/時間
                        LogIP = trace.Req_RemoteIP, //登 出/入 IP
                    };
                    //----------
                    string userNameStr = "";
                    string companyCodeStr = "";
                    //----------
                    bool flag = false; //20231215_David_補上缺的查詢條件(分行別)


                    foreach (var user in list2) //20231215_David_補上缺的查詢條件(分行別)
                    {
                        if (user.Uid == lg.p_ID)
                        {
                            if (user.Uname != null)
                                userNameStr = "" + user.Uname;
                            if (user.Companycode != null)
                                companyCodeStr = "" + user.Companycode;
                            //----------
                            if (bCPQueryInput3.BankBranchCode != null)
                            {
                                if (user.Companycode != null)
                                {
                                    if (Flag)
                                    {
                                        if (user.Companycode.Contains(bCPQueryInput3.BankBranchCode)) //20231215_David_模糊查詢(LIKE)
                                            flag = true;
                                    }
                                    else
                                    {
                                        if (user.Companycode == bCPQueryInput3.BankBranchCode)
                                            flag = true;
                                    }
                                }
                            }
                            else
                                flag = true;

                            break;
                        }
                    }

                    if (flag) //20231215_David_補上缺的查詢條件(分行別)
                    {
                        if (!string.IsNullOrEmpty(userNameStr))
                        {
                            if (!string.IsNullOrEmpty(userNameStr.Trim()))
                                lg.p_Name = "" + userNameStr; //姓名
                            else
                                lg.p_Name = null; //姓名
                        }
                        else
                            lg.p_Name = null; //姓名
                        if (!string.IsNullOrEmpty(companyCodeStr))
                        {
                            if (!string.IsNullOrEmpty(companyCodeStr.Trim()))
                                lg.BankBranchCode = "" + companyCodeStr; //分行別
                            else
                                lg.BankBranchCode = null; //分行別
                        }
                        else
                            lg.BankBranchCode = null; //分行別

                        seq += 1;

                        outList.Add(lg);
                    }
                }

                SaveTrace(int.Parse("0"), "成功");


                return outList;
            }
            catch //(Exception ex)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return outList;
            }
            return outList;
        }
        /// <summary>
        /// 報表查詢輸入 - 使用者登 出/入 明細表
        /// 輸入欄位: 識別號, 分行別,  登 出/入 類別, 登 出/入 日期(西元)(起/迄)
        /// </summary>
        public class BCPQueryInput3
        {
            [StringLength(50)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "識別號")]
            public string? p_ID { get; set; }
            //[StringLength(50)] //20250208_David
            ////[Required] //20250208_David
            //[Display(Name = "姓名")]
            //public string? p_Name { get; set; }

            [StringLength(500)] //20250208_David
                                //[Required] //20250208_David
                                //[Display(Name = "分行別編號")]
            [Display(Name = "分行別")] //20250208_David
            public string? BankBranchCode { get; set; }
            //[StringLength(500)] //20250208_David
            ////[Required] //20250208_David
            //[Display(Name = "分行別名稱")]
            //public string? BankBranchName { get; set; }

            /*
            [Display(Name = "日期區域類別")]
            public string? DataType { get; set; } //0: 一般資料區域, 1: 歷史資料區域
             */

            [StringLength(10)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "登 出/入 類別")]
            public string? LogType { get; set; } //"": 全部, Login: 登入, Logout: 登出
                                                 //[Required] //20250208_David
            [Display(Name = "登 出/入 日期(西元)(起)")]
            public DateTimeOffset? LogDateStart { get; set; }
            //[Required] //20250208_David
            [Display(Name = "登 出/入 日期(西元)(迄)")]
            public DateTimeOffset? LogDateEnd { get; set; }
            //[StringLength(50)] //20250208_David
            ////[Required] //20250208_David
            //[Display(Name = "登 出/入 IP")]
            //public string? LogIP { get; set; }


        }


        /// <summary>
        /// 報表查詢輸出 - 使用者登 出/入 明細表
        /// 輸出欄位: ID, 序號, 識別號, 姓名, 分行別, 登 出/入 類別, 登 出/入 日期/時間, 登 出/入 IP Address
        /// </summary>
        public class BCPLogReport3
        {
            [Required] //20250208_David
            public Int64 Id { get; set; } = 0;
            //----------
            [Required] //20250208_David
            [Display(Name = "序號")]
            public int seqNum { get; set; } = 0;
            //----------
            [StringLength(50)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "識別號")]
            public string? p_ID { get; set; }
            [StringLength(50)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "姓名")]
            public string? p_Name { get; set; }

            [StringLength(500)] //20250208_David
                                //[Required] //20250208_David
                                //[Display(Name = "分行別編號")]
            [Display(Name = "分行別")] //20250208_David
            public string? BankBranchCode { get; set; }
            //[StringLength(500)] //20250208_David
            ////[Required] //20250208_David
            //[Display(Name = "分行別名稱")]
            //public string? BankBranchName { get; set; }

            [StringLength(50)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "登 出/入 類別")]
            public string? LogType { get; set; }
            [Display(Name = "登 出/入 日期/時間")]
            //[Required] //20250208_David
            public DateTimeOffset? LogTime { get; set; }
            [StringLength(50)] //20250208_David
                               //[Required] //20250208_David
            [Display(Name = "登 出/入 IP Address")]
            public string? LogIP { get; set; }

            [StringLength(10)] //20250208_David
            public string LogResult { get; set; }

            public string LogRemark { get; set; }
        }
    }
}
