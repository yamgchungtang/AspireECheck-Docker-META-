using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;

namespace NIAdminV1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PgLargeobjectsController : ControllerBase
    {
        private readonly MegaContext _context;

        public PgLargeobjectsController(MegaContext context)
        {
            _context = context;
        }

        // GET: api/PgLargeobjects
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PgLargeobject>>> GetPgLargeobjects()
        {
            return await _context.PgLargeobjects.ToListAsync();
        }

        // GET: api/PgLargeobjects/5
        [HttpGet("{id}")]
        public async Task<ActionResult<PgLargeobject>> GetPgLargeobject(int id)
        {
            var pgLargeobject = await _context.PgLargeobjects.FindAsync(id);

            if (pgLargeobject == null)
            {
                return NotFound();
            }

            return pgLargeobject;
        }

        // PUT: api/PgLargeobjects/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutPgLargeobject(int id, PgLargeobject pgLargeobject)
        {
            if (id != pgLargeobject.Loid)
            {
                return BadRequest();
            }

            _context.Entry(pgLargeobject).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PgLargeobjectExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/PgLargeobjects
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<PgLargeobject>> PostPgLargeobject(PgLargeobject pgLargeobject)
        {
            _context.PgLargeobjects.Add(pgLargeobject);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetPgLargeobject", new { id = pgLargeobject.Loid }, pgLargeobject);
        }

        // DELETE: api/PgLargeobjects/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePgLargeobject(int id)
        {
            var pgLargeobject = await _context.PgLargeobjects.FindAsync(id);
            if (pgLargeobject == null)
            {
                return NotFound();
            }

            _context.PgLargeobjects.Remove(pgLargeobject);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool PgLargeobjectExists(int id)
        {
            return _context.PgLargeobjects.Any(e => e.Loid == id);
        }
    }
}
