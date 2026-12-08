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
	[Route("/api/[controller]/[action]")]
	[ApiController]
	public class NISoftRequestsController : NIController
	{
		#region initial
		private readonly Identity_DbContext _context;
		//private readonly IConfiguration _config;
		private readonly IYTBConfig _config; //20231228_博士
        //----------
		private readonly IAccountService _accountService;
        private readonly ISpireService _SpireService;
		private readonly INISoftRequestService _NISoftRequestService;
        //----------
        //public NISoftRequestsController(Identity_DbContext context, IConfiguration config)
        public NISoftRequestsController(Identity_DbContext context, IYTBConfig config, IAccountService accountService, ISpireService SpireService, INISoftRequestService NISoftRequestService) //20241012_博士
		{
			_context = context;
            _config = config; //20241012_博士
            //----------
            _accountService = accountService;
            _SpireService = SpireService;
			_NISoftRequestService = NISoftRequestService;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/NISoftRequests
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<NISoftRequest>>> GetNISoftRequests()
		{
			//20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
            //-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
			//Add("PARTY_ID", oneCase.ID_NO);
			//Add("PARTY_NAME", oneCase.CustomerName);
			Add("OTHER_KEY", "軟體請求維護查詢全部");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
			if (_context.NISoftRequests == null)
			{
				SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


				return NotFound();
			}
			else
			{
				SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                return await _NISoftRequestService.GetNISoftRequest();
            }
        }

        // GET: api/NISoftRequests/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<NISoftRequest>> GetNISoftRequest(long id)
        {
            //20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "軟體請求維護查詢id");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            if (_context.NISoftRequests == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var niSoftRequest = await _NISoftRequestService.GetNISoftRequest(id);


                if (niSoftRequest == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return niSoftRequest;
                }
            }
        }

        // GET: api/GenericDecisions/5
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<NISoftRequest>>> GetPendingNISoftRequests(string appname)
		{
            //20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
            //-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
            //_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
			//Add("PARTY_ID", oneCase.ID_NO);
			//Add("PARTY_NAME", oneCase.CustomerName);
			Add("OTHER_KEY", "軟體請求維護查詢appname");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
			if (_context.NISoftRequests == null)
			{
				SaveTrace(int.Parse("1"), "失敗"); //20231228_博士

				return NotFound();
			}
			else
            {
                var niSoftRequest = await _NISoftRequestService.GetPendingNISoftRequest(appname);


                if (niSoftRequest == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return niSoftRequest;
                }
			}
		}
		//20231228_博士(START)
		[HttpGet]
		[Trace]
        public async Task<ActionResult<NISoftRequest>> GetNISoftRequestByApplicantCode(string applicantCode)
        {
            //20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
            //-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
            //_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "查詢");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "軟體請求維護查詢applicantCode");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            if (_context.NISoftRequests== null)
			{
				SaveTrace(int.Parse("1"), "失敗");


				return NotFound();
			}
            else
            {
                var niSoftRequest = await _NISoftRequestService.GetNISoftRequestByApplicantCode(applicantCode);


                if (niSoftRequest == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return niSoftRequest;
                }
			}
        }
        //20231228_博士(END)
        //----------//----------//----------//----------//
        // PUT: api/NISoftRequests/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
		[Trace]
		public async Task<bool> PutNISoftRequest(long id, [FromBody] NISoftRequest bNISoftRequest)
		{
			//20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "更新");
			//Add("PARTY_ID", oneCase.ID_NO);
			//Add("PARTY_NAME", oneCase.CustomerName);
			Add("OTHER_KEY", "軟體請求維護更新");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
			if (id != bNISoftRequest.Id)
			{
				SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


				return false;
			}
			else
            {
                bool ret = await _NISoftRequestService.PutNISoftRequest(id, bNISoftRequest);


                if (!ret)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return false;
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return true;
                }
            }
        }
        //----------//----------//----------//----------//
        // POST: api/NISoftRequests
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
		[Trace]
	    public async Task<bool> PostNISoftRequest([FromBody] NISoftRequest bNISoftRequest)
		{
			//20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
            //----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
            //_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "增加");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "軟體請求維護增加");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
			if (_context.NISoftRequests == null)
			{
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return false;
            }
			else
            {
                var ret = await _NISoftRequestService.PostNISoftRequest(bNISoftRequest);


                if (!ret)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return false;
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return true;
                }
            }
		}
        //----------//----------//----------//----------//
        // DELETE: api/NISoftRequests/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpDelete("{id}")]
		[Trace]
		public async Task<bool> DeleteNISoftRequest(long id)
		{
			//20231228_博士(START)
            string username = (string)HttpContext.Items["username"];
            string aud = (string)HttpContext.Items["aud"];
			//----------
            var remote = aud ?? ""; //20240216_博士
			//-----
            var items = remote.Split(":"); //20240216_博士


            _trace.P_Name = username ?? "";
            //_trace.Req_RemoteIP = aud ?? "";
            _trace.Req_RemoteIP = items[0]; //20240216_博士
			//_trace.Req_RemotePort = "0";
            _trace.Req_RemotePort = (items.Count() == 2) ? items[1] : "0"; //20240216_博士

            Add("TXN_CD", "刪除");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "軟體請求維護刪除id");
			//20231228_博士(END)
			//----------//----------//----------//----------//----------//
			if (_context.NISoftRequests == null)
			{
				SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return false;
            }
			else
            {
                var ret = await _NISoftRequestService.DeleteNISoftRequest(id);


                if (!ret)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return false;
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士


                    return true;
                }
            }
		}
        //----------//----------//----------//----------//----------//
        /// <summary>
        /// 在 pdf 檔案中新增提交按鈕
        /// </summary>
        /// <param name="submitButtonDTO">要新增的按鈕的參數。</param>
        /// <returns></returns>
        [HttpGet]
		[Trace]
        public FileContentResult CheckoutNISoftRequestPDFSubmit([FromBody] SubmitButtonDTO submitButtonDTO)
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

            Add("TXN_CD", "增加");
            //Add("PARTY_ID", oneCase.ID_NO);
            //Add("PARTY_NAME", oneCase.CustomerName);
            Add("OTHER_KEY", "在 PDF 檔案中新增提交按鈕");
            //20231228_博士(END)
            //----------//----------//----------//----------//----------//
            return _NISoftRequestService.CheckoutNISoftRequestPDFSubmit(submitButtonDTO);
        }
        //----------//----------//----------//----------//----------//
        /// <summary>
		/// 使用給定的 id 查資料庫中的 pdf 檔。 pdf 檔名為 db 中的 FormFileName。
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public FileContentResult CheckoutNISoftRequestPDFFile(long id)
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
            Add("OTHER_KEY", "軟體管理查詢id, 返回 PDF 檔");
            //----------//----------//----------//----------//----------//
            return _NISoftRequestService.CheckoutNISoftRequestPDFFile(id);
		}
        //----------//----------//----------//----------//----------//
        [HttpGet]
        [Trace]
        public async Task<DataForSign?> DataForSignNISoftRequest(long id)
        {
            return await _NISoftRequestService.DataForSignNISoftRequest(id);
        }
        //----------//----------//----------//----------//
        private bool NISoftRequestExists(long id)
        {
            return (_context.NISoftRequests?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}
