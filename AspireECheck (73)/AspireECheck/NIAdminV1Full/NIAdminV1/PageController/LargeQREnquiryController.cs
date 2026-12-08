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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class LargeQREnquiryController : NIController // 報表查詢輸入 - 中心主管_查詢交易_大額查詢, 中心經辦_查詢交易_大額查詢, 分行主管_查詢交易_大額查詢, 分行經辦_查詢交易_大額查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public LargeQREnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 報表查詢 - 大額查詢
        /// </summary>
        /// <param name="LargeQREnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 分行別, 帳號, 科目, 種類, 金額, 提回日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 帳號, 票號, 分行別, 紮號, 金額, 日期/時間
        /// </remarks>
        [HttpPut]
        //public async Task<List<LargeQREnquiryDTOout>> SubmitValid([FromBody] LargeQREnquiryDTOin inData)
        public async Task<List<LargeQREnquiryDTOout>> BCPQueryLsrgeQR([FromBody] LargeQREnquiryDTOin inData)
        {
			/*
			String sql = "select erd_dn, erd_a1, erd_a2, erd_a3, erd_n1, erd_n3, erd_file, erd_time, erd_n2, erd_a5 " +
			             "from erd as a "
			             + strSelect + " " +
						 "order by erd_a5, erd_a2, erd_a1";
			或
			String sql = "select erd_dn, erd_a1, erd_a2, erd_a3, erd_n1, erd_n3, erd_file, erd_time, erd_n2, erd_a5 " +
			             "from bkerd as a "
			             + strSelect + " " +
						 "order by erd_a5, erd_a2, erd_a1";
			 */
            //----------//----------//----------//----------//----------//
			List<LargeQREnquiryDTOout> outList = new();
			
			
            try
            {
                var query1 = _context.Erds.Where(e => 1 == 1);
                var query2 = _context.Bkerds.Where(e => 1 == 1);
                //----------
                DateTimeOffset? dtNow = DateTimeOffset.Now;
                //----------
                bool flag1 = false;
                bool flag2 = false;
                bool flag3 = false;


                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                {
                    query1 = query1.Where(e => e.ErdA3 == inData.BranchID);
                    query2 = query2.Where(e => e.ErdA3 == inData.BranchID);
                    //----------
                    flag1 = true;
                }
                if (!string.IsNullOrEmpty(inData.Subject)) //科目
                {
                    //if (inData.Subject.IndexOf("20") == -1)
                    //{
                        query1 = query1.Where(e => e.ErdA2.Substring(3, inData.Subject.Length) == inData.Subject);
                        query2 = query2.Where(e => e.ErdA2.Substring(3, inData.Subject.Length) == inData.Subject);
                    //}
                    //----------
                    flag2 = true;
                }
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    flag3 = true;
                if (!string.IsNullOrEmpty(inData.Type)) //種類
                {
                    if (inData.Type == "2") //已退票票據
                    {
                        query1 = query1.Where(e => e.ErdN5.ToString() == "2");
                        query2 = query2.Where(e => e.ErdN5.ToString() == "2");
                    }
                    else if (inData.Type == "3") //場外退票票據
                    {
                        query1 = query1.Where(e => e.ErdN5.ToString() == "3");
                        query2 = query2.Where(e => e.ErdN5.ToString() == "3");
                    }
                }
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                {
                    query1 = query1.Where(e => e.ErdN1 >= Convert.ToDecimal(inData.Amount));
                    query2 = query2.Where(e => e.ErdN1 >= Convert.ToDecimal(inData.Amount));
                }
                if (!string.IsNullOrEmpty(inData.RetrieveStartDate?.ToString())) //提回起始日期(西元年)
                {
                    if (dtNow.Value.ToString("yyyyMMdd") == inData.RetrieveStartDate.Value.ToString("yyyyMMdd"))
                    {
                        //query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveStartDate.Value.ToString("yyyyMMdd")) >= 0);
                    }
                    else
                        query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveStartDate.Value.ToString("yyyyMMdd")) >= 0);
                    query2 = query2.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveStartDate.Value.ToString("yyyyMMdd")) >= 0);
                }
                if (!string.IsNullOrEmpty(inData.RetrieveEndDate?.ToString())) //提回終止日期(西元年)
                {
                    if (dtNow.Value.ToString("yyyyMMdd") == inData.RetrieveStartDate.Value.ToString("yyyyMMdd"))
                    {
                        //query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveEndDate.Value.ToString("yyyyMMdd")) <= 0);
                    }
                    else
                        query1 = query1.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveEndDate.Value.ToString("yyyyMMdd")) <= 0);
                    query2 = query2.Where(e => string.Compare(e.ErdA5.Substring(0, 8), inData.RetrieveEndDate.Value.ToString("yyyyMMdd")) <= 0);
                }
                if (flag1)
                {
                    if (flag2)
                    {
                        if (flag3)
                        {
                            if (inData.AccountID.Length < 6)
                            {
                                string zeroStr = "";


                                for (int i = 0; i < (6 - inData.AccountID.Length); i++)
                                    zeroStr += "0";

                                query1 = query1.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + zeroStr + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + zeroStr + "" + inData.AccountID));
                            }
                            else if (inData.AccountID.Length == 6)
                            {
                                query1 = query1.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2 == (inData.BranchID + "" + inData.Subject + "" + inData.AccountID));
                            }
                        }
                        else
                        {
                            query1 = query1.Where(e => e.ErdA3.StartsWith(inData.BranchID + "" + inData.Subject));
                            query2 = query2.Where(e => e.ErdA3.StartsWith(inData.BranchID + "" + inData.Subject));
                        }
                    }
                    else
                    {
						query1 = query1.Where(e => e.ErdA2.StartsWith(inData.BranchID));
						query2 = query2.Where(e => e.ErdA2.StartsWith(inData.BranchID));
                        if (flag3)
                        {
                            if (inData.AccountID.Length < 6)
                            {
                                string zeroStr = "";


                                for (int i = 0; i < (6 - inData.AccountID.Length); i++)
                                    zeroStr += "0";

                                query1 = query1.Where(e => e.ErdA2.EndsWith(zeroStr + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2.EndsWith(zeroStr + "" + inData.AccountID));
                            }
                        }
                    }
                }
                else
                {
                    if (flag2)
                    {
                        if (flag3)
                        {
                            if (inData.AccountID.Length < 6)
                            {
                                string zeroStr = "";


                                for (int i = 0; i < (6 - inData.AccountID.Length); i++)
                                    zeroStr += "0";

                                query1 = query1.Where(e => e.ErdA2.EndsWith(inData.Subject + "" + zeroStr + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2.EndsWith(inData.Subject + "" + zeroStr + "" + inData.AccountID));
                            }
                            else if (inData.AccountID.Length == 6)
                            {
                                query1 = query1.Where(e => e.ErdA2.EndsWith(inData.Subject + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2.EndsWith(inData.Subject + "" + inData.AccountID));
                            }
                        }
                        else
                        {
                            query1 = query1.Where(e => e.ErdA2.Contains(inData.Subject));
                            query2 = query2.Where(e => e.ErdA2.Contains(inData.Subject));
                        }
                    }
                    else
                    {
                        if (flag3)
                        {
                            if (inData.AccountID.Length < 6)
                            {
                                string zeroStr = "";


                                for (int i = 0; i < (6 - inData.AccountID.Length); i++)
                                    zeroStr += "0";

                                query1 = query1.Where(e => e.ErdA2.EndsWith(zeroStr + "" + inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2.EndsWith(zeroStr + "" + inData.AccountID));
                            }
                            else if (inData.AccountID.Length == 6)
                            {
                                query1 = query1.Where(e => e.ErdA2.EndsWith(inData.AccountID));
                                query2 = query2.Where(e => e.ErdA2.EndsWith(inData.AccountID));
                            }
                        }
                    }
                }
                query1 = query1.OrderBy(e => e.ErdA5).ThenBy(e => e.ErdA2).ThenBy(e => e.ErdA1);
                query2 = query2.OrderBy(e => e.ErdA5).ThenBy(e => e.ErdA2).ThenBy(e => e.ErdA1);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                //if (!string.IsNullOrEmpty(inData.RetrieveStartDate.ToString())) //提回起始日期(西元年)
                {
                    if (inData.RetrieveStartDate == null || dtNow.Value.ToString("yyyyMMdd") == inData.RetrieveStartDate.Value.ToString("yyyyMMdd"))
                    {
                        foreach (var trace1 in list1)
                        {
					        LargeQREnquiryDTOout lg = new()
					        {
						        Id = trace1.Id,
						        //----------
						        SeqNum = seq, //序號
						        //----------
                                erd_a2 = trace1.ErdA2, //帳號
                                erd_a1 = trace1.ErdA1, //票號
						        erd_a3 = trace1.ErdA3, //分行別
                                erd_a5 = trace1.ErdA5, //紮號
                                erd_n1 = trace1.ErdN1.ToString(), //金額
                                erd_time = trace1.ErdTime, //日期/時間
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
                    else
                    {
                        foreach (var trace2 in list2)
                        {
                            LargeQREnquiryDTOout lg = new()
                            {
                                Id = trace2.Id,
                                //----------
                                SeqNum = seq, //序號
                                //----------
                                erd_a2 = trace2.ErdA2, //帳號
                                erd_a1 = trace2.ErdA1, //票號
                                erd_a3 = trace2.ErdA3, //分行別
                                erd_a5 = trace2.ErdA5, //紮號
                                erd_n1 = trace2.ErdN1.ToString(), //金額
                                erd_time = trace2.ErdTime, //日期/時間
                            };


                            //-- 序號 --
                            seq += 1;
                            //----------
                            //-- 金額 --
                            if (string.IsNullOrEmpty(trace2.ErdN2.ToString()))
                            {
                                if (trace2.ErdN2.ToString() != "0")
                                    lg.erd_n1 += "" + "(更正金額:" + trace2.ErdN2.ToString() + ")";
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
    /// 報表查詢輸入 - 中心主管_查詢交易_大額查詢, 中心經辦_查詢交易_大額查詢, 分行主管_查詢交易_大額查詢, 分行經辦_查詢交易_大額查詢
    /// 輸入欄位: 分行別, 帳號, 科目, 種類, 金額, 提回日期(西元)(起/迄)
    /// </summary>
    public class LargeQREnquiryDTOin 
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? BranchID { get; set; }
		
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "科目")]
        public string? Subject { get; set; }
		
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "種類")]
        public string? Type { get; set; } //"2": 已退票票據, "3": 場外退票票據
		
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "金額")]
        public string? Amount { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "提回起始日期(西元)")]
        public DateTimeOffset? RetrieveStartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "提回終止日期(西元)")]
        public DateTimeOffset? RetrieveEndDate { get; set; }
    }

    /// <summary>
    /// 報表查詢輸出 - 中心主管_查詢交易_大額查詢, 中心經辦_查詢交易_大額查詢, 分行主管_查詢交易_大額查詢, 分行經辦_查詢交易_大額查詢
    /// <summary>
    /// 輸出欄位: ID, 序號, 帳號, 票號, 分行別, 紮號, 金額, 日期/時間
    /// </summary>
    public class LargeQREnquiryDTOout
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
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "紮號")]
        public string? erd_a5 { get; set; }
		
        [StringLength(50)]
        //[Required]
        [Display(Name = "金額")]
        public string? erd_n1 { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? erd_time { get; set; }
    }
}
