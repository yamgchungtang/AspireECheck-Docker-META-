using System;
using System.Collections.Generic;
using System.Diagnostics; //20231228_博士
using System.Drawing; //20231228_博士
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Common.Spire.pdf;
using NIAdminV1.Identity;
using NIAdminV1.Models;
using NIAdminV1.InputModels; //20240112_博士
using NIAdminV1.OutputModels; //20231228_博士
using NIAdminV1.SignModels; //20231228_博士
using Spire.Pdf.Fields; //20240112_博士

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code

namespace NIAdminV1.Controllers
{
    // [Route("api/[controller]")]
    [Route("/api/[controller]/[action]")] //20240925_David
    [ApiController]
    //public class GenericFormCodesController : ControllerBase
    public class GenericFormCodesController : NIController //20240925_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240925_David
        //----------
		private readonly IAccountService _accountService; //20240925_David
        private readonly ISpireService _SpireService; //20240925_David
        //----------
        //public GenericFormCodesController(Identity_DbContext context)
        public GenericFormCodesController(Identity_DbContext context, IYTBConfig config, IAccountService accountService, ISpireService SpireService) //20240925_David
        {
            _context = context;
            _config = config; //20240925_David
            //----------
            _accountService = accountService; //20240925_David
            _SpireService = SpireService; //20240925_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/GenericFormCodes
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<GenericFormCode>>> GetGenericFormCodes()
        {
            //20240925_David(START)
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
            Add("OTHER_KEY", "通用表單編號維護查詢全部");
            //20240925_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericFormCodes == null) //20240925_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功");


                //return await _context.GenericFormCodes.ToListAsync();
                //return await _context.GenericFormCodes.Include(e => e.GenericFormProperties).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20240925_David
                return await _context.GenericFormCodes.Include(e => e.GenericFormProperties).Include(e => e.GenericFormApproveLogs).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20250103_David
            }
        }

        // GET: api/GenericFormCodes/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<GenericFormCode>> GetGenericFormCode(long id)
        {
            //20240925_David(START)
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
            Add("OTHER_KEY", "通用表單編號維護查詢id");
            //20240925_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericFormCodes == null) //20240925_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var genericFormCode = await _context.GenericFormCodes.FindAsync(id);
                //var genericFormCode = await _context.GenericFormCodes.Include(e => e.GenericFormProperties).AsNoTracking().FirstAsync(m => m.Id == id); //20240925_David
                var genericFormCode = await _context.GenericFormCodes.Include(e => e.GenericFormProperties).Include(e => e.GenericFormApproveLogs).AsNoTracking().FirstAsync(m => m.Id == id); //20250103_David


                if (genericFormCode == null) //20240925_David
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功");


                    return genericFormCode;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/GenericFormCodes/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutGenericFormCode(long id, GenericFormCode bGenericFormCode)
        {
            //20240925_David(START)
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
            Add("OTHER_KEY", "通用表單編號維護更新");
            //20240925_David(END)
            //----------//----------//----------//----------//----------//
            if (id != bGenericFormCode.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240925_David


                return BadRequest();
            }
            else
            {
                try
                {
                    //var bGenericFormCodeDB = _context.GenericFormCodes.Include(e => e.GenericFormProperties).First(e => e.Id == id); //20240925_David
                    var bGenericFormCodeDB = _context.GenericFormCodes.Include(e => e.GenericFormProperties).Include(e => e.GenericFormApproveLogs).First(e => e.Id == id); //20250103_David


                    if (bGenericFormCodeDB != null) //20240925_David
                    {
                        var flagDB = false; //20240925_David


                        //- Detail -
                        if ((bGenericFormCodeDB.GenericFormProperties != null) && (bGenericFormCodeDB.GenericFormProperties.Count > 0))
                        {
                            if ((bGenericFormCode.GenericFormProperties == null) || (bGenericFormCode.GenericFormProperties.Count == 0))
                            {
                                foreach (var itemDB in bGenericFormCodeDB.GenericFormProperties)
                                    _context.GenericFormProperties.Remove(itemDB);
                                //----------//----------//----------//----------//----------//
                                if (!flagDB)
                                    flagDB = true;
                            }
                            else
                            {
                                foreach (var itemDB in bGenericFormCodeDB.GenericFormProperties)
                                {
                                    var flag = false;


                                    foreach (var item in bGenericFormCode.GenericFormProperties)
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
                                        _context.GenericFormProperties.Remove(itemDB);
                                        //----------//----------//----------//----------//----------//
                                        if (!flagDB)
                                            flagDB = true;
                                    }
                                }
                            }
                        }

                        if ((bGenericFormCode.GenericFormProperties != null) && (bGenericFormCode.GenericFormProperties.Count > 0)) //20240925_David
                        {
                            foreach (var item in bGenericFormCode.GenericFormProperties)
                            {
                                if (item.Id == 0)
                                {
                                    bGenericFormCodeDB.GenericFormProperties.Add(new GenericFormProperty()
                                        {
                                            Tag = item.Tag,
                                            Value = item.Value,
                                            //----------
										    CreateDateTime = item.CreateDateTime,
										    CreateUserID = item.CreateUserID,
										    ModifyDateTime = item.ModifyDateTime,
										    ModifyUserID = item.ModifyUserID
                                        }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        if ((bGenericFormCode.GenericFormApproveLogs != null) && (bGenericFormCode.GenericFormApproveLogs.Count > 0)) //20250103_David
                        {
                            foreach (var item2 in bGenericFormCode.GenericFormApproveLogs)
                            {
                                if (item2.Id == 0)
                                {
                                    bGenericFormCodeDB.GenericFormApproveLogs.Add(new GenericFormApproveLog()
                                        {
                                            ApproveStep = item2.ApproveStep,
                                            ApproverCode = item2.ApproverCode,
                                            ApproverName = item2.ApproverName,
										    Status = item2.Status,
										    ApproveContent = item2.ApproveContent,
										    ApproveDateTime = item2.ApproveDateTime
                                        }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        //-Master-
                        if (bGenericFormCodeDB.FormCode != bGenericFormCode.FormCode)
                        {
                            bGenericFormCodeDB.FormCode = bGenericFormCode.FormCode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bGenericFormCodeDB.FormName != bGenericFormCode.FormName)
                        {
                            bGenericFormCodeDB.FormName = bGenericFormCode.FormName;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bGenericFormCodeDB.FormFileName != bGenericFormCode.FormFileName)
                        {
                            bGenericFormCodeDB.FormFileName = bGenericFormCode.FormFileName;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bGenericFormCodeDB.FormFileContent != bGenericFormCode.FormFileContent)
                        {
                            bGenericFormCodeDB.FormFileContent = bGenericFormCode.FormFileContent;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bGenericFormCodeDB.Status != bGenericFormCode.Status)
                        {
                            bGenericFormCodeDB.Status = bGenericFormCode.Status;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bGenericFormCodeDB.ApprovePath != bGenericFormCode.ApprovePath)
                        {
                            bGenericFormCodeDB.ApprovePath = bGenericFormCode.ApprovePath;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bGenericFormCodeDB.AgentCode != bGenericFormCode.AgentCode)
                        {
                            bGenericFormCodeDB.AgentCode = bGenericFormCode.AgentCode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        bGenericFormCodeDB.RevisionDateTime = bGenericFormCode.RevisionDateTime;
                        bGenericFormCodeDB.RevisionUserID = bGenericFormCode.RevisionUserID;
                        bGenericFormCodeDB.Revision = bGenericFormCode.Revision;

                        if (flagDB)
                        {
                            _context.Entry(bGenericFormCodeDB).State = EntityState.Modified;

                            //_context.GenericFormCodes.Update(bGenericFormCodeDB);
                            //----------//----------//----------//----------//
                            await _context.SaveChangesAsync();
                        }
                    }

                    SaveTrace(int.Parse("0"), "成功"); //20240925_David


                    return Ok(); //20240925_David
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GenericFormCodeExists(id))
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240925_David


                        return NotFound();
                    }
                    else
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20240925_David


                        throw;
                    }
                }
            }
        }
        //----------//----------//----------//----------//
        // POST: api/GenericFormCodes
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        public async Task<ActionResult<GenericFormCode>> PostGenericFormCode(GenericFormCode genericFormCode)
        {
            //20240925_David(START)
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
            Add("OTHER_KEY", "通用表單編號維護增加");
            //20240925_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericFormCodes == null) //20240925_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.GenericFormCodes' is null.");
            }
            else
            {
                _context.GenericFormCodes.Add(genericFormCode);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240925_David


                //return CreatedAtAction("GetDeviceNameClass", new { id = genericFormCode.Id }, genericFormCode);
                return /*NoContent*/Ok(); //20240925_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/GenericFormCodes/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteGenericFormCode(long id)
        {
            //20240925_David(START)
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
            Add("OTHER_KEY", "通用表單編號維護刪除id");
            //20240925_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericFormCodes == null) //20240925_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                //var bGenericFormCodeDB = _context.GenericFormCodes.Include(e => e.GenericFormProperties).First(e => e.Id == id);
                var bGenericFormCodeDB = _context.GenericFormCodes.Include(e => e.GenericFormProperties).Include(e => e.GenericFormApproveLogs).First(e => e.Id == id); //20250103_David


                if (bGenericFormCodeDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240925_David


                    return NotFound();
                }
                else
                {
                    //- Detail -
                    //Code Enter ere
                    //----------
                    //- Master -
                    _context.GenericFormCodes.Remove(bGenericFormCodeDB);

                    await _context.SaveChangesAsync();

                    SaveTrace(int.Parse("0"), "成功"); //20240925_David


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool GenericFormCodeExists(long id)
        {
            return _context.GenericFormCodes.Any(e => e.Id == id);
        }
    }
}
