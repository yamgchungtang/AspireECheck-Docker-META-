using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NuGet.DependencyResolver;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class FakeBankAccountEnquiryController : NIController //分行主管_查詢交易_託收虛帳號查詢, 分行經辦_查詢交易_託收虛帳號查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public FakeBankAccountEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 分行主管_查詢交易_託收虛帳號查詢, 分行經辦_查詢交易_託收虛帳號查詢
        /// </summary>
        /// <param name="FakeBankAccountEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 分行別
        /// 輸出欄位: ID, 序號, 分行代號, 入帳帳號, 存款科目, 扣帳帳號, 票號, 金額
        /// </remarks>
        [HttpPut]
        //public async Task<List<FakeBankAccountEnquiryDTOout>> SubmitValid1([FromBody] FakeBankAccountEnquiryDTOin inData)
        public async Task<List<FakeBankAccountEnquiryDTOout>> BCPQuerFakeBankAccount([FromBody] FakeBankAccountEnquiryDTOin inData)
        {
			/*
			String sql = "select mrdf_rel_ac_no, substring(mrdf_rel_ac_no, 4, 2), mrdf_acc_id_no, mrdf_bill_no, mrdf_real_amt " +
			             "from mrdf " +
			             "where mrdf_non_tr_code = '00'" + branch + " and substring(mrdf_rel_ac_no, 4, 2) in ('95', '98', '99', '50', '80', '91', '92', '94') and substring(mrdf_filler, 1, 1) = '9' " +
			             "order by mrdf_rel_ac_no";
			 */
            //----------//----------//----------//----------//----------//
			List<FakeBankAccountEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.Mrdfs.Where(e => 1 == 1);


                query = query.Where(e => e.MrdfNonTrCode == "00");
                query = query.Where(e => (e.MrdfRelAcNo.Substring(3,2) == "95") || (e.MrdfRelAcNo.Substring(3,2) == "98") || (e.MrdfRelAcNo.Substring(3,2) == "99") || (e.MrdfRelAcNo.Substring(3,2) == "50") || (e.MrdfRelAcNo.Substring(3,2) == "80") || (e.MrdfRelAcNo.Substring(3,2) == "91") || (e.MrdfRelAcNo.Substring(3,2) == "92") || (e.MrdfRelAcNo.Substring(3,2) == "94"));
                query = query.Where(e => e.MrdfFiller.Substring(0, 1) == "9");
                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                    query = query.Where(e => e.MrdfAccIdNo.Substring(0,3) == inData.BranchID);
                query = query.OrderBy(e => e.MrdfRelAcNo).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
					FakeBankAccountEnquiryDTOout lg = new()
					{
						Id = trace.Id,
						//----------
						SeqNum = seq, //序號
						//----------
						BranchID = trace.MrdfAccIdNo.Substring(0, 3), //分行代號
                        mrdf_rel_ac_no = trace.MrdfRelAcNo, //入帳帳號
                        mrdf_acc_id_no = trace.MrdfAccIdNo, //扣帳帳號
                        mrdf_bill_no = trace.MrdfBillNo, //票號
                        mrdf_real_amt = Convert.ToDouble(trace.MrdfRealAmt).ToString("C"), //金額
					};


					//-- 序號 --
					seq += 1;
                    //----------
                    //-- 存款科目 --
                    if (trace.MrdfRelAcNo.LastIndexOf('*') > -1)
                        lg.PaymentSubject = "應付款其他(24817000)";
                    else
                    {
                        if (trace.MrdfRelAcNo.Substring(3,2) == "95")
                            lg.PaymentSubject = "應付款－其他(24817000)";
                        else if (trace.MrdfRelAcNo.Substring(3, 2) == "98")
                            lg.PaymentSubject = "應收款－其他(14817000)";
                        else if (trace.MrdfRelAcNo.Substring(3, 2) == "99")
                            lg.PaymentSubject = "聯行往來－財務管理部(17510199)";
                        else if ((trace.MrdfRelAcNo.Substring(3, 2) == "50") || (trace.MrdfRelAcNo.Substring(3, 2) == "80") || (trace.MrdfRelAcNo.Substring(3, 2) == "91") || (trace.MrdfRelAcNo.Substring(3, 2) == "92"))
                            lg.PaymentSubject = "臨時存欠(60000300)";
                        else if (trace.MrdfRelAcNo.Substring(3, 2) == "94")
                            lg.PaymentSubject = "應收代付款(2489xxxx)";
                        else
                            lg.PaymentSubject = "";
                    }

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
    /// 報表查詢輸入 - 分行主管_查詢交易_託收虛帳號查詢, 分行經辦_查詢交易_託收虛帳號查詢
    /// 輸入欄位: 分行別
    /// </summary>
    public class FakeBankAccountEnquiryDTOin
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? BranchID { get; set; }
    }

    /// <summary>
    /// 報表查詢輸出 - 分行主管_查詢交易_託收虛帳號查詢, 分行經辦_查詢交易_託收虛帳號查詢
    /// 輸出欄位: ID, 序號, 分行代號, 入帳帳號, 存款科目, 扣帳帳號, 票號, 金額
    /// </summary>
    public class FakeBankAccountEnquiryDTOout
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
        [Display(Name = "分行代號")]
        public string? BranchID { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "入帳帳號")]
        public string? mrdf_rel_ac_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "存款科目")]
        public string? PaymentSubject { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "扣帳帳號")]
        public string? mrdf_acc_id_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? mrdf_bill_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? mrdf_real_amt { get; set; }
    }
}
