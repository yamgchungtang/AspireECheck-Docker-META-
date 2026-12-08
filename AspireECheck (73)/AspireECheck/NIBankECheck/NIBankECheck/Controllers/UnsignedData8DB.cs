using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentFTP.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 未簽章資料（八位數代碼）管理 API 控制器
    /// 提供未簽章資料記錄的完整 CRUD 操作，包含複雜的查詢篩選功能。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>查詢所有未簽章資料記錄</description></item>
    ///   <item><description>依 ID 或受款行代碼查詢單筆或多筆未簽章資料</description></item>
    ///   <item><description>設定未簽章資料的處理日期和處理狀態</description></item>
    ///   <item><description>更新未簽章資料（含子集合自動同步）</description></item>
    ///   <item><description>新增和刪除未簽章資料記錄</description></item>
    ///   <item><description>依多重條件進行高級查詢篩選</description></item>
    /// </list>
    /// <para><strong>技術特點：</strong></para>
    /// <list type="bullet">
    ///   <item>完整的 RESTful API 設計</item>
    ///   <item>支援非同步操作，確保高效能</item>
    ///   <item>完整的錯誤處理和日誌記錄</item>
    ///   <item>支援並行控制和衝突檢測</item>
    ///   <item>彈性的查詢篩選條件（日期範圍、代碼、檔案名稱等）</item>
    /// </list>
    /// <para><strong>API 路由：</strong></para>
    /// <para>所有端點使用 <c>/api/UnsignedData8DBs/{action}</c> 格式的路由</para>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class UnsignedData8DBsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<UnsignedData8DBsController> _logger;

        /// <summary>
        /// 初始化 UnsignedData8DBsController 的新執行個體
        /// </summary>
        /// <param name="context">資料庫內容實例</param>
        /// <param name="logger">日誌記錄器實例</param>
        public UnsignedData8DBsController(Identity_DbContext context, ILogger<UnsignedData8DBsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// 取得所有未簽章資料記錄
        /// </summary>
        /// <returns>包含所有未簽章資料記錄的清單</returns>
        /// <response code="200">成功取得未簽章資料清單</response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<UnsignedData8DB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<UnsignedData8DB>>> GetUnsignedData8DBs()
        {
            _logger.LogInformation("Retrieving all UnsignedData8DB records");
            return Ok(await _context.UnsignedData8DBs.ToListAsync());
        }
        [HttpGet]
        /// <summary>
        /// 依 ID 取得單筆未簽章資料
        /// </summary>
        /// <param name="id">未簽章資料的唯一識別碼</param>
        /// <returns>指定 ID 的未簽章資料記錄</returns>
        /// <response code="200">成功取得未簽章資料</response>
        /// <response code="404">找不到指定 ID 的未簽章資料</response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(UnsignedData8DB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UnsignedData8DB>> GetUnsignedData8DB(long id)
        {
            _logger.LogInformation("Retrieving UnsignedData8DB with ID: {Id}", id);
            
            var unsignedData8DB = await _context.UnsignedData8DBs.Include(x => x.ListUnsignedData8DBProcesseds) .FirstOrDefaultAsync(x=>x.Id == id);

            if (unsignedData8DB == null)
            {
                _logger.LogWarning("UnsignedData8DB with ID {Id} not found", id);
                return NotFound(new { error = "UnsignedData8DB not found", id });
            }

            return Ok(unsignedData8DB);
        }

        /// <summary>
        /// 依受款行代碼查詢未簽章資料
        /// </summary>
        /// <param name="payeeBKCod">受款行代碼（支援前綴比對）</param>
        /// <returns>符合指定受款行代碼的未簽章資料清單</returns>
        /// <response code="200">成功取得未簽章資料清單</response>
        /// <response code="404">找不到符合的未簽章資料</response>
        /// <response code="500">伺服器內部錯誤</response>
        [HttpGet("{payeeBKCod}")]
        [ProducesResponseType(typeof(IEnumerable<UnsignedData8DB>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<UnsignedData8DB>>> GetUnsignedData8DBByPayeeBKCod(string payeeBKCod)
        {
            _logger.LogInformation("Retrieving UnsignedData8DB with PayeeBKCod: {Code}", payeeBKCod);
            try
            {
                var unsignedData8DB = await _context.UnsignedData8DBs.Include(x => x.ListUnsignedData8DBProcesseds).Where(e => e.payeeBkCod.StartsWith(payeeBKCod)).ToListAsync();

                if (unsignedData8DB == null || !unsignedData8DB.Any())
                {
                    _logger.LogWarning("unsignedData8DB with code {Code} not found", payeeBKCod);
                    return NotFound(new { error = "unsignedData8DB not found", payeeBKCod });
                }

                return Ok(unsignedData8DB);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving \"unsignedData8DB with code {Code}", payeeBKCod);
                return StatusCode(500, new { error = "An error occurred while retrieving \"unsignedData8DB", details = ex.Message });
            }
        }
  
        /// <summary>
        /// 依受款行代碼設定處理日期和處理狀態
        /// </summary>
        /// <param name="payeeBKCod">受款行代碼</param>
        /// <param name="processDate">處理日期時間</param>
        /// <param name="processStatus">處理狀態</param>
        /// <returns>更新後的未簽章資料記錄</returns>
        /// <response code="200">成功更新處理資訊</response>
        /// <response code="404">找不到指定代碼的未簽章資料</response>
        [HttpGet]
        [ProducesResponseType(typeof(UnsignedData8DB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UnsignedData8DB>> SetUnsignedData8DBByPayeeBKCod(string payeeBKCod, DateTimeOffset? processDate,string? processStatus)
        {
            _logger.LogInformation("Setting ProcessDate for payeeBKCod {Code}: processDate={Begin}}",
                payeeBKCod, processDate);
            
            var unsignedData8DB = await _context.UnsignedData8DBs.FirstOrDefaultAsync(e => e.payeeBkCod == payeeBKCod);

            // 明確檢查 null（避免使用預覽中的 null-conditional assignment）
            if (unsignedData8DB == null)
            {
                _logger.LogWarning("UnsignedData8DB with code {Code} not found", payeeBKCod);
                return NotFound(new { error = "UnsignedData8DB not found", payeeBKCod });
            }

            // 指派並儲存變更
            unsignedData8DB.ProcessDate = processDate;
            unsignedData8DB.ProcessStatus = processStatus;

            await _context.SaveChangesAsync();

            return Ok(unsignedData8DB);
        }

        /// <summary>
        /// 更新指定 ID 的未簽章資料
        /// </summary>
        /// <param name="id">未簽章資料的唯一識別碼</param>
        /// <param name="unsignedData8DB">更新的未簽章資料物件</param>
        /// <returns>更新結果</returns>
        /// <response code="200">成功更新未簽章資料</response>
        /// <response code="400">請求資料驗證失敗或 ID 不匹配</response>
        /// <response code="404">找不到指定 ID 的未簽章資料</response>
        /// <response code="409">並行衝突，資料已被其他使用者修改</response>
        /// <response code="500">伺服器內部錯誤</response>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutUnsignedData8DB(long id, UnsignedData8DB unsignedData8DB)
        {
            // 1. 驗證 ID 是否匹配
            if (id != unsignedData8DB.Id)
            {
                _logger.LogWarning("ID mismatch: URL ID {UrlId} != Body ID {BodyId}", id, unsignedData8DB.Id);
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = unsignedData8DB.Id });
            }

            // 2. 載入現有實體（必須 Include 子集合，否則下面第 4 步的 SyncChildCollections
            // 會把 existingList 當成 null、existingById 當成空字典，導致每次 PUT 都把 incoming
            // 的子集合項目全部當「新增」插入，既有的舊子表列既不會更新也不會刪除、只會被晾在旁邊
            // ——同一筆父資料重複 PUT 幾次，子表就會插入幾次重複的列。2026-10-23 修正：原本這裡沒有
            // Include，下面第 4 步的註解也因此誤判成「這個型別沒有子集合、呼叫是 no-op」。
            var existing = await _context.UnsignedData8DBs
                .Include(x => x.ListUnsignedData8DBProcesseds)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (existing == null)
            {
                _logger.LogWarning("unsignedData8DB with ID {Id} not found", id);
                return NotFound(new { error = "unsignedData8DB not found", id });
            }

            try
            {
                // 驗證模型狀態
                var (success, error) = ValidationHelper.ValidateModelRecursive<UnsignedData8DB>(unsignedData8DB);

                //if (!ModelState.IsValid)
                if (!success)
                {
                    _logger.LogWarning("Invalid model state for UnsignedData8DB ID {Id}", id);
                    return BadRequest(ModelState);
                }
             

                // 3. 更新父實體的純量屬性（不包含導覽屬性）
                _context.Entry(existing).CurrentValues.SetValues(unsignedData8DB);

                // 4. 使用 CollectionSyncHelper 同步子集合。UnsignedData8DB 其實是有子集合
                // ListUnsignedData8DBProcesseds 的（跟 SubmitReturnedDB/RetrieveReturnDB 用同一套
                // HasMany/WithOne/HasForeignKey 設定）——上面原本說「這裡呼叫是 no-op」的註解是錯的，
                // CollectionSyncHelper.SyncChildCollections 比對子集合屬性名稱用的是
                // StartsWith("list", OrdinalIgnoreCase)，「List」前綴一樣會比對到；修正重點其實是上面
                // 第 2 步補上的 .Include(...)，沒有它 SyncChildCollections 就等於在對一個空集合做同步。
                _context.SyncChildCollections(existing, unsignedData8DB);

                // 5. 儲存變更到資料庫
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully updated unsignedData8DB {Id} ", id);

                // 6. 回傳更新後的實體（包含子集合）
                return Ok(new 
                { 
                    message = "unsignedData8DB updated successfully",
                    data = existing
                });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // 處理並行衝突
                _logger.LogError(ex, "Concurrency conflict while updating unsignedData8DB {Id}", id);
                
                if (!UnsignedData8DBExists(id))
                {
                    return NotFound(new { error = "unsignedData8DB was deleted by another user", id });
                }
                else
                {
                    return Conflict(new 
                    { 
                        error = "Concurrency conflict",
                        message = "The record was modified by another user. Please reload and try again.",
                        id 
                    });
                }
            }
            catch (Exception ex)    
            {
                // 記錄錯誤
                _logger.LogError(ex, "Error updating unsignedData8DB {Id}", id);
                
                // 2026-10-23 新增 innerException: DbUpdateException 自己的 ex.Message 固定是
                // 「An error occurred while saving the entity changes. See the inner exception for
                // details.」，真正的根本原因（例如外鍵限制、欄位型別不符）都在 ex.InnerException，
                // 原本沒有回傳這個欄位，ApiTestClient 端收到的錯誤訊息永遠只有這句沒有實際意義的話，
                // 無從判斷真正失敗原因。純粹新增一個診斷欄位，不影響既有行為。
                return StatusCode(500, new 
                { 
                    error = "An error occurred while updating the unsignedData8DB",
                    details = ex.Message,
                    innerException = ex.InnerException?.Message
                });
            }
        }

        /// <summary>
        /// 新增未簽章資料記錄
        /// </summary>
        /// <param name="unsignedData8DB">要新增的未簽章資料物件</param>
        /// <returns>新建立的未簽章資料記錄</returns>
        /// <response code="201">成功建立未簽章資料</response>
        /// <response code="400">請求資料驗證失敗</response>
        [HttpPost]
        [ProducesResponseType(typeof(UnsignedData8DB), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UnsignedData8DB>> PostUnsignedData8DB(UnsignedData8DB unsignedData8DB)
        {
            //if (!ModelState.IsValid)
            //{
            //    return BadRequest(ModelState);
            //}

            // 驗證模型狀態
            var (success, error) = ValidationHelper.ValidateModelRecursive<UnsignedData8DB>(unsignedData8DB);

            //if (!ModelState.IsValid)
            if (!success)
            {
                _logger.LogWarning("Invalid model state for UnsignedData8DB");
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Creating new unsignedData8DB with payeeBkCod {Code}", unsignedData8DB.payeeBkCod);

            _context.UnsignedData8DBs.Add(unsignedData8DB);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created UnsignedData8DB with ID {Id}", unsignedData8DB.Id);

            return CreatedAtAction(nameof(GetUnsignedData8DB), new { id = unsignedData8DB.Id }, unsignedData8DB);
        }

        /// <summary>
        /// 刪除指定 ID 的未簽章資料
        /// </summary>
        /// <param name="id">要刪除的未簽章資料唯一識別碼</param>
        /// <returns>刪除操作結果</returns>
        /// <response code="200">成功刪除未簽章資料</response>
        /// <response code="404">找不到指定 ID 的未簽章資料</response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteUnsignedData8DB(long id)
        {
            _logger.LogInformation("Attempting to delete UnsignedData8DB with ID {Id}", id);

            var unsignedData8DB = await _context.UnsignedData8DBs.FindAsync(id);
            if (unsignedData8DB == null)
            {
                _logger.LogWarning("UnsignedData8DB with ID {Id} not found for deletion", id);
                return NotFound(new { error = "UnsignedData8DB not found", id });
            }

            _context.UnsignedData8DBs.Remove(unsignedData8DB);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted UnsignedData8DB with ID {Id}", id);

            return Ok(new { message = "UnsignedData8DB deleted successfully", id });
        }


        /// <summary>
        /// 依多重條件查詢未簽章資料
        /// </summary>
        /// <param name="unsignedData8DBQuery">查詢條件物件，包含處理日期範圍、接收日期範圍、受款行代碼、清算檔案等篩選條件</param>
        /// <returns>符合查詢條件的未簽章資料清單</returns>
        /// <response code="200">成功取得查詢結果</response>
        /// <response code="400">查詢過程發生錯誤</response>
        [HttpPost]
        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheckLocal(CheckInfo6_1 checkinfo)
        public async Task<ActionResult<List<UnsignedData8DB>>> QueryUnsignedData8DB(UnsignedData8DBQuery unsignedData8DBQuery)
        {
            List<UnsignedData8DB> listUnsignedData8DB = new();
            try
            {
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version
                var query = _context.UnsignedData8DBs.Include(x => x.ListUnsignedData8DBProcesseds).AsNoTracking() 
                  .AsQueryable();
                if (unsignedData8DBQuery.ProcessDateBegin != null)
                   query = query.Where(c => (c.ProcessDate != null && c.ProcessDate >= unsignedData8DBQuery.ProcessDateBegin));

                if (unsignedData8DBQuery.ProcessDateEnd != null)
                    query = query.Where(c => (c.ProcessDate != null && c.ProcessDate <= unsignedData8DBQuery.ProcessDateEnd));

                if (unsignedData8DBQuery.ReceiveDateBegin != null)
                    query = query.Where(c => (c.ReceiveDate != null && c.ReceiveDate >= unsignedData8DBQuery.ReceiveDateBegin));

                if (unsignedData8DBQuery.ReceiveDateEnd != null)
                    query = query.Where(c => (c.ReceiveDate != null && c.ReceiveDate <= unsignedData8DBQuery.ReceiveDateEnd));

                if (unsignedData8DBQuery.payeeBkCod != null)
                    query = query.Where(c => c.payeeBkCod.StartsWith(unsignedData8DBQuery.payeeBkCod));

                if (unsignedData8DBQuery.prsnClrgD != null)
                    query = query.Where(c => c.prsnClrgD == unsignedData8DBQuery.prsnClrgD);

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.prsnClrgFile))
                    query = query.Where(c => c.prsnClrgFile.StartsWith(unsignedData8DBQuery.prsnClrgFile));

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.prsnClrgFileTime))
                    query = query.Where(e => e.prsnClrgFileTime.StartsWith(unsignedData8DBQuery.prsnClrgFileTime) );

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.prsnClrgFTP))
                    query = query.Where(c => c.prsnClrgFTP.StartsWith(unsignedData8DBQuery.prsnClrgFTP));

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.prsnClrgN))
                    query = query.Where(c => c.prsnClrgN.Equals(unsignedData8DBQuery.prsnClrgN));

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.prsnClrgTotal))
                    query = query.Where(c => c.prsnClrgTotal.Equals(unsignedData8DBQuery.prsnClrgTotal));

                if (!string.IsNullOrEmpty(unsignedData8DBQuery.comment))
                    query = query.Where(c => c.comment.Contains(unsignedData8DBQuery.comment));


                listUnsignedData8DB = await query.ToListAsync();

                return Ok(listUnsignedData8DB);
          
            }
            catch (Exception ex)
            {
                        return BadRequest(listUnsignedData8DB);
            }
        }

        /// <summary>
        /// 檢查指定 ID 的未簽章資料是否存在
        /// </summary>
        /// <param name="id">未簽章資料的唯一識別碼</param>
        /// <returns>如果存在則傳回 true，否則傳回 false</returns>
        private bool UnsignedData8DBExists(long id)
        {
            return _context.UnsignedData8DBs.Any(e => e.Id == id);
        }
    }
}
