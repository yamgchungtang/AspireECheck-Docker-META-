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

namespace NIECheck
{
    /// <summary>
    /// 提示行支票資料庫 ,提供用於管理資料庫中的 <see cref="CheckInfoDB"/> 實體的 API 端點。 CRUD 操作包括建立、讀取、更新和刪除記錄。
    /// </summary>
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class InCheckInfoDBsController : NIController
    {
        private readonly Identity_DbContext _context;

        public InCheckInfoDBsController(Identity_DbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// 從資料庫中檢索所有支票資訊記錄。
        /// </summary>
        /// <returns>An asynchronous operation that returns an <see cref="ActionResult{T}">ActionResult</see> containing a
        /// collection of <see cref="CheckInfoDB"/> objects. The collection is empty if no records are found.</returns>
        // GET: api/CheckInfoDBs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CheckInfoDB>>> GetCheckInfoDB(CancellationToken ct = default)
        {
            return await _context.CheckInfoDBs.ToListAsync(ct);
        }

        /// <summary>
        /// 檢索具有指定識別碼的支票資訊記錄。
        /// </summary>
        /// <param name="id">The unique identifier of the check information record to retrieve.</param>
        /// <returns>An <see cref="ActionResult{CheckInfoDB}"/> containing the check information record if found; otherwise, a
        /// NotFound result.</returns>
        // GET: api/CheckInfoDBs/5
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
        /// 使用指定的值更新現有的 CheckInfoDB 實體。
        /// </summary>
        /// <remarks>This method performs a full update of the specified CheckInfoDB entity, including its
        /// related child collections. The request will fail if the entity does not exist or if a concurrency conflict
        /// is detected. The method requires that the incoming entity's Id matches the id parameter to prevent
        /// accidental updates to the wrong entity.</remarks>
        /// <param name="id">The unique identifier of the CheckInfoDB entity to update.</param>
        /// <param name="incoming">The updated CheckInfoDB entity data. The Id property must match the value of the id parameter.</param>
        /// <returns>An IActionResult that represents the result of the operation. Returns NoContent if the update is successful;
        /// BadRequest if the input is invalid or the id does not match; or NotFound if the entity does not exist.</returns>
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

            // 此區塊原本以 (1==0 && ...) 永遠停用，等同於刻意不對巢狀集合（listEndorsementDB 等）做
            // 完整 ModelState 驗證。現已改為在 CheckInfoDB 類別上對這 4 個屬性標註 [ValidateNever]
            // （見 XChangeDBModels.cs），讓 ASP.NET Core 從源頭就不驗證這些欄位，語意一致且更明確；
            // 加上 Program.cs 新增的 ApiBehaviorOptions.InvalidModelStateResponseFactory 會在
            // Action 執行前就攔截其餘的驗證失敗，故移除此處永遠不會執行的檢查。

            var existing = await _context.CheckInfoDBs
                .Include(x => x.listEndorsementDB)
                .Include(x => x.listProofDB).ThenInclude(y => y.listAttachFiles)
                .Include(x => x.listEndorsementExtendedDB)
                .Include(x => x.listBondDB)
                .Include(x => x.refundInfoDB)
                //.Include(x => x.listProofAttachDB)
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
        // POST: api/CheckInfoDBs
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        /// <summary>
        /// 在資料庫中建立一個新的 CheckInfoDB 條目。
        /// </summary>
        /// <remarks>If the operation is successful, the response includes a 201 Created status code and
        /// the details of the created CheckInfoDB resource. The Location header in the response points to the endpoint
        /// for retrieving the created resource by its identifier.</remarks>
        /// <param name="checkInfoDB">The CheckInfoDB object to add to the database. Must not be null.</param>
        /// <returns>An ActionResult containing the created CheckInfoDB object and a Location header with a URI to the newly
        /// created resource.</returns>
        [HttpPost]
        public async Task<ActionResult<CheckInfoDB>> PostCheckInfoDB(CheckInfoDB checkInfoDB, CancellationToken ct = default)
        {
            _context.CheckInfoDBs.Add(checkInfoDB);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction("GetCheckInfoDB", new { id = checkInfoDB.Id }, checkInfoDB);
        }

        // DELETE: api/CheckInfoDBs/5
        /// <summary>
        /// 刪除具有指定識別符的 CheckInfoDB 實體。
        /// </summary>
        /// <param name="id">The unique identifier of the CheckInfoDB entity to delete.</param>
        /// <returns>A result indicating the outcome of the delete operation. Returns a 204 No Content response if the entity was
        /// deleted successfully, or a 404 Not Found response if the entity does not exist.</returns>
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
