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
    public class ReasonSheetReprintController : NIController //中心經辦_退票作業_重印理由單, 代中心分行_重印理由單
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public ReasonSheetReprintController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        //1. 重印理由單(Url = "OneBank/c-check22-1.jsp")
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_退票作業_重印理由單, 代中心分行_重印理由單
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 無
		/// 輸出欄位: ID, 序號, 帳號, 票號, 票據種類, 金額, 退票理由代號, 退票理由單號, 備註
        /// </remarks>
        [HttpPut]
        public async Task<List<ReasonSheetReprintDTOout>> BCPQueryReasonSheetReprint()
        {
            /*
			String sql = "select clno, ckno, chtype, amt, rres, rno, delmark " +
			             "from zt_dohf " + 
						 Vorder;
			 */
            //----------//----------//----------//----------//----------//
            List<ReasonSheetReprintDTOout> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfs.Where(e => 1 == 1);
				
				
                query = query.OrderBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    ReasonSheetReprintDTOout lg = new()
					{
						Id = seq,
						//----------
						SeqNum = seq, //序號
						//----------
						clno = trace.Clno, //帳號
                        ckno = trace.Ckno, //票號
                        chtype = trace.Chtype, //票據種類
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
                        rno = trace.Rno, //退票理由單號
                        delmark = trace.Delmark, //備註
					};
					
					
					//-- 序號 --
					seq += 1;
                    //----------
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
    /// 報表查詢輸出 - 中心經辦_退票作業_重印理由單, 代中心分行_重印理由單
    /// 輸出欄位: ID, 序號, 帳號, 票號, 票據種類, 金額, 退票理由代號, 退票理由單號, 備註
    /// </summary>
    public class ReasonSheetReprintDTOout
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(256)]
        //[Required]
        [Display(Name = "帳號")]
        public string? clno { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? ckno { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "票據種類")]
        public string? chtype{ get; set; }
		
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
        [Display(Name = "備註")]
        public string? delmark{ get; set; }
    }
}
