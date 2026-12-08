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
    public class AbnormalListController : NIController //中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public AbnormalListController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_作業管理_核印異常名單維護(核印異常名單查詢), 中心經辦_作業管理_核印異常名單維護(核印異常名單查詢)
        /// </summary>
        /// <param name="AbnormalListEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 帳號, 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 帳號, 訊息, 紀錄, 狀態
        /// </remarks>
        [HttpPut]
        //public async Task<List<AbnormalListEnquiryDTOout>> SubmitValid11([FromBody] AbnormalListEnquiryDTOin inData)
        public async Task<List<AbnormalListEnquiryDTOout>> BCPQueryAbnormalList11([FromBody] AbnormalListEnquiryDTOin inData)
        {
			/*
			String sql = "select accountno,message,time1,user1,status,time2,user2 " +
			             "from blacks " + strAdd +" order by accountno,time1";	
			 */
            //----------//----------//----------//----------//----------//
			List<AbnormalListEnquiryDTOout> outList = new();
			
			
            try
            {
				var query = _context.Blacks.Where(e => 1 == 1);
				
				
				query = query.Where(e => e.Status != "3");
                if (!string.IsNullOrEmpty(inData.AccountID)) //帳號
                    query = query.Where(e => e.Accountno.StartsWith(inData.AccountID));
                if (!string.IsNullOrEmpty(inData.StartDate.ToString())) //起始日期(西元年)
					query = query.Where(e => string.Compare(e.Time1.Substring(0,8), inData.StartDate.Value.ToString("yyyyMMdd")) >= 0);
                if (!string.IsNullOrEmpty(inData.EndDate.ToString())) //終止日期(西元年)
                    query = query.Where(e => string.Compare(e.Time1.Substring(0, 8), inData.EndDate.Value.ToString("yyyyMMdd")) <= 0);
				query = query.OrderBy(e => e.Accountno).ThenBy(e => e.Time1).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;
				
				
				foreach (var trace in list)
				{
					AbnormalListEnquiryDTOout lg = new()
					{
						Id = trace.Id,
						//----------
						SeqNum = seq, //序號
						//----------
						accountno = trace.Accountno, //帳號
						message = trace.Message, //訊息
						status = trace.Status, //狀態
					};


					//-- 序號 --
					seq += 1;
					//----------
					//-- 紀錄 --
					lg.log = trace.User1 + "於" + trace.Time1.Substring(0, 4) + "/" + trace.Time1.Substring(4, 2) + "/" + trace.Time1.Substring(6, 2) + " " + trace.Time1.Substring(8, 2) + ":" + trace.Time1.Substring(10, 2) + ":" + trace.Time1.Substring(12, 2);
					if (!string.IsNullOrEmpty(trace.Time2))
						lg.log += "，" + trace.User2 + "核於" + trace.Time2.Substring(0, 4) + "/" + trace.Time2.Substring(4, 2) + "/" + trace.Time2.Substring(6, 2) + " " + trace.Time2.Substring(8, 2) + ":" + trace.Time2.Substring(10, 2) + ":" + trace.Time2.Substring(12, 2);
					//-- 狀態 --
					if (lg.status == "1")
						lg.status = "成立";
					else if (lg.status == "2")
						lg.status = "刪待核";
					else if (lg.status == "3")
						lg.status = "刪除";
					else
						lg.status = "新增";
					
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
        //----------//----------//----------//----------//
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutAbnormalList(long id, string message, string userId, bool flag) //20240925_David
        {
			try
			{
				if (flag)
				{
					var bBlacksDB = _context.Blacks.First(e => (e.Id == id) && (e.Status == "0")); //20240925_David
					
					
                    if (bBlacksDB != null)
                    {
						bBlacksDB.Message = "" + message;
						bBlacksDB.Status = "1";
						bBlacksDB.User2 = "" + userId;
						bBlacksDB.Time2 = "" + DateTime.Now.ToString("yyyyMMddhhmmss");
						
						_context.Blacks.Update(bBlacksDB);

						await _context.SaveChangesAsync();
					}
					else
					{
						bBlacksDB = _context.Blacks.First(e => (e.Id == id) && (e.Status == "2")); //20240925_David
						
						if (bBlacksDB != null)
						{
							bBlacksDB.Message = "" + message;
							bBlacksDB.Status = "3";
							bBlacksDB.User2 = "" + userId;
							bBlacksDB.Time2 = "" + DateTime.Now.ToString("yyyyMMddhhmmss");
							
							_context.Blacks.Update(bBlacksDB);

							await _context.SaveChangesAsync();
						}
					}
					//----------//----------//----------//----------//----------//
					SaveTrace(int.Parse("0"), "成功"); //20240823_David


					return Ok();
				}
				else
				{
					var bBlacksDB = _context.Blacks.First(e => e.Id == id); //20240925_David
					
					
                    if (bBlacksDB != null)
                    {
						bBlacksDB.Message = "" + message;
						bBlacksDB.User1 = "" + userId;
						bBlacksDB.Time1 = "" + DateTime.Now.ToString("yyyyMMddhhmmss");
						
						_context.Blacks.Update(bBlacksDB);

						await _context.SaveChangesAsync();
					}
					//----------//----------//----------//----------//----------//
					SaveTrace(int.Parse("0"), "成功"); //20240823_David


					return Ok();
				}
			}
			catch (DbUpdateConcurrencyException)
			{
				if (!AbnormalListExists(id))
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
        //----------//----------//----------//----------//
        [HttpPost]
        [Trace]
        public async Task<ActionResult<Black>> PostAbnormalList(string accountNo, string message, string userId) //20240925_David
        {
            if (_context.Blacks == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return Problem("Entity set 'Identity_DbContext.blacks' is null.");
            }
            else
            {
                Black lg = new()
                {
                    Accountno = accountNo,
                    Message = message,
                    Time1 = DateTime.Now.ToString("yyyyMMddhhmmss"),
                    User1 = userId,
                    Status = "0",
                };


                _context.Blacks.Add(lg);

                await _context.SaveChangesAsync();
				
                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                return NoContent(); //20240813_David
            }
        }
        //----------//----------//----------//----------//
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteAbnormalList(long id,string userId)
        {
            if (_context.Blacks == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                var bBlacksDB = _context.Blacks.First(e => ((e.Id == id) && (e.Status == "0"))); //20240925_David


                if (bBlacksDB == null)
                {
					bBlacksDB = _context.Blacks.First(e => e.Id == id); //20240925_David
					
                    if (bBlacksDB != null)
                    {
						bBlacksDB.Status = "2";
						bBlacksDB.User1 = "" + userId;
						bBlacksDB.Time1 = "" + DateTime.Now.ToString("yyyyMMddhhmmss");
						
						_context.Blacks.Update(bBlacksDB);

						await _context.SaveChangesAsync();
						//----------//----------//----------//----------//----------//
						SaveTrace(int.Parse("0"), "成功"); //20240823_David   


						return NoContent();
                    }
					else
					{
						SaveTrace(int.Parse("1"), "失敗"); //20240823_David


						return NotFound();
					}
                }
                else
                {
                    _context.Blacks.Remove(bBlacksDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David   


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//
        private bool AbnormalListExists(long id)
        {
            return _context.Blacks.Any(e => e.Id == id);
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸入 - 中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
    /// 輸入欄位: 帳號, 日期(西元)(起/迄)
    /// </summary>
    public class AbnormalListEnquiryDTOin
    {
        [StringLength(20)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "帳號")]
        public string? AccountID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "起始日期(西元)")]
        public DateTimeOffset? StartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "終止日期(西元)")]
        public DateTimeOffset? EndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_核印異常名單維護, 中心經辦_作業管理_核印異常名單維護
	/// 輸出欄位: ID, 序號, 帳號, 訊息, 紀錄, 狀態
    /// </summary>
    public class AbnormalListEnquiryDTOout
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(20)]
        //[Required]
        [Display(Name = "帳號")]
        public string? accountno { get; set; }
		
        [StringLength(200)]
        //[Required]
        [Display(Name = "訊息")]
        public string? message { get; set; }
		
        [StringLength(200)]
        //[Required]
        [Display(Name = "紀錄")]
        public string? log { get; set; }
		
        [StringLength(5)]
        //[Required]
        [Display(Name = "狀態")]
        public string? status { get; set; }
    }
}
