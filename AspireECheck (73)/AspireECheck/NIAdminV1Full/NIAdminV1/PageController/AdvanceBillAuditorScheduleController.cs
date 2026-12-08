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
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Identity.Client;


//預交票據審核明細表
namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class AdvanceBillAuditorScheduleController : NIController  //中心主管_作業管理_預審票據記錄_預交票據審核人員明細表
    {
        private readonly MegaContext _context;

        public AdvanceBillAuditorScheduleController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<AdvanceBillAuditorScheduleDTOin>> InitialABAS()
        {
            try {
            }
            catch
            {
            }
            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<List<AdvanceBillAuditorScheduleDTOout>>> SubmitABAS(AdvanceBillAuditorScheduleDTOin inData)
        {
            List<AdvanceBillAuditorScheduleDTOout> rtnList = new List<AdvanceBillAuditorScheduleDTOout>();
            try
            {
                var date = ReformatDateTimeString(inData.DateN);
                var dataList = _context.Applies
                    .Where(a => a.HisCheckno == "000" &&
                                a.HisDate.StartsWith(date))
                    .OrderBy(a => a.HisAccount)
                    .ToList();
                foreach(var item in dataList)
                {
                    var rtn = new AdvanceBillAuditorScheduleDTOout()
                    {
                        HisAccount = item.HisAccount,
                        HisA1 = item.HisA1,
                        HisBranch = item.HisBranch,
                        HisCourse = item.HisCourse,
                        HisDate = item.HisDate,
                        HisUsr1 = item.HisUsr1
                    };
                    rtnList.Add(rtn);
                }
            }
            catch(Exception ex)
            {

            }

            return rtnList;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidABAS(AdvanceBillAuditorScheduleDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

        private string ReformatDateTimeString(string input)
        {
            if (DateTime.TryParseExact(input, "yyyyMMdd",
                                      System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None,
                                      out DateTime dateTime))
            {
                return dateTime.ToString("yyyy/MM/dd");
            }

            return "";
        }
    }

    public class AdvanceBillAuditorScheduleDTOin
    {
        [Display(Name = "日期(yyyyMMdd)")]
        public string? DateN { get; set; }
    }
    public class AdvanceBillAuditorScheduleDTOout 
    {
        [Display(Name = "起始紮號(帳號)")]
        public string? HisAccount { get; set; }

        [Display(Name = "終止紮號(帳號)")]
        public string? HisA1 { get; set; }

        [Display(Name = "分行別")]
        public string? HisBranch { get; set; }

        [Display(Name = "科目別")]
        public string? HisCourse { get; set; }

        [Display(Name = "預審人員")]
        public string? HisUsr1 { get; set; }

        [Display(Name = "預審紀錄補登日")]
        public string? HisDate { get; set; }
    }
}
