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
    public class SpotCheckBillFunctionController : NIController //中心主管_作業管理_抽查票據功能
    {
        private readonly MegaContext _context;

        public SpotCheckBillFunctionController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<SpotCheckBillFunctionDTOin>> InitialSCBF()
        {
                return NoContent();
        }


        [HttpPost]
        public async Task<ActionResult<List<SpotCheckBillFunctionDTOout>>> SubmitSCBF(SpotCheckBillFunctionDTOin inData)
        {
            var rtnList = new List<SpotCheckBillFunctionDTOout>();
            try
            {
                var query = from a in _context.Erds
                            join b in _context.Ldaps on a.ErdDn equals b.ErdDn
                            where string.IsNullOrEmpty(a.ErdA14)
                               && (b.VmDn.Contains("dc=CheckOK,")
                                    || (b.VmSdn.StartsWith("dc=Branch1,") && b.TrCode == "01"))
                            select a;

                int nn0 = query.Count();

                switch (inData.Chkn)
                {
                    case "0":
                        query = query.Where(a => a.ErdN10 == 21);
                        if (!string.IsNullOrEmpty(inData.Buser))
                            query = query.Where(a => a.ErdA11.Contains(inData.Buser));
                        break;
                    case "1":
                        query = query.Where(a => a.ErdN10 == 11);
                        if (!string.IsNullOrEmpty(inData.Buser))
                            query = query.Where(a => a.ErdA11 == inData.Buser || a.ErdA12 == inData.Buser);
                        break;
                    default:
                        if (!string.IsNullOrEmpty(inData.Buser))
                            query = query.Where(a => a.ErdA12 == inData.Buser);
                        break;
                }
                if (inData.ErdN1StartNum != null && inData.ErdN1EndNum != null && inData.ErdN1StartNum >= 0 && inData.ErdN1EndNum >= 0)
                    query = query.Where(a => inData.ErdN1EndNum >= a.ErdN1 && a.ErdN1 >= inData.ErdN1StartNum);
                if (!string.IsNullOrEmpty(inData.ErdA2))
                    query = query.Where(a => a.ErdA2 == inData.ErdA2);

                int nn = query.Count();

                var dataList = await query.Select((a, idx) => new SpotCheckBillFunctionDTOout()
                {
                    Id = idx +1,
                    ErdA1 = a.ErdA1,
                    ErdA2 = a.ErdA2,
                    ErdN1 = a.ErdN1 == null ? 0 : (int)a.ErdN1
                }).ToListAsync();

                if (inData.DataCount != null)
                {
                    if (inData.DataCount > dataList.Count()) rtnList = dataList.Take((int)inData.DataCount).ToList();
                }

                return rtnList;
            }
            catch (Exception ex)
            {
                //return StatusCode(500);
                return Ok(new List<SpotCheckBillFunctionDTOout>());
            }
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidSCBF(SpotCheckBillFunctionDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class SpotCheckBillFunctionDTOin 
    {
        [Display(Name = "筆數")]
        public int? DataCount { get; set; }

        [Display(Name = "金額下限")]
        public int? ErdN1StartNum { get; set; }

        [Display(Name = "金額上限")]
        public int? ErdN1EndNum { get; set; }

        [Display(Name = "行員代號")]
        public string? Buser { get; set; }

        [Display(Name = "帳號")]
        public string? ErdA2 { get; set; }

        [Display(Name = "抽查依據")] // 人工核印 / 自動核印 / 要項
        public string? Chkn { get; set; }
    }

    public class SpotCheckBillFunctionDTOout
    {
        [Display(Name = "序號")]
        public int Id { get; set; }

        [Display(Name = "帳號")]
        public string ErdA2 { get; set; }

        [Display(Name = "票號")]
        public string ErdA1 { get; set; }

        [Display(Name = "金額")]
        public int ErdN1 { get; set; }
    }
}
