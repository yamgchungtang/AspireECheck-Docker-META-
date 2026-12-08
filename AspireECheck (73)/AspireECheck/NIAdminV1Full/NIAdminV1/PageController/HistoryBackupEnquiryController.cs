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
    public class HistoryBackupEnquiryController : NIController //中心主管_作業管理_歷史備份查詢, 中心經辦_作業管理_歷史備份查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public HistoryBackupEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_作業管理_歷史備份查詢, 中心經辦_作業管理_歷史備份查詢
        /// </summary>
        /// <param name="HistoryBackupEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 查詢方式, 日期(西元)(起/迄)
        /// 輸出欄位: ID, 序號, 名稱, 類型, 日期/時間, 註記1, 註記2, 結果
        /// </remarks>
        [HttpPut]
        //public async Task<List<HistoryBackupEnquiryDTOout>> SubmitValid([FromBody] HistoryBackupEnquiryDTOin inData)
        public async Task<List<HistoryBackupEnquiryDTOout>> BCPQueryHistoryBackup([FromBody] HistoryBackupEnquiryDTOin inData)
        {
			/*
			String sql = "select pg_name, pg_type, pre_run_time, msg_id, msg_note, pg_status " +
			             "from pg_mon " +
						 "where ((pg_name = 'TransBKErd') or (pg_name = 'FileSend')) " +
						   "and (pre_run_time between '" + StartDay + "' and '" + EndDay2 + "')" +
						   strType + " " +
						 "order by pg_serial";
			 */
            //----------//----------//----------//----------//----------//
			List<HistoryBackupEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.PgMons.Where(e => 1 == 1);


                query = query.Where(e => ((e.PgName == "TransBKErd") || (e.PgName == "FileSend")));
                if (!string.IsNullOrEmpty(inData.LogType)) //查詢方式
				{
					if (inData.LogType != "0") //全部記錄
					{
						if (inData.LogType == "1") //成功記錄
							query = query.Where(e => e.PgStatus == "OK");
						else if (inData.LogType == "2") //失敗記錄
							query = query.Where(e => e.PgStatus == "NO");
					}
				}
                if (!string.IsNullOrEmpty(inData.StartDate.ToString())) //起始日期(西元年)
					query = query.Where(e => string.Compare(e.PreRunTime.Substring(0,8), inData.StartDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.EndDate.ToString())) //終止日期(西元年)
                {
                    //query = query.Where(e => string.Compare(e.PreRunTime.Substring(0, 8), inData.EndDate.Value.ToString("yyyyMMdd")) <= 0);
                    query = query.Where(e => string.Compare(e.PreRunTime.Substring(0, 8), inData.EndDate.Value.AddDays(1).ToString("yyyyMMdd")) <= 0);
                }
                query = query.OrderBy(e => e.PgSerial).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    HistoryBackupEnquiryDTOout lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        pg_name = trace.PgName, //名稱
                        pg_type = trace.PgType, //類型
                        pre_run_time = trace.PreRunTime, //日期/時間
                        msg_id = trace.MsgId, //註記1
                        msg_note = trace.MsgNote, //註記2
                        pg_status = trace.PgStatus, //結果
                    };
					
					
					//-- 序號 --
                    seq += 1;
					//----------
                    //-- 日期/時間 --
                    if (!string.IsNullOrEmpty(lg.pre_run_time))
                    {
                        if (lg.pre_run_time.Length >= 14)
                            lg.pre_run_time = lg.pre_run_time.Substring(0, 4) + "/" + lg.pre_run_time.Substring(4, 2) + "/" + lg.pre_run_time.Substring(6, 2) + " " + lg.pre_run_time.Substring(8, 2) + ":" + lg.pre_run_time.Substring(10, 2) + ":" + lg.pre_run_time.Substring(12, 2);
                    }
					//-- 結果 --
                    if (!string.IsNullOrEmpty(lg.pg_status))
                    {
						if (lg.pg_status == "OK") //成功記錄
							lg.pg_status = "成功";
						else if (lg.pg_status == "NO") //失敗記錄
							lg.pg_status = "失敗";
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
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸入 - 中心主管__作業管理_歷史備份查詢, 中心經辦_作業管理_歷史備份查詢
    /// 輸入欄位: 查詢方式, 日期(西元)(起/迄)
    /// </summary>
    public class HistoryBackupEnquiryDTOin
    {
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "查詢方式")]
        public string? LogType { get; set; } = "0"; //"0": 全部記錄, "1": 成功記錄, "2": 失敗記錄
		
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(起)")]
        public DateTimeOffset? StartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(迄)")]
        public DateTimeOffset? EndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_歷史備份查詢, 中心經辦_作業管理_歷史備份查詢
    /// 輸出欄位: ID, 序號, 名稱, 類型, 日期/時間, 註記1, 註記2, 結果
    /// </summary>
    public class HistoryBackupEnquiryDTOout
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
        [Display(Name = "名稱")]
        public string? pg_name { get; set; }
		
        [StringLength(50)]
        //[Required]
        [Display(Name = "類型")]
        public string? pg_type { get; set; }
		
        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? pre_run_time { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "註記1")]
        public string? msg_id { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "註記2")]
        public string? msg_note { get; set; }

        [StringLength(20)]
        //[Required]
        [Display(Name = "結果")]
        public string? pg_status { get; set; }
    }
}
