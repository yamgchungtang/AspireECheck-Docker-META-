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
using System.Globalization;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class ViewBillInfoController : NIController //中心主管_查詢交易_退票統計查詢_分行退票集計表_檢視票據資訊
    {
        private readonly MegaContext _context;

        public ViewBillInfoController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<ViewBillInfoDTOin>> InitialVBI()
        {
            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<List<ViewBillInfoDTOout>>> SubmitVBI(ViewBillInfoDTOin inData)
        {
            List<ViewBillInfoDTOout> rtnList = new();
            List<string> branchList = new List<string>();
            int idx = 0;
            try
            {
                //var query = _context.Erds
                //    .Join(_context.Mrdfs,
                //          a => new { Key1 = a.ErdA1, Key2 = a.ErdA2.Substring(0,11)},
                //          b => new { Key1 = b.MrdfBillNo, Key2 = b.MrdfAccIdNo },
                //          (a, b) => new { a, b })
                //    .OrderBy(x => x.a.ErdA3).Select(x => new
                //    {
                //        x.a.ErdA1,
                //        x.a.ErdA2,
                //        x.a.ErdA5,
                //        x.a.ErdN1,
                //        x.a.ErdTime,
                //        x.a.ErdA4,
                //        x.a.ErdDn,
                //        x.b.MrdfNonTrCode
                //    });

                //var t1 = await query.ToListAsync();

                ////if (branchList.Count() > 0)
                //{
                //    //query = query.Where(e => inData.ErdDnList.Any(a => e.ErdDn.Contains(a)));
                //    t1 = t1.Where(e => inData.ErdDnList.Any(a => e.ErdDn.Contains(a)));

                //    //t1 = t1.Where(e => inData.ErdDnList.Contains(e.ErdDn));
                //}

                //var dataList = await query.ToListAsync();


                var query = _context.Erds
                .Join(_context.Mrdfs,
                  a => new { Key1 = a.ErdA1, Key2 = a.ErdA2.Substring(0, 11) },
                  b => new { Key1 = b.MrdfBillNo, Key2 = b.MrdfAccIdNo },
                  (a, b) => new { a, b });

                //var t2 = await query.Distinct().ToListAsync();
                var t2 = await query.ToListAsync();

                //foreach (var item in t2)
                //{
                //    var cc = item.a.ErdDn.Trim();

                //    var tr = inData.ErdDnList[0];

                //    bool v = inData.ErdDnList.Contains(cc);
                //}

                if (inData.ErdDnList?.Any() == true)
                {
                    //query = query.Where(x => inData.ErdDnList.Any(a => x.a.ErdDn.Contains(a)));
                    var t3 = t2.Where(x => inData.ErdDnList.Any(a => x.a.ErdDn.Contains(a)));
                    //var t3 = t2.Where(x => inData.ErdDnList.Contains(x.a.ErdDn));
                    var dataList0 = /*await query*/t3
                     .OrderBy(x => x.a.ErdA3)
                     .Select(x => new
                     {
                         x.a.ErdA1,
                         x.a.ErdA2,
                         x.a.ErdA5,
                         x.a.ErdN1,
                         x.a.ErdTime,
                         x.a.ErdA4,
                         x.a.ErdDn,
                         x.b.MrdfNonTrCode
                     }).ToList();
                    foreach (var item in dataList0)
                    {
                        idx += 1;
                        var rtn = new ViewBillInfoDTOout()
                        {
                            Id = idx.ToString(),
                            ErdA2 = item.ErdA2,
                            ErdA1 = item.ErdA1,
                            ErdA5 = item.ErdA5,
                            //ErdN1 = item.ErdN1.ToString(),
                            ErdN1 = item.ErdN1?.ToString("C", CultureInfo.CurrentCulture),
                            ErdTime = item.ErdTime
                        };
                        rtnList.Add(rtn);
                    }
                }
                else
                {
                    return new List<ViewBillInfoDTOout>();
                }

                //var t1 = await query.ToListAsync();

                //var dataList = /*await query*/t1
                //    .OrderBy(x => x.a.ErdA3)
                //    .Select(x => new
                //    {
                //        x.a.ErdA1,
                //        x.a.ErdA2,
                //        x.a.ErdA5,
                //        x.a.ErdN1,
                //        x.a.ErdTime,
                //        x.a.ErdA4,
                //        x.a.ErdDn,
                //        x.b.MrdfNonTrCode
                //    }).ToList();
                //    //.ToListAsync();
                //foreach (var item in dataList)
                //{
                //    idx += 1;
                //    var rtn = new ViewBillInfoDTOout()
                //    {
                //        Id = idx.ToString(),
                //        ErdA2 = item.ErdA2,
                //        ErdA1 = item.ErdA1,
                //        ErdA5 = item.ErdA5,
                //        ErdN1 = item.ErdN1.ToString(),
                //        ErdTime = item.ErdTime
                //    };
                //    rtnList.Add(rtn);
                //}
            }
            catch (Exception ex)
            {
                //return StatusCode(500);

                return new List<ViewBillInfoDTOout>();
            }

            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidVBI(ViewBillInfoDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class ViewBillInfoDTOin 
    {
        public List<string>? ErdDnList { get; set; }
    }

    public class ViewBillInfoDTOout
    {
        [Display(Name = "序號")]
        public string Id { get; set; }

        [Display(Name = "帳號")]
        public string ErdA2 { get; set; }

        [Display(Name = "票號")]
        public string ErdA1 { get; set; }

        [Display(Name = "紮計序號")]
        public string ErdA5 { get; set; }

        [Display(Name = "金額")]
        public string ErdN1 { get; set; }

        [Display(Name = "日期")]
        public string ErdTime { get; set; }
    }
}
