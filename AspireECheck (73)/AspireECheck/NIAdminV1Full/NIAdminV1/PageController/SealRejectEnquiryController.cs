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
    public class SealRejectEnquiryController : NIController //中心主管_查詢交易_當日印鑑剔退查詢
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public SealRejectEnquiryController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心主管_查詢交易_當日印鑑剔退查詢
        /// </summary>
        /// <param name="SealRejectEnquiryDTOin"></param>
        /// <returns></returns>
        /// <remarks>
		/// 輸入欄位: 類別
		/// 輸出欄位: 票號, 帳號, 紮計序號, 核印人員, 剔退理由
        /// </remarks>
        [HttpPut]
        //public async Task<List<SealRejectEnquiryDTOout>> SubmitValid([FromBody] SealRejectEnquiryDTOin inData)
        public async Task<List<SealRejectEnquiryDTOout>> BCPQuerySealReject([FromBody] SealRejectEnquiryDTOin inData)
        {
			/*
			String sql = "select erd_a1,erd_a2,erd_a5,erd_a11,erd_n11 " +
			             "from erd " +
			             "where erd_n11 > '0' " + Kselect + " " +
			             "order by erd_n11,erd_a2";
			 */
            //----------//----------//----------//----------//----------//
			List<SealRejectEnquiryDTOout> outList = new();
			
			
            try
            {
                var query = _context.Erds.Where(e => 1 == 1);


                query = query.Where(e => (e.ErdN11 > 0));
                if (!string.IsNullOrEmpty(inData.SealType)) //類別
				{
					if (inData.SealType != "0") //所有票據
					{
						if (inData.SealType == "1") //簽章不符
							query = query.Where(e => e.ErdN11 == 1);
						else if (inData.SealType == "2") //印鑑未建檔
							query = query.Where(e => e.ErdN11 == 2);
						else if (inData.SealType == "3") //特殊印鑑或註記
							query = query.Where(e => e.ErdN11 == 3);
						else if (inData.SealType == "4") //票據印鑑不清
							query = query.Where(e => e.ErdN11 == 4);
						else if (inData.SealType == "5") //票據未簽章
							query = query.Where(e => e.ErdN11 == 5);
						else if (inData.SealType == "6") //印鑑須重新建檔
							query = query.Where(e => e.ErdN11 == 6);
					}
				}
                query = query.OrderBy(e => e.ErdN11).ThenBy(e => e.ErdA2).ThenBy(e => e.Id);
				//----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //----------
                int seq = 1;


                foreach (var trace in list)
                {
                    SealRejectEnquiryDTOout lg = new()
                    {
                        Id = trace.Id,
                        //----------
                        SeqNum = seq, //序號
                        //----------
                        erd_a1 = trace.ErdA1, //票號
                        erd_a2 = trace.ErdA2, //帳號
                        erd_a5 = trace.ErdA5, //紮計序號
                        erd_a11 = trace.ErdA11, //核印人員
                        //erd_n11 = trace.ErdN11, //剔退理由
                    };
					
					
					//-- 序號 --
                    seq += 1;
					//----------
                    //-- 剔退理由 --
                    if (trace.ErdN11 == 1)
                        lg.erd_n11 = "簽章不符";
                    else if (trace.ErdN11 == 2)
                        lg.erd_n11 = "印鑑未建檔";
                    else if (trace.ErdN11 == 3)
                        lg.erd_n11 = "特殊印鑑或註記";
                    else if (trace.ErdN11 == 4)
                        lg.erd_n11 = "票據印鑑不清";
                    else if (trace.ErdN11 == 5)
                        lg.erd_n11 = "票據未簽章";
                    else if (trace.ErdN11 == 6)
                        lg.erd_n11 = "印鑑須重新建檔";
                    else
                        lg.erd_n11 = "";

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
    /// 報表查詢輸入 - 中心主管__查詢交易_當日印鑑剔退查詢
    /// 輸入欄位: 類別
    /// </summary>
    public class SealRejectEnquiryDTOin
    {
        [StringLength(10)] //20250208_David
        //[Required] //20250208_David
        [Display(Name = "類別")]
        public string? SealType { get; set; } //"0": 所有票據, "1": 簽章不符, "2": 印鑑未建檔, "3": 特殊印鑑或註記, "4": 票據印鑑不清, "5": 票據未簽章, "6": 印鑑須重新建檔
    }
	
    /// <summary>
    /// 報表查詢輸出 - 中心主管_查詢交易_當日印鑑剔退查詢
    /// 輸出欄位: 票號, 帳號, 紮計序號, 核印人員, 剔退理由
    /// </summary>
    public class SealRejectEnquiryDTOout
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
        [Display(Name = "票號")]
        public string? erd_a1 { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "帳號")]
        public string? erd_a2 { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "紮計序號")]
        public string? erd_a5 { get; set; }

        [StringLength(256)]
        //[Required]
        [Display(Name = "核印人員")]
        public string? erd_a11 { get; set; }
		
        [StringLength(10)]
        //[Required]
        [Display(Name = "剔退理由")]
        public string? erd_n11 { get; set; }
    }
}
