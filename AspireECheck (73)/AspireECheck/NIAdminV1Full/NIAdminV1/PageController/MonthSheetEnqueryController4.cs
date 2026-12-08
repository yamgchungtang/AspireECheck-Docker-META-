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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class MonthSheetEnqueryController4 : NIController //中心主管_查詢交易_月報表(印鑑未完成比例)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public MonthSheetEnqueryController4(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_查詢交易_月報表(印鑑未完成比例)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢年(西元), 查詢月, 查詢日(起/迄)
        /// 輸出欄位: ID, 序號, 日期/時間, 系統筆數, 人工核印, 自動核印, 分行處理, 中心待處理, 未完成比例
        /// </remarks>
        [HttpPut]
        public async Task<List<MonthSheetEnquiryDTOout4>> BCPQueryMonthSheet4([FromBody] MonthSheetEnquiryDTOin4 inData)
        {
            /*
			sql = "select substring(nidate, 1, 8), niremarks1, niremarks2, niremarks3, niremarks4, niremarks5 " +
			      "from smslog " +
			      "where substring(nidate, 1, 8) between '" + YMdate1 + "' and '" + YMdate2 + "' " +
			        "and niprogramdn = 'CheckVerify' " +
			      "order by substring(nidate, 1, 8)";
			 */
            //----------//----------//----------//----------//----------//
            List<MonthSheetEnquiryDTOout4> outList = new();
			
			
            try
            {
                var query = _context.Smslogbkups.Where(e => 1 == 1);


                query = query.Where(e => e.Niprogramdn == "CheckVerify");
                if (!string.IsNullOrEmpty(inData.Year)) //查詢年(西元)
                {
                    if (!string.IsNullOrEmpty(inData.Month)) //查詢月
                    {
						if (!string.IsNullOrEmpty(inData.StartDay)) //起始查詢日
                        {
                            if (inData.Month.Length == 1)
                            {
                                if (inData.StartDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0,8), (inData.Year + "0" + inData.Month + "0" + inData.StartDay)) >= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "0" + inData.Month + "" + inData.StartDay)) >= 0);
                            }
							else
                            {
                                if (inData.StartDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "" + inData.Month + "0" + inData.StartDay)) >= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "" + inData.Month + "" + inData.StartDay)) >= 0);
                            }
                        }
                        if (!string.IsNullOrEmpty(inData.EndDay)) //終止查詢日
                        {
                            if (inData.Month.Length == 1)
                            {
                                if (inData.EndDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "0" + inData.Month + "0" + inData.EndDay)) <= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "0" + inData.Month + "" + inData.EndDay)) <= 0);
                            }
                            else
                            {
                                if (inData.EndDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "" + inData.Month + "0" + inData.EndDay)) <= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Nidate.Substring(0, 8), (inData.Year + "" + inData.Month + "" + inData.EndDay)) <= 0);
                            }
                        }
                    }
                }
                query = query.OrderBy(e => e.Nidate).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    MonthSheetEnquiryDTOout4 lg = new()
					{
						Id = seq,
						//----------
						SeqNum = seq, //序號
                        //----------
                        nidate = trace.Nidate, //日期/時間
                        niremarks1 = int.Parse(trace.Niremarks1), //系統筆數
                        niremarks2 = int.Parse(trace.Niremarks2), //人工核印
                        niremarks3 = int.Parse(trace.Niremarks3), //自動核印
                        niremarks4 = int.Parse(trace.Niremarks4), //分行處理
                        niremarks5 = int.Parse(trace.Niremarks5), //中心待處理
                        niremarksratio = (int.Parse(trace.Niremarks5) / int.Parse(trace.Niremarks1)), //未完成比例
                    };
					
					
					//-- 序號 --
					seq += 1;
                    //----------
                    //-- 日期/時間 --
                    lg.nidate = trace.Nidate.Substring(0, 4) + "/" + trace.Nidate.Substring(4, 2) + "/" + trace.Nidate.Substring(6, 2) + " " + trace.Nidate.Substring(8, 2) + ":" + trace.Nidate.Substring(10, 2) + ":" + trace.Nidate.Substring(12, 2);
                    //-- 未完成比例 --
                    lg.niremarksratio = (lg.niremarksratio * 10000) / 1000;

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
    /// 報表查詢輸入 - 中心主管_查詢交易_月報表(印鑑未完成比例)
    /// 輸入欄位: 查詢年(西元), 查詢月, 查詢日(起/迄)
    /// </summary>
    public class MonthSheetEnquiryDTOin4
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "查詢年(西元)")]
        public string? Year { get; set; }
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "查詢月")]
        public string? Month { get; set; }
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "起始查詢日")]
        public string? StartDay { get; set; }
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "終止查詢日")]
        public string? EndDay { get; set; }
    }

    /// <summary>
    /// 報表查詢輸出 - 中心主管_查詢交易_月報表(印鑑未完成比例)
    /// 輸出欄位: ID, 序號, 日期/時間, 系統筆數, 人工核印, 自動核印, 分行處理, 中心待處理, 未完成比例
    /// </summary>
    public class MonthSheetEnquiryDTOout4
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
        [Display(Name = "日期/時間")]
        public string? nidate { get; set; }
		
        //[Required]
        [Display(Name = "系統筆數")]
        public int? niremarks1 { get; set; }
        //[Required]
        [Display(Name = "人工核印")]
        public int? niremarks2 { get; set; }
        //[Required]
        [Display(Name = "自動核印")]
        public int? niremarks3 { get; set; }
        //[Required]
        [Display(Name = "分行處理")]
        public int? niremarks4 { get; set; }
        //[Required]
        [Display(Name = "中心待處理")]
        public int? niremarks5 { get; set; }
		
        //[Required]
        [Display(Name = "未完成比例")]
        public decimal? niremarksratio { get; set; }
    }
}
