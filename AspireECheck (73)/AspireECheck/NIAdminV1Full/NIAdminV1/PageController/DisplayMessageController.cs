using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Models;
using NuGet.DependencyResolver;
using Swashbuckle.AspNetCore.Filters;
using Telerik.SvgIcons;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class DisplayMessageController : NIController //中心經辦_作業管理_業務通訊登打
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public DisplayMessageController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<GenericDisplayMessage>>> GetDisplayMessages()
        {
			/*
			String sql = "select seqno,code,message " +
						 "from displaymessage " +
						 "order by code ;
			 */
            //----------//----------//----------//----------//----------//
            if (_context.Displaymessages == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                //----------//----------//----------//----------//----------//
                List<GenericDisplayMessage> outList = new();
                //----------
                var list = await _context.Displaymessages.OrderBy(e => e.Code).ThenBy(e => e.Id).ToListAsync();


                foreach (var trace in list)
                {
                    GenericDisplayMessage lg = new()
					{
						Id = trace.Id,
                        //----------
                        seqno = trace.Seqno, //序號
						//----------
                        code = trace.Code, //撥放順序
                        message = trace.Message, //訊息
                        status = trace.Status, //顯示狀態
                    };


                    outList.Add(lg);
                }

                return outList;
            }
        }

        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<GenericDisplayMessage>> GetDisplayMessage(long id)
        {
            /*
			String sql = "select seqno,code,message " +
						 "from displaymessage " +
						 "where Id=" + id +
						 "order by code ;
			 */
            //----------//----------//----------//----------//----------//
            if (_context.Displaymessages == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bDisplaymessage = await _context.Displaymessages.FirstAsync(m => m.Id == id);


                if (bDisplaymessage == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                    //----------//----------//----------//----------//----------//
                    GenericDisplayMessage lg = new()
                    {
						Id = bDisplaymessage.Id,
                        //----------
                        seqno = bDisplaymessage.Seqno, //序號
						//----------
                        code = bDisplaymessage.Code, //撥放順序
                        message = bDisplaymessage.Message, //訊息
                        status = bDisplaymessage.Status, //顯示狀態
                    };


                    return lg;
                }
            }
        }
        //----------//----------//----------//----------//
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutDisplayMessage(long id, GenericDisplayMessage bDisplayMessage) //20240925_David
        {
            if (id != bDisplayMessage.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bDisplayMessagDB = _context.Displaymessages.First(e => e.Id == id);


                    if (bDisplayMessagDB != null)
                    {
                        var flagDB = false;


                        //- Detail -
                        //Code Enter Here
                        //- Master -
                        if (bDisplayMessagDB.Seqno != (int)bDisplayMessage.Id)
                        {
                            bDisplayMessagDB.Seqno = (int)bDisplayMessage.Id;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
						//----------
                        if (bDisplayMessagDB.Code != bDisplayMessage.code)
                        {
                            bDisplayMessagDB.Code = bDisplayMessage.code;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bDisplayMessagDB.Message != bDisplayMessage.message)
                        {
                            bDisplayMessagDB.Message = bDisplayMessage.message;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bDisplayMessagDB.Status != bDisplayMessage.status)
                        {
                            bDisplayMessagDB.Status = bDisplayMessage.status;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.Displaymessages.Update(bDisplayMessagDB);

                            await _context.SaveChangesAsync();
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DisplayMessageExists(id))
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
        [HttpPost]
        [Trace]
        public async Task<ActionResult<GenericDisplayMessage>> PostDisplayMessage(GenericDisplayMessage bDisplayMessage) //20240925_David
        {
            if (_context.Displaymessages == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return Problem("Entity set 'Identity_DbContext.DisplayMessages' is null.");
            }
            else
            {
                Displaymessage lg = new()
                {
                    //Id = bDisplayMessage.Id,
                    //----------
                    //Seqno = bDisplayMessage.seqno, //序號
                    //----------
                    Code = bDisplayMessage.code, //撥放順序
                    Message = bDisplayMessage.message, //訊息
                    Status = bDisplayMessage.status, //顯示狀態
                };


                _context.Displaymessages.Add(lg);

                await _context.SaveChangesAsync();
				
                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                return NoContent(); //20240813_David
            }
        }
        //----------//----------//----------//----------//
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteDisplayMessage(long id)
        {
            if (_context.Displaymessages == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                var bDisplayMessagDB = _context.Displaymessages.First(e => e.Id == id); //20240925_David


                if (bDisplayMessagDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    _context.Displaymessages.Remove(bDisplayMessagDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David   


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//
        private bool DisplayMessageExists(long id)
        {
            return _context.Displaymessages.Any(e => e.Id == id);
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    public class GenericDisplayMessage
    {
        public Int64 Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int seqno { get; set; } = 0;
        //----------
        [StringLength(256)]
        //[Required]
        [Display(Name = "撥放順序")]
        public string? code { get; set; }
		
        [StringLength(500)]
        //[Required]
        [Display(Name = "訊息")]
        public string? message { get; set; }
		
        [StringLength(10)]
        //[Required]
        [Display(Name = "顯示狀態")]
        public string? status { get; set; } = "0"; //0: 不顯示,1: 顯示
    }
}
