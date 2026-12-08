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
    public class BankGroupController : NIController //中心授權主管_組別維護
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public BankGroupController(MegaContext context)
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
        public async Task<ActionResult<IEnumerable<GenericBankGroup>>> GetBankGroups()
        {
			/*
			String sql = "select brhbankid,brhbankname,brhbankidb,branchno,brhgroupid,workstatus,support,branch,filler1,filler2,stopwork,court_name " +
						 "from brhstatus " +
						 "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            if (_context.Brhstatuses == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                //----------//----------//----------//----------//----------//
                List<GenericBankGroup> outList = new();
                //----------
                var list = await _context.Brhstatuses.OrderBy(e => e.Brhbankid).ThenBy(e => e.Id).ToListAsync();


                foreach (var trace in list)
                {
                    GenericBankGroup lg = new()
					{
						Id = trace.Id,
                        //----------
                        brhbankid = trace.Brhbankid, //分行別
                        brhbankidb = trace.Brhbankidb, //分行代碼
                        brhbankname = trace.Brhbankname, //分行名稱
                        brhgroupid = trace.Brhgroupid, //分行組別
                        //-----
                        branch = trace.Branch, //branch
                        branchno = trace.Branchno, //branch 編號
                        //----------
                        court_name = trace.CourtName, //所屬法院
                        //-----
                        workstatus = trace.Workstatus, //作業狀態(是否納入)
                        support = trace.Support, //support
                        stopwork = trace.Stopwork, //颱風天(是否放假)
                        //----------
                        filler1 = trace.Filler1, //filler1
                        filler2 = trace.Filler2, //filler2
                        filler3 = trace.Filler3, //filler3
                        filler4 = trace.Filler4, //filler4
                        filler5 = trace.Filler5, //filler5
                        filler11 = trace.Filler11, //filler11
                    };


                    outList.Add(lg);
                }

                return outList;
            }
        }

        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<GenericBankGroup>> GetBankGroup(long id)
        {
            /*
			String sql = "select brhbankid,brhbankname,brhbankidb,branchno,brhgroupid,workstatus,support,branch,filler1,filler2,stopwork,court_name " +
						 "from brhstatus " +
						 "where Id=" + id +
						 "order by brhbankid";
			 */
            //----------//----------//----------//----------//----------//
            if (_context.Brhstatuses == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                return NotFound();
            }
            else
            {
                var bBankGroup = await _context.Brhstatuses.FirstAsync(m => m.Id == id);


                if (bBankGroup == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20231228_博士


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20231228_博士
                    //----------//----------//----------//----------//----------//
                    GenericBankGroup lg = new()
                    {
                        Id = bBankGroup.Id,
                        //----------
                        brhbankid = bBankGroup.Brhbankid, //分行別
                        brhbankidb = bBankGroup.Brhbankidb, //分行代碼
                        brhbankname = bBankGroup.Brhbankname, //分行名稱
                        brhgroupid = bBankGroup.Brhgroupid, //分行組別
                        //-----
                        branch = bBankGroup.Branch, //branch
                        branchno = bBankGroup.Branchno, //branch 編號
                        //----------
                        court_name = bBankGroup.CourtName, //所屬法院
                        //-----
                        workstatus = bBankGroup.Workstatus, //作業狀態(是否納入)
                        support = bBankGroup.Support, //support
                        stopwork = bBankGroup.Stopwork, //颱風天(是否放假)
                        //----------
                        filler1 = bBankGroup.Filler1, //filler1
                        filler2 = bBankGroup.Filler2, //filler2
                        filler3 = bBankGroup.Filler3, //filler3
                        filler4 = bBankGroup.Filler4, //filler4
                        filler5 = bBankGroup.Filler5, //filler5
                        filler11 = bBankGroup.Filler11, //filler11
                    };


                    return lg;
                }
            }
        }
        //----------//----------//----------//----------//
        [HttpPut("{id}")]
        [Trace]
        public async Task<IActionResult> PutBankGroup(long id, GenericBankGroup bBankGroup) //20240925_David
        {
            if (id != bBankGroup.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bBankGroupDB = _context.Brhstatuses.First(e => e.Id == id);


                    if (bBankGroupDB != null)
                    {
                        var flagDB = false;


                        //- Detail -
                        //Code Enter Here
                        //- Master -
						/*
                        if (bBankGroupDB.Brhbankid != bBankGroup.brhbankid)
                        {
                            bBankGroupDB.Brhbankid = bBankGroup.brhbankid;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
						 */
                        if (bBankGroupDB.Brhbankidb != bBankGroup.brhbankidb)
                        {
                            bBankGroupDB.Brhbankidb = bBankGroup.brhbankidb;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Brhbankname != bBankGroup.brhbankname)
                        {
                            bBankGroupDB.Brhbankname = bBankGroup.brhbankname;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Brhgroupid != bBankGroup.brhgroupid)
                        {
                            bBankGroupDB.Brhgroupid = bBankGroup.brhgroupid;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //-----
                        if (bBankGroupDB.Branch != bBankGroup.branch)
                        {
                            bBankGroupDB.Branch = bBankGroup.branch;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Branchno != bBankGroup.branchno)
                        {
                            bBankGroupDB.Branchno = bBankGroup.branchno;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bBankGroupDB.CourtName != bBankGroup.court_name)
                        {
                            bBankGroupDB.CourtName = bBankGroup.court_name;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //-----
                        if (bBankGroupDB.Workstatus != bBankGroup.workstatus)
                        {
                            bBankGroupDB.Workstatus = bBankGroup.workstatus;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Support != bBankGroup.support)
                        {
                            bBankGroupDB.Support = bBankGroup.support;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Stopwork != bBankGroup.stopwork)
                        {
                            bBankGroupDB.Stopwork = bBankGroup.stopwork;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bBankGroupDB.Filler1 != bBankGroup.filler1)
                        {
                            bBankGroupDB.Filler1 = bBankGroup.filler1;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Filler2 != bBankGroup.filler2)
                        {
                            bBankGroupDB.Filler2 = bBankGroup.filler2;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Filler3 != bBankGroup.filler3)
                        {
                            bBankGroupDB.Filler3 = bBankGroup.filler3;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Filler4 != bBankGroup.filler4)
                        {
                            bBankGroupDB.Filler4 = bBankGroup.filler4;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Filler5 != bBankGroup.filler5)
                        {
                            bBankGroupDB.Filler5 = bBankGroup.filler5;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bBankGroupDB.Filler11 != bBankGroup.filler11)
                        {
                            bBankGroupDB.Filler11 = bBankGroup.filler11;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.Brhstatuses.Update(bBankGroupDB);

                            await _context.SaveChangesAsync();
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BankGroupExists(id))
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
        public async Task<ActionResult<GenericBankGroup>> PostBankGroup(GenericBankGroup bBankGroup) //20240925_David
        {
            if (_context.Brhstatuses == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return Problem("Entity set 'Identity_DbContext.Brhstatuses' is null.");
            }
            else
            {
                Brhstatus lg = new()
                {
                    //Id = bBankGroup.Id,
                    //----------
                    Brhbankid = bBankGroup.brhbankid, //分行別
                    Brhbankidb = bBankGroup.brhbankidb, //分行名稱
                    Brhbankname = bBankGroup.brhbankname, //分行名稱
                    Brhgroupid = bBankGroup.brhgroupid, //分行組別
                    //-----
                    Branch = bBankGroup.branch, //branch
                    Branchno = bBankGroup.branchno, //branch 編號
                    //----------
                    CourtName = bBankGroup.court_name, //所屬法院
                    //-----
                    Workstatus = bBankGroup.workstatus, //作業狀態(是否納入)
                    Support = bBankGroup.support, //support
                    Stopwork = bBankGroup.stopwork, //颱風天(是否放假)
                    //----------
                    Filler1 = bBankGroup.filler1, //filler1
                    Filler2 = bBankGroup.filler2, //filler2
                    Filler3 = bBankGroup.filler3, //filler3
                    Filler4 = bBankGroup.filler4, //filler4
                    Filler5 = bBankGroup.filler5, //filler5
                    Filler11 = bBankGroup.filler11, //filler11
                };


                _context.Brhstatuses.Add(lg);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                return NoContent(); //20240813_David
            }
        }
        //----------//----------//----------//----------//
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteBankGroup(long id)
        {
            if (_context.Brhstatuses == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                var bBankGroupDB = _context.Brhstatuses.First(e => e.Id == id); //20240925_David


                if (bBankGroupDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    _context.Brhstatuses.Remove(bBankGroupDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David   


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//
        private bool BankGroupExists(long id)
        {
            return _context.Brhstatuses.Any(e => e.Id == id);
        }
    }
	//-----------//-----------//-----------//-----------//-----------//
    public class GenericBankGroup
    {
        public Int64 Id { get; set; } = 0;
        //----------
        [StringLength(9)]
        [Required]
        [Display(Name = "分行別")]
        public string brhbankid { get; set; }
        [StringLength(12)]
        //[Required]
        [Display(Name = "分行代碼")]
        public string? brhbankidb { get; set; }
        [StringLength(40)]
        //[Required]
        [Display(Name = "分行名稱")]
        public string? brhbankname { get; set; }
        [StringLength(3)]
        //[Required]
        [Display(Name = "分行組別")]
        public string? brhgroupid { get; set; }
		//-----
        [StringLength(128)]
        //[Required]
        [Display(Name = "branch")]
        public string? branch { get; set; }
        [StringLength(128)]
        //[Required]
        [Display(Name = "branch 編號")]
        public string? branchno { get; set; }
        //----------
        [StringLength(20)]
        //[Required]
        [Display(Name = "所屬法院")]
        public string? court_name { get; set; }
        //-----
        [StringLength(1)]
        //[Required]
        [Display(Name = "作業狀態(是否納入)")]
        public string? workstatus { get; set; }
        [StringLength(8)]
        //[Required]
        [Display(Name = "support")]
        public string? support { get; set; } = "REDACTED_CONFIGURE_LOCALLY";
        [StringLength(1)]
        //[Required]
        [Display(Name = "颱風天(是否放假)")]
        public string? stopwork { get; set; }
        //----------
        [StringLength(8)]
        //[Required]
        [Display(Name = "filler1")]
        public string? filler1 { get; set; }
        [StringLength(8)]
        //[Required]
        [Display(Name = "filler2")]
        public string? filler2 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "filler3")]
        public string? filler3 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "filler4")]
        public string? filler4 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "filler5")]
        public string? filler5 { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "filler11")]
        public string? filler11 { get; set; }
    }
}
