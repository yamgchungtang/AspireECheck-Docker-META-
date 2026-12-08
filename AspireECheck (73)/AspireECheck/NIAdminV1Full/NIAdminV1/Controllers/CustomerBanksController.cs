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
    [Route("/api/[controller]/[action]")]
    [ApiController]
    //public class CustomerBanksController : ControllerBase
    public class CustomerBanksController : NIController
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config;
        //----------
        //public CustomerBanksController(Identity_DbContext context)
        public CustomerBanksController(Identity_DbContext context, IYTBConfig config)
        {
            _context = context;
            _config = config;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/CustomerBanks
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<CustomerBank>>> GetCustomerBanks()
        {
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? "";
            //-----
            var items = remote.Split(":");


            _trace.P_Name = username ?? "";
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "銀行維護查詢全部");
            //----------//----------//----------//----------//----------//
            if (_context.CustomerBanks == null)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功");


                return await _context.CustomerBanks.OrderBy(e => e.Id).ToListAsync();
            }
        }

        // GET: api/CustomerBank/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<CustomerBank>> GetCustomerBank(long id)
        {
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? "";
            //-----
            var items = remote.Split(":");


            _trace.P_Name = username ?? "";
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "銀行維護查詢id");
            //----------//----------//----------//----------//----------//
            if (_context.CustomerBanks == null)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var customerBank = await _context.CustomerBanks.FirstAsync(m => m.Id == id);


                if (customerBank == null)
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功");


                    return customerBank;
                }
            }
        }
        //----------//----------//----------//----------//
        //----------//----------//----------//----------//
        // POST: api/CustomerBanks
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        public async Task<ActionResult<CustomerBank>> PostCustomerBank(CustomerBank bCustomerBank)
        {
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? "";
            //-----
            var items = remote.Split(":");


            _trace.P_Name = username ?? "";
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

            Add("TXN_CD", "增加");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "銀行維護增加");
            //----------//----------//----------//----------//----------//
            if (_context.CustomerBanks == null)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.CustomerBanks' is null.");
            }
            else
            {
                _context.CustomerBanks.Add(bCustomerBank);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功");


                return NoContent();
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/CustomerBanks/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteCustomerBank(long id)
        {
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? "";
            //-----
            var items = remote.Split(":");


            _trace.P_Name = username ?? "";
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

            Add("TXN_CD", "刪除");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "銀行維護刪除id");
            //----------//----------//----------//----------//----------//
            if (_context.CustomerBanks == null)
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var bCustomerBankDB = _context.CustomerBanks.First(e => e.Id == id);


                if (bCustomerBankDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    _context.CustomerBanks.Remove(bCustomerBankDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功");


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool CustomerBankExists(long id)
        {
            return _context.CustomerBanks.Any(e => e.Id == id);
        }
    }
}
