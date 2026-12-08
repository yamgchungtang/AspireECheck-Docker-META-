using System;
using System.Collections;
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
using NIAdminV1.OutputModels;
using Telerik.SvgIcons;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class TranAccountingDateController : NIController //中心主管_作業管理_變更帳務日期
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public TranAccountingDateController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 主管作業 - 票據提回日期轉換
        /// </summary>
        /// <param name="TranAccountingDateDTOin"></param>
        /// <returns></returns>
        /// <remarks>
        /// 輸入欄位: 轉換日期(西元)
		/// 輸出欄位: 無
        /// </remarks>
        [HttpPut]
        //public async Task<List<HistoricalWorkloadEnquiryDTOout>> SubmitValid([FromBody] TranAccountingDateDTOin inData)
        public async Task<Result_Model> EditAccountingDate([FromBody] TranAccountingDateDTOin inData)
        {
            /*
			String sql = "update mrdf " +
			             "set mrdf_txn_date = '"+ strDate + "'";
			 */
            //----------//----------//----------//----------//----------//
            Result_Model result = new();


            try
            {
				string mrdf_txn_date = "";
				string mrdf_txn_date0 = "";
                //----------
                string strCD = "目前系統資料無日期資訊";


                if (!string.IsNullOrEmpty(inData.TransactionDate.ToString())) //轉換日期(西元年)
				{
					mrdf_txn_date = "" + (int.Parse(inData.TransactionDate.ToString("yyyyMMdd"))-19110000).ToString();
                    //----------
                    strCD = "目前系統資料日期為";
                    //----------//----------//----------//----------//----------//
                    var bMrdfDB = _context.Mrdfs.OrderBy(e => e.MrdfTxnDate);


                    if ((bMrdfDB != null) && (bMrdfDB.ToList().Count > 0))
                    {
                        foreach (var itemDB in bMrdfDB)
                        {
                            if (mrdf_txn_date0 == "")
                            {
                                mrdf_txn_date0 = "" + itemDB.MrdfTxnDate;
                                //----------
                                strCD += "" + mrdf_txn_date0;
                            }
                            else
                            {
                                if (itemDB.MrdfTxnDate != mrdf_txn_date0)
                                {
                                    mrdf_txn_date0 = "" + itemDB.MrdfTxnDate;
                                    //----------
                                    strCD += "、" + mrdf_txn_date0;
                                }
                            }
                            //----------//----------//----------//----------//
                            itemDB.MrdfTxnDate = mrdf_txn_date;

                            _context.Mrdfs.Update(itemDB);
                        }
                        strCD += "，已成功變更資料日期為" + mrdf_txn_date + "!!";
                        
                        await _context.SaveChangesAsync();
                        //----------//----------//----------//----------//----------//
                        result.errorCode = "0";
                        result.message = strCD;

                        //SaveTrace(int.Parse("0"), "成功"); //20240925_David
                    }
                    else
                    {
                        result.errorCode = "2";
                        result.message = "無法變更：資料錯誤(目前系統資料無日期資訊)....";
                        //----------//----------//----------//----------//----------//
                        //SaveTrace(int.Parse("1"), "失敗");
                    }
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "無法變更：輸入錯誤([轉換日期]不得為空，請重新 選取/輸入)...";
                    //----------//----------//----------//----------//----------//
                    //SaveTrace(int.Parse("1"), "失敗");
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "無法變更：系統錯誤(\" + ex.Message + \")...";
                //----------//----------//----------//----------//----------//
                //SaveTrace(int.Parse("1"), "失敗");
            }


            return result;
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸入 - 中心主管_作業管理_變更帳務日期
	/// 輸入欄位: 轉換日期(西元)
    /// </summary>
    public class TranAccountingDateDTOin 
    {
        [Required] //20250208_David
        [Display(Name = "轉換日期(西元)")]
        public DateTimeOffset TransactionDate { get; set; }
    }
}
