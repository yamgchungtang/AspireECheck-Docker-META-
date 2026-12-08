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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RefundStatisticEnquiryController : NIController //中心主管_查詢交易_退票統計查詢_當日退票列表
    {
        private readonly MegaContext _context;

        public RefundStatisticEnquiryController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<RefundStatisticEnquiryDTOin>> InitialRSE()
        {
            string brhbankid = "";
            List<string> outData = new();
            var data = new RefundStatisticEnquiryDTOin();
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

        [HttpPost]
        //public async Task<ActionResult<List<RefundStatisticEnquiryDTOout>>> SubmitRSE(RefundStatisticEnquiryDTOin inData)
        //{
        //    List<RefundStatisticEnquiryDTOout> rtnList = new();
        //    List<string> branchList = new List<string>();
        //    try
        //    {
        //        var query = _context.ZtDohfs.Where(a => 1==1);
        //        switch (inData.Nmark??"0")
        //        {
        //            case "0":
        //                inData.Nmark = "Y";
        //                break;
        //            default:
        //                inData.Nmark = "N";
        //                break;
        //        }
        //        if (inData.Rbank.IndexOf("_") > -1)
        //        {
        //            branchList = inData.Rbank.Split('_').ToList();
        //            inData.Rbank = "";
        //        }

        //        QueryFilter(inData, ref query);
        //        if(branchList.Count() > 0)
        //        {
        //            query = query.Where(e => branchList.Any(a => e.Rbank.Contains(a)));
        //        }

        //        var dataList = await query.ToListAsync();
        //        rtnList = dataList.Select((e, idx) => new RefundStatisticEnquiryDTOout()
        //        {
        //            Id = idx + 1,
        //            Ckno = e.Ckno??"",
        //            Clno = e.Clno ?? "",
        //            Amt = e.Amt ?? "",
        //            Rno = e.Rno ?? "",
        //            Delmark = e.Delmark ?? ""
        //        }).ToList();
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500);
        //    }

        //    return rtnList;
        //}
        [HttpPost]
        public async Task<ActionResult<List<RefundStatisticEnquiryDTOout>>> SubmitRSE(RefundStatisticEnquiryDTOin inData)
        {
            List<RefundStatisticEnquiryDTOout> rtnList = new();
            List<string> branchList = new();

            try
            {
                //var query = _context.ZtDohfs.Where(a => true);

                //var t1 = query.ToList();
                //var query = _context.ZtDohfs
                // .Where(e => e.Delmark != "1" && e.Rres != "91" && e.Rres != "92")
                // .ToList()
                // .Select((g, index) => new BillInfoEnquiryDTOout
                // {
                //     Id = index + 1,
                //     ErdA3 = g.Rbank,
                //     ErdA1 = g.Ckno,
                //     ErdA2 = g.Clno,
                //     ErdN1 = g.Amt,
                //     ErdA5Date = DateConverter.ConvertTaiwanDateToUtcString(g.Rrdt)
                // })
                // .ToList();
                //return query;

                // Normalize Nmark
                //inData.Nmark = (inData.Nmark ?? "0") == "0" ? "Y" : "N";
                //inData.Nmark = (inData.Nmark ?? "0") == "0" ? "Y" : (inData.Nmark== "一般退票"? "Y": "N");

                //inData.Nmark = String.IsNullOrEmpty(inData.Nmark)? "Y": (inData.Nmark == "一般退票" ? "Y" : "N");

                // Extract branch list from Rbank
                if (!string.IsNullOrEmpty(inData.Rbank)/* && inData.Rbank.Contains("_")*/)
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }

               
                var query = _context.ZtDohfs.Where(a => true);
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

                int idx = 0;
                foreach (var e in dataList)
                {
                    var one = new RefundStatisticEnquiryDTOout
                    {
                        Id = ++idx,
                        Ckno = e.Ckno ?? "",
                        Clno = e.Clno ?? "",
                        Amt = e.Amt ?? "",
                        Rno = (e.Rno ?? "") + " " + (e.Rresnotw??""),
                        Delmark = e.Delmark ?? ""
                    };
                    rtnList.Add(one);
                }

                //rtnList = /*query.ToList()*/dataList.Select((e, idx) => new RefundStatisticEnquiryDTOout
                //{
                //    Id = idx + 1,
                //    Ckno = e.Ckno ?? "",
                //    Clno = e.Clno ?? "",
                //    Amt = e.Amt ?? "",
                //    Rno = e.Rno ?? "",
                //    Delmark = e.Delmark ?? ""...
                //}).ToList();
            }
            catch (Exception ex)
            {
                // Log exception for debugging
                //return StatusCode(500, $"Internal server error: {ex.Message}");
                return Ok(rtnList);
            }

            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<List<RefundStatisticEnquiryDTOExout>>> SubmitRSEEx(RefundStatisticEnquiryDTOin inData)
        {
            List<RefundStatisticEnquiryDTOExout> rtnList = new();
            List<string> branchList = new();

            try
            {
                //var query = _context.ZtDohfs.Where(a => true);

                //var t1 = query.ToList();
                //var query = _context.ZtDohfs
                // .Where(e => e.Delmark != "1" && e.Rres != "91" && e.Rres != "92")
                // .ToList()
                // .Select((g, index) => new BillInfoEnquiryDTOout
                // {
                //     Id = index + 1,
                //     ErdA3 = g.Rbank,
                //     ErdA1 = g.Ckno,
                //     ErdA2 = g.Clno,
                //     ErdN1 = g.Amt,
                //     ErdA5Date = DateConverter.ConvertTaiwanDateToUtcString(g.Rrdt)
                // })
                // .ToList();
                //return query;

                // Normalize Nmark
                //inData.Nmark = (inData.Nmark ?? "0") == "0" ? "Y" : "N";
                //inData.Nmark = (inData.Nmark ?? "0") == "0" ? "Y" : (inData.Nmark== "一般退票"? "Y": "N");

                //inData.Nmark = String.IsNullOrEmpty(inData.Nmark)? "Y": (inData.Nmark == "一般退票" ? "Y" : "N");

                // Extract branch list from Rbank
                if (!string.IsNullOrEmpty(inData.Rbank)/* && inData.Rbank.Contains("_")*/)
                {
                    branchList = inData.Rbank.Split('_').ToList();
                    inData.Rbank = "";
                }


                var query = _context.ZtDohfs.Where(a => true);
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

                int idx = 0;
                foreach (var e in dataList)
                {
                    var one = new RefundStatisticEnquiryDTOExout
                    {
                        Id = ++idx,
                        Ckno = e.Ckno ?? "",
                        Clno = e.Clno ?? "",
                        Rbank = e.Clno != null ? e.Clno.Substring(0, 3) : "",
                        Amt = e.Amt!=null?Decimal.Parse(e.Amt).ToString("C"):"", //  e.Amt ?? "",
                        Rno = e.Rno ?? "",
                        Rres = e.Rres ?? "",
                        Rresnotw = e.Rresnotw ?? "",
                        Delmark = e.Delmark ?? ""
                    }; //
                    rtnList.Add(one);
                }

                //rtnList = /*query.ToList()*/dataList.Select((e, idx) => new RefundStatisticEnquiryDTOout
                //{
                //    Id = idx + 1,
                //    Ckno = e.Ckno ?? "",
                //    Clno = e.Clno ?? "",
                //    Amt = e.Amt ?? "",
                //    Rno = e.Rno ?? "",
                //    Delmark = e.Delmark ?? ""...
                //}).ToList();
            }
            catch (Exception ex)
            {
                // Log exception for debugging
                //return StatusCode(500, $"Internal server error: {ex.Message}");
                return Ok(rtnList);
            }

            return rtnList;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidRSE(RefundStatisticEnquiryDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class RefundStatisticEnquiryDTOin //中心主管_查詢交易_退票統計查詢_當日退票列表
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

    public class RefundStatisticEnquiryDTOout //中心主管_查詢交易_當日退票列表
    {
        [Display(Name = "序號")]
        public int Id { get; set; }

        [Display(Name = "票號")]
        public string Ckno { get; set; }

        [Display(Name = "銀行帳號")]
        public string Clno { get; set; }

        [Display(Name = "金額")]
        public string Amt { get; set; }

        [Display(Name = "退票理由單號")]
        public string Rno { get; set; }

        [Display(Name = "狀態")]
        public string Delmark { get; set; }
    }

    public class RefundStatisticEnquiryDTOExout //中心主管_查詢交易_當日退票列表
    {
        [Display(Name = "序號")]
        public int Id { get; set; }

        [Display(Name = "票號")]
        public string Ckno { get; set; }

        [Display(Name = "銀行帳號")]
        public string Clno { get; set; }

        [Display(Name = "分行編號")]
        public string Rbank { get; set; }

        [Display(Name = "金額")]
        public string Amt { get; set; }

        [Display(Name = "退票理由單號")]
        public string Rno { get; set; }

       
        [Display(Name = "退票理由代碼")]
        public string Rres { get; set; }

        [Display(Name = "退票理由")]
        public string Rresnotw { get; set; }

        [Display(Name = "狀態")]
        public string Delmark { get; set; }
    }
}
