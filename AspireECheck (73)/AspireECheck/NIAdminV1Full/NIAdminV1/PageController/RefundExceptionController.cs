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
    public class RefundExceptionController : NIController //中心主管_查詢交易_退票統計查詢_退票異常資料表
    {
        private readonly MegaContext _context;

        public RefundExceptionController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<RefundExceptionDTOin>> InitialRE()
        {
                return NoContent();
        }

        //[HttpPost]
        //public async Task<ActionResult<List<RefundExceptionDTOout>>> SubmitRE(RefundExceptionDTOin inData)
        //{
        //    List<RefundExceptionDTOout> rtnList = new();
        //    List<string> branchList = new List<string>();
        //    try
        //    {
        //        var query = await _context.ZtDohfs
        //                    .Where(x => x.Delmark != "1")
        //                    .GroupBy(x => x.Ckno)
        //                    .Where(g => g.Count() > 1)
        //                    .Select(g => g.Key).ToListAsync();

        //        if(query.Count() > 0)
        //        {
        //            foreach (var item in query)
        //            {
        //                var query2 = await _context.ZtDohfs.Where(a => a.Ckno == item).ToListAsync();
        //                if(query.Count() > 0)
        //                {
        //                    foreach(var item2 in query2)
        //                    {
        //                        RefundExceptionDTOout rtn = new RefundExceptionDTOout()
        //                        {
        //                            Ckno = item2.Ckno,
        //                            Clno = item2.Clno,
        //                            Amt = item2.Amt,
        //                            Rno = item2.Rno
        //                        };
        //                        rtnList.Add(rtn);
        //                    }
        //                }
        //            }
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500);
        //    }

        //    return rtnList;
        //}

        [HttpPost]
        public async Task<ActionResult<List<RefundExceptionDTOout>>> SubmitRE(RefundExceptionDTOin inData)
        {
            try
            {
                // 取得所有重複出現的 ckno
                var duplicateCknos = await _context.ZtDohfs
                    .Where(x => x.Delmark != "1")
                    .GroupBy(x => x.Ckno)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToListAsync();

                // 若無重複則直接回傳空集合
                if (!duplicateCknos.Any())
                    return new List<RefundExceptionDTOout>();

                // 一次查詢出所有符合條件的記錄，並轉換成 DTO
                var rtnList = await _context.ZtDohfs
                    .Where(x => duplicateCknos.Contains(x.Ckno))
                    .Select(x => new RefundExceptionDTOout
                    {
                        Ckno = x.Ckno,
                        Clno = x.Clno,
                        Amt = x.Amt,
                        Rno = x.Rno
                    })
                    .ToListAsync();

                return rtnList;
            }
            catch (Exception ex)
            {
                return StatusCode(500);
            }
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidRE(RefundExceptionDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class RefundExceptionDTOin 
    {

    }

    public class RefundExceptionDTOout
    {
        [Display(Name = "帳號")]
        public string Ckno { get; set; }

        [Display(Name = "票號")]
        public string Clno { get; set; }

        [Display(Name = "金額")]
        public string Amt { get; set; }

        [Display(Name = "退票理由單號")]
        public string Rno { get; set; }

    }
}
