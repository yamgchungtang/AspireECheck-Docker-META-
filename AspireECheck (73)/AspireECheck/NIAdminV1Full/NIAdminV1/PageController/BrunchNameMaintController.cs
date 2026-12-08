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
    public class BrunchNameMaintController : NIController //中心主管_作業管理_訊息文字維護_提示行代碼名稱維護
    {
        private readonly MegaContext _context;

        public BrunchNameMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<BrunchNameMaintDTOin>>> InitialBNM()
        {
            List<BrunchNameMaintDTOin> rtnList = new List<BrunchNameMaintDTOin>();
            try
            {
                var dataList = await _context.Bankid2s.OrderBy(a => a.BankId).ToListAsync();
                foreach(var item in dataList)
                {
                    var dtoin = new BrunchNameMaintDTOin()
                    {
                        Bank_Id = item.BankId,
                        BankName = item.BankName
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
        public async Task<ActionResult<BrunchNameMaintDTOout>> SubmitBNM(BrunchNameMaintDTOin inData)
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
        public async Task<ActionResult<BrunchNameMaintDTOout>> InsertBNM(BrunchNameMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Bank_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 檢查代碼是否已存在
                var codeExists = await _context.Bankid2s.AnyAsync(a => a.BankId == inData.Bank_Id);
                if (codeExists)
                {
                    return Conflict("代碼已存在");  // 返回409 Conflict，表示資源衝突
                }


                // 創建新項目
                var newItem = new Bankid2
                {
                    BankId = inData.Bank_Id,
                    BankName = inData.BankName
                };

                // 添加並保存
                _context.Bankid2s.Add(newItem);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new BrunchNameMaintDTOout
                {
                    Message = "保存成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new BrunchNameMaintDTOout
                {
                    Message = "保存失敗：" + ex.Message
                });
            }
        }

        [HttpPut]
        public async Task<ActionResult<BrunchNameMaintDTOout>> UpdateBNM(BrunchNameMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Bank_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要更新的項目
                var existingItem = await _context.Bankid2s
                    .FirstOrDefaultAsync(a => a.BankId == inData.Bank_Id);

                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");  // 返回404 NotFound
                }

                // 更新項目資料
                existingItem.BankId = inData.Bank_Id;
                existingItem.BankName = inData.BankName;

                // 保存更改
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new BrunchNameMaintDTOout
                {
                    Message = "更新成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new BrunchNameMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpDelete]
        public async Task<ActionResult<BrunchNameMaintDTOout>> DeleteBNM(BrunchNameMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Bank_Id))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要刪除的項目
                var itemToDelete = await _context.Bankid2s
                    .FirstOrDefaultAsync(a => a.BankId == inData.Bank_Id);

                if (itemToDelete == null)
                {
                    return NotFound("找不到要刪除的記錄");  // 返回404 NotFound
                }

                // 刪除項目
                _context.Bankid2s.Remove(itemToDelete);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new BrunchNameMaintDTOout
                {
                    Message = "刪除成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new BrunchNameMaintDTOout
                {
                    Message = "刪除失敗：" + ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidBNM(BrunchNameMaintDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }
}

public class BrunchNameMaintDTOin
{
    [Display(Name = "序號")]
    public string? Bank_Id { get; set; }

    [Display(Name = "代碼")]
    public string? BankName { get; set; }
}

public class BrunchNameMaintDTOout
{
    [Display(Name = "訊息")]
    public string Message { get; set; }
}


