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
    public class BranchRefundStatisticalController : NIController //中心主管_查詢交易_退票統計查詢_分行退票集計表
    {
        private readonly MegaContext _context;

        public BranchRefundStatisticalController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<BranchRefundStatisticalDTOin>> InitialBRS()
        {
            string brhbankid = "";
            List<string> outData = new();
            var data = new BranchRefundStatisticalDTOin();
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
                return Ok(data);
            }
            catch
            {
                return Ok(data);
            }
        }

        [HttpPost]

        public async Task<ActionResult<List<BranchRefundStatisticalDTOout>>> SubmitBRS(BranchRefundStatisticalDTOin inData)
        {
            List<BranchRefundStatisticalDTOout> rtnList = new();
            List<string> branchList = new();

            try
            {
                // Extract branch list from Rbank
                if (!string.IsNullOrEmpty(inData.Rbank)/* && inData.Rbank.Contains("_")*/)
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }
                //var query = _context.ZtDohfs.Where(a => true);
                var query = _context.ZtDohfs.Where(a => a.Delmark != "1");
                QueryFilter(inData, ref query);
                var t2 = query.ToList();

                if (branchList.Any())
                {
                    // var query = _context.ZtDohfs.Where(e => branchList.Contains(e.Rbank));
                    t2 = t2.Where(e => branchList.Any(b => e.Rbank.Contains(b))).ToList();
                    // query = query.Where(e => branchList.Contains(e.Rbank));
                }

                //int bb = query.Count();
                var dataList = t2;
                var branchStatistics = dataList
                   .GroupBy(item => item.Rbank)
                   .Select(group => new BranchRefundStatisticalDTOout
                   {
                       Rbank = group.Key,
                       Amount = group.Count().ToString()
                   })
                   .OrderBy(item => item.Rbank)
                   .ToList();

                rtnList = branchStatistics;

            }
            catch (Exception ex)
            {
                // Log exception for debugging
                //return StatusCode(500, $"Internal server error: {ex.Message}");
                return Ok(rtnList);
            }

            return rtnList;
        }


        private async Task<ActionResult<List<BranchRefundStatisticalDTOout>>> SubmitBRS0(BranchRefundStatisticalDTOin inData)
        {
            List<BranchRefundStatisticalDTOout> rtnList = new();
            List<string> branchList = new List<string>();
            try
            {
                var query = _context.ZtDohfs.Where(a => 1==1);
                switch (inData.Nmark)
                {
                    case "0":
                        inData.Nmark = "Y";
                        break;
                    default:
                        inData.Nmark = "N";
                        break;
                }
                if (inData.Rbank.IndexOf("_") > -1)
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }

                QueryFilter(inData, ref query);
                if(branchList.Count() > 0)
                {
                    query = query.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
                }

                var result = from a in query
                             join b in _context.Erds
                               on new { Ckno = a.Ckno, Clno = a.Clno } equals new { Ckno = b.ErdA1, Clno = b.ErdA2.Substring(0,11) }
                             where a.Delmark != "1"
                             orderby a.Rbank
                             select new { b.ErdDn, a.Rbank };
                var dataList = await result.ToListAsync();

                var branchStatistics = dataList
                    .GroupBy(item => item.Rbank)
                    .Select(group => new BranchRefundStatisticalDTOout
                    {
                        Rbank = group.Key,
                        Amount = group.Count().ToString()
                    })
                    .OrderBy(item => item.Rbank)
                    .ToList();
                rtnList = branchStatistics;
            }
            catch (Exception ex)
            {
                return StatusCode(500);
            }

            return Ok(rtnList);
        }

        [HttpPost]
        public async Task<ActionResult<List<string>>> InitialBRS4Erddn(BranchRefundStatisticalDTOin inData)
        {
            List<string> branchList = new List<string>();
            List<string> rtnErddnList = new();
            try
            {
                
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
                if (!string.IsNullOrEmpty(inData.Rbank))
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }
                var query = _context.ZtDohfs.Where(a => 1 == 1);
                QueryFilter(inData, ref query);
                var t2 = query.ToList();
                if (branchList.Any())
                {
                    //t2 = t2.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
                    t2 = t2.Where(e => branchList.Any(b => e.Rbank.Contains(b))).ToList();
                }
                int nn = t2.Count();

                var erdList = _context.Erds.Where(e => 1 == 1).ToList();

                var dataList = t2;
                //var result = from a in dataList
                //             join b in erdList
                //               on new { Ckno = a.Ckno, Clno = a.Clno } equals new { Ckno = b.ErdA1, Clno = b.ErdA2.Substring(0,11) }
                //             where a.Delmark != "1"
                //             orderby a.Rbank
                //             select new { b.ErdDn};
                var result = (from a in dataList
                              join b in erdList
                                on new { Ckno = a.Ckno, Clno = a.Clno } equals new { Ckno = b.ErdA1, Clno = b.ErdA2.Substring(0, 11) }
                              where a.Delmark != "1"
                              orderby a.Rbank
                              select b.ErdDn).ToList();
                var outList = result.ToList();
                foreach(var item in outList)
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
        public async Task<ActionResult<string>> SubmitInvalidBRS(BranchRefundStatisticalDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class BranchRefundStatisticalDTOin 
    {

        [Display(Name = "票據編號")]
        public string? Ckno { get; set; }

        [Display(Name = "銀行帳號")]
        public string? Clno { get; set; }

        [Display(Name = "金額")]
        public string? Amt { get; set; }

        [Display(Name = "分行編號")]
        public string? Rbank { get; set; }

        [Display(Name = "退票種類")] //一般退票, 場外退票
        public string? Nmark { get; set; }

    }

    public class BranchRefundStatisticalDTOout
    {
        [Display(Name = "分行")]
        public string Rbank { get; set; }

        [Display(Name = "數量")]
        public string Amount { get; set; }

    }
}
