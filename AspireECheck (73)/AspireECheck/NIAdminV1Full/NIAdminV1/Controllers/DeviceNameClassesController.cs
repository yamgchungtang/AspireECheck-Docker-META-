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
    //public class DeviceNameClassesController : ControllerBase
    public class DeviceNameClassesController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public DeviceNameClassesController(Identity_DbContext context)
        public DeviceNameClassesController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/DeviceNameClasses
		[HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<DeviceNameClass>>> GetDeviceNameClasses()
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
			Add("OTHER_KEY", "設備維護查詢全部");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.DeviceNameClasses == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功");


                //return await _context.DeviceNameClasses.ToListAsync();
                return await _context.DeviceNameClasses.Include(e => e.CustomerDevices).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20240823_David
            }
        }

        // GET: api/DeviceNameClasses/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<DeviceNameClass>> GetDeviceNameClass(long id)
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
            Add("OTHER_KEY", "設備維護查詢id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.DeviceNameClasses == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var deviceNameClass = await _context.DeviceNameClasses.FindAsync(id);
                var deviceNameClass = await _context.DeviceNameClasses.Include(e => e.CustomerDevices).AsNoTracking().FirstAsync(m => m.Id == id); //20240823_David


                if (deviceNameClass == null)
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功");


                    return deviceNameClass;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/DeviceNameClasses/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutDeviceNameClass(long id, DeviceNameClass bDeviceNameClass)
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
            Add("OTHER_KEY", "設備維護更新");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (id != bDeviceNameClass.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bDeviceNameClassDB = _context.DeviceNameClasses.Include(e => e.CustomerDevices).First(e => e.Id == id); //20240925_David


                    if (bDeviceNameClassDB != null) //20240925_David
                    {
                        bool flagDB = false; //20240925_David
                        bool flagDBSub = false; //20240925_David


                        //- Detail -
                        if ((bDeviceNameClassDB.CustomerDevices != null) && (bDeviceNameClassDB.CustomerDevices.Count > 0))
                        {
                            if ((bDeviceNameClass.CustomerDevices == null) || (bDeviceNameClass.CustomerDevices.Count == 0))
                            {
                                foreach (var itemDB in bDeviceNameClassDB.CustomerDevices)
                                    _context.CustomerDevices.Remove(itemDB);
                                //----------//----------//----------//----------//----------//
                                if (!flagDB)
                                    flagDB = true;
                            }
                            else
                            {
                                foreach (var itemDB in bDeviceNameClassDB.CustomerDevices)
                                {
                                    bool flag = false;


                                    foreach (var item in bDeviceNameClass.CustomerDevices)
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

                        if ((bDeviceNameClass.CustomerDevices != null) && (bDeviceNameClass.CustomerDevices.Count > 0))
                        {
                            foreach (var item in bDeviceNameClass.CustomerDevices)
                            {
                                if (item.Id == 0)
                                {
                                    bDeviceNameClassDB.CustomerDevices.Add(new CustomerDevice()
                                        {
                                            ContractNo1 = item.ContractNo1, //20250218_David
                                            ContractNo2 = item.ContractNo2,
                                            //----------
                                            CustomerId = item.CustomerId, //20240925_David
                                            //-----
                                            CID = item.CID, //20240925_David
                                            CNAME = item.CNAME, //20240925_David
                                            CRBRANCHNO = item.CRBRANCHNO, //20241014_David
                                            CUNIT = item.CUNIT, //20241014_David
                                            //----------
                                            DeviceNameClassId = item.DeviceNameClassId,
                                            //-----
                                            ModelNo = item.ModelNo,
                                            DeviceName = item.DeviceName,
                                            SerialNumber = item.SerialNumber,
                                            Status = item.Status,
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
                        if (bDeviceNameClassDB.DeviceName != bDeviceNameClass.DeviceName)
                        {
                            bDeviceNameClassDB.DeviceName = bDeviceNameClass.DeviceName;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub)
                                flagDBSub = true;
                        }
                        //----------
                        bDeviceNameClassDB.MDateTime = bDeviceNameClass.MDateTime; //20240925_David
                        bDeviceNameClassDB.MUserID = bDeviceNameClass.MUserID; //20240925_David

                        if (flagDB)
                        {
                            _context.DeviceNameClasses.Update(bDeviceNameClassDB);

                            await _context.SaveChangesAsync();
                        }
                        if (flagDBSub)
                        {
                            var bCustomerDevicesDB = _context.CustomerDevices.Where(e => e.DeviceNameClassId == bDeviceNameClass.Id);

                        
                            if ((bCustomerDevicesDB != null) && (bCustomerDevicesDB.ToList().Count > 0))
                            {
                                foreach (var itemDB in bCustomerDevicesDB)
                                {
                                    itemDB.DeviceName = bDeviceNameClass.DeviceName;

                                    _context.CustomerDevices.Update(itemDB);
                                }

                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240925_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DeviceNameClassExists(id))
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
        // POST: api/DeviceNameClasses
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        public async Task<ActionResult<DeviceNameClass>> PostDeviceNameClass(DeviceNameClass deviceNameClass)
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
            Add("OTHER_KEY", "設備維護增加");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.DeviceNameClasses == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.DeviceNameClasses' is null.");
            }
            else
            {
                _context.DeviceNameClasses.Add(deviceNameClass);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                //return CreatedAtAction("GetDeviceNameClass", new { id = deviceNameClass.Id }, deviceNameClass);
                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/DeviceNameClasses/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteDeviceNameClass(long id)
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
            Add("OTHER_KEY", "設備維護刪除id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.DeviceNameClasses == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var bDeviceNameClassDB = _context.DeviceNameClasses.Include(e => e.CustomerDevices).First(e => e.Id == id);


                if (bDeviceNameClassDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    _context.DeviceNameClasses.Remove(bDeviceNameClassDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool DeviceNameClassExists(long id)
        {
            return _context.DeviceNameClasses.Any(e => e.Id == id);
        }
    }
}
