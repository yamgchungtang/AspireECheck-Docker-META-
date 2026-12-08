using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Models;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")] //20240823_David
    [ApiController]
    //public class RegMaintPaymentsController : ControllerBase
    public class RegMaintPaymentsController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public RegMaintPaymentsController(Identity_DbContext context)
        public RegMaintPaymentsController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/RegMaintPayments
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RegMaintPayment>>> GetRegMaintPayments()
        {
            if (_context.RegMaintPayments == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                //return await _context.RegMaintPayments.ToListAsync();
                return await _context.RegMaintPayments.OrderBy(e => e.RegMaintContractId).ThenBy(e => e.CNo).ThenBy(e => e.Id).ToListAsync(); //20241025_David
            }
        }

        // GET: api/RegMaintPayments/5
        [HttpGet("{id}")]
        public async Task<ActionResult<RegMaintPayment>> GetRegMaintPayment(long id)
        {
            if (_context.RegMaintPayments == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
			else
            {
                //var regMaintPayment = await _context.RegMaintPayments.FindAsync(id);
                var regMaintPayment = await _context.RegMaintPayments.FirstAsync(m => m.Id == id); //20240823_David


                if (regMaintPayment == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return regMaintPayment;
                }
			}
        }
        //----------//----------//----------//----------//
        // PUT: api/RegMaintPayments/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutRegMaintPayment(long id, RegMaintPayment bRegMaintPayment)
        {
            if (id != bRegMaintPayment.Id)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return BadRequest();
            }
            else
            {
                _context.Entry(bRegMaintPayment).State = EntityState.Modified;

                try
                {
                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士

                    await _context.SaveChangesAsync();


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RegMaintPaymentExists(id))
                    {
                        //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        return NotFound();
                    }
                    else
                    {
                        //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        throw;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        // POST: api/RegMaintPayments
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<RegMaintPayment>> PostRegMaintPayment(RegMaintPayment bRegMaintPayment)
        {
            if (_context.RegMaintPayments == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return Problem("Entity set 'Identity_DbContext.RegMaintPayments' is null.");
            }
            else
            {
                _context.RegMaintPayments.Add(bRegMaintPayment);

                await _context.SaveChangesAsync();

                //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                //return CreatedAtAction("GetRegMaintPayment", new { id = bRegMaintPayment.Id }, bRegMaintPayment);
                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/RegMaintPayments/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRegMaintPayment(long id)
        {
            if (_context.RegMaintPayments == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bRegMaintPaymentDB = await _context.RegMaintPayments.FindAsync(id);


                if (bRegMaintPaymentDB == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    _context.RegMaintPayments.Remove(bRegMaintPaymentDB);

                    await _context.SaveChangesAsync();

                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool RegMaintPaymentExists(long id)
        {
            return _context.RegMaintPayments.Any(e => e.Id == id);
        }
    }
}
