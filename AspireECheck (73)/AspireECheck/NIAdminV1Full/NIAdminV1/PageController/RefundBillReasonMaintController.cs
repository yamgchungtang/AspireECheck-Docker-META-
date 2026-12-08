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
    public class RefundBillReasonMaintController : NIController //中心主管_作業管理_訊息文字維護_退票理由維護
    {
        private readonly MegaContext _context;

        public RefundBillReasonMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<RefundBillReasonMaintDTOin>>> InitialRBRM()
        {
            List<RefundBillReasonMaintDTOin> rtnList = new List<RefundBillReasonMaintDTOin>();
            try
            {
                var dataList = await _context.RejectErrorcodes.OrderBy(a => a.Seqno).ToListAsync();
                foreach(var item in dataList)
                {
                    var dtoin = new RefundBillReasonMaintDTOin()
                    {
                        Id = item.Seqno,
                        Code = item.Code,
                        Message = item.Message,
                        GroupA = item.Groupa,
                        GroupB = item.Groupb,
                        GroupC = item.Groupc,
                        GroupG = item.Groupg,
                        GroupH = item.Grouph,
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
        public async Task<ActionResult<RefundBillReasonMaintDTOout>> SubmitRBRM(RefundBillReasonMaintDTOin inData)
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
        public async Task<ActionResult<RefundBillReasonMaintDTOout>> InsertRBRM(RefundBillReasonMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 檢查代碼是否已存在
                var codeExists = await _context.RejectErrorcodes.AnyAsync(a => a.Code == inData.Code);
                if (codeExists)
                {
                    return Conflict("代碼已存在");  // 返回409 Conflict，表示資源衝突
                }

                // 獲取新的序列號
                int newSeqno;
                var maxSeqno = await _context.RejectErrorcodes.MaxAsync(a => (int?)a.Seqno) ?? 0;
                newSeqno = maxSeqno + 1;

                // 創建新項目
                var newItem = new RejectErrorcode
                {
                    Seqno = newSeqno,
                    Code = inData.Code,
                    Message = inData.Message,
                    Groupa = inData.GroupA,
                    Groupb = inData.GroupB,
                    Groupc = inData.GroupC,
                    Groupg = inData.GroupG,
                    Grouph = inData.GroupH
                };

                // 添加並保存
                _context.RejectErrorcodes.Add(newItem);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new RefundBillReasonMaintDTOout
                {
                    Message = "保存成功"
                };
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new RefundBillReasonMaintDTOout
                {
                    Message = "保存失敗：" + ex.Message
                });
            }
        }

        [HttpPut]
        public async Task<ActionResult<RefundBillReasonMaintDTOout>> UpdateRBRM(RefundBillReasonMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要更新的項目
                var existingItem = await _context.RejectErrorcodes
                    .FirstOrDefaultAsync(a => a.Code == inData.Code);

                if (existingItem == null)
                {
                    return NotFound("找不到要更新的記錄");  // 返回404 NotFound
                }

                // 更新項目資料
                existingItem.Message = inData.Message;
                existingItem.Groupa = inData.GroupA;
                existingItem.Groupb = inData.GroupB;
                existingItem.Groupc = inData.GroupC;
                existingItem.Groupg = inData.GroupG;
                existingItem.Grouph = inData.GroupH;

                // 保存更改
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new RefundBillReasonMaintDTOout
                {
                    Message = "更新成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new RefundBillReasonMaintDTOout
                {
                    Message = "更新失敗：" + ex.Message
                });
            }
        }

        [HttpDelete]
        public async Task<ActionResult<RefundBillReasonMaintDTOout>> DeleteRBRM(RefundBillReasonMaintDTOin inData)
        {
            // 檢查輸入參數
            if (inData == null || string.IsNullOrEmpty(inData.Code))
            {
                return BadRequest("輸入數據無效");
            }

            try
            {
                // 查找要刪除的項目
                var itemToDelete = await _context.RejectErrorcodes
                    .FirstOrDefaultAsync(a => a.Code == inData.Code);

                if (itemToDelete == null)
                {
                    return NotFound("找不到要刪除的記錄");  // 返回404 NotFound
                }

                // 刪除項目
                _context.RejectErrorcodes.Remove(itemToDelete);
                await _context.SaveChangesAsync();

                // 返回成功結果
                var result = new RefundBillReasonMaintDTOout
                {
                    Message = "刪除成功"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {

                return StatusCode(500, new RefundBillReasonMaintDTOout
                {
                    Message = "刪除失敗：" + ex.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidRBRM(RefundBillReasonMaintDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }
    }
}

public class RefundBillReasonMaintDTOin
{
    [Display(Name = "序號")]
    public int? Id { get; set; }

    [Display(Name = "代碼")]
    public string? Code { get; set; }

    [Display(Name = "訊息")]
    public string? Message { get; set; }

    [Display(Name = "類別一")]
    public string? GroupA { get; set; }

    [Display(Name = "類別二")]
    public string? GroupB { get; set; }

    [Display(Name = "類別三")]
    public string? GroupC { get; set; }

    [Display(Name = "類別七")]
    public string? GroupG { get; set; }

    [Display(Name = "類別八")]
    public string? GroupH { get; set; }
}

public class RefundBillReasonMaintDTOout
{
    [Display(Name = "序號")]
    public int Seqno { get; set; }

    [Display(Name = "代碼")]
    public string Code { get; set; }

    [Display(Name = "訊息")]
    public string Message { get; set; }

    [Display(Name = "類別")]
    public string Group { get; set; }
}


