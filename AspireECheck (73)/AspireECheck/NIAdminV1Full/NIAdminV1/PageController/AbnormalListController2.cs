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
using NuGet.DependencyResolver;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class AbnormalListController2 : NIController //中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public AbnormalListController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        //1. 要產生 PDF 檔(套表列印)
        //2. 需顯示圖片
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_作業管理_核印異常名單維護(核印異常歷史表單查詢), 中心經辦_作業管理_核印異常名單維護(核印異常歷史表單查詢)
        /// </summary>
        /// <param name="AbnormalList2EnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 帳號, 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 票號, 帳號, 金額, 訊息, 核印人員, 要項審查, 核可人員, 狀況
        /// </remarks>
        [HttpPut]
        //public async Task<List<AbnormalList2EnquiryDTOout>> SubmitValid21([FromBody] AbnormalList2EnquiryDTOin inData)
        public async Task<List<AbnormalList2EnquiryDTOout>> BCPQueryPledgeSheet21([FromBody] AbnormalList2EnquiryDTOin inData)
        {
			/*
			String sql = "select a.erd_a2, a.erd_a1, erd_n1 , a.erd_a5 , '" + strMsg + "', a.erd_dn, a.erd_n5, a.erd_n10, a.erd_a11, a.erd_a12, a.erd_a13 " +
			             "from bkerd as a  " +
			             "where erd_a2 = '" + strList + "' and erd_a5 between '" + date1s+"' and '" + date2s + "z' " +
			             "order by a.erd_a5 desc";
			String sql = "select accountno , message " +
			             "from blacks " +
			             "where accountno like '" + accountno + "%'";
			 */
            //----------//----------//----------//----------//----------//
			List<AbnormalList2EnquiryDTOout> outList = new();
			
			
            try
            {
				var query1 = _context.Bkerds.Where(e => 1 == 1);
				var query2 = _context.Blacks.Where(e => 1 == 1);
				
				
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
				{
                    //query1 = query1.Where(e => e.ErdA2 == inData.AccountID);
                    query2 = query2.Where(e => e.Accountno.StartsWith(inData.AccountID));
				}
                if (!string.IsNullOrEmpty(inData.StartDate.ToString())) //起始日期(西元年)
					query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0,8), inData.StartDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.EndDate.ToString())) //終止日期(西元年)
                    query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.EndDate.Value.ToString("yyyyMMdd")) <= 0);
				query1 = query1.OrderBy(e => e.ErdA2).ThenByDescending(e => e.ErdA5).ThenBy(e => e.Id);
				query2 = query2.OrderBy(e => e.Id);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;
				
				
				foreach (var trace1 in list1)
				{
					string msgStr = "";
					//----------
					bool flag = false;
					
					
					foreach (var trace2 in list2)
					{
						if (trace1.ErdA2 == trace2.Accountno)
						{
							msgStr = "" + trace2.Message;
							//----------
							flag = true;
							
							break;
						}
					}
					
					if (flag)
					{
						AbnormalList2EnquiryDTOout lg = new()
						{
							Id = trace1.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							erd_a3 = trace1.ErdA3, //分行代號
							erd_a2 = trace1.ErdA2, //帳號
							erd_a1 = trace1.ErdA1, //票號
                            erd_n1 = Convert.ToDouble(trace1.ErdN1.ToString()).ToString("C"), //金額
							message = "" + msgStr, //訊息
							erd_a11 = trace1.ErdA11, //核印人員
							erd_a12 = trace1.ErdA12, //要項審查
							erd_a13 = trace1.ErdA13, //核可人員
						};


						//-- 序號 --
						seq += 1;
						//----------
						//-- 核印人員 --
						if (string.IsNullOrEmpty(lg.erd_a11))
						{
							if (trace1.ErdN10 == 11)
								lg.erd_a11 = "自動核印";
							else
								lg.erd_a11 = "未登載";
						}
						//-- 狀況 --
						if (trace1.ErdN5 == 0)
							lg.erd_n5 = "已兌付";
						else if (trace1.ErdN5 == 1)
							lg.erd_n5 = "分行待處理";
						else if (trace1.ErdN5 == 2)
							lg.erd_n5 = "已退票";
						else if (trace1.ErdN5 == 3)
							lg.erd_n5 = "場外退票";
						else if (trace1.ErdN5 == 4)
							lg.erd_n5 = "強制退票";
						else
							lg.erd_n5 = "";
						
						outList.Add(lg);
					}
				}

                if ((outList != null) && (outList.Count > 0))
                {
					/*
					String sql = "insert into smslog (niprogramdn,nidate,niusername,niremarks1,niremarks2,niremarks3,niremarks4,niremarks5,niremarks6,nicheck) " +
					             "values ('"+strTag+"','"+strDate2+"','"+cnusr2+"','"+selec+"','"+strAry[0]+"','"+strAry[1]+"','"+strAry[2]+"','"+strAry[3]+"','"+strAry[4]+"','"+lsize+"')";
					 */
					//----------//----------//----------//----------//----------//
                    Smslog lg = new()
                    {
                        Niprogramdn = "ViewBlackErd",
                        Nidate = DateTime.Now.ToString("yyyyMMddhhmmss"),
                        //Niusername = bDisplayMessage.message, //Todo
                        //Niremarks1 = bDisplayMessage.message, //Todo
                        Niremarks2 = "當日" + DateTime.Now.ToString("yyyyMMdd"),
                        Nicheck = outList.Count.ToString(),
                    };


                    _context.Smslogs.Add(lg);

                    await _context.SaveChangesAsync();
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
        /// 中心主管_作業管理_核印異常名單維護(核印異常今日交易表單查詢), 中心經辦_作業管理_核印異常名單維護(核印異常今日交易表單查詢)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 無
		/// 輸出欄位: ID, 序號, 票號, 帳號, 金額, 訊息, 核印人員, 要項審查, 核可人員, 狀況
        /// </remarks>
        [HttpPut]
        //public async Task<List<AbnormalList2EnquiryDTOout>> SubmitValid22()
        public async Task<List<AbnormalList2EnquiryDTOout>> BCPQueryPledgeSheet22()
        {
			/*
			String sql = "select a.erd_a2, a.erd_a1, erd_n1, a.erd_a5, b.message, a.erd_dn, a.erd_n5, a.erd_n10, a.erd_a11, a.erd_a12, a.erd_a13 " +
			             "from erd as a " +
			                  "join blacks as b on a.erd_a2=b.accountno " +
			             "order by a.erd_a2, a.erd_a5 desc";
			 */
            //----------//----------//----------//----------//----------//
			List<AbnormalList2EnquiryDTOout> outList = new();
			
			
            try
            {
				var query1 = _context.Erds.Where(e => 1 == 1);
				var query2 = _context.Blacks.Where(e => 1 == 1);
				
				
				query1 = query1.OrderBy(e => e.ErdA2).ThenByDescending(e => e.ErdA5).ThenBy(e => e.Id);
				query2 = query2.OrderBy(e => e.Id);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;
				
				
				foreach (var trace1 in list1)
				{
					string msgStr = "";
					//----------
					bool flag = false;
					
					
					foreach (var trace2 in list2)
					{
						if (trace1.ErdA2 == trace2.Accountno)
						{
							msgStr = "" + trace2.Message;
							//----------
							flag = true;
							
							break;
						}
					}
					
					if (flag)
					{
						AbnormalList2EnquiryDTOout lg = new()
						{
							Id = trace1.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							erd_a3 = trace1.ErdA3, //分行代號
							erd_a2 = trace1.ErdA2, //帳號
							erd_a1 = trace1.ErdA1, //票號
                            erd_n1 = Convert.ToDouble(trace1.ErdN1.ToString()).ToString("C"), //金額
							message = "" + msgStr, //訊息
							erd_a11 = trace1.ErdA11, //核印人員
							erd_a12 = trace1.ErdA12, //要項審查
							erd_a13 = trace1.ErdA13, //核可人員
						};


						//-- 序號 --
						seq += 1;
						//----------
						//-- 核印人員 --
						if (string.IsNullOrEmpty(lg.erd_a11))
						{
							if (trace1.ErdN10 == 11)
								lg.erd_a11 = "自動核印";
							else
								lg.erd_a11 = "未登載";
						}
                        //-- 狀況 --
                        if (trace1.ErdN5 == 0)
                            lg.erd_n5 = "已兌付";
                        else if (trace1.ErdN5 == 1)
                            lg.erd_n5 = "分行待處理";
                        else if (trace1.ErdN5 == 2)
                            lg.erd_n5 = "已退票";
                        else if (trace1.ErdN5 == 3)
                            lg.erd_n5 = "場外退票";
                        else if (trace1.ErdN5 == 4)
                            lg.erd_n5 = "強制退票";
                        else
                            lg.erd_n5 = "";

                        outList.Add(lg);
					}
				}

                if ((outList != null) && (outList.Count > 0))
                {
					/*
					String sql = "insert into smslog (niprogramdn,nidate,niusername,niremarks1,niremarks2,niremarks3,niremarks4,niremarks5,niremarks6,nicheck) " +
					             "values ('"+strTag+"','"+strDate2+"','"+cnusr2+"','"+selec+"','"+strAry[0]+"','"+strAry[1]+"','"+strAry[2]+"','"+strAry[3]+"','"+strAry[4]+"','"+lsize+"')";
					 */
					//----------//----------//----------//----------//----------//
                    Smslog lg = new()
                    {
                        Niprogramdn = "ViewBlackErd",
                        Nidate = DateTime.Now.ToString("yyyyMMddhhmmss"),
                        //Niusername = bDisplayMessage.message, //Todo
                        //Niremarks1 = bDisplayMessage.message, //Todo
                        Niremarks2 = "當日" + DateTime.Now.ToString("yyyyMMdd"),
                        Nicheck = outList.Count.ToString(),
                    };


                    _context.Smslogs.Add(lg);

                    await _context.SaveChangesAsync();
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
    /// 報表查詢輸入 - 中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
    /// 輸入欄位: 帳號, 日期(西元)(起/迄)
    /// </summary>
    public class AbnormalList2EnquiryDTOin
    {
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "起始日期(西元)")]
        public DateTimeOffset? StartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止日期(西元)")]
        public DateTimeOffset? EndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
	/// 輸出欄位: ID, 序號, 票號, 帳號, 金額, 訊息, 核印人員, 要項審查, 核可人員, 狀況
    /// </summary>
    public class AbnormalList2EnquiryDTOout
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
        [Display(Name = "分行代號")]
        public string? erd_a3 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "帳號")]
        public string? erd_a2 { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? erd_a1 { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? erd_n1 { get; set; }
		
        [StringLength(200)]
        //[Required]
        [Display(Name = "訊息")]
        public string? message { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "核印人員")]
        public string? erd_a11 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "要項審查")]
        public string? erd_a12 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "核可人員")]
        public string? erd_a13 { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "狀況")]
        public string? erd_n5 { get; set; }
    }
}
