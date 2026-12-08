using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIGateV3._1.Common;
using NIGateV3._1.OutputModels;
using NIGateV3._1.SignModels;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.SignModels
{
    /// <summary>
    /// 當日影像查詢 - 案件清單
    /// 輸入欄位: 分行別代號, 案件狀態, 操作日期(西元)(起/迄), 客戶 ID, 操作經辦編號
    /// </summary>
    public class BCPQueryInput
    {
        [Display(Name = "分行別代號")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        [Display(Name = "操作日期(西元)(起)")]
        public DateTimeOffset? ChangeDateStart { get; set; }
        [Display(Name = "操作日期(西元)(迄)")]
        public DateTimeOffset? ChangeDateEnd { get; set; }

        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        //[Display(Name = "客戶姓名")]
        //public string? AccountName { get; set; }

        [Display(Name = "操作經辦編號")]
        public string? p_ID { get; set; }
        //[Display(Name = "操作經辦姓名")]
        //public string? p_Name { get; set; }
    }
    /// <summary>
    /// 當日影像查詢 - 案件清單
    /// 輸出欄位: 序號, 案件編號, 交易代號, 案件狀態, 客戶 ID, 客戶姓名, 操作日期, 操作經辦, 覆核日期, 覆核主管
    /// </summary>
    public class BCPLogReport
    {
        public Int64 Id { get; set; }

        [Display(Name = "序號")]
        public int seqNum { get; set; }

        [Display(Name = "案件編號")]
        public string? BlobID { get; set; }

        [Display(Name = "交易代號")]
        public string? TradeID { get; set; }

        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        [Display(Name = "客戶姓名")]
        public string? AccountName { get; set; }

        [Display(Name = "操作日期")]
        public DateTimeOffset? ChangeTime { get; set; }

        //[Display(Name = "操作經辦編號")]
        //public string? p_ID { get; set; }
        [Display(Name = "操作經辦姓名")]
        public string? p_Name { get; set; }

        [Display(Name = "覆核日期")]
        public DateTimeOffset? ApproveDate { get; set; }

        //[Display(Name = "覆核/刪除人員編號")]
        //public string? a_ID { get; set; }
        [Display(Name = "覆核主管")]
        public string? a_Name { get; set; }
    }

    /// <summary>
    /// 報表查詢 - 作業狀態明細表
    /// 輸入欄位: 分行別代號, 客戶 ID, 交易狀態, 操作經辦編號, 操作經辦姓名, 操作日期(西元)(起/迄), 覆核/刪除人員編號, 覆核/刪除人員姓名, 覆核/刪除日期(西元)
    /// </summary>
    public class BCPQueryInput2
    {
        [Display(Name = "分行別代號")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        //[Display(Name = "客戶姓名")]
        //public string? AccountName { get; set; }

        [Display(Name = "交易狀態")]
        public string? TradeStatus { get; set; }

        [Display(Name = "操作經辦編號")]
        public string? p_ID { get; set; }
        [Display(Name = "操作經辦姓名")]
        public string? p_Name { get; set; }

        [Display(Name = "操作日期(西元)(起)")]
        public DateTimeOffset? ChangeDateStart { get; set; }
        [Display(Name = "操作日期(西元)(迄)")]
        public DateTime? ChangeDateEnd { get; set; }

        [Display(Name = "覆核/刪除人員編號")]
        public string? a_ID { get; set; }
        [Display(Name = "覆核/刪除人員姓名")]
        public string? a_Name { get; set; }

        [Display(Name = "覆核/刪除日期(西元)")]
        public DateTimeOffset? ApproveDate { get; set; }
    }
    /// <summary>
    /// 報表查詢 - 作業狀態明細表
    /// 輸出欄位: 序號, 案件編號, 交易代號, 客戶 ID, 分行別代號, 案件狀態, 操作經辦, 操作日期, 覆核/刪除人員, 覆核/刪除日期
    /// </summary>
    public class BCPLogReport2
    {
        public Int64 Id { get; set; }

        [Display(Name = "序號")]
        public int seqNum { get; set; }

        [Display(Name = "案件編號")]
        public string? BlobID { get; set; }

        [Display(Name = "交易代號")]
        public string? TradeID { get; set; }

        [Display(Name = "客戶 ID")]
        public string? AccountID { get; set; }
        //[Display(Name = "客戶姓名")]
        //public string? AccountName { get; set; }

        [Display(Name = "分行別代號")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Display(Name = "案件狀態")]
        public string? BlobStatus { get; set; }

        //[Display(Name = "操作經辦編號")]
        //public string? p_ID { get; set; }
        [Display(Name = "操作經辦")]
        public string? p_Name { get; set; }

        [Display(Name = "操作日期")]
        public DateTimeOffset? ChangeTime { get; set; }

        //[Display(Name = "覆核/刪除人員編號")]
        //public string? a_ID { get; set; }
        [Display(Name = "覆核/刪除人員")]
        public string? a_Name { get; set; }

        [Display(Name = "覆核/刪除日期")]
        public DateTimeOffset? ApproveDate { get; set; }
    }

    /// <summary>
    /// 報表查詢 - 使用者登出/入明細表
    /// 輸入欄位: 分行別代號, 操作者 ID, 日期區域類別, 登入/登出日期(西元)(起/迄), 查詢類別
    /// </summary>
    public class BCPQueryInput3
    {
        [Display(Name = "分行別代號")]
        public string? BankBranchCode { get; set; }
        //[Display(Name = "分行別名稱")]
        //public string? BankBranchName { get; set; }

        [Display(Name = "操作者 ID")]
        public string? p_ID { get; set; }
        //[Display(Name = "操作者姓名")]
        //public string? p_Name { get; set; }

        [Display(Name = "日期區域類別")]
        public string? DataType { get; set; } //0: 一般資料區域, 1: 歷史資料區域

        [Display(Name = "登入/登出日期(西元)(起)")]
        public DateTimeOffset? p_DateStart { get; set; }
        [Display(Name = "登入/登出日期(西元)(迄)")]
        public DateTimeOffset? p_DateEnd { get; set; }

        [Display(Name = "查詢類別")]
        public string? LogType { get; set; } //A: 全部, UserOPLogin: 登入, UserOPLogoff: 登出

        //[Display(Name = "Client IP Address")]
        //public string? LogIP { get; set; }
    }
    /// <summary>
    /// 報表查詢 - 使用者登出/入明細表
    /// 輸出欄位: 序號, 操作者姓名, 查詢類別, 登出/登出日期, Client IP Address
    /// </summary>
    public class BCPLogReport3
    {
        public Int64 Id { get; set; }

        [Display(Name = "序號")]
        public int seqNum { get; set; }

        //[Display(Name = "操作者 ID")]
        //public string? p_ID { get; set; }
        [Display(Name = "操作者姓名")]
        public string? p_Name { get; set; }

        [Display(Name = "查詢類別")]
        public string? LogType { get; set; }

        [Display(Name = "登入/登出日期")]
        public DateTimeOffset LogTime { get; set; }

        [Display(Name = "Client IP Address")]
        public string? LogIP { get; set; }
    }
    //----------//----------//----------//----------//----------//
    /*
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : NIController
    {
        private readonly WebApiFirstBankV5_DbContext _context;

        public ReportsController(WebApiFirstBankV5_DbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// 使用者登出/入明細表
		/// 輸入欄位: 分行別, 操作者, 日期區域類別, 登入/登出日期(西元)(起/迄), 查詢類別
		/// 輸出欄位: 序號, 操作者姓名, 查詢類別, 登出/登出日期, Client IP Address
        /// </summary>
        /// <param name="InData"></param>
        /// <returns></returns>
        //[Trace]
        [HttpPost("LogReport")]  // 使用者登出/入明細表
        // [Authorize(Policy = "DocRead")]
        public async Task<ActionResult<IEnumerable<LogReport>>> LogReport([FromBody] QueryInput InData)
        {
            try
            {
                #region preprocessing
                #endregion
				
                #region query database with linq
                var query = (InData.DataType == "0")
				            ? _context.ControllerTraces.Where(e => 1 == 1)
				            : _context.ControllerTraceHistories.Where(e => 1 == 1);
				
				
                query = query.Include(e => e.Req_ParamList);
                if (InData.Branch != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "Branch" && u.value == InData.Branch).Count() > 0);
                if (InData.p_ID != null)
					query = query.Where(e => e.Index1 == InData.p_ID); //操作者
                //if (InData.p_Name != null)
					//query = query.Where(e => e.P_Name == InData.p_Name); //操作者姓名
                if (InData.p_DateStart != null)
					query = query.Where(e => e.Req_Timestamp >= InData.p_DateStart); //登入/登出日期(西元)(起)
                if (InData.p_DateEnd != null)
					query = query.Where(e => e.Req_Timestamp <= InData.p_DateEnd); //登入/登出日期(西元)(迄)
                if (InData.Type != null)
					query = query.Where(e => e.ActionName == InData.Type); //查詢類別
                //if (InData.LogIP != null) //Client IP Address
					//query = query.Where(e => e.Req_RemoteIP == InData.LogIP); //Client IP Address
                //----------//----------//----------//----------//----------//
				var list = await query.ToListAsync();
                #endregion
				
                #region post processing
                List<LogReport> outList = new List<LogReport>();
                //----------//----------//----------//----------//----------//
                int seq = 1;
				
				
                foreach (ControllerTrace trace in list) {
                    LogReport lg = new() {
                        seqNum = seq++, //序號
                        p_Name = trace.P_Name, //操作者姓名
                        Type = trace.ActionName, //查詢類別
                        LogTime = trace.Req_Timestamp ?? DateTime.Now, //登入/登出日期
                        LogIP = trace.Req_RemoteIP //Client IP Address
                    };
					
					
                    outList.Add(lg);
                }
                #endregion

                return outList;
            }
            catch //(Exception ex)
            {
                return BadRequest("Error");
            }
        }
        /// <summary>
        /// 文件建檔狀態明細表
        /// 輸入欄位: 帳號, 分行別, 操作類型, 異動日期(西元)(起/迄), 操作者, 核可狀態, 核可者, 核可日期, 日期區域類別
        /// 輸出欄位: 序號, 操作類型, 異動日期, 帳號, 核可狀態, 操作者, 核可者, 核可日期
        /// </summary>
        /// <param name="InData"></param>
        /// <returns></returns>
        [HttpPost("LogReport2")]  //文件建檔狀態明細表
        // [Authorize(Policy = "DocRead")]
        public async Task<ActionResult<IEnumerable<LogReport2>>> LogReport2([FromBody] QueryInput2 InData)
        {
            try
            {
                #region preprocessing
                #endregion

                #region query database with linq
                var query = (InData.DataType == "0")
                    ? _context.ControllerTraces.Where(e => 1 == 1) // Where.Include(e=>e.Req_ParamList);
                    : _context.ControllerTraceHistories.Where(e => 1 == 1);
                query = query.Include(e => e.Req_ParamList).Where(e => e.ControllerName == "Doc");
                if (InData.AccountID != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "DocName" && u.value == InData.AccountID).Count() > 0);
                if (InData.Branch != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "Branch" && u.value == InData.Branch).Count() > 0);
                if (InData.Type != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "NewStatus" && u.value == InData.Type).Count() > 0);
                if (InData.ChangeDateStart != null)
                    query = query.Where(e => e.Req_Timestamp >= InData.ChangeDateStart);
                if (InData.ChangeDateEnd != null)
                    query = query.Where(e => e.Req_Timestamp >= InData.ChangeDateEnd);
                if (InData.p_Name != null)
                    query = query.Where(e => e.P_Name == InData.p_Name);
                if (InData.a_Name != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "Approver" && u.value == InData.a_Name).Count() > 0);
                if (InData.ApproveDate != null)
                    query = query.Where(e => e.Req_ParamList.Where(u => u.tag == "ApproveDate" && DateTime.Parse(u.value ?? "") == InData.ApproveDate).Count() > 0);
                var list = await query.ToListAsync();

                #endregion

                #region post processing
                List<LogReport2> outList = new List<LogReport2>();
                int seq = 1;
                foreach (ControllerTrace trace in list)
                {
                    LogReport2 lg = new()
                    {
                        seqNum = seq++,
                        Type = (trace.Req_ParamList.Single(e => e.tag == "NewStatus")).value,
                        ChangeTime = trace.Req_Timestamp,
                        AccountID = trace.Req_ParamList.First(e => e.tag == "DocName").value,
                        Status = trace.Req_ParamList.First(e => e.tag == "NewStatus").value,
                        p_Name = trace.P_Name,
                        a_Name = trace.Req_ParamList.First(e => e.tag == "Approver").value,
                        ApproveDate = trace.Req_ParamList.First(e => e.tag == "ApproveDate").value
                    };
                    outList.Add(lg);
                }
                #endregion
                return outList;
            }
            catch //(Exception ex)
            {
                return BadRequest("Error");
            }
        }
        //End  
    }
	 */
}


