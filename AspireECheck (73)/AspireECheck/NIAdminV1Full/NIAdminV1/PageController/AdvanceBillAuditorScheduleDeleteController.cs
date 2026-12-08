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
using Telerik.SvgIcons;

namespace NIAdminV1.PageController
{
    // action to delete
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class AdvanceBillAuditorScheduleDeleteController : NIController  //中心主管_作業管理_預審票據記錄_預交票據審核人員明細表_刪除
    {
        private readonly MegaContext _context;

        public AdvanceBillAuditorScheduleDeleteController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<AdvanceBillAuditorScheduleDeleteDTOin>> InitialABAS()
        {
            try {
            }
            catch
            {
            }
            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<AdvanceBillAuditorScheduleDeleteDTOout>> SubmitABAS(AdvanceBillAuditorScheduleDeleteDTOin inData)
        {
            AdvanceBillAuditorScheduleDeleteDTOout rtn = new AdvanceBillAuditorScheduleDeleteDTOout();
            try
            {
                var data = await _context.Applies
                    .Where(a => a.HisCheckno == "000" &&
                                a.HisAccount == inData.HisAccount &&
                                a.HisA1 == inData.HisA1 &&
                                a.HisUsr1 == inData.HisUsr1)
                    .FirstOrDefaultAsync();
                var hisA5 = data.HisA5;
                var hisA6 = data.HisA6;
                var niprogramdn = "Item1";
                var niusername = $"chk20-{inData.HisAccount}-{inData.HisA1}";

                int str1AffectedRows = _context.Applies
                         .Where(a => a.HisAccount == inData.HisAccount &&
                                     a.HisA1 == inData.HisA1 &&
                                     a.HisUsr1 == inData.HisUsr1)
                         .ExecuteUpdate(setters => setters.SetProperty(a => a.HisCheckno, "123"));
                int str2AffectedRows = _context.Smslogtests
                       .Where(s => (s.Niremarks3 == inData.HisUsr1 &&
                                   s.Niprogramdn == niprogramdn &&
                                   s.Niusername == niusername) ||
                                  (s.Niremarks3 == inData.HisUsr1 &&
                                   s.Niprogramdn == "" &&
                                   s.Niusername == niusername))
                       .ExecuteUpdate(setters => setters.SetProperty(s => s.Nicheck, "delete_ok"));
                int str3AffectedRows = 0;
                var query = _context.Erds.AsQueryable();
                if (hisA5.Contains("erd_a3") || hisA5.Contains("erd_a5")){
                    if (hisA5.Contains("erd_a3")) query = query.Where(e => e.ErdA3 == data.HisBranch);
                    else if (hisA5.Contains("erd_a5")) query = query.Where(e => e.ErdA5.CompareTo(inData.HisAccount) >= 0 && e.ErdA5.CompareTo(inData.HisA1) <= 0);
                    query = query.Where(e => e.ErdA12 == inData.HisUsr1 && e.ErdN18 == int.Parse(hisA6));
                    str3AffectedRows = query.ExecuteUpdate(setters => setters
                                      .SetProperty(e => e.ErdA12, "")
                                      .SetProperty(e => e.ErdN18, 0));
                }

                if (str1AffectedRows > 0) rtn.str1 = "預交票據審核紀錄刪除成功";
                else rtn.str1 = "預交票據審核紀錄刪除失敗";
                if (str2AffectedRows > 0) rtn.str2 = "人員紀錄刪除成功";
                else rtn.str2 = "人員紀錄刪除失敗";
                if (str3AffectedRows > 0) rtn.str3 = "審核人員明細表刪除成功";
                else rtn.str3 = "審核人員明細表刪除失敗";
            }
            catch (Exception ex)
            {

            }

            return rtn;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidABAS(AdvanceBillAuditorScheduleDeleteDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

    }

    public class AdvanceBillAuditorScheduleDeleteDTOin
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
    public class AdvanceBillAuditorScheduleDeleteDTOout
    {

        [Display(Name = "預交票據審核紀錄刪除")]
        public string str1 { get; set; }
        [Display(Name = "人員紀錄刪除")]
        public string str2 { get; set; }
        [Display(Name = "審核人員明細表刪除")]
        public string str3 { get; set; }
    }
}
