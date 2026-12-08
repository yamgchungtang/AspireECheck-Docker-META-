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

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class SameDayRetrieveEnquiryController : NIController //中心經辦_查詢交易_當日提回查詢, 分行主管_查詢交易_當日提回查詢, 分行經辦_查詢交易_當日提回查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public SameDayRetrieveEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_當日提回查詢, 分行主管_查詢交易_當日提回查詢, 分行經辦_查詢交易_當日提回查詢
        /// </summary>
        /// <param name="SameDayRetrieveEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 分行別(), 帳號, 票號, 科目, 種類
		/// 輸出欄位: ID, 序號, 帳號, 票號, 分行別, 金額, 日期/時間, 退票理由
        /// </remarks>
        [HttpPut]
        //public async Task<List<SameDayRetrieveEnquiryDTOout>> SubmitValid([FromBody] SameDayRetrieveEnquiryDTOin inData)
        public async Task<List<SameDayRetrieveEnquiryDTOout>> BCPQuerySameDayRetrieve([FromBody] SameDayRetrieveEnquiryDTOin inData)
        {
			/*
			String sql = "select a.erd_dn, a.erd_time, a.erd_a1, a.erd_a2, a.erd_a3, a.erd_n1, a.erd_n6, a.erd_n8, b.vm_sdn, a.erd_n2 " +
			             "from erd as a " +
			                  "join ldap as b on a.erd_dn = b.erd_dn " +
			             "where" + select + check + account + branch + course1 + " " +
			             "order by a.erd_a2 limit 40 offset " + soff;
			 */
            //----------//----------//----------//----------//----------//
			List<SameDayRetrieveEnquiryDTOout> outList = new();
			
			
            try
            {
                var query1 = _context.Erds.Where(e => 1 == 1);
                var query2 = _context.Ldaps.Where(e => 1 == 1);


                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
				{
					if (string.IsNullOrEmpty(inData.AccountID)) //帳號
						query1 = query1.Where(e => e.ErdA3 == inData.BranchID);
					else
					{
                        if (inData.AccountID.Length < 7)
                        {
                            string zeroStr = "";


                            for (int i = 0; i < (7-inData.AccountID.Length); i++)
                                zeroStr += "0";

                            query1 = query1.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + zeroStr + "" + inData.AccountID));
                        }
                        else if (inData.AccountID.Length == 7)
                            query1 = query1.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + inData.AccountID));
					}
				}
                if (!string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query1 = query1.Where(e => e.ErdA1 == inData.CheckNo);
                if (!string.IsNullOrEmpty(inData.Subject)) //科目
                    query1 = query1.Where(e => e.ErdA2.Substring(3,2) == inData.Subject);
                if (!string.IsNullOrEmpty(inData.BillType)) //方式
				{
					if (inData.BillType == "2") //已兌付票據
                        query1 = query1.Where(e => e.ErdN5 == 0);
					else if (inData.BillType == "3") //場外退票票據
                        query1 = query1.Where(e => e.ErdN5 == 3);
                    else if (inData.BillType == "4") //分行待處理
                        query1 = query1.Where(e => e.ErdN5 == 1);
                    else if (inData.BillType == "5") //強制退票
                        query1 = query1.Where(e => e.ErdN5 == 4);
                    else if (inData.BillType == "6") //重提付訖票據
                        query1 = query1.Where(e => e.ErdN7 == 1);
                    if (inData.BillType == "1") //已退票票據
                        query2 = query2.Where(e => e.VmDn.Contains("dc=CheckNO,"));
                    else if (inData.BillType == "2") //已兌付票據
                        query2 = query2.Where(e => e.VmDn.Contains("dc=CheckOK,"));
					else if (inData.BillType == "3") //場外退票票據
                        query2 = query2.Where(e => e.VmDn.Contains("dc=CheckNO,"));
                    else if (inData.BillType == "6") //重提付訖票據
                        query2 = query2.Where(e => e.VmDn.Contains("dc=CheckOK,"));
                }
                query1 = query1.OrderBy(e => e.ErdA2).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace1 in list1)
                {
                    string vmsdnStr = "";
                    string resStr = "";
                    //----------
                    bool flag = false;


                    foreach (var trace2 in list2)
                    {
                        if (trace1.ErdDn == trace2.ErdDn)
                        {
                            vmsdnStr = "" + trace2.VmSdn;
                            //----------
                            flag = true;

                            break;
                        }
                    }

                    if (flag)
                    {
						if (inData.BillType == "1") //已退票票據
							resStr = "取消退票";
						else if (inData.BillType == "2") //已兌付票據
							resStr = "取消兌付";
						else if (inData.BillType == "3") //場外退票票據
							resStr = "取消退票";
						else if (inData.BillType == "4") //分行待處理
						{
							if (vmsdnStr.IndexOf("dc=CheckOK,") == -1)
								resStr = "";
							else
								resStr = "退票";
						}
						else if (inData.BillType == "5") //強制退票
							resStr = "取消退票";
						else if (inData.BillType == "6") //重提付訖票據
							resStr = "取消兌付";
						//----------//----------//----------//----------//----------//
                        SameDayRetrieveEnquiryDTOout lg = new()
                        {
                            Id = trace1.Id,
                            //----------
                            SeqNum = seq, //序號
                            //----------
                            erd_a2 = trace1.ErdA2, //帳號
                            erd_a1 = trace1.ErdA1, //票號
                            erd_a3 = trace1.ErdA3, //分行別
                            erd_n1 = trace1.ErdN1.ToString(), //金額
                            erd_time = trace1.ErdTime, //日期/時間
                            Reason = "" + resStr, //退票理由
                        };


                        //-- 序號 --
                        seq += 1;
                        //----------
                        //-- 金額 --
                        if (string.IsNullOrEmpty(trace1.ErdN2.ToString()))
                        {
                            if (trace1.ErdN2.ToString() != "0")
                                lg.erd_n1 += "" + "(更正金額:" + trace1.ErdN2.ToString() + ")";
                        }
                        //-- 日期/時間 --
                        if (!string.IsNullOrEmpty(lg.erd_time))
                        {
                            if (lg.erd_time.Length >= 14)
                                lg.erd_time = lg.erd_time.Substring(0, 4) + "/" + lg.erd_time.Substring(4, 2) + "/" + lg.erd_time.Substring(6, 2) + " " + lg.erd_time.Substring(8, 2) + ":" + lg.erd_time.Substring(10, 2) + ":" + lg.erd_time.Substring(12, 2);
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
    /// 報表查詢輸入 - 中心經辦_查詢交易_當日提回查詢, 分行主管_查詢交易_當日提回查詢, 分行經辦_查詢交易_當日提回查詢
    /// 輸入欄位: 分行別(), 帳號, 票號, 科目, 種類
    /// </summary>
    public class SameDayRetrieveEnquiryDTOin 
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? BranchID { get; set; }
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "票號")]
        public string? CheckNo { get; set; }
		
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "科目")]
        public string? Subject { get; set; }
		
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "種類")]
        public string? BillType { get; set; } //"1": 已退票票據, "2": 已兌付票據, "3": 場外退票票據, "4": 分行待處理, "5": 強制退票, "6": 重提付訖票據, "7": 整批票據喪失     
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_當日提回查詢, 分行主管_查詢交易_當日提回查詢, 分行經辦_查詢交易_當日提回查詢
    /// 輸出欄位: ID, 序號, 帳號, 票號, 分行別, 金額, 日期/時間, 退票理由
    /// </summary>
    public class SameDayRetrieveEnquiryDTOout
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
        public string? erd_a2 { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? erd_a1 { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "分行別")]
        public string? erd_a3 { get; set; }
		
        [StringLength(50)]
        //[Required]
        [Display(Name = "金額")]
        public string? erd_n1 { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? erd_time { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "退票理由")]
        public string? Reason { get; set; }
    }
}
