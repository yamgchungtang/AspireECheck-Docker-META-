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
    //public class RegMaintRptsController : ControllerBase
    public class RegMaintRptsController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public RegMaintRptsController(Identity_DbContext context)
        public RegMaintRptsController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/RegMaintRpts
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RegMaintRpt>>> GetRegMaintRpts()
        {
            if (_context.RegMaintRpts == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                //return list;
                //return await _context.RegMaintRpts.ToListAsync();
                return await _context.RegMaintRpts.OrderBy(e => e.RegMaintContractId).ThenBy(e => e.CustomerId).ThenBy(e => e.strDate).ThenBy(e => e.strTime).ThenBy(e => e.MaintMon).ThenBy(e => e.SerialNo).ThenBy(e => e.Id).ToListAsync(); //20240823_David
            }
        }

        // GET: api/RegMaintRpts/5
        [HttpGet("{id}")]
        public async Task<ActionResult<RegMaintRpt>> GetRegMaintRpt(long id)
        {
            if (_context.RegMaintRpts == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                //var regMaintRpt = await _context.RegMaintRpts.FindAsync(id);
                var regMaintRpt = await _context.RegMaintRpts.FirstAsync(m => m.Id == id); //20240823_David


                if (regMaintRpt == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return regMaintRpt;
                }
            }
        }

        // GET: api/RegMaintRpts
        [HttpGet]
        [Trace]
        public async Task<ActionResult<ICollection<RegMaintRptDTO>>> GetRegMaintRptDTO(long id) //20241106_Daavid
        {
            ICollection<RegMaintRptDTO> result = new List<RegMaintRptDTO>();


            if (_context.RegMaintRpts == null)
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return result.ToList();
            }
            else
            {
                var regMaintRpt = await _context.RegMaintRpts.FirstAsync(m => m.Id == id);


                if (regMaintRpt == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗");


                    return result.ToList();
                }
                else
                {
                    try
                    {
                        var customerBankList = await _context.CustomerBanks.ToListAsync();
                        var customerList = await _context.Customers.Include(e => e.CustomerDevices).AsNoTracking().Where(e => (e.Id == regMaintRpt.CustomerId)).ToListAsync();
                        var contractList = await _context.RegMaintContracts.Include(e => e.ContractTypes).AsNoTracking().Where(e => (e.Id == regMaintRpt.RegMaintContractId)).ToListAsync();
                        //----------
                        Customer? cus00 = null;
                        RegMaintContract? ctr00 = null;
                        //----------
                        bool flag = false;


                        foreach (var customerBankIn in customerBankList)
                        {
                            foreach (var contractIn in contractList)
                            {
                                if (contractIn.CNAME == customerBankIn.CNAME)
                                {
                                    flag = true;

                                    break;
                                }
                            }

                            if (flag)
                                break;
                        }

                        if (flag)
                        {
                            foreach (var customerIn in customerList) //對於上面找到的每一個客戶
                            {
                                if (customerIn.Id == regMaintRpt.CustomerId)
                                {
                                    cus00 = customerIn;

                                    break;
                                }
                            }
                            foreach (var contractIn in contractList) //對於上面找到的每一個合約
                            {
                                if (contractIn.Id == regMaintRpt.RegMaintContractId)
                                {
                                    ctr00 = contractIn;

                                    break;
                                }
                            }

                            if ((cus00 != null) && (ctr00 != null))
                                result.Add(regMaintRpt.toDTO(cus00, ctr00)); //從 rpt 轉成 rptDTO
                        }

                        //SaveTrace(int.Parse("0"), "成功");


                        return result.ToList();
                    }
                    catch (Exception ex)
                    {
                        //SaveTrace(int.Parse("1"), "失敗");


                        return null;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/RegMaintRpts/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutRegMaintRpt(long id, RegMaintRpt bRegMaintRpt)
        {
            if (id != bRegMaintRpt.Id)
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return BadRequest();
            }
            else
            {
                _context.Entry(bRegMaintRpt).State = EntityState.Modified;

                try
                {
                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士

                    await _context.SaveChangesAsync();


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RegMaintRptExists(id))
                    {
                        //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        return NoContent();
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
        // POST: api/RegMaintRpts
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<RegMaintRpt>> PostRegMaintRpt(RegMaintRpt bRegMaintRpt)
        {
            if (_context.RegMaintRpts == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return Problem("Entity set 'Identity_DbContext.RegMaintRpts' is null.");
            }
            else
            {
                _context.RegMaintRpts.Add(bRegMaintRpt);

                await _context.SaveChangesAsync();

                //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                //return CreatedAtAction("GetRegMaintRpt", new { id = bRegMaintRpt.Id }, bRegMaintRpt);
                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/RegMaintRpts/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRegMaintRpt(long id)
        {
            if (_context.RegMaintRpts == null)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bRegMaintRptDB = await _context.RegMaintRpts.FindAsync(id);


                if (bRegMaintRptDB == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    _context.RegMaintRpts.Remove(bRegMaintRptDB);

                    await _context.SaveChangesAsync();

                    //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool RegMaintRptExists(long id)
        {
            return _context.RegMaintRpts.Any(e => e.Id == id);
        }
    }
}
