using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;

namespace NIAdminV1.MegaController
{
	[Route("/api/[controller]/[action]")]
	[ApiController]
	public class OperationProcessEnqueryController1 : NIController //中心主管
	{
		#region initial
		private readonly MegaContext _context;
		//----------
		public OperationProcessEnqueryController1(MegaContext context)
		{
			_context = context;
		}
		#endregion initial
		//----------//----------//----------//----------//----------//
		/// <summary>
		/// 報表查詢 - 作業流程監控(作業流程監控)
		/// </summary>
		/// <returns></returns>
		/// <remarks>
		/// 輸入欄位: 無
		/// 輸出欄位: ID, 序號, 總張數, 總金額
		/// </remarks>
		[HttpPut]
		public async Task<List<OperationProcessEnquiryDTOout11>> BCPQueryOperationProcess11()
		{
			/*
			//今日提回票據媒體檔
			String sql = "select count(*), sum(to_number(mrdf_txn_amt, '9999999999999')) " +
			             "from mrdf " +
			             "where substring(mrdf_acc_id_no, 1, 3) in (select brhbankid " +
			                                                       "from brhstatus " +
			                                                       "where workstatus = '1')";
			//目前提回系統處理情況
			String sql = "select count(*), sum(erd_n1) " +
			             "from erd";
			 */
			//----------//----------//----------//----------//----------//
			List<OperationProcessEnquiryDTOout11> outList = new();


			try
			{
				var query1_1 = _context.Mrdfs.Where(e => 1 == 1);
				var query1_2 = _context.Brhstatuses.Where(e => 1 == 1);
				var query2 = _context.Erds.Where(e => 1 == 1);


				query1_2 = query1_2.Where(e => (e.Workstatus == "1")); // all working branch
				//----------//----------//----------//----------//
				var list1_1 = await query1_1.ToListAsync();  // Mrdfs
                var list1_2 = await query1_2.ToListAsync();// all working branch
                var list2 = await query2.ToListAsync();
				//----------
				int counter1 = 0;
				int counter2 = 0;
				int counter5 = 0;
				decimal amount1 = 0;
				decimal amount2 = 0;


				foreach (var trace1_1 in list1_1) // // Mrdfs
                {
					foreach (var trace1_2 in list1_2)
					{
						if (trace1_1.MrdfAccIdNo.Substring(0, 3) == trace1_2.Brhbankid)
						{
							//今日提回票據媒體檔(總數)
							counter1 += 1;
							amount1 += Convert.ToDecimal(trace1_1.MrdfTxnAmt);

							break;
						}
					}
				}
				foreach (var trace2 in list2)
				{
					//目前提回系統處理情況
					counter2 += 1;
					amount2 += Convert.ToDecimal(trace2.ErdN1);
				}
				//----------//----------//----------//----------//----------//
				OperationProcessEnquiryDTOout11 lg1 = new()
				{
					Id = 1,
					//----------
					SeqNum = 1, //序號
								//----------
					ProcessNanme = "今日提回票據媒體檔(總數)", //流程名稱
					TotalCount = counter1.ToString(), //總張數
					TotalAmount = amount1.ToString(), //總金額
				};
				OperationProcessEnquiryDTOout11 lg2 = new()
				{
					Id = 2,
					//----------
					SeqNum = 2, //序號
								//----------
					ProcessNanme = "目前提回系統處理情況", //流程名稱
					TotalCount = counter2.ToString(), //總張數
					TotalAmount = amount2.ToString(), //總金額
				};


				outList.Add(lg1);
				outList.Add(lg2);
			}
			catch (DbUpdateConcurrencyException)
			{
				outList = new();

				SaveTrace(int.Parse("1"), "失敗");
			}


			return outList;
		}
		/// <summary>
		/// 報表查詢 - 作業流程監控(關鍵流程細目)
		/// </summary>
		/// <returns></returns>
		/// <remarks>
		/// 輸入欄位: 分行別
		/// 輸出欄位: ID, 序號, 總張數, 總金額
		/// </remarks>
		[HttpPut]
		public async Task<List<OperationProcessEnquiryDTOout11>> BCPQueryOperationProcess12()
		{
			return await BCPQueryOperationProcess18();
            /*
			//問題票補登打
			String sql = "select count(*) " +
			             "from ldap " +
			             "where vm_sdn = 'dc=Manual1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX'";
			//MICR 差額登打
			String sql = "select count(*) " +
			             "from ldap " +
			             "where vm_sdn = 'dc=Key9192,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX'";
			//退票登打
			String sql = "select count(*)" + strA1 + " " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=CheckNO1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX')";
			//分行經辦待處理
			String sql = "select count(*) " +
			             "from ldap " +
			             "where vm_sdn = 'dc=Branch1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX'";
			//分行主管待處理
			String sql = "select count(*) " +
			             "from ldap " +
			             "where vm_sdn = 'dc=Branch2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX'";
			//目前提回票據已退票
			String sql = "select count(*), sum(to_number(amt, '9999999999999')) " +
			             "from zt_dohf " +
			             "where delmark <> '1' " +
			               "and (rres <> '91' and rres <> '92')";
			//目前提回票據成功兌付
			String sql = "select count(*) " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=CheckOK,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX') " +
			               "and erd_n5 = 0";
			//目前提回票據已備付
			String sql = "select count(*) " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=CheckOK,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX') " +
			               "and erd_n5 = 1";
			//中心待處理
			String sql = "select count(*) " +
			             "from ldap " +
			             "where vm_sdn = 'dc=ExManual1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Item2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Seal1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=CheckNO2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn ='dc=CheckNO13,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX'";
			//大額印鑑核對票據
			String sql = "select count(*)" + strA1 + " " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=Seal2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX')";
			//票據保留
			String sql = "select count(*)" + strA1 + " " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=Reserve,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX')";
			//系統待處理
			String sql = "select count(*)" + strA1 + " " +
			             "from erd " +
			             "where erd_dn in (select erd_dn " +
						                  "from ldap " +
						                  "where vm_sdn = 'dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Ck05V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=CheckNO3,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Deal9192,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=Taking,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=ExreCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX' or vm_sdn = 'dc=ItemCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX')";
			 */
            //----------//----------//----------//----------//----------//
            List<OperationProcessEnquiryDTOout11> outList = new();


			try
			{
				var query1 = _context.Erds.Where(e => 1 == 1);
				var query2 = _context.Ldaps.Where(e => 1 == 1);
				var query3 = _context.ZtDohfs.Where(e => 1 == 1);


				query3.Where(e => (e.Delmark == "1") && ((e.Rres != "91") && (e.Rres != "92")));
				//----------//----------//----------//----------//
				var list1 = await query1.ToListAsync();
				var list2 = await query2.ToListAsync();
				var list3 = await query3.ToListAsync();
				//----------
				int counter1 = 0;
				int counter2 = 0;
				int counter3 = 0;
				int counter4 = 0;
				int counter5 = 0;
				int counter6 = 0;
				int counter7 = 0;
				int counter8 = 0;
				int counter9 = 0;
				int counter10 = 0;
				int counter11 = 0;
				int counter12 = 0;
				//decimal amount1 = 0;
				//decimal amount2 = 0;
				//decimal amount3 = 0;
				//decimal amount4 = 0;
				//decimal amount5 = 0;
				//decimal amount6 = 0;
				//decimal amount7 = 0;
				//decimal amount8 = 0;
				//decimal amount9 = 0;
				//decimal amount11 = 0;
				//decimal amount11 = 0;
				//decimal amount12 = 0;


				foreach (var trace1 in list1)
				{
					bool flag3 = false;
					bool flag7 = false;
					bool flag8 = false;
					bool flag10 = false;
					bool flag11 = false;
					bool flag12 = false;


					foreach (var trace2 in list2)
					{
						if (trace1.ErdDn == trace2.ErdDn)
						{
							if (trace2.VmSdn == "dc=CheckNO1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							{
								//退票登打
								if (!flag3)
								{
									counter3 += 1;

									flag3 = true;
								}
							}
							else if (trace2.VmSdn == "dc=CheckOK,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							{
								if (trace1.ErdN5 == 0)
								{
									//目前提回票據成功兌付
									if (!flag7)
									{
										counter7 += 1;

										flag7 = true;
									}
								}
								if (trace1.ErdN5 == 1)
								{
									//目前提回票據已備付
									if (!flag8)
									{
										counter8 += 1;

										flag8 = true;
									}
								}
							}
							else if (trace2.VmSdn == "dc=Seal2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							{
								//大額印鑑核對票據
								if (!flag10)
								{
									counter10 += 1;

									flag10 = true;
								}
							}
							else if (trace2.VmSdn == "dc=Reserve,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							{
								//票據保留
								if (!flag11)
								{
									counter11 += 1;

									flag11 = true;
								}
							}
							else if ((trace2.VmSdn == "dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=Ck05V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=CheckNO3,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=Deal9192,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=Taking,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=ExreCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
								  || (trace2.VmSdn == "dc=ItemCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX"))
							{
								//系統待處理
								if (!flag12)
								{
									counter12 += 1;

									flag12 = true;
								}
							}
						}

						if (flag3 && flag7 && flag8 && flag10 && flag11 && flag12)
							break;
					}
				}
				foreach (var trace2 in list2)
				{
					if (trace2.VmSdn == "dc=Manual1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
					{
						//問題票補登打
						counter1 += 1;
					}
					else if (trace2.VmSdn == "dc=Key9192,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
					{
						//MICR 差額登打
						counter2 += 1;
					}
					else if (trace2.VmSdn == "dc=Branch1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
					{
						//分行經辦待處理
						counter4 += 1;
					}
					else if (trace2.VmSdn == "dc=Branch2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
					{
						//分行主管待處理
						counter5 += 1;
					}
					else if ((trace2.VmSdn == "dc=ExManual1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							 || (trace2.VmSdn == "dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							 || (trace2.VmSdn == "dc=Item2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							 || (trace2.VmSdn == "dc=Seal1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							 || (trace2.VmSdn == "dc=CheckNO2,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX")
							 || (trace2.VmSdn == "dc=CheckNO13,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX"))
					{
						//中心待處理
						counter9 += 1;
					}
				}
				foreach (var trace3 in list3)
				{
					//目前提回票據已退票
					counter6 += 1;
				}
				//----------//----------//----------//----------//----------//
				OperationProcessEnquiryDTOout11 lg1 = new()
				{
					Id = 1,
					//----------
					SeqNum = 1, //序號
								//----------
					ProcessNanme = "問題票補登打", //流程名稱
					TotalCount = counter1.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg2 = new()
				{
					Id = 2,
					//----------
					SeqNum = 2, //序號
								//----------
					ProcessNanme = "MICR差額登打", //流程名稱
					TotalCount = counter2.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg3 = new()
				{
					Id = 3,
					//----------
					SeqNum = 3, //序號
								//----------
					ProcessNanme = "退票登打", //流程名稱
					TotalCount = counter3.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg4 = new()
				{
					Id = 4,
					//----------
					SeqNum = 4, //序號
								//----------
					ProcessNanme = "分行經辦待處理", //流程名稱
					TotalCount = counter4.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg5 = new()
				{
					Id = 5,
					//----------
					SeqNum = 5, //序號
								//----------
					ProcessNanme = "分行主管待處理", //流程名稱
					TotalCount = counter5.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg6 = new()
				{
					Id = 6,
					//----------
					SeqNum = 6, //序號
								//----------
					ProcessNanme = "目前提回票據已退票", //流程名稱
					TotalCount = counter6.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg7 = new()
				{
					Id = 7,
					//----------
					SeqNum = 7, //序號
								//----------
					ProcessNanme = "目前提回票據成功兌付", //流程名稱
					TotalCount = counter7.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg8 = new()
				{
					Id = 8,
					//----------
					SeqNum = 8, //序號
								//----------
					ProcessNanme = "目前提回票據已備付", //流程名稱
					TotalCount = counter8.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg9 = new()
				{
					Id = 9,
					//----------
					SeqNum = 9, //序號
								//----------
					ProcessNanme = "中心待處理", //流程名稱
					TotalCount = counter9.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg10 = new()
				{
					Id = 10,
					//----------
					SeqNum = 10, //序號
								 //----------
					ProcessNanme = "大額印鑑核對票據", //流程名稱
					TotalCount = counter11.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg11 = new()
				{
					Id = 11,
					//----------
					SeqNum = 11, //序號
								 //----------
					ProcessNanme = "票據保留", //流程名稱
					TotalCount = counter11.ToString(), //總張數
					TotalAmount = "X", //總金額
				};
				OperationProcessEnquiryDTOout11 lg12 = new()
				{
					Id = 12,
					//----------
					SeqNum = 12, //序號
								 //----------
					ProcessNanme = "系統待處理", //流程名稱
					TotalCount = counter12.ToString(), //總張數
					TotalAmount = "X", //總金額
				};


				outList.Add(lg1);
				outList.Add(lg2);
				outList.Add(lg3);
				outList.Add(lg4);
				outList.Add(lg5);
				outList.Add(lg6);
				outList.Add(lg7);
				outList.Add(lg8);
				outList.Add(lg9);
				outList.Add(lg10);
				outList.Add(lg11);
				outList.Add(lg12);
			}
			catch (DbUpdateConcurrencyException)
			{
				outList = new();

				SaveTrace(int.Parse("1"), "失敗");
			}


			return outList;
		}
		/// <summary>
		/// 報表查詢 - 作業流程監控   媒體檔有重複的票號帳號
		/// </summary>
		/// <returns></returns>
		/// <remarks>
		/// 輸入欄位: 分行別
		/// 輸出欄位: ID, 序號, 帳號, 票號, 注意事項
		/// </remarks>
		[HttpPut]
		public async Task<List<OperationProcessEnquiryDTOout12>> BCPQueryOperationProcess13()
		{
			/*
			String sql = "select mrdf_acc_id_no, mrdf_bill_no " +
			             "from mrdf " +
			             "where substring(mrdf_acc_id_no, 1, 3) in (select brhbankid " +
			                                                       "from brhstatus " +
			                                                       "where workstatus = '1') " +
			             "group by mrdf_acc_id_no, mrdf_bill_no having count(mrdf_bill_no) > 1";
			 */
			//----------//----------//----------//----------//----------//
			List<OperationProcessEnquiryDTOout12> outList = new();

			try
			{
				var activeBankIds = _context.Brhstatuses
						.Where(b => b.Workstatus == "1")
						.Select(b => b.Brhbankid);

				var result = _context.Mrdfs
								   .Where(m => activeBankIds.Contains(m.MrdfAccIdNo.Substring(0, 3)))
					.GroupBy(m => new { m.MrdfAccIdNo, m.MrdfBillNo })
					.Where(g => g.Count() > 1)
					.Select(g => new
					{
						g.Key.MrdfAccIdNo,
						g.Key.MrdfBillNo
					})
					.AsEnumerable() // switch to LINQ to Objects for indexing
					.Select((item, index) => new OperationProcessEnquiryDTOout12
					{
						Id = index + 1,
						SeqNum = index + 1,
						mrdf_acc_id_no = item.MrdfAccIdNo,
						mrdf_bill_no = item.MrdfBillNo
					});
				var nnb = result.Count();

				//var groupedResults = _context.Mrdfs
				//.Where(m => activeBankIds.Contains(m.MrdfAccIdNo.Substring(0, 3)))
				//.GroupBy(m => new { m.MrdfAccIdNo, m.MrdfBillNo })
				//.Where(g => g.Count() > 1)
				//.SelectMany(g => g
				//	.Select((item, groupIndex) => new
				//	{
				//		GroupKey = g.Key,
				//		GroupIndex = groupIndex + 1,
				//		Item = item
				//	})
				//)
				//.AsEnumerable()

				//            .Select((x, sequenceIndex) => new OperationProcessEnquiryDTOout1_2
				//            {
				//	Id = x.GroupIndex,
				//                SeqNum = sequenceIndex + 1,
				//                mrdf_acc_id_no = x.Item.MrdfAccIdNo,
				//                mrdf_bill_no = x.Item.MrdfBillNo
				//                // Add more fields from x.Item as needed
				//            });

				//long nnn = groupedResults.Count();
				// outList = groupedResults.ToList();

			}
			catch (Exception ex)
			{
				int i = 3;
				i = i + 1;
			}

			try
			{
				var query1_1 = _context.Mrdfs.Where(e => 1 == 1);
				var query1_2 = _context.Brhstatuses.Where(e => 1 == 1);


				query1_2 = query1_2.Where(e => (e.Workstatus == "1"));
				query1_1.OrderBy(e => e.MrdfAccIdNo).ThenBy(e => e.MrdfBillNo);
				//----------//----------//----------//----------//
				var list1_1 = await query1_1.ToListAsync();
				var list1_2 = await query1_2.ToListAsync();
				//----------
				string mrdfaccidnoStr = "";
				string mrdfbillnoStr = "";
				//----------
				int counter = 0;
				//----------
				int seq = 1;


				foreach (var trace1_1 in list1_1)
				{
					bool flag = false;


					foreach (var trace1_2 in list1_2)
					{
						if (trace1_1.MrdfAccIdNo.Substring(0, 3) == trace1_2.Brhbankid)
						{
							flag = true;

							break;
						}
					}

					if (flag)
					{
						if (mrdfaccidnoStr == "")
						{
							mrdfaccidnoStr = "" + trace1_1.MrdfAccIdNo;
							mrdfbillnoStr = "" + trace1_1.MrdfBillNo;
							//----------
							counter = 1;
						}
						else //if (mrdfaccidnoStr != "")
						{
							if (mrdfaccidnoStr != trace1_1.MrdfAccIdNo)
							{
								if (counter > 1)
								{
									OperationProcessEnquiryDTOout12 lg = new()
									{
										Id = 1,
										//----------
										SeqNum = 1, //序號
													//----------
										mrdf_acc_id_no = mrdfaccidnoStr, //帳號
										mrdf_bill_no = mrdfbillnoStr, //票號
									};


									//-- 序號 --
									seq += 1;

									outList.Add(lg);
								}
								//----------//----------//----------//----------//----------//
								mrdfaccidnoStr = "" + trace1_1.MrdfAccIdNo;
								mrdfbillnoStr = "" + trace1_1.MrdfBillNo;
								//----------
								counter = 1;
							}
							else //if (mrdfaccidnoStr == trace1_1.MrdfAccIdNo)
							{
								if (mrdfbillnoStr != trace1_1.MrdfBillNo)
								{
									if (counter > 1)
									{
										OperationProcessEnquiryDTOout12 lg = new()
										{
											Id = 1,
											//----------
											SeqNum = 1, //序號
														//----------
											mrdf_acc_id_no = mrdfaccidnoStr, //帳號
											mrdf_bill_no = mrdfbillnoStr, //票號
										};


										//-- 序號 --
										seq += 1;

										outList.Add(lg);
									}
									//----------//----------//----------//----------//----------//
									mrdfbillnoStr = "" + trace1_1.MrdfBillNo;
									//----------
									counter = 1;
								}
								else //if (mrdfbillnoStr == trace1_1.MrdfBillNo)
									counter += 1;
							}
						}
					}
				}
			}
			catch (DbUpdateConcurrencyException)
			{
				outList = new();

				SaveTrace(int.Parse("1"), "失敗");
			}


			return outList;
		}
		/// <summary>
		/// 報表查詢 - 作業流程監控(各AP Server 監控檢視)
		/// </summary>
		/// <returns></returns>
		/// <remarks>
		/// 輸入欄位: 分行別
		/// 輸出欄位: ID, 序號, AP Server IP, AP Server Status, IIS Status 1~5
		/// </remarks>
		[HttpPut]
		public async Task<List<OperationProcessEnquiryDTOout13>> BCPQueryOperationProcess14()
		{
			/*
			String sql = "select * " +
			             "from server " +
			             "order by length(ap_server_ip), ap_server_ip";
			 */
			//----------//----------//----------//----------//----------//
			List<OperationProcessEnquiryDTOout13> outList = new();


			try
			{
				var query = _context.Servers.Where(e => 1 == 1);


				query.OrderBy(e => e.ApServerIp);
				//----------//----------//----------//----------//
				var list = await query.ToListAsync();
				//----------
				DateTimeOffset? dtNow = DateTimeOffset.Now;
				//-----
				string dtNowStr = dtNow.Value.ToString("yyyyMMddHHmm");
				//----------
				int seq = 1;


				foreach (var trace1 in list)
				{
					OperationProcessEnquiryDTOout13 lg = new()
					{
						Id = 1,
						//----------
						SeqNum = 1, //序號
									//----------
						ap_server_ip = trace1.ApServerIp, //AP Server IP
						ap_server_status = trace1.ApServerStatus, //AP Server Status
						iips_1 = trace1.Iips1, //IIS Status 1
						iips_2 = trace1.Iips2, //IIS Status 5
						iips_3 = trace1.Iips3, //IIS Status 3
						iips_4 = trace1.Iips4, //IIS Status 4
						iips_5 = trace1.Iips5, //IIS Status 5
					};


					//-- 序號 --
					seq += 1;
					//----------
					if (!string.IsNullOrEmpty(lg.ap_server_status))
					{
						if (string.Compare(lg.ap_server_status, dtNowStr) <= 0)
							lg.ap_server_status = "執行中";
						else
							lg.ap_server_status = "等待中";
					}
					else
						lg.ap_server_status = "等待中";

					if (!string.IsNullOrEmpty(lg.iips_1))
					{
						if (string.Compare(lg.iips_1, dtNowStr) <= 0)
							lg.iips_1 = "執行中";
						else
							lg.iips_1 = "等待中";
					}
					else
						lg.iips_1 = "等待中";
					if (!string.IsNullOrEmpty(lg.iips_2))
					{
						if (string.Compare(lg.iips_2, dtNowStr) <= 0)
							lg.iips_2 = "執行中";
						else
							lg.iips_2 = "等待中";
					}
					else
						lg.iips_2 = "等待中";
					if (!string.IsNullOrEmpty(lg.iips_4))
					{
						if (string.Compare(lg.iips_4, dtNowStr) <= 0)
							lg.iips_4 = "執行中";
						else
							lg.iips_4 = "等待中";
					}
					else
						lg.iips_4 = "等待中";
					if (!string.IsNullOrEmpty(lg.iips_4))
					{
						if (string.Compare(lg.iips_4, dtNowStr) <= 0)
							lg.iips_4 = "執行中";
						else
							lg.iips_4 = "等待中";
					}
					else
						lg.iips_4 = "等待中";
					if (!string.IsNullOrEmpty(lg.iips_5))
					{
						if (string.Compare(lg.iips_5, dtNowStr) <= 0)
							lg.iips_5 = "執行中";
						else
							lg.iips_5 = "等待中";
					}
					else
						lg.iips_5 = "等待中";

					outList.Add(lg);
				}
			}
			catch (DbUpdateConcurrencyException)
			{
				outList = new();

				SaveTrace(int.Parse("1"), "失敗");
			}


			return outList;
		}
		/// <summary>
		/// 報表查詢 - 作業流程監控(關鍵流程細目)
		/// </summary>
		/// <returns></returns>
		/// <remarks>
		/// 輸入欄位: 分行別
		/// 輸出欄位: ID, 序號,流程名稱, 總張數, 總金額
		/// </remarks>
		[HttpGet]
		public async Task<List<OperationProcessEnquiryDTOout14>?> BCPQueryOperationProcess15(int id)
		{
			string vmsdn = ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";

			string ou = "";
			if (id == 1) { vmsdn = "dc=Manual1" + vmsdn; ou = "問題票補登打"; }
			if (id == 2) { vmsdn = "dc=Key9192" + vmsdn; ou = "MICR 差額登打"; }
			if (id == 3) { vmsdn = "dc=CheckNO1" + vmsdn; ; ou = "退票登打"; }
			if (id == 4) { vmsdn = "dc=Branch1" + vmsdn; ; ou = "分行經辦待處理"; }
			if (id == 5) { vmsdn = "dc=Branch2" + vmsdn; ; ou = "分行主管待處理"; }
			var query = _context.Erds
			.Join(_context.Ldaps,
				  erd => erd.ErdDn,
				  ldap => ldap.ErdDn,
				  (erd, ldap) => new { erd, ldap })
			.Where(x => x.ldap.VmSdn == vmsdn)
            .ToList()
            .GroupBy(x => x.erd.ErdA3)
			.Select((g, index) => new OperationProcessEnquiryDTOout14
			{
				Id = id/*index + 1*/,
				ErdA3 = g.Key,
				SeqNum = id/*index + 1*/,
				ProcessNanme = ou, // Or whatever label you want here
				TotalCount = g.Count().ToString(),
				TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
			})
			.ToList();

			return query;
		}

		private decimal SafeParse(string? input)
		{
			return decimal.TryParse(input, out var val) ? val : 0;
		}

		/// <summary>
		/// statistics of a given operation per branch
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		[HttpGet]
		public async Task<List<OperationProcessEnquiryDTOout14>?> BCPQueryOperationProcess16(int id)
		{
			string vmsdn = ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";

			string ou = "";
			if (id > 0 && id < 6)
			{
				return await BCPQueryOperationProcess15(id);

			}
			if (id == 6)
			{
				vmsdn = "dc=Manual1" + vmsdn; ou = "目前提回票據已退票";

				var query = _context.ZtDohfs
				 .Where(e => e.Delmark != "1" && e.Rres != "91" && e.Rres != "92")
				 .ToList()
				 .GroupBy(x => x.Rbank)
				 .Select((g, index) => new OperationProcessEnquiryDTOout14
				 {
					 Id = id/*index + 1*/,
					 ErdA3 = g.Key.Trim(),
					 SeqNum = id/*index + 1*/,
					 ProcessNanme = ou,
					 TotalCount = g.Count().ToString(),
					 TotalAmount = g
						 .Select(x => SafeParse(x.Amt))
						 .Sum()
						 .ToString("N0")
				 })
				 .ToList();
				return query;

			}
			if (id == 7)
			{
				vmsdn = "dc=CheckOK" + vmsdn; ou = "目前提回票據成功兌付";
				var query = _context.Erds
				   .Join(_context.Ldaps,
						 erd => erd.ErdDn,
						 ldap => ldap.ErdDn,
						 (erd, ldap) => new { erd, ldap })
				   .Where(x => x.ldap.VmSdn == vmsdn && x.erd.ErdN5 == 0)
                   .ToList()
                   .GroupBy(x => x.erd.ErdA3)
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
				   })
				   .ToList();

                return query;
            }
			if (id == 8)
			{
				vmsdn = "dc=CheckOK" + vmsdn; ou = "目前提回票據已備付";
				var query = _context.Erds
				   .Join(_context.Ldaps,
						 erd => erd.ErdDn,
						 ldap => ldap.ErdDn,
						 (erd, ldap) => new { erd, ldap })
				   .Where(x => x.ldap.VmSdn == vmsdn && x.erd.ErdN5 == 1)
                   .ToList()
                   .GroupBy(x => x.erd.ErdA3)
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
				   })
				   .ToList();

                return query;
            }
			if (id == 9)
			{
				List<string> listvnsdn = new()
				{
					"dc=ExManual1" + vmsdn,
					"dc=Item1" + vmsdn,
					"dc=Item2" + vmsdn,
					"dc=Seal1" + vmsdn,
					"dc=CheckNO2" + vmsdn,
					"dc=CheckNO13" + vmsdn,
				};
				vmsdn = "dc=ExManual1" + vmsdn;
				ou = "中心待處理";

                var rawData = _context.Erds
				.Join(_context.Ldaps,
					  erd => erd.ErdDn,
					  ldap => ldap.ErdDn,
					  (erd, ldap) => new { erd, ldap })
                .AsEnumerable() // Switch to LINQ-to-Objects
                .Where(x => listvnsdn.Contains(x.ldap.VmSdn))
				.ToList();

                var query =
                   rawData.GroupBy(x => x.erd.ErdA3 ?? "")
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
				   })
				   .ToList();

                return query;
            }
			if (id == 10)
			{
				vmsdn = "dc=Seal2" + vmsdn; ou = "大額印鑑核對票據";
				var query = _context.Erds
				   .Join(_context.Ldaps,
						 erd => erd.ErdDn,
						 ldap => ldap.ErdDn,
						 (erd, ldap) => new { erd, ldap })
				   .Where(x => x.ldap.VmSdn == vmsdn)
                   .ToList()
                   .GroupBy(x => x.erd.ErdA3)
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
                   })
				   .ToList();

                return query;
            }
			if (id == 11)
			{
				vmsdn = "dc=Reserve" + vmsdn; ou = "票據保留";
				var query = _context.Erds
				   .Join(_context.Ldaps,
						 erd => erd.ErdDn,
						 ldap => ldap.ErdDn,
						 (erd, ldap) => new { erd, ldap })
				   .Where(x => x.ldap.VmSdn == vmsdn)
                   .ToList()
                   .GroupBy(x => x.erd.ErdA3)
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
				   })
				   .ToList();

                return query;
            }
			if (id == 12)
			{
				List<string> listvnsdn = new()
				{
					"dc=Manual1V" + vmsdn,
					"dc=Ck05V" + vmsdn,
					"dc=Dealing" + vmsdn,
					"dc=CheckNO3" + vmsdn,
					"dc=Deal9192" + vmsdn,
					"dc=Taking" + vmsdn,
					"dc=ExreCheck" + vmsdn,
					"dc=ItemCheck" + vmsdn,
				};

				ou = "系統待處理";
				var rawData = _context.Erds
				   .Join(_context.Ldaps,
						 erd => erd.ErdDn,
						 ldap => ldap.ErdDn,
						 (erd, ldap) => new { erd, ldap })
                   .AsEnumerable() // Switch to LINQ-to-Objects
                   .Where(x => listvnsdn.Contains(x.ldap.VmSdn))
				   .ToList();

                 var query = rawData.GroupBy(x => x.erd.ErdA3)
				   .Select((g, index) => new OperationProcessEnquiryDTOout14
				   {
					   Id = id/*index + 1*/,
					   ErdA3 = g.Key,
					   SeqNum = id/*index + 1*/,
					   ProcessNanme = ou, // Or whatever label you want here
					   TotalCount = g.Count().ToString(),
					   TotalAmount = g.Sum(x => x.erd.ErdN1).ToString() // adjust type if needed
				   })
				   .ToList();

                return query;
            }
			return new List<OperationProcessEnquiryDTOout14>();
		}
        /// <summary>
        /// get the statistics 金額of all the checks in the flow by 流程名稱operation and branch
        /// </summary>
        /// <returns></returns>
        [HttpGet]
		public async Task<List<OperationProcessEnquiryDTOout14>?> BCPQueryOperationProcess17()
		{
			List<OperationProcessEnquiryDTOout14> lout = new();
			for (int id = 1; id <= 12; id++)
			{
				var res = await BCPQueryOperationProcess16(id);
				lout.AddRange(res ?? Enumerable.Empty<OperationProcessEnquiryDTOout14>());

			}
			return lout;
		}

        /// <summary>
        /// 流程名稱 總張數 總金額 out of all checks in flow
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<OperationProcessEnquiryDTOout11>?> BCPQueryOperationProcess18()
        {
			List<OperationProcessEnquiryDTOout14> res0 = await BCPQueryOperationProcess17();

            var query = res0
			.GroupBy(e => e.ProcessNanme)
			.Select(g => new OperationProcessEnquiryDTOout11
			{
				Id = g.First().Id,
				SeqNum = g.First().SeqNum, // or use index if needed
				ProcessNanme = g.Key,
				TotalCount = g
                    .Select(x => decimal.TryParse(x.TotalCount, out var val) ? val : 0)
                    .Sum()
                    .ToString(/*"N0"*/), // format with thousands separator, no decimals/*g.Count().ToString()*/,

                TotalAmount = g
					.Select(x => decimal.TryParse(x.TotalAmount, out var val) ? val : 0)
					.Sum()
					.ToString(/*"N0"*/) // format with thousands separator, no decimals
			})
			.ToList();
			return query;
        }

        /// <summary>
        /// lists of checks for a given operation per branch, for id=1 to 5
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<BillInfoEnquiryDTOout>?> BCPQueryOperationProcess25(int id)
        {
            string vmsdn = ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";

            string ou = "";
            if (id == 1) { vmsdn = "dc=Manual1" + vmsdn; ou = "問題票補登打"; }
            if (id == 2) { vmsdn = "dc=Key9192" + vmsdn; ou = "MICR 差額登打"; }
            if (id == 3) { vmsdn = "dc=CheckNO1" + vmsdn; ; ou = "退票登打"; }
            if (id == 4) { vmsdn = "dc=Branch1" + vmsdn; ; ou = "分行經辦待處理"; }
            if (id == 5) { vmsdn = "dc=Branch2" + vmsdn; ; ou = "分行主管待處理"; }
            var query = _context.Erds
			 .Join(_context.Ldaps,
				   erd => erd.ErdDn,
				   ldap => ldap.ErdDn,
				   (erd, ldap) => new { erd, ldap })
			 .Where(x => x.ldap.VmSdn == vmsdn)
			 .ToList() // Move to memory so you can use index in .Select()
			 .Select((e, index) => new BillInfoEnquiryDTOout
			 {
				 Id = index + 1,
				 ErdA3 = e.erd.ErdA3,
				 ErdA1 = e.erd.ErdA1,
				 ErdA2 = e.erd.ErdA2,
				 ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                 ErdA5Date = e.erd.ErdA5.Substring(0, 8)
             })
			 .ToList();


            return query;
        }
		
        /// <summary>
        /// lists of checks for a given operation per branch
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<BillInfoEnquiryDTOout>?> BCPQueryOperationProcess26(int id)
        {
            string vmsdn = ",dc=Server,dc=VM BANK,dc=Check,dc=NIBOX";

            string ou = "";
            if (id > 0 && id < 6)
            {
                return await BCPQueryOperationProcess25(id);

            }
            if (id == 6)
            {
                vmsdn = "dc=Manual1" + vmsdn; ou = "目前提回票據已退票";

                var query = _context.ZtDohfs
                 .Where(e => e.Delmark != "1" && e.Rres != "91" && e.Rres != "92")
                 .ToList()
                 .Select((g, index) => new BillInfoEnquiryDTOout
                 {
                     Id = index + 1,
                     ErdA3 = g.Rbank,
                     ErdA1 = g.Ckno,
					 ErdA2 = g.Clno,
                     ErdN1 = g.Amt,
                     ErdA5Date = DateConverter.ConvertTaiwanDateToUtcString(g.Rrdt)
                 })
                 .ToList();
                return query;

            }
            if (id == 7)
            {
                vmsdn = "dc=CheckOK" + vmsdn; ou = "目前提回票據成功兌付";
                var query = _context.Erds
                   .Join(_context.Ldaps,
                         erd => erd.ErdDn,
                         ldap => ldap.ErdDn,
                         (erd, ldap) => new { erd, ldap })
                   .Where(x => x.ldap.VmSdn == vmsdn && x.erd.ErdN5 == 0)
                   .ToList()
                   .Select((e, index) => new BillInfoEnquiryDTOout
                    {
                        Id = index + 1,
                        ErdA3 = e.erd.ErdA3,
                        ErdA1 = e.erd.ErdA1,
                        ErdA2 = e.erd.ErdA2,
                        ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                        ErdA5Date = e.erd.ErdA5.Substring(0, 8)
                    })
					.ToList();

                return query;
            }
            if (id == 8)
            {
                vmsdn = "dc=CheckOK" + vmsdn; ou = "目前提回票據已備付";
                var query = _context.Erds
                   .Join(_context.Ldaps,
                         erd => erd.ErdDn,
                         ldap => ldap.ErdDn,
                         (erd, ldap) => new { erd, ldap })
                   .Where(x => x.ldap.VmSdn == vmsdn && x.erd.ErdN5 == 1)
                   .ToList()
                   .Select((e, index) => new BillInfoEnquiryDTOout
                   {
                       Id = index + 1,
                       ErdA3 = e.erd.ErdA3,
                       ErdA1 = e.erd.ErdA1,
                       ErdA2 = e.erd.ErdA2,
                       ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                       ErdA5Date = e.erd.ErdA5.Substring(0, 8)
                   })
                   .ToList();

                return query;
            }
            if (id == 9)
            {
                List<string> listvnsdn = new()
                {
                    "dc=ExManual1" + vmsdn,
                    "dc=Item1" + vmsdn,
                    "dc=Item2" + vmsdn,
                    "dc=Seal1" + vmsdn,
                    "dc=CheckNO2" + vmsdn,
                    "dc=CheckNO13" + vmsdn,
                };
                vmsdn = "dc=ExManual1" + vmsdn;
                ou = "中心待處理";

                var rawData = _context.Erds
                .Join(_context.Ldaps,
                      erd => erd.ErdDn,
                      ldap => ldap.ErdDn,
                      (erd, ldap) => new { erd, ldap })
                .AsEnumerable() // Switch to LINQ-to-Objects
                .Where(x => listvnsdn.Contains(x.ldap.VmSdn))
                .ToList();

                var query =
                   rawData.Select((e, index) => new BillInfoEnquiryDTOout
                   {
                       Id = index + 1,
                       ErdA3 = e.erd.ErdA3,
                       ErdA1 = e.erd.ErdA1,
                       ErdA2 = e.erd.ErdA2,
                       ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                       ErdA5Date = e.erd.ErdA5.Substring(0, 8)
                   })
                   .ToList();

                return query;
            }
            if (id == 10)
            {
                vmsdn = "dc=Seal2" + vmsdn; ou = "大額印鑑核對票據";
                var query = _context.Erds
                   .Join(_context.Ldaps,
                         erd => erd.ErdDn,
                         ldap => ldap.ErdDn,
                         (erd, ldap) => new { erd, ldap })
                   .Where(x => x.ldap.VmSdn == vmsdn)
                   .ToList()
                  .Select((e, index) => new BillInfoEnquiryDTOout
                  {
                      Id = index + 1,
                      ErdA3 = e.erd.ErdA3,
                      ErdA1 = e.erd.ErdA1,
                      ErdA2 = e.erd.ErdA2,
                      ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                      ErdA5Date = e.erd.ErdA5.Substring(0, 8)
                  })
                   .ToList();

                return query;
            }
            if (id == 11)
            {
                vmsdn = "dc=Reserve" + vmsdn; ou = "票據保留";
                var query = _context.Erds
                   .Join(_context.Ldaps,
                         erd => erd.ErdDn,
                         ldap => ldap.ErdDn,
                         (erd, ldap) => new { erd, ldap })
                   .Where(x => x.ldap.VmSdn == vmsdn)
                   .ToList()
                   .Select((e, index) => new BillInfoEnquiryDTOout
                   {
                       Id = index + 1,
                       ErdA3 = e.erd.ErdA3,
                       ErdA1 = e.erd.ErdA1,
                       ErdA2 = e.erd.ErdA2,
                       ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
                       ErdA5Date = e.erd.ErdA5.Substring(0, 8)
                   })
                   .ToList();

                return query;
            }
            if (id == 12)
            {
                List<string> listvnsdn = new()
                {
                    "dc=Manual1V" + vmsdn,
                    "dc=Ck05V" + vmsdn,
                    "dc=Dealing" + vmsdn,
                    "dc=CheckNO3" + vmsdn,
                    "dc=Deal9192" + vmsdn,
                    "dc=Taking" + vmsdn,
                    "dc=ExreCheck" + vmsdn,
                    "dc=ItemCheck" + vmsdn,
                };

                ou = "系統待處理";
                var rawData = _context.Erds
                   .Join(_context.Ldaps,
                         erd => erd.ErdDn,
                         ldap => ldap.ErdDn,
                         (erd, ldap) => new { erd, ldap })
                   .AsEnumerable() // Switch to LINQ-to-Objects
                   .Where(x => listvnsdn.Contains(x.ldap.VmSdn))
                   .ToList();

					var query = rawData.Select((e, index) => new BillInfoEnquiryDTOout
					{
						Id = index + 1,
						ErdA3 = e.erd.ErdA3,
						ErdA1 = e.erd.ErdA1,
						ErdA2 = e.erd.ErdA2,
						ErdN1 = e.erd.ErdN1?.ToString(), // null-safe
						ErdA5Date = e.erd.ErdA5.Substring(0, 8)
					})
                   .ToList();

                return query;
            }
            return new List<BillInfoEnquiryDTOout>();
        }


        [HttpGet]
        public async Task<List<BillInfoEnquiryDTOout>?> BCPQueryOperationProcess27(int id, string ErdA3)
		{
			var query = await BCPQueryOperationProcess26(id);
            var res = query.Where(e=>e.ErdA3 == ErdA3).ToList();
			return res;
        }
		/// <summary>
		/// get mdrf data of working branches
		/// </summary>
		/// <returns></returns>
        [HttpGet]
        public async Task<List<MrdfDTO>?> BCPQueryOperationMrdf10()
        {
        //    var queryBrhstatuse = _context.Brhstatuses.Where(e => (e.Workstatus == "1")).Select(s=>s.Brhbankid).ToList();

        //    var listMrdf =_context.Mrdfs.Where(e => queryBrhstatuse.Contains(e.MrdfAccIdNo.Substring(0, 3))).ToList();
            var queryBrhstatuse = _context.Brhstatuses
			.Where(e => e.Workstatus == "1")
			.Select(s => s.Brhbankid)
			.ToHashSet(); // Faster lookup

            var listMrdf = _context.Mrdfs
                .AsEnumerable() // switches to LINQ-to-Objects
                .Where(e => queryBrhstatuse.Contains(e.MrdfAccIdNo.Substring(0, 3)))
                .ToList();

            List<MrdfDTO> listMrdfDTO = new();
			foreach(var itemMrdf in listMrdf)
			{
				MrdfDTO mrdfDTO = new();

				mrdfDTO.MrdfBillNo = itemMrdf.MrdfBillNo;
				mrdfDTO.MrdfAccIdNo = itemMrdf.MrdfAccIdNo;
				mrdfDTO.BrancdID = itemMrdf.MrdfAccIdNo.Substring(0, 3);
				mrdfDTO.SelfCheck = itemMrdf.MrdfSendBank.Substring(0, 5) == "01007";
				mrdfDTO.MrdfTxnAmt = mrdfDTO.SelfCheck?0:Decimal.Parse(itemMrdf.MrdfTxnAmt);
                mrdfDTO.MrdfSelfAmt = mrdfDTO.SelfCheck ? Decimal.Parse(itemMrdf.MrdfTxnAmt):0;
				mrdfDTO.TxValue = mrdfDTO.SelfCheck ? 0 : 1;
                mrdfDTO.SelfValue = mrdfDTO.SelfCheck ? 1 : 0;

                listMrdfDTO.Add(mrdfDTO);
            }
			return listMrdfDTO;
        }
        /// <summary>
        /// get the statistics of left join oh mrdf and erd based on (mrdf.MrdfAccIdNo, mrdf.MrdfBillNo )
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<MrdfErdStatisticDTO>?> BCPQueryOperationMrdf11()
		{
			var listErd = await _context.Erds.ToListAsync();

            List<MrdfDTO>? listMrdfDTO = await BCPQueryOperationMrdf10();

            //var joined = from mrdf in listMrdfDTO
            //                      join erd in listErd on mrdf.MrdfAccIdNo equals erd.ErdA1 into erdGroup
            //			 from erd in erdGroup.DefaultIfEmpty() // ← makes it a LEFT JOIN
            //			 select new
            //			 {
            //                          mrdf,
            //				 erd // may be null if no match
            //			 };

            //var joined = from mrdf in listMrdfDTO
            //             join erd in listErd
            //             on new { MrdfAccIdNo = mrdf.MrdfAccIdNo, MrdfBillNo = mrdf.MrdfBillNo }
            //             equals new { MrdfAccIdNo = erd.ErdA2, MrdfBillNo = erd.ErdA1 }
            //             into erdGroup
            //             from erd in erdGroup.DefaultIfEmpty()
            //             select new
            //             {
            //                 mrdf,
            //                 erd
            //             };

            var groupedResult = (from mrdf in listMrdfDTO
                                 join erd in listErd
                                 on new { MrdfAccIdNo = mrdf.MrdfAccIdNo, MrdfBillNo = mrdf.MrdfBillNo }
                                 equals new { MrdfAccIdNo = erd.ErdA2.Substring(0,11), MrdfBillNo = erd.ErdA1 }
                                 into erdGroup
                                 from erd in erdGroup.DefaultIfEmpty()
                                 select new
                                 {
                                     mrdf,
                                     erd
                                 })
                    .GroupBy(x => new { x.mrdf.BrancdID, x.erd?.ErdA3 })
                    .Select(g => new MrdfErdStatisticDTO
                    {
                        BrancdID = g.Key.BrancdID,
                        ErdA3 = g.Key.ErdA3,
                        SumTxnAmt = g.Sum(x => x.mrdf.MrdfTxnAmt), // replace with your actual field name
                        SumSelfAmt = g.Sum(x => x.mrdf.MrdfSelfAmt),
                        CountTxn = g.Sum(x => x.mrdf.TxValue),
                        CountSelf = g.Sum(x => x.mrdf.SelfValue),
                        SumErdN1 = g.Sum(x => x.erd != null ? x.erd.ErdN1??0 : 0), // null-safe
                        CountErdN1 = g.Sum(x => x.erd != null ? 1 : 0)
                    })
                    .ToList();

			return groupedResult;
        }
    }
    //-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_作業流程監控
    /// 輸出欄位: ID, 序號, 總張數, 總金額
    /// </summary>
    public class OperationProcessEnquiryDTOout11
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(25)]
        //[Required]
        [Display(Name = "流程名稱")]
        public string? ProcessNanme { get; set; }
		
        [StringLength(10)]
        //[Required]
        [Display(Name = "總張數")]
        public string? TotalCount { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "總金額")]
        public string? TotalAmount{ get; set; }
    }
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_作業流程監控
	/// 輸出欄位: ID, 序號, 帳號, 票號, 注意事項
    /// </summary>
	public class OperationProcessEnquiryDTOout12
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(256)]
        //[Required]
        [Display(Name = "帳號")]
        public string? mrdf_acc_id_no { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "票號")]
        public string? mrdf_bill_no { get; set; }
		
        [StringLength(25)]
        //[Required]
        [Display(Name = "注意事項")]
        public string NotationItem { get; set; } = "MRDF帳支號資料重複...";
    }
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_作業流程監控
	/// 輸出欄位: ID, 序號, AP Server IP, AP Server Status, IIS Status 1~5
    /// </summary>
	public class OperationProcessEnquiryDTOout13
    {
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(256)]
        //[Required]
        [Display(Name = "AP Server IP")]
        public string? ap_server_ip { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "AP Server Status")]
        public string? ap_server_status { get; set; }
		
        [StringLength(256)]
        //[Required]
        [Display(Name = "IIS Status 1")]
        public string? iips_1 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "IIS Status 2")]
        public string? iips_2 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "IIS Status 3")]
        public string? iips_3 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "IIS Status 4")]
        public string? iips_4 { get; set; }
        [StringLength(256)]
        //[Required]
        [Display(Name = "IIS Status 5")]
        public string? iips_5 { get; set; }
    }

    //-----------//-----------//-----------//-----------//-----------//
    /// <summary>
    /// 報表查詢輸出 - 中心主管_作業管理_作業流程監控
    /// 輸出欄位: ID, 序號, 總張數, 總金額
    /// </summary>
	public class OperationProcessEnquiryDTOout14
		{
        [Required]
        public int Id { get; set; } = 0;
        //----------
        [Display(Name = "分行別")]
        public string ErdA3 { get; set; }   // Branch
        [Required]
        [Display(Name = "序號")]
        public int SeqNum { get; set; } = 0;
        //----------
        [StringLength(25)]
        //[Required]
        [Display(Name = "流程名稱")]
        public string? ProcessNanme { get; set; }

        [StringLength(10)]
        //[Required]
        [Display(Name = "總張數")]
        public string? TotalCount { get; set; }
        [StringLength(20)]
        //[Required]
        [Display(Name = "總金額")]
        public string? TotalAmount { get; set; }
		}
}
