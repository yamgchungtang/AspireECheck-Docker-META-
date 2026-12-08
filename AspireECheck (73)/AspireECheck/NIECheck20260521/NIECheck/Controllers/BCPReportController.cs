using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.InputModels;
using NIGateV3._1.OutputModels;
using NIGateV3._1.SignModels;
using NLog;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code
namespace NIGateV3._1.Controllers
{
    /// <summary>
    /// 提供用於查詢 使用者登入和登出報告詳細資訊的 API 端點。
    /// </summary>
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
        /// 報表查詢 - 使用者登出/入明細表
        /// </summary>
        /// <param name="bCPQueryInput3"></param>
        /// <returns></returns>
        /// <remarks>輸入欄位: 分行別代號, 操作者 ID, 日期區域類別, 登入/登出日期(西元)(起/迄), 查詢類別.   輸出欄位: 序號, 操作者姓名, 查詢類別, 登出/登出日期, Client IP Address</remarks>
        [HttpPost]
        public async Task<List<BCPLogReport3>> BCPQueryLogin([FromBody] BCPQueryInput3 bCPQueryInput3, CancellationToken ct = default)
        {
            List<BCPLogReport3> outList = new();


            try
            {
                var query = _context.ControllerTraces.Where(e => 1 == 1);


                query = query.Include(e => e.Req_ParamList);
                query = query.Where(e => (e.ControllerName == "Login" && (e.ActionName == "Login" || e.ActionName == "Logout")));
                if (bCPQueryInput3.p_ID != null) //使用者 ID(20231215_David_補上缺的查詢條件)
                {
                    query = query.Where(e => e.Index1 == bCPQueryInput3.p_ID);
                    //query = query.Where(e => e.Index1.Contains(bCPQueryInput3.p_ID)); //20231215_David_模糊查詢(LIKE)
                }
                //if (bCPQueryInput3.p_Name != null) //使用者姓名
                //{
                //query = query.Where(e => e.P_Name == bCPQueryInput3.p_Name);
                ////query = query.Where(e => e.P_Name.Contains(bCPQueryInput3.p_Name)); //20231215_David_模糊查詢(LIKE)
                //}
                if (bCPQueryInput3.LogType != null) //日期區域類別(20231215_David_補上缺的查詢條件)
                    query = query.Where(e => e.ActionName == bCPQueryInput3.LogType);
                if (bCPQueryInput3.p_DateStart != null) //登入/登出日期(西元年)(起)
                    query = query.Where(e => e.Req_Timestamp >= bCPQueryInput3.p_DateStart);
                if (bCPQueryInput3.p_DateEnd != null) //登入/登出日期(西元年)(迄)
                    query = query.Where(e => e.Req_Timestamp <= bCPQueryInput3.p_DateEnd);
                //if (InData.LogIP != null)
                //query = query.Where(e => e.Req_RemoteIP == InData.LogIP);
                //----------//----------//----------//----------//----------//
                var list = await query.ToListAsync(ct);
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    BCPLogReport3 lg = new()
                    {
                        seqNum = seq++, //序號
                        //----------
                        Id = trace.ControllerTraceId,
                        //----------
                        p_Name = trace.P_Name == null ? trace.Index1 : trace.P_Name, //使用者姓名
                        LogType = trace.ActionName == null ? "Login" : trace.ActionName, //查詢類別
                        LogTime = (trace.Req_Timestamp) ?? DateTimeOffset.Now, //登入/登出時間
                        LogIP = trace.Req_RemoteIP, //Client IP Address
                    };


                    outList.Add(lg);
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
    }
}
