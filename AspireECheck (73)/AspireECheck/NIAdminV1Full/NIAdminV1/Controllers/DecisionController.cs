using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class DecisionController : NIController
    {
        #region initial
        private readonly Identity_DbContext _context;
        //private readonly IConfiguration _config;
        private readonly IYTBConfig _config; //20231228_博士
        //----------
        private readonly IDecisionService _service;
        //----------
        //public DecisionController(Identity_DbContext context, IConfiguration config, IDecisionService service)
        public DecisionController(Identity_DbContext context,IYTBConfig config, IDecisionService service) //20231228_博士
        {
            _context = context;
            _config = config; //20231228_博士
            //----------
            _service = service;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 查詢全部決策
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<GenericDecision>>> GetDecisions()
        {
            //20231228_博士(START)
			string username = (string)HttpContext.Items["username"];
			string aud = (string)HttpContext.Items["aud"];
			//----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            //_trace.P_Name = username ?? "";
            _trace.P_Name = username; //20240222_博士
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "決策維護查詢全部");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericDecisions == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                return await _service.GetGenericDecisions();
                //return await _context.BCPRoleGroups.ToListAsync();
            }
        }

        // GET: api/GenericDecisions/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<GenericDecision>> GetDecision(long id)
        {
            //20231228_博士(START)
			string username = (string)HttpContext.Items["username"];
			string aud = (string)HttpContext.Items["aud"];
			//----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            //_trace.P_Name = username ?? "";
            _trace.P_Name = username; //20240222_博士
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "決策維護查詢id");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            if (_context.GenericDecisions == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bGenericDecision = await _service.FindByID(id);


                if (bGenericDecision == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return bGenericDecision;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/GenericDecisions/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutGenericDecision(long id, [FromBody] GenericDecision bGenericDecision)
        {
            //20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
            //-----
            var items = remote.Split(":"); //20240216_博士


            //_trace.P_Name = username ?? "";
            _trace.P_Name = username; //20240222_博士
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
            //_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "更新");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "決策維護更新");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            if (id != bGenericDecision.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return BadRequest();
            }
            else
            {
                try
                {
                    bool ret = await _service.PutGenericDecisions(id, bGenericDecision);


                    if (ret)
                    {
                        SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                        return Ok();
                    }
                    else
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        return NotFound();
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GenericDecisionExists(id))
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        return NotFound();
                    }
                    else
                    {
                        SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                        //return NotFound();
                        throw;
                    }
                }

                //SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                //return NoContent();
            }
        }
        //----------//----------//----------//----------//
        // POST: api/GenericDecisions
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        //public async Task<ActionResult<GenericDecision>> PostGenericDecision([FromBody] GenericDecision bGenericDecision)
        //{
        //    //20231228_博士(START)
        //    string username = (string)HttpContext.Items["username"];
        //    string aud = (string)HttpContext.Items["aud"];
        //    //----------
        //    var remote = aud ?? ""; //20240216_博士
        //    //-----
        //    var items = remote.Split(":"); //20240216_博士


        //    //_trace.P_Name = username ?? "";
        //    _trace.P_Name = username; //20240222_博士
        //    //_trace.Req_RemoteIP = aud ?? "";
        //    _trace.Req_RemoteIP = items[0]; //20240216_博士
        //    //_trace.Req_RemotePort = "0";
        //    _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

        //    Add("TXN_CD", "增加");
        //    //Add("PARTY_ID", oneCase.ID_NO);
        //    //Add("PARTY_NAME", oneCase.CustomerName);
        //    Add("OTHER_KEY", "決策維護增加");
        //    //20231228_博士(END)
        //    //----------//----------//----------//----------//----------//
        //    if (_context.GenericDecisions == null)
        //    {
        //        SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


        //        return Problem("Entity set 'Identity_DbContext.GenericDecisions' is null.");
        //    }
        //    else
        //    {
        //        //await _context.SaveChangesAsync();
        //        await _service.PostGenericDecision(bGenericDecision);

        //        SaveTrace(int.Parse("0"), "成功"); //20231228_博士


        //        return NoContent();
        //    }
        //}
        public async Task<ActionResult<GenericDecision>> PostGenericDecision([FromBody] GenericDecision bGenericDecision)
        {
            // Validate the input
            if (bGenericDecision == null)
            {
                SaveTrace(1, "失敗 - 無效的請求");
                return BadRequest("無效的請求: GenericDecision 不能為空");
            }

            // Extract user and remote info
            string username = HttpContext.Items["username"] as string ?? string.Empty;
            string aud = HttpContext.Items["aud"] as string ?? string.Empty;

            var items = aud.Split(":");
            _trace.P_Name = username;
            _trace.Req_RemoteIP = items.Length > 0 ? items[0] : string.Empty;
            _trace.Req_RemotePort = items.Length > 1 ? items[1] : "0";

            Add("TXN_CD", "增加");
            Add("OTHER_KEY", "決策維護增加");

            // Ensure database context is valid
            if (_context.GenericDecisions == null)
            {
                SaveTrace(1, "失敗 - DB 連接錯誤");
                return Problem("Entity set 'Identity_DbContext.GenericDecisions' is null.");
            }

            // Add the new entity
            var createdDecision = await _service.PostGenericDecision(bGenericDecision);

            if (createdDecision == null)
            {
                SaveTrace(1, "失敗 - 新增失敗");
                return StatusCode(500, "無法新增 GenericDecision");
            }

            SaveTrace(0, "成功");

            // Return the created entity with 200 OK instead of 201 Created
            return Ok(createdDecision);
        }



        //----------//----------//----------//----------//
        // DELETE: api/GenericDecisions/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteGenericDecision(long id)
        {
			//20231228_博士(START)
			string username = (string)HttpContext.Items["username"];
			string aud = (string)HttpContext.Items["aud"];
			//----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            //_trace.P_Name = username ?? "";
            _trace.P_Name = username; //20240222_博士
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

			Add("TXN_CD", "刪除");
			//Add("PARTY_ID", oneCase.ID_NO);
			//Add("PARTY_NAME", oneCase.CustomerName);
			Add("OTHER_KEY", "決策維護刪除id");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
            if (_context.GenericDecisions == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bGenericDecision = await _context.GenericDecisions.FindAsync(id);


                if (bGenericDecision == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    await _service.DeleteGenericDecision(id);

                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 取得給定Reg-Path的權限角色或拒絕角色
        /// </summary>
        /// <param name="Req_Path"></param>
        /// <param name="nMode">1：許可角色 2：拒絕角色</param>
        /// <returns></returns>
        /// <remarks>以 '-' 開頭的拒絕角色，否則為權限角色。 </remarks>
        [HttpGet]
        public List<string> AllowRoles(string Req_Path, int nMode)
        {
            return _service.AllowRoles(Req_Path, nMode);
        }

        /// <summary>
        /// 確定給定的sRole是Rea-Path的權限角色
        /// </summary>
        /// <param name="Req_Path"></param>
        /// <param name="sRole">角色名稱</param>
        /// <returns></returns>
        [HttpGet]
        public bool IsRoleAllowed(string Req_Path, string sRole)
        {
            return _service.IsRoleAllowed(Req_Path, sRole);
        }
        /// <summary>
        /// 確定給定的sRole是Rea-Path的拒絕角色
        /// </summary>
        /// <param name="Req_Path"></param>
        /// <param name="sRole">角色名稱</param>
        /// <returns></returns>
        [HttpGet]
        public bool IsRoleNotAllowed(string Req_Path, string sRole)
        {
            return _service.IsRoleNotAllowed(Req_Path, sRole);
        }
        //----------//----------//----------//----------//
        private bool GenericDecisionExists(long id)
        {
            return (_context.GenericDecisions?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}
