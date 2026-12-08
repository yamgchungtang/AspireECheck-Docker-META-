using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Diagnostics.Metrics;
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
using Telerik.SvgIcons;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BillCostApportionMaintainController : NIController //中心經辦_作業管理_成本分攤維護
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public BillCostApportionMaintainController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(Query)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月), 總金額, 排除分行
        /// 輸出欄位: 序號, 執行結果代碼, 執行結果訊息
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout1>> BillCostApportionMaintainCheck1([FromBody] BillCostApportionMaintainDTOin1 inData)
        {
            /*
            String sql = "select brhdate, brhsum, brhbankid, brhname,  brhamte, brhuser, brhrechk " +
                         "from brhtally " +
			             "where brhdate like '" + YMdate + "%' " +
			               "and brhbankid = 'SYS'";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout1> outList = new();


            try
            {
                var query = _context.Brhtallies.Where(e => 1 == 1);


                query = query.Where(e => e.Brhbankid == "SYS");
                if (inData.Month.Length == 1)
					query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                //query = query.OrderBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                DateTimeOffset dtNow = DateTime.Now;


                if (list.Count > 0)
                {
                    int counter = 0;


                    foreach (var trace in list)
                    {
                        counter += 1;
                        //----------//----------//----------//----------//----------//
                        string brhrechkStr = "" + trace.Brhrechk;


                        if (!string.IsNullOrEmpty(brhrechkStr))
                        {
                            if (trace.Brhrechk == dtNow.ToString("yyyyMMdd"))
                            {
                                BillCostApportionMaintainDTOout1 lg = new()
                                {
                                    SeqNum = 1, //序號
                                    //----------
                                    ResultCode = "1", //執行結果代碼
                                    ResultMessage = "失敗!該月資料已於 " + dtNow.ToString("yyyyMMdd") + " 核可/上傳 完成,請確認 ...", //執行結果訊息
                                };


                                outList.Add(lg);
                            }
                            else
                            {
                                BillCostApportionMaintainDTOout1 lg = new()
                                {
                                    SeqNum = 1, //序號
                                    //----------
                                    ResultCode = "0", //執行結果代碼
                                    ResultMessage = "成功!", //執行結果訊息
                                };


                                outList.Add(lg);
                            }
                        }
                        else
                        {
                            BillCostApportionMaintainDTOout1 lg = new()
                            {
                                SeqNum = 1, //序號
                                //----------
                                ResultCode = "0", //執行結果代碼
                                ResultMessage = "成功!", //執行結果訊息
                            };


                            outList.Add(lg);
                        }
                        //----------//----------//----------//----------//----------//
                        if (counter == 1)
                            break;
                    }
                }
                else
                {
                    BillCostApportionMaintainDTOout1 lg = new()
                    {
                        SeqNum = 1, //序號
                        //----------
                        ResultCode = "0", //執行結果代碼
                        ResultMessage = "成功!", //執行結果訊息
                    };


                    outList.Add(lg);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                BillCostApportionMaintainDTOout1 lg = new()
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
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(query)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin2"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月)
        /// 輸出欄位: 序號, 執行結果代碼, 執行結果訊息
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout1>> BillCostApportionMaintainCheck2([FromBody] BillCostApportionMaintainDTOin2 inData)
        {
            /*
            String sql = "select brhdate, brhsum, brhbankid, brhname,  brhamte, brhuser, brhrechk " +
                         "from brhtally " +
			             "where brhdate like '" + YMdate + "%' " +
			               "and brhbankid = 'SYS'";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout1> outList = new();


            try
            {
                var query = _context.Brhtallies.Where(e => 1 == 1);


                query = query.Where(e => e.Brhbankid == "SYS");
                if (inData.Month.Length == 1)
					query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                //query = query.OrderBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();


                if (list.Count > 0)
                {
                    BillCostApportionMaintainDTOout1 lg = new()
                    {
                        SeqNum = 1, //序號
                        //----------
                        ResultCode = "0", //執行結果代碼
                        ResultMessage = "成功!", //執行結果訊息
                    };


                    outList.Add(lg);
                }
                else
                {
                    BillCostApportionMaintainDTOout1 lg = new()
                    {
                        SeqNum = 1, //序號
                        //----------
                        ResultCode = "1", //執行結果代碼
                        ResultMessage = "失敗!無符合條件資料,請確認 ...", //執行結果訊息
                    };


                    outList.Add(lg);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                BillCostApportionMaintainDTOout1 lg = new()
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
        //-----------//-----------//-----------//-----------//-----------//
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(試算處理查詢)(remove, add)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月), 總金額, 排除分行
        /// 輸出欄位: 序號, 分行代號, 分行名稱, 總張數, 自行張數, 分攤金額
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout211>> BillCostApportionMaintainQuery11([FromBody] BillCostApportionMaintainDTOin1 inData)
        {
            /*
            String sql = "select brhdate, brhsum, brhbankid, brhname, brhcount1, brhcount2 " +
			             "from brhmonth " +
			             "where brhdate like '" + YMdate + "%'"+" " +
			               "and brhbankid in (select brhbankid " +
			                                 "from brhstatus) " +
			             "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout211> outList = new();


            try
            {
                //var ExBranchIDArray = inData.ExBranchID.Split("_");
                string[] ExBranchIDArray = { };
                if (inData.ExBranchID != null) ExBranchIDArray = inData.ExBranchID.Split("_");
                //----------
                var query1 = _context.Brhmonths.Where(e => 1 == 1);
                var query2 = _context.Brhstatuses.Where(e => 1 == 1);


                if (inData.Month.Length == 1)
                    query1 = query1.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query1 = query1.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                query1 = query1.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                query2 = query2.OrderBy(e => e.Id);
                //----------//----------//----------//----------//
                var lis11 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                if (list2.Count > 0)
                {
                    string[] strBranchID = new string[list2.Count];
                    string[] strBranchName = new string[list2.Count];
                    int[] intBranch1 = new int[list2.Count];
                    int[] intBranch2 = new int[list2.Count];
                    //----------
                    int counter = -1;


                    foreach (var trace1 in lis11)
                    {
                        bool flag = false;


                        foreach (var trace2 in list2)
                        {
                            if (trace1.Brhbankid == trace2.Brhbankid)
                            {
                                flag = true;

                                break;
                            }
                        }

                        if (flag)
                        {
                            if (counter == -1)
                            {
                                counter = 0;
                                
                                strBranchID[counter] = trace1.Brhbankid;
                                strBranchName[counter] = trace1.Brhname;
                                intBranch1[counter] = int.Parse(trace1.Brhsum);
                                intBranch2[counter] = int.Parse(trace1.Brhcount2);
                            }
                            else
                            {
                                if (strBranchID[counter] == trace1.Brhbankid)
                                {
                                    intBranch1[counter] += int.Parse(trace1.Brhsum);
                                    intBranch2[counter] += int.Parse(trace1.Brhcount2);
                                }
                                else
                                {
                                    counter += 1;

                                    strBranchID[counter] = trace1.Brhbankid;
                                    strBranchName[counter] = trace1.Brhname;
                                    intBranch1[counter] = int.Parse(trace1.Brhsum);
                                    intBranch2[counter] = int.Parse(trace1.Brhcount2);
                                }
                            }
                        }
                    }

                    if (counter != -1)
                    {
                        int sum1 = 0;
                        int sum2 = 0;
                        int sum3 = 0;


                        for (int i = 0; i <= counter; i++)
                        {
                            bool flag2 = false;
                            

                            for (int j = 0; j < ExBranchIDArray.Length; j++)
                            {
                                if (!string.IsNullOrEmpty(ExBranchIDArray[j].Trim()))
                                {
                                    if (strBranchID[i] == ExBranchIDArray[j].Trim())
                                    {
                                        flag2 = true;

                                        break;
                                    }
                                }
                            }

                            if (!flag2)
                            {
                                sum1 += intBranch1[i];
                                sum3 += intBranch1[i];
                            }
                            sum2 += intBranch2[i];
                        }

                        if (sum3 != 0)
                        {
                            var recordsToDelete = _context.Brhtallies.Where(e => 1 == 1);


                            if (inData.Month.Length == 1)
                                recordsToDelete = recordsToDelete.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                            else
                                recordsToDelete = recordsToDelete.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                            //----------//----------//----------//----------//
                            var listToDelete = await recordsToDelete.ToListAsync();


                            _context.Brhtallies.RemoveRange(listToDelete);

                            _context.SaveChangesAsync();
                            //----------//----------//----------//----------//----------//
                            int i201 = -1;
                            //----------
                            int intSuma = 0;
                            //----------
                            double unit = 0.0;
                            double suma = 0.0;
                            double sumtotal = 0.0;


                            unit = Convert.ToDouble(inData.TotalAmount) / (double)sum3;

                            for (int j = 0; j <= counter; j++)
                            {
                                if (strBranchID[j] != "201")
                                {
                                    bool flag2 = false;


                                    for (int k = 0; k < ExBranchIDArray.Length; k++)
                                    {
                                        if (!string.IsNullOrEmpty(ExBranchIDArray[k].Trim()))
                                        {
                                            if (strBranchID[j] == ExBranchIDArray[k].Trim())
                                            {
                                                flag2 = true;

                                                break;
                                            }
                                        }
                                    }

                                    if (!flag2)
                                    {
                                        suma = unit * (double)intBranch1[j];
                                        suma = (Math.Round(suma + 0.9));
                                        sumtotal += suma;
                                        //----------
                                        intSuma = (int)suma;
                                    }
                                    else
                                        intSuma = 0;
                                    //----------//----------//----------//----------//----------//
                                    BillCostApportionMaintainDTOout211 lg = new()
                                    {
                                        SeqNum = seq, //序號
                                        //----------
                                        brhbankid = strBranchID[j], //分行代號
                                        brhname = strBranchName[j], //分行名稱
                                        brhsum = intBranch1[j].ToString(), //總張數
                                        brhuser = intBranch2[j].ToString(), //自行張數
                                        brhrechk = intSuma.ToString("C"), //分攤金額
                                    };


                                    //-- 序號 --
                                    seq += 1;

                                    outList.Add(lg);
                                    //----------//----------//----------//----------//----------//
                                    string brhdateStr = "";


                                    if (inData.Month.Length == 1)
                                        brhdateStr = inData.Year + "0" + inData.Month;
                                    else
                                        brhdateStr = inData.Year + "" + inData.Month;
                                    //----------//----------//----------//----------//
                                    var newRecord = new Brhtally
                                    {
                                        Brhdate = brhdateStr,
                                        Brhsum = intBranch1[j].ToString(),
                                        Brhbankid = strBranchID[j],
                                        Brhname = strBranchName[j],
                                        Brhamte = (intBranch1[j] - intBranch2[j]).ToString(),
                                        Brhuser = intBranch2[j].ToString(),
                                        Brhrechk = intSuma.ToString()
                                    };


                                    _context.Brhtallies.Add(newRecord);
                                    
                                    _context.SaveChangesAsync();
                                }
                                else
                                    i201 = counter;
                            }
                            if (i201 != -1)
                            {
                                suma = Convert.ToDouble(inData.TotalAmount) - sumtotal;
                                //----------
                                intSuma = (int)suma;
                                //----------
                                sumtotal += suma;
                                //----------//----------//----------//----------//----------//
                                BillCostApportionMaintainDTOout211 lg = new()
                                {
                                    SeqNum = seq, //序號
                                    //----------
                                    brhbankid = strBranchID[i201], //分行代號
                                    brhname = strBranchName[i201], //分行名稱
                                    brhsum = intBranch1[i201].ToString(), //總張數
                                    brhuser = intBranch2[i201].ToString(), //自行張數
                                    brhrechk = intSuma.ToString(), //分攤金額
                                };


                                //-- 序號 --
                                seq += 1;

                                outList.Add(lg);
                                //----------//----------//----------//----------//----------//
                                string brhdateStr = "";


                                if (inData.Month.Length == 1)
                                    brhdateStr = inData.Year + "0" + inData.Month;
                                else
                                    brhdateStr = inData.Year + "" + inData.Month;
                                //----------//----------//----------//----------//
                                var newRecord = new Brhtally
                                {
                                    Brhdate = brhdateStr,
                                    Brhsum = intBranch1[i201].ToString(),
                                    Brhbankid = strBranchID[i201],
                                    Brhname = strBranchName[i201],
                                    Brhamte = (intBranch1[i201] - intBranch2[i201]).ToString(),
                                    Brhuser = intBranch2[i201].ToString(),
                                    Brhrechk = intSuma.ToString()
                                };


                                _context.Brhtallies.Add(newRecord);
                                    
                                _context.SaveChangesAsync();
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
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(試算處理查詢)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin1"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月), 總金額, 排除分行
        /// 輸出欄位: 序號, 總張數, 總自行張數, 總分攤金額
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout212>> BillCostApportionMaintainQuery12([FromBody] BillCostApportionMaintainDTOin1 inData)
        {
            /*
            String sql = "select brhdate, brhsum, brhbankid, brhname, brhcount1, brhcount2 " +
			             "from brhmonth " +
			             "where brhdate like '" + YMdate + "%'"+" " +
			               "and brhbankid in (select brhbankid " +
			                                 "from brhstatus) " +
			             "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout212> outList = new();


            try
            {
                string[]  ExBranchIDArray = {  };
                if (inData.ExBranchID != null) ExBranchIDArray  = inData.ExBranchID.Split("_");
                //----------
                var query1 = _context.Brhmonths.Where(e => 1 == 1);
                var query2 = _context.Brhstatuses.Where(e => 1 == 1);


                if (inData.Month.Length == 1)
                    query1 = query1.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query1 = query1.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                query1 = query1.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                query2 = query2.OrderBy(e => e.Id);
                //----------//----------//----------//----------//
                var lis11 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                if (list2.Count > 0)
                {
                    string[] strBranchID = new string[list2.Count];
                    string[] strBranchName = new string[list2.Count];
                    int[] intBranch1 = new int[list2.Count];
                    int[] intBranch2 = new int[list2.Count];
                    //----------
                    int counter = -1;


                    foreach (var trace1 in lis11)
                    {
                        bool flag = false;


                        foreach (var trace2 in list2)
                        {
                            if (trace1.Brhbankid == trace2.Brhbankid)
                            {
                                flag = true;

                                break;
                            }
                        }

                        if (flag)
                        {
                            if (counter == -1)
                            {
                                counter = 0;
                                
                                strBranchID[counter] = trace1.Brhbankid;
                                strBranchName[counter] = trace1.Brhname;
                                intBranch1[counter] = int.Parse(trace1.Brhsum);
                                intBranch2[counter] = int.Parse(trace1.Brhcount2);
                            }
                            else
                            {
                                if (strBranchID[counter] == trace1.Brhbankid)
                                {
                                    intBranch1[counter] += int.Parse(trace1.Brhsum);
                                    intBranch2[counter] += int.Parse(trace1.Brhcount2);
                                }
                                else
                                {
                                    counter += 1;

                                    strBranchID[counter] = trace1.Brhbankid;
                                    strBranchName[counter] = trace1.Brhname;
                                    intBranch1[counter] = int.Parse(trace1.Brhsum);
                                    intBranch2[counter] = int.Parse(trace1.Brhcount2);
                                }
                            }
                        }
                    }

                    if (counter != -1)
                    {
                        int sum1 = 0;
                        int sum2 = 0;
                        int sum3 = 0;


                        for (int i = 0; i <= counter; i++)
                        {
                            bool flag2 = false;
                            

                            for (int j = 0; j < ExBranchIDArray.Length; j++)
                            {
                                if (!string.IsNullOrEmpty(ExBranchIDArray[j].Trim()))
                                {
                                    if (strBranchID[i] == ExBranchIDArray[j].Trim())
                                    {
                                        flag2 = true;

                                        break;
                                    }
                                }
                            }

                            if (!flag2)
                            {
                                sum1 += intBranch1[i];
                                sum3 += intBranch1[i];
                            }
                            sum2 += intBranch2[i];
                        }

                        if (sum3 != 0)
                        {
                            int i201 = -1;
                            //----------
                            int intSuma = 0;
                            //----------
                            double unit = 0.0;
                            double suma = 0.0;
                            double sumtotal = 0.0;


                            unit = Convert.ToDouble(inData.TotalAmount) / (double)sum3;

                            for (int j = 0; j <= counter; j++)
                            {
                                if (strBranchID[j] != "201")
                                {
                                    bool flag2 = false;


                                    for (int k = 0; k < ExBranchIDArray.Length; k++)
                                    {
                                        if (!string.IsNullOrEmpty(ExBranchIDArray[k].Trim()))
                                        {
                                            if (strBranchID[j] == ExBranchIDArray[k].Trim())
                                            {
                                                flag2 = true;

                                                break;
                                            }
                                        }
                                    }

                                    if (!flag2)
                                    {
                                        suma = unit * (double)intBranch1[j];
                                        suma = (Math.Round(suma + 0.9));
                                        sumtotal += suma;
                                        //----------
                                        intSuma = (int)suma;
                                    }
                                    else
                                        intSuma = 0;
                                }
                                else
                                    i201 = counter;
                            }
                            if (i201 != -1)
                            {
                                suma = Convert.ToDouble(inData.TotalAmount) - sumtotal;
                                //----------
                                intSuma = (int)suma;
                                //----------
                                sumtotal += suma;
                            }
                            //----------//----------//----------//----------//----------//
                            BillCostApportionMaintainDTOout212 lg = new()
                            {
                                SeqNum = seq, //序號
                                //----------
                                unit = unit.ToString(),
                                //----------
                                brhsum = sum1.ToString(), //總張數
                                brhuser = sum2.ToString(), //總自行張數
                                brhrechk = sumtotal.ToString(), //總分攤金額
                            };


                            //-- 序號 --
                            seq += 1;
                            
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
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(查詢)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin2"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月)
        /// 輸出欄位: ID, 序號, 分行代號, 分行名稱, 總張數, 交換張數, 自行張數, 分攤金額
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout221>> BillCostApportionMaintainQuery21([FromBody] BillCostApportionMaintainDTOin2 inData)
        {
            /*
            String sql = "select * " +
			             "from brhtally " +
			             "where brhdate like '" + YMdate + "%' " +
			               "and brhbankid = 'SYS' " +
			             "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout221> outList = new();


            try
            {
                var query = _context.Brhtallies.Where(e => 1 == 1);
                query = query.Where(e => e.Brhbankid != "SYS");
                if (inData.Month.Length == 1)
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                query = query.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    BillCostApportionMaintainDTOout221 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
						brhbankid = trace.Brhbankid, //分行代號
						brhname = trace.Brhname, //分行名稱
						brhsum = int.Parse(trace.Brhsum).ToString(), //總張數
                        brhamte = int.Parse(trace.Brhamte).ToString(), //交換張數
                        brhuser = int.Parse(trace.Brhuser).ToString(), //自行張數
						brhrechk = Convert.ToDouble(trace.Brhrechk).ToString("C"), //分攤金額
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
        /// 中心經辦_作業管理_成本分攤維護(查詢)
        /// </summary>
        /// <param name="BillCostApportionMaintainDTOin2"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月)
        /// 輸出欄位: ID, 序號, 製表日期, 製表人員, 總金額, 排除分行
        /// </remarks>
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout222>> BillCostApportionMaintainQuery22([FromBody] BillCostApportionMaintainDTOin2 inData)
        {
            /*
            String sql = "select * " +
			             "from brhtally " +
			             "where brhdate like '" + YMdate + "%' " +
			               "and brhbankid = 'SYS' " +
			             "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            List<BillCostApportionMaintainDTOout222> outList = new();


            try
            {
                var query = _context.Brhtallies.Where(e => 1 == 1);


                query = query.Where(e => e.Brhbankid == "SYS");
                if (inData.Month.Length == 1)
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "0" + inData.Month));
                else
                    query = query.Where(e => e.Brhdate.StartsWith(inData.Year + "" + inData.Month));
                query = query.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    BillCostApportionMaintainDTOout222 lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
						//brhname = trace.Brhname, //製表日期
                        brhuser = int.Parse(trace.Brhuser).ToString(), //製表人員
                        brhsum = Convert.ToDouble(trace.Brhsum).ToString("C"), //總金額
                        //brhsum2 = int.Parse(trace.Brhsum2).ToString(), //排除分行
                    };
                    //----------
                    var Brhsum2Array = trace.Brhsum2.Split("_");
                    //----------
                    string brhsum2Str = "";


                    for (int i = 0; i < Brhsum2Array.Length; i++)
                    {
                        if (brhsum2Str == "")
                            brhsum2Str = "" + Brhsum2Array[i].Trim();
                        else
                            brhsum2Str += "," + Brhsum2Array[i].Trim();
                    }

                    //-- 序號 --
                    seq += 1;
                    //----------
                    //-- 製表日期 --
                    lg.brhname = trace.Brhname.Substring(0, 4) + "/" + trace.Brhname.Substring(4, 2) + "/" + trace.Brhname.Substring(6, 2);
                    //-- 排除分行 --
                    lg.brhsum2 = "" + brhsum2Str;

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
        //-----------//-----------//-----------//-----------//-----------//
        /// <summary>
        /// 中心經辦_作業管理_成本分攤維護(add)
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// </remarks>
        [Trace]
        [HttpPut]
        public async Task<List<BillCostApportionMaintainDTOout1>> BillCostApportionMaintain1([FromBody] BillCostApportionMaintainDTOin1 inData,string unit, string brhsum, string userId)
        {
            List<BillCostApportionMaintainDTOout1> outList = new();
            //----------
            DateTimeOffset dtNow = DateTime.Now;
            //----------
            int counter = 0;


            try
            {
                /*
                String sql = "insert into brhtally (brhdate, brhsum, brhbankid, brhname, brhamte, brhuser, brhsum2, brhsum3) " +
                             "VALUES ('" + YMdate + "','" + amteS + "','" + "SYS" + "','" + uday + "','" + sumS + "','" + cnusr + "','" + branchS + "','" + unitS + "')";
                 */
                //----------//----------//----------//----------//----------//
                string brhdateStr = "";


                if (inData.Month.Length == 1)
                    brhdateStr = inData.Year + "0" + inData.Month;
                else
                    brhdateStr = inData.Year + "" + inData.Month;
                //----------//----------//----------//----------//
                var newRecord = new Brhtally
                {
                    Brhdate = brhdateStr,
                    Brhsum = inData.TotalAmount,
                    Brhbankid = "SYS",
                    Brhname = "" + dtNow.ToString("yyyyMMdd"),
                    Brhamte = "" + brhsum,
                    Brhuser = "" + userId,
                    Brhsum2 = inData.ExBranchID,
                    Brhsum3 = "" + unit,
                };


                _context.Brhtallies.Add(newRecord);

                _context.SaveChangesAsync();
                //----------//----------//----------//----------//
                BillCostApportionMaintainDTOout1 lg = new()
                {
                    SeqNum = 1, //序號
                    //----------
                    ResultCode = "0", //執行結果代碼
                    ResultMessage = "成功!票據成本分攤維護正常完成, 新增 1 筆 ...", //執行結果訊息
                };


                outList.Add(lg);
            }
            catch (DbUpdateConcurrencyException)
            {
                BillCostApportionMaintainDTOout1 lg = new()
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
    /// 輸入 - 中心經辦_作業管理_成本分攤維護
    /// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月), 總金額, 排除分行
    /// </summary>
    public class BillCostApportionMaintainDTOin1
    {
        [StringLength(5)] //20250208_David
        [Required] //20250208_David
        [Display(Name = "查詢日期(年(西元))")]
        public string Year { get; set; }
        [StringLength(5)] //20250208_David
        [Required] //20250208_David
        [Display(Name = "查詢日期(月)")]
        public string Month { get; set; }
		
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "總金額")]
        public string? TotalAmount { get; set; }
		
        [StringLength(256)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "排除分行")]
        public string? ExBranchID { get; set; }
    }
    /// <summary>
    /// 輸入 - 中心經辦_作業管理_成本分攤維護
    /// 輸入欄位: 查詢日期(年(西元)), 查詢日期(月)
    /// </summary>
    public class BillCostApportionMaintainDTOin2
    {
        [StringLength(5)] //20250208_David
        [Required] //20250208_David
        [Display(Name = "查詢日期(年(西元))")]
        public string Year { get; set; }
        [StringLength(5)] //20250208_David
        [Required] //20250208_David
        [Display(Name = "查詢日期(月)")]
        public string Month { get; set; }
    }

    /// <summary>
    /// 報表查詢輸出 - 中心經辦_作業管理_成本分攤維護
    /// 輸出欄位: 序號, 執行結果代碼, 執行結果訊息
    /// </summary>
    public class BillCostApportionMaintainDTOout1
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
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_作業管理_成本分攤維護
    /// 輸出欄位: 序號, 分行代號, 分行名稱, 總張數, 自行張數, 分攤金額
    /// </summary>
    public class BillCostApportionMaintainDTOout211
    {
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(5)]
        //[Required]
        [Display(Name = "分行代號")]
        public string? brhbankid { get; set; }
        [StringLength(40)]
        //[Required]
        [Display(Name = "分行名稱")]
        public string? brhname { get; set; }

        [StringLength(40)]
        //[Required]
        [Display(Name = "總張數")]
        public string? brhsum { get; set; }
        [StringLength(10)]
        //[Required]
        [Display(Name = "自行張數")]
        public string? brhuser { get; set; }

        [StringLength(10)]
        //[Required]
        [Display(Name = "分攤金額")]
        public string? brhrechk { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_作業管理_成本分攤維護
    /// 輸出欄位: 序號, 總張數, 總自行張數, 總分攤金額
    /// </summary>
    public class BillCostApportionMaintainDTOout212
    {
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(10)]
        //[Required]
        [Display(Name = "unit")]
        public string? unit { get; set; }
        //----------
        [StringLength(40)]
        //[Required]
        [Display(Name = "總張數")]
        public string? brhsum { get; set; }
        [StringLength(10)]
        //[Required]
        [Display(Name = "總自行張數")]
        public string? brhuser { get; set; }

        [StringLength(10)]
        //[Required]
        [Display(Name = "總分攤金額")]
        public string? brhrechk { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_作業管理_成本分攤維護
    /// 輸出欄位: ID, 序號, 分行代號, 分行名稱, 總張數, 交換張數, 自行張數, 分攤金額
    /// </summary>
    public class BillCostApportionMaintainDTOout221
    {
        [Required]
        public Int64 Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(5)]
        //[Required]
        [Display(Name = "分行代號")]
        public string? brhbankid { get; set; }
        [StringLength(40)]
        //[Required]
        [Display(Name = "分行名稱")]
        public string? brhname { get; set; }

        [StringLength(40)]
        //[Required]
        [Display(Name = "總張數")]
        public string? brhsum { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "交換張數")]
        public string? brhamte { get; set; }
        [StringLength(10)]
        //[Required]
        [Display(Name = "自行張數")]
        public string? brhuser { get; set; }

        [StringLength(10)]
        //[Required]
        [Display(Name = "分攤金額")]
        public string? brhrechk { get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_作業管理_成本分攤維護
    /// 輸出欄位: ID, 序號, 製表日期, 製表人員, 總金額, 排除分行
    /// </summary>
    public class BillCostApportionMaintainDTOout222
    {
        [Required]
        public Int64 Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(40)]
        //[Required]
        [Display(Name = "製表日期")]
        public string? brhname { get; set; }
        [StringLength(10)]
        //[Required]
        [Display(Name = "製表人員")]
        public string? brhuser { get; set; }

        [StringLength(40)]
        //[Required]
        [Display(Name = "總金額")]
        public string? brhsum { get; set; }

        [StringLength(40)]
        //[Required]
        [Display(Name = "排除分行")]
        public string? brhsum2 { get; set; }
    }
}
