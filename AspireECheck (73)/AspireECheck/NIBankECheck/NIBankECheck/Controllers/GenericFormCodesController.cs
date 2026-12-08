using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 通用表單管理控制器 (Generic Form Management Controller)
    /// 提供 PDF 表單的完整 CRUD 操作，包含表單屬性、核准記錄的自動同步處理
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>讀取所有表單或指定表單（依 Id 或 FormCode）</description></item>
    ///   <item><description>新增表單及相關屬性、核准記錄</description></item>
    ///   <item><description>更新表單及自動同步子集合（listGenericFormProperties, listGenericFormApproveLogs）</description></item>
    ///   <item><description>刪除表單</description></item>
    ///   <item><description>樂觀鎖並發控制（RowRevision）</description></item>
    /// </list>
    /// <para><strong>使用技術：</strong></para>
    /// <list type="bullet">
    ///   <item>Entity Framework Core 追蹤與更新</item>
    ///   <item>CollectionSyncHelper 自動處理子集合的新增、更新、刪除</item>
    ///   <item>樂觀鎖（Timestamp/RowRevision）防止並發衝突</item>
    /// </list>
    /// <para><strong>API 路由：</strong></para>
    /// <code>POST   /api/GenericFormCodes/GetGenericForms</code>
    /// <code>GET    /api/GenericFormCodes/GetGenericForm/{id}</code>
    /// <code>GET    /api/GenericFormCodes/GetGenericFormByCode?code=xxx</code>
    /// <code>PUT    /api/GenericFormCodes/PutGenericForm/{id}</code>
    /// <code>POST   /api/GenericFormCodes/PostGenericForm</code>
    /// <code>DELETE /api/GenericFormCodes/DeleteGenericForm/{id}</code>
    /// </remarks>
    /// <example>
    /// <code>
    /// // 新增表單
    /// POST /api/GenericFormCodes/PostGenericForm
    /// {
    ///   "formCode": "FORM001",
    ///   "formName": "員工請假單",
    ///   "status": "Pending",
    ///   "listGenericFormProperties": [
    ///     { "tag": "employeeName", "value": "張三" },
    ///     { "tag": "leaveType", "value": "事假" }
    ///   ]
    /// }
    /// 
    /// // 更新表單（自動同步子集合）
    /// PUT /api/GenericFormCodes/PutGenericForm/1
    /// {
    ///   "id": 1,
    ///   "formCode": "FORM001",
    ///   "formName": "員工請假單（更新）",
    ///   "rowRevision": "AAAAAAAAAAA=",
    ///   "listGenericFormProperties": [
    ///     { "id": 10, "tag": "employeeName", "value": "李四" },  // 更新
    ///     { "id": 0, "tag": "reason", "value": "家庭事務" }      // 新增
    ///     // Id=11 的屬性將被刪除
    ///   ]
    /// }
    /// </code>
    /// </example>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class GenericFormCodesController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<GenericFormCodesController> _logger;
        /// <summary>
        /// 初始化 GenericFormCodesController
        /// </summary>
        /// <param name="context">資料庫上下文 (Database context)</param>
        public GenericFormCodesController(Identity_DbContext context, ILogger<GenericFormCodesController> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// 取得所有通用表單列表
        /// Get all generic forms
        /// </summary>
        /// <returns>表單列表 (List of generic forms)</returns>
        /// <response code="200">成功返回表單列表 (Successfully returns list of forms)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<GenericFormCode>))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<GenericFormCode>>> GetGenericForms(CancellationToken ct = default)
        {
            try
            {
                // 查詢所有表單（不包含子集合以提升效能）
                var forms = await _context.GenericFormCode
                    .AsNoTracking()  // 唯讀查詢，提升效能
                    .OrderByDescending(f => f.CreateDateTime)  // 依建立時間降序排列
                    .ToListAsync(ct);

                return Ok(forms);
            }
            catch (Exception ex)
            {
                // 記錄錯誤（這裡可整合日誌框架）
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to retrieve generic forms", details = ex.Message });
            }
        }

        /// <summary>
        /// 依 Id 取得指定通用表單
        /// Get a specific generic form by Id
        /// </summary>
        /// <param name="id">表單 Id (Form Id)</param>
        /// <returns>表單資料 (Form data)</returns>
        /// <response code="200">成功返回表單 (Successfully returns the form)</response>
        /// <response code="404">找不到表單 (Form not found)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GenericFormCode))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<GenericFormCode>> GetGenericForm(long id, CancellationToken ct = default)
        {
            try
            {
                // 驗證 Id
                if (id <= 0)
                    return BadRequest(new { error = "Invalid Id. Id must be greater than 0." });

                // 查詢表單（包含子集合）
                var genericFormCode = await _context.GenericFormCode
                    .AsNoTracking()
                    .Include(f => f.listGenericFormProperties)
                    .Include(f => f.listGenericFormApproveLogs)
                    .FirstOrDefaultAsync(f => f.Id == id, ct);

                if (genericFormCode == null)
                    return NotFound(new { error = $"Generic form with Id={id} not found." });

                return Ok(genericFormCode);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to retrieve generic form", details = ex.Message });
            }
        }

        /// <summary>
        /// 依表單編號 (FormCode) 取得指定通用表單
        /// Get a specific generic form by FormCode
        /// </summary>
        /// <param name="code">表單編號 (Form code)</param>
        /// <returns>表單資料 (Form data)</returns>
        /// <response code="200">成功返回表單 (Successfully returns the form)</response>
        /// <response code="400">無效的表單編號 (Invalid form code)</response>
        /// <response code="404">找不到表單 (Form not found)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        //[HttpGet]
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GenericFormCode))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<GenericFormCode>> GetGenericFormByCode(string code, CancellationToken ct = default)
        {
            try
            {
                // 驗證 FormCode
                if (string.IsNullOrWhiteSpace(code))
                    return BadRequest(new { error = "Form code cannot be null or empty." });

                // 查詢表單（包含子集合）
                var genericFormCode = await _context.GenericFormCode
                    .AsNoTracking()
                    .Include(f => f.listGenericFormProperties)
                    .Include(f => f.listGenericFormApproveLogs)
                    .FirstOrDefaultAsync(f => f.FormCode == code, ct);

                if (genericFormCode == null)
                    return NotFound(new { error = $"Generic form with code='{code}' not found." });

                return Ok(genericFormCode);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to retrieve generic form by code", details = ex.Message });
            }
        }

        /// <summary>
        /// 更新通用表單及其子集合
        /// Update a generic form and its child collections
        /// </summary>
        /// <param name="id">表單 Id (Form Id)</param>
        /// <param name="incoming">更新的表單資料 (Updated form data)</param>
        /// <returns>NoContent on success</returns>
        /// <remarks>
        /// <para><strong>更新邏輯：</strong></para>
        /// <list type="number">
        ///   <item><description>驗證 Id 一致性及 ModelState</description></item>
        ///   <item><description>載入現有表單（包含子集合）</description></item>
        ///   <item><description>更新父實體純量欄位</description></item>
        ///   <item><description>使用 <see cref="CollectionSyncHelper"/> 自動同步子集合：</description>
        ///     <list type="bullet">
        ///       <item><strong>新增:</strong> Id=0 的子實體會被加入</item>
        ///       <item><strong>更新:</strong> Id 存在的子實體會更新其純量欄位</item>
        ///       <item><strong>刪除:</strong> 不在 incoming 集合的子實體會被移除</item>
        ///     </list>
        ///   </item>
        ///   <item><description>樂觀鎖檢查（RowRevision）</description></item>
        ///   <item><description>儲存變更到資料庫</description></item>
        /// </list>
        /// <para><strong>⚠️ 重要事項：</strong></para>
        /// <list type="bullet">
        ///   <item>必須提供 <c>RowRevision</c> 以避免並發衝突</item>
        ///   <item>子集合若為 <c>null</c> 會被初始化為空集合</item>
        ///   <item>空集合（非 null）會刪除所有子實體</item>
        ///   <item>外鍵會自動設定為父實體 Id</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// PUT /api/GenericFormCodes/PutGenericForm/1
        /// {
        ///   "id": 1,
        ///   "formCode": "FORM001",
        ///   "formName": "Updated Name",
        ///   "rowRevision": "AAAAAAAAAAA=",  // 必要！用於樂觀鎖
        ///   "listGenericFormProperties": [
        ///     { "id": 10, "tag": "field1", "value": "updated" },  // 更新
        ///     { "id": 0, "tag": "field2", "value": "new" }        // 新增
        ///     // Id=11 會被刪除
        ///   ],
        ///   "listGenericFormApproveLogs": []  // 清空所有核准記錄
        /// }
        /// </code>
        /// </example>
        /// <response code="204">更新成功 (Update successful)</response>
        /// <response code="400">請求無效 (Invalid request)</response>
        /// <response code="404">找不到表單 (Form not found)</response>
        /// <response code="409">並發衝突 (Concurrency conflict)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutGenericForm(long id, GenericFormCode incoming, CancellationToken ct = default)
        {
            try
            {
                // 驗證 Id 一致性
                //if (id != incoming.Id)
                //    return BadRequest(new { error = $"Id mismatch. URL id={id}, body id={incoming.Id}" });

                var (success, error) = ValidationHelper.ValidateModelRecursive<GenericFormCode>(incoming);

                //if (!ModelState.IsValid)
                if (!success)
                {
                    _logger.LogWarning("Invalid model state for bank ID {Id}", id);
                    return BadRequest(ModelState);
                }

                // 驗證 Id
                if (id <= 0)
                    return BadRequest(new { error = "Invalid Id. Id must be greater than 0." });

                // 驗證 ModelState
                //if (!ModelState.IsValid)
                //    return BadRequest(ModelState);

                // 載入現有實體（包含子集合）
                var existing = await _context.GenericFormCode
                    .Include(x => x.listGenericFormProperties)
                    .Include(x => x.listGenericFormApproveLogs)
                    .FirstOrDefaultAsync(x => x.Id == id, ct);

                if (existing == null)
                    return NotFound(new { error = $"Generic form with Id={id} not found." });

                if(incoming.listGenericFormProperties!= null)
                foreach (var item in incoming.listGenericFormProperties)
                {
                    item.GenericFormCodeId = id;  // 明確設定外鍵
                }
                if (incoming.listGenericFormApproveLogs != null)
                foreach (var item in incoming.listGenericFormApproveLogs)
                {
                    item.GenericFormCodeId = id;  // 明確設定外鍵
                }

                // 更新父實體純量欄位（不包含導覽屬性）
                _context.Entry(existing).CurrentValues.SetValues(incoming);

                _context.SyncChildCollections(existing, incoming);

                // 樂觀鎖處理：設定原始 RowRevision 值
                if (incoming.RowRevision != null)
                {
                    _context.Entry(existing).Property(e => e.RowRevision).OriginalValue = incoming.RowRevision;
                }

                // 設定修改時間和修改人員
                existing.RevisionDateTime = DateTimeOffset.Now;
                existing.Revision++;

                // 初始化 incoming 的子集合（避免 null reference）
                incoming.listGenericFormProperties ??= new List<GenericFormProperty>();
                incoming.listGenericFormApproveLogs ??= new List<GenericFormApproveLog>();

                // ✅ 使用 CollectionSyncHelper 自動同步子集合
                // 會處理：新增（Id=0）、更新（Id 存在）、刪除（Id 不在 incoming）
                CollectionSyncHelper.SyncChildCollections(_context, existing, incoming, "list");

                // 儲存變更
                await _context.SaveChangesAsync(ct);

                return NoContent();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // 並發衝突：RowRevision 不一致
                if (!GenericFormCodeExists(id))
                    return NotFound(new { error = $"Generic form with Id={id} not found." });

                return Conflict(new
                {
                    error = "Concurrency conflict. The form has been modified by another user.",
                    details = ex.Message
                });
            }
            catch (DbUpdateException ex)
            {
                // 資料庫更新錯誤（例如：外鍵違反、唯一約束違反）
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Database update error", details = ex.InnerException?.Message ?? ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to update generic form", details = ex.Message });
            }
        }

        /// <summary>
        /// 新增通用表單及其子集合
        /// Create a new generic form and its child collections
        /// </summary>
        /// <param name="genericFormCode">表單資料 (Form data)</param>
        /// <returns>已建立的表單 (Created form)</returns>
        /// <remarks>
        /// <para><strong>建立邏輯：</strong></para>
        /// <list type="number">
        ///   <item><description>驗證 ModelState</description></item>
        ///   <item><description>檢查 FormCode 是否已存在（可選）</description></item>
        ///   <item><description>設定建立時間和建立人員</description></item>
        ///   <item><description>EF 自動追蹤子集合（無需手動設定外鍵）</description></item>
        ///   <item><description>儲存到資料庫</description></item>
        ///   <item><description>返回 201 Created 及 Location header</description></item>
        /// </list>
        /// <para><strong>⚠️ 注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>子集合的 Id 應為 0（會由資料庫自動產生）</item>
        ///   <item>外鍵會由 EF 自動設定</item>
        ///   <item>FormCode 應具唯一性（視資料庫限制）</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// POST /api/GenericFormCodes/PostGenericForm
        /// {
        ///   "formCode": "FORM001",
        ///   "formName": "新表單",
        ///   "status": "Pending",
        ///   "agentCode": "A001",
        ///   "listGenericFormProperties": [
        ///     { "tag": "field1", "value": "value1" },
        ///     { "tag": "field2", "value": "value2" }
        ///   ],
        ///   "listGenericFormApproveLogs": []
        /// }
        /// </code>
        /// </example>
        /// <response code="201">建立成功 (Created successfully)</response>
        /// <response code="400">請求無效 (Invalid request)</response>
        /// <response code="409">FormCode 已存在 (FormCode already exists)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(GenericFormCode))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<GenericFormCode>> PostGenericForm(GenericFormCode genericFormCode, CancellationToken ct = default)
        {
            try
            {
                // 驗證 ModelState
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                // 驗證必填欄位
                if (string.IsNullOrWhiteSpace(genericFormCode.FormCode))
                    return BadRequest(new { error = "FormCode is required." });

                if (string.IsNullOrWhiteSpace(genericFormCode.FormName))
                    return BadRequest(new { error = "FormName is required." });

                // 檢查 FormCode 是否已存在
                var exists = await _context.GenericFormCode
                    .AnyAsync(f => f.FormCode == genericFormCode.FormCode, ct);

                if (exists)
                    return Conflict(new { error = $"Form with code '{genericFormCode.FormCode}' already exists." });

                // 設定建立時間和版本號
                genericFormCode.CreateDateTime = DateTimeOffset.Now;
                genericFormCode.RevisionDateTime = DateTimeOffset.Now;
                genericFormCode.Revision = 1;

                // 設定預設狀態（如果未提供）
                if (string.IsNullOrWhiteSpace(genericFormCode.Status))
                    genericFormCode.Status = "Pending";

                // 初始化子集合（避免 null）
                genericFormCode.listGenericFormProperties ??= new List<GenericFormProperty>();
                genericFormCode.listGenericFormApproveLogs ??= new List<GenericFormApproveLog>();

                // 新增到資料庫（EF 會自動追蹤子集合）
                _context.GenericFormCode.Add(genericFormCode);
                await _context.SaveChangesAsync(ct);

                // 返回 201 Created 及 Location header
                return CreatedAtAction(
                    nameof(GetGenericForm),
                    new { id = genericFormCode.Id },
                    genericFormCode);
            }
            catch (DbUpdateException ex)
            {
                // 資料庫更新錯誤（例如：唯一約束違反）
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Database update error", details = ex.InnerException?.Message ?? ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to create generic form", details = ex.Message });
            }
        }

        /// <summary>
        /// 刪除通用表單及其所有子集合
        /// Delete a generic form and all its child collections
        /// </summary>
        /// <param name="id">表單 Id (Form Id)</param>
        /// <returns>NoContent on success</returns>
        /// <remarks>
        /// <para><strong>刪除邏輯：</strong></para>
        /// <list type="number">
        ///   <item><description>驗證 Id</description></item>
        ///   <item><description>查詢表單（不需要 Include 子集合，EF 會級聯刪除）</description></item>
        ///   <item><description>移除表單</description></item>
        ///   <item><description>EF 自動級聯刪除子集合（需在資料庫設定 Cascade Delete）</description></item>
        /// </list>
        /// <para><strong>⚠️ 重要事項：</strong></para>
        /// <list type="bullet">
        ///   <item>刪除操作無法復原</item>
        ///   <item>子集合會自動級聯刪除（需資料庫支援）</item>
        ///   <item>建議在刪除前檢查是否有相關聯資料</item>
        /// </list>
        /// </remarks>
        /// <response code="204">刪除成功 (Deleted successfully)</response>
        /// <response code="400">無效的 Id (Invalid Id)</response>
        /// <response code="404">找不到表單 (Form not found)</response>
        /// <response code="500">伺服器內部錯誤 (Internal server error)</response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteGenericForm(long id, CancellationToken ct = default)
        {
            try
            {
                // 驗證 Id
                if (id <= 0)
                    return BadRequest(new { error = "Invalid Id. Id must be greater than 0." });

                // 查詢表單（不需要 Include 子集合，級聯刪除會處理）
                var genericFormCode = await _context.GenericFormCode.FindAsync(id, ct);

                if (genericFormCode == null)
                    return NotFound(new { error = $"Generic form with Id={id} not found." });

                // 移除表單（EF 會自動級聯刪除子集合）
                _context.GenericFormCode.Remove(genericFormCode);
                await _context.SaveChangesAsync(ct);

                return NoContent();
            }
            catch (DbUpdateException ex)
            {
                // 資料庫更新錯誤（例如：外鍵違反）
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        error = "Database update error. Form may have dependencies.",
                        details = ex.InnerException?.Message ?? ex.Message
                    });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Failed to delete generic form", details = ex.Message });
            }
        }

        /// <summary>
        /// 檢查指定 Id 的表單是否存在
        /// Check if a form with the specified Id exists
        /// </summary>
        /// <param name="id">表單 Id (Form Id)</param>
        /// <returns>存在返回 true，否則返回 false (True if exists, false otherwise)</returns>
        private bool GenericFormCodeExists(long id)
        {
            return _context.GenericFormCode.Any(e => e.Id == id);
        }
    }
}