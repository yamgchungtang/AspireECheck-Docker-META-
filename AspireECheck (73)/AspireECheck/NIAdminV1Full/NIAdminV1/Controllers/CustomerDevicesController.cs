using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common; //20240823_David
using NIAdminV1.Identity;
using NIAdminV1.Models;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")] //20240823_David
    [ApiController]
    //public class CustomerDevicesController : ControllerBase
    public class CustomerDevicesController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public CustomerDevicesController(Identity_DbContext context)
        public CustomerDevicesController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/CustomerDevices
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CustomerDevice>>> GetCustomerDevices()
        {
            if (_context.CustomerDevices == null) //20240823_David
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //SaveTrace(int.Parse("0"), "成功");


                //return await _context.CustomerDevices.ToListAsync();
                return await _context.CustomerDevices.OrderBy(e => e.CNAME).ThenBy(e => e.CRBRANCHNO).ThenBy(e => e.DeviceNameClassId).ThenBy(e => e.SerialNumber).ThenBy(e => e.Id).ToListAsync(); //20241014_David
            }
        }

        // GET: api/CustomerDevices/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CustomerDevice>> GetCustomerDevice(long id)
        {
            if (_context.CustomerDevices == null) //20240823_David
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var customerDevice = await _context.CustomerDevices.FindAsync(id);
                var customerDevice = await _context.CustomerDevices.FirstAsync(m => m.Id == id); //20240823_David


                if (customerDevice == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    //SaveTrace(int.Parse("0"), "成功");


                    return customerDevice;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/CustomerDevices/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCustomerDevice(long id, CustomerDevice bCustomerDevice)
        {
            if (id != bCustomerDevice.Id)
            {
                //SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                _context.Entry(bCustomerDevice).State = EntityState.Modified;

                try
                {
                    //SaveTrace(int.Parse("0"), "成功"); //20240925_David

                    await _context.SaveChangesAsync();


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomerDeviceExists(id))
                    {
                        //SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        return NotFound();
                    }
                    else
                    {
                        //SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        throw;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        // POST: api/CustomerDevices
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<CustomerDevice>> PostCustomerDevice(CustomerDevice customerDevice)
        {
            if (_context.CustomerDevices == null) //20240823_David
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.CustomerDevices' is null.");
            }
            else
            {
                _context.CustomerDevices.Add(customerDevice);

                await _context.SaveChangesAsync();

                //SaveTrace(int.Parse("0"), "成功"); //20240823_David


                //return CreatedAtAction("GetCustomerDevice", new { id = customerDevice.Id }, customerDevice);
                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/CustomerDevices/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomerDevice(long id)
        {
            if (_context.CustomerDevices == null) //20240823_David
            {
                //SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var bCustomerDeviceDB = _context.CustomerDevices.First(e => e.Id == id);


                if (bCustomerDeviceDB == null)
                {
                    //SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    _context.CustomerDevices.Remove(bCustomerDeviceDB);

                    await _context.SaveChangesAsync();

                    //SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool CustomerDeviceExists(long id)
        {
            return _context.CustomerDevices.Any(e => e.Id == id);
        }
    }
}
