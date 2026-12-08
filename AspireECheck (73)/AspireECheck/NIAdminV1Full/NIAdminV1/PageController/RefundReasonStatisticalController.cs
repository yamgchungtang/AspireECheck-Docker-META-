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
    public class RefundReasonStatisticalController : NIController //中心主管_查詢交易_退票統計查詢_退票理由集計表
    {
        private readonly MegaContext _context;

        public RefundReasonStatisticalController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<RefundReasonStatisticalDTOin>> InitialRRS()
        {
            string brhbankid = "";
            List<string> outData = new();
            var data = new RefundReasonStatisticalDTOin();
            try
            {
                outData = await _context.Brhstatuses.OrderBy(a => a.Brhbankid).Select(a => a.Brhbankid).ToListAsync();
                for (int i = 0; i < outData.Count; i++)
                {
                    if (i == outData.Count - 1)
                    {
                        brhbankid += outData[i];
                    }
                    else
                    {
                        brhbankid += (outData[i] + "_");
                    }
                }
                data.Rbank = brhbankid;
                return data;
            }
            catch
            {
                return data;
            }
        }

        //[HttpPost]
        private async Task<ActionResult<List<RefundReasonStatisticalDTOout>>> SubmitRRS0(RefundReasonStatisticalDTOin inData)
        {
            List<RefundReasonStatisticalDTOout> rtnList = new();
            List<string> branchList = new List<string>();
            try
            {
                var query = _context.ZtDohfs.Where(a => 1==1);
                //switch (inData.Nmark)
                //{
                //    case "0":
                //        inData.Nmark = "Y";
                //        break;
                //    default:
                //        inData.Nmark = "N";
                //        break;
                //}
                //if (inData.Rbank.IndexOf("_") > -1)
                //{
                //    branchList = inData.Rbank.Split('_').ToList();
                //inData.Rbank = "";
                //}

                //QueryFilter(inData, ref query);
                //if(branchList.Count() > 0)
                //{
                //    query = query.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
                //}

                var result = (from a in _context.ZtDohfs
                              join b in _context.Erds on a.Ckno equals b.ErdA1
                              where a.Delmark != "1"
                              orderby a.Rbank
                              select new
                              {
                                  ErdDn = b.ErdDn,
                                  Rres = a.Rres
                              });
                var dataList = await result.ToListAsync();

                var branchStatistics = dataList
                    .GroupBy(item => item.Rres)
                    .Select(group => new RefundReasonStatisticalDTOout
                    {
                        Rres = group.Key,
                        Amount = group.Count().ToString()
                    })
                    .OrderBy(item => item.Rres)
                    .ToList();
                rtnList = branchStatistics;
            }
            catch (Exception ex)
            {
                return StatusCode(500);
            }

            return rtnList;
        }


        [HttpPost]
        public async Task<ActionResult<List<RefundReasonStatisticalDTOout>>> SubmitRRS(RefundReasonStatisticalDTOin inData)
        {
            List<string> branchList = new List<string>();
            List<string> rtnErddnList = new();
            try
            {
                var query = _context.ZtDohfs.Where(a => 1 == 1);
                //switch (inData.Nmark)
                //{
                //    case "0":
                //        inData.Nmark = "Y";
                //        break;
                //    default:.
                //        inData.Nmark = "N";
                //        break;
                //}
                //if (/*inData.Rbank.IndexOf("_") > -1*/true)
                if (!String.IsNullOrEmpty(inData.Rbank))
                    {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }

                QueryFilter(inData, ref query);
                var ztDohf = await query.ToListAsync();

                if (branchList.Count() > 0)
                {
                    //query = query.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
                    ztDohf = ztDohf.Where(e => branchList.Any(a => e.Rbank.Contains(a))).ToList();
                    ztDohf = ztDohf.Where(e => e.Delmark != "1").ToList();
                }

                //var branchStatistics =  ztDohf.GroupBy(item => item.Rresnotw)
                //   .Select(group => new RefundReasonStatisticalDTOout
                //   {
                //       Rres = group.Key,
                //       Amount = group.Count().ToString()
                //   })
                //   .OrderBy(item => item.Rres)
                //   .ToList();

                var branchStatistics = ztDohf
                .GroupBy(item => new { item.Rres, item.Rresnotw })
                .Select(group => new RefundReasonStatisticalDTOout
                {
                    Rres = (group.Key.Rres ?? "未分類") + " " + (group.Key.Rresnotw ?? "未分類"),
                    //Rresnotw = group.Key.Rresnotw ?? "未分類",
                    Amount = group.Count().ToString()
                })
                .OrderBy(item => item.Rres)
                //.ThenBy(item => item.Rresnotw)
                .ToList();


                return Ok(branchStatistics);

                //var result = (from a in _context.ZtDohfs
                //              join b in _context.Erds on a.Ckno equals b.ErdA1
                //              where a.Delmark != "1"
                //              orderby a.Rbank
                //              select new 
                //              {
                //                  //Rres = a.Rres
                //                  ErdDn = b.ErdDn,
                //                  Rres = a.Rres
                //              });

                //var dataList = await result.ToListAsync();

                //var branchStatistics = dataList
                //   .GroupBy(item => item.Rres)
                //   .Select(group => new RefundReasonStatisticalDTOout
                //   {
                //       Rres = group.Key,
                //       Amount = group.Count().ToString()
                //   })
                //   .OrderBy(item => item.Rres)
                //   .ToList();

                return Ok(branchStatistics);
                //foreach (var item in dataList)
                //{
                //    rtnErddnList.Add(item.ToString());
                //}
            }
            catch (Exception ex)
            {
                return NoContent();
            }
        }


        [HttpPost]   // all reasons now
        public async Task<ActionResult<List<string>>> InitialBRS4Erddn(RefundReasonStatisticalDTOin inData)
        {
            List<string> branchList = new List<string>();
            List<string> rtnErddnList = new();
            try
            {
                var query = _context.ZtDohfs.Where(a => 1 == 1);
                //switch (inData.Nmark)
                //{
                //    case "0":
                //        inData.Nmark = "Y";
                //        break;
                //    default:
                //        inData.Nmark = "N";
                //        break;
                //}
                if (inData.Rbank.IndexOf("_") > -1)
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }

                QueryFilter(inData, ref query);
                if (branchList.Count() > 0)
                {
                    query = query.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
                }

                var result = (from a in _context.ZtDohfs
                              join b in _context.Erds on a.Ckno equals b.ErdA1
                              where a.Delmark != "1"
                              orderby a.Rbank
                              select new
                              {
                                  Rres = a.Rres
                              });
                var dataList = await result.ToListAsync();
                foreach(var item in dataList)
                {
                    rtnErddnList.Add(item.ToString());
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500);
            }

            return rtnErddnList;
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidRRS(RefundReasonStatisticalDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class RefundReasonStatisticalDTOin 
    {

        [Display(Name = "分行編號")]
        public string? Rbank { get; set; }

        [Display(Name = "退票種類")] //一般退票, 場外退票
        public string? Nmark { get; set; }

    }

    public class RefundReasonStatisticalDTOout
    {
        [Display(Name = "退票理由")]
        public string Rres { get; set; }

        [Display(Name = "數量")]
        public string Amount { get; set; }

    }
}
