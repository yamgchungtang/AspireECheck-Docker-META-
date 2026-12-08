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
using NuGet.Protocol;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class MoveReserveDataController : NIController //中心主管_作業管理_轉置保留資料
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public MoveReserveDataController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary
        /// 中心主管_作業管理_轉置保留資料
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<IActionResult> MoveReserveData()
        {
            /*
            ResultSet r1 = s1.executeQuery("select * from ldap where vm_sdn like 'dc=Reserve%'");
			 */
            //----------//----------//----------//----------//----------//
            try
            {
                var query = _context.Ldaps.Where(e => e.VmSdn.StartsWith("dc=Reserve"));
                //----------//----------//----------//----------//
                var list = await query.ToListAsync();
                //-----
                int intC = list.Count();


				if (intC > 0)
				{
                    /*
                    SQL_update.executeUpdate("insert into ldap_temp select * from ldap where vm_sdn like 'dc=Reserve%'");
					 */
                    //----------//----------//----------//
                    var bLdapsDB = _context.Ldaps.Where(e => e.VmSdn.StartsWith("dc=Reserve")).Select(e => new LdapTemp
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


                    _context.LdapTemps.AddRange(bLdapsDB);

                    _context.SaveChangesAsync();
                    //----------//----------//
                    /*
                    SQL_update.executeUpdate("insert into erd_temp select * from erd where erd_dn in (select erd_dn from ldap_temp)");
					 */
                    //----------//----------//----------//
                    var bErdsDB = _context.Erds.Where(erd => _context.LdapTemps.Select(ldaptemp => ldaptemp.ErdDn).Contains(erd.ErdDn)).Select(e => new ErdTemp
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


                    _context.ErdTemps.AddRange(bErdsDB);

                    _context.SaveChangesAsync();
                    //----------//----------//
                    /*
                    SQL_update.executeUpdate("insert into mrdf_temp select * from mrdf where mrdf_bill_no||mrdf_acc_id_no in (select erd_a1||erd_a2 from erd_temp)");
					 */
                    //----------//----------//----------//
                    var bErdsKey = _context.ErdTemps.Select(erd => erd.ErdA1 + erd.ErdA2).ToList();
                    var bMrdfDB = _context.Mrdfs.Where(mrdf => bErdsKey.Contains(mrdf.MrdfBillNo + mrdf.MrdfAccIdNo)).Select(e => new MrdfTemp
                    {
                        Seqno = e.Seqno,
                        MrdfAccIdNo = e.MrdfAccIdNo,
                        MrdfTxnDate = e.MrdfTxnDate,
                        MrdfAccCode = e.MrdfAccCode,
                        MrdfBillNoMark = e.MrdfBillNoMark,
                        MrdfBillNo = e.MrdfBillNo,
                        MrdfTxnAmt = e.MrdfTxnAmt,
                        MrdfBal = e.MrdfBal,
                        MrdfOdLimit = e.MrdfOdLimit,
                        MrdfDeRecNo = e.MrdfDeRecNo,
                        MrdfNonTrCode = e.MrdfNonTrCode,
                        MrdfRelAcNo = e.MrdfRelAcNo,
                        MrdfTelNo = e.MrdfTelNo,
                        MrdfSubNo = e.MrdfSubNo,
                        MrdfSendBank = e.MrdfSendBank,
                        MrdfChnIdCode = e.MrdfChnIdCode,
                        MrdfCustStatus = e.MrdfCustStatus,
                        MrdfEchkMemo = e.MrdfEchkMemo,
                        MrdfBu = e.MrdfBu,
                        MrdfVoiFlag = e.MrdfVoiFlag,
                        MrdfBkpayFlag = e.MrdfBkpayFlag,
                        MrdfCharCode = e.MrdfCharCode,
                        MrdfItemCode = e.MrdfItemCode,
                        MrdfFiller = e.MrdfFiller,
                        Jkid = e.Jkid,
                        MrdfRealAmt = e.MrdfRealAmt,
                        Txnflag = e.Txnflag,
                        PreTrcode = e.PreTrcode,
                        Norflag = e.Norflag,
                        Rejectflag = e.Rejectflag,
                        Reserve1 = e.Reserve1,
                        Reserve2 = e.Reserve2,
                        Reserve3 = e.Reserve3,
                        MrdfFiller2 = e.MrdfFiller2,
                    }).ToList();


                    _context.MrdfTemps.AddRange(bMrdfDB);

                    _context.SaveChanges();
                    //----------//----------//----------//----------//
                    /*
                    result1 = s1.executeQuery("select count(*) as c1 from erd_temp");
                    result1 = s1.executeQuery("select count(*) as c1 from ldap_temp");
                    result1 = s1.executeQuery("select count(*) as c1 from mrdf_temp");
                     */
                    //----------//----------//----------//----------//----------//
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
                        /*
                        SQL_update.executeUpdate("delete from ldap where erd_dn in (select erd_dn from erd_temp)");
                        SQL_update.executeUpdate("delete from erd where erd_dn in (select erd_dn from erd_temp)");
                         */
                        //----------//----------//----------//
                        var bLdapsDB2 = _context.Ldaps.Where(ldap => _context.ErdTemps.Select(erdtemp => erdtemp.ErdDn).Contains(ldap.ErdDn)).ToList();
                        var bErdsDB2 = _context.Erds.Where(erd => _context.ErdTemps.Select(erdtemp => erdtemp.ErdDn).Contains(erd.ErdDn)).ToList();


                        _context.Ldaps.RemoveRange(bLdapsDB2);
                        _context.Erds.RemoveRange(bErdsDB2);

                        _context.SaveChanges();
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
