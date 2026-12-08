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
    public class MonthSheetEnqueryController3 : NIController //中心主管_查詢交易_月報表(媒體扣帳檔變更紀錄)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public MonthSheetEnqueryController3(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_查詢交易_月報表(媒體扣帳檔變更紀錄)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢年(西元), 查詢月, 查詢日(起/迄)
		/// 輸出欄位: ID, 序號, 票號, 帳號, 變更人員, 日期/時間
        /// </remarks>
        [HttpPut]
        public async Task<List<MonthSheetEnquiryDTOout3>> BCPQueryMonthSheet3([FromBody] MonthSheetEnquiryDTOin3 inData)
        {
            /*
			String sql = "select substring(nidate,1,8), niusername, niremarks2, niremarks3 " +
			      "from smslogbkup " +
			      "where nicheck = 'chmrdf' " +
			        "and niremarks1 = 'ExManual1 OK!!' " +
			        "and substring(nidate,1,8) between '" + YMdate1 + "' and '" + YMdate2 + "' " +
			      "order by nidate";
			 */
            //----------//----------//----------//----------//----------//
            List<MonthSheetEnquiryDTOout3> outList = new();
			
			
            try
            {
                var query = _context.Smslogbkups.Where(e => 1 == 1);


                query = query.Where(e => (e.Nicheck == "chmrdf") && (e.Niremarks1 == "ExManual1 OK!!"));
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
                    MonthSheetEnquiryDTOout3 lg = new()
					{
						Id = seq,
						//----------
						SeqNum = seq, //序號
                        //----------
                        niusername = trace.Niusername, //票號
                        niremarks2 = trace.Niremarks2, //帳號
                        niremarks3 = trace.Niremarks3, //變更人員
                        nidate = trace.Nidate, //日期/時間
                    };
					
					
					//-- 序號 --
					seq += 1;
                    //----------
                    //-- 日期/時間 --
                    lg.nidate = trace.Nidate.Substring(0, 4) + "/" + trace.Nidate.Substring(4, 2) + "/" + trace.Nidate.Substring(6, 2) + " " + trace.Nidate.Substring(8, 2) + ":" + trace.Nidate.Substring(10, 2) + ":" + trace.Nidate.Substring(12, 2);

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
    /// 報表查詢輸入 - 中心主管_查詢交易_月報表(媒體扣帳檔變更紀錄)
    /// 輸入欄位: 查詢年(西元), 查詢月, 查詢日(起/迄)
    /// </summary>
    public class MonthSheetEnquiryDTOin3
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
    /// 報表查詢輸出 - 中心主管_查詢交易_月報表(媒體扣帳檔變更紀錄)
    /// 輸出欄位: ID, 序號, 票號, 帳號, 變更人員, 日期/時間
    /// </summary>
    public class MonthSheetEnquiryDTOout3
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(60)]
        //[Required]
        [Display(Name = "票號")]
        public string? niusername { get; set; }
		
        [StringLength(100)]
        //[Required]
        [Display(Name = "帳號")]
        public string? niremarks2 { get; set; }
		
        [StringLength(100)]
        //[Required]
        [Display(Name = "變更人員")]
        public string? niremarks3 { get; set; }
		
        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? nidate { get; set; }
    }
}
