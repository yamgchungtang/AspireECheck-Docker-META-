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
    public class RejectBillInfoEnquiryControllerBK : NIController //中心經辦_查詢交易_退票資料查詢(歷史退票票據), 分行主管_查詢交易_退票資料查詢(歷史退票票據), 分行經辦_查詢交易_退票資料查詢(歷史退票票據)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillInfoEnquiryControllerBK(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOinBK"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額, 日期(西元)
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 掃瞄序號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOoutBK1>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOinBK inData)
        public async Task<List<RejectBillInfoEnquiryDTOoutBK1>> BCPQueryRejectBillInfoBK1([FromBody] RejectBillInfoEnquiryDTOinBK inData)
        {
            /*
            String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohfbk " +
			             "where nmark='Y' " + check + account + amount + date + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOoutBK1> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfbks.Where(e => 1 == 1);


                query = query.Where(e => e.Nmark == "Y");
                if ((inData != null) && !string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if ((inData != null) && !string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if ((inData != null) && !string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                if ((inData != null) && !string.IsNullOrEmpty(inData.Date.ToString())) //日期(西元)
                    query = query.Where(e => e.Jkid.Substring(0,8) == inData.Date.Value.ToString("yyyyMMdd"));
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOoutBK1 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        clno = trace.Clno, //帳號
                        ckno = trace.Ckno, //票號
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
                        rno = trace.Rno, //單號
                        jkid = trace.Jkid, //掃瞄序號
                        pbank = trace.Pbank, //提示行
                    };
					
					
					//-- 序號 --
                    seq += 1;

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
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOinBK"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額, 日期(西元); 前一營業日
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOoutBK2>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOinBK inData)
        public async Task<List<RejectBillInfoEnquiryDTOoutBK2>> BCPQueryRejectBillInfoBK2([FromBody] RejectBillInfoEnquiryDTOinBK inData, String dateStr)
        {
			/*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 from zt_dohfbk where nmark='N' and jkid like '"+date2+"%' "+check+account+amount+" order by rbank, clno, rno";
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohfbk " +
			             "where nmark='N' and jkid like '" + date2 + "%' " + check + account + amount + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillInfoEnquiryDTOoutBK2> outList = new();


            try
            {
                var query = _context.ZtDohfbks.Where(e => 1 == 1);


                query = query.Where(e => (e.Nmark == "N") && (e.Jkid.StartsWith(dateStr)));
                if (!string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                if (inData.Date!=null) //日期(西元)
                    query = query.Where(e => e.Jkid.Substring(0,8) == inData.Date.Value.ToString("yyyyMMdd"));
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOoutBK2 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        clno = trace.Clno, //帳號
                        ckno = trace.Ckno, //票號
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
                        rno = trace.Rno, //單號
                        pbank = trace.Pbank, //提示行
                    };
					
					
					//-- 序號 --
                    seq += 1;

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
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOinBK"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額, 日期(西元)
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOoutBK3>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOinBK inData)
        public async Task<List<RejectBillInfoEnquiryDTOoutBK3>> BCPQueryRejectBillInfoBK3([FromBody] RejectBillInfoEnquiryDTOinBK inData)
        {
			/*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohf4 " +
			             "where 1=1 " + check + account + amount + date + " " +
			             "order by rbank, clno, rno";;
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillInfoEnquiryDTOoutBK3> outList = new();
            //----------
            DateTimeOffset dtNow = DateTime.Now;


            try
            {
                var query = _context.ZtDohf4s.Where(e => 1 == 1);


                query = query.Where(e => (e.Rrdt == (Int32.Parse(dtNow.ToString("yyyyMMdd"))-19110000).ToString()));
                if (!string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                if (!string.IsNullOrEmpty(inData.Date.ToString())) //日期(西元)
                    query = query.Where(e => e.Jkid.Substring(0, 8) == inData.Date.Value.ToString("yyyyMMdd"));
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOoutBK3 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        clno = trace.Clno, //帳號
                        ckno = trace.Ckno, //票號
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
                        rno = trace.Rno, //單號
                        pbank = trace.Pbank, //提示行
                    };
					
					
					//-- 序號 --
                    seq += 1;
					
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
        //----------//----------//----------//----------//
        /// <summary>
        /// 最近一次營業的日期
        /// </summary>
        /// <returns></returns>
        /// <remarks>最近一次營業的日期</remarks>
        [HttpGet]
        public async Task<string?> LastBusinessDayBK()
        {
            DateTimeOffset dtNow = DateTime.Now;
            try
            {
                var item = _context.Bkerds.Where(e => string.Compare(e.ErdA5.Substring(0, 8), dtNow.ToString("yyyyMMdd")) < 0).OrderByDescending(e => e.ErdA5).ToList();
				
				
                if (item.Count() > 0)
                {
					var v = item.First();
					
					
					return v != null ? v.ErdA5.Substring(0, 4) + "/" + v.ErdA5.Substring(4, 2) + "/" + v.ErdA5.Substring(6, 2) : "";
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
    /// 報表查詢輸入 - 中心經辦_查詢交易_退票資料查詢(歷史退票票據), 分行主管_查詢交易_退票資料查詢(歷史退票票據), 分行經辦_查詢交易_退票資料查詢(歷史退票票據)
	/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額, 日期(西元)
    /// </summary>
    public class RejectBillInfoEnquiryDTOinBK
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
		
        //[Required] //20250208_David
        [Display(Name = "日期(西元)")]
        public DateTimeOffset? Date { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史退票票據)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 掃瞄序號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOoutBK1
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

        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? rres { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "單號")]
        public string? rno { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "掃瞄序號")]
        public string? jkid { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行")]
        public string? pbank { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 前日場外退票)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOoutBK2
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

        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? rres { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "單號")]
        public string? rno { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行")]
        public string? pbank { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票), 分行主管_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票), 分行經辦_查詢交易_退票資料查詢(歷史退票票據 - 歷史臨櫃退票)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOoutBK3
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

        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? rres { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "單號")]
        public string? rno { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行")]
        public string? pbank { get; set; }
    }
}
