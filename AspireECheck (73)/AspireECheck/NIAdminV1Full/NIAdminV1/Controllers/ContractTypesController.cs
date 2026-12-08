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
    //public class ContractTypesController : ControllerBase
    public class ContractTypesController : NIController //20240823_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public ContractTypesController(Identity_DbContext context)
        public ContractTypesController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/ContractTypes
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<ContractType>>> GetContractTypes()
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
            Add("OTHER_KEY", "合約類型維護查詢全部");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.ContractTypes == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功");


                return await _context.ContractTypes.Include(e => e.RegMaintContracts).AsNoTracking().OrderBy(e => e.code).ThenBy(e => e.Id).ToListAsync(); //20240925_David
            }
        }

        // GET: api/ContractType/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<ContractType>> GetContractType(long id)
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
            Add("OTHER_KEY", "合約類型維護查詢id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.ContractTypes == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var contractType = await _context.ContractTypes.Include(e => e.RegMaintContracts).AsNoTracking().FirstAsync(m => m.Id == id); //20240925_David


                if (contractType == null)
                {
                    SaveTrace(int.Parse("1"), "失敗");


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功");


                    return contractType;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/contractTypes/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutContractType(long id, ContractType bContractType)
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
            Add("OTHER_KEY", "合約類型維護更新");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (id != bContractType.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bContractTypeDB = _context.ContractTypes.Include(e => e.RegMaintContracts).Where(e => e.Id == id).FirstOrDefault(); //20240925_David


                    if (bContractTypeDB != null)
                    {
                        var flagDB = false;


                        //- Detail -
                        //Code Enter Here
                        //- Master -
                        if (bContractTypeDB.Value != bContractType.Value)
                        {
                            bContractTypeDB.Value = bContractType.Value;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bContractTypeDB.description != bContractType.description)
                        {
                            bContractTypeDB.description = bContractType.description;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        bContractTypeDB.MDateTime = bContractType.MDateTime; //20240925_David
                        bContractTypeDB.MUserID = bContractType.MUserID; //20240925_David

                        if (flagDB)
                        {
                            _context.ContractTypes.Update(bContractTypeDB);
                            //----------//----------//----------//----------//
                            await _context.SaveChangesAsync();
                        }
                    }

                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ContractTypeExists(id))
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
        // POST: api/ContractTypes
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        public async Task<ActionResult<ContractType>> PostContractType(ContractType bContractType)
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
            Add("OTHER_KEY", "合約類型維護增加");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.ContractTypes == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return Problem("Entity set 'Identity_DbContext.ContractTypes' is null.");
            }
            else
            {
                _context.ContractTypes.Add(bContractType);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                return NoContent(); //20240823_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/ContractTypes/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteContractType(long id)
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
            Add("OTHER_KEY", "合約類型維護刪除id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.ContractTypes == null) //20240823_David
            {
                SaveTrace(int.Parse("1"), "失敗");


                return NotFound();
            }
            else
            {
                var bContractTypeDB = _context.ContractTypes.Include(e => e.RegMaintContracts).First(e => e.Id == id); //20240925_David


                if (bContractTypeDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    bContractTypeDB.RegMaintContracts.Clear();

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//
                    _context.ContractTypes.Remove(bContractTypeDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        private bool ContractTypeExists(long id)
        {
            return _context.ContractTypes.Any(e => e.Id == id);
        }
    }
}
