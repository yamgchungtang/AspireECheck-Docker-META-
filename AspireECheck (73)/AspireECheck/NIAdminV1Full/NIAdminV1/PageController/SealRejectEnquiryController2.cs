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
    public class SealReject2EnquiryController : NIController //分行經辦_查詢交易_剔退印鑑查詢, 分行主管_查詢交易_剔退印鑑查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public SealReject2EnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 分行經辦_查詢交易_剔退印鑑查詢, 分行主管_查詢交易_剔退印鑑查詢
        /// </summary>
        /// <param name="SealReject2EnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 分行別, 帳號, 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 帳號, 票號, 剔退原因, 最後處理人員, 日期/時間
        /// </remarks>
        [HttpPut]
        //public async Task<List<SealReject2EnquiryDTOout>> SubmitValid([FromBody] SealReject2EnquiryDTOin inData)
        public async Task<List<SealReject2EnquiryDTOout>> BCPQuerySealReject2([FromBody] SealReject2EnquiryDTOin inData)
        {
			/*
			String sql = "select * " +
			             "from sealerr " +
						 "where 1=1" + branch + dateT + acc;
			 */
            //----------//----------//----------//----------//----------//
			List<SealReject2EnquiryDTOout> outList = new();
			
			
            try
            {
                var query1 = _context.Sealerrs.Where(e => 1 == 1);
                var query2 = _context.Brhstatuses.Where(e => 1 == 1);


                query1 = query1.Where(e => (e.Niname == "SealErr"));
                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                    query1 = query1.Where(e => e.Account.Substring(0,3) == inData.BranchID);
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query1 = query1.Where(e => e.Account == inData.AccountID);
                if (!string.IsNullOrEmpty(inData.SealRejectStartDate.ToString())) //起始日期(西元年)
					query1 = query1.Where(e => string.Compare(e.Nidate.Substring(0, 8), inData.SealRejectStartDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.SealRejectEndDate.ToString())) //終止日期(西元年)
                    query1 = query1.Where(e => string.Compare(e.Nidate.Substring(0, 8), inData.SealRejectEndDate.Value.AddDays(1).ToString("yyyyMMdd")) <= 0);
                query1 = query1.OrderBy(e => e.Nidate).ThenBy(e => e.Account).ThenBy(e => e.Id);
                query2 = query2.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace1 in list1)
                {
					bool flag = false;
					
					
					if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
						flag = true;
					else
					{
						foreach (var trace2 in list2)
						{
							if (trace1.Account.Substring(0,3) == trace2.Brhbankid)
							{
								flag = true;
								
								break;
							}
						}
					}
					
					if (flag)
					{
						SealReject2EnquiryDTOout lg = new()
						{
							Id = trace1.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							account = trace1.Account, //帳號
							checkno = trace1.Checkno, //票號
							//nitype = trace1.Nitype, //剔退原因
							msg1 = trace1.Msg1, //最後處理人員
							nidate = trace1.Nidate, //日期/時間
						};
						
						
						//-- 序號 --
						seq += 1;
						//----------
						//-- 剔退原因 --
						if (trace1.Nitype == "1")
							lg.nitype = "簽章不符";
						else if (trace1.Nitype == "2")
							lg.nitype = "印鑑未建檔";
						else if (trace1.Nitype == "3")
							lg.nitype = "特殊印鑑或註記";
						else if (trace1.Nitype == "4")
							lg.nitype = "票據印鑑不清";
						else if (trace1.Nitype == "5")
							lg.nitype = "票據未簽章";
						else if (trace1.Nitype == "6")
							lg.nitype = "印鑑須重建檔";
						else
							lg.nitype = "";
						//-- 日期/時間 --
						if (!string.IsNullOrEmpty(lg.nidate))
						{
							if (lg.nidate.Length >= 14)
								lg.nidate = lg.nidate.Substring(0, 4) + "/" + lg.nidate.Substring(4, 2) + "/" + lg.nidate.Substring(6, 2) + " " + lg.nidate.Substring(8, 2) + ":" + lg.nidate.Substring(10, 2) + ":" + lg.nidate.Substring(12, 2);
						}
						
						outList.Add(lg);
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
    /// 報表查詢輸入 - 中心主管_作業管理_剔退印鑑查詢, 中心經辦_作業管理_剔退印鑑查詢
    /// 輸入欄位: 分行別, 帳號, 日期(西元)(起/迄)
    /// </summary>
    public class SealReject2EnquiryDTOin 
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? BranchID { get; set; }
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(起)")]
        public DateTimeOffset? SealRejectStartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(迄)")]
        public DateTimeOffset? SealRejectEndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 分行經辦_查詢交易_剔退印鑑查詢, 分行主管_查詢交易_剔退印鑑查詢
    /// 輸出欄位: ID, 序號, 帳號, 票號, 剔退原因, 最後處理人員, 日期/時間
    /// </summary>
    public class SealReject2EnquiryDTOout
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

        [StringLength(10)]
        //[Required]
        [Display(Name = "剔退原因")]
        public string? nitype { get; set; }

        [StringLength(80)]
        //[Required]
        [Display(Name = "最後處理人員")]
        public string? msg1 { get; set; }
		
        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? nidate { get; set; }
    }
}
