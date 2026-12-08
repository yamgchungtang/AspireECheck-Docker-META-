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
    public class SealReject3EnquiryController : NIController //中心經辦_查詢交易_剔退印鑑查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public SealReject3EnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心經辦_查詢交易_剔退印鑑查詢
        /// </summary>
        /// <param name="SealReject3EnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 分行別, 日期(西元)(起/迄)
		/// 輸出欄位: ID, 序號, 分行別, 數量(簽章不符), 數量(印鑑未建檔), 數量(特殊印鑑或註記), 數量(票據印鑑不清), 數量(票據未簽章), 數量(印鑑須重建檔), 自動核印通過率, 日期/時間	
        /// </remarks>
        [HttpPut]
        //public async Task<List<SealReject3EnquiryDTOout>> SubmitValid([FromBody] SealReject3EnquiryDTOin inData)
        public async Task<List<SealReject3EnquiryDTOout>> BCPQuerySealReject3([FromBody] SealReject3EnquiryDTOin inData)
        {
			/*
			String sql = "select * " +
			             "from smslog " +
			             "where niprogramdn = 'SealVerify'" + branch + dateT + " " +
			             "order by nidate, niusername";
			 */
            //----------//----------//----------//----------//----------//
			List<SealReject3EnquiryDTOout> outList = new();
            //----------
            string strWrite1 = "";
            string strWrite2 = "";
            string strWrite3 = "";
            string strWrite4 = "";
            string strWrite5 = "";
            //----------
            bool flag1 = false;
            bool flag2_1 = false;
            bool flag2_2 = false;


            try
            {
                var query1 = _context.Smslogs.Where(e => 1 == 1);
                var query2 = _context.Brhstatuses.Where(e => 1 == 1);


                query1 = query1.Where(e => (e.Niprogramdn == "SealVerify"));
                if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                {
                    flag1 = true;
                    //----------
                    query1 = query1.Where(e => e.Niusername == inData.BranchID);
                }
                if (!string.IsNullOrEmpty(inData.SealRejectStartDate.ToString())) //起始日期(西元年)
                {
                    flag2_1 = true;
                    //----------
                    query1 = query1.Where(e => string.Compare(e.Nidate.Substring(0, 8), inData.SealRejectStartDate.Value.ToString("yyyyMMdd")) >= 0);
                }
                if (!string.IsNullOrEmpty(inData.SealRejectEndDate.ToString())) //終止日期(西元年)
                {
                    flag2_2 = true;
                    //----------
                    query1 = query1.Where(e => string.Compare(e.Nidate.Substring(0, 8), inData.SealRejectEndDate.Value.ToString("yyyyMMdd")) <= 0);
                }
                query1 = query1.OrderBy(e => e.Nidate).ThenBy(e => e.Niusername).ThenBy(e => e.Id);
                query2 = query2.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id);
                //----------//----------//----------//
                if (flag2_1)
                {
                    if (flag2_2)
                        strWrite1 = "日期" + inData.SealRejectStartDate.Value.ToString("yyyyMMdd") + "~" + inData.SealRejectEndDate.Value.ToString("yyyyMMdd");
                    else
                        strWrite1 = "日期" + inData.SealRejectStartDate.Value.ToString("yyyyMMdd") + "~";
                }
                else
                {
                    if (flag2_2)
                        strWrite1 = "日期~" + inData.SealRejectEndDate.Value.ToString("yyyyMMdd");
                }
                if (flag1)
                {
                    if (string.IsNullOrEmpty(strWrite1))
                        strWrite1 = "分行" + inData.BranchID;
                    else
                        strWrite2 = "分行" + inData.BranchID;
                }
                if (string.IsNullOrEmpty(strWrite1))
                    strWrite1 = "統計表";
                else
                {
                    if (string.IsNullOrEmpty(strWrite2))
                        strWrite2 = "統計表";
                    else
                        strWrite3 = "統計表";
                }
                //----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace1 in list1)
                {
					bool flag = false;
					
					
					if (!string.IsNullOrEmpty(inData.BranchID)) //分行別
                        flag = true;
                    else
                    {
						foreach (var trace2 in list2)
						{
							if (trace1.Niusername == trace2.Brhbankid)
							{
								flag = true;
								
								break;
							}
						}
					}
					
					if (flag)
					{
						SealReject3EnquiryDTOout lg = new()
						{
							Id = trace1.Id,
							//----------
							SeqNum = seq, //序號
							//----------
							niusername = trace1.Niusername, //分行別
							niremarks1 = trace1.Niremarks1, //數量(簽章不符)
							niremarks2 = trace1.Niremarks2, //數量(印鑑未建檔)
							niremarks3 = trace1.Niremarks3, //數量(特殊印鑑或註記)
							niremarks5 = trace1.Niremarks4, //數量(票據印鑑不清)
							niremarks4 = trace1.Niremarks5, //數量(票據未簽章)
							niremarks6 = trace1.Niremarks6, //數量(印鑑須重建檔)
							nicheck = trace1.Nicheck, //自動核印通過率
							nidate = trace1.Nidate, //日期/時間
						};
						
						
						//-- 序號 --
						seq += 1;
						//----------
						//-- 日期/時間 --
						if (!string.IsNullOrEmpty(lg.nidate))
						{
							if (lg.nidate.Length >= 14)
								lg.nidate = lg.nidate.Substring(0, 4) + "/" + lg.nidate.Substring(4, 2) + "/" + lg.nidate.Substring(6, 2) + " " + lg.nidate.Substring(8, 2) + ":" + lg.nidate.Substring(10, 2) + ":" + lg.nidate.Substring(12, 2);
                        }

                        outList.Add(lg);
                    }
				}

                if ((outList != null) && (outList.Count > 0))
                {
                    Smslog lg = new()
                    {
                        Niprogramdn = "Serror",
                        Nidate = DateTime.Now.ToString("yyyyMMddhhmmss"),
                        //Niusername = bDisplayMessage.message, //Todo
                        //Niremarks1 = bDisplayMessage.message, //Todo
                        Niremarks2 = strWrite1,
                        Niremarks3 = strWrite2,
                        Niremarks4 = strWrite3,
                        Niremarks5 = strWrite4,
                        Niremarks6 = strWrite5,
                        Nicheck = outList.Count.ToString(),
                    };


                    _context.Smslogs.Add(lg);

                    await _context.SaveChangesAsync();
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
    /// 報表查詢輸入 - 中心經辦_查詢交易_剔退印鑑查詢
    /// 輸入欄位: 分行別, 日期(西元)(起/迄)
    /// </summary>
    public class SealReject3EnquiryDTOin 
    {
        [StringLength(5)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "分行別")]
        public string? BranchID { get; set; }
		
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(起)")]
        public DateTimeOffset? SealRejectStartDate { get; set; }
        //[Required] //20250208_David
        [Display(Name = "日期(西元)(迄)")]
        public DateTimeOffset? SealRejectEndDate { get; set; }
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心經辦_查詢交易_剔退印鑑查詢
    /// 輸出欄位: ID, 序號, 分行別, 數量(簽章不符), 數量(印鑑未建檔), 數量(特殊印鑑或註記), 數量(票據印鑑不清), 數量(票據未簽章), 數量(印鑑須重建檔), 自動核印通過率, 日期/時間	
    /// </summary>
    public class SealReject3EnquiryDTOout
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(60)]
        //[Required]
        [Display(Name = "分行別")]
        public string? niusername { get; set; }
		
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(簽章不符)")]
        public string? niremarks1 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(印鑑未建檔)")]
        public string? niremarks2 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(特殊印鑑或註記)")]
        public string? niremarks3 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(票據印鑑不清)")]
        public string? niremarks4 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(票據未簽章)")]
        public string? niremarks5 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "數量(印鑑須重建檔)")]
        public string? niremarks6 { get; set; }
		//-----
        [StringLength(40)]
        //[Required]
        [Display(Name = "自動核印通過率")]
        public string? nicheck { get; set; }
		
        [StringLength(20)]
        //[Required]
        [Display(Name = "日期/時間")]
        public string? nidate { get; set; }
    }
}
