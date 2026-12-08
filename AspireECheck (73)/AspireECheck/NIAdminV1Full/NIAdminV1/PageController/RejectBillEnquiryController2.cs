using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RejectBillEnquiryController2 : NIController //中心經辦_退票作業_場外退票查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillEnquiryController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        //1. 檢視 PDF 檔(XSL 套表列印)
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_退票作業_場外退票查詢
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 無
		/// 輸出欄位: ID, 序號(筆數), 退票分行代號, 退票提示行代號, 退票帳號, 退票提示人帳號, 票號, 金額, 退票理由代號, 退票理由單號, 編碼序號, 退票票據, 備註
        /// </remarks>
        [HttpPut]
        public async Task<List<RejectBillEnquiryDTOout2>> BCPQueryRejectBill2()
        {
            /*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done " +
			             "from zt_dohf " +
			             "where nmark='N' " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillEnquiryDTOout2> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfs.Where(e => 1 == 1);


                query.Where(e => e.Nmark == "N");
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
					RejectBillEnquiryDTOout2 lg = new()
					{
						Id = seq,
						//----------
						SeqNum = seq, //序號(筆數)
						//----------
                        rbank = trace.Rbank, //退票分行代號
                        pbank = trace.Pbank, //退票提示行代號
                        clno = trace.Clno, //退票帳號
                        pclno = trace.Pclno, //退票提示人帳號
                        ckno = trace.Ckno, //票號
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
                        rno = trace.Rno, //退票理由單號
                        jkid = trace.Jkid, //編碼序號
                        branch_done = trace.BranchDone, //退票票據
                        delmark = trace.Delmark, //備註
                    };
					
					
					//-- 序號(筆數) --
					seq += 1;
                    //----------
					//-- 退票票據 --
                    if (!string.IsNullOrEmpty(lg.branch_done))
                        lg.branch_done = "分行退票";
                    else
                        lg.branch_done = "中心退票";
					//-- 備註 --
                    if (trace.Delmark == "1")
                        lg.delmark = "註銷";
                    else
                        lg.delmark = "";

                    outList.Add(lg);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
				outList = new();
				
                SaveTrace(int.Parse("1"), "失敗");
            }
			
			
            return outList;
        }
    }
    //-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_退票作業_場外退票查詢
    /// 輸出欄位: ID, 序號(筆數), 退票分行代號, 退票提示行代號, 退票帳號, 退票提示人帳號, 票號, 金額, 退票理由代號, 退票理由單號, 編碼序號, 退票票據, 備註
    /// </summary>
    public class RejectBillEnquiryDTOout2
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號(筆數)")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票分行代號")]
        public string? rbank { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票提示行代號")]
        public string? pbank { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票帳號")]
        public string? clno { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票提示人帳號")]
        public string? pclno { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? ckno { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? amt{ get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? rres{ get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由單號")]
        public string? rno{ get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "編碼序號")]
        public string? jkid { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票票據")]
        public string? branch_done { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "備註")]
        public string? delmark{ get; set; }
    }
}
