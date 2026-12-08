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
using NuGet.DependencyResolver;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class RestoreReserveDataController : NIController //中心主管_作業管理_回復保留資料
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public RestoreReserveDataController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary
        /// 中心主管_作業管理_回復保留資料
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<IActionResult> RestoreReserveData()
        {
			/*
			result1 = s1.executeQuery("select count(*) as c1 from erd_temp");
			result1 = s1.executeQuery("select count(*) as c1 from ldap_temp");
			result1 = s1.executeQuery("select count(*) as c1 from mrdf_temp");
			 */
            //----------//----------//----------//----------//----------//
			try
			{
				var query1 = _context.ErdTemps.Where(e => 1 == 1);
				var query2 = _context.LdapTemps.Where(e => 1 == 1);
				var query3 = _context.MrdfTemps.Where(e => 1 == 1);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
                var list2 = await query2.ToListAsync();
                var list3 = await query3.ToListAsync();
				//-----
				int intC1 = list1.Count();
				int intC2 = list2.Count();
				int intC3 = list3.Count();
				
				
				if ((intC1 == intC2) && (intC2 == intC3))
				{
					if (intC1 == 0)
					{
						//Code Enter Here
					}
					else
					{
						/*
						String sql = "select * " +
									 "from mrdf_temp " +
									 "where mrdf_non_tr_code = '00'";
						 */
						//----------//----------//----------//
						query3 = query3.Where(e => e.MrdfNonTrCode == "00");
						//----------//----------//
						var list3_1 = await query3.ToListAsync();
						
						
						if (list3_1.Count > 0)
						{
							foreach (var item3_1 in list3_1)
							{
								/*
								String sql = "update mrdf " +
								             "set mrdf_txn_date = '" + strDate + "',mrdf_non_tr_code='00' " +
								             "where mrdf_acc_id_no = '" + strA2 + "' " +
								               "and mrdf_bill_no = '" + strA1 + "'";
								 */
								//----------//----------//----------//----------//----------//
								string strDate = item3_1.MrdfTxnDate;
								string strA1 = item3_1.MrdfBillNo;
								string strA2 = item3_1.MrdfAccIdNo;
								//----------//----------//----------//----------//----------//
								var bMrdfsDB = _context.Mrdfs.Where(e => (e.MrdfAccIdNo == strA2) && (e.MrdfBillNo == strA1));
								
								
								if ((bMrdfsDB != null) && (bMrdfsDB.ToList().Count > 0))
								{
									foreach (var itemDB in bMrdfsDB)
									{
										itemDB.MrdfTxnDate = "" + strDate;
										itemDB.MrdfNonTrCode = "00";
										
										_context.Mrdfs.Update(itemDB);
									}

									await _context.SaveChangesAsync();
								}
							}
						}
						//----------//----------//----------//----------//
						/*
						 SQL_update.executeUpdate("insert into erd select * from erd_temp");
						 SQL_update.executeUpdate("insert into ldap select * from ldap_temp");
						 */
						//----------//----------//----------//
						var bErdTempsDB = _context.ErdTemps.Where(e => 1 == 1).Select(e => new Erd
							{
								ErdDn = e.ErdDn,
								ErdFile = e.ErdFile,
								ErdFiletrue = e.ErdFiletrue,
								ErdFilefalse = e.ErdFilefalse,
								ErdTime = e.ErdTime,
								ErdUser = e.ErdUser,
								ErdVersion = e.ErdVersion,
								ErdRefcount = e.ErdRefcount,
								ErdNistatus = e.ErdNistatus,
								ErdBeginstatus = e.ErdBeginstatus,
								ErdA1 = e.ErdA1,
								ErdA2 = e.ErdA2,
								ErdA3 = e.ErdA3,
								ErdA4 = e.ErdA4,
								ErdA5 = e.ErdA5,
								ErdA6 = e.ErdA6,
								ErdA7 = e.ErdA7,
								ErdA8 = e.ErdA8,
								ErdA9 = e.ErdA9,
								ErdA10 = e.ErdA10,
								ErdA11 = e.ErdA11,
								ErdA12 = e.ErdA12,
								ErdA13 = e.ErdA13,
								ErdA14 = e.ErdA14,
								ErdA15 = e.ErdA15,
								ErdA16 = e.ErdA16,
								ErdA17 = e.ErdA17,
								ErdA18 = e.ErdA18,
								ErdA19 = e.ErdA19,
								ErdA20 = e.ErdA20,
								ErdN1 = e.ErdN1,
								ErdN2 = e.ErdN2,
								ErdN3 = e.ErdN3,
								ErdN4 = e.ErdN4,
								ErdN5 = e.ErdN5,
								ErdN6 = e.ErdN6,
								ErdN7 = e.ErdN7,
								ErdN8 = e.ErdN8,
								ErdN9 = e.ErdN9,
								ErdN10 = e.ErdN10,
								ErdN11 = e.ErdN11,
								ErdN12 = e.ErdN12,
								ErdN13 = e.ErdN13,
								ErdN14 = e.ErdN14,
								ErdN15 = e.ErdN15,
								ErdN16 = e.ErdN16,
								ErdN17 = e.ErdN17,
								ErdN18 = e.ErdN18,
								ErdN19 = e.ErdN19,
								ErdN20 = e.ErdN20,
								UrlFront = e.UrlFront,
								UrlBack = e.UrlBack,
							}).ToList();
                        var bLdapTempsDB = _context.LdapTemps.Where(e => 1 == 1).Select(e => new Ldap
							{
								ErdDn = e.ErdDn,
								ErdA1 = e.ErdA1,
								ErdA2 = e.ErdA2,
								ErdA3 = e.ErdA3,
								ErdA4 = e.ErdA4,
								ErdA9 = e.ErdA9,
								ErdN1 = e.ErdN1,
								ErdN3 = e.ErdN3,
								ErdN5 = e.ErdN5,
								ErdN17 = e.ErdN17,
								Status = e.Status,
								VmDn = e.VmDn,
								VmSdn = e.VmSdn,
								Lktime = e.Lktime,
								Lkuser = e.Lkuser,
								Hashcode = e.Hashcode,
								TrCode = e.TrCode,
								Itemcode = e.Itemcode,
								Sendbank = e.Sendbank,
							}).ToList();


                        _context.Erds.AddRange(bErdTempsDB);
                        _context.Ldaps.AddRange(bLdapTempsDB);

                        _context.SaveChangesAsync();
                        //----------//----------//----------//----------//
                        /*
						 String sql = "update ldap " +
						              "set vm_sdn = 'dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' " +
						              "where vm_sdn like 'dc=Reserve%'";
						 */
                        //----------//----------//----------//
                        var bLdapsDB_1 = _context.Ldaps.Where(e => e.VmSdn.StartsWith("dc=Reserve"));
						
						
						if ((bLdapsDB_1 != null) && (bLdapsDB_1.ToList().Count > 0))
						{
							foreach (var itemDB4 in bLdapsDB_1)
							{
								itemDB4.VmSdn = "dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";
								
								_context.Ldaps.Update(itemDB4);
							}

							await _context.SaveChangesAsync();
						}
					}
				}
				
				SaveTrace(int.Parse("0"), "成功"); //20240823_David


				return Ok();
            }
			catch (DbUpdateConcurrencyException)
			{
				SaveTrace(int.Parse("1"), "失敗"); //20240823_David


				throw;
			}
        }
    }
}
