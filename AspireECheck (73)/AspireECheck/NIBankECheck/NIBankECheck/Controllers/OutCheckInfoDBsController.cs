using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIECheck
{
    /// <summary>
    /// 付款行支票資料庫 提供用於管理資料庫中的 <see cref="CheckInfoDB"/> 實體的 API 端點。 CRUD 操作包括建立、讀取、更新和刪除記錄。
    /// </summary>
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class OutCheckInfoDBsController : NIController
    {
        private readonly Identity_DbContextOut _context;

        public OutCheckInfoDBsController(Identity_DbContextOut context)
        {
            _context = context;
        }

        // GET: api/CheckInfoDBs
        /// <summary>
        /// 從資料庫中檢索所有支票資訊記錄。
        /// </summary>
        /// <returns>An asynchronous operation that returns an <see cref="ActionResult{T}">ActionResult</see> containing a
        /// collection of <see cref="CheckInfoDB"/> objects. The collection is empty if no records are found.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CheckInfoDB>>> GetCheckInfoDB(CancellationToken ct = default)
        {
            return await _context.CheckInfoDBs
                .Include(x => x.listEndorsementDB)
                .Include(x => x.listProofDB).ThenInclude(y => y.listAttachFiles)
                .Include(x => x.listEndorsementExtendedDB)
                .Include(x => x.listBondDB)
                .Include(x => x.refundInfoDB)
                //.Include(x => x.listProofAttachDB)
                .AsSplitQuery().ToListAsync(ct);
        }

        // GET: api/CheckInfoDBs/5
        /// <summary>
        /// 檢索具有指定識別碼的支票資訊記錄。
        /// </summary>
        /// <param name="id">The unique identifier of the check information record to retrieve.</param>
        /// <returns>An <see cref="ActionResult{CheckInfoDB}"/> containing the check information record if found; otherwise, a
        /// 404 Not Found response.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<CheckInfoDB>> GetCheckInfoDB(long id, CancellationToken ct = default)
        {
            var checkInfoDB = await _context.CheckInfoDBs.FindAsync(id, ct);

            if (checkInfoDB == null)
            {
                return NotFound();
            }

            return checkInfoDB;
        }

        // PUT: api/CheckInfoDBs/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        //[HttpPut("{id}")]
        //public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB checkInfoDB, CancellationToken ct = default)
        //{
        //    if (id != checkInfoDB.Id)
        //    {
        //        return BadRequest();
        //    }

        //    _context.Entry(checkInfoDB).State = EntityState.Modified;

        //    try
        //    {
        //        await _context.SaveChangesAsync(ct);
        //    }
        //    catch (DbUpdateConcurrencyException)
        //    {
        //        if (!CheckInfoDBExists(id))
        //        {
        //            return NotFound();
        //        }
        //        else
        //        {
        //            throw;
        //        }
        //    }

        //    return NoContent();
        //}


        /// <summary>
        /// 使用指定的識別碼更新資料庫中現有的 <see cref="CheckInfoDB"/> 實體。
        /// </summary>
        /// <remarks>This method performs the following operations: <list type="number">
        /// <item><description>Validates that the <paramref name="id"/> matches the <see cref="CheckInfoDB.Id"/> of the
        /// <paramref name="incoming"/> entity.</description></item> <item><description>Retrieves the existing entity
        /// from the database, including its related collections.</description></item> <item><description>Updates scalar
        /// properties of the existing entity without overwriting navigation collections.</description></item>
        /// <item><description>Handles concurrency by setting the original value of the <c>RowRevision</c> property, if
        /// applicable.</description></item> <item><description>Synchronizes the related collections by adding,
        /// updating, or removing items as necessary.</description></item> </list> If a concurrency conflict occurs
        /// during the update, the method checks whether the entity still exists in the database. If the entity does not
        /// exist, a <see cref="NotFoundResult"/> is returned; otherwise, the exception is rethrown.</remarks>
        /// <param name="id">The unique identifier of the <see cref="CheckInfoDB"/> entity to update.</param>
        /// <param name="incoming">The updated <see cref="CheckInfoDB"/> entity containing the new values.</param>
        /// <returns>An <see cref="IActionResult"/> indicating the result of the operation: <list type="bullet">
        /// <item><description><see cref="BadRequestResult"/> if the <paramref name="id"/> does not match the <see
        /// cref="CheckInfoDB.Id"/> of the <paramref name="incoming"/> entity.</description></item>
        /// <item><description><see cref="NotFoundResult"/> if no entity with the specified <paramref name="id"/> exists
        /// in the database.</description></item> <item><description><see cref="NoContentResult"/> if the update is
        /// successful.</description></item> </list></returns>
        // safer Put implementation (示範)
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesDefaultResponseType]
        public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB incoming, CancellationToken ct = default)
        {
            if (id != incoming.Id) return BadRequest();

            //if (!ModelState.IsValid) return BadRequest(ModelState);

            // 手動驗證 Data Annotations
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(incoming);

            if (!Validator.TryValidateObject(incoming, validationContext, validationResults, true))
            {
                var failedProperty = validationResults.First().MemberNames.First();
                var errorMessage = validationResults.First().ErrorMessage;

                return BadRequest(new SignedDataResponseMsg
                {
                    sourceID = "0000000",
                    destID = "0000000",
                    time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                    rCode = "0400",
                    rCodeDesc = $"資料驗證失敗: {string.Join("; ", errorMessage)}"
                });
            }



            // 原本此處以執行時字串前綴比對 ModelState.Keys 忽略巢狀集合（listEndorsementDB 等）的
            // 驗證錯誤，並再檢查一次 ModelState.IsValid。現已改為在 CheckInfoDB 類別上對這 4 個屬性
            // 標註 [ValidateNever]（見 XChangeDBModels.cs），讓 ASP.NET Core 從源頭就不驗證這些欄位；
            // 加上 Program.cs 新增的 ApiBehaviorOptions.InvalidModelStateResponseFactory 會在
            // Action 執行前就攔截其餘的驗證失敗，此處的 ModelState 檢查已無必要，故移除。

            var existing = await _context.CheckInfoDBs
                .Include(x => x.listEndorsementDB)
                .Include(x => x.listProofDB).ThenInclude(y => y.listAttachFiles)
                .Include(x => x.listEndorsementExtendedDB)
                .Include(x => x.listBondDB)
                .Include(x => x.refundInfoDB)
                //.Include(x => x.listProofAttachDB)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (existing == null) return NotFound();

            _context.Entry(existing).CurrentValues.SetValues(incoming);

            if (incoming.RowRevision != null)
            {
                _context.Entry(existing).Property(e => e.RowRevision).OriginalValue = incoming.RowRevision;
            }

            // 確保 incoming 的 list 屬性不是 null（視需求可改為清空 existing）
            incoming.listEndorsementDB ??= new List<EndorsementDB>();
            incoming.listProofDB ??= new List<ProofDB>();
            incoming.listEndorsementExtendedDB ??= new List<EndorsementExtendedDB>();
            incoming.listBondDB ??= new List<BondDB>();
            incoming.refundInfoDB ??= new RefundInfoDB();
            //incoming.listProofAttachDB ??= new List<ProofAttachDB>();

            // 同步子集合（使用 extension helper）
            CollectionSyncHelper.SyncChildCollections(_context, existing, incoming, "list");
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CheckInfoDBExists(id)) return NotFound();
                throw;
            }

            return NoContent();
        }


        private async Task<IActionResult> PutCheckInfoDB00(long id, CheckInfoDB incoming)
        {
            if (id != incoming.Id) return BadRequest();

            var existing = await _context.CheckInfoDBs
                .Include(x => x.listEndorsementDB)
                .Include(x => x.listProofDB).ThenInclude(y => y.listAttachFiles)
                .Include(x=>x.listEndorsementExtendedDB)
                .Include(x=>x.listBondDB)
                .Include(x => x.refundInfoDB)
                //.Include(x=>x.listProofAttachDB)
                // include other collections you expect to update
                .FirstOrDefaultAsync(x => x.Id == id);

            if (existing == null) return NotFound();

            // 1) 更新純量屬性（不直接覆寫導航集合)
            _context.Entry(existing).CurrentValues.SetValues(incoming);

            // 2) 處理 RowRevision (若使用 rowversion 必須設定原始值)
            if (incoming.RowRevision != null)
            {
                _context.Entry(existing).Property(e => e.RowRevision).OriginalValue = incoming.RowRevision;
            }

            // 3) 處理集合：示範 listEndorsementDB 的新增/刪除/更新
            // - 刪除不存在於 incoming 的項目
            var toRemove = existing.listEndorsementDB.Where(e => !incoming.listEndorsementDB.Any(i => i.Id == e.Id)).ToList();
            foreach (var r in toRemove) _context.Remove(r);

            var toRemove1 = existing.listProofDB.Where(e => !incoming.listProofDB.Any(i => i.Id == e.Id)).ToList();
            foreach (var r in toRemove1) _context.Remove(r);

            var toRemove2 = existing.listEndorsementExtendedDB.Where(e => !incoming.listEndorsementExtendedDB.Any(i => i.Id == e.Id)).ToList();
            foreach (var r in toRemove2) _context.Remove(r);

            var toRemove3 = existing.listBondDB.Where(e => !incoming.listBondDB.Any(i => i.Id == e.Id)).ToList();
            foreach (var r in toRemove3) _context.Remove(r);

            //var toRemove4 = existing.listProofAttachDB.Where(e => !incoming.listProofAttachDB.Any(i => i.Id == e.Id)).ToList();
            //foreach (var r in toRemove4) _context.Remove(r);

            // - 新增或更新 incoming 的項目
            foreach (var inc in incoming.listEndorsementDB)
            {
                var existChild = existing.listEndorsementDB.FirstOrDefault(e => e.Id == inc.Id);
                if (existChild == null)
                {
                    // 新增
                    existing.listEndorsementDB.Add(inc);
                }
                else
                {
                    // 更新 child 純量屬性
                    _context.Entry(existChild).CurrentValues.SetValues(inc);
                }
            }
            foreach (var inc in incoming.listProofDB)
            {
                var existChild = existing.listProofDB.FirstOrDefault(e => e.Id == inc.Id);
                if (existChild == null)
                {
                    // 新增
                    existing.listProofDB.Add(inc);
                }
                else
                {
                    // 更新 child 純量屬性
                    _context.Entry(existChild).CurrentValues.SetValues(inc);
                }
            }
            foreach (var inc in incoming.listEndorsementExtendedDB)
            {
                var existChild = existing.listEndorsementExtendedDB.FirstOrDefault(e => e.Id == inc.Id);
                if (existChild == null)
                {
                    // 新增
                    existing.listEndorsementExtendedDB.Add(inc);
                }
                else
                {
                    // 更新 child 純量屬性
                    _context.Entry(existChild).CurrentValues.SetValues(inc);
                }
            }
            foreach (var inc in incoming.listBondDB)
            {
                var existChild = existing.listBondDB.FirstOrDefault(e => e.Id == inc.Id);
                if (existChild == null)
                {
                    // 新增
                    existing.listBondDB.Add(inc);
                }
                else
                {
                    // 更新 child 純量屬性
                    _context.Entry(existChild).CurrentValues.SetValues(inc);
                }
            }
            //foreach (var inc in incoming.listProofAttachDB)
            //{
            //    var existChild = existing.listProofAttachDB.FirstOrDefault(e => e.Id == inc.Id);
            //    if (existChild == null)
            //    {
            //        // 新增
            //        existing.listProofAttachDB.Add(inc);
            //    }
            //    else
            //    {
            //        // 更新 child 純量屬性
            //        _context.Entry(existChild).CurrentValues.SetValues(inc);
            //    }
            //}

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.CheckInfoDBs.Any(e => e.Id == id)) return NotFound();
                throw;
            }

            return NoContent();
        }

        // POST: api/CheckInfoDBs
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        /// <summary>
        /// 建立一個新的 CheckInfoDB 條目並將其新增至資料庫。
        /// </summary>
        /// <remarks>If the operation is successful, the response includes a 201 Created status code and
        /// the newly created resource. The Location header specifies the URI for retrieving the created CheckInfoDB
        /// entry.</remarks>
        /// <param name="checkInfoDB">The CheckInfoDB object to add to the database. Must not be null.</param>
        /// <returns>An ActionResult containing the created CheckInfoDB entry and a Location header with a URI to retrieve the
        /// new resource.</returns>
        [HttpPost]
        public async Task<ActionResult<CheckInfoDB>> PostCheckInfoDB(CheckInfoDB checkInfoDB, CancellationToken ct = default)
        {
            _context.CheckInfoDBs.Add(checkInfoDB);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction("GetCheckInfoDB", new { id = checkInfoDB.Id }, checkInfoDB);
        }

        // DELETE: api/CheckInfoDBs/5
        /// <summary>
        /// 刪除具有指定識別碼的支票資訊記錄。
        /// </summary>
        /// <param name="id">The unique identifier of the check information record to delete.</param>
        /// <returns>An <see cref="IActionResult"/> that represents the result of the delete operation. Returns <see
        /// cref="NotFoundResult"/> if the record does not exist; otherwise, returns <see cref="NoContentResult"/> on
        /// successful deletion.</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCheckInfoDB(long id, CancellationToken ct = default)
        {
            var checkInfoDB = await _context.CheckInfoDBs.FindAsync(id, ct);
            if (checkInfoDB == null)
            {
                return NotFound();
            }

            _context.CheckInfoDBs.Remove(checkInfoDB);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }

        private bool CheckInfoDBExists(long id)
        {
            return _context.CheckInfoDBs.Any(e => e.Id == id);
        }
    }
}
