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

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class CourtLoginMaintController : NIController //中心主管_作業管理_訊息文字維護_管轄法院登錄維護
    {
        private readonly MegaContext _context;

        public CourtLoginMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<CourtLoginMaintDTOin>>> InitialCLM()
        {
            List<CourtLoginMaintDTOin> rtnList = new List<CourtLoginMaintDTOin>();
            try
            {
                var dataList = await _context.CourtErrorcodes.OrderBy(a => a.CourtId).ToListAsync();
                foreach(var item in dataList)
                {
                    var dtoin = new CourtLoginMaintDTOin()
                    {
                        Court_Id = item.CourtId,
                        Court_Name = item.CourtName,
                        Court_Addr = item.CourtAddr,
                        Court_Phone = item.CourtPhone,
                        Police_Id = item.PoliceId,
                        Zone = item.Zone
                    };
                    rtnList.Add(dtoin);
                }
            }
            catch(Exception ex)
            {
            }
            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<CourtLoginMaintDTOout>> SubmitCLM(CourtLoginMaintDTOin inData)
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
        public async Task<ActionResult<CourtLoginMaintDTOout>> InsertCLM(CourtLoginMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Court_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 檢查代碼是否已存在
                var codeExists = await _context.CourtErrorcodes.AnyAsync(a => a.CourtId == inData.Court_Id);
                if (codeExists)
                {
                    return Conflict("代碼已存在");  // 返回409 Conflict，表示資源衝突
                }


                // 創建新項目
                var newItem = new CourtErrorcode
                {
                    CourtId = inData.Court_Id,
                    CourtName = inData.Court_Name,
                    CourtAddr = inData.Court_Addr,
                    CourtPhone = inData.Court_Phone,
                    PoliceId = inData.Police_Id,
                    Zone = inData.Zone
                };

                // 添加並保存
                _context.CourtErrorcodes.Add(newItem);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CourtLoginMaintDTOout
                {
                    Message = "保存成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new CourtLoginMaintDTOout
                {
                    Message = "保存失敗：" + ex.Message
                });
            }
        }

        [HttpPut]
        public async Task<ActionResult<CourtLoginMaintDTOout>> UpdateCLM(CourtLoginMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Court_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要更新的項目
                var existingItem = await _context.CourtErrorcodes
                    .FirstOrDefaultAsync(a => a.CourtId == inData.Court_Id);

                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");  // 返回404 NotFound
                }

                // 更新項目資料
                existingItem.CourtId = inData.Court_Id;
                existingItem.CourtName = inData.Court_Name;
                existingItem.CourtAddr = inData.Court_Addr;
                existingItem.CourtPhone = inData.Court_Phone;
                existingItem.PoliceId = inData.Police_Id;
                existingItem.Zone = inData.Zone;

                // 保存更改
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CourtLoginMaintDTOout
                {
                    Message = "更新成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new CourtLoginMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpDelete]
        public async Task<ActionResult<CourtLoginMaintDTOout>> DeleteCLM(CourtLoginMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Court_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要刪除的項目
                var itemToDelete = await _context.CourtErrorcodes
                    .FirstOrDefaultAsync(a => a.CourtId == inData.Court_Id);

                if (itemToDelete == null)
                {
                    return NotFound("找不到要刪除的記錄");  // 返回404 NotFound
                }

                // 刪除項目
                _context.CourtErrorcodes.Remove(itemToDelete);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CourtLoginMaintDTOout
                {
                    Message = "刪除成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new CourtLoginMaintDTOout
                {
                    Message = "刪除失敗：" + ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidCLM(CourtLoginMaintDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }
}

public class CourtLoginMaintDTOin
{
    [Display(Name = "法院代號")]
    public string? Court_Id { get; set; }

    [Display(Name = "法院名稱")]
    public string? Court_Name { get; set; }

    [Display(Name = "法院地址")]
    public string? Court_Addr { get; set; }

    [Display(Name = "法院電話")]
    public string? Court_Phone { get; set; }

    [Display(Name = "警察別")]
    public string? Police_Id { get; set; }

    [Display(Name = "區域碼 1:北2:中3:南")]
    public string? Zone { get; set; }
}

public class CourtLoginMaintDTOout
{
    /// <summary>
    /// 
    /// </summary>
    [Display(Name = "訊息")]
    public required string Message { get; set; }
}


