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
    //public class CustomersController : ControllerBase
    public class CustomersController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public CustomersController(Identity_DbContext context)
        public CustomersController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/Customers
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<Customer>>> GetCustomers()
        {
            //20240823_David(START)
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
            Add("OTHER_KEY", "客戶維護查詢全部");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.Customers == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功");


                //return await _context.Customers.ToListAsync();
                //return await _context.Customers.Include(e => e.CustomerDevices).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20240823_David
                return await _context.Customers.Include(e => e.CustomerDevices).Include(e => e.RegMaintContracts).AsNoTracking().OrderBy(e => e.CNAME).ThenBy(e => e.CRBRANCHNO).ThenBy(e => e.Id).ToListAsync(); //20241014_David
            }
        }

        // GET: api/Customers/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<Customer>> GetCustomer(long id)
        {
            //20240823_David(START)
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
            Add("OTHER_KEY", "客戶維護查詢id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.Customers == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var customer = await _context.Customers.FindAsync(id);
                //var customer = await _context.Customers.Include(e => e.CustomerDevices).AsNoTracking().FirstAsync(m => m.Id == id); //20240823_David
                var customer = await _context.Customers.Include(e => e.CustomerDevices).Include(e => e.RegMaintContracts).AsNoTracking().FirstAsync(m => m.Id == id); //20240925_David


                if (customer == null)
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功");


                    return customer;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/Customers/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutCustomer(long id, Customer bCustomer)
        {
            //20240823_David(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? "";
            //-----
            var items = remote.Split(":");


            _trace.P_Name = username ?? "";
            _trace.Req_RemoteIP = items[0];
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0";

            Add("TXN_CD", "更新");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "客戶維護更新");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (id != bCustomer.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    //var bCustomerDB = _context.Customers.Include(e => e.CustomerDevices).First(e => e.Id == id);
                    var bCustomerDB = _context.Customers.Include(e => e.CustomerDevices).Include(e => e.RegMaintContracts).Where(e => e.Id == id).FirstOrDefault(); //20240925_David


                    if (bCustomerDB != null)
                    {
                        bool flagDB = false;
                        bool flagDBSub = false; //20240925_David
                        bool flagDBSub2 = false; //20240925_David


                        //- Detail -
                        if ((bCustomerDB.CustomerDevices != null) && (bCustomerDB.CustomerDevices.Count > 0))
                        {
                            if ((bCustomer.CustomerDevices == null) || (bCustomer.CustomerDevices.Count == 0))
                            {
                                foreach (var itemDB in bCustomerDB.CustomerDevices)
                                    _context.CustomerDevices.Remove(itemDB);
                                //----------//----------//----------//----------//----------//
                                if (!flagDB)
                                    flagDB = true;
                            }
                            else
                            {
                                foreach (var itemDB in bCustomerDB.CustomerDevices)
                                {
                                    bool flag = false;


                                    foreach (var item in bCustomer.CustomerDevices)
                                    {
                                        if (item.Id != 0)
                                        {
                                            if (itemDB.Id == item.Id)
                                            {
                                                flag = true;

                                                break;
                                            }
                                        }
                                    }

                                    if (!flag)
                                    {
                                        _context.CustomerDevices.Remove(itemDB);
                                        //----------//----------//----------//----------//----------//
                                        if (!flagDB)
                                            flagDB = true;
                                    }
                                }
                            }
                        }

                        if ((bCustomer.CustomerDevices != null) && (bCustomer.CustomerDevices.Count > 0))
                        {
                            foreach (var item in bCustomer.CustomerDevices)
                            {
                                if (item.Id == 0)
                                {
                                    bCustomerDB.CustomerDevices.Add(new CustomerDevice()
                                        {
                                            ContractNo1 = item.ContractNo1, //20250218_David
                                            ContractNo2 = item.ContractNo2, //20240912_David
                                            //----------
                                            CustomerId = item.CustomerId, //20240925_David
                                            //-----
                                            CID = item.CID, //20240925_David
                                            CNAME = item.CNAME, //20240925_David
                                            CRBRANCHNO = item.CRBRANCHNO, //20241014_David
                                            CUNIT = item.CUNIT, //20241014_David
                                            //----------
                                            DeviceNameClassId = item.DeviceNameClassId, //20240912_David
                                            //-----
                                            ModelNo = item.ModelNo, //20240912_David
                                            DeviceName = item.DeviceName, //20240912_David
                                            SerialNumber = item.SerialNumber,
                                            Status = item.Status, //20240912_David
                                            //----------
                                            InstallDate = item.InstallDate,
                                            //----------
                                            CDateTime = item.CDateTime, //20240925_David
                                            CUserID = item.CUserID, //20240925_David
                                            MDateTime = item.MDateTime, //20240925_David
                                            MUserID = item.MUserID //20240925_David
                                        }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        //- Master -
                        if (bCustomerDB.CUNIT != bCustomer.CUNIT)
                        {
                            bCustomerDB.CUNIT = bCustomer.CUNIT;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub) //20241014_David
                                flagDBSub = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        if (bCustomerDB.CUSER != bCustomer.CUSER)
                        {
                            bCustomerDB.CUSER = bCustomer.CUSER;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        if (bCustomerDB.CTEL1 != bCustomer.CTEL1)
                        {
                            bCustomerDB.CTEL1 = bCustomer.CTEL1;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        if (bCustomerDB.CTEL2 != bCustomer.CTEL2)
                        {
                            bCustomerDB.CTEL2 = bCustomer.CTEL2;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        if (bCustomerDB.CFAX != bCustomer.CFAX)
                        {
                            bCustomerDB.CFAX = bCustomer.CFAX;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bCustomerDB.CCITY != bCustomer.CCITY)
                        {
                            bCustomerDB.CCITY = bCustomer.CCITY;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        if (bCustomerDB.CROAD != bCustomer.CROAD)
                        {
                            bCustomerDB.CROAD = bCustomer.CROAD;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20241014_David
                                flagDBSub2 = true;
                        }
                        //----------
                        //20241014_David
                        /*
                        if (bCustomerDB.CTYPE != bCustomer.CTYPE)
                        {
                            bCustomerDB.CTYPE = bCustomer.CTYPE;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                         */
                        //----------
                        bCustomerDB.MDATE = bCustomer.MDATE; //20240925_David
                        bCustomerDB.MUSERID = bCustomer.MUSERID; //20240925_David
                        if (bCustomerDB.CREMARK != bCustomer.CREMARK)
                        {
                            bCustomerDB.CREMARK = bCustomer.CREMARK;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bCustomerDB.CCLASSLEN != bCustomer.CCLASSLEN)
                        {
                            bCustomerDB.CCLASSLEN = bCustomer.CCLASSLEN;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bCustomerDB.CACCTNOLEN != bCustomer.CACCTNOLEN)
                        {
                            bCustomerDB.CACCTNOLEN = bCustomer.CACCTNOLEN;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bCustomerDB.CCHECKLEN != bCustomer.CCHECKLEN)
                        {
                            bCustomerDB.CCHECKLEN = bCustomer.CCHECKLEN;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bCustomerDB.CEXTLEN != bCustomer.CEXTLEN)
                        {
                            bCustomerDB.CEXTLEN = bCustomer.CEXTLEN;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.Customers.Update(bCustomerDB);

                            await _context.SaveChangesAsync();
                        }
                        if (flagDBSub) //20240925_David
                        {
                            var bCustomerDevicesDB = _context.CustomerDevices.Where(e => e.CustomerId == bCustomer.Id);


                            if ((bCustomerDevicesDB != null) && (bCustomerDevicesDB.ToList().Count > 0))
                            {
                                foreach (var itemDB in bCustomerDevicesDB)
                                {
                                    if (!string.IsNullOrEmpty(bCustomer.CUNIT)) //20241014_David
                                        itemDB.CUNIT = "" + bCustomer.CUNIT;
                                    else
                                        itemDB.CUNIT = null;

                                    _context.CustomerDevices.Update(itemDB);
                                }

                                await _context.SaveChangesAsync();
                            }
                        }
                        if (flagDBSub2) //20240925_David
                        {
                            var bRegMaintRptsDB = _context.RegMaintRpts;


                            if ((bRegMaintRptsDB != null) && (bRegMaintRptsDB.ToList().Count > 0))
                            {
                                foreach (var itemDB2 in bRegMaintRptsDB)
                                {
                                    string CUNITStrDB = "";


                                    if (!string.IsNullOrEmpty(itemDB2.CUNIT)) //20250114_David
                                        CUNITStrDB = "" + itemDB2.CUNIT;
                                    else
                                        CUNITStrDB = "";

                                    if (itemDB2.CustomerId == bCustomer.Id)
                                    {
                                        if (!string.IsNullOrEmpty(bCustomer.CUNIT)) //20250114_David
                                            itemDB2.CUNIT = "" + bCustomer.CUNIT;
                                        else
                                            itemDB2.CUNIT = null;
                                        if (!string.IsNullOrEmpty(bCustomer.CUSER)) //20250114_David
                                            itemDB2.CUSER = "" + bCustomer.CUSER;
                                        else
                                            itemDB2.CUSER = null;
                                        if (!string.IsNullOrEmpty(bCustomer.CTEL1)) //20250114_David
                                        {
                                            if (!string.IsNullOrEmpty(bCustomer.CTEL2))
                                                itemDB2.CTEL = bCustomer.CTEL1 + " " + bCustomer.CTEL2;
                                            else
                                                itemDB2.CTEL = bCustomer.CTEL1 + "";
                                        }
                                        else
                                        {
                                            if (!string.IsNullOrEmpty(bCustomer.CTEL2))
                                                itemDB2.CTEL = "" + bCustomer.CTEL2;
                                            else
                                                itemDB2.CTEL = null;
                                        }
                                        if (!string.IsNullOrEmpty(bCustomer.CCITY)) //20250114_David
                                        {
                                            if (!string.IsNullOrEmpty(bCustomer.CROAD))
                                                itemDB2.CROAD = bCustomer.CCITY + "" + bCustomer.CROAD;
                                            else
                                                itemDB2.CROAD = bCustomer.CCITY + "";
                                        }
                                        else
                                        {
                                            if (!string.IsNullOrEmpty(bCustomer.CROAD))
                                                itemDB2.CROAD = "" + bCustomer.CROAD;
                                            else
                                                itemDB2.CROAD = null;
                                        }
                                        //----------
                                        if (CUNITStrDB == "") //20250114_David
                                        {
                                            if (itemDB2.MaintRptNote.Contains("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")"))
                                            {
                                                if (!string.IsNullOrEmpty(bCustomer.CUNIT))
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + bCustomer.CUNIT + "))");
                                                else
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")");
                                            }
                                        }
                                        else
                                        {
                                            if (itemDB2.MaintRptNote.Contains("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))"))
                                            {
                                                if (!string.IsNullOrEmpty(bCustomer.CUNIT))
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + bCustomer.CUNIT + "))");
                                                else
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")");
                                            }
                                        }

                                        _context.RegMaintRpts.Update(itemDB2);
                                    }
                                    else
                                    {
                                        if (CUNITStrDB == "")
                                        {
                                            if (itemDB2.MaintRptNote.Contains("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")"))
                                            {
                                                if (!string.IsNullOrEmpty(bCustomer.CUNIT))
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + bCustomer.CUNIT + "))");
                                                else
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")");

                                                _context.RegMaintRpts.Update(itemDB2);
                                            }
                                        }
                                        else
                                        {
                                            if (itemDB2.MaintRptNote.Contains("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))"))
                                            {
                                                if (!string.IsNullOrEmpty(bCustomer.CUNIT))
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + bCustomer.CUNIT + "))");
                                                else
                                                    itemDB2.MaintRptNote.Replace("(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + "(" + CUNITStrDB + "))", "(客戶：" + bCustomer.CID + ":" + bCustomer.CNAME + ")");

                                                _context.RegMaintRpts.Update(itemDB2);
                                            }
                                        }
                                    }
                                }

                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomerExists(id))
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        return NotFound();
                    }
                    else
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                        throw;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        // POST: api/Customers
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        public async Task<ActionResult<Customer>> PostCustomer(Customer bCustomer)
        {
            //20240823_David(START)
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
            Add("OTHER_KEY", "客戶維護增加");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.Customers == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.Customers' is null.");
            }
            else
            {
                _context.Customers.Add(bCustomer);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                //return CreatedAtAction("GetCustomer", new { id = customer.Id }, customer);
                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/Customers/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteCustomer(long id)
        {
            //20240823_David(START)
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
            Add("OTHER_KEY", "客戶維護刪除id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.Customers == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var bCustomerDB = _context.Customers.Include(e => e.CustomerDevices).First(e => e.Id == id);
                var bCustomerDB = _context.Customers.Include(e => e.CustomerDevices).Include(e => e.RegMaintContracts).First(e => e.Id == id); //20240925_David


                if (bCustomerDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    bCustomerDB.RegMaintContracts.Clear();

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//
                    _context.Customers.Remove(bCustomerDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool CustomerExists(long id)
        {
            return _context.Customers.Any(e => e.Id == id);
        }
    }
}
