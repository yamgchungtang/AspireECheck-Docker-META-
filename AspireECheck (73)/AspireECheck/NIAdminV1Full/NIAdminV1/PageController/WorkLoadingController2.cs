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
using NIAdminV1.Models;
using NuGet.DependencyResolver;
using Swashbuckle.AspNetCore.Filters;
using Telerik.SvgIcons;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class WorkLoadingController2 : NIController //中心授權主管_歷史工作量查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public WorkLoadingController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心授權主管_歷史工作量查詢
        /// </summary>
        /// <param name="WorkLoadindEnquiryDTOin2"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 人員代號, 查詢日期(西元)(起/迄), 工作量權數(補登打/核印/要項審核/退票登打)
        /// 輸出欄位: ID, 序號, 行員代號, 行員姓名, 工作筆數(補登打), 工作筆數(核印), 工作筆數(要項審核), 工作筆數(退票登打), 總工作筆數, (加權後)總工作筆數
		/// </remarks>
        [HttpPut]
        //public async Task<List<WorkLoadingEnquiryDTOout2>> SubmitValid2([FromBody] WorkLoadindEnquiryDTOin2 inData)
        public async Task<List<WorkLoadingEnquiryDTOout2>> BCPQueryWorkLoading2([FromBody] WorkLoadindEnquiryDTOin2 inData)
        {
            /*
			String sql = "select distinct(userid" + strAdd + "username) as C1, userid, username " +
                         "from work_month " +
                         "where wkdate between '" + YMdate + "' and '" + YMdate2 + "z'" + usridS + " " +
                         "order by userid";
			String sql = "select distinct(wkdate) " +
			             "from work_month "
						 "order by wkdate desc limit 1";

           
                        String sql2 = "select username, sum(manual) as man, sum(seal) as sea, sum(item) as ite, sum(checkno) as che, sum(total) as tot " +
                                      "from work_month " +
                                      "where wkdate between '" + YMdate + "' and '" + YMdate2 + "z' " +
                                        "and userid = '" + usrid+"' " +
                                        "and username = '" + usrnm + "' " +
                                      "group by username";
                        
            */
            //----------//----------//----------//----------//----------//
            List<WorkLoadingEnquiryDTOout2> outList = new();

            try
            {
                var query1_1 = _context.WorkMonths.Where(e => 1 == 1);
                if (!string.IsNullOrEmpty(inData.UserID)) //人員代號
                    query1_1 = query1_1.Where(e => e.Userid == inData.UserID);
                if (!string.IsNullOrEmpty(inData.StartWorkDate.ToString())) //查詢日期(起)(西元年)
                    query1_1 = query1_1.Where(e => string.Compare(e.Wkdate, inData.StartWorkDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.EndWorkDate.ToString())) //查詢日期(迄)(西元年)
                    query1_1 = query1_1.Where(e => string.Compare(e.Wkdate, inData.EndWorkDate.Value.ToString("yyyyMMdd")) <= 0);
                query1_1 = query1_1.OrderBy(e => e.Userid).ThenBy(e => e.Username).ThenBy(e => e.Id);
                var list1_1 = await query1_1.ToListAsync();

                var groupResult = list1_1
                       .GroupBy(e => new { e.Userid, e.Username }) // ← group by both Userid and Username
                       .Select((g, idx) => new WorkLoadingEnquiryDTOout2
                       {
                           userid = g.Key.Userid,
                           username = g.Key.Username,
                           Id = idx + 1,
                           SeqNum = idx + 1,
                           WorkLoading1 = g.Sum(e => e.Manual),
                           WorkLoading2 = g.Sum(e => e.Seal),
                           WorkLoading3 = g.Sum(e => e.Item),
                           WorkLoading4 = g.Sum(e => e.Checkno),
                           WorkRatioLoadingTotal = g.Sum(e => e.Total)
                       })
                       .ToList();
                return groupResult;
            }
            catch (Exception ex) { 
            }
			
            return outList;
        }

        private async Task<List<WorkLoadingEnquiryDTOout2>> BCPQueryWorkLoading2_old([FromBody] WorkLoadindEnquiryDTOin2 inData)
        {
            /*
			String sql = "select distinct(userid" + strAdd + "username) as C1, userid, username " +
                         "from work_month " +
                         "where wkdate between '" + YMdate + "' and '" + YMdate2 + "z'" + usridS + " " +
                         "order by userid";
			String sql = "select distinct(wkdate) " +
			             "from work_month "
						 "order by wkdate desc limit 1";
			 */
            //----------//----------//----------//----------//----------//
            List<WorkLoadingEnquiryDTOout2> outList = new();


            try
            {
                var query1_1 = _context.WorkMonths.Where(e => 1 == 1);
                //var query1_2 = _context.WorkMonths.Where(e => 1 == 1);
                var query1_2 = query1_1;


                if (!string.IsNullOrEmpty(inData.UserID)) //人員代號
                    query1_1 = query1_1.Where(e => e.Userid == inData.UserID);
                if (!string.IsNullOrEmpty(inData.StartWorkDate.ToString())) //查詢日期(起)(西元年)
                    query1_1 = query1_1.Where(e => string.Compare(e.Wkdate, inData.StartWorkDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.EndWorkDate.ToString())) //查詢日期(迄)(西元年)
                    query1_1 = query1_1.Where(e => string.Compare(e.Wkdate, inData.EndWorkDate.Value.ToString("yyyyMMdd")) <= 0);
                query1_1 = query1_1.OrderBy(e => e.Userid).ThenBy(e => e.Username).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list1_1 = await query1_1.ToListAsync();
                //----------
                string userIdStr = "";
                //----------
                int counter = 0;
                //----------
                int seq = 1;


                foreach (var trace1_1 in list1_1)
                {
                    bool flag = false;


                    if (counter == 0)
                    {
                        userIdStr = "" + trace1_1.Userid;

                        flag = true;
                    }
                    else
                    {
                        if (userIdStr != ("" + trace1_1.Userid))
                            userIdStr = "" + trace1_1.Userid;

                        flag = true;
                    }

                    if (flag)
                    {
                        /* 
                        String sql2 = "select username, sum(manual) as man, sum(seal) as sea, sum(item) as ite, sum(checkno) as che, sum(total) as tot " +
                                      "from work_month " +
                                      "where wkdate between '" + YMdate + "' and '" + YMdate2 + "z' " +
                                        "and userid = '" + usrid+"' " +
                                        "and username = '" + usrnm + "' " +
                                      "group by username";
                         */
                        //----------//----------//----------//----------//----------//
                        //var query2 = _context.WorkMonths.Where(e => 1 == 1);
                        var query2 = query1_2;


                        if (!string.IsNullOrEmpty(inData.UserID)) //人員代號
                            query2 = query2.Where(e => e.Userid == inData.UserID);
                        else
                        {
                            query2 = query2.Where(e => e.Userid == trace1_1.Userid);
                            query2 = query2.Where(e => e.Username == trace1_1.Username);
                        }
                        if (!string.IsNullOrEmpty(inData.StartWorkDate.ToString())) //查詢日期(起)(西元年)
                            query2 = query2.Where(e => string.Compare(e.Wkdate, inData.StartWorkDate.Value.ToString("yyyyMMdd")) >= 0);
                        if (!string.IsNullOrEmpty(inData.EndWorkDate.ToString())) //查詢日期(迄)(西元年)
                            query2 = query2.Where(e => string.Compare(e.Wkdate, inData.EndWorkDate.Value.ToString("yyyyMMdd")) <= 0);
                        query2 = query2.OrderBy(e => e.Userid).ThenBy(e => e.Username).ThenBy(e => e.Id);
                        //----------//----------//----------//----------//
                        var list2 = await query2.ToListAsync();
                        //----------
                        decimal workLoading1 = 0;
                        decimal workLoading2 = 0;
                        decimal workLoading3 = 0;
                        decimal workLoading4 = 0;
                        decimal workLoadingTotal = 0;
                        decimal workRatioLoading1 = 0;
                        decimal workRatioLoading2 = 0;
                        decimal workRatioLoading3 = 0;
                        decimal workRatioLoading4 = 0;
                        decimal workRatioLoadingTotal = 0;


                        foreach (var trace2 in list2)
                        {
                            decimal workLoading1_1 = trace2.Manual ?? 0;
                            decimal workLoading2_1 = trace2.Seal ?? 0;
                            decimal workLoading3_1 = trace2.Item ?? 0;
                            decimal workLoading4_1 = trace2.Checkno ?? 0;
                            decimal workLoadingTotal_1 = trace2.Total ?? 0;
                            //----------
                            decimal WorkRatio1_1 = inData.WorkRatio1 ?? 0;
                            decimal WorkRatio2_1 = inData.WorkRatio2 ?? 0;
                            decimal WorkRatio3_1 = inData.WorkRatio3 ?? 0;
                            decimal WorkRatio4_1 = inData.WorkRatio4 ?? 0;


                            workLoading1 += workLoading1_1;
                            workLoading2 += workLoading2_1;
                            workLoading3 += workLoading3_1;
                            workLoading4 += workLoading4_1;
                            //workLoadingTotal += workLoading1_1 + workLoading2_1 + workLoading3_1 + workLoading4_1;
                            workLoadingTotal += workLoadingTotal_1;
                            workRatioLoading1 += workLoading1_1 * WorkRatio1_1;
                            workRatioLoading2 += workLoading2_1 * WorkRatio2_1;
                            workRatioLoading3 += workLoading3_1 * WorkRatio3_1;
                            workRatioLoading4 += workLoading4_1 * WorkRatio4_1;
                            workRatioLoadingTotal += workLoading1_1 * WorkRatio1_1 + workLoading2_1 * WorkRatio2_1 + workLoading3_1 * WorkRatio3_1 + workLoading4_1 * WorkRatio4_1;
                        }
                        //----------//----------//----------//----------//
                        WorkLoadingEnquiryDTOout2 lg = new()
                        {
                            Id = trace1_1.Id,
                            //----------
                            SeqNum = seq, //序號
                            //----------
                            userid = trace1_1.Userid, //行員代號
                            username = trace1_1.Username, //行員姓名
                            WorkLoading1 = workLoading1, //工作筆數(補登打)
                            WorkLoading2 = workLoading2, //工作筆數(核印)
                            WorkLoading3 = workLoading3, //工作筆數(要項審核)
                            WorkLoading4 = workLoading4, //工作筆數(退票登打)
                            WorkLoadingTotal = workLoadingTotal, //總工作筆數
                            WorkRatioLoading1 = workRatioLoading1, //(加權後)工作筆數(補登打)
                            WorkRatioLoading2 = workRatioLoading2, //(加權後)工作筆數(核印)
                            WorkRatioLoading3 = workRatioLoading3, //(加權後)工作筆數(要項審核)
                            WorkRatioLoading4 = workRatioLoading4, //(加權後)工作筆數(退票登打)
                            WorkRatioLoadingTotal = workRatioLoadingTotal, //(加權後)總工作筆數
                        };


                        //-- 序號 --
                        seq += 1;

                        outList.Add(lg);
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

        //----------//----------//----------//----------//
        /// <summary>
        /// 最近一次工作的日期
        /// </summary>
        /// <returns></returns>
        /// <remarks>最近一次工作的日期</remarks>
        [HttpGet]
        public async Task<string?> LastWorkDay()
        {
            try
            {
                //var item = _context.WorkMonths.Where(e => 1 == 1).OrderByDescending(e => e.Wkdate).ToList();
				
				
                if (true/*item.Count() > 0*/)
                {
					//var v = item.First();
                    var v = await _context.WorkMonths.OrderBy(e => e.Wkdate).LastOrDefaultAsync();

                    //var s = (v != null) ? (v.Wkdate.Substring(0, 4) + "/" + v.Wkdate.Substring(4, 2) + "/" + v.Wkdate.Substring(6, 2)) : "";
                    return v.Wkdate;
                }
                else
                    return "";
            }
            catch (Exception ex)
			{
				return "";
			}
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸入 - 中心授權主管_歷史工作量查詢
    /// 輸入欄位: 人員代號, 查詢日期(西元)(起/迄), 工作量權數(補登打/核印/要項審核/退票登打)
    /// </summary>
    public class WorkLoadindEnquiryDTOin2
    {
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "人員代號")]
        public string? UserID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "起始查詢日期(西元)")]
        public DateTimeOffset? StartWorkDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止查詢日期(西元)")]
        public DateTimeOffset? EndWorkDate { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "工作量權數(補登打)")]
        public decimal? WorkRatio1 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(核印)")]
        public decimal? WorkRatio2 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(要項審核)")]
        public decimal? WorkRatio3 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(退票登打)")]
        public decimal? WorkRatio4 { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心授權主管_歷史工作量查詢
    /// 輸出欄位: ID, 序號, 行員代號, 行員姓名, 工作筆數(補登打), 工作筆數(核印), 工作筆數(要項審核), 工作筆數(退票登打), 總工作筆數, (加權後)總工作筆數
    /// </summary>
    public class WorkLoadingEnquiryDTOout2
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
        [Display(Name = "行員代號")]
        public string? userid { get; set; }
        [StringLength(40)]
        //[Required]
        [Display(Name = "行員姓名")]
        public string? username { get; set; }
		
        //[Required]
        [Display(Name = "工作筆數(補登打)")]
        public decimal? WorkLoading1 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(核印)")]
        public decimal? WorkLoading2 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(要項審核)")]
        public decimal? WorkLoading3 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(退票登打)")]
        public decimal? WorkLoading4 { get; set; } = 0;
        //[Required]
        [Display(Name = "總工作筆數")]
        public decimal? WorkLoadingTotal { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(補登打)")]
        public decimal? WorkRatioLoading1 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(核印)")]
        public decimal? WorkRatioLoading2 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(要項審核)")]
        public decimal? WorkRatioLoading3 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(退票登打)")]
        public decimal? WorkRatioLoading4 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)總工作筆數")]
        public decimal? WorkRatioLoadingTotal { get; set; } = 0;
    }
}
