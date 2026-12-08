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

namespace NIECheck.Controllers
{
    /// <summary>
    /// 提供用於管理資料庫中的 <see cref="CheckInfoDB"/> 實體的 API 端點。 CRUD 操作包括建立、讀取、更新和刪除記錄。
    /// </summary>
    /// <remarks>This controller supports standard CRUD operations, including retrieving all records,
    /// retrieving a specific record by ID,  creating new records, updating existing records, and deleting records. The
    /// endpoints are exposed under the route "api/CheckInfoDBs".</remarks>
    [Route("api/[controller]")]
    [ApiController]
    public class CheckInfoDBsController : ControllerBase
    {
        //private readonly NIECheckContext _context;
        private readonly Identity_DbContext _context;

        public CheckInfoDBsController(Identity_DbContext context)
        {
            _context = context;
        }

        // GET: api/CheckInfoDBs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CheckInfoDB>>> GetCheckInfoDB(CancellationToken ct = default)
        {
            return await _context.CheckInfoDBs.ToListAsync(ct);
        }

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
        [HttpPut("{id}")]
        //public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB checkInfoDB)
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
        public async Task<IActionResult> PutCheckInfoDB(long id, CheckInfoDB incoming, CancellationToken ct = default)
        {
            if (id != incoming.Id) return BadRequest();
            // 模型驗證失敗現在由 Program.cs 的 ApiBehaviorOptions.InvalidModelStateResponseFactory
            // 統一攔截，驗證不通過時 Action 本體根本不會執行到這裡。CheckInfoDB 的巢狀集合
            // （listEndorsementDB 等）已於 NIECheckCommon 標註 [ValidateNever]，不受此影響。

            var existing = await _context.CheckInfoDBs
                .Include(x => x.listEndorsementDB)
                .Include(x => x.listProofDB)
                .Include(x => x.listEndorsementExtendedDB)
                .Include(x => x.listBondDB)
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
        [HttpPost]
        public async Task<ActionResult<CheckInfoDB>> PostCheckInfoDB(CheckInfoDB checkInfoDB, CancellationToken ct = default)
        {
            _context.CheckInfoDBs.Add(checkInfoDB);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction("GetCheckInfoDB", new { id = checkInfoDB.Id }, checkInfoDB);
        }

        // DELETE: api/CheckInfoDBs/5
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
