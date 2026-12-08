using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RejectBillInfoEnquiryController3 : NIController //中心經辦_查詢交易_退票資料查詢(理由單使用狀況), 分行主管_查詢交易_退票資料查詢(理由單使用狀況), 分行經辦_查詢交易_退票資料查詢(理由單使用狀況)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillInfoEnquiryController3(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(理由單使用狀況), 分行主管_查詢交易_退票資料查詢(理由單使用狀況), 分行經辦_查詢交易_退票資料查詢(理由單使用狀況)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin3"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 理由單號(起/迄), 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 理由單號, 日期, 分行別, 公司, 金額, 理由
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout3>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin3 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout3>> BCPQueryRejectBillInfo3([FromBody] RejectBillInfoEnquiryDTOin3 inData)
        {
			/*
			String sql = "select rno, rrdt, rbank, cntname, amt, rresnotw, delmark " +
			             "from zt_dohfbk " +
			             "where rno is not null" + reno + rdate + " " +
			             "order by rno";
			OR
			String sql = "select rno, rrdt, rbank, cntname, amt, rresnotw, delmark " +
			             "from zt_dohf " +
			             "where rno is not null" + reno + " " +
			             "order by rno";
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillInfoEnquiryDTOout3> outList = new();
            //----------
            DateTimeOffset dtNow = DateTime.Now;


            try
            {
                bool flag = false;


                if ((inData != null) && inData.StartDate!=null)
				{
                    if (inData.EndDate!=null)
				    {
					    if (inData.StartDate.Value.ToString("yyyyMMdd") == inData.EndDate.Value.ToString("yyyyMMdd"))
                        {
                            if (dtNow.ToString("yyyyMMdd") == inData.StartDate.Value.ToString("yyyyMMdd"))
                                flag = true;
                        }
				    }
                    else
                    {
                        if (dtNow.ToString("yyyyMMdd") == inData.StartDate.Value.ToString("yyyyMMdd"))
                            flag = true;
                    }
				}
                else
                {
                    if ((inData != null) && inData.EndDate!=null)
                    {
                        if (dtNow.ToString("yyyyMMdd") == inData.EndDate.Value.ToString("yyyyMMdd"))
                            flag = true;
                    }
                }

                if (flag)
                {
                    var query = _context.ZtDohfs.Where(e => 1 == 1);


                    query = query.Where(e => (e.Rno != null));
                    if ((inData != null) && !string.IsNullOrEmpty(inData.StartResNo)) //起始理由單號
                        query = query.Where(e => string.Compare(e.Rno, inData.StartResNo) >= 0);
                    if ((inData != null) && !string.IsNullOrEmpty(inData.EndResNo)) //終止理由單號
                        query = query.Where(e => string.Compare(e.Rno, inData.EndResNo) <= 0);
                    query = query.OrderBy(e => e.Rno).ThenBy(e => e.Id);
                    //----------//----------//----------//----------//
                    var list = await query.ToListAsync();
                    //----------
                    int seq = 1;

                    
					foreach (var trace in list)
					{
						RejectBillInfoEnquiryDTOout3 lg = new()
						{
							Id = trace.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							rno = trace.Rno, //理由單號
                            rrdt = trace.Rrdt, //日期
                            rbank = trace.Rbank, //分行別
                            cntname = trace.Cntname, //公司
							amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                            rresnotw = trace.Rresnotw, //理由
                        };
							
							
						//-- 序號 --
						seq += 1;
                        //----------
                        //-- 日期 --
                        if ((lg != null) && !string.IsNullOrEmpty(lg.rrdt))
                        {
                            string rrdtStr = "" + lg.rrdt;


                            rrdtStr = (int.Parse(rrdtStr) + 19110000).ToString();

                            lg.rrdt = rrdtStr.Substring(0, 4) + "/" + rrdtStr.Substring(4, 2) + "/" + rrdtStr.Substring(6, 2);
                        }
                        else
                            lg.rrdt = "";
                        //-- 分行別 --
                        if (trace.Delmark == "1")
                            lg.rbank = "";
                        //-- 公司 --
                        if (trace.Delmark == "1")
                            lg.cntname = "作廢";
                        //-- 金額 --
                        if (trace.Delmark == "1")
                            lg.amt = "";
                        //-- 理由 --
                        if (trace.Delmark == "1")
                            lg.rresnotw = "";

                        outList.Add(lg);
					}
                }
                else
                {
                    var query = _context.ZtDohfbks.Where(e => 1 == 1);
                    //----------
                    int seq = 1;


                    query = query.Where(e => (e.Rno != null));
                    if ((inData != null) && !string.IsNullOrEmpty(inData.StartResNo)) //起始理由單號
                        query = query.Where(e => string.Compare(e.Rno, inData.StartResNo) >= 0);
                    if ((inData != null) && !string.IsNullOrEmpty(inData.EndResNo)) //終止理由單號
                        query = query.Where(e => string.Compare(e.Rno, inData.EndResNo) <= 0);
                    if ((inData != null) && inData.StartDate!=null) //起始日期(西元年)
                        query = query.Where(e => string.Compare(e.Jkid.Substring(0,8), inData.StartDate.Value.ToString("yyyyMMdd")) >= 0);
                    if ((inData != null) && inData.EndDate!=null) //終止日期(西元年)
                        query = query.Where(e => string.Compare(e.Jkid.Substring(0, 8), inData.EndDate.Value.ToString("yyyyMMdd")) <= 0);
                    query = query.OrderBy(e => e.Rno).ThenBy(e => e.Id);
                    //----------//----------//----------//----------//
                    var list = await query.ToListAsync();

                    
					foreach (var trace in list)
					{
						RejectBillInfoEnquiryDTOout3 lg = new()
						{
							Id = trace.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							rno = trace.Rno, //理由單號
                            rrdt = trace.Rrdt, //日期
                            rbank = trace.Rbank, //分行別
                            cntname = trace.Cntname, //公司
                            amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                            rresnotw = trace.Rresnotw, //理由
                        };
							
							
						//-- 序號 --
						seq += 1;
                        //----------
                        //-- 日期 --
                        if ((lg != null) && !string.IsNullOrEmpty(lg.rrdt))
                        {
                            string rrdtStr = "" + lg.rrdt;


                            rrdtStr = (int.Parse(rrdtStr) + 19110000).ToString();

                            lg.rrdt = rrdtStr.Substring(0, 4) + "/" + rrdtStr.Substring(4, 2) + "/" + rrdtStr.Substring(6, 2);
                        }
                        else
                            lg.rrdt = "";
                        //-- 分行別 --
                        if (trace.Delmark == "1")
                            lg.rbank = "";
                        //-- 公司 --
                        if (trace.Delmark == "1")
                            lg.cntname = "作廢";
                        //-- 金額 --
                        if (trace.Delmark == "1")
                            lg.amt = "";
                        //-- 理由 --
                        if (trace.Delmark == "1")
                            lg.rresnotw = "";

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
    /// 報表查詢輸入 - 中心經辦_查詢交易_退票資料查詢(理由單使用狀況), 分行主管_查詢交易_退票資料查詢(理由單使用狀況), 分行經辦_查詢交易_退票資料查詢(理由單使用狀況)
    /// 輸入欄位: 理由單號(起/迄), 日期(西元)(起/迄)
    /// </summary>
    public class RejectBillInfoEnquiryDTOin3
    {
        [StringLength(256)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "起始理由單號")]
        public string? StartResNo { get; set; }
        [StringLength(256)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "終止理由單號")]
        public string? EndResNo { get; set; }

        //[Required] //20250208_David
        [Display(Name = "起始日期(西元)")]
        public DateTimeOffset? StartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止日期(西元)")]
        public DateTimeOffset? EndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(理由單使用狀況), 分行主管_查詢交易_退票資料查詢(理由單使用狀況), 分行經辦_查詢交易_退票資料查詢(理由單使用狀況)
	/// 輸出欄位: ID, 序號, 理由單號, 日期, 分行別, 公司, 金額, 理由
    /// </summary>
    public class RejectBillInfoEnquiryDTOout3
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
        [Display(Name = "理由單號")]
        public string? rno { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "日期")]
        public string? rrdt { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "分行別")]
        public string? rbank { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "公司")]
        public string? cntname { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? amt { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "理由")]
        public string? rresnotw { get; set; }
    }
}
