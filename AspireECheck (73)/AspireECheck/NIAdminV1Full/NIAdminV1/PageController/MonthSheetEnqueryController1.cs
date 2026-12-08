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
    public class MonthSheetEnqueryController1 : NIController //中心主管_查詢交易_月報表(月報表)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public MonthSheetEnqueryController1(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_查詢交易_月報表(月報表)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 查詢年(西元), 查詢月
        /// 輸出欄位: ID, 序號, 分行代號, 分行名稱, 提回票明細, 提回票量合計
        /// </remarks>
        [HttpPut]
        public async Task<List<MonthSheetEnquiryDTOout1>> BCPQueryMonthSheet1([FromBody] MonthSheetEnquiryDTOin1 inData)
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
            List<MonthSheetEnquiryDTOout1> outList = new();
			
			
            try
            {
                var query = _context.Brhmonths.Where(e => 1 == 1);


                if (!string.IsNullOrEmpty(inData.Year)) //查詢年(西元)
                {
                    if (!string.IsNullOrEmpty(inData.Month)) //查詢月
                    {
                        if (inData.Month.Length == 1)
                            query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                        else
                            query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                    }
                }
                query = query.OrderBy(e => e.Brhbankid).ThenBy(e => e.Brhdate).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                string branchIdStr = "";
                string branchNameStr = "";
                string branchLogStr = "";
                int branchLogSum = 0;
                //----------
                int counter = 0;
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    if (counter == 0)
                    {
                        branchIdStr = "" + trace.Brhbankid;
                        branchNameStr = "" + trace.Brhname;
                        branchLogStr = "提回日期：" + trace.Brhdate.Substring(4,2) + "/" + trace.Brhdate.Substring(6,2) + "，提回票量：" + trace.Brhsum;
                        branchLogSum = int.Parse(trace.Brhsum);
                    }
                    else
                    {
                        if (branchIdStr != ("" + trace.Brhbankid))
                        {
                            MonthSheetEnquiryDTOout1 lg = new()
					        {
						        Id = seq,
						        //----------
						        SeqNum = seq, //序號
                                //----------
                                brhbankid = branchIdStr, //分行代號
                                brhname = branchNameStr, //分行名稱
                                brhlog = branchLogStr, //提回票明細
                                brhsum = branchLogSum, //提回票量合計
                            };
					
					
					        //-- 序號 --
					        seq += 1;

                            outList.Add(lg);
                            //----------//----------//----------//----------//----------//
                            branchIdStr = "" + trace.Brhbankid;
                            branchNameStr = "" + trace.Brhname;
                            branchLogStr = "提回日期：" + trace.Brhdate.Substring(4, 2) + "/" + trace.Brhdate.Substring(6, 2) + "，提回票量：" + trace.Brhsum;
                            branchLogSum = int.Parse(trace.Brhsum);
                        }
                        else
                        {
                            branchLogStr += "|提回日期：" + trace.Brhdate.Substring(4,2) + "/" + trace.Brhdate.Substring(6,2) + "，提回票量：" + trace.Brhsum;
                            branchLogSum += int.Parse(trace.Brhsum);
                        }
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
    /// 報表查詢輸入 - 中心主管_查詢交易_月報表(月報表)
    /// 輸入欄位: 查詢年(西元), 查詢月
    /// </summary>
    public class MonthSheetEnquiryDTOin1
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "查詢年(西元)")]
        public string? Year { get; set; }
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "查詢月")]
        public string? Month { get; set; }
    }

    /// <summary>
    /// 報表查詢輸出 - 中心主管_查詢交易_月報表(月報表)
    /// 輸出欄位: ID, 序號, 分行代號, 分行名稱, 提回票明細, 提回票量合計
    /// </summary>
    public class MonthSheetEnquiryDTOout1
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
        [Display(Name = "分行代號")]
        public string? brhbankid { get; set; }
        [StringLength(40)]
        //[Required]
        [Display(Name = "分行名稱")]
        public string? brhname { get; set; }
		
        //[Required]
        [Display(Name = "提回票明細")]
        public string? brhlog { get; set; }

        //[Required]
        [Display(Name = "提回票量合計")]
        public int? brhsum { get; set; } = 0;
    }
}
