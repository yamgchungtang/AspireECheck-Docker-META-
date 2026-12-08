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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class WorkLoadingController1 : NIController //中心授權主管_當日工作量查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public WorkLoadingController1(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心授權主管_當日工作量查詢
        /// </summary>
        /// <param name="WorkLoadindEnquiryDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 人員代號, 查詢日期(西元), 查詢時間(起/迄), 工作項目, 工作量權數(補登打/核印/要項審核/退票登打)
		/// 輸出欄位: ID, 序號, 行員代號, 行員姓名, 工作筆數(補登打), 工作筆數(核印), 工作筆數(要項審核), 工作筆數(退票登打), 總工作筆數, (加權後)總工作筆數
        /// </remarks>
        [HttpPut]
        //public async Task<List<WorkLoadingEnquiryDTOout1>> SubmitValid1([FromBody] WorkLoadindEnquiryDTOin1 inData)
        public async Task<List<WorkLoadingEnquiryDTOout1>> BCPQueryWorkLoading1([FromBody] WorkLoadindEnquiryDTOin1 inData)
        {
			/*
			String sql = "select userid, branchid, branchname, tempwork, username " +
			             "from user_branch " +
			             "where userid in (select distinct(log.niremarks3) " +
			                              "from smslogtest as log  +
			                              "where" + nipro + User + "  +
			                                "and (niprogramdn in ('Manual1','ExManual1') or niprogramdn = 'Seal1' or substring(niprogramdn,1,4) = 'Item' or niprogramdn = 'CheckNO1' or niprogramdn = 'Chk20')  +
			                              "and log.nicheck like 'checkin%')  +
			             "order by tempwork, branchid, userid";
			 */
            //----------//----------//----------//----------//----------//
			List<WorkLoadingEnquiryDTOout1> outList = new();
			
			
            try
            {
                var query1 = _context.UserBranches.Where(e => 1 == 1);
                var query1_1 = _context.Smslogtests.Where(e => 1 == 1);
                //var query1_2 = _context.Smslogtests.Where(e => 1 == 1);
                var query1_2 = query1_1;


                query1_1 = query1_1.Where(e => (((e.Niprogramdn == "Manual1") || (e.Niprogramdn == "ExManual1") || (e.Niprogramdn == "Seal1") || (e.Niprogramdn == "CheckNO1") || (e.Niprogramdn == "Chk20")) || (e.Niprogramdn.Substring(0,4) == "Item")));
                query1_2 = query1_2.Where(e => ((e.Niprogramdn == "Manual1") || (e.Niprogramdn == "ExManual1")));
                query1_1 = query1_1.Where(e => (e.Nicheck.StartsWith("checkin")));
                if (!string.IsNullOrEmpty(inData.UserID)) //人員代號
                    query1_1 = query1_1.Where(e => e.Niremarks3 == inData.UserID);
                /*
                if (!string.IsNullOrEmpty(inData.WorkDate.ToString())) //查詢日期(西元)
                {
                    bool flag1_1 = false;
                    bool flag1_2 = false;


                    if (!string.IsNullOrEmpty(inData.StartWorkTime.ToString())) //查詢時間(起)
                    {
                        flag1_1 = true;
                        //----------//----------//----------//----------//----------//
                        if (inData.StartWorkTime < 10)
                            query1_1 = query1_1.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "0" + inData.StartWorkTime.ToString())) >= 0);
                        else
                            query1_1 = query1_1.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "" + inData.StartWorkTime.ToString())) >= 0);
                    }
                    if (!string.IsNullOrEmpty(inData.EndWorkTime.ToString())) //查詢時間(迄)
                    {
                        flag1_2 = true;
                        //----------//----------//----------//----------//----------//
                        if (inData.EndWorkTime < 10)
                            query1_1 = query1_1.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "0" + inData.EndWorkTime.ToString())) <= 0);
                        else
                            query1_1 = query1_1.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "" + inData.EndWorkTime.ToString())) <= 0);
                    }
                    if (!flag1_1 && !flag1_2)
                        query1_1 = query1_1.Where(e => (e.Nidate.Substring(0, 8) == inData.WorkDate.Value.ToString("yyyyMMdd")));
                }
                 */
                if (!string.IsNullOrEmpty(inData.WorkItem)) //工作項目
                {
                    if (inData.WorkItem != "All")
                    {
                        if (inData.WorkItem == "Manual1")
                            query1_1 = query1_1.Where(e => (e.Niprogramdn == inData.WorkItem) || (e.Niprogramdn == "ExManual1"));
                        else
                            query1_1 = query1_1.Where(e => e.Niprogramdn == inData.WorkItem);
                    }
                }
                query1 = query1.OrderBy(e => e.Tempwork).ThenBy(e => e.Userid).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list1_1 = await query1_1.ToListAsync();
                //----------
                string userIdStr = "";
                //----------
                int counter = 0;
                //----------
                int seq = 1;


                foreach (var trace1 in list1)
                {
                    bool flag2 = false;


                    if (counter == 0)
                    {
                        userIdStr = "" + trace1.Userid;

                        flag2 = true;
                    }
                    else
                    {
                        if (userIdStr != ("" + trace1.Userid))
                            userIdStr = "" + trace1.Userid;

                        flag2 = true;
                    }

                    if (flag2)
                    {
                        bool flag3 = false;


                        foreach (var trace1_1 in list1_1)
                        {
                            if (trace1.Userid == trace1_1.Niremarks3)
                            {
                                flag3 = true;

                                break;
                            }
                        }

                        if (flag3)
                        {
                            /* 
                            //工作筆數(補登打)
			                String sql2 = "select count(*) as C1 " +
                                          "from Smslogtest as log " +
                                          "where " + nipro + Datein + Dateou + User + " " +
                                            "and log.niprogramdn in ('Manual1','ExManual1') " +
                                            "and log.niremarks3 = '" + cuser + "' " +
                                            "and log.nicheck = 'checkin_open' " +
                                          "group by log.niremarks3";
                            //工作筆數(核印)
			                String sql2 = "select count(*) as C1 " +
                                          "from Smslogtest as log " +
                                          "where " + nipro + Datein + Dateou + User + " " +
                                            "and substring(log.niprogramdn,1,4) = 'Seal' " + 
                                            "and log.niremarks3 = '" + cuser + "' " +
                                            "and log.nicheck like 'checkin%' " +
                                          "group by log.niremarks3";
                            //工作筆數(要項審核)
			                String sql2 = "select count(*) as C1 " +
                                          "from Smslogtest as log " +
                                          "where " + nipro + Datein + Dateou + User + " " +
                                            "and substring(log.niprogramdn,1,4) = 'Item' " +
                                            "and log.niremarks3 = '" + cuser + "' " +
                                            "and log.nicheck like 'checkin%' " +
                                          "group by log.niremarks3";
                            //工作筆數(退票登打)
                            String sql2 = "select count(*) as C1 " +
                                          "from Smslogtest as log " +
                                          "where " + nipro + Datein + Dateou + User + " " +
                                            "and log.niprogramdn = 'CheckNO1' " +
                                            "and log.niremarks3 = '" + cuser +"' " +
                                            "and log.nicheck like 'checkin%' " +
                                          "group by log.niremarks3";
                             */
                            //----------//----------//----------//----------//----------//
                            //var query2 = _context.Smslogtests.Where(e => 1 == 1);
                            var query2 = query1_2;


                            //query2 = query2.Where(e => ((e.Niprogramdn == "Manual1") || (e.Niprogramdn == "ExManual1")));
                            if (!string.IsNullOrEmpty(inData.UserID)) //人員代號
                                query2 = query2.Where(e => e.Niremarks3 == inData.UserID);
                            else
                                query2 = query2.Where(e => e.Niremarks3 == trace1.Userid);
                            if (!string.IsNullOrEmpty(inData.WorkDate.ToString())) //查詢日期(西元)
                            {
                                bool flag3_1 = false;
                                bool flag3_2 = false;


                                if (!string.IsNullOrEmpty(inData.StartWorkTime.ToString())) //查詢時間(起)
                                {
                                    flag3_1 = true;
                                    //----------//----------//----------//----------//----------//
                                    if (inData.StartWorkTime < 10)
                                        query2 = query2.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "0" + inData.StartWorkTime.ToString())) >= 0);
                                    else
                                        query2 = query2.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "" + inData.StartWorkTime.ToString())) >= 0);
                                }
                                if (!string.IsNullOrEmpty(inData.EndWorkTime.ToString())) //查詢時間(迄)
                                {
                                    flag3_2 = true;
                                    //----------//----------//----------//----------//----------//
                                    if (inData.EndWorkTime < 10)
                                        query2 = query2.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "0" + inData.EndWorkTime.ToString())) <= 0);
                                    else
                                        query2 = query2.Where(e => string.Compare(e.Nidate.Substring(0, 10), (inData.WorkDate.Value.ToString("yyyyMMdd") + "" + inData.EndWorkTime.ToString())) <= 0);
                                }
                                if (!flag3_1 && !flag3_2)
                                    query2 = query2.Where(e => (e.Nidate.Substring(0, 8) == inData.WorkDate.Value.ToString("yyyyMMdd")));
                            }
                            if (!string.IsNullOrEmpty(inData.WorkItem)) //工作項目
                            {
                                if (inData.WorkItem != "All")
                                {
                                    if (inData.WorkItem == "Manual1")
                                        query2 = query2.Where(e => (e.Niprogramdn == inData.WorkItem) || (e.Niprogramdn == "ExManual1"));
                                    else
                                        query2 = query2.Where(e => e.Niprogramdn == inData.WorkItem);
                                }
                            }
                            //----------//----------//----------//----------//
                            var list2_1 = await query2.Where(e => ((e.Niprogramdn == "Manual1") || (e.Niprogramdn == "ExManual1")) && (e.Nicheck == "checkin_open")).ToListAsync();
                            var list2_2 = await query2.Where(e => (e.Niprogramdn.StartsWith("Seal")) && (e.Nicheck.StartsWith("checkin"))).ToListAsync();
                            var list2_3 = await query2.Where(e => (e.Niprogramdn.StartsWith("Item")) && (e.Nicheck.StartsWith("checkin"))).ToListAsync();
                            var list2_4 = await query2.Where(e => (e.Niprogramdn == "CheckNO1") && (e.Nicheck.StartsWith("checkin"))).ToListAsync();
                            //----------
                            WorkLoadingEnquiryDTOout1 lg = new()
                            {
                                Id = trace1.Id,
                                //----------
                                SeqNum = seq, //序號
                                //----------
                                userid = trace1.Userid, //行員代號
                                username = trace1.Username, //行員姓名
                                WorkLoading1 = list2_1.Count, //工作筆數(補登打)
                                WorkLoading2 = list2_2.Count, //工作筆數(核印)
                                WorkLoading3 = list2_3.Count, //工作筆數(要項審核)
                                WorkLoading4 = list2_4.Count, //工作筆數(退票登打)
                                WorkRatioLoading1 = list2_1.Count * inData.WorkRatio1, //(加權後)工作筆數(補登打)
                                WorkRatioLoading2 = list2_2.Count * inData.WorkRatio2, //(加權後)工作筆數(核印)
                                WorkRatioLoading3 = list2_3.Count * inData.WorkRatio3, //(加權後)工作筆數(要項審核)
                                WorkRatioLoading4 = list2_4.Count * inData.WorkRatio4, //(加權後)工作筆數(退票登打)
                            };


                            //-- 序號 --
                            seq += 1;
                            //----------
                            //-- 總工作筆數 --
                            lg.WorkLoadingTotal = lg.WorkLoading1 + lg.WorkLoading2 + lg.WorkLoading3 + lg.WorkLoading4;
                            //-- (加權後)總工作筆數 --
                            lg.WorkRatioLoadingTotal = lg.WorkRatioLoading1 + lg.WorkRatioLoading2 + lg.WorkRatioLoading3 + lg.WorkRatioLoading4;

                            outList.Add(lg);
                        }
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
		//-----------//-----------//-----------//-----------//-----------//
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<GenericApply>>> GetApplys()
        {
            if (_context.Applies == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                //----------//----------//----------//----------//----------//
                List<GenericApply> outList = new();
                //----------
                var list = await _context.Applies.ToListAsync();


                foreach (var trace in list)
                {
                    GenericApply lg = new()
					{
						Id = trace.Id,
                        //----------
                        his_account = trace.HisAccount,
                        his_checkno = trace.HisCheckno,
                        his_branch = trace.HisBranch,
                        his_course = trace.HisCourse,
                        his_amount = trace.HisAmount,
                        his_select = trace.HisSelect,
                        his_date = trace.HisDate,
                        his_usr1 = trace.HisUsr1,
                        his_usr2 = trace.HisUsr2,
                        his_a1 = trace.HisA1,
                        his_a2 = trace.HisA2,
                        his_a3 = trace.HisA3,
                        his_a4 = trace.HisA4,
                        his_a5 = trace.HisA5,
                        his_a6 = trace.HisA6,
                    };


                    outList.Add(lg);
                }

                return outList;
            }
        }

        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<GenericApply>> GetApply(long id)
        {
            if (_context.Applies == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bApply = await _context.Applies.FirstAsync(m => m.Id == id);


                if (bApply == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                    //----------//----------//----------//----------//----------//
                    GenericApply lg = new()
                    {
                        Id = bApply.Id,
                        //----------
                        his_account = bApply.HisAccount,
                        his_checkno = bApply.HisCheckno,
                        his_branch = bApply.HisBranch,
                        his_course = bApply.HisCourse,
                        his_amount = bApply.HisAmount,
                        his_select = bApply.HisSelect,
                        his_date = bApply.HisDate,
                        his_usr1 = bApply.HisUsr1,
                        his_usr2 = bApply.HisUsr2,
                        his_a1 = bApply.HisA1,
                        his_a2 = bApply.HisA2,
                        his_a3 = bApply.HisA3,
                        his_a4 = bApply.HisA4,
                        his_a5 = bApply.HisA5,
                        his_a6 = bApply.HisA6,
                    };


                    return lg;
                }
            }
        }
        [HttpGet]
        [Trace]
        public async Task<ActionResult<GenericApply>> GetApplyByHisDate(string hisDateStr)
        {
            if (_context.Applies == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bApply = await _context.Applies.FirstAsync(m => m.HisDate == hisDateStr);


                if (bApply == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                    //----------//----------//----------//----------//----------//
                    GenericApply lg = new()
                    {
                        Id = bApply.Id,
                        //----------
                        his_account = bApply.HisAccount,
                        his_checkno = bApply.HisCheckno,
                        his_branch = bApply.HisBranch,
                        his_course = bApply.HisCourse,
                        his_amount = bApply.HisAmount,
                        his_select = bApply.HisSelect,
                        his_date = bApply.HisDate,
                        his_usr1 = bApply.HisUsr1,
                        his_usr2 = bApply.HisUsr2,
                        his_a1 = bApply.HisA1,
                        his_a2 = bApply.HisA2,
                        his_a3 = bApply.HisA3,
                        his_a4 = bApply.HisA4,
                        his_a5 = bApply.HisA5,
                        his_a6 = bApply.HisA6,
                    };


                    return lg;
                }
            }
        }
        //----------//----------//----------//----------//
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutApply(long id, GenericApply bApply) //20240925_David
        {
            if (id != bApply.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bApplyDB = _context.Applies.First(e => e.Id == id);


                    if (bApplyDB != null)
                    {
                        var flagDB = false;


                        //- Detail -
                        //Code Enter Here
                        //- Master -
                        if (bApplyDB.HisAccount != bApply.his_amount)
                        {
                            bApplyDB.HisAccount = bApply.his_amount;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisCheckno != bApply.his_checkno)
                        {
                            bApplyDB.HisCheckno = bApply.his_checkno;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisBranch != bApply.his_branch)
                        {
                            bApplyDB.HisBranch = bApply.his_branch;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisCourse != bApply.his_course)
                        {
                            bApplyDB.HisCourse = bApply.his_course;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisAmount != bApply.his_amount)
                        {
                            bApplyDB.HisAmount = bApply.his_amount;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisSelect != bApply.his_select)
                        {
                            bApplyDB.HisSelect = bApply.his_select;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisDate != bApply.his_date)
                        {
                            bApplyDB.HisDate = bApply.his_date;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisUsr1 != bApply.his_usr1)
                        {
                            bApplyDB.HisUsr1 = bApply.his_usr1;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisUsr2 != bApply.his_usr2)
                        {
                            bApplyDB.HisUsr2 = bApply.his_usr2;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA1 != bApply.his_a1)
                        {
                            bApplyDB.HisA1 = bApply.his_a1;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA2 != bApply.his_a2)
                        {
                            bApplyDB.HisA2 = bApply.his_a2;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA3 != bApply.his_a3)
                        {
                            bApplyDB.HisA3 = bApply.his_a3;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA4 != bApply.his_a4)
                        {
                            bApplyDB.HisA4 = bApply.his_a4;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA5 != bApply.his_a5)
                        {
                            bApplyDB.HisA5 = bApply.his_a5;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bApplyDB.HisA6 != bApply.his_a6)
                        {
                            bApplyDB.HisA6 = bApply.his_a6;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.Applies.Update(bApplyDB);

                            await _context.SaveChangesAsync();
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ApplyExists(id))
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        return NotFound();
                    }
                    else
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        throw;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        [HttpPost]
        [Trace]
        public async Task<ActionResult<GenericApply>> PostApply(GenericApply bApply) //20240925_David
        {
            if (_context.Applies == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return Problem("Entity set 'Identity_DbContext.Applies' is null.");
            }
            else
            {
                Apply lg = new()
                {
                    //Id = bApply.Id,
                    //----------
                    HisAccount = bApply.his_account,
                    HisCheckno = bApply.his_checkno,
                    HisBranch = bApply.his_branch,
                    HisCourse = bApply.his_course,
                    HisAmount = bApply.his_amount,
                    HisSelect = bApply.his_select,
                    HisDate = bApply.his_date,
                    HisUsr1 = bApply.his_usr1,
                    HisUsr2 = bApply.his_usr2,
                    HisA1 = bApply.his_a1,
                    HisA2 = bApply.his_a2,
                    HisA3 = bApply.his_a3,
                    HisA4 = bApply.his_a4,
                    HisA5 = bApply.his_a5,
                    HisA6 = bApply.his_a6,
                };


                _context.Applies.Add(lg);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                return NoContent(); //20240813_David
            }
        }
        //----------//----------//----------//----------//
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteApply(long id)
        {
            if (_context.Applies == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                var bApplyDB = _context.Applies.First(e => e.Id == id); //20240925_David


                if (bApplyDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    _context.Applies.Remove(bApplyDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David   


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//
        private bool ApplyExists(long id)
        {
            return _context.Applies.Any(e => e.Id == id);
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸入 - 中心授權主管_當日工作量查詢
    /// 輸入欄位: 人員代號, 查詢日期(西元), 查詢時間(起/迄), 工作項目, 工作量權數(補登打/核印/要項審核/退票登打)
    /// </summary>
    public class WorkLoadindEnquiryDTOin1
    {
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "人員代號")]
        public string? UserID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "查詢日期(西元)")]
        public DateTimeOffset? WorkDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "起始查詢時間")]
        public int? StartWorkTime { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止查詢時間")]
        public int? EndWorkTime { get; set; }
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "工作項目")]
        public string? WorkItem { get; set; } //All: 全部,Manual1: 補登打,Seal1: 核印,Item1: 要項審核,CheckNO1: 退票登打
		
        //[Required] //20250208_David
        [Display(Name = "工作量權數(補登打)")]
        public double ? WorkRatio1 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(核印)")]
        public double ? WorkRatio2 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(要項審核)")]
        public double ? WorkRatio3 { get; set; }
        //[Required] //20250208_David
        [Display(Name = "工作量權數(退票登打)")]
        public double ? WorkRatio4 { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心授權主管_當日工作量查詢
    /// 輸出欄位: ID, 序號, 行員代號, 行員姓名, 工作筆數(補登打), 工作筆數(核印), 工作筆數(要項審核), 工作筆數(退票登打), 總工作筆數, (加權後)總工作筆數
    /// </summary>
    public class WorkLoadingEnquiryDTOout1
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
        public int? WorkLoading1 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(核印)")]
        public int? WorkLoading2 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(要項審核)")]
        public int? WorkLoading3 { get; set; } = 0;
        //[Required]
        [Display(Name = "工作筆數(退票登打)")]
        public int? WorkLoading4 { get; set; } = 0;
        //[Required]
        [Display(Name = "總工作筆數")]
        public int? WorkLoadingTotal { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(補登打)")]
        public double? WorkRatioLoading1 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(核印)")]
        public double? WorkRatioLoading2 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(要項審核)")]
        public double? WorkRatioLoading3 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)工作筆數(退票登打)")]
        public double? WorkRatioLoading4 { get; set; } = 0;
        //[Required]
        [Display(Name = "(加權後)總工作筆數")]
        public double? WorkRatioLoadingTotal { get; set; } = 0;
    }
    //----------//----------//----------//----------//
    public class GenericApply
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_account")]
        public string? his_account { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_checkno")]
        public string? his_checkno { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_branch")]
        public string? his_branch { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_course")]
        public string? his_course { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_amount")]
        public string? his_amount { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_select")]
        public string? his_select { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_date")]
        public string? his_date { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_usr1")]
        public string? his_usr1 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_usr2")]
        public string? his_usr2 { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a1")]
        public string? his_a1 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a2")]
        public string? his_a2 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a3")]
        public string? his_a3 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a4")]
        public string? his_a4 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a5")]
        public string? his_a5 { get; set; } = "";
        [StringLength(100)]
        //[Required]
        [Display(Name = "his_a6")]
        public string? his_a6 { get; set; } = "";
    }
}
