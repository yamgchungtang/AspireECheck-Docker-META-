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
    public class RetrieveBillEnquiryController : NIController //分行主管_日常作業_提回票據查詢, 分行經辦_日常作業_提回票據查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RetrieveBillEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 分行主管_查詢交易_提回票據查詢, 分行經辦_查詢交易_提回票據查詢
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 分行別
		/// 輸出欄位: ID, 序號,交易序號 , 分行代號, 帳號, 票號, 金額, 餘額, 透支限額, 未扣款代號, 扣款狀態, 交易日, 科目別, 性質別, 有問題票號記號, 事業群記號, 語音通知註記, 事業備付註記, 關係戶帳號, 電話號碼, 提出行代碼, 身分證字號/統一編號, 客戶狀態, 備註
        /// </remarks>
        [HttpPut]
        //public async Task<List<RetrieveBillEnquiryDTOout>> SubmitValid(string BranchID)
        public async Task<List<RetrieveBillEnquiryDTOout>> BCPQuerRetrieveBill(string? BranchID)
        {
			/*
			String sql = "select seqno,mrdf_bill_no,mrdf_acc_id_no,mrdf_txn_amt,mrdf_non_tr_code,mrdf_txn_date,mrdf_acc_code,mrdf_bill_no_mark,mrdf_bal,mrdf_od_limit,mrdf_de_rec_no,mrdf_rel_ac_no,mrdf_tel_no,mrdf_send_bank,mrdf_chn_id_code,mrdf_cust_status,mrdf_echk_memo,mrdf_bu,mrdf_voi_flag,mrdf_bkpay_flag,mrdf_char_code " +
			             "from mrdf " +
						 "where seqno = '"+ seqno + "'";        
			 */
            //----------//----------//----------//----------//----------//
			List<RetrieveBillEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.Mrdfs.Where(e => 1 == 1);


                if (!string.IsNullOrEmpty(BranchID)) //分行別
                    query = query.Where(e => e.MrdfAccIdNo.Substring(0,3) == BranchID);
                query = query.OrderBy(e => e.MrdfBillNo).ThenBy(e => e.MrdfAccIdNo).ThenBy(e => e.Seqno).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
					RetrieveBillEnquiryDTOout lg = new()
					{
						Id = trace.Id,
						//----------
						SeqNum = seq, //序號
						//----------
                        seqno = trace.Seqno, //交易序號
                        mrdf_bank_id_no = trace.MrdfAccIdNo.Substring(0, 3), //分行代號
                        mrdf_acc_id_no = trace.MrdfAccIdNo, //帳號
                        mrdf_rel_ac_no = trace.MrdfRelAcNo, //關係戶帳號
                        mrdf_bill_no = trace.MrdfBillNo, //票號
                        mrdf_txn_amt = Convert.ToDecimal(trace.MrdfTxnAmt), //金額
                        mrdf_bal = Convert.ToDecimal(trace.MrdfBal), //餘額
                        mrdf_od_limit = Convert.ToDecimal(trace.MrdfOdLimit), //透支限額
                        mrdf_non_tr_code = trace.MrdfNonTrCode, //未扣款代號(00:中心扣款, 其他:未扣款)
                        mrdf_cust_status = trace.MrdfCustStatus, //客戶狀態
                        //mrdf_txn_date = trace.MrdfTxnDate, //交易日
                        mrdf_acc_code = trace.MrdfAccCode, //科目別
                        mrdf_char_code = trace.MrdfCharCode, //性質別
                        mrdf_bill_no_mark = trace.MrdfBillNoMark, //有問題票號記號
                        mrdf_bu = trace.MrdfBu, //事業群記號
                        mrdf_voi_flag = trace.MrdfVoiFlag, //語音通知註記
                        mrdf_bkpay_flag = trace.MrdfBkpayFlag, //事業備付註記
                        mrdf_send_bank = trace.MrdfSendBank, //提出行代碼
                        mrdf_chn_id_code = trace.MrdfChnIdCode, //身分證字號/統一編號
                        mrdf_tel_no = trace.MrdfTelNo, //電話號碼
                        mrdf_echk_memo = trace.MrdfEchkMemo, //備註
                    };


					//-- 序號 --
					seq += 1;
                    //----------
                    //-- 扣款狀態 --
		            if (!string.IsNullOrEmpty(trace.MrdfNonTrCode))
		            {
			            if (trace.MrdfNonTrCode == "00")
                            lg.mrdf_tr_status = "成功";
			            else
                            lg.mrdf_tr_status = "失敗";
		            }
                    else
                        lg.mrdf_tr_status = "失敗";
                    //-- 交易日 --
                    if (!string.IsNullOrEmpty(trace.MrdfTxnDate))
                    {
                        string MrdfTxnDateStr = "" + trace.MrdfTxnDate;


                        MrdfTxnDateStr = (int.Parse(MrdfTxnDateStr) + 19110000).ToString(); //轉西元年

                        lg.mrdf_txn_date = MrdfTxnDateStr.Substring(0, 4) + "/" + MrdfTxnDateStr.Substring(4, 2) + "/" + MrdfTxnDateStr.Substring(6, 2);
                    }
                    else
                        lg.mrdf_txn_date = "";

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
    /// 報表查詢輸出 - 分行主管_查詢交易_提回票據查詢, 分行經辦_查詢交易_提回票據查詢
    /// 輸出欄位: ID, 序號,交易序號 , 分行代號, 帳號, 票號, 金額, 餘額, 透支限額, 未扣款代號, 扣款狀態, 交易日, 科目別, 性質別, 有問題票號記號, 事業群記號, 語音通知註記, 事業備付註記, 關係戶帳號, 電話號碼, 提出行代碼, 身分證字號/統一編號, 客戶狀態, 備註
    /// </summary>
    public class RetrieveBillEnquiryDTOout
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
        [Display(Name = "交易序號")]
        public int seqno { get; set; } = 0;

        [StringLength(256)]
        //[Required]
        [Display(Name = "分行代號")]
        public string? mrdf_bank_id_no { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "帳號")]
        public string? mrdf_acc_id_no { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "關係戶帳號")]
        public string? mrdf_rel_ac_no { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? mrdf_bill_no { get; set; }
		
        //[Required]
        [Display(Name = "金額")]
        public decimal? mrdf_txn_amt { get; set; }
        //[Required]
        [Display(Name = "餘額")]
        public decimal? mrdf_bal { get; set; }
        //[Required]
        [Display(Name = "透支限額")]
        public decimal? mrdf_od_limit { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "未扣款代號")] //00:中心扣款, 其他:未扣款
        public string? mrdf_non_tr_code { get; set; }
        [StringLength(5)]
        //[Required]
        [Display(Name = "扣款狀態")]
        public string? mrdf_tr_status { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "客戶狀態")]
        public string? mrdf_cust_status { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "交易日")]
        public string? mrdf_txn_date { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "科目別")]
        public string? mrdf_acc_code { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "性質別")]
        public string? mrdf_char_code { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "有問題票號記號")]
        public string? mrdf_bill_no_mark { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "事業群記號")]
        public string? mrdf_bu { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "語音通知註記")]
        public string? mrdf_voi_flag { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "事業備付註記")]
        public string? mrdf_bkpay_flag { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "提出行代碼")]
        public string? mrdf_send_bank { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "身分證字號/統一編號")]
        public string? mrdf_chn_id_code { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "電話號碼")]
        public string? mrdf_tel_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "備註")]
        public string? mrdf_echk_memo { get; set; }
    }
}
