using FeelSharp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Build.Framework;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Map = NIECheckCommon.Models.ECheckModelsG.MapEx; // 加在 using 區塊
using MapEx = NIECheckCommon.Models.ECheckModelsG.MapEx;
using RequiredAttribute = System.ComponentModel.DataAnnotations.RequiredAttribute; // 加在檔案頂端
namespace NIECheck
{
    /// <summary>
    /// 提示行支票資料庫 ,提供用於管理資料庫中的 <see cref="CheckDBEx"/> 實體的 API 端點。 CRUD 操作包括建立、讀取、更新和刪除記錄。
    /// </summary>
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class InCheckDBExsController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly ILogger<InCheckDBExsController> _logger;

        public InCheckDBExsController(Identity_DbContext context, ILogger<InCheckDBExsController> logger)
        {
            _context = context;
            _logger = logger;
        }
        /// <summary>
        /// 從資料庫中檢索所有支票資訊記錄。
        /// </summary>
        /// <returns>An asynchronous operation that returns an <see cref="ActionResult{T}">ActionResult</see> containing a
        /// collection of <see cref="CheckDBEx"/> objects. The collection is empty if no records are found.</returns>
        // GET: api/CheckDBExs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>>> GetCheckDBEx(CancellationToken ct = default)
        {
            try
            {
                return await _context.CheckDBExs.ToListAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CheckDBEx list");
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 檢索具有指定識別碼的支票資訊記錄。
        /// </summary>
        /// <param name="id">The unique identifier of the check information record to retrieve.</param>
        /// <returns>An <see cref="ActionResult{CheckDBEx}"/> containing the check information record if found; otherwise, a
        /// NotFound result.</returns>
        // GET: api/CheckDBExs/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Map.CheckDBEx>> GetCheckDBEx(long id, CancellationToken ct = default)
        {
            try
            {
           
            // 在 GetCheckDBEx(long id) 方法中：

            var checkDBEx = await _context.CheckDBExs

                // ── userUnsignedData ──────────────────────────────────────────
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)

                // ── userSignedInfo ────────────────────────────────────────────
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)

                // ── endorseSignedInfo ─────────────────────────────────────────
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)

                // ── depositCheckInfo ──────────────────────────────────────────
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)

                // ── returnCheckInfo ───────────────────────────────────────────
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)

                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == id, ct);

            if (checkDBEx == null)
                return NotFound();

            return checkDBEx;

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CheckDBEx {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the data.");
            }
        }

        /// <summary>
        /// 使用指定的值更新現有的 CheckDBEx 實體。
        /// </summary>
        /// <remarks>This method performs a full update of the specified CheckDBEx entity, including its
        /// related child collections. The request will fail if the entity does not exist or if a concurrency conflict
        /// is detected. The method requires that the incoming entity's Id matches the id parameter to prevent
        /// accidental updates to the wrong entity.</remarks>
        /// <param name="id">The unique identifier of the CheckDBEx entity to update.</param>
        /// <param name="incoming">The updated CheckDBEx entity data. The Id property must match the value of the id parameter.</param>
        /// <returns>An IActionResult that represents the result of the operation. Returns NoContent if the update is successful;
        /// BadRequest if the input is invalid or the id does not match; or NotFound if the entity does not exist.</returns>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesDefaultResponseType]
        public async Task<IActionResult> PutCheckDBEx(long id, Map.CheckDBEx incoming, CancellationToken ct = default)
        {
            try
            {
            if (id != incoming.Id) return BadRequest();

            // ── 1. 驗證頂層 ─────────────────────────────────────────────
            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(incoming, new ValidationContext(incoming), validationResults, true))
            {
                return BadRequest(new SignedDataResponseMsg
                {
                    sourceID = "0000000",
                    destID = "0000000",
                    time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                    rCode = "0400",
                    rCodeDesc = $"資料驗證失敗: {string.Join("; ", validationResults.Select(r => r.ErrorMessage))}"
                });
            }

            // ── 2. 確認 incoming.userUnsignedData 不為 null ───────────────
            if (incoming.userUnsignedData == null)
                return BadRequest("userUnsignedData 不可為空");

            incoming.userUnsignedData.endorsement ??= new List<Map.EndorsementHistory>();
            incoming.userUnsignedData.proofs ??= new List<Map.Proof>();
            incoming.userUnsignedData.checkInfo ??= new Map.CheckInfo();
            // NOT "incoming.userUnsignedData.bankCheck ??= new Map.BankCheck();" - bankCheck is
            // genuinely optional (only used for checkType='62' cross-institution info; a plain check
            // never has one), unlike checkInfo/endorsement/proofs which are always present in a valid
            // request. incoming here is frequently the SAME entity the controller already Add()-ed and
            // saved earlier in this request (same scoped DbContext), so it's still tracked - assigning a
            // fresh Map.BankCheck() onto its userUnsignedData.bankCheck navigation gets picked up by
            // change tracking as a new Added entity at the SaveChangesAsync below, regardless of whether
            // CurrentValues.SetValues() touches it, and fails INSERTing that empty object's [Required]
            // applicationID/applicationName columns. Leave it null when the request didn't send one.
            // Same fix already applied to NIECheck's own CheckDBExsController.PutCheckDBEx - this twin
            // controller on the NIBankECheck side never got it. If something further down truly needs a
            // non-null placeholder, guard that access with `?.` instead of manufacturing an invalid entity.

            // ── 3. 載入現有完整聚合根 ─────────────────────────────────────
            var existing = await _context.CheckDBExs
                // userUnsignedData ...
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)
                 .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == id, ct);

            // ── 4. 若不存在則 404 ──────────────────────────────────────────
            if (existing == null) return NotFound();

            // ── 5. 更新頂層純量 ────────────────────────────────────────────
            _context.Entry(existing).CurrentValues.SetValues(incoming);

            // ── 6. 樂觀並發 ───────────────────────────────────────────────
            if (incoming.RowRevision != null)
                _context.Entry(existing).Property(e => e.RowRevision).OriginalValue = incoming.RowRevision;

            // ── 7. 更新一對一子物件純量 ────────────────────────────────────
            if (existing.userUnsignedData != null && incoming.userUnsignedData != null)
                _context.Entry(existing.userUnsignedData).CurrentValues.SetValues(incoming.userUnsignedData);
            if (existing.userSignedInfo != null && incoming.userSignedInfo != null)
                _context.Entry(existing.userSignedInfo).CurrentValues.SetValues(incoming.userSignedInfo);
            if (existing.endorseSignedInfo != null && incoming.endorseSignedInfo != null)
                _context.Entry(existing.endorseSignedInfo).CurrentValues.SetValues(incoming.endorseSignedInfo);
            if (existing.depositCheckInfo != null && incoming.depositCheckInfo != null)
                _context.Entry(existing.depositCheckInfo).CurrentValues.SetValues(incoming.depositCheckInfo);
            if (existing.returnCheckInfo != null && incoming.returnCheckInfo != null)
                _context.Entry(existing.returnCheckInfo).CurrentValues.SetValues(incoming.returnCheckInfo);
            // BUGFIX: discntInfo (userUnsignedData.discntInfo) is a one-to-one child exactly like
            // userSignedInfo/endorseSignedInfo/depositCheckInfo/returnCheckInfo above, but was never
            // included in this scalar-sync block, nor is it a collection so SyncChildCollectionsMap
            // below does not cover it either. _context.Entry(existing.userUnsignedData).CurrentValues.
            // SetValues(incoming.userUnsignedData) a few lines up only copies scalar/owned properties of
            // userUnsignedData itself - it never cascades into navigation properties - so without this
            // line, any caller whose "incoming" is a genuinely separate/detached object (a real HTTP PUT
            // to this endpoint, as opposed to SendAlter1's in-process call where incoming and existing
            // are literally the same tracked instance) silently drops discntInfo changes. Same
            // both-sides-non-null scope as the siblings above - creating a brand new discntInfo for a
            // row that has none yet is handled by the caller (see SendAlter1/AlterCheck01's own
            // discntinfo region), not here.
            if (existing.userUnsignedData?.discntInfo != null && incoming.userUnsignedData?.discntInfo != null)
                _context.Entry(existing.userUnsignedData.discntInfo).CurrentValues.SetValues(incoming.userUnsignedData.discntInfo);

            // ── 8. 同步集合 ────────────────────────────────────────────────
            CollectionSyncHelper.SyncChildCollectionsMap(
                _context,
                existing.userUnsignedData,
                incoming.userUnsignedData,
                "endorsement",
                "proofs");

            // ── 9. 儲存 ────────────────────────────────────────────────────
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CheckDBExExists(id)) return NotFound();
                throw;
            }

            return NoContent();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating CheckDBEx {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the data.");
            }
        }



        // POST: api/CheckDBExs
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        /// <summary>
        /// 在資料庫中建立一個新的 CheckDBEx 條目。
        /// </summary>
        /// <remarks>If the operation is successful, the response includes a 201 Created status code and
        /// the details of the created CheckDBEx resource. The Location header in the response points to the endpoint
        /// for retrieving the created resource by its identifier.</remarks>
        /// <param name="CheckDBEx">The CheckDBEx object to add to the database. Must not be null.</param>
        /// <returns>An ActionResult containing the created CheckDBEx object and a Location header with a URI to the newly
        /// created resource.</returns>
        [HttpPost]
        public async Task<ActionResult<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>> PostCheckDBEx(NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx CheckDBEx, CancellationToken ct = default)
        {
            try
            {
                _context.CheckDBExs.Add(CheckDBEx);
                await _context.SaveChangesAsync(ct);

                return CreatedAtAction("GetCheckDBEx", new { id = CheckDBEx.Id }, CheckDBEx);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating CheckDBEx");
                return BadRequest("Error creating entity.");
            }
        }

        // DELETE: api/CheckDBExs/5
        /// <summary>
        /// 刪除具有指定識別符的 CheckDBEx 實體。
        /// </summary>
        /// <param name="id">The unique identifier of the CheckDBEx entity to delete.</param>
        /// <returns>A result indicating the outcome of the delete operation. Returns a 204 No Content response if the entity was
        /// deleted successfully, or a 404 Not Found response if the entity does not exist.</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCheckDBEx(long id, CancellationToken ct = default)
        {
            try
            {
                // BUGFIX: FindAsync(id, ct) resolves to the params object?[] overload with keyValues
                // = { id, ct }, i.e. a two-value composite key lookup that can never match this
                // entity's single long Id key. Must pass the key values as an explicit array.
                var CheckDBEx = await _context.CheckDBExs.FindAsync(new object[] { id }, ct);
                if (CheckDBEx == null)
                {
                    return NotFound();
                }

                _context.CheckDBExs.Remove(CheckDBEx);
                await _context.SaveChangesAsync(ct);

                return NoContent();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting CheckDBEx {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while deleting the data.");
            }
        }

        private bool CheckDBExExists(long id)
        {
            return _context.CheckDBExs.Any(e => e.Id == id);
        }

        // GET: api/InCheckDBExs/GetProperty/5?propertyPath=bizDate
        // GET: api/InCheckDBExs/GetProperty/5?propertyPath=userUnsignedData.checkInfo.payingPlace
        /// <summary>
        /// 取得 CheckDBEx 指定屬性的值。支援以點號分隔的巢狀路徑，例如 "userUnsignedData.checkInfo.payingPlace"。
        /// </summary>
        /// <param name="id">CheckDBEx 的唯一識別碼。</param>
        /// <param name="propertyPath">屬性路徑，支援點號分隔的巢狀存取，例如 "bizDate" 或 "userUnsignedData.checkInfo.payingPlace"。</param>
        /// <returns>包含屬性值的結果，或 404/400 錯誤。</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetProperty(long id, [FromQuery] string propertyPath, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(propertyPath))
                return BadRequest("propertyPath 不可為空");

            try
            {
                //var entity = await LoadFullCheckDBExAsync(id);

                var entity = await LoadPartialCheckDBExAsync(id, propertyPath, ct);

                if (entity == null) return NotFound();

                var (value, error) = ResolvePropertyValue(entity, propertyPath);
                if (error != null) return BadRequest(error);

                return Ok(new { id, propertyPath, value });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property {PropertyPath} for CheckDBEx {Id}", propertyPath, id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the property.");
            }
        }

        // PATCH: api/InCheckDBExs/SetProperty/5
        /// <summary>
        /// 設定 CheckDBEx 指定屬性的值。支援以點號分隔的巢狀路徑。
        /// 僅允許存取純量屬性（string、數值、bool 等），不允許覆寫導覽屬性或集合。
        /// </summary>
        /// <param name="id">CheckDBEx 的唯一識別碼。</param>
        /// <param name="request">包含 propertyPath 與 value 的請求本體。</param>
        /// <returns>204 No Content 表示成功；400/404 表示失敗。</returns>
        [HttpPatch("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetProperty(long id, [FromBody] SetPropertyRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.PropertyPath))
                return BadRequest("propertyPath 不可為空");

            try
            {
                //var entity = await LoadFullCheckDBExAsync(id);
                var entity = await LoadPartialCheckDBExAsync(id, request.PropertyPath, ct);


                if (entity == null) return NotFound();

                var error = SetPropertyValue(entity, request.PropertyPath, request.Value);
                if (error != null) return BadRequest(error);

                // 讓 EF Core 追蹤整個聚合根圖的變更
                _context.Update(entity);

                try
                {
                    await _context.SaveChangesAsync(ct);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CheckDBExExists(id)) return NotFound();
                    throw;
                }

                return NoContent();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting property {PropertyPath} for CheckDBEx {Id}", request.PropertyPath, id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the property.");
            }
        }

        #region Property helpers
        private record GetPropertyResult(long id, string propertyPath, object? value);

        /// <summary>SetProperty 的請求本體</summary>
        public sealed class SetPropertyRequest
        {
            /// <summary>屬性路徑，例如 "bizDate" 或 "userUnsignedData.checkInfo.payingPlace"</summary>
            [Required]
            public string PropertyPath { get; set; } = string.Empty;

            /// <summary>要設定的新值（字串形式，自動轉型）</summary>
            public string? Value { get; set; }
        }

        /// <summary>
        /// 依點號路徑解析屬性值。
        /// 回傳 (value, null) 表示成功；回傳 (null, errorMessage) 表示失敗。
        /// </summary>
        private static (object? value, string? error) ResolvePropertyValue(object root, string propertyPath)
        {
            var segments = propertyPath.Split('.');
            object? current = root;

            foreach (var segment in segments)
            {
                if (current == null)
                    return (null, $"路徑 '{propertyPath}' 中途遇到 null 物件（於 '{segment}' 之前）");

                var prop = GetPublicProperty(current.GetType(), segment);
                if (prop == null)
                    return (null, $"找不到屬性 '{segment}'（路徑：'{propertyPath}'）");

                current = prop.GetValue(current);
            }

            return (current, null);
        }

        /// <summary>
        /// 依點號路徑設定屬性值，自動進行型別轉換。
        /// 僅允許純量屬性；拒絕集合與複合物件。
        /// 回傳 null 表示成功；回傳 errorMessage 表示失敗。
        /// </summary>
        private static string? SetPropertyValue(object root, string propertyPath, string? rawValue)
        {
            var segments = propertyPath.Split('.');
            object? current = root;

            // 遍歷到最後一段的父物件
            for (int i = 0; i < segments.Length - 1; i++)
            {
                if (current == null)
                    return $"路徑 '{propertyPath}' 中途遇到 null 物件（於 '{segments[i]}' 之前）";

                var navProp = GetPublicProperty(current.GetType(), segments[i]);
                if (navProp == null)
                    return $"找不到屬性 '{segments[i]}'（路徑：'{propertyPath}'）";

                current = navProp.GetValue(current);
            }

            if (current == null)
                return $"路徑 '{propertyPath}' 最終父物件為 null";

            var lastSegment = segments[^1];
            var targetProp = GetPublicProperty(current.GetType(), lastSegment);
            if (targetProp == null)
                return $"找不到屬性 '{lastSegment}'（路徑：'{propertyPath}'）";

            if (!targetProp.CanWrite)
                return $"屬性 '{lastSegment}' 為唯讀";

            // 拒絕集合與複合物件（只允許純量）
            var propType = Nullable.GetUnderlyingType(targetProp.PropertyType) ?? targetProp.PropertyType;
            if (!IsScalarType(propType))
                return $"屬性 '{lastSegment}' 不是純量屬性，不支援直接設定";

            // 型別轉換
            object? converted;
            try
            {
                converted = rawValue == null
                    ? null
                    : Convert.ChangeType(rawValue, propType,
                        System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                return $"值 '{rawValue}' 無法轉換為 {propType.Name}：{ex.Message}";
            }

            targetProp.SetValue(current, converted);
            return null;
        }

        /// <summary>依名稱查找 public instance 屬性，繼承鏈均搜尋。</summary>
        private static System.Reflection.PropertyInfo? GetPublicProperty(Type type, string name)
            => type.GetProperty(name,
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.IgnoreCase);

        /// <summary>判斷是否為純量型別（string、數值、bool、DateTime 等）。</summary>
        private static bool IsScalarType(Type t)
            => t.IsPrimitive
            || t.IsEnum
            || t == typeof(string)
            || t == typeof(decimal)
            || t == typeof(DateTime)
            || t == typeof(DateTimeOffset)
            || t == typeof(Guid)
            || t == typeof(byte[]);

        /// <summary>載入完整 CheckDBEx 聚合根（含所有導覽屬性）。</summary>
        private async Task<Map.CheckDBEx?> LoadFullCheckDBExAsync(long id)
            => await _context.CheckDBExs
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)

                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == id);



        /// <summary>
        /// 依 propertyPath 的第一個 segment 決定要 Include 哪一條分支，
        /// 避免為了取/設單一屬性而載入整張聚合根圖。
        /// </summary>
        private async Task<Map.CheckDBEx?> LoadPartialCheckDBExAsync(long id, string propertyPath, CancellationToken ct = default)
        {
            var root = _context.CheckDBExs.AsQueryable();
            var topSegment = propertyPath.Split('.')[0].ToLowerInvariant();

            // 依頂層路徑按需 Include
            IQueryable<Map.CheckDBEx> query = topSegment switch
            {
                "userunsigneddata" => root
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.checkInfo)
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.bonds)
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.bankCheck)
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.proofs)
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.endorsement!)
                            .ThenInclude(e => e.endorserInfo)
                    .Include(x => x.userUnsignedData)
                        .ThenInclude(u => u.endorsement!)
                            .ThenInclude(e => e.endorseeInfo)
                    .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo),

                "usersignedinfo" => root
                    .Include(x => x.userSignedInfo)
                        .ThenInclude(u => u.signedPayload)
                            .ThenInclude(p => p.checkBaseInfo)
                    .Include(x => x.userSignedInfo)
                        .ThenInclude(u => u.signedPayload)
                            .ThenInclude(p => p.payeeInfo),

                "endorsesignedinfo" => root
                    .Include(x => x.endorseSignedInfo)
                        .ThenInclude(u => u.signedPayload)
                            .ThenInclude(p => p.checkBaseInfo)
                    .Include(x => x.endorseSignedInfo)
                        .ThenInclude(u => u.signedPayload)
                            .ThenInclude(p => p.endorserInfo)
                    .Include(x => x.endorseSignedInfo)
                        .ThenInclude(u => u.signedPayload)
                            .ThenInclude(p => p.endorseeInfo),

                "depositcheckinfo" => root
                    .Include(x => x.depositCheckInfo)
                        .ThenInclude(u => u.checkBaseInfo)
                    .Include(x => x.depositCheckInfo)
                        .ThenInclude(u => u.holderInfo),

                "returncheckinfo" => root
                    .Include(x => x.returnCheckInfo)
                        .ThenInclude(u => u.checkBaseInfo)
                    .Include(x => x.returnCheckInfo)
                        .ThenInclude(u => u.returnInfo),

                // 頂層純量欄位（bizDate、checkStatus 等）：不需任何 Include
                _ => root
            };

            return await query
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == id, ct);
        }

        #endregion

        /// <summary>
        /// 查詢條件,查詢付款行支票資料庫
        /// </summary>
        /// <param name="checkinfo"></param>
        /// <remarks></remarks>
        /// <returns></returns>
        [HttpPost]
        //public async Task<ActionResult<SignedData6_1ResponseMsg>> QueryCheckLocal(CheckInfo6_1 checkinfo, CancellationToken ct = default)
        public async Task<ActionResult<List<CheckDBEx>>> QueryCheckLocal(CheckDBExQuery checkinfo, CancellationToken ct = default)
        {
            SignedData6_1ResponseMsg signedData6_1ResponseMsg = new();

            List<CheckDBEx> listCheckInfoDB = new();
            try
            {
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version

                var query = _context.CheckDBExs
                // userUnsignedData ...
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)
                .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)
                .AsSplitQuery()
                ;

                // 可選條件：inquBegD（查詢開始日），只有在傳入非空時才比對
                if (!string.IsNullOrEmpty(checkinfo.inquBegD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqBegStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquBegD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqBegDt1))
                    {
                        inqBegStr = inqBegDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquBegD, out var inqBegDt2))
                    {
                        inqBegStr = inqBegDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqBegStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqBegStr) >= 0);
                    }
                }


                if (!string.IsNullOrEmpty(checkinfo.inquEndD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqEndStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquEndD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqEndDt1))
                    {
                        inqEndStr = inqEndDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquEndD, out var inqEndDt2))
                    {
                        inqEndStr = inqEndDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqEndStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqEndStr) <= 0);
                    }
                }
                // 其餘可選條件：只在來源欄位非空時才加到查詢中（避免原本錯誤的邏輯）

                if (!string.IsNullOrEmpty(checkinfo.checkNo))
                    query = query.Where(c => c.checkNo == checkinfo.checkNo);
                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.checkType))
                    query = query.Where(c => c.checkType == checkinfo.checkType);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                if (!string.IsNullOrEmpty(checkinfo.payeeBkCod))
                {
                    // holderBkCod / endorseeBkCod / payeeBkCod 皆以 9 碼（2 碼交換區 + 7 碼銀行+分行）
                    // 格式存放，但本欄位（提示行代號）原意是 7 碼銀行代碼（見上方被註解掉的
                    // [StringLength(7, MinimumLength = 0)]），且「僅供提示(執票人)」用途的
                    // CheckAccountBinding.payeeBkCod 也只存 7 碼。比對時統一取 7 碼銀行+分行代碼，
                    // 對 9 碼欄位用 Substring(2, 7) 去掉交換區前綴再比對，與 NIECheck 專案
                    // IssueController.PresentOneBank 比對 payeeBkCod 的既有慣例一致，同時維持對舊版
                    // 直接填入 9 碼（payingBkCod）的向後相容。
                    string payeeBkCod7 = checkinfo.payeeBkCod.Length == 9
                        ? checkinfo.payeeBkCod.Substring(2, 7)
                        : checkinfo.payeeBkCod;
                    query = query.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7) == payeeBkCod7)
                    || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7) == payeeBkCod7)
                    || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7) == payeeBkCod7)
                    );
                }

                if (!string.IsNullOrEmpty(checkinfo.payeeAcctInfo))
                    // 修正：原本複製上面 payeeBkCod 區塊時忘記把欄位從「銀行代碼」換成「帳號」，
                    // 導致用 payeeAcctInfo 查詢時其實又比對了一次 holderBkCod／endorseeBkCod／
                    // payeeBkCod（跟上面 payeeBkCod 的條件幾乎一樣），完全沒有真的用帳號欄位去篩。
                    query = query.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderAcctNo == checkinfo.payeeAcctInfo)
                    || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo == checkinfo.payeeAcctInfo)
                    || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo == checkinfo.payeeAcctInfo)
                    );

                if (!string.IsNullOrEmpty(checkinfo.prsnClrgD))
                    query = query.Where(c => c.prsnClrgD == checkinfo.prsnClrgD);


                if (!string.IsNullOrEmpty(checkinfo.checkStatus))
                    query = query.Where(c => c.checkStatus == checkinfo.checkStatus);

                if (!string.IsNullOrEmpty(checkinfo.paidstatus))
                    query = query.Where(c => c.paidstatus == checkinfo.paidstatus);


                // 最後 materialize 查詢（取第一筆或 null）
                /* var checkInfoDBList*/
                listCheckInfoDB = await query.ToListAsync(ct);

                //signedData6_1ResponseMsg.listCheckInfo = _mapper.Map<List<CheckInfo6_2>>(checkInfoDBList);

                //signedData6_1ResponseMsg.recordNum = signedData6_1ResponseMsg.listCheckInfo.Count.ToString();
                ////++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                return Ok(listCheckInfoDB);
                //return Ok(signedData6_1ResponseMsg);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying CheckDBEx locally");
                return Ok(listCheckInfoDB);
            }
        }
        #region query feel

        /// <summary>
        /// 用 FEEL (Friendly Enough Expression Language) 布林運算式查詢符合條件的 <see cref="CheckDBEx"/>。
        /// <paramref name="strFeel"/> 裡的變數名稱對應 CheckDBEx（含其基底類別 CheckDBExEx／CheckDBExExEx）
        /// 序列化成 JSON 之後的屬性名稱，也就是各屬性上的 [JsonPropertyName]（例如
        /// <c>"amt &gt; 1000 and checkStatus = \"Pending\""</c>）；巢狀導覽屬性一樣可以用點記法往下查
        /// （例如 <c>"userUnsignedData.checkInfo.amt"</c>），因為每一列在評估前都會先把完整的巢狀資料
        /// （跟 <see cref="QueryCheckLocal"/> 用同一組 Include 鏈）序列化成一個 JSON context 再交給 FeelSharp。
        /// 用的是 NIECheckCommon 裡 Dispatch.cs（MoveToNextNode）已經在用的同一套 FeelSharp 呼叫方式：
        /// <c>FeelEngine.Create().EvaluateExpression(expr, JsonElement)</c>。
        /// 運算式對某一列評估失敗（IsSuccess=false，例如那一列剛好缺某個巢狀屬性）視為「這列不符合」直接
        /// 跳過，不會讓整支查詢失敗；但如果每一列都失敗，很可能是 strFeel 語法本身有問題，這時候改回傳
        /// 400 附上提示訊息，比回傳一個看起來「查無資料」的空清單更容易除錯。
        /// </summary>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝CheckDBEx 的 JSON 屬性名稱,呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <returns>運算式評估為 true 的所有 CheckDBEx</returns>
        /// <remarks>舉個具體的例子。假設你的情感表達是：amt > 1000 and checkStatus = "Pending" URL-encoded (spaces → %20, > → %3E, = → %3D, " → %22): amt%20%3E%201000%20and%20checkStatus%20%3D%20%22Pending%22</remarks>

        [HttpPost]
        public async Task<ActionResult<List<CheckDBEx>>> QueryCheckFeel(string strFeel, CancellationToken ct = default)
        {
            try
            {
            if (string.IsNullOrWhiteSpace(strFeel))
            {
                return BadRequest("strFeel 不可為空。");
            }

            // 跟 QueryCheckLocal 用同一組 Include 鏈：FEEL 運算式如果查到巢狀路徑（例如
            // userUnsignedData.checkInfo...），對應的導覽屬性必須先載入，不然序列化出來會是 null。
            var query = _context.CheckDBExs
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)
                 .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)
                .AsSplitQuery();

            List<CheckDBEx> allRows = await query.ToListAsync(ct);

            // IgnoreCycles 是保險：CheckDBEx 的巢狀導覽屬性目前看起來是單向樹狀結構（沒有反向參照），
            // 但序列化整棵樹交給 FEEL 引擎用，萬一哪天加了反向導覽屬性，這裡不會直接丟例外。
            var jsonOptions = new System.Text.Json.JsonSerializerOptions
            {
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
            };

            var engine = FeelEngine.Create();
            var matched = new List<CheckDBEx>();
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

            // 一列都沒評估成功：很可能是 strFeel 語法本身有問題，回 400 附上錯誤提示，
            // 比回傳一個看起來「查無資料」的空清單更容易除錯。
            if (successCount == 0 && allRows.Count > 0 && firstError != null)
            {
                return BadRequest(new { error = "FEEL 運算式評估失敗", message = firstError });
            }

            return Ok(matched);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in QueryCheckFeel");
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while evaluating the query.");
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
        /// <summary>
        /// 查詢條件,查詢付款行支票資料庫,使用 FEEL (Friendly Enough Expression Language) 布林運算式 
        /// </summary>
        /// <param name="checkinfo"></param>
        /// <param name="strFeel">FEEL 布林運算式，變數名稱＝CheckDBEx 的 JSON 屬性名稱,呼叫 FEEL 表達式時需要進行 URL 編碼。</param>
        /// <returns>運算式評估為 true 的所有 CheckDBEx</returns>
        /// <remarks>舉個具體的例子。假設你的情感表達是：amt > 1000 and checkStatus = "Pending" URL-encoded (spaces → %20, > → %3E, = → %3D, " → %22): amt%20%3E%201000%20and%20checkStatus%20%3D%20%22Pending%22</remarks>

        [HttpPost("QueryCheckLocalThenFeel")]
        public async Task<ActionResult<List<CheckDBEx>>> QueryCheckLocalThenFeel([FromBody] CheckDBExQueryEX checkinfo, [FromQuery] string? strFeel = null, CancellationToken ct = default)
        {
            if (checkinfo == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            List<CheckDBEx> listCheckInfoDB = new();
            try
            {
                //++++++++++++++++++++++++++++++++++++++++++++++++++++++==
                // Replace the problematic query block with this robust, compile-safe version

                var query = _context.CheckDBExs
                // userUnsignedData ...
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.checkInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bonds)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.bankCheck)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.proofs)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorserInfo)
                .Include(x => x.userUnsignedData)
                    .ThenInclude(u => u.endorsement!)
                        .ThenInclude(e => e.endorseeInfo)
                .Include(x => x.userUnsignedData)
                    // BUGFIX: this eager-load graph never included discntInfo, so
                    // checkInfoDBNew.userUnsignedData.discntInfo was always null in memory here -
                    // even when a DiscntInfo row already existed in the DB for this
                    // UserUnsignedDataId. SendAlter1's discntinfo block then always took the
                    // "create a new one" path (nothing tracked to map onto instead), so re-applying
                    // a 融資註記/撤銷融資註記 on a check that already had one tried to INSERT a
                    // second DiscntInfo row with the same (unique-indexed) UserUnsignedDataId,
                    // throwing DbUpdateException on IX_DiscntInfo_UserUnsignedDataId. Including it
                    // here lets SendAlter1 find and update the existing tracked entity instead.
                    .ThenInclude(u => u.discntInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.userSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.payeeInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.checkBaseInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorserInfo)
                .Include(x => x.endorseSignedInfo)
                    .ThenInclude(u => u.signedPayload)
                        .ThenInclude(p => p.endorseeInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.depositCheckInfo)
                    .ThenInclude(u => u.holderInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.checkBaseInfo)
                .Include(x => x.returnCheckInfo)
                    .ThenInclude(u => u.returnInfo)
                .AsSplitQuery()
                ;

                // 可選條件：inquBegD（查詢開始日），只有在傳入非空時才比對
                if (!string.IsNullOrEmpty(checkinfo.inquBegD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqBegStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquBegD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqBegDt1))
                    {
                        inqBegStr = inqBegDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquBegD, out var inqBegDt2))
                    {
                        inqBegStr = inqBegDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqBegStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqBegStr) >= 0);
                    }
                }


                if (!string.IsNullOrEmpty(checkinfo.inquEndD))
                {
                    // 先嘗試解析使用者傳入的開始日期，並轉成 yyyyMMdd 字串
                    string? inqEndStr = null;
                    if (System.DateTimeOffset.TryParseExact(checkinfo.inquEndD, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var inqEndDt1))
                    {
                        inqEndStr = inqEndDt1.ToString("yyyyMMdd");
                    }
                    else if (System.DateTimeOffset.TryParse(checkinfo.inquEndD, out var inqEndDt2))
                    {
                        inqEndStr = inqEndDt2.ToString("yyyyMMdd");
                    }

                    if (!string.IsNullOrEmpty(inqEndStr))
                    {
                        // 對於固定長度的 yyyyMMdd 字串，字串比較與日期比較等價（lexicographic）
                        query = query.Where(c => c.checkD != null && string.Compare(c.checkD, inqEndStr) <= 0);
                    }
                }
                // 其餘可選條件：只在來源欄位非空時才加到查詢中（避免原本錯誤的邏輯）

                if (!string.IsNullOrEmpty(checkinfo.checkNo))
                    query = query.Where(c => c.checkNo == checkinfo.checkNo);
                if (!string.IsNullOrEmpty(checkinfo.payingBkCod))
                    query = query.Where(c => c.payingBkCod == checkinfo.payingBkCod);

                if (!string.IsNullOrEmpty(checkinfo.checkType))
                    query = query.Where(c => c.checkType == checkinfo.checkType);

                if (!string.IsNullOrEmpty(checkinfo.drwrAcctNo))
                    query = query.Where(c => c.drwrAcctNo == checkinfo.drwrAcctNo);

                if (!string.IsNullOrEmpty(checkinfo.payeeBkCod))
                {
                    // holderBkCod / endorseeBkCod / payeeBkCod 皆以 9 碼（2 碼交換區 + 7 碼銀行+分行）
                    // 格式存放，但本欄位（提示行代號）原意是 7 碼銀行代碼（見上方被註解掉的
                    // [StringLength(7, MinimumLength = 0)]），且「僅供提示(執票人)」用途的
                    // CheckAccountBinding.payeeBkCod 也只存 7 碼。比對時統一取 7 碼銀行+分行代碼，
                    // 對 9 碼欄位用 Substring(2, 7) 去掉交換區前綴再比對，與 NIECheck 專案
                    // IssueController.PresentOneBank 比對 payeeBkCod 的既有慣例一致，同時維持對舊版
                    // 直接填入 9 碼（payingBkCod）的向後相容。
                    string payeeBkCod7 = checkinfo.payeeBkCod.Length == 9
                        ? checkinfo.payeeBkCod.Substring(2, 7)
                        : checkinfo.payeeBkCod;
                    query = query.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderBkCod.Substring(2, 7) == payeeBkCod7)
                    || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod.Substring(2, 7) == payeeBkCod7)
                    || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeBkCod.Substring(2, 7) == payeeBkCod7)
                    );
                }

                if (!string.IsNullOrEmpty(checkinfo.payeeAcctInfo))
                    // 修正：原本複製上面 payeeBkCod 區塊時忘記把欄位從「銀行代碼」換成「帳號」，
                    // 導致用 payeeAcctInfo 查詢時其實又比對了一次 holderBkCod／endorseeBkCod／
                    // payeeBkCod（跟上面 payeeBkCod 的條件幾乎一樣），完全沒有真的用帳號欄位去篩。
                    query = query.Where(c => (c.depositCheckInfo != null && c.depositCheckInfo.holderInfo.holderAcctNo == checkinfo.payeeAcctInfo)
                    || (c.endorseSignedInfo != null && c.endorseSignedInfo.signedPayload.endorseeInfo.endorseeAcctInfo == checkinfo.payeeAcctInfo)
                    || (c.userSignedInfo != null && c.userSignedInfo.signedPayload.payeeInfo.payeeAcctInfo == checkinfo.payeeAcctInfo)
                    );

                if (!string.IsNullOrEmpty(checkinfo.prsnClrgD))
                    query = query.Where(c => c.prsnClrgD == checkinfo.prsnClrgD);


                if (!string.IsNullOrEmpty(checkinfo.checkStatus))
                    query = query.Where(c => c.checkStatus == checkinfo.checkStatus);

                if (!string.IsNullOrEmpty(checkinfo.paidstatus))
                    query = query.Where(c => c.paidstatus == checkinfo.paidstatus);


                // 分頁：避免一次把整個符合條件的查詢結果（含龐大的 Include 關聯圖）全部讀進記憶體，
                // 改成每次只處理一頁 checkinfo（Page/PageSize），FEEL 運算式只會套用在這一頁的資料上。
                int pageSize = checkinfo.PageSize < 1 ? 50 : Math.Min(checkinfo.PageSize, 500);
                // Clamp Page too - without an upper bound, a very large Page combined with pageSize
                // overflows the int math in (page - 1) * pageSize below, wrapping Skip() to a
                // negative/garbage value.
                int maxPage = int.MaxValue / pageSize;
                int page = checkinfo.Page < 1 ? 1 : Math.Min(checkinfo.Page, maxPage);

                // Skip/Take 需要先有穩定的排序，否則分頁結果在不同次查詢之間可能不一致。
                query = query.OrderBy(c => c.Id)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);

                List<CheckDBEx> allRows = await query.ToListAsync(ct);

                // 未提供 strFeel：直接回傳這一頁未經 FEEL 篩選的結果，不呼叫 FEEL 引擎。
                if (string.IsNullOrEmpty(strFeel))
                {
                    return allRows;
                }

                // IgnoreCycles 是保險：CheckDBEx 的巢狀導覽屬性目前看起來是單向樹狀結構（沒有反向參照），
                // 但序列化整棵樹交給 FEEL 引擎用，萬一哪天加了反向導覽屬性，這裡不會直接丟例外。
                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                };

                var engine = FeelEngine.Create();
                var matched = new List<CheckDBEx>();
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
                ////++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                return Ok(matched);

            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in QueryCheckLocalThenFeel");
                return BadRequest("查詢時發生錯誤，請確認查詢條件與 FEEL 運算式是否正確。");
            }
        }
        # endregion query feel

    }
}