using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;

namespace NIAdminV1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrhstatusController : NIController
    {
        private readonly MegaContext _context;

        public BrhstatusController(MegaContext context)
        {
            _context = context;
        }

        // GET: api/Brhstatus
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BrhstatusDTO>>> GetBrhstatuses()
        {
            //return await _context.Brhstatuses.ToListAsync();

            try
            {
                var listBrhstatus = (await _context.Brhstatuses.ToListAsync());

                List<BrhstatusDTO> listbrhstatusDTO = listBrhstatus.Select(item =>
                {
                    BrhstatusDTO brhstatusDTO = new();
                    ObjectCloner.DuckCopyDeep(brhstatusDTO, item);
                    return brhstatusDTO;
                }).ToList();

                return Ok(listbrhstatusDTO);
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }

        // GET: api/Brhstatus/5
        [HttpGet("{id}")]
        public async Task<ActionResult<BrhstatusDTO>> GetBrhstatus(int id)
        {
            var brhstatus = await _context.Brhstatuses.FindAsync(id);

            if (brhstatus == null)
            {
                return NotFound();
            }
            var brhstatusDTO = ObjectCloner.DuckCopyDeepT(new BrhstatusDTO(), brhstatus);
            return brhstatusDTO;
        }

        // PUT: api/Brhstatus/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBrhstatus(int id, BrhstatusDTO brhstatusDTO)
        {
            if (id != brhstatusDTO.Id)
            {
                return BadRequest();
            }
            Brhstatus brhstatus = new();
            ObjectCloner.DuckCopyDeep(brhstatus, brhstatusDTO);
            _context.Entry(brhstatus).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BrhstatusExists(id))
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

        // POST: api/Brhstatus
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<BrhstatusDTO>> PostBrhstatus(BrhstatusDTO brhstatusDTO)
        {

            Brhstatus brhstatus = new();
            ObjectCloner.DuckCopyDeep(brhstatus, brhstatusDTO);
            brhstatus.Id = 0;

            _context.Brhstatuses.Add(brhstatus);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetBrhstatus", new { id = brhstatus.Id }, brhstatus);
        }

        // DELETE: api/Brhstatus/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBrhstatus(int id)
        {
            var brhstatus = await _context.Brhstatuses.FindAsync(id);
            if (brhstatus == null)
            {
                return NotFound();
            }

            _context.Brhstatuses.Remove(brhstatus);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool BrhstatusExists(int id)
        {
            return _context.Brhstatuses.Any(e => e.Id == id);
        }
    }

    public partial class BrhstatusCreateDTO
    {
        [Required]
        public string Brhbankid { get; set; }

      
        [StringLength(40)] //分行名稱
        public string Brhbankname { get; set; }

      
        [StringLength(3)]  //組別
        public string Brhgroupid { get; set; }

      
        [StringLength(1)]  //作業狀態
        public string Workstatus { get; set; }

       
        [StringLength(8)]
        public string Support { get; set; }

       
        [StringLength(128)]
        public string Branch { get; set; }

      
        [StringLength(128)]
        public string Branchno { get; set; }

       
        [StringLength(12)]
        public string Brhbankidb { get; set; }

      
        [StringLength(1)]  //颱風天
        public string Stopwork { get; set; }

        [StringLength(8)]
        public string Filler1 { get; set; }

       
        [StringLength(8)]
        public string Filler2 { get; set; }

       
        [StringLength(20)]
        public string Filler3 { get; set; }

       
        [StringLength(20)]
        public string Filler4 { get; set; }

       
        [StringLength(20)]
        public string Filler5 { get; set; }

       
        [StringLength(20)]
        public string Filler11 { get; set; }

      
        [StringLength(20)]   //所屬法院
        public string CourtName { get; set; }
    }

    public class BrhstatusUpdateDTO : BrhstatusCreateDTO
    {
        public int Id { get; set; }
    }

    public class BrhstatusDTO : BrhstatusUpdateDTO
    {
        // Add additional properties here if you want to expose audit fields in the response in the future
    }

}
