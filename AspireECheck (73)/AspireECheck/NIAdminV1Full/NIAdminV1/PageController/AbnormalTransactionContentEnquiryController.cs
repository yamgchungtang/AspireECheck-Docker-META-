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
    public class AbnormalTransactionEnquiryController : NIController //中心經辦_查詢交易_交易異常查詢, 分行主管_日常作業_交易異常查詢, 分行經辦_日常作業_交易異常查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public AbnormalTransactionEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 報表查詢 - 交易異常查詢
        /// </summary>
        /// <param name="AbnormalTransactionEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 分行別, 科目+帳號, 交易項目, 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 帳號, 票號, 交易項目, 處理訊息, 日期(西元)
        /// </remarks>
        [HttpPut]
        //public async Task<List<AbnormalTransactionEnquiryDTOout>> SubmitValid([FromBody] AbnormalTransactionEnquiryDTOin inData)
        public async Task<List<AbnormalTransactionEnquiryDTOout>> BCPQueryAbnormalTransaction([FromBody] AbnormalTransactionEnquiryDTOin inData)
        {
			/*
			String sql ="select * " +
			            "from xerror " +
			            "where 1=1 " + branch + dateT + ntype + acc +
						"order by account";
			 */
            //----------//----------//----------//----------//----------//
			List<AbnormalTransactionEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.Xerrors.Where(e => 1 == 1);
				
				
                if (!string.IsNullOrEmpty(inData.Account)) //科目+帳號
                    query = query.Where(e => e.Account.Substring(3) == inData.Account);
                if (!string.IsNullOrEmpty(inData.Branch)) //分行別
                    query = query.Where(e => e.Account.Substring(0,3) == inData.Branch);
                if (!string.IsNullOrEmpty(inData.TransactionItem)) //交易項目
				{
					if (inData.TransactionItem != "0000") //全選
						query = query.Where(e => e.Nitype == inData.TransactionItem);
					else
						query = query.Where(e => ((e.Nitype == "2280") || (e.Nitype == "2290") || (e.Nitype == "2291")));
				}
				else
					query = query.Where(e => ((e.Nitype == "2280") || (e.Nitype == "2290") || (e.Nitype == "2291")));
                if (!string.IsNullOrEmpty(inData.TransactionStartDate.ToString())) //起始日期(西元年)
					query = query.Where(e => string.Compare(e.Nidate, inData.TransactionStartDate.Value.ToString("yyyyMMdd") + "000000") >= 0);
                if (!string.IsNullOrEmpty(inData.TransactionEndDate.ToString())) //終止日期(西元年)
                    query = query.Where(e => string.Compare(e.Nidate, inData.TransactionEndDate.Value.AddDays(1).ToString("yyyyMMdd") + "235959") <= 0);
                query = query.OrderBy(e => e.Account).ThenBy(e => e.Nidate);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    AbnormalTransactionEnquiryDTOout lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        account = trace.Account, //帳號
                        checkno = trace.Checkno, //票號
                        nitype = trace.Nitype, //交易項目
                        msg2 = trace.Msg2, //處理訊息
                        nidate = trace.Nidate, //日期/時間
                    };
					
					
					//-- 序號 --
                    seq += 1;
                    //----------
                    //-- 日期/時間 --
                    if (!string.IsNullOrEmpty(lg.nidate))
                    {
                        if (lg.nidate.Length >= 14)
                            lg.nidate = lg.nidate.Substring(0, 4) + "/" + lg.nidate.Substring(4, 2) + "/" + lg.nidate.Substring(6, 2) + " " + lg.nidate.Substring(8, 2) + ":" + lg.nidate.Substring(10, 2) + ":" + lg.nidate.Substring(12, 2);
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
    /// 報表查詢輸入 - 中心經辦_查詢交易_交易異常查詢, 分行主管_日常作業_交易異常查詢, 分行經辦_日常作業_交易異常查詢
	/// 輸入欄位: 分行別, 科目+帳號, 交易項目, 日期(西元)(起/迄)
    /// </summary>
    public class AbnormalTransactionEnquiryDTOin 
    {
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "科目+帳號")]
        public string? Account { get; set; }
		
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? Branch { get; set; }

        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "交易項目")]
        public string? TransactionItem { get; set; } //"0000": 全選, "2280": 2280, "2290": 2290, "2291": 2291
		
        //[Required] //20250208_David
        [Display(Name = "起始日期(西元)")]
        public DateTimeOffset? TransactionStartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止日期(西元)")]
        public DateTimeOffset? TransactionEndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_交易異常查詢, 分行主管_日常作業_交易異常查詢, 分行經辦_日常作業_交易異常查詢
    /// 輸出欄位: ID, 序號, 帳號, 票號, 交易項目, 處理訊息, 日期(西元)
    /// </summary>
    public class AbnormalTransactionEnquiryDTOout
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(20)]
        //[Required]
        [Display(Name = "帳號")]
        public string? account { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "票號")]
        public string? checkno { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "交易項目")]
        public string? nitype { get; set; }

        [StringLength(80)]
        //[Required]
        [Display(Name = "處理訊息")]
        public string? msg2 { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? nidate { get; set; }
    }
}
