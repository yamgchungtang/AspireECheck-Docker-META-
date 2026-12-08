using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.MegaController;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class SupervisorUploadDebitController : NIController //中心主管_作業管理_主管上傳扣帳
    {
        private readonly MegaContext _context;

        public SupervisorUploadDebitController(MegaContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<string>> InitialTimeSUD()
        {
            string rtn = "";
            try
            {
                rtn = await _context.PgMons
                   .Where(p => p.PgName == "Do_349C" || p.PgName == "Do349C")
                   .OrderByDescending(p => p.LastRunTime)
                   .Select(p => p.LastRunTime)
                   .FirstOrDefaultAsync();
                if (rtn == null) rtn = "";
            }
            catch
            {
            }
            return rtn;
        }

        [HttpGet]
        public async Task<ActionResult<List<SupervisorUploadDebitDTOin>>> InitialSUD()
        {
            List<SupervisorUploadDebitDTOin> rtnList = new List<SupervisorUploadDebitDTOin>();
            int i = 1;
            try
            {
                TimeZoneInfo taipeiZone = TimeZoneInfo.FindSystemTimeZoneById("Taipei Standard Time");
                DateTime taipeiNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, taipeiZone);
                string StartDay = taipeiNow.ToString("yyyyMMdd");

                var dataList = await _context.PgMons
                     .Where(p => string.Compare(p.PreRunTime, StartDay) >= 0 &&
                               string.Compare(p.PreRunTime, StartDay + "Z") <= 0)
                    .OrderBy(p => p.PreRunTime)
                    .ToListAsync();

                foreach(var item in dataList)
                {
                    if (item.MsgNote.Equals("ErrTO")) item.RunUser = "[非正常完成!]";
                    if (item.PreRunTime.Length >= 14) item.PreRunTime = ReformatDateTimeString(item.PreRunTime);
                    if (item.LastRunTime.Length >= 14) item.LastRunTime = ReformatDateTimeString(item.LastRunTime);

                    if (item.PgName.Equals("Do_349C")) item.MsgNote = "[" + item.PgType + "]" + "系統批次扣帳." + item.RunUser;
                    else
                    {
                        item.MsgNote = "[" + item.PgType + "]" + "系統批次扣帳." + "[" + item.LastRunTime + "]" + item.RunUser;
                    }

                    var rtn = new SupervisorUploadDebitDTOin()
                    {
                        Id = i,
                        PgType = item.PgType,
                        PgName = item.PgName,
                        PreRunTime = item.PreRunTime,
                        LastRunTime = item.LastRunTime,
                        RunUser = item.RunUser,
                        MsgNote = item.MsgNote,
                        PgStatus = item.PgStatus
                    };
                    rtnList.Add(rtn);
                    i++;
                }
            }
            catch
            {
            }
            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<BillInfoEnquiryDTOout>> SubmitSUD(SupervisorUploadDebitDTOin inData)
        {
            try
            {
                //待處理 須找到Doc349類別
            }
            catch (Exception ex)
            {

            }

            return NoContent();
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidSUD(BillInfoEnquiryDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

        private string ReformatDateTimeString(string input)
        {
            if (DateTime.TryParseExact(input, "yyyyMMddHHmmss",
                                      System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None,
                                      out DateTime dateTime))
            {
                return dateTime.ToString("yyyy/MM/dd HH:mm:ss");
            }

            return "";
        }
    }

    public class SupervisorUploadDebitDTOin
    {
        [Display(Name = "項次")]
        public int? Id { get; set; }

        [Display(Name = "類別")]
        public string? PgType { get; set; }

        [Display(Name = "名稱")]
        public string? PgName { get; set; }

        [Display(Name = "開始時間")]
        public string? PreRunTime { get; set; }

        [Display(Name = "結束時間")]
        public string? LastRunTime { get; set; }

        [Display(Name = "註記1")]
        public string? RunUser { get; set; }

        [Display(Name = "註記2")]
        public string? MsgNote { get; set; }

        [Display(Name = "結果")]
        public string? PgStatus { get; set; }
    }
    public class SupervisorUploadDebitDTOout
    {

    }
}
