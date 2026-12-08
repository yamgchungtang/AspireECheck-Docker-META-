using FeelSharp;
using AutoMapper;
using FluentFTP.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NIECheckCommon.Common;
using NIECheckCommon.Data;
using NIECheckCommon.Models;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 銀行資訊管理 API Controller
    /// 提供銀行資訊記錄的完整 CRUD 操作，包含子集合（別名）的自動同步功能。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>查詢所有銀行資訊</description></item>
    ///   <item><description>依 ID 或代碼查詢單筆銀行資訊</description></item>
    ///   <item><description>設定銀行結算時間</description></item>
    ///   <item><description>更新銀行資訊（含別名集合自動同步）</description></item>
    ///   <item><description>新增和刪除銀行資訊</description></item>
    /// </list>
    /// <para><strong>技術特點：</strong></para>
    /// <list type="bullet">
    ///   <item>使用 <see cref="CollectionSyncHelper"/> 自動同步子集合</item>
    ///   <item>支援並行控制和衝突處理</item>
    ///   <item>完整的錯誤處理和日誌記錄</item>
    ///   <item>RESTful API 設計</item>
    /// </list>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BankInfoDBsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<BankInfoDBsController> _logger;
        private readonly IMapper _mapper;
        private readonly BranchDataService _branchDataService;

        public BankInfoDBsController(
            Identity_DbContext context,
            ILogger<BankInfoDBsController> logger,
            IMapper mapper,
            BranchDataService branchDataService)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _branchDataService = branchDataService;
        }

        /// <summary>
        /// 取得所有銀行資訊記錄
        /// </summary>
        /// <returns>銀行資訊記錄的完整清單</returns>
        /// <response code="200">成功回傳銀行資訊清單</response>
        /// <remarks>
        /// GET: api/BankInfoDBs/GetBankInfoDBs
        /// 
        /// 回傳資料庫中所有的銀行資訊記錄，不包含子集合（別名）。
        /// </remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<BankInfoDB>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoDBs(CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving all bank information records");
            return Ok(await _context.BankInfoDBs.ToListAsync(ct));
        }

        /// <summary>
        /// 依 ID 取得單筆銀行資訊記錄
        /// </summary>
        /// <param name="id">銀行資訊記錄的唯一識別碼</param>
        /// <returns>指定 ID 的銀行資訊記錄</returns>
        /// <response code="200">成功回傳銀行資訊</response>
        /// <response code="404">找不到指定 ID 的記錄</response>
        /// <remarks>
        /// GET: api/BankInfoDBs/GetBankInfoDB/5
        /// 
        /// 根據資料庫主鍵 ID 查詢單筆銀行資訊。
        /// </remarks>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BankInfoDB>> GetBankInfoDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving bank information with ID: {Id}", id);
            
            var bankInfoDB = await _context.BankInfoDBs.Include(e=>e.listAliasDB).FirstOrDefaultAsync(x=>x.Id == id, ct);

            if (bankInfoDB == null)
            {
                _logger.LogWarning("Bank information with ID {Id} not found", id);
                return NotFound(new { error = "Bank information not found", id });
            }

            return Ok(bankInfoDB);
        }

        /// <summary>
        /// 依銀行代碼取得銀行資訊記錄
        /// </summary>
        /// <param name="code">銀行代碼（7位數，例如：0170089）</param>
        /// <returns>符合代碼的銀行資訊記錄</returns>
        /// <response code="200">成功回傳銀行資訊</response>
        /// <response code="404">找不到指定代碼的記錄</response>
        /// <remarks>
        /// GET: api/BankInfoDBs/GetBankInfoByCode?code=0170089
        /// 
        /// 根據銀行代碼（Code）查詢單筆銀行資訊。
        /// 銀行代碼格式為 7 位數字，例如：0170089（台灣銀行埔里分行）。
        /// </remarks>
        /// <example>
        /// <code>
        /// GET /api/BankInfoDBs/GetBankInfoByCode?code=0170089
        /// 
        /// Response:
        /// {
        ///   "id": 5,
        ///   "code": "0170089",
        ///   "name": "台灣銀行埔里分行",
        ///   "mobileIP": "192.168.1.100",
        ///   "webIP": "10.0.0.5"
        /// }
        /// </code>
        /// </example>
        [HttpGet("{code}")]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByCode(string code, CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving bank information with code: {Code}", code);
            try
            {
                var bankInfoDB = await _context.BankInfoDBs.Include(e => e.listAliasDB).Where(e => e.Code.StartsWith(code)).ToListAsync(ct);

                if (bankInfoDB == null || !bankInfoDB.Any())
                {
                    _logger.LogWarning("Bank information with code {Code} not found", code);
                    return NotFound(new { error = "Bank information not found", code });
                }

                return Ok(bankInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving bank information with code {Code}", code);
                return StatusCode(500, new { error = "An error occurred while retrieving bank information." });
            }
        }
        [HttpGet]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByName(string name, CancellationToken ct = default)
        {
            _logger.LogInformation("Retrieving bank information with name: {name}", name);

            try
            {
                var bankInfoDB = await _context.BankInfoDBs
                        .Include(e => e.listAliasDB)
                        .Where(e => e.Name.StartsWith(name) || e.listAliasDB.Any(x => x.Name.StartsWith(name)))
                        .ToListAsync(ct); // ✅ 加上這行來執行查詢


                if (bankInfoDB == null || !bankInfoDB.Any())
                {
                    // BUGFIX: this used to check "bankInfoDB == null" only - ToListAsync() never
                    // returns null, it returns an empty list when nothing matches, so the
                    // documented 404 response was unreachable dead code and a no-match query
                    // silently returned 200 OK with an empty array instead (inconsistent with the
                    // sibling GetBankInfoByCode, which checks .Any() correctly).
                    _logger.LogWarning("Bank information with name {name} not found", name);
                    return NotFound(new { error = "Bank information not found", name });
                }

                return Ok(bankInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving bank information with name {name}", name);
                return StatusCode(500, new { error = "An error occurred while retrieving bank information." });
            }
        }

        /// <summary>
        /// 設定指定銀行的結算時間範圍
        /// </summary>
        /// <param name="code">銀行代碼（7位數）</param>
        /// <param name="begin">結算開始時間（可為 null）</param>
        /// <param name="end">結算結束時間（可為 null）</param>
        /// <returns>更新後的銀行資訊記錄</returns>
        /// <response code="200">成功更新結算時間</response>
        /// <response code="404">找不到指定代碼的銀行</response>
        /// <remarks>
        /// GET: api/BankInfoDBs/SetBankInfoByCode?code=0170089&amp;begin=2024-01-01T08:00:00Z&amp;end=2024-01-01T17:00:00Z
        /// 
        /// <para><strong>用途：</strong></para>
        /// 設定銀行的結算作業時間窗口，用於控制交易處理時段。
        /// 
        /// <para><strong>參數說明：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>begin</strong> - 結算開始時間（DateTimeOffset，含時區資訊）</item>
        ///   <item><strong>end</strong> - 結算結束時間（DateTimeOffset，含時區資訊）</item>
        ///   <item>兩個參數都是可選的（nullable），可以只設定其中一個</item>
        /// </list>
        /// 
        /// <para><strong>⚠️ 注意：</strong></para>
        /// 本方法<strong>會</strong>呼叫 SaveChangesAsync() 並立即寫入資料庫
        /// （舊版本的這段說明文件與實際程式碼行為不一致，已更新為正確描述）。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 設定完整結算時間
        /// GET /api/BankInfoDBs/SetBankInfoByCode?code=0170089&amp;begin=2024-01-01T08:00:00+08:00&amp;end=2024-01-01T17:00:00+08:00
        /// 
        /// // 範例 2: 只設定開始時間
        /// GET /api/BankInfoDBs/SetBankInfoByCode?code=0170089&amp;begin=2024-01-01T08:00:00+08:00
        /// 
        /// // 範例 3: 清除結算時間（設為 null）
        /// GET /api/BankInfoDBs/SetBankInfoByCode?code=0170089
        /// </code>
        /// </example>
        [HttpGet]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BankInfoDB>> SetBankInfoByCode(string code, DateTimeOffset? begin, DateTimeOffset? end, CancellationToken ct = default)
        {
            _logger.LogInformation("Setting close time for bank code {Code}: Begin={Begin}, End={End}", 
                code, begin, end);

            try
            {
                var bankInfoDB = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code, ct);

                // 明確檢查 null（避免使用預覽中的 null-conditional assignment）
                if (bankInfoDB == null)
                {
                    _logger.LogWarning("Bank information with code {Code} not found", code);
                    return NotFound(new { error = "Bank information not found", code });
                }

                // 指派並儲存變更
                bankInfoDB.CloseBegin = begin;
                bankInfoDB.CloseEnd = end;

                await _context.SaveChangesAsync(ct);

                return Ok(bankInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting close time for bank code {Code}", code);
                return StatusCode(500, new { error = "An error occurred while setting the close time." });
            }
        }

        /// <summary>
        /// 更新指定 ID 的銀行資訊記錄（包含子集合的完整同步）
        /// </summary>
        /// <param name="id">銀行資訊記錄的 ID</param>
        /// <param name="bankInfoDB">更新的銀行資訊資料（包含子集合）</param>
        /// <returns>
        /// - 200 OK: 更新成功，回傳更新後的實體
        /// - 400 BadRequest: ID 不匹配或驗證失敗
        /// - 404 NotFound: 記錄不存在
        /// - 409 Conflict: 並行衝突
        /// - 500 InternalServerError: 伺服器錯誤
        /// </returns>
        /// <remarks>
        /// PUT: api/BankInfoDBs/PutBankInfoDB/5
        /// 
        /// <para><strong>改進功能：</strong></para>
        /// <list type="bullet">
        ///   <item>✅ 使用 <see cref="CollectionSyncHelper.SyncChildCollections{TParent}"/> 自動同步 listAliasDB 子集合</item>
        ///   <item>✅ 自動處理別名的新增、更新、刪除</item>
        ///   <item>✅ 自動設定外鍵 (BankInfoDBId)</item>
        ///   <item>✅ 先載入現有實體和子集合（Include）</item>
        ///   <item>✅ 使用 SetValues 更新父實體的純量屬性</item>
        ///   <item>✅ 完整的驗證（ID 匹配、模型驗證、重複別名檢查）</item>
        ///   <item>✅ 完整的錯誤處理和日誌記錄</item>
        /// </list>
        /// 
        /// <para><strong>同步規則：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>新增：</strong>incoming.listAliasDB 中 Id = 0 或 null 的別名</item>
        ///   <item><strong>更新：</strong>Id 存在於 existing 且在 incoming 中的別名</item>
        ///   <item><strong>刪除：</strong>existing 中存在但 incoming 中沒有的別名</item>
        /// </list>
        /// 
        /// <para><strong>⚠️ 注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>必須提供完整的 listAliasDB 陣列（不在陣列中的別名會被刪除）</item>
        ///   <item>別名名稱不可重複</item>
        ///   <item>並行更新會自動檢測並回傳 409 Conflict</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 更新銀行資訊並新增別名
        /// PUT /api/BankInfoDBs/PutBankInfoDB/5
        /// Content-Type: application/json
        /// 
        /// {
        ///   "id": 5,
        ///   "code": "0170089",
        ///   "name": "台灣銀行埔里分行",
        ///   "mobileIP": "192.168.1.100",
        ///   "webIP": "10.0.0.5",
        ///   "listAliasDB": [
        ///     { "id": 0, "name": "台銀埔里" },        // ✅ 新增（Id=0）
        ///     { "id": 10, "name": "台灣銀行埔里" }    // ✅ 更新（Id存在）
        ///     // ❌ Id=11 的別名不在此列表，會被刪除
        ///   ]
        /// }
        /// 
        /// Response 200 OK:
        /// {
        ///   "message": "Bank information updated successfully",
        ///   "data": { ... },
        ///   "aliasCount": 2
        /// }
        /// 
        /// // 範例 2: 清空所有別名
        /// PUT /api/BankInfoDBs/PutBankInfoDB/5
        /// {
        ///   "id": 5,
        ///   "code": "0170089",
        ///   "name": "台灣銀行埔里分行",
        ///   "listAliasDB": []  // 空陣列，會刪除所有別名
        /// }
        /// 
        /// // 範例 3: 錯誤 - 重複別名
        /// PUT /api/BankInfoDBs/PutBankInfoDB/5
        /// {
        ///   "id": 5,
        ///   "listAliasDB": [
        ///     { "id": 0, "name": "台銀" },
        ///     { "id": 0, "name": "台銀" }  // ❌ 重複
        ///   ]
        /// }
        /// 
        /// Response 400 BadRequest:
        /// {
        ///   "error": "Duplicate alias names",
        ///   "duplicates": ["台銀"]
        /// }
        /// </code>
        /// </example>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutBankInfoDB(long id, BankInfoDB bankInfoDB, CancellationToken ct = default)
        {
            // 1. 驗證 ID 是否匹配
            if (id != bankInfoDB.Id)
            {
                _logger.LogWarning("ID mismatch: URL ID {UrlId} != Body ID {BodyId}", id, bankInfoDB.Id);
                return BadRequest(new { error = "ID mismatch", providedId = id, bodyId = bankInfoDB.Id });
            }

            try
            {
                // 2. 載入現有實體（必須 Include 子集合）
                var existing = await _context.BankInfoDBs
                    .Include(b => b.listAliasDB)  // ✅ 必須載入子集合
                    .FirstOrDefaultAsync(b => b.Id == id, ct);

                if (existing == null)
                {
                    _logger.LogWarning("Bank information with ID {Id} not found", id);
                    return NotFound(new { error = "Bank information not found", id });
                }

                // 驗證模型狀態
                var (success, error) = ValidationHelper.ValidateModelRecursive<BankInfoDB>(bankInfoDB);

                //if (!ModelState.IsValid)
                if (!success)
                {
                    _logger.LogWarning("Invalid model state for bank ID {Id}", id);
                    return BadRequest(ModelState);
                }
                // 驗證別名資料
                if (bankInfoDB.listAliasDB != null)
                {
                    var duplicateNames = bankInfoDB.listAliasDB
                        .GroupBy(a => a.Name)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (duplicateNames.Any())
                    {
                        _logger.LogWarning("Duplicate alias names detected for bank ID {Id}: {Duplicates}", 
                            id, string.Join(", ", duplicateNames));
                        return BadRequest(new { error = "Duplicate alias names", duplicates = duplicateNames });
                    }

                    // ✅ 關鍵修正：確保所有 incoming alias 的 BankInfoDBId 都設定正確
                    foreach (var alias in bankInfoDB.listAliasDB)
                    {
                        alias.BankInfoDBId = id;  // 明確設定外鍵
                    }
                }

                // 3. 更新父實體的純量屬性（不包含導覽屬性）
                _context.Entry(existing).CurrentValues.SetValues(bankInfoDB);

                // 4. 使用 CollectionSyncHelper 自動同步子集合
                // ✅ 自動處理 listAliasDB 的新增、更新、刪除
                // ✅ 自動設定 BankInfoDBId 外鍵
                _context.SyncChildCollections(existing, bankInfoDB);

                // 5. 儲存變更到資料庫
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully updated bank information {Id} with {AliasCount} aliases", 
                    id, existing.listAliasDB?.Count ?? 0);

                // 6. 回傳更新後的實體（包含子集合）
                return Ok(new 
                { 
                    message = "Bank information updated successfully",
                    data = existing,
                    aliasCount = existing.listAliasDB?.Count ?? 0
                });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // 處理並行衝突
                _logger.LogError(ex, "Concurrency conflict while updating bank information {Id}", id);
                
                if (!BankInfoDBExists(id))
                {
                    return NotFound(new { error = "Bank information was deleted by another user", id });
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
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)    
            {
                // 記錄錯誤
                _logger.LogError(ex, "Error updating bank information {Id}", id);
                
                return StatusCode(500, new 
                { 
                    error = "An error occurred while updating the bank information."
                });
            }
        }

        /// <summary>
        /// 新增一筆銀行資訊記錄
        /// </summary>
        /// <param name="bankInfoDB">要新增的銀行資訊資料</param>
        /// <returns>
        /// - 201 Created: 成功建立記錄
        /// - 400 BadRequest: 驗證失敗
        /// </returns>
        /// <remarks>
        /// POST: api/BankInfoDBs/PostBankInfoDB
        /// 
        /// 建立新的銀行資訊記錄。如果包含 listAliasDB 子集合，
        /// 會一併建立關聯的別名記錄。
        /// </remarks>
        /// <example>
        /// <code>
        /// POST /api/BankInfoDBs/PostBankInfoDB
        /// Content-Type: application/json
        /// 
        /// {
        ///   "code": "0170089",
        ///   "name": "台灣銀行埔里分行",
        ///   "mobileIP": "192.168.1.100",
        ///   "webIP": "10.0.0.5",
        ///   "listAliasDB": [
        ///     { "name": "台銀埔里" },
        ///     { "name": "台灣銀行埔里" }
        ///   ]
        /// }
        /// 
        /// Response 201 Created:
        /// Location: /api/BankInfoDBs/GetBankInfoDB/5
        /// {
        ///   "id": 5,
        ///   "code": "0170089",
        ///   ...
        /// }
        /// </code>
        /// </example>
        [HttpPost]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BankInfoDB>> PostBankInfoDB(BankInfoDB bankInfoDB, CancellationToken ct = default)
        {
            //if (!ModelState.IsValid)
            //{
            //    return BadRequest(ModelState);
            //}

            // 驗證模型狀態
            var (success, error) = ValidationHelper.ValidateModelRecursive<BankInfoDB>(bankInfoDB);

            //if (!ModelState.IsValid)
            if (!success)
            {
                _logger.LogWarning("Invalid model state for bank ");
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Creating new bank information with code {Code}", bankInfoDB.Code);

            try
            {
                _context.BankInfoDBs.Add(bankInfoDB);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully created bank information with ID {Id}", bankInfoDB.Id);

                return CreatedAtAction(nameof(GetBankInfoDB), new { id = bankInfoDB.Id }, bankInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error creating bank information with code {Code}", bankInfoDB.Code);
                return StatusCode(500, new { error = "An error occurred while creating the bank information." });
            }
        }

        /// <summary>
        /// 刪除指定 ID 的銀行資訊記錄
        /// </summary>
        /// <param name="id">要刪除的銀行資訊記錄 ID</param>
        /// <returns>
        /// - 200 OK: 成功刪除
        /// - 404 NotFound: 找不到記錄
        /// </returns>
        /// <remarks>
        /// DELETE: api/BankInfoDBs/DeleteBankInfoDB/5
        /// 
        /// <para><strong>⚠️ 注意：</strong></para>
        /// 刪除銀行資訊時，相關的別名記錄（listAliasDB）會根據資料庫的外鍵設定
        /// （CASCADE DELETE）自動刪除。
        /// </remarks>
        /// <example>
        /// <code>
        /// DELETE /api/BankInfoDBs/DeleteBankInfoDB/5
        /// 
        /// Response 200 OK:
        /// {
        ///   "message": "Bank information deleted successfully",
        ///   "id": 5
        /// }
        /// </code>
        /// </example>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteBankInfoDB(long id, CancellationToken ct = default)
        {
            _logger.LogInformation("Attempting to delete bank information with ID {Id}", id);

            var bankInfoDB = await _context.BankInfoDBs.FindAsync(id, ct);
            if (bankInfoDB == null)
            {
                _logger.LogWarning("Bank information with ID {Id} not found for deletion", id);
                return NotFound(new { error = "Bank information not found", id });
            }

            try
            {
                _context.BankInfoDBs.Remove(bankInfoDB);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully deleted bank information with ID {Id}", id);

                return Ok(new { message = "Bank information deleted successfully", id });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (DbUpdateException ex)
            {
                // e.g. a foreign-key constraint from another table referencing this bank
                _logger.LogError(ex, "Error deleting bank information {Id}", id);
                return StatusCode(500, new { error = "An error occurred while deleting the bank information." });
            }
        }


        /// <summary>
        /// 查詢條件,查詢付款行支票資料庫
        /// </summary>
        /// <param name="bankInfo"></param>
        /// <remarks></remarks>
        /// <returns></returns>
        [HttpPost]
        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheckLocal(CheckInfo6_1 checkinfo)
        public async Task<ActionResult<List<BankInfoDB>>> QueryBankInfo(BankInfoQuery bankInfo, CancellationToken ct = default)
        {
            List<BankInfoDB> listBankInfoDB = new();

            if (bankInfo == null)
            {
                _logger.LogWarning("QueryBankInfo called with null request body");
                return BadRequest(new { error = "Request body is required" });
            }

            try
            {
                var query = _context.BankInfoDBs
                    .Include(c => c.listAliasDB)
                    .AsQueryable();
                // 可選條件：inquBegD（查詢開始日），只有在傳入非空時才比對
                if (bankInfo.DateTimeCheck != null)
                {
                      query = query.Where(c => (c.CloseBegin!=null &&c.CloseBegin <= bankInfo.DateTimeCheck)
                      && (c.CloseEnd !=null && c.CloseEnd >= bankInfo.DateTimeCheck));
                }

                if (bankInfo.CloseBegin != null)
                    query = query.Where(c => c.CloseBegin == bankInfo.CloseBegin);

                if (bankInfo.CloseEnd != null)
                    query = query.Where(c => c.CloseEnd == bankInfo.CloseEnd);

                if (!string.IsNullOrEmpty(bankInfo.Code))
                    query = query.Where(c => c.Code.StartsWith(bankInfo.Code));

                if (!string.IsNullOrEmpty(bankInfo.Name))
                    query = query.Where(e => e.Name.StartsWith(bankInfo.Name) || e.listAliasDB.Any(x => x.Name.StartsWith(bankInfo.Name)));

                // ✅ 修正：以下五個條件原本全部誤比對 c.Code，改為比對各自對應的欄位
                if (!string.IsNullOrEmpty(bankInfo.bankPlace))
                    query = query.Where(c => c.bankPlace != null && c.bankPlace.StartsWith(bankInfo.bankPlace));

                if (!string.IsNullOrEmpty(bankInfo.bankTel))
                    query = query.Where(c => c.bankTel != null && c.bankTel.StartsWith(bankInfo.bankTel));

                if (!string.IsNullOrEmpty(bankInfo.WebIP))
                    query = query.Where(c => c.WebIP != null && c.WebIP.StartsWith(bankInfo.WebIP));

                if (!string.IsNullOrEmpty(bankInfo.MobileIP))
                    query = query.Where(c => c.MobileIP != null && c.MobileIP.StartsWith(bankInfo.MobileIP));

                if (!string.IsNullOrEmpty(bankInfo.OtherIP))
                    query = query.Where(c => c.OtherIP != null && c.OtherIP.StartsWith(bankInfo.OtherIP));

                listBankInfoDB = await query.ToListAsync(ct);

                return Ok(listBankInfoDB);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying bank information with criteria {@BankInfo}", bankInfo);
                return StatusCode(500, new { error = "An error occurred while querying bank information." });
            }
        }

        /// <summary>
        /// 依條件查詢付款行支票資料庫（所有欄位皆為可選，未指定的欄位不參與過濾），分頁後再用 FEEL
        /// (Friendly Enough Expression Language) 布林運算式對這一頁的結果做進一步篩選。未提供 strFeel 時，
        /// 直接回傳這一頁未經 FEEL 篩選的結果。
        /// </summary>
        /// <param name="bankInfo"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝BankInfoDB 的 JSON 屬性名稱，呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        [HttpPost]
        public async Task<ActionResult<List<BankInfoDB>>> QueryBankInfoThenFeel([FromBody] BankInfoQueryEx bankInfo, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (bankInfo == null)
            {
                _logger.LogWarning("QueryBankInfoThenFeel called with null request body");
                return BadRequest(new { error = "Request body is required" });
            }

            int pageSize = bankInfo.PageSize < 1 ? 50 : Math.Min(bankInfo.PageSize, 500);
            // Clamp Page too - without an upper bound, a very large Page combined with pageSize
            // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
            // negative/garbage value.
            int maxPage = int.MaxValue / pageSize;
            int page = bankInfo.Page < 1 ? 1 : Math.Min(bankInfo.Page, maxPage);

            try
            {
                var query = _context.BankInfoDBs
                    .Include(c => c.listAliasDB)
                    .AsQueryable();

                if (bankInfo.DateTimeCheck != null)
                {
                      query = query.Where(c => (c.CloseBegin!=null &&c.CloseBegin <= bankInfo.DateTimeCheck)
                      && (c.CloseEnd !=null && c.CloseEnd >= bankInfo.DateTimeCheck));
                }

                if (bankInfo.CloseBegin != null)
                    query = query.Where(c => c.CloseBegin == bankInfo.CloseBegin);

                if (bankInfo.CloseEnd != null)
                    query = query.Where(c => c.CloseEnd == bankInfo.CloseEnd);

                if (!string.IsNullOrEmpty(bankInfo.Code))
                    query = query.Where(c => c.Code.StartsWith(bankInfo.Code));

                if (!string.IsNullOrEmpty(bankInfo.Name))
                    query = query.Where(e => e.Name.StartsWith(bankInfo.Name) || e.listAliasDB.Any(x => x.Name.StartsWith(bankInfo.Name)));

                if (!string.IsNullOrEmpty(bankInfo.bankPlace))
                    query = query.Where(c => c.bankPlace != null && c.bankPlace.StartsWith(bankInfo.bankPlace));

                if (!string.IsNullOrEmpty(bankInfo.bankTel))
                    query = query.Where(c => c.bankTel != null && c.bankTel.StartsWith(bankInfo.bankTel));

                if (!string.IsNullOrEmpty(bankInfo.WebIP))
                    query = query.Where(c => c.WebIP != null && c.WebIP.StartsWith(bankInfo.WebIP));

                if (!string.IsNullOrEmpty(bankInfo.MobileIP))
                    query = query.Where(c => c.MobileIP != null && c.MobileIP.StartsWith(bankInfo.MobileIP));

                if (!string.IsNullOrEmpty(bankInfo.OtherIP))
                    query = query.Where(c => c.OtherIP != null && c.OtherIP.StartsWith(bankInfo.OtherIP));

                List<BankInfoDB> allRows = await query
                    .OrderBy(c => c.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                // 未提供 strFeel：直接回傳這一頁未經 FEEL 篩選的結果，不呼叫 FEEL 引擎。
                if (string.IsNullOrEmpty(strFeel))
                {
                    return allRows;
                }

                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                };

                var engine = FeelEngine.Create();
                var matched = new List<BankInfoDB>();
                string? firstError = null;
                int successCount = 0;

                foreach (var row in allRows)
                {
                    try
                    {
                        var context = System.Text.Json.JsonSerializer.SerializeToElement(row, jsonOptions);
                        var result = engine.EvaluateExpression(strFeel, context);

                        if (result.IsSuccess)
                        {
                            successCount++;
                            if (IsFeelTrue(result.Value))
                            {
                                matched.Add(row);
                            }
                        }
                        else if (firstError == null)
                        {
                            firstError = "FeelSharp 回報 IsSuccess=false（運算式語法或引用的屬性名稱可能有誤，請檢查 strFeel）。";
                        }
                    }
                    catch (Exception ex) when (firstError == null)
                    {
                        firstError = ex.Message;
                    }
                }

                return Ok(matched);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in QueryBankInfoThenFeel with criteria {@BankInfo}", bankInfo);
                return StatusCode(500, new { error = "An error occurred while querying bank information." });
            }
        }

        /// <summary>把 FeelSharp <c>EvaluateExpression</c> 回傳結果的 <c>Value</c>（型別是 object，依運算結果
        /// 可能是 bool、JsonElement（true/false）、或字串 "true"/"false"）轉成布林值。</summary>
        private static bool IsFeelTrue(object? value)
        {
            return value switch
            {
                bool b => b,
                System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.False => false,
                string s when bool.TryParse(s, out var b) => b,
                // FeelSharp wraps results in its own value types (e.g. FeelSharp.BooleanValue), whose
                // ToString() renders "true"/"false" - fall back to that instead of always returning false.
                _ => value != null && bool.TryParse(value.ToString(), out var parsed) && parsed,
            };
        }
        //[HttpPost]
        //[ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status201Created)]
        //[ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        //[ProducesResponseType(StatusCodes.Status400BadRequest)]
        //public async Task<ActionResult<BankInfoDB>> AddBranchInfo([FromBody] BranchInfo branchInfo, CancellationToken ct = default)
        //{
        //    if (branchInfo is null)
        //        return BadRequest(new { error = "branchInfo is required" });

        //    if (string.IsNullOrWhiteSpace(branchInfo.FullCode))
        //        return BadRequest(new { error = "FullCode is required" });

        //    var mapped = _mapper.Map<BankInfoDB>(branchInfo);

        //    var existing = await _context.BankInfoDBs
        //        .FirstOrDefaultAsync(x => x.Code == mapped.Code, ct);

        //    if (existing is null)
        //    {
        //        _context.BankInfoDBs.Add(mapped);
        //        await _context.SaveChangesAsync(ct);
        //        return CreatedAtAction(nameof(GetBankInfoDB), new { id = mapped.Id }, mapped);
        //    }

        //    existing.Name = mapped.Name;
        //    existing.bankTel = mapped.bankTel;
        //    existing.bankPlace = mapped.bankPlace;

        //    await _context.SaveChangesAsync(ct);
        //    return Ok(existing);
        //}
        [HttpPost]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(BankInfoDB), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BankInfoDB>> AddBranchInfo([FromBody] BranchInfo branchInfo, CancellationToken ct = default)
        {
            if (branchInfo is null)
                return BadRequest(new { error = "branchInfo is required" });

            if (string.IsNullOrWhiteSpace(branchInfo.FullCode))
                return BadRequest(new { error = "FullCode is required" });

            // Initialized to satisfy definite-assignment analysis: a variable assigned only
            // inside the try block below is NOT considered definitely assigned inside its own
            // catch blocks (CS0165), since the compiler conservatively assumes an exception
            // could be thrown before that assignment runs - even though, in practice here,
            // _mapper.Map() runs first and a DbUpdateException can only come from the later
            // SaveChangesAsync() calls, by which point mapped is always set.
            BankInfoDB mapped = null!;
            try
            {
                mapped = _mapper.Map<BankInfoDB>(branchInfo);

                // 先做資料長度保護，避免 SQL 8152
                NormalizeBankInfoForDb(mapped);

                var existing = await _context.BankInfoDBs
                    .FirstOrDefaultAsync(x => x.Code == mapped.Code, ct);

                if (existing is null)
                {
                    _context.BankInfoDBs.Add(mapped);
                    await _context.SaveChangesAsync(ct);
                    return CreatedAtAction(nameof(GetBankInfoDB), new { id = mapped.Id }, mapped);
                }

                existing.Name = mapped.Name;
                existing.bankTel = mapped.bankTel;
                existing.bankPlace = mapped.bankPlace;

                await _context.SaveChangesAsync(ct);
                return Ok(existing);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex,
                    "AddBranchInfo failed. Code={Code}, NameLen={NameLen}, TelLen={TelLen}, PlaceLen={PlaceLen}",
                    mapped.Code,
                    mapped.Name?.Length ?? 0,
                    mapped.bankTel?.Length ?? 0,
                    mapped.bankPlace?.Length ?? 0);

                return BadRequest(new
                {
                    error = "Data too long for DB column",
                    mapped.Code,
                    mapped.Name,
                    mapped.bankTel,
                    mapped.bankPlace
                });
            }
            catch (Exception ex)
            {
                // BUGFIX: _mapper.Map() and NormalizeBankInfoForDb() used to run before this
                // try block even started, so an AutoMapper mapping failure (or any other
                // non-DbUpdateException error) was completely unhandled here. Now covered by
                // this fallback.
                _logger.LogError(ex, "AddBranchInfo failed for FullCode {FullCode}", branchInfo.FullCode);
                return StatusCode(500, new { error = "An error occurred while adding the branch information." });
            }
        }

        private static void NormalizeBankInfoForDb(BankInfoDB model)
        {
            // DB: Code nvarchar(7)
            model.Code = (model.Code ?? string.Empty).Trim();
            if (model.Code.Length > 7) model.Code = model.Code[..7];
            if (model.Code.Length < 7) model.Code = model.Code.PadLeft(7, '0');

            // DB: Name nvarchar(80)
            model.Name = (model.Name ?? string.Empty).Trim();
            if (model.Name.Length > 80) model.Name = model.Name[..80];

            // DB: bankTel nvarchar(15) nullable
            if (!string.IsNullOrWhiteSpace(model.bankTel))
            {
                model.bankTel = model.bankTel.Trim();
                if (model.bankTel.Length > 15) model.bankTel = model.bankTel[..15];
            }

            // DB: bankPlace nvarchar(5) nullable
            if (!string.IsNullOrWhiteSpace(model.bankPlace))
            {
                model.bankPlace = model.bankPlace.Trim();
                if (model.bankPlace.Length > 5) model.bankPlace = model.bankPlace[..5];
            }
        }
        /// <summary>
        /// 依 3 碼銀行代碼匯入分行資料（逐筆呼叫 AddBranchInfo 進行新增/更新）。
        /// </summary>
        [HttpPost("{code}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddBankBranchInfo(string code, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest(new { error = "code is required" });

            var bankCode = code.Trim().PadLeft(3, '0');

            try
            {
                // GetBranchesByBankCodeAsync has no CancellationToken overload (signature-only
                // for ct in this method).
                var branches = await _branchDataService.GetBranchesByBankCodeAsync(bankCode);

                if (branches == null || branches.Count == 0)
                    return NotFound(new { error = "No branches found", code = bankCode });
                var success = 0;
                var failed = new List<object>();

                foreach (var branch in branches)
                {
                    // BUGFIX: ct was declared on this method but never threaded into this call -
                    // AddBranchInfo takes its own CancellationToken parameter and uses it for its
                    // DB calls, so the caller's token needs to actually reach it.
                    var result = await AddBranchInfo(branch, ct);

                    if (result.Result is BadRequestObjectResult bad)
                    {
                        failed.Add(new
                        {
                            branchCode = branch.FullCode,
                            branchName = branch.BranchName,
                            error = bad.Value
                        });
                        continue;
                    }

                    success++;
                }
                return Ok(new
                {
                    code = bankCode,
                    total = branches.Count,
                    success,
                    failedCount = failed.Count,
                    failed
                });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddBankBranchInfo failed for bank code {Code}", bankCode);
                return StatusCode(500, new { error = "An error occurred while importing branch information." });
            }
        }



        /// <summary>
        /// 匯入所有銀行代碼的分行資料（逐一呼叫 AddBankBranchInfo）。
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AddAllBankBranchInfo(CancellationToken ct = default)
        {
            try
            {
                var bankCodes = TaiwanBankData.GetFullBankList()
                    .Keys
                    .OrderBy(x => x)
                    .ToList();

                var okCount = 0;
                var failCount = 0;
                var details = new List<object>();

                foreach (var code in bankCodes)
                {
                    // BUGFIX: ct was declared on this method but never threaded into this call.
                    var result = await AddBankBranchInfo(code, ct);

                    if (result is OkObjectResult ok)
                    {
                        okCount++;
                        details.Add(new
                        {
                            code,
                            status = ok.StatusCode ?? StatusCodes.Status200OK,
                            result = ok.Value
                        });
                    }
                    else if (result is ObjectResult obj)
                    {
                        failCount++;
                        details.Add(new
                        {
                            code,
                            status = obj.StatusCode ?? StatusCodes.Status500InternalServerError,
                            error = obj.Value
                        });
                    }
                    else
                    {
                        failCount++;
                        details.Add(new
                        {
                            code,
                            status = StatusCodes.Status500InternalServerError,
                            error = "Unknown result type"
                        });
                    }
                }

                return Ok(new
                {
                    totalBanks = bankCodes.Count,
                    successBanks = okCount,
                    failedBanks = failCount,
                    details
                });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddAllBankBranchInfo failed");
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    error = "An error occurred while importing branch information for all banks."
                });
            }
        }

        /// <summary>
        /// 檢查指定 ID 的銀行資訊記錄是否存在
        /// </summary>
        /// <param name="id">銀行資訊記錄 ID</param>
        /// <returns>存在回傳 true，否則回傳 false</returns>
        private bool BankInfoDBExists(long id)
        {
            return _context.BankInfoDBs.Any(e => e.Id == id);
        }
    }
}