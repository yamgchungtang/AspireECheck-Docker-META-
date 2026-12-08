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
    public class SealBatchApproveController2 : NIController //中心經辦_票據審核_印鑑整批核可
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public SealBatchApproveController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_票據審核_印鑑整批核可
        /// </summary>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 帳號(起/迄), 金額(起/迄), 掃描序號(起/迄)
        /// </remarks>
        [Trace]
		[HttpPut]
        public async Task<List<SealBatchApprove2DTOout>> SealBatchApprove2([FromBody] SealBatchApprove2DTOin inData,string userId)
        {
            /*
			String sql = "select a.erd_dn, a.erd_time " +
			             "from erd as a " +
			                  "join ldap as b on a.erd_dn = b.erd_dn " +
			             "where b.vm_dn like '%dc=Seal1,%' and a.erd_n1 between " + amount + " and " + amount2 + sc1 + sc2 + sac1;
			 */
            //----------//----------//----------//----------//----------//
            List<SealBatchApprove2DTOout> outList = new();
            //----------
            DateTimeOffset dtNow = DateTime.Now;
            //----------
            bool flag1_1 = false;
            bool flag1_2 = false;
            bool flag2_1 = false;
            bool flag2_2 = false;
            bool flag3_1 = false;
            bool flag3_2 = false;
			
			
			try
			{
				if (!string.IsNullOrEmpty(inData.AccountIDStart)) //帳號(起)
                    flag1_1 = true;
				if (!string.IsNullOrEmpty(inData.AccountIDEnd)) //帳號(迄)
                    flag1_2 = true;
				if (!string.IsNullOrEmpty(inData.AmountStart)) //金額(起)
                    flag2_1 = true;
				if (!string.IsNullOrEmpty(inData.AmountEnd)) //金額(迄)
                    flag2_2 = true;
				if (!string.IsNullOrEmpty(inData.TIONoStart)) //掃描序號(起)
                    flag3_1 = true;
				if (!string.IsNullOrEmpty(inData.TIONoEnd)) //掃描序號(迄)
                    flag3_2 = true;
				//----------//----------//----------//----------//----------//
				var query1 = _context.Erds.Where(e => 1 == 1);
				var query2 = _context.Ldaps.Where(e => 1 == 1);
				
				
				query2 = query2.Where(e => e.VmDn.Contains("dc=Seal1,"));
				if (flag1_1)
				{
					if (flag1_2)
					{
						if (string.Compare(inData.AccountIDStart, inData.AccountIDEnd) >= 0)
						{
							query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDStart) >= 0); //帳號(起)
							query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDEnd) <= 0); //帳號(迄)
						}
						else
						{
							query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDEnd) >= 0); //帳號(迄)
							query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDStart) <= 0); //帳號(起)
						}
					}
					else
						query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDStart) >= 0); //帳號(起)
				}
				else
				{
					if (flag1_2)
						query1 = query1.Where(e => string.Compare(e.ErdA2, inData.AccountIDEnd) <= 0); //帳號(迄)
				}
				if (flag2_1)
				{
					if (flag2_2)
					{
						if (Convert.ToDouble(inData.AmountStart.ToString()) >= Convert.ToDouble(inData.AmountEnd.ToString()))
						{
							query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) >= Convert.ToDouble(inData.AmountStart.ToString())); //金額(起)
							query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) <= Convert.ToDouble(inData.AmountEnd.ToString())); //金額(迄)
						}
						else
						{
							query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) >= Convert.ToDouble(inData.AmountEnd.ToString())); //金額(迄)
							query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) <= Convert.ToDouble(inData.AmountStart.ToString())); //金額(起)
						}
					}
					else
						query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) >= Convert.ToDouble(inData.AmountStart.ToString())); //金額(起)
				}
				else
				{
					if (flag2_2)
						query1 = query1.Where(e => Convert.ToDouble(e.ErdN1.ToString()) <= Convert.ToDouble(inData.AmountEnd.ToString())); //金額(迄)
				}
				if (flag3_1)
				{
					if (flag3_2)
					{
						if (string.Compare(inData.TIONoStart, inData.AccountIDEnd) >= 0)
						{
							query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoStart) >= 0); //掃描序號(起)
							query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoEnd) <= 0); //掃描序號(迄)
						}
						else
						{
							query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoEnd) >= 0); //掃描序號(迄)
							query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoStart) <= 0); //掃描序號(起)
						}
					}
					else
						query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoStart) >= 0); //掃描序號(起)
				}
				else
				{
					if (flag3_2)
						query1 = query1.Where(e => string.Compare(e.ErdA5, inData.TIONoEnd) <= 0); //掃描序號(迄)
				}
				query1 = query1.OrderBy(e => e.Id);
				query2 = query2.OrderBy(e => e.Id);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
				//----------
				Random r = new Random(); // 宣告一個 Random 物件
				//-----
				int sr = 100;
				//----------
				int counter1 = 0; //合計應變更數量
				int counter2 = 0; //隨機取樣後變更數量
				
				
				foreach (var trace1 in list1)
				{
					bool flag = false;
					
					
					foreach (var trace2 in list2)
					{
						if (trace1.ErdDn == trace1.ErdDn)
						{
							flag = true;
							
							break;
						}
					}
					
					if (flag)
					{
						int nr = r.Next(99); // 從 0 到 99 隨機取一數
						
						
						if (nr <= sr)
						{
							counter1 += 1;
							counter2 += 1;
							//----------//----------//----------//----------//----------//
							/*
							 String log1 = "insert into smslogtest (niprogramdn, nidate, niusername, niremarks1, niremarks2, niremarks3, niremarks4, niremarks5, nicheck) " +
										   "values ('\"', '" + ctime + "', '\"', 'Checkin Data OK!!', '" + ccn + "', '" + cnusr + "', 'File', '1', 'checkin_open')";
							 String log2 = "insert into smslogtest (niprogramdn, nidate, niusername, niremarks1, niremarks2, niremarks3, niremarks4, niremarks5, nicheck) " +
										   "values ('Seal1', '" + ctime + "', '\"', 'Checkin OK!!', '" + ccn + "', '"+cnusr+"', 'LDAP', 'Basic', 'checkin_open')";
							 */
							//----------//----------//----------//
							string ErdDnStr = "" + trace1.ErdDn;
							string ErdTimeStr = "" + trace1.ErdTime;
							//----------//
							Smslogtest lg1 = new()
							{
								Niprogramdn = "\"",
								Nidate = ErdTimeStr,
								Niusername = "\"",
								Niremarks1 = "Checkin Data OK!!",
								Niremarks2 = ErdDnStr,
								Niremarks3 = userId,
								Niremarks4 = "File",
								Niremarks5 = "1",
								Nicheck = "checkin_open",
							};


							_context.Smslogtests.Add(lg1);

							await _context.SaveChangesAsync();
							//----------//----------//
							Smslogtest lg2 = new()
							{
								Niprogramdn = "Seal1",
								Nidate = ErdTimeStr,
								Niusername = "\"",
								Niremarks1 = "Checkin OK!!",
								Niremarks2 = ErdDnStr,
								Niremarks3 = userId,
								Niremarks4 = "LDAP",
								Niremarks5 = "Basic",
								Nicheck = "checkin_open",
							};


							_context.Smslogtests.Add(lg2);

							await _context.SaveChangesAsync();
						}
						else
						{
							counter1 += 1;
							//counter2 += 1;
						}
					}
				}
				
				if (counter2 > 0)
				{
					SealBatchApprove2DTOout lg = new()
					{
						SeqNum = 1, //序號
						//----------
						ResultCode = "1", //執行結果代碼
						ResultMessage = "失敗!", //執行結果訊息
					};


					outList.Add(lg);
				}
				else
                {
					SealBatchApprove2DTOout lg = new()
					{
						SeqNum = 1, //序號
						//----------
						ResultCode = "0", //執行結果代碼
						ResultMessage = "成功!合計數量 " + counter1 + " 筆, 取樣變更 " + counter2 + " 筆 ...", //執行結果訊息
					};


					outList.Add(lg);
                }
            }
			catch (DbUpdateConcurrencyException)
            {
                SealBatchApprove2DTOout lg = new()
                {
                    SeqNum = 1, //序號
                    //----------
                    ResultCode = "1", //執行結果代碼
                    ResultMessage = "失敗!程序異常 ...", //執行結果訊息
                };


                outList.Add(lg);
            }


            return outList;
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 中心經辦_票據審核_印鑑整批核可
    /// 輸入欄位: 帳號(起/迄), 金額(起/迄), 掃描序號(起/迄)
    /// </summary>
    public class SealBatchApprove2DTOin
    {
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號(起)")]
        public string? AccountIDStart { get; set; }
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號(迄)")]
        public string? AccountIDEnd { get; set; }
		
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "金額(起)")]
        public string? AmountStart { get; set; }
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "金額(迄)")]
        public string? AmountEnd { get; set; }
		
        [StringLength(15)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "掃描序號(起)")]
        public string? TIONoStart { get; set; }
        [StringLength(15)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "掃描序號(迄)")]
        public string? TIONoEnd { get; set; }
    }

    public class SealBatchApprove2DTOout
    {
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(5)]
        //[Required]
        [Display(Name = "執行結果代碼")]
        public string? ResultCode { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "執行結果訊息")]
        public string? ResultMessage { get; set; }
    }
}
