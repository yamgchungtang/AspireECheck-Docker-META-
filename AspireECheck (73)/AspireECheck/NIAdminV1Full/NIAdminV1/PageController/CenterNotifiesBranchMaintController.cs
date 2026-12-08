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
    public class CenterNotifiesBranchMaintController : NIController //中心主管_覆核放行_業務通訊放行_中心通知分行維護
    {
        private readonly MegaContext _context;

        public CenterNotifiesBranchMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<CenterNotifiesBranchMaintDTOin>>> InitialCNBM()
        {
            List<CenterNotifiesBranchMaintDTOin> rtnList = new List<CenterNotifiesBranchMaintDTOin>();
            int i = 1;
            try
            {
                var dataList = await _context.DisplaymessageCentrals.OrderBy(a => a.Code).ToListAsync();
                foreach(var item in dataList)
                {
                    var dtoin = new CenterNotifiesBranchMaintDTOin()
                    {
                        Id = i.ToString(),
                        Code = item.Code,
                        Message = item.Message,
                        Status = item.Status
                    };
                    rtnList.Add(dtoin);
                    i++;
                }
            }
            catch(Exception ex)
            {
            }
            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<CenterNotifiesBranchMaintDTOout>> SubmitCNBM(CenterNotifiesBranchMaintDTOin inData)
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
        public async Task<ActionResult<CenterNotifiesBranchMaintDTOout>> InsertCNBM(CenterNotifiesBranchMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 檢查代碼是否已存在
                var codeExists = await _context.DisplaymessageCentrals.AnyAsync(a => a.Code == inData.Code);
                if (codeExists)
                {
                    return Conflict("代碼已存在");  // 返回409 Conflict，表示資源衝突
                }

                // 創建新項目
                var newItem = new DisplaymessageCentral
                {
                    Code = inData.Code,
                    Message = inData.Message,
                    Status = "1"
                };

                // 添加並保存
                _context.DisplaymessageCentrals.Add(newItem);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CenterNotifiesBranchMaintDTOout
                {
                    Message = "保存成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new CenterNotifiesBranchMaintDTOout
                {
                    Message = "保存失敗：" + ex.Message
                });
            }
        }

        [HttpPut]
        public async Task<ActionResult<CenterNotifiesBranchMaintDTOout>> UpdateCNBM(CenterNotifiesBranchMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要更新的項目
                var existingItem = await _context.DisplaymessageCentrals
                    .FirstOrDefaultAsync(a => a.Code == inData.Code);

                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");  // 返回404 NotFound
                }

                // 更新項目資料
                existingItem.Code = inData.Code;
                existingItem.Message = inData.Message;
                existingItem.Status = inData.Status;

                // 保存更改
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CenterNotifiesBranchMaintDTOout
                {
                    Message = "更新成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new CenterNotifiesBranchMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpDelete]
        public async Task<ActionResult<CenterNotifiesBranchMaintDTOout>> DeleteCNBM(CenterNotifiesBranchMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要刪除的項目
                var itemToDelete = await _context.DisplaymessageCentrals
                    .FirstOrDefaultAsync(a => a.Code == inData.Code);

                if (itemToDelete == null)
                {
                    return NotFound("找不到要刪除的記錄");  // 返回404 NotFound
                }

                // 刪除項目
                _context.DisplaymessageCentrals.Remove(itemToDelete);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new CenterNotifiesBranchMaintDTOout
                {
                    Message = "刪除成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new CenterNotifiesBranchMaintDTOout
                {
                    Message = "刪除失敗：" + ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidCNBM(CenterNotifiesBranchMaintDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }
}

public class CenterNotifiesBranchMaintDTOin
{
    [Display(Name = "序號")]
    public string? Id { get; set; }

    [Display(Name = "分行別")]
    public string? Code { get; set; }

    [Display(Name = "訊息")]
    public string? Message { get; set; }

    [Display(Name = "顯示狀態")]
    public string? Status { get; set; }
}

public class CenterNotifiesBranchMaintDTOout
{
    [Display(Name = "訊息")]
    public string Message { get; set; }
}


