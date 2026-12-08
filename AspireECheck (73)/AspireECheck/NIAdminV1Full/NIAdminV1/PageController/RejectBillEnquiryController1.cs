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
    public class RejectBillEnquiryController1 : NIController //中心經辦_查詢交易_臨櫃退票查詢, 分行主管_查詢交易_臨櫃退票查詢, 分行經辦_查詢交易_臨櫃退票查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillEnquiryController1(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        //1. 票據影像顯示
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_臨櫃退票查詢, 分行主管_查詢交易_臨櫃退票查詢, 分行經辦_查詢交易_臨櫃退票查詢
        /// </summary>
        /// <param name="RejectBillEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 分行別, 帳號, 票號(起/迄), 科目, 金額, 退票理由代號, 退票日期(西元)(起/迄): 分行別, 帳號, 票號(起/迄), 科目, 金額, 退票日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 分行別, 帳號, 票號, 金額, 退票單號, (退票)日期, 退票理由代號, 提示行代號, 提示行名稱, 到期日期, 公司名稱, 負責人
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillEnquiryDTOout1>> SubmitValid([FromBody] RejectBillEnquiryDTOin1 inData)
        public async Task<List<RejectBillEnquiryDTOout1>> BCPQueryRejectBill1([FromBody] RejectBillEnquiryDTOin1 inData)
        {
			/*
			String sql = "select * " +
			             "from zt_dohf4 " +
			             "where delmark not in('1') " + check + account + amount + branch + dateT + " " +
			             "order by clno, ckno";
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillEnquiryDTOout1> outList = new();
			
			
            try
            {
                var query = _context.ZtDohf4s.Where(e => 1 == 1);
				//----------
				string zeroStr1 = "";
				string zeroStr2 = "";


                query = query.Where(e => e.Delmark != "1");
                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                {
                    query = query.Where(e => e.Rbank == inData.BranchID);
                    if (!string.IsNullOrEmpty(inData.Subject)) //科目
                    {
                        if (inData.Subject.Length < 2)
                        {
                            for (int i = 0; i < (7 - inData.Subject.Length); i++)
                                zeroStr1 += "0";
                        }
                        if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                        {
                            if (inData.AccountID.Length < 7)
                            {
                                for (int j = 0; j < (7 - inData.AccountID.Length); j++)
                                    zeroStr2 += "0";
                            }

                            query = query.Where(e => e.Clno == (inData.BranchID + "" + zeroStr1 + "" + inData.Subject + "" + zeroStr2 + "" + inData.AccountID));
                        }
                        else
                            query = query.Where(e => e.Clno.StartsWith(inData.BranchID + "" + zeroStr1 + "" + inData.Subject));
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                        {
                            if (inData.AccountID.Length < 7)
                            {
                                for (int j = 0; j < (7 - inData.AccountID.Length); j++)
                                    zeroStr2 += "0";
                            }

                            query = query.Where(e => e.Clno.StartsWith(inData.BranchID));
                            query = query.Where(e => e.Clno.EndsWith(zeroStr2 + "" + inData.AccountID));
                        }
                        else
                            query = query.Where(e => e.Clno.StartsWith(inData.BranchID));
                    }
                }
                else
                {
                    if (!string.IsNullOrEmpty(inData.Subject)) //科目
                    {
                        if (inData.Subject.Length < 2)
                        {
                            for (int i = 0; i < (7 - inData.Subject.Length); i++)
                                zeroStr1 += "0";
                        }
                        if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                        {
                            if (inData.AccountID.Length < 7)
                            {
                                for (int j = 0; j < (7 - inData.AccountID.Length); j++)
                                    zeroStr2 += "0";
                            }

                            query = query.Where(e => e.Clno.EndsWith(zeroStr1 + "" + inData.Subject + "" + zeroStr2 + "" + inData.AccountID));
                        }
                        else
                            query = query.Where(e => e.Clno.Contains(zeroStr1 + "" + inData.Subject));
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                        {
                            if (inData.AccountID.Length < 7)
                            {
                                for (int j = 0; j < (7 - inData.AccountID.Length); j++)
                                    zeroStr2 += "0";
                            }   
							
                            query = query.Where(e => e.Clno.EndsWith(zeroStr2 + "" + inData.AccountID));
                        }
                    }
                }
                if (!string.IsNullOrEmpty(inData.CheckNoStart)) //票號(起)
                    query = query.Where(e => string.Compare(e.Ckno, inData.CheckNoStart) >= 0);
                if (!string.IsNullOrEmpty(inData.CheckNoEnd)) //票號(迄)
                    query = query.Where(e => string.Compare(e.Ckno, inData.CheckNoEnd) <= 0);
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                if (!string.IsNullOrEmpty(inData.RejectStartDate.ToString())) //退票日期(起)(西元年)
                    query = query.Where(e => string.Compare(e.Rrdt, (Int32.Parse(inData.RejectStartDate.Value.ToString("yyyyMMdd"))-19110000).ToString()) >= 0);
                if (!string.IsNullOrEmpty(inData.RejectEndDate.ToString())) //退票日期(迄)(西元年)
                    query = query.Where(e => string.Compare(e.Rrdt, (Int32.Parse(inData.RejectEndDate.Value.ToString("yyyyMMdd"))-19110000).ToString()) <= 0);
                query = query.OrderBy(e => e.Clno).ThenBy(e => e.Ckno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
					RejectBillEnquiryDTOout1 lg = new()
					{
						Id = trace.Id,
						//----------
						SeqNum = seq, //序號
						//----------
						rbank = trace.Rbank, //分行別
                        clno = trace.Clno, //帳號
                        ckno = trace.Ckno, //票號
                        amt = Convert.ToDouble(trace.Amt).ToString("C"), //金額
                        rno = trace.Rno, //退票單號
                        rrdt = trace.Rrdt, //(退票)日期
                        rres = trace.Rres, //退票理由代號
                        //rres =  trace.Rresnotw, //退票理由
						//-----
                        pbank = trace.Pbank, //提示行代號
                        pbankname = trace.Pbankname, //提示行名稱
                        deadline = trace.Deadline, //到期日期
                        cntname = trace.Cntname, //公司名稱
                        compownername = trace.Compownername, //負責人
					};


					//-- 序號 --
					seq += 1;
					//----------
                    //-- (退票)日期 --
                    if (!string.IsNullOrEmpty(lg.rrdt))
					{
						string rrdtStr = "" + lg.rrdt;


						rrdtStr = (int.Parse(rrdtStr) + 19110000).ToString();

						lg.rrdt = rrdtStr.Substring(0, 4) + "/" + rrdtStr.Substring(4, 2) + "/" + rrdtStr.Substring(6, 2);
					}
					else
						lg.rrdt = "";
                    //-- 到期日期 --
                    if (!string.IsNullOrEmpty(lg.deadline))
					{
						string deadlineStr = "" + lg.deadline;


                        deadlineStr = (int.Parse(deadlineStr) + 19110000).ToString();

						lg.deadline = deadlineStr.Substring(0, 4) + "/" + deadlineStr.Substring(4, 2) + "/" + deadlineStr.Substring(6, 2);
					}
					else
						lg.deadline = "";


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
    /// 報表查詢輸入 - 中心經辦_查詢交易_臨櫃退票查詢, 分行主管_查詢交易_臨櫃退票查詢, 分行經辦_查詢交易_臨櫃退票查詢
    /// 輸入欄位: 分行別, 帳號, 票號(起/迄), 科目, 金額, 退票理由代號, 退票日期(西元)(起/迄)
    /// </summary>
    public class RejectBillEnquiryDTOin1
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
        [Display(Name = "起始票號")]
        public string? CheckNoStart { get; set; }
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "終止票號")]
        public string? CheckNoEnd { get; set; }
		
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "科目")]
        public string? Subject { get; set; }
		
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "金額")]
        public string? Amount { get; set; }
		
        [StringLength(5)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? RejectReasonNo{ get; set; }
        //[Required] //20250208_David
        [Display(Name = "退票起始日期(西元)")]
        public DateTimeOffset? RejectStartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "退票終止日期(西元)")]
        public DateTimeOffset? RejectEndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_臨櫃退票查詢, 分行主管_查詢交易_臨櫃退票查詢, 分行經辦_查詢交易_臨櫃退票查詢
    /// 輸出欄位: ID, 序號, 分行別, 帳號, 票號, 金額, 退票單號, (退票)日期, 退票理由代號, 提示行代號, 提示行名稱, 到期日期, 公司名稱, 負責人
    /// </summary>
    public class RejectBillEnquiryDTOout1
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
        [Display(Name = "分行別")]
        public string? rbank { get; set; }
		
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
        [Display(Name = "退票單號")]
        public string? rno { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票日期")]
        public string? rrdt { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "退票理由代號")]
        public string? rres { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行代號")]
        public string? pbank { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行名稱")]
        public string? pbankname { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "到期日期")]
        public string? deadline { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "公司名稱")]
        public string? cntname { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "負責人")]
        public string? compownername { get; set; }
    }
}
