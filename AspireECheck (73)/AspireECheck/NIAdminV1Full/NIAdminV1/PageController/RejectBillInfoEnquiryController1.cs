using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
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
    public class RejectBillInfoEnquiryController1 : NIController //中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據)
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RejectBillInfoEnquiryController1(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 掃瞄序號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout11>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout11>> BCPQueryRejectBillInfo11([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        {
			/*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohf " +
			             "where nmark='Y' " + check + account + amount + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
			List<RejectBillInfoEnquiryDTOout11> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfs.Where(e => 1 == 1);


                query = query.Where(e => e.Nmark == "Y");
                if ((inData != null) && !string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if ((inData != null) && !string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if ((inData != null) && !string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOout11 lg = new()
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
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 票號(7碼), 帳號(11碼), 金額; 前一營業日
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由, 單號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout12>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout12>> BCPQueryRejectBillInfo12([FromBody] RejectBillInfoEnquiryDTOin1 inData, String dateStr)
        {
            /*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohfbk " +
			             "where nmark='N' and jkid like '" + date2 + "%' " + check + account + amount + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOout12> outList = new();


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
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOout12 lg = new()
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
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由, 單號, 提示行, 註銷
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout13>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout13>> BCPQueryRejectBillInfo13([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        {
            /*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohf4 " +
			             "where rrdt = '" + dt1 + "' " + check + account + amount + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOout13> outList = new();
            //----------
            DateTimeOffset dtNow = DateTime.Now;


            try
            {
                var query = _context.ZtDohf4s.Where(e => 1 == 1);


                query = query.Where(e => e.Rrdt == (Int32.Parse(dtNow.ToString("yyyyMMdd"))-19110000).ToString());
                if (!string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOout13 lg = new()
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
                        delmark = trace.Delmark, //註銷
                    };
					
					
					//-- 序號 --
                    seq += 1;
                    //----------
                    //-- 註銷 --
                    if (!string.IsNullOrEmpty(lg.delmark))
                    {
                        if (lg.delmark == "1")
                            lg.delmark = "註銷";
                        else
                            lg.delmark = "";
                    }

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
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票)
        /// 報表查詢 - 退票資料查詢(當日退票票據/外埠票據 查詢) - 當日場外退票列表
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
		/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout14>> SubmitValid([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        public async Task<List<RejectBillInfoEnquiryDTOout14>> BCPQueryRejectBillInfo14([FromBody] RejectBillInfoEnquiryDTOin1 inData)
        {
            /*
			String sql = "select rbank, pbank, clno, ckno, amt, rno, jkid, pclno, delmark, rres, branch_done, filler2 " +
			             "from zt_dohf " +
			             "where nmark='N' " + check + account + amount + " " +
			             "order by rbank, clno, rno";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOout14> outList = new();
			
			
            try
            {
                var query = _context.ZtDohfs.Where(e => 1 == 1);


                query = query.Where(e => e.Nmark == "N");
                if (!string.IsNullOrEmpty(inData.CheckNo)) //票號
                    query = query.Where(e => e.Ckno == inData.CheckNo);
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Clno == inData.AccountID);
                if (!string.IsNullOrEmpty(inData.Amount)) //金額
                    query = query.Where(e => e.Amt == inData.Amount);
                query = query.OrderBy(e => e.Rbank).ThenBy(e => e.Clno).ThenBy(e => e.Rno).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOout14 lg = new()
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
                    //----------
                    //-- 註銷 --
                    if (!string.IsNullOrEmpty(trace.Delmark))
                    {
                        if (trace.Delmark == "1")
                            lg.rres = "[註銷]";
                    }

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
        /// 報表查詢 - 退票資料查詢(當日退票票據/外埠票據 查詢) - 備付票據／外埠票據 列表
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 無
		/// 輸出欄位: ID, 序號, 帳號, 票號, 分行, 金額, 票種
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout15>> SubmitValid()
        public async Task<List<RejectBillInfoEnquiryDTOout15>> BCPQueryRejectBillInfo15()
        {
            /*
			String sql = "select erd_a1, erd_a2, erd_a3, erd_n1, erd_n2 " +
			             "from erd " +
			             "where erd_a9 = '0A0V0004'";
             */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOout15> outList = new();
			
			
            try
            {
                var query = _context.Erds.Where(e => 1 == 1);


                query = query.Where(e => e.ErdA9 == "0A0V0004");
                query = query.OrderBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    RejectBillInfoEnquiryDTOout15 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        erd_a2 = trace.ErdA2, //帳號
                        erd_a1 = trace.ErdA1, //票號
                        erd_a3 = trace.ErdA3, //分行
                        erd_n1 = Convert.ToDouble(trace.ErdN1).ToString("C"), //金額
                        BillType = "", //票種
                    };
					
					
					//-- 序號 --
                    seq += 1;
                    //----------
                    //-- 金額 --
                    if (!string.IsNullOrEmpty(trace.ErdN2.ToString()))
                    {
                        if (trace.ErdN2 > 0)
                            lg.erd_n1 = "" + Convert.ToDouble(trace.ErdN2).ToString("C");
                    }
                    //-- 票種 --
                    if (!string.IsNullOrEmpty(lg.erd_a2))
                    {
                        if (lg.erd_a2.Substring(3,6) == "888888")
                            lg.BillType = "外埠票據";
                        else
                            lg.BillType = "備付票據";
                    }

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
        /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據)
        /// </summary>
        /// <param name="RejectBillInfoEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 無
        /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 提示行
        /// </remarks>
        [HttpPut]
        //public async Task<List<RejectBillInfoEnquiryDTOout16>> SubmitValid()
        public async Task<List<RejectBillInfoEnquiryDTOout16>> BCPQueryRejectBillInfo16()
        {
            /*
			String sql = "select TOP 1 * " +
                         "from mrdf2";
			 */
            //----------//----------//----------//----------//----------//
            List<RejectBillInfoEnquiryDTOout16> outList = new();
			
			
            try
            {
                var query1 = _context.Mrdf2s.Where(e => 1 == 1);
                var query1_1 = _context.Brhstatuses.Where(e => (e.Workstatus == "1"));
                //-----
                var list1 = await query1.ToListAsync();
                var list1_1 = await query1_1.ToListAsync();
                //----------
                int seq = 1;


                if (list1.Count > 0)
                {
                    /*
                    String sql = "select mrdf_acc_id_no, mrdf_bill_no, mrdf_txn_amt , mrdf_send_bank " +
                                 "from mrdf2 " +
                                 "where  substring(mrdf_acc_id_no, 1, 3) in (select brhbankid " +
                                                                            "from brhstatus " +
                                                                            "where workstatus = '1')  " +
                                   "and substring(mrdf_acc_id_no, 1, 3) = substring(mrdf_send_bank, 4, 6)  " +
                                   "and mrdf_non_tr_code = '01'";
                     */
                    //----------//----------//----------//----------//----------//
                    //var query2 = _context.Mrdf2s.Where(e => 1 == 1);
                    var query2 = query1;


                    query2 = query2.Where(e => (e.MrdfNonTrCode == "01") && (e.MrdfAccIdNo.Substring(0,3) == e.MrdfSendBank.Substring(3, 6)));
                    query2 = query2.OrderBy(e => e.Id);
                    //----------
                    var list2 = await query2.ToListAsync();


                    foreach (var trace2 in list2)
                    {
                        foreach (var trace1_1 in list1_1)
                        {
                            if (trace2.MrdfAccIdNo.Substring(0, 3) == trace1_1.Brhbankid)
                            {
                                RejectBillInfoEnquiryDTOout16 lg = new()
                                {
                                    Id = trace2.Id,
                                    //----------
                                    SeqNum = seq, //序號
                                    //----------
                                    mrdf_acc_id_no = trace2.MrdfAccIdNo, //帳號
                                    mrdf_bill_no = trace2.MrdfBillNo, //票號
                                    mrdf_txn_amt = Convert.ToDouble(trace2.MrdfTxnAmt).ToString("C"), //金額
                                    mrdf_send_bank = trace2.MrdfSendBank, //提示行
                                };


                                outList.Add(lg);

                                break;
                            }
                        }
                    }
                }
                else
                {
                    /*
                    String sql = "select mrdf_acc_id_no, mrdf_bill_no, mrdf_txn_amt , mrdf_send_bank " +
                                 "from mrdf " +
                                 "where  substring(mrdf_acc_id_no, 1, 3) in (select brhbankid " +
                                                                            "from brhstatus " +
                                                                            "where workstatus = '1')  " +
                                   "and substring(mrdf_acc_id_no, 1, 3) = substring(mrdf_send_bank, 4, 6)  " +
                                   "and mrdf_non_tr_code = '01'";
                     */
                    //----------//----------//----------//----------//----------//
                    var query2 = _context.Mrdfs.Where(e => 1 == 1);


                    query2 = query2.Where(e => (e.MrdfNonTrCode == "01") && (e.MrdfAccIdNo.Substring(0, 3) == e.MrdfSendBank.Substring(3, 6)));
                    //----------
                    var list2 = await query2.ToListAsync();


                    foreach (var trace2 in list2)
                    {
                        foreach (var trace1_1 in list1_1)
                        {
                            if (trace2.MrdfAccIdNo.Substring(0, 3) == trace1_1.Brhbankid)
                            {
                                RejectBillInfoEnquiryDTOout16 lg = new()
                                {
                                    Id = trace2.Id,
                                    //----------
                                    SeqNum = seq, //序號
                                    //----------
                                    mrdf_acc_id_no = trace2.MrdfAccIdNo, //帳號
                                    mrdf_bill_no = trace2.MrdfBillNo, //票號
                                    mrdf_txn_amt = Convert.ToDouble(trace2.MrdfTxnAmt).ToString("C"), //金額
                                    mrdf_send_bank = trace2.MrdfSendBank, //提示行
                                };


                                outList.Add(lg);

                                break;
                            }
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
        //----------//----------//----------//----------//
        /// <summary>
        /// 最近一次營業的日期
        /// </summary>
        /// <returns></returns>
        /// <remarks>最近一次營業的日期</remarks>
        [HttpGet]
        public async Task<string?> LastBusinessDay()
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
    /// 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據)
	/// 輸入欄位: 票號(7碼), 帳號(11碼), 金額
    /// </summary>
    public class RejectBillInfoEnquiryDTOin1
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
    }

    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回退票)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由代號, 單號, 掃瞄序號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOout11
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
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 前日場外退票)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由, 單號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOout12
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
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日臨櫃退票)
    /// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由, 單號, 提示行, 註銷
    /// </summary>
    public class RejectBillInfoEnquiryDTOout13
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

        [StringLength(256)]
        //[Required]
        [Display(Name = "註銷")]
        public string? delmark { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 當日場外退票)
	/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 退票理由, 單號, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOout14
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
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 備付票據／外埠票據)
	/// 輸出欄位: ID, 序號, 帳號, 票號, 分行, 金額, 票種
    /// </summary>
    public class RejectBillInfoEnquiryDTOout15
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
        [Display(Name = "分行")]
        public string? erd_a3 { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? erd_n1 { get; set; }

        [StringLength(5)]
        //[Required]
        [Display(Name = "票種")]
        public string? BillType { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據), 分行主管_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據), 分行經辦_查詢交易_退票資料查詢(當日退票票據/外埠票據 - 提回外埠票據)
	/// 輸出欄位: ID, 序號, 帳號, 票號, 金額, 提示行
    /// </summary>
    public class RejectBillInfoEnquiryDTOout16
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
        public string? mrdf_acc_id_no { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? mrdf_bill_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "金額")]
        public string? mrdf_txn_amt { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "提示行")]
        public string? mrdf_send_bank { get; set; }
    }
}
