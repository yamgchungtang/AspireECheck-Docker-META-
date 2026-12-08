using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.SqlServer.Server;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using Spire.Additions.Xps.Schema;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RejectBillInfoEnquiryController2 : NIController //中心經辦_查詢交易_退票資料查詢(當日退票提示行), 分行主管_查詢交易_退票資料查詢(當日退票提示行), 分行經辦_查詢交易_退票資料查詢(當日退票提示行)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillInfoEnquiryController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(當日退票提示行), 分行主管_查詢交易_退票資料查詢(當日退票提示行), 分行經辦_查詢交易_退票資料查詢(當日退票提示行)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin2"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 合計張數, 總金額, 提示行代號
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout2>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin2 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout2>> BCPQueryRejectBillInfo2([FromBody] RejectBillInfoEnquiryDTOin2 inData)
        {
			/*
			String sql = "select pbank, substring(pbank,3,3), clno, ckno, amt " +
			             "from zt_dohf " +
			             "where nmark='Y' " +
						   "and delmark<>'1' " + check + account + amount1 + " " +
			             "order by substring(pbank,3,3), clno, ckno";
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillInfoEnquiryDTOout2> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfs.Where(e => 1 == 1);


                query = query.Where(e => (e.Nmark == "Y") && (e.Delmark != "1"));
                if ((inData != null) && !string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if ((inData != null) && !string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if ((inData != null) && !string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                query = query.OrderBy(e => e.Pbank.Substring(2,3)).ThenBy(e => e.Clno).ThenBy(e => e.Ckno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                string pbankStr = "";
                string clnoStr = "";
                string cknoStr = "";
				//-----
				int counter = 0;
				double price = 0;
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    bool flag = false;


                    if (pbankStr == "")
                    {
                        pbankStr = "" + trace.Pbank.Substring(2, 3);
						//-----
						counter = 1;
						price = double.Parse(trace.Amt);
                    }
                    else
                    {
                        if (pbankStr != trace.Pbank.Substring(2, 3))
                        {
							RejectBillInfoEnquiryDTOout2 lg = new()
							{
								Id = trace.Id,
								//----------
								SeqNum = seq, //序號
								//----------
								pbank = pbankStr, //提示行代號
								clno = clnoStr, //帳號
								ckno = cknoStr, //票號
								amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
								TotalCount = counter, //合計張數
								TotalPrice = price.ToString("C"), //總金額
							};
							
							
							//-- 序號 --
							seq += 1;

							outList.Add(lg);
							//----------//----------//----------//----------//----------//
                            pbankStr = "" + trace.Pbank.Substring(2, 3);
                            //-----
							counter = 1;
							price = double.Parse(trace.Amt);
                        }
						else
						{
							counter += 1;
							price += double.Parse(trace.Amt);
						}
                    }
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
    /// 報表查詢輸入 - 中心經辦_查詢交易_退票資料查詢(當日退票提示行), 分行主管_查詢交易_退票資料查詢(當日退票提示行), 分行經辦_查詢交易_退票資料查詢(當日退票提示行)
	/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
    /// </summary>
    public class RejectBillInfoEnquiryDTOin2
    {
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "票號")]
        public string? CheckNo { get; set; }
		
        [StringLength(15)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "金額")]
        public string? Amount { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票提示行), 分行主管_查詢交易_退票資料查詢(當日退票提示行), 分行經辦_查詢交易_退票資料查詢(當日退票提示行)
	/// 輸出欄位: ID, 序號, 提示行代號, 帳號, 票號, 金額, 合計張數, 總金額
    /// </summary>
    public class RejectBillInfoEnquiryDTOout2
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(5)]
        //[Required]
        [Display(Name = "提示行代號")]
        public string? pbank { get; set; }
		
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
        [Display(Name = "金額")]
        public string? amt { get; set; }
		
        //[Required]
        [Display(Name = "合計張數")]
        public int? TotalCount { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "總金額")]
        public string? TotalPrice { get; set; }

    }
}
