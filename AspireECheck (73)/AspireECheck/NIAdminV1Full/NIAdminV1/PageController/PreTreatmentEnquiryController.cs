using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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
    public class PreTreatmentEnquiryController : NIController //中心主管_作業管理_前置處理監控, 中心經辦_作業管理_前置處理監控
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public PreTreatmentEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 報表查詢 - 前置處理監控
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 無
		/// 輸出欄位: ID, 序號, 監測結果, 監測日期, 監測時間
        /// </remarks>
        [HttpPut]
        public async Task<List<PreTreatmentEnquiryDTOout>> BCPQueryPreTreatment()
        {
			/*
			String sql = "select pg_name, pg_type, msg_note " +
			             "from pg_mon " +
						 "where pg_name = 'CopyMonitor1'";
			 */
            //----------//----------//----------//----------//----------//
			List<PreTreatmentEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.PgMons.Where(e => 1 == 1);


                query = query.Where(e => (e.PgName == "CopyMonitor1"));
				query = query.OrderBy(e => e.PgType);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int counter = 0;
				
				
                foreach (var trace in list)
					counter += 1;
				
				if (counter > 0)
				{
					DateTimeOffset? dtNow = DateTimeOffset.Now;
					//-----
                    string dtNowStr = dtNow.Value.ToString("yyyyMMdd");
                    string dtNowStr2 = dtNow.Value.ToString("HH:mm:ss");
					//----------
					string lgStr = "";
					
					
					foreach (var trace in list)
					{
						if (lgStr == "")
							lgStr = "" + trace.PgType;
						else
							lgStr += "," + trace.PgType;
					}
					
                    for (int i = 1; i <= 3; i++)
					{
						/*
						String sql2 = "select pg_name, pg_type, msg_note " +
									  "from pg_mon " +
									  "where pg_name like 'CopyMonitor" + String.valueOf(i+1) + "%' " +
										"and pre_run_time like '" + date.substring(0,8) + "%' " +
									  "order by pg_name,pg_type"; 
						 */
						//----------//----------//----------//----------//----------//
						var lgStrArray = lgStr.Split(",");
						var lgStr2Array = lgStr.Split(",");
						
						
						for (int j = 0; j < lgStr2Array.Length; j++)
							lgStr2Array[j] = "-1";
						//----------//----------//----------//----------//
						var query2 = _context.PgMons.Where(e => 1 == 1);


                        query2 = query2.Where(e => (e.PgName.StartsWith("CopyMonitor" + i.ToString())));
                        query2 = query2.Where(e => (e.PreRunTime.StartsWith(dtNowStr)));
                        query2 = query2.OrderBy(e => e.PgName).ThenBy(e => e.PgType);
						//----------//----------//----------//
						var list2 = await query2.ToListAsync();
						//----------
						string lgStr2 = "";
						
						
						foreach (var trace2 in list2)
						{
							for (int k = 0; k < lgStrArray.Length; k++)
							{
								if (lgStrArray[k] == trace2.PgType)
								{
									if (!string.IsNullOrEmpty(trace2.MsgNote))
										lgStr2Array[k] = "" + int.Parse(trace2.MsgNote).ToString();
									else
										lgStr2Array[k] = "0";
								}
							}
						}
						
						for (int l = 0; l < lgStr2Array.Length; l++)
						{
							if (lgStr2 == "")
								lgStr2 = "" + lgStr2Array[l];
							else
								lgStr2 += "," + lgStr2Array[l];
						}
						//----------//----------//----------//
						PreTreatmentEnquiryDTOout lg = new()
						{
							Id = i,
							//----------
							SeqNum = i+1, //序號
                                        //----------
                            MonResult = lgStr2, //監測結果
                            MonDate = dtNowStr, //監測日期
                            MonTime = dtNowStr2, //監測時間
						};
						
						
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
    /// 報表查詢輸出 - 中心主管_作業管理_前置處理監控, 中心經辦_作業管理_前置處理監控
    /// 輸出欄位: ID, 序號, 監測結果, 監測日期, 監測時間
    /// </summary>
    public class PreTreatmentEnquiryDTOout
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
        [Display(Name = "監測結果")]
        public string? MonResult { get; set; }
		
        [StringLength(10)]
        //[Required]
        [Display(Name = "監測日期")]
        public string? MonDate { get; set; }
        [StringLength(10)]
        //[Required]
        [Display(Name = "監測時間")]
        public string? MonTime { get; set; }
    }
}
