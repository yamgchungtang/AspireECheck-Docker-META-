using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mono.TextTemplating;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NLog.Targets;
using NuGet.DependencyResolver;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class CheckMrdfDataController : NIController //中心主管_作業管理_扣帳資料比對
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public CheckMrdfDataController(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary
        /// 中心主管_作業管理_扣帳資料比對
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// </remarks>
		[HttpGet]
        [Trace]
        public async Task<IActionResult> CheckMrdfData()
        {
			/*
			String sql2 = "select mrdf_bill_no,mrdf_acc_id_no,mrdf_txn_amt " +
			              "from mrdf";
			 */
            //----------//----------//----------//----------//----------//
			try
			{
				var query1 = _context.Mrdfs.Where(e => 1 == 1);
				//----------//----------//----------//----------//
                var list1 = await query1.ToListAsync();
				//-----
				int intC1 = list1.Count();
				//----------
				DateTimeOffset dtNow = DateTime.Now;
				
				
				if (intC1 > 5)
				{
					/*
					String sql2 = "select erd_dn, erd_a1,erd_a2,erd_n1 " +
					              "from erd";
					 */
					//----------//----------//----------//----------//----------//
					var query2 = _context.Erds.Where(e => 1 == 1);
					//----------//----------//----------//----------//
					var list2 = await query2.ToListAsync();
					//-----
					int intC2 = list2.Count();
					
					
					if (intC2 > 0)
					{
						foreach (var trace2 in list2)
						{
							string L1 = trace2.ErdDn;
							string L2 = trace2.ErdA1 + "" + trace2.ErdA2 + "" + trace2.ErdN1;
							//----------
							int counter1 = 0;
							
							
							foreach (var trace1 in list1)
							{
								counter1 += 1;
								//----------//----------//----------//----------//----------//
								string R1 = trace1.MrdfBillNo + "" + trace1.MrdfAccIdNo + "" + trace1.MrdfTxnAmt;
								
								
								if (R1 == L2)
									break;
							}
							
							if (counter1 >= intC1)
							{
								var temp = L1.Split("@")[1];
                                L2 = temp.Substring(0, 8);
                                //L2 = L1.Substring(3,8);
								
								if (L2 != dtNow.ToString("yyyyMMdd"))
								{
									/*
									String sql2 = "select * " +
									              "from ldap " +
									              "where erd_dn = '" + L1 + "'";
									 */
									//----------//----------//----------//----------//----------//
									var query3 = _context.Ldaps.Where(e => e.ErdDn == L1);
									//----------//----------//----------//----------//
									var list3 = await query3.ToListAsync();
									//-----
									int intC3 = list3.Count();
									
									
									if (intC3 > 0)
									{
										int counter3 = 0;
										
										
										foreach (var trace3 in list3)
										{
                                            string VMDNStr = "" + trace3.VmDn;
											//-----
											int intF1 = VMDNStr.IndexOf(",");
                                            //----------
                                            string CurrentDNStr = VMDNStr.Substring(intF1+4,5);
											
											
											if ((CurrentDNStr != "Ck05V") && (CurrentDNStr != "Manua"))
                                            {
                                                /*
                                                String sql2 = "UPDATE ldap " +
												              "SET vm_dn='" + TargetDN + "',vm_sdn='" + TargetSDN + "' " +
												              "WHERE erd_dn='" + L1 + "'";
												 */
                                                //----------//----------//----------//----------//----------//
                                                string TargetDNStr = VMDNStr.Substring(0,intF1) + ",dc=" + "Ck05V" + ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";
                                                string TargetSDNStr = "dc=" + "Ck05V" + ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";
                                                //----------//----------//----------//----------//----------//
                                                var bLdapsDB = _context.Ldaps.Where(e => e.ErdDn == L1);


                                                if ((bLdapsDB != null) && (bLdapsDB.ToList().Count > 0))
                                                {
                                                    foreach (var itemDB in bLdapsDB)
                                                    {
                                                        itemDB.VmDn = "" + TargetDNStr;
                                                        itemDB.VmSdn = "" + TargetSDNStr;

                                                        _context.Ldaps.Update(itemDB);
                                                    }

                                                    await _context.SaveChangesAsync();
													
													break;
                                                }
                                            }
										}
									}
								}
							}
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
