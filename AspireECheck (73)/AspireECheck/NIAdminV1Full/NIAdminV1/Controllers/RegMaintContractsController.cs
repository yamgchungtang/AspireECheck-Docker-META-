using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Models;
using NuGet.Packaging;
using Spire.Additions.Xps.Schema;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")] //20240813_David
    [ApiController]
    //public class RegMaintContractsController : ControllerBase
    public class RegMaintContractsController : NIController //20240813_David
    {
        #region initial
        private readonly Identity_DbContext _context;
        private readonly IYTBConfig _config; //20240823_David
        //----------
        //public RegMaintContractsController(Identity_DbContext context)
        public RegMaintContractsController(Identity_DbContext context, IYTBConfig config) //20240823_David
        {
            _context = context;
            _config = config; //20240823_David
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/RegMaintContracts
        [HttpGet]
        [Trace]
        public async Task<ActionResult<IEnumerable<RegMaintContract>>> GetRegMaintContracts()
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
			Add("OTHER_KEY", "合約維護查詢全部");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.RegMaintContracts == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                //return await _context.RegMaintContracts.ToListAsync();
                //return await _context.RegMaintContracts.OrderBy(e => e.Id).ToListAsync(); //20240823_David
                return await _context.RegMaintContracts.Include(e => e.Customers).Include(e => e.ContractTypes).AsNoTracking().OrderBy(e => e.CNAME).ThenBy(e => e.Id).ToListAsync(); //202410114_David
            }
        }
        
        // GET: api/RegMaintContracts/5
        [HttpGet("{id}")]
        [Trace]
        public async Task<ActionResult<RegMaintContract>> GetRegMaintContract(long id)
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
			Add("OTHER_KEY", "合約維護查詢id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.RegMaintContracts == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                //var regMaintContract = await _context.RegMaintContracts.FindAsync(id);
                //var regMaintContract = await _context.RegMaintContracts.FirstAsync(m => m.Id == id); //20240823_David
                var regMaintContract = await _context.RegMaintContracts.Include(e => e.Customers).Include(e => e.ContractTypes).FirstAsync(m => m.Id == id); //20240925_David


                if (regMaintContract == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return regMaintContract;
                }
            }
        }
		
        // GET: api/RegMaintContracts
        [HttpGet]
        [Trace]
        public async Task<ActionResult<ICollection<RegMaintRptDTO>>> GetRegMaintContractsForRpt(DateTimeOffset dt)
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
			Add("OTHER_KEY", "合約維護查詢dt");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            int dt0y = dt.Year; //20241023_David
            int dty = dt.Year; //20241023_David
            int dt0m = dt.Month; //20241023_David
            int dtm = dt.Month; //20241023_David
            int dt0d = dt.Day; //20241023_David
            int dtd = dt.Day; //20241023_David


            if ((dtm == 2) || (dtm == 4) || (dtm == 6) || (dtm == 9) || (dtm == 11))
                dtm += 1;
            else if ((dtm == 1) || (dtm == 3) || (dtm == 5) || (dtm == 7) || (dtm == 8) || (dtm == 10) || (dtm == 12))
            {
                if (dtm == 1)
                {
                    dtm += 1;
                    if (((dty % 100 != 0) && (dty % 4 == 0)) || (dty % 400 == 0)) //是閏年
                    {
                        if (dtd > 29)
                            dtd = 29;
                    }
                    else //不是閏年
                    {
                        if (dtd > 28)
                            dtd = 28;
                    }
                }
                else if (dtm == 7)
                    dtm += 1;
                else if (dtm == 12)
                {
                    dty += 1;
                    dtm = 1;
                }
                else
                {
                    dtm += 1;
                    if (dtd > 30)
                        dtd = 30;
                }
            }
            //----------//----------//----------//----------//----------//
            ICollection<RegMaintRptDTO> result = new List<RegMaintRptDTO>();
            //----------//----------//----------//----------//----------//
            //var controllerTraceList = await _context.ControllerTraces.Where(e => (e.Req_Path == "/api/RegMaintContracts/GetRegMaintContractsForRpt") && ((e.Req_Timestamp.Value.Year == dt.Year) && (e.Req_Timestamp.Value.Month == dt.Month)) && (e.Res_Code == "0")).ToListAsync(); //20240925_David_找出該 Function 於當年月的執行紀錄
            //var controllerTraceList = await _context.ControllerTraces.Where(e => (e.Req_Path == "/api/RegMaintContracts/GetRegMaintContractsForRpt") && ((e.Req_Timestamp.Value.Year == dty) && (e.Req_Timestamp.Value.Month == dtm)) && (e.Res_Code == "0")).ToListAsync(); //20241023_David
            var controllerTraceList = await _context.ControllerTraces.Where(e => (e.Req_Path == "/api/RegMaintContracts/GetRegMaintContractsForRpt") && ((e.Req_Timestamp.Value.Year == dt0y) && (e.Req_Timestamp.Value.Month == dt0m)) && (e.Res_Code == "0")).ToListAsync(); //20250218_David
			
			
            if (controllerTraceList.Count > 0) //每月只執行 1 次
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                //return result.ToList();
                return null;
            }
            else
            {
                try
                {
                    var customerBankList = await _context.CustomerBanks.ToListAsync();
                    //var contractGroupList = await _context.RegMaintContracts.Where(e => (((e.StartDate.Year*10000)+(e.StartDate.Month*100)+e.StartDate.Day) <= (dt.Year*10000+dt.Month*100+dt.Day)) && (((e.EndDate.Year*10000)+(e.EndDate.Month*100)+e.EndDate.Day) >= (dt.Year*10000+dt.Month*100+dt.Day))).Include(e => e.Customers).Include(e => e.ContractTypes).AsNoTracking().GroupBy(e => e.CNAME).ToListAsync();
                    //var contractGroupList = await _context.RegMaintContracts.Where(e => (((e.StartDate.Year * 10000) + (e.StartDate.Month * 100) + e.StartDate.Day) <= (dty * 10000 + dtm * 100 + dtd)) && (((e.EndDate.Year * 10000) + (e.EndDate.Month * 100) + e.EndDate.Day) >= (dty * 10000 + dtm * 100 + dtd))).Include(e => e.Customers).Include(e => e.ContractTypes).AsNoTracking().GroupBy(e => e.CNAME).ToListAsync(); //20241023_David
                    var contractGroupList = await _context.RegMaintContracts.Where(e => ((((e.StartDate.Year * 100) + e.StartDate.Month) <= (dty * 100 + dtm)) && (((e.EndDate.Year * 100) + e.EndDate.Month) >= (dty * 100 + dtm))) && (e.MonthlyMaint.Contains(dtm))).Include(e => e.Customers).Include(e => e.ContractTypes).AsNoTracking().GroupBy(e => e.CNAME).ToListAsync(); //20250218_David
                    //----------
                    Customer? cus00 = null; //20240925_David
                    RegMaintContract? ctr00 = null; //20240925_David
                    //RegMaintRpt? rpt00 = null;
					
					
					foreach (var contractGroupIn in contractGroupList)
                    {
                        bool flag = false;
						
						
                        foreach (var customerBankIn in customerBankList)
                        {
                            foreach (var contractIn in contractGroupIn.ToList())
                            {
                                if (contractIn.CNAME == customerBankIn.CNAME)
                                    flag = true;
								
                                break;
                            }
							
                            if (flag)
                                break;
                        }
						
                        if (flag)
                        {
                            List<Customer> listCustomer = new();
                            List<RegMaintContract> listRegMaintContract = new();
                            List<RegMaintRpt> listRegMaintContractRPT = new();
						    //----------
                            int NCountCanCombine = 0;
							
							
                            foreach (var contractIn in contractGroupIn.ToList())
                            {
                                int counter = 0;
                                //int counter2 = 0;
								
								
                                foreach (var customerIn in contractIn.Customers)
                                    counter += 1;
                                //foreach (var contractTypeIn in contractIn.ContractTypes)
                                    //counter2 += 1;
								
                                //if ((counter > 0) && (counter2 > 0))
                                if (counter > 0)
                                {
                                    if (contractIn.CanCombine) //該合約可與其他合約合併執行
                                        NCountCanCombine += 1;
                                }
                            }
							
                            foreach (var contractIn in contractGroupIn.ToList()) //對於上面找到的每一個合約
                            {
                                if ((contractIn.MaintMode == "0") || (contractIn.MaintMode == "1") || (contractIn.MaintMode == "2") || (contractIn.MaintMode == "3") || (contractIn.MaintMode == "4")) //年維護,半年維護,四個月一次,季維護,月維護
                                {
                                    int counter = 0;
                                    //int counter2 = 0;
								
								
                                    foreach (var customerIn in contractIn.Customers)
                                        counter += 1;
                                    //foreach (var contractTypeIn in contractIn.ContractTypes)
                                        //counter2 += 1;
								
                                    //if ((counter > 0) && (counter2 > 0))
                                    if (counter > 0)
                                    {
                                        //var customerTask = _context.Customers.Where(c => c.CNAME == contract.CNAME).ToListAsync(); //根據合同的銀行名稱找出所有分行
                                        var customerTask = _context.Customers.Include(e => e.CustomerDevices).AsNoTracking().Where(c => c.RegMaintContracts.Contains(contractIn)).ToListAsync(); //根據合同的銀行名稱找出所有分行
							            //----------
							            var customerList = await customerTask; //對於每一個分行產生一個 rpt，並把 rpt 放到 result
									
									
							            if (!contractIn.CanCombine)
							            {
								            foreach (var customerIn in customerList)
								            {
									            var rpt = contractIn.GenerateRegMaintRpt(dt, customerIn);
									            //----------
									            var rptlist = rpt.ToList();
											
											
									            if ((rpt != null) && (rpt.Count > 0))
									            {
										            //rptlist[0].who = customerIn;
										            //----------
										            //rptlist[0].RegMaintContract = contractIn;
												
										            result.Add(rptlist[0].toDTO(customerIn, contractIn)); //從 rpt 轉成 rptDTO
										            //----------//----------//----------//----------//----------//
										            _context.RegMaintRpts.Add(rptlist[0]);
												
										            await _context.SaveChangesAsync();
									            }
								            }
							            }
							            else //if (contractIn.CanCombine)
							            {
                                            listRegMaintContract.Add(contractIn);
												
									        foreach (var customerIn in customerList)
                                            {
                                                var flagDB = false;
                                                //----------
                                                var i = 0;
													
													
                                                foreach (var item in listRegMaintContractRPT)
                                                {
                                                    if (item.CustomerId == customerIn.Id)
                                                    {
                                                        if (!string.IsNullOrEmpty(customerIn.CUNIT)) //20250114_David
                                                            listRegMaintContractRPT[i].MaintRptNote += "\r\n" + "合併執行合約：" + contractIn.ContractNo + ":" + contractIn.ContrName + "(客戶：" + customerIn.CID + ":" + customerIn.CNAME + "(" + customerIn.CUNIT + "))";
                                                        else
                                                            listRegMaintContractRPT[i].MaintRptNote += "\r\n" + "合併執行合約：" + contractIn.ContractNo + ":" + contractIn.ContrName + "(客戶：" + customerIn.CID + ":" + customerIn.CNAME + ")";
															
                                                        flagDB = true;
															
                                                        break;
                                                    }
                                                    else
                                                        i += 1;
                                                }
													
                                                if (!flagDB)
                                                {
                                                    // Add New rpt(START)
                                                    var rpt = contractIn.GenerateRegMaintRpt(dt, customerIn);
                                                    //----------
                                                    var rptlist = rpt.ToList();
														
														
                                                    if ((rpt != null) && (rpt.Count > 0))
                                                    {
                                                        var cList = listCustomer.Where(e => e.Id == customerIn.Id).ToList();
															
															
                                                        if ((cList == null) || (cList.Count() == 0))
                                                            listCustomer.Add(customerIn);
                                                        //----------//----------//----------//----------//----------//
                                                        if (!string.IsNullOrEmpty(rptlist[0].MaintRptNote))
													        rptlist[0].MaintRptNote += "\r\n" + "\r\n" + "※ 此合約有與其他合約合併執行 -";
												        else
													        rptlist[0].MaintRptNote = "※ 此合約有與其他合約合併執行 -";
                                                        if (!string.IsNullOrEmpty(customerIn.CUNIT)) //20250114_David
                                                            rptlist[0].MaintRptNote += "\r\n" + "主約：" + contractIn.ContractNo + ":" + contractIn.ContrName + "(客戶：" + customerIn.CID + ":" + customerIn.CNAME + "(" + customerIn.CUNIT + "))";
                                                        else
                                                            rptlist[0].MaintRptNote += "\r\n" + "主約：" + contractIn.ContractNo + ":" + contractIn.ContrName + "(客戶：" + customerIn.CID + ":" + customerIn.CNAME + ")";
                                                        //----------//----------//----------//
                                                        //rptlist[0].who = customerIn;
                                                        //----------
                                                        //rptlist[0].RegMaintContract = contractIn;
															
                                                        listRegMaintContractRPT.Add(rptlist[0]);
                                                    }
                                                    // Add New rpt(END)
                                                }
									        }
								            //----------
								            NCountCanCombine -= 1;
										
                                            if (NCountCanCombine <= 0)
                                            {
                                                foreach (var item in listRegMaintContractRPT)
                                                {
                                                    foreach (var item2_1 in listCustomer)
                                                    {
                                                        if (item2_1.Id == item.CustomerId)
                                                        {
                                                            cus00 = item2_1;
														
                                                            break;
                                                        }
                                                    }
                                                    foreach (var item2_2 in listRegMaintContract)
                                                    {
                                                        if (item2_2.Id == item.RegMaintContractId)
                                                        {
                                                            ctr00 = item2_2;
														
                                                            break;
                                                        }
                                                    }
												
                                                    result.Add(item.toDTO(cus00, ctr00)); //從 rpt 轉成 rptDTO
                                                    //----------//----------//----------//----------//----------//
                                                    _context.RegMaintRpts.Add(item);
                                                    //----------
                                                    await _context.SaveChangesAsync();
                                                }
                                            }
							            }
                                    }
                                }
                            }
                        }
                    }
					
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David
					
					
                    return result.ToList();
                }
                catch (Exception ex)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David
					
					
                    return null;
                }
            }
        }
        //----------//----------//----------//----------//
        // PUT: api/RegMaintContracts/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Trace]
        //public async Task<IActionResult> PutRegMaintContract(long id, RegMaintContract bRegMaintContract)
        public async Task<IActionResult> PutRegMaintContract(long id, string CrTypeStr, string CrCidStr, RegMaintContract bRegMaintContract) //20240925_David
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
            Add("OTHER_KEY", "合約維護更新");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (id != bRegMaintContract.Id)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return BadRequest();
            }
            else
            {
                try
                {
                    var bRegMaintContractDB = _context.RegMaintContracts.Include(e => e.Customers).Include(e => e.ContractTypes).First(e => e.Id == id);


                    if (bRegMaintContractDB != null)
                    {
                        string CrCidStrDB = ""; //20240925_David
                        string CrTypeStrDB = ""; //20240925_David
                        string MaintRptNoteStrDB = "";
                        //----------
                        var flagDB = false;
                        var flagDBSub = false; //20240925_David
                        var flagDBSub2 = false; //20240925_David


                        foreach (var customerIn in bRegMaintContractDB.Customers)
                        {
                            if (CrCidStrDB == "")
                                CrCidStrDB += "" + customerIn.CID.ToString();
                            else
                                CrCidStrDB += "," + customerIn.CID.ToString();
                        }
                        foreach (var contractTypeIn in bRegMaintContractDB.ContractTypes)
                        {
                            if (CrTypeStrDB == "")
                                CrTypeStrDB += "" + contractTypeIn.code.ToString();
                            else
                                CrTypeStrDB += "," + contractTypeIn.code.ToString();
                        }
                        if (!string.IsNullOrEmpty(bRegMaintContractDB.MaintRptNote))
                            MaintRptNoteStrDB = "" + bRegMaintContractDB.MaintRptNote;

                        //- Detail -
                        if (CrCidStrDB != CrCidStr) //20240925_David
                        {
                            var CrCidsArray = CrCidStr.Split(",");
                            var CrCidsArrayDB = CrCidStrDB.Split(",");


                            for (int i = 0; i < CrCidsArrayDB.Length; i++)
                            {
                                bool flag = false;


                                
                                for (int j = 0; j < CrCidsArray.Length; j++)
                                {
                                    if (CrCidsArrayDB[i].Trim() == CrCidsArray[i].Trim())
                                    {
                                        flag = true;

                                        break;
                                    }
                                }

                                if (!flag)
                                {
                                    var bRegMaintPayments = _context.RegMaintPayments.Where(e => (e.RegMaintContractId == bRegMaintContractDB.Id) && (e.CNo == CrCidsArrayDB[i].Trim()));
                                    var bRegMaintRpts = _context.RegMaintRpts.Where(e => (e.RegMaintContractId == bRegMaintContractDB.Id) && (e.CID == CrCidsArrayDB[i].Trim()));


                                    if ((bRegMaintPayments != null) && (bRegMaintPayments.ToList().Count > 0))
                                    {
                                        foreach (var item in bRegMaintPayments)
                                            _context.RegMaintPayments.Remove(item);
                                    }
                                    if ((bRegMaintRpts != null) && (bRegMaintRpts.ToList().Count > 0))
                                    {
                                        foreach (var item2 in bRegMaintRpts)
                                            _context.RegMaintRpts.Remove(item2);
                                    }

                                    await _context.SaveChangesAsync();
                                }
                            }
                            //----------//----------//----------//----------//
                            bRegMaintContractDB.Customers.Clear();

                            await _context.SaveChangesAsync();
                            //----------//----------//----------//
                            bRegMaintContractDB.Customers = new List<Customer>();

                            for (int i = 0; i < CrCidsArray.Length; i++)
                            {
                                string CrCid = "" + CrCidsArray[i].Trim();
                                //----------
                                //var bCustomer = _context.Customers.Include(e => e.CustomerDevices).Include(e => e.RegMaintContracts).First(e => e.CID == CrCid);
                                var bCustomer = _context.Customers.First(e => e.CID == CrCid);


                                bRegMaintContractDB.Customers.Add(bCustomer);
                            }
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (CrTypeStrDB != CrTypeStr) //20240925_David
                        {
                            bRegMaintContractDB.ContractTypes.Clear();

                            await _context.SaveChangesAsync();
                            //----------//----------//----------//
                            var CrTypesArray = CrTypeStr.Split(",");


                            bRegMaintContractDB.ContractTypes = new List<ContractType>();

                            for (int i = 0; i < CrTypesArray.Length; i++)
                            {
                                string CrType = "" + CrTypesArray[i].Trim();
                                //----------
                                var bContractTypr = _context.ContractTypes.First(e => e.code.ToString() == CrType);


                                bRegMaintContractDB.ContractTypes.Add(bContractTypr);
                            }
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //- Master -
                        if (bRegMaintContractDB.MaintMon != bRegMaintContract.MaintMon)
                        {
                            bRegMaintContractDB.MaintMon = bRegMaintContract.MaintMon;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //-----
                        if (bRegMaintContractDB.RenewMode != bRegMaintContract.RenewMode)
                        {
                            bRegMaintContractDB.RenewMode = bRegMaintContract.RenewMode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //-----
                        if (bRegMaintContractDB.PaymentMode != bRegMaintContract.PaymentMode)
                        {
                            bRegMaintContractDB.PaymentMode = bRegMaintContract.PaymentMode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bRegMaintContractDB.PaymentMon != bRegMaintContract.PaymentMon)
                        {
                            bRegMaintContractDB.PaymentMon = bRegMaintContract.PaymentMon;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bRegMaintContractDB.PaymentTitle != bRegMaintContract.PaymentTitle)
                        {
                            bRegMaintContractDB.PaymentTitle = bRegMaintContract.PaymentTitle;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub) //20240925_David
                                flagDBSub = true;
                        }
                        if (bRegMaintContractDB.PaymentList != bRegMaintContract.PaymentList)
                        {
                            bRegMaintContractDB.PaymentList = bRegMaintContract.PaymentList;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bRegMaintContractDB.RegRptMode != bRegMaintContract.RegRptMode)
                        {
                            bRegMaintContractDB.RegRptMode = bRegMaintContract.RegRptMode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20240925_David
                                flagDBSub2 = true;
                        }
                        if (bRegMaintContractDB.FormNo != bRegMaintContract.FormNo)
                        {
                            bRegMaintContractDB.FormNo = bRegMaintContract.FormNo;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20240925_David
                                flagDBSub2 = true;
                        }
                        if (bRegMaintContractDB.SpecFormNo!= bRegMaintContract.SpecFormNo)
                        {
                            bRegMaintContractDB.SpecFormNo = bRegMaintContract.SpecFormNo;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bRegMaintContractDB.SpecUnit != bRegMaintContract.SpecUnit)
                        {
                            bRegMaintContractDB.SpecUnit = bRegMaintContract.SpecUnit;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bRegMaintContractDB.MaintRptNote != bRegMaintContract.MaintRptNote)
                        {
                            if (!flagDB)
                                flagDB = true;
                            if (!flagDBSub2) //20240925_David
                                flagDBSub2 = true;
                            //----------//----------//----------//----------//----------//
                            bRegMaintContractDB.MaintRptNote = bRegMaintContract.MaintRptNote;
                        }
                        //----------
                        if (bRegMaintContractDB.CAMOUNT != bRegMaintContract.CAMOUNT)
                        {
                            bRegMaintContractDB.CAMOUNT = bRegMaintContract.CAMOUNT;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        bRegMaintContractDB.Mdate = bRegMaintContract.Mdate; //20240925_David
                        bRegMaintContractDB.MaintID = bRegMaintContract.MaintID; //20240925_David
                        if (bRegMaintContractDB.ContractMemo != bRegMaintContract.ContractMemo)
                        {
                            bRegMaintContractDB.ContractMemo = bRegMaintContract.ContractMemo;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.RegMaintContracts.Update(bRegMaintContractDB);

                            await _context.SaveChangesAsync();
                        }
                        if (flagDBSub)
                        {
                            var bRegMaintPaymentsDB = _context.RegMaintPayments.Where(e => e.RegMaintContractId == bRegMaintContract.Id);


                            //- Detail -
                            if ((bRegMaintPaymentsDB != null) && (bRegMaintPaymentsDB.ToList().Count > 0))
                            {
                                foreach (var itemDB in bRegMaintPaymentsDB)
                                {
                                    itemDB.PaymentTitle = bRegMaintContract.PaymentTitle;

                                    _context.RegMaintPayments.Update(itemDB);
                                }

                                await _context.SaveChangesAsync();
                            }
                        }
                        if (flagDBSub2)
                        {
                            var bRegMaintRptsDB = _context.RegMaintRpts;


                            //- Detail -
                            if ((bRegMaintRptsDB != null) && (bRegMaintRptsDB.ToList().Count > 0))
                            {
                                bool flag = false;


                                foreach (var itemDB2 in bRegMaintRptsDB)
                                {
                                    if (itemDB2.RegMaintContractId == bRegMaintContract.Id)
                                    {
                                        itemDB2.RegRptMode = bRegMaintContract.RegRptMode;
                                        itemDB2.FormNo = bRegMaintContract.FormNo;
                                        if (bRegMaintContract.CanCombine)
                                        {
                                            if (MaintRptNoteStrDB != "")
                                            {
                                                itemDB2.MaintRptNote.Replace(MaintRptNoteStrDB, "");

                                                itemDB2.MaintRptNote.Trim();
                                            }
                                            if (!string.IsNullOrEmpty(bRegMaintContract.MaintRptNote))
                                                itemDB2.MaintRptNote = bRegMaintContract.MaintRptNote + "\r\n" + "\r\n" + itemDB2.MaintRptNote;
                                        }
                                        else
                                        {
                                            if (MaintRptNoteStrDB != "")
                                            {
                                                if (!string.IsNullOrEmpty(bRegMaintContract.MaintRptNote))
                                                    itemDB2.MaintRptNote = bRegMaintContract.MaintRptNote;
                                                else
                                                    itemDB2.MaintRptNote = null;
                                            }
                                            else
                                            {
                                                if (!string.IsNullOrEmpty(bRegMaintContract.MaintRptNote))
                                                    itemDB2.MaintRptNote = bRegMaintContract.MaintRptNote;
                                            }
                                        }
                                        //----------
                                        itemDB2.MDate = bRegMaintContract.Mdate;
                                        itemDB2.MaintID = bRegMaintContract.MaintID;

                                        _context.RegMaintRpts.Update(itemDB2);

                                        if (!flag)
                                            flag = true;
                                    }
                                }

                                if (flag)
                                    await _context.SaveChangesAsync();
                            }
                        }
                    }
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David


                    return Ok();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RegMaintContractExists(id))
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
        // POST: api/RegMaintContracts
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Trace]
        //public async Task<ActionResult<RegMaintContract>> PostRegMaintContract(RegMaintContract bRegMaintContract)
        public async Task<ActionResult<RegMaintContract>> PostRegMaintContract(string CrTypeStr, string CrCidStr, RegMaintContract bRegMaintContract) //20240925_David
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
            Add("OTHER_KEY", "合約維護增加");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.RegMaintContracts == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return Problem("Entity set 'Identity_DbContext.RegMaintContracts' is null.");
            }
            else
            {
                var CrCidsArray = CrCidStr.Split(","); //20240925_David
                //----------
                var CrTypesArray = CrTypeStr.Split(","); //20240925_David


                bRegMaintContract.Customers = new List<Customer>(); //20240925_David
                //----------
                bRegMaintContract.ContractTypes = new List<ContractType>(); //20240925_David

                for (int i = 0; i < CrCidsArray.Length; i++) //20240925_David
                {
                    string CrCid = "" + CrCidsArray[i].Trim();
                    //----------
                    var bCustomer = _context.Customers.First(e => e.CID == CrCid);


                    bRegMaintContract.Customers.Add(bCustomer);
                }
                //----------
                for (int j = 0; j < CrTypesArray.Length; j++) //20240925_David
                {
                    string CrType = "" + CrTypesArray[j].Trim();
                    //----------
                    var bContractTypr = _context.ContractTypes.First(e => e.code.ToString() == CrType);


                    bRegMaintContract.ContractTypes.Add(bContractTypr);
                }
                //----------//----------//----------//----------//----------//
                _context.RegMaintContracts.Add(bRegMaintContract);

                await _context.SaveChangesAsync();

                SaveTrace(int.Parse("0"), "成功"); //20240823_David


                //return CreatedAtAction("GetRegMaintContract", new { id = bRegMaintContract.Id }, bRegMaintContract);
                return NoContent(); //20240813_David
            }
        }
        //----------//----------//----------//----------//
        // DELETE: api/RegMaintContracts/5
        [HttpDelete("{id}")]
        [Trace]
        public async Task<IActionResult> DeleteRegMaintContract(long id)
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
			Add("OTHER_KEY", "合約維護刪除id");
            //20240823_David(END)
            //----------//----------//----------//----------//----------//
            if (_context.RegMaintContracts == null)
            {
                SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                return NotFound();
            }
            else
            {
                //var bRegMaintContractDB = await _context.RegMaintContracts.FindAsync(id);
                var bRegMaintContractDB = _context.RegMaintContracts.Include(e => e.Customers).Include(e => e.ContractTypes).First(e => e.Id == id); //20240925_David


                if (bRegMaintContractDB == null)
                {
                    SaveTrace(int.Parse("1"), "失敗"); //20240823_David


                    return NotFound();
                }
                else
                {
                    string contractNoStr = "" + bRegMaintContractDB.ContractNo; //20250218_David


                    bRegMaintContractDB.Customers.Clear(); //20240925_David
                    //----------
                    bRegMaintContractDB.ContractTypes.Clear(); //20240925_David

                    await _context.SaveChangesAsync(); //20240925_David
                    //----------//----------//----------//----------//
                    _context.RegMaintContracts.Remove(bRegMaintContractDB);

                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//
                    //20250218_David(START)
                    var bCustomerDevicesDB = _context.CustomerDevices.Where(e => 1 == 1);


                    if ((bCustomerDevicesDB != null) && (bCustomerDevicesDB.ToList().Count > 0))
                    {
                        foreach (var itemDB in bCustomerDevicesDB)
                        {
                            if (!string.IsNullOrEmpty(itemDB.ContractNo1))
                            {
                                if (itemDB.ContractNo1 == contractNoStr)
                                {
                                    _context.CustomerDevices.Remove(itemDB);

                                    await _context.SaveChangesAsync();
                                }
                            }
                        }
                    }
                    //20250218_David(END)
                    //----------//----------//----------//----------//----------//
                    SaveTrace(int.Parse("0"), "成功"); //20240823_David   


                    return NoContent();
                }
            }
        }
        //----------//----------//----------//----------//----------//
        [Trace]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRegMaintContractCustomer(int id, [FromBody] List<Int64> customerIds)
        {
            // Find the contract by id
            var contract = await _context.RegMaintContracts.Include(s => s.Customers).FirstOrDefaultAsync(s => s.Id == id);


            if (contract == null)
                return NotFound();
            else
            {
                contract.Customers.Clear();

                //await _context.SaveChangesAsync();
                //----------//----------//----------//----------//
                var customers = await _context.Customers.Where(c => customerIds.Contains(c.Id)).ToListAsync();


                contract.Customers.AddRange(customers);

                await _context.SaveChangesAsync();


                return NoContent();
            }
        }
        [Trace]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRegMaintContractType(int id, [FromBody] List<Int64> contractTypeIds) //20240925_David
        {
            // Find the contract by id
            var contract = await _context.RegMaintContracts.Include(s => s.ContractTypes).FirstOrDefaultAsync(s => s.Id == id);


            if (contract == null)
                return NotFound();
            else
            {
                contract.ContractTypes.Clear();

                //await _context.SaveChangesAsync();
                //----------//----------//----------//----------//
                var contractTypes = await _context.ContractTypes.Where(c => contractTypeIds.Contains(c.Id)).ToListAsync();


                contract.ContractTypes.AddRange(contractTypes);

                await _context.SaveChangesAsync();


                return NoContent();
            }
        }
        //----------//----------//----------//----------//
        private bool RegMaintContractExists(long id)
        {
            return _context.RegMaintContracts.Any(e => e.Id == id);
        }
    }
}
