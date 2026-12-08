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
using Telerik.SvgIcons;
using System.Reflection;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class PreApprovalBillRecordController : NIController  //中心主管_作業管理_預審票據記錄
    {
        private readonly MegaContext _context;

        public PreApprovalBillRecordController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<PreApprovalBillRecordDTOin>> InitialPABR()
        {
            PreApprovalBillRecordDTOin rtn = new PreApprovalBillRecordDTOin();
            try
            {
                var userList = await _context.UserBranches.Where(a => a.Tempwork == "0").OrderBy(a => a.Userid).Select(a => a.Userid).ToListAsync();
                rtn.UserIdList = userList;
            }
            catch
            {
            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<PreApprovalBillRecordDTOout>> SubmitPABR(PreApprovalBillRecordDTOin inData)
        {
            List<string> list1 = new List<string>();
            List<string> list2 = new List<string>();
            PreApprovalBillRecordDTOout rtn = new PreApprovalBillRecordDTOout();
            try
            {
                if (string.IsNullOrEmpty(inData.Branch)) inData.Branch = "";
                if (inData.Branch.Length == 3)
                {
                    var accountStart = inData.Branch + "20000000";
                    var accountEnd = inData.Branch + "30999999";
                    list1 = await _context.Erds
                                .Where(e =>
                                    string.Compare(e.ErdA2, accountStart) >= 0 &&
                                    string.Compare(e.ErdA2, accountEnd) <= 0 &&
                                    !(e.ErdA2.Substring(3, 2) == "23" || e.ErdA2.Substring(3, 2) == "25") &&
                                    e.ErdN7 > 0 &&
                                    (e.ErdA5.Length >= 10 ? e.ErdA5.Substring(9, 1) != "8" : true) &&
                                    (e.ErdA12 == null || e.ErdA12 == "")
                                )
                                .Select(e => e.ErdDn)
                                .ToListAsync();
                    list2 = await _context.Erds
                            .Where(e =>
                            string.Compare(e.ErdA2, accountStart) >= 0 &&
                            string.Compare(e.ErdA2, accountEnd) <= 0 &&
                            !(e.ErdA2.Substring(3, 2) == "23" || e.ErdA2.Substring(3, 2) == "25") &&
                            e.ErdN7 > 0 &&
                            (e.ErdA5.Length >= 10 ? e.ErdA5.Substring(9, 1) != "8" : true)
                            )
                            .Select(e => e.ErdDn)
                            .ToListAsync();
                    rtn.String1 = $"預審範圍 {accountStart} 到 {accountEnd} 合計 {list2.Count()}筆";
                    rtn.String2 = $"已經完成預審 {list2.Count() - list1.Count()}筆";
                    rtn.String3 = $"尚未完成預審 {list1.Count()}筆";
                }
                else
                {
                    if (string.IsNullOrEmpty(inData.ErdA5Start)) inData.ErdA5Start = "";
                    if (string.IsNullOrEmpty(inData.ErdA5End)) inData.ErdA5End = "";
                    list1 = await _context.Erds
                                .Where(e =>
                                string.Compare(e.ErdA5, inData.ErdA5Start.ToUpper()) >= 0 &&
                                string.Compare(e.ErdA5, inData.ErdA5End.ToUpper()) <= 0 &&
                                e.ErdN7 > 0 &&
                                (e.ErdA5.Length >= 10 ? e.ErdA5.Substring(9, 1) != "8" : true) &&
                                (e.ErdA12 == null || e.ErdA12 == "")
                                )
                                .Select(e => e.ErdDn)
                                .ToListAsync();
                    list2 = await _context.Erds
                                .Where(e =>
                                string.Compare(e.ErdA5, inData.ErdA5Start.ToUpper()) >= 0 &&
                                string.Compare(e.ErdA5, inData.ErdA5End.ToUpper()) <= 0 &&
                                e.ErdN7 > 0 &&
                                (e.ErdA5.Length >= 10 ? e.ErdA5.Substring(9, 1) != "8" : true) 
                                )
                                .Select(e => e.ErdDn)
                                .ToListAsync();
                    rtn.String1 = $"預審範圍 {inData.ErdA5Start} 到 {inData.ErdA5End} 合計 {list2.Count()}筆";
                    rtn.String2 = $"已經完成預審 {list2.Count() - list1.Count()}筆";
                    rtn.String3 = $"尚未完成預審 {list1.Count()}筆";
                }
            }
            catch (Exception ex)
            {

            }

            return rtn;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidPABR(PreApprovalBillRecordDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }

    public class PreApprovalBillRecordDTOin
    {
        [Display(Name = "分行別（3碼）")]
        public string? Branch { get; set; }

        [Display(Name = "紮計序號(後7碼)起")]
        public string? ErdA5Start { get; set; }

        [Display(Name = "紮計序號(後7碼)迄")]
        public string? ErdA5End { get; set; }

        [Display(Name = "預審人員代號")]
        public List<string>? UserIdList { get; set; }
    }
    public class PreApprovalBillRecordDTOout 
    {
        [Display(Name = "預審範圍")]
        public string? String1 { get; set; }

        [Display(Name = "已經完成預審")]
        public string? String2 { get; set; }

        [Display(Name = "尚未完成預審")]
        public string? String3 { get; set; }
    }
}
