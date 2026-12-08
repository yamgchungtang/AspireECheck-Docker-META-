using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.MegaController;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using Pipelines.Sockets.Unofficial.Arenas;
using System.Net;
using Telerik.SvgIcons;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BillLossReportMaintController : NIController //中心主管_作業管理_訊息文字維護_管轄法院登錄維護
    {
        private readonly MegaContext _context;

        public BillLossReportMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<BillLossReportMaintDTOin01>> InitialBLRM01()
        {
            BillLossReportMaintDTOin01 rtnData = new BillLossReportMaintDTOin01();
            try
            {
                var data = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                rtnData = new BillLossReportMaintDTOin01()
                {
                    Claimant = data.Claimant,
                    Uno = data.Uno,
                    Zone = data.Zone,
                    Phone = data.Phone,
                    Fax = data.Fax,
                    Occupation = data.Occupation,
                    Address = data.Address,
                    Email = data.Email,
                    Agent = data.Agent,
                    Lawsuit = data.Lawsuit,
                    Notifier = data.Notifier,
                    Address2 = data.Address2,
                    Phone2 = data.Phone2,
                    Extension = data.Extension,
                    Lostdate1 = data.Losttime1,
                    BankId1 = data.Bankid1
                };
            }
            catch (Exception ex)
            {
            }
            return rtnData;
        }

        [HttpPut]
        public async Task<ActionResult<BillLossReportMaintDTOout>> UpdateBLRM01(BillLossReportMaintDTOin01 inData)
        {

            try
            {
                var existingItem = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");  // 返回404 NotFound
                }

                // 更新項目資料
                existingItem.Claimant = inData.Claimant;
                existingItem.Uno = inData.Uno;
                existingItem.Zone = inData.Zone;
                existingItem.Phone = inData.Phone;
                existingItem.Fax = inData.Fax;
                existingItem.Occupation = inData.Occupation;
                existingItem.Address = inData.Address;
                existingItem.Email = inData.Email;
                existingItem.Agent = inData.Agent;
                existingItem.Lawsuit = inData.Lawsuit;
                existingItem.Notifier = inData.Notifier;
                existingItem.Address2 = inData.Address2;
                existingItem.Phone2 = inData.Phone2;
                existingItem.Extension = inData.Extension;
                existingItem.Lostdate1 = inData.Lostdate1;
                existingItem.Bankid1 = inData.BankId1;

                // 保存更改
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new BillLossReportMaintDTOout
                {
                    Message = "更新成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new BillLossReportMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<ActionResult<BillLossReportMaintDTOin02>> InitialBLRM02()
        {
            BillLossReportMaintDTOin02 rtnData = new BillLossReportMaintDTOin02();
            try
            {
                // 根據 Mode "1" 取得對應的記錄
                var data = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                if (data != null)
                {
                    rtnData = new BillLossReportMaintDTOin02()
                    {
                        LostDate2 = data.Lostdate2,
                        LostTime2 = data.Losttime2,
                        Mtext2 = data.Mtext2,
                        Mtext3 = data.Mtext3
                    };
                }
            }
            catch (Exception ex)
            {
                // 可加入記錄 log 或其他處理
            }
            return rtnData;
        }

        [HttpPut]
        public async Task<ActionResult<BillLossReportMaintDTOout>> UpdateBLRM02(BillLossReportMaintDTOin02 inData)
        {
            try
            {
                var existingItem = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");
                }

                // 更新資料欄位
                existingItem.Lostdate2 = inData.LostDate2;
                existingItem.Losttime2 = inData.LostTime2;
                existingItem.Mtext2 = inData.Mtext2;
                existingItem.Mtext3 = inData.Mtext3;

                // 儲存變更
                await _context.SaveChangesAsync();

                var result = new BillLossReportMaintDTOout
                {
                    Message = "更新成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new BillLossReportMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }


        [HttpGet]
        public async Task<ActionResult<BillLossReportMaintDTOin03>> InitialBLRM03()
        {
            BillLossReportMaintDTOin03 rtnData = new BillLossReportMaintDTOin03();
            try
            {
                // 根據 Mode "1" 取得對應的記錄
                var data = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                if (data != null)
                {
                    rtnData = new BillLossReportMaintDTOin03()
                    {
                        LostDate1 = data.Lostdate1,
                        LostTime1 = data.Losttime1,
                        Mtext1 = data.Mtext1
                    };
                }
            }
            catch (Exception ex)
            {
                // 可加入日誌記錄或其他處理
            }
            return rtnData;
        }

        [HttpPut]
        public async Task<ActionResult<BillLossReportMaintDTOout>> UpdateBLRM03(BillLossReportMaintDTOin03 inData)
        {
            try
            {
                var existingItem = await _context.Reports.Where(a => a.Mode == "1").FirstOrDefaultAsync();
                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");
                }

                // 更新資料欄位
                existingItem.Lostdate1 = inData.LostDate1;
                existingItem.Losttime1 = inData.LostTime1;
                existingItem.Mtext1 = inData.Mtext1;

                // 儲存變更
                await _context.SaveChangesAsync();

                var result = new BillLossReportMaintDTOout
                {
                    Message = "更新成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new BillLossReportMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<BillLossReportMaintDTOout>> SubmitBLRM(BillLossReportMaintDTOin01 inData)
        {
            try
            {
            }
            catch (Exception ex)
            {

            }

            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidBLRM(BillLossReportMaintDTOin01 inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }
}

public class BillLossReportMaintDTOin01  //整批喪失票據表單資料維護
{
    [Display(Name = "聲請人")]
    public string? Claimant { get; set; }

    [Display(Name = "統一編號")]
    public string? Uno { get; set; }

    [Display(Name = "郵遞區號")]
    public string? Zone { get; set; }

    [Display(Name = "電話")]
    public string? Phone { get; set; }

    [Display(Name = "傳真")]
    public string? Fax { get; set; }

    [Display(Name = "職業")]
    public string? Occupation { get; set; }

    [Display(Name = "營業所")]
    public string? Address { get; set; }

    [Display(Name = "電子郵件")]
    public string? Email { get; set; }

    [Display(Name = "法定代理人")]
    public string? Agent { get; set; }

    [Display(Name = "具狀人")]
    public string? Lawsuit { get; set; }


    //分區資料維護
    [Display(Name = "送達代收人")]
    public string? Notifier { get; set; }

    [Display(Name = "送達處所")]
    public string? Address2 { get; set; }

    [Display(Name = "送達處電話")]
    public string? Phone2 { get; set; }

    [Display(Name = "送達處分機")]
    public string? Extension { get; set; }

    [Display(Name = "喪失日期")]
    public string? Lostdate1 { get; set; }

    [Display(Name = "銀行代號")]
    public string? BankId1 { get; set; }
}

public class BillLossReportMaintDTOin02 //掛失止付通知書
{
    [Display(Name = "票據喪失經過日期")]
    public string? LostDate2 { get; set; }

    [Display(Name = "票據喪失經過時間")]
    public string? LostTime2 { get; set; }

    [Display(Name = "票據喪失經過地點")]
    public string? Mtext2 { get; set; }

    [Display(Name = "備註")]
    public string? Mtext3 { get; set; }
}

public class BillLossReportMaintDTOin03 //遺失票據申報書
{
    [Display(Name = "票據喪失經過日期")]
    public string? LostDate1 { get; set; }

    [Display(Name = "票據喪失經過時間")]
    public string? LostTime1 { get; set; }

    [Display(Name = "票據喪失經過地點")]
    public string? Mtext1 { get; set; }
}
//public class BillLossReportMaintDTOin_D //民事聲請除權判決狀
//{

//} 

public class BillLossReportMaintDTOout
{
    [Display(Name = "訊息")]
    public string Message { get; set; }
}


