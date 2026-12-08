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
    public class MonthSheetEnqueryController2 : NIController //中心主管_查詢交易_月報表(日總量報表)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public MonthSheetEnqueryController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_查詢交易_月報表(日總量報表)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢年(西元), 查詢月, 查詢日
        /// 輸出欄位: ID, 序號, 提回日期, 提回票量
        /// </remarks>
        [HttpPut]
        public async Task<List<MonthSheetEnquiryDTOout2>> BCPQueryMonthSheet2([FromBody] MonthSheetEnquiryDTOin2 inData)
        {
            /*
			String sql1 = "select distinct(substring(brhdate, 5, 4)) " +
			              "from brhmonth " +
			              "where substring(brhdate, 1, 6) = '" + YMdate + "' " +
			              "order by substring(brhdate, 5, 4)";
			String sql2 = "select distinct(brhbankid) " +
			              "from brhmonth " +
			              "where substring(brhdate, 1, 6) = '" + YMdate + "' " +
			              "order by brhbankid";
			String sql3 = "select brhname " +
			              "from brhmonth " +
						  "where brhbankid = '" + branch + "'";
			 */
            //----------//----------//----------//----------//----------//
            List<MonthSheetEnquiryDTOout2> outList = new();
			
			
            try
            {
                var query = _context.Brhmonths.Where(e => 1 == 1);


                if (!string.IsNullOrEmpty(inData.Year)) //查詢年(西元)
                {
                    if (!string.IsNullOrEmpty(inData.Month)) //查詢月
                    {
						if (!string.IsNullOrEmpty(inData.StartDay)) //起始查詢日
                        {
                            if (inData.Month.Length == 1)
                            {
                                if (inData.StartDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "0" + inData.Month + "0" + inData.StartDay)) >= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "0" + inData.Month + "" + inData.StartDay)) >= 0);
                            }
							else
                            {
                                if (inData.StartDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "" + inData.Month + "0" + inData.StartDay)) >= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "" + inData.Month + "" + inData.StartDay)) >= 0);
                            }
                        }
                        if (!string.IsNullOrEmpty(inData.EndDay)) //終止查詢日
                        {
                            if (inData.Month.Length == 1)
                            {
                                if (inData.EndDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "0" + inData.Month + "0" + inData.EndDay)) <= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "0" + inData.Month + "" + inData.EndDay)) <= 0);
                            }
                            else
                            {
                                if (inData.EndDay.Length == 1)
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "" + inData.Month + "0" + inData.EndDay)) <= 0);
                                else
                                    query = query.Where(e => string.Compare(e.Brhdate, (inData.Year + "" + inData.Month + "" + inData.EndDay)) <= 0);
                            }
                        }
                    }
                }
                query = query.OrderBy(e => e.Brhdate).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                string branchDateStr = "";
                int branchSum = 0;
                //----------
                int counter = 0;
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    if (counter == 0)
                    {
                        branchDateStr = trace.Brhdate;
                        branchSum = int.Parse(trace.Brhsum);
                    }
                    else
                    {
                        if (branchDateStr != ("" + trace.Brhdate))
                        {
                            MonthSheetEnquiryDTOout2 lg = new()
					        {
						        Id = seq,
						        //----------
						        SeqNum = seq, //序號
                                //----------
                                brhdate = branchDateStr, //提回日期
                                brhsum = branchSum, //提回票量
                            };
					
					
					        //-- 序號 --
					        seq += 1;
                            //----------
                            //-- 提回日期 --
                            lg.brhdate = branchDateStr.Substring(0, 4) + "/" + branchDateStr.Substring(4, 2) + "/" + branchDateStr.Substring(6, 2);

                            outList.Add(lg);
                            //----------//----------//----------//----------//----------//
                            branchDateStr = trace.Brhdate;
                            branchSum = int.Parse(trace.Brhsum);
                        }
                        else
                            branchSum += int.Parse(trace.Brhsum);
                    }

                    counter += 1;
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
    /// 報表查詢輸入 - 中心主管_查詢交易_月報表(日總量報表)
    /// 輸入欄位: 查詢年(西元), 查詢月, 查詢日(起/迄)
    /// </summary>
    public class MonthSheetEnquiryDTOin2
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
    /// 報表查詢輸出 - 中心主管_查詢交易_月報表(日總量報表)
    /// 輸出欄位: ID, 序號, 提回日期, 提回票量
    /// </summary>
    public class MonthSheetEnquiryDTOout2
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(10)]
        //[Required]
        [Display(Name = "提回日期")]
        public string? brhdate { get; set; }

        //[Required]
        [Display(Name = "提回票量")]
        public int? brhsum { get; set; } = 0;
    }
}
