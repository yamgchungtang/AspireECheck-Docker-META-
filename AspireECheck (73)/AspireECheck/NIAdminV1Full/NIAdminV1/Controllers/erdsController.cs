using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.OutputModels;
using Spire.Additions.Xps.Schema;
using static NIAdminV1.Controllers.erdsController;
using System.Threading;
using NIAdminV1.MegaController;
using StackExchange.Redis;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class erdsController : NIController
    {
        private readonly MegaContext _context;

        private readonly IInboundShared _inboundShared;
        private readonly IServiceProvider _serviceProvider; //20250203_博士

        public erdsController(MegaContext context, IInboundShared inboundShared, IServiceProvider serviceProvider)
        {
            _context = context;
            _inboundShared = inboundShared;
            _serviceProvider = serviceProvider;
        }

        // GET: api/erds
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ErdDTO>>> Geterds()
        {
            try
            {
                var listErd = (await _context.Erds.ToListAsync());

                List<ErdDTO> listErdDTO = listErd.Select(item =>
                {
                    ErdDTO erdDTO = new();
                    ObjectCloner.DuckCopyDeep(erdDTO, item);
                    return erdDTO;
                }).ToList();

                return Ok(listErdDTO);
            }
            catch (Exception ex)
            {
                return NotFound();
            }

        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BillInfoEnquiryExDTOout>>> GeterdiInnfos()
        {
            try
            {
                Dictionary<string, string>? dictDispatch = null;
                if (dictDispatch == null)
                {
                    dictDispatch = _context.Dispatches
                   .Select(e => new { e.Cn, e.Ou })
                   .ToDictionary(e => e.Cn, e => e.Ou);
                }


                var erdList = (await _context.Erds.ToListAsync());

                var erdDns = erdList
                           .Where(e => e != null && !string.IsNullOrEmpty(e.ErdDn))
                           .Select(e => e.ErdDn)
                           .ToList();

                var ldapItems = await _context.Ldaps
                    //.Where(l => erdDns.Contains(l.ErdDn))
                    .ToListAsync();
                // left join
                var rightJoin = from erd in erdList
                                join ldap in ldapItems on erd.ErdDn equals ldap.ErdDn into ldapGroup
                                from ldap in ldapGroup.DefaultIfEmpty() // ← simulates RIGHT JOIN
                                select new
                                {
                                    erd,
                                    ldap
                                };

                var output = rightJoin.Select((e, idx) => new BillInfoEnquiryExDTOout
                {
                    Id = idx + 1,
                    ErdA1 = e.erd.ErdA1,
                    ErdA2 = e.erd.ErdA2,
                    ErdA3 = e.erd.ErdA3,
                    ErdN1 = e.erd.ErdN1?.ToString() ?? "",
                    ErdA5Date = !string.IsNullOrEmpty(e.erd.ErdA5) && e.erd.ErdA5.Length >= 8
                                          ? e.erd.ErdA5.Substring(0, 8)
                                          : "",
                    Cn = e.ldap?.VmSdn?.Split(',')[0] ?? "",

                    // safely lookup in dictDispatch only if VmSdn is not null
                    Ou = e.ldap?.VmSdn != null && dictDispatch.TryGetValue(e.ldap.VmSdn.Split(',')[0], out var ouVal)
                                 ? ouVal
                                 : ""
                }).ToList();

                return Ok(output);
            }
            catch (Exception ex)
            {
                return NotFound();
            }

        }


        [HttpGet]
        public async Task<ActionResult<IEnumerable<BillInfoEnquiryExDTOout>>> GeterdInfosWorking()
        {
            try
            {
                Dictionary<string, string>? dictDispatch = null;
                if (dictDispatch == null)
                {
                    dictDispatch = _context.Dispatches
                   .Select(e => new { e.Cn, e.Ou })
                   .ToDictionary(e => e.Cn, e => e.Ou);
                }
                var activeBankIds = _context.Brhstatuses
                        .Where(b => b.Workstatus == "1")
                        .Select(b => b.Brhbankid);

                var erdList = await _context.Erds.Where(e=>activeBankIds.Contains(e.ErdA3)).ToListAsync();

                var erdDns = erdList
                           .Where(e => e != null && !string.IsNullOrEmpty(e.ErdDn))
                           .Select(e => e.ErdDn)
                           .ToList();

                var ldapItems = await _context.Ldaps
                    //.Where(l => erdDns.Contains(l.ErdDn))
                    .ToListAsync();
                // left join
                var rightJoin = from erd in erdList
                                join ldap in ldapItems on erd.ErdDn equals ldap.ErdDn into ldapGroup
                                from ldap in ldapGroup.DefaultIfEmpty() // ← simulates RIGHT JOIN
                                select new
                                {
                                    erd,
                                    ldap
                                };

                var output = rightJoin.Select((e, idx) => new BillInfoEnquiryExDTOout
                {
                    Id = idx + 1,
                    ErdA1 = e.erd.ErdA1,
                    ErdA2 = e.erd.ErdA2,
                    ErdA3 = e.erd.ErdA3,
                    ErdN1 = e.erd.ErdN1?.ToString() ?? "",
                    ErdA5Date = !string.IsNullOrEmpty(e.erd.ErdA5) && e.erd.ErdA5.Length >= 8
                                          ? e.erd.ErdA5.Substring(0, 8)
                                          : "",
                    Cn = e.ldap?.VmSdn?.Split(',')[0] ?? "",

                    // safely lookup in dictDispatch only if VmSdn is not null
                    Ou = e.ldap?.VmSdn != null && dictDispatch.TryGetValue(e.ldap.VmSdn.Split(',')[0], out var ouVal)
                                 ? ouVal
                                 : ""
                }).ToList();

                return Ok(output);
            }
            catch (Exception ex)
            {
                return NotFound();
            }

        }
        // GET: api/erds/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ErdDTO>> Geterd(int id)
        {
            var erd = await _context.Erds.FindAsync(id);

            if (erd == null)
            {
                return NotFound();
            }
            var erdDTO = ObjectCloner.DuckCopyDeepT(new ErdDTO(), erd);

            return Ok(erdDTO);
        }

        [HttpGet]
        public async Task<ActionResult<ErdDTO>> GeterdByDN(string dn)
        {
            try
            {
                var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == dn);
                if (erd == null)
                {
                    return NotFound();
                }
                var erdDTO = ObjectCloner.DuckCopyDeepT(new ErdDTO(), erd);
                return Ok(erdDTO);
            }
            catch (Exception ex) { 
                return NotFound();
            }
        }


        /// <summary>
        /// get ErdDTOSummary
        /// </summary>
        /// <param name="ErdA2">帳號</param>
        /// <param name="ErdA1">票號</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult<ErdDTOSummary>> GeterdSummary(string ErdA2, string ErdA1)
        {
            try
            {
                var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdA1== ErdA1 && e.ErdA2== ErdA2);
                if (erd == null)
                {
                    return NotFound();
                }
                var erdDTOSummary = ObjectCloner.DuckCopyDeepT(new ErdDTOSummary(), erd);
                return Ok(erdDTOSummary);
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }

        // PUT: api/erds/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> Puterd(int id, ErdDTO erdDTO)
        {
            if (id != erdDTO.Id)
            {
                return BadRequest();
            }
            Erd erd = new();
            ObjectCloner.DuckCopyDeep(erd, erdDTO);

            _context.Entry(erd).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!erdExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/erds
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<ErdDTO>> Posterd(ErdDTO erdDTO)
        {
            Erd erd = new();
            ObjectCloner.DuckCopyDeep(erd, erdDTO);
            erd.Id = 0;

            _context.Erds.Add(erd);
            await _context.SaveChangesAsync();

            var tt =  CreatedAtAction("Geterd", new { id = erd.Id }, erd).Value;
            return Ok(tt);
        }

        // DELETE: api/erds/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Deleteerd(int id)
        {
            var erd = await _context.Erds.FindAsync(id);
            if (erd == null)
            {
                return NotFound();
            }

            _context.Erds.Remove(erd);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool erdExists(int id)
        {
            return _context.Erds.Any(e => e.Id == id);
        }

        #region dispatch
        [HttpGet]
        [Scheduled("0/5 * * * * ?")] // Every 30 seconds
        public async Task<Result_Model> Dispatcher() //20250220_博士
        {
            Result_Model result = new Result_Model();
            try
            {
                //string actionIdleTimeSecond = _config["ActionIdleTimeSecond"];

                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<MegaContext>();
                    var items = await context.Ldaps.Where(e=>e.Status == "01").ToListAsync();
                    foreach (var item in items) {
                        var key = item.VmDn.Split(",")[1];  // cn=0005370_010051633_051000079
                        try
                        {
                            var erd = await context.Erds.FirstOrDefaultAsync(e => e.ErdDn == item.ErdDn);
                            if (erd == null) { throw new Exception(); }
                            string qualifier = $"ERD_a9='{erd.ErdA9}'";
                            var dispatchItem = await context.Dispatches.FirstOrDefaultAsync(e => e.Cn == key);
                            if (dispatchItem != null)
                            {
                                var desXML = dispatchItem.Description;
                                if (desXML != null) {
                                    var vm = GetTargetByQualifier(desXML, qualifier);

                                    item.VmSdn = vm;

                                    //item.VmDn = item.VmDn.Split(",")[0] + "," + vm;

                                    item.Status = "00";
                                    context.Entry(item).State = EntityState.Modified;

                                    try
                                    {
                                        await context.SaveChangesAsync();
                                    }
                                    catch (Exception e)
                                    {
                                       
                                    }

                                }
                            }
                        }
                        catch (Exception ex) { 
                        }
                    }
                }
            }
            catch (Exception e)
            {
            }
            return result;
        }

        private static string? GetTargetByQualifier(string xml, string qualifier)
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xml);

            XmlNodeList branches = doc.SelectNodes("//rule/*");

            if (branches != null)
            {
                foreach (XmlNode branch in branches)
                {
                    XmlNode? qualifierNode = branch.SelectSingleNode("Qualifier");
                    XmlNode? targetNode = branch.SelectSingleNode("Target");

                    if (qualifierNode != null && targetNode != null && qualifierNode.InnerText.Trim() == qualifier)
                    {
                        return targetNode.InnerText.Trim();
                    }
                }
            }
            return null; // Not found
        }
        [HttpGet]
        public async Task<ActionResult<ErdDTO>> CheckOut(string cn)
        {
            try
            {
                var erd =  (await _inboundShared.CheckOut(cn)).Value;
                ErdDTO erdDTO = new();
                ObjectCloner.DuckCopyDeep(erdDTO, erd);
                return Ok(erdDTO);
            }
            catch (Exception ex) {
                return NotFound();
            }
        }

        [HttpGet]
        public async Task<ActionResult<oneCheckDataDTO>> CheckOutData(string cn)
        {
            try
            {
                var item = (await _inboundShared.CheckOutData(cn)).Value;
                oneCheckDataDTO itemOut = new oneCheckDataDTO();
                ObjectCloner.DuckCopyDeep(itemOut, item);
                return Ok(itemOut);
               
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }
        [HttpGet]
        public async Task<ActionResult<List<oneCheckDataDTO>>> CheckOutDataN(string cn, int nItems)
        {
            //List<oneCheckData> lData = new List<oneCheckData>();
            try
            {
                //return await _inboundShared.CheckOutDataN(cn, nItems);
                List<oneCheckData> listOneCheckData = (await _inboundShared.CheckOutDataN(cn, nItems)).Value;
                List<oneCheckDataDTO> listOneCheckDataDTO = listOneCheckData.Select(item =>
                {
                    oneCheckDataDTO erdDTO = new();
                    ObjectCloner.DuckCopyDeep(erdDTO, item);
                    return erdDTO;
                }).ToList();

                return Ok(listOneCheckDataDTO);
            }
            catch (Exception ex)
            {
                return NotFound();
            }
            return null;
        }
        [HttpGet]
        public async Task<ActionResult<List<ErdDTO>>> CheckOutN(string cn, int nItems)
        {
            //List<erd> result = new();
            try
            {
                List<Erd> listErd = (await _inboundShared.CheckOutN(cn, nItems)).Value;

                List<ErdDTO> ErdDTO = listErd.Select(item =>
                {
                    ErdDTO erdDTO = new();
                    ObjectCloner.DuckCopyDeep(erdDTO, item);
                    return erdDTO;
                }).ToList();

                return Ok(ErdDTO);

               
            }
            catch (Exception ex)
            {
                return NotFound();
            }
            return null;
        }
        [HttpPost]
        public async Task<IActionResult> CheckIn(ErdDTO oneErdDTO)
        {
            try
            {
                Erd oneErd = new();
                ObjectCloner.DuckCopyDeep(oneErd, oneErdDTO);
                return await _inboundShared.CheckIn(oneErd);
             
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }
        [HttpPost]
        public async Task<ActionResult<Result_Model>> CheckInN(List<ErdDTO> listErdDTO)
        {
            Result_Model result = new Result_Model();
            try
            {
                //List<Erd> listErd = new();
                //foreach(var item in listErdDTO)
                //{
                //    Erd erd = new();
                //    ObjectCloner.DuckCopyDeep(erd, item);
                //    listErd.Add(erd);
                //}

                List<Erd> listErd = listErdDTO.Select(item =>
                {
                    Erd erd = new();
                    ObjectCloner.DuckCopyDeep(erd, item);
                    return erd;
                }).ToList();

                return await _inboundShared.CheckInN(listErd);

               
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "system error";
                return result;
            }
        }
        [HttpGet]
        public async Task<ActionResult<oneCheckDataDTO>> ReadErd(string ErdA1, string ErdA2)
        {
            try
            {
                var erd = await _inboundShared.ReadErd(ErdA1, ErdA2);
                if (erd != null)
                {
                    oneCheckDataDTO one = new();
                    //ObjectCloner.DuckCopyDeep(one.oneErdDTO, erd.Value);
                    one.oneErdDTO= JsonCloner.DeepClone<Erd, ErdDTO>(erd.Value);
                    one.urlFullFront = erd.Value.UrlFront;
                    one.urlFullBack = erd.Value.UrlBack;
                    return Ok(one);
                }
                return NotFound();
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }

        //private async Task<bool> updateErdCheckUrl(string cn)
        //{
        //    string relativePathTarget = @"META_INF//folder_property.xml";
        //    try
        //    {
        //        var ldapItem = await _context.Ldaps.FirstOrDefaultAsync(e => e.Status == "00" && e.VmDn.StartsWith(cn));

        //        if (ldapItem == null)
        //        {
        //            return false;
        //        }

        //        var erd = await _context.erds.FirstOrDefaultAsync(e => e.erd_dn == ldapItem.erd_dn);

        //        if (erd == null)
        //        {
        //            return false;
        //        }
        //        var lobj = await _context.pg_largeobjects.FirstOrDefaultAsync(e => e.loid == erd.erd_file);
        //        if (lobj != null) {
        //            var zipBytes = lobj.data;
        //            string strXML= GetZipTarget(zipBytes, relativePathTarget);

        //            XDocument xmlDoc = XDocument.Load(strXML);

        //            // Query to find all T_LinkObject elements
        //            var linkObjects = xmlDoc.Descendants("T_LinkObject")
        //                                    .Select(x => x.Value);
        //            if(linkObjects.Count() ==2)
        //            foreach (var linkObject in linkObjects)
        //            {
        //                if (linkObject.Contains("F.")) erd.urlFront = linkObject;else erd.urlBack = linkObject;
        //            }

        //            _context.Entry(erd).State = EntityState.Modified;
        //            try
        //            {
        //                await _context.SaveChangesAsync();
        //            }
        //            catch (Exception ex)
        //            {

        //                return false;
        //            }
        //        }
        //    }
        //    catch (Exception e)
        //    {
        //        return false;
        //    }
        //    return true;
        //}
        //private string GetZipTarget(byte[] zipBytes, string relativePathTarget)
        //{
        //    // Example ZIP file as a byte array (replace with your actual byte array)
        //    //byte[] zipBytes = File.ReadAllBytes(zipFilePath/*"example.zip"*/);

        //    // File name to extract (relative path inside the ZIP)
        //    string targetFileName = /*"file1.txt"*/relativePathTarget;

        //    // Unzip the byte array
        //    using (var memoryStream = new MemoryStream(zipBytes))
        //    using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read))
        //    {
        //        // Find the entry by its name
        //        var entry = zipArchive.GetEntry(targetFileName);

        //        if (entry != null)
        //        {
        //            Console.WriteLine($"Extracting: {entry.FullName}");

        //            // Extract the file content
        //            using (var entryStream = entry.Open())
        //            using (var streamReader = new StreamReader(entryStream))
        //            {
        //                string fileContent = streamReader.ReadToEnd();
        //                //Console.WriteLine($"Content of {entry.FullName}:");
        //                //Console.WriteLine(fileContent);
        //                return fileContent;
        //            }

        //            // Optional: Save the file to disk
        //            //string outputPath = Path.Combine("ExtractedFiles", entry.FullName);
        //            //Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? string.Empty);
        //            //entry.ExtractToFile(outputPath, overwrite: true);
        //        }
        //        else
        //        {
        //            //Console.WriteLine($"File '{targetFileName}' not found in the ZIP archive.");
        //            return null;
        //        }
        //    }
        //}
        //private byte[] GetZipTargetAsBinary(byte[] zipBytes, string relativePathTarget)
        //{
        //    // Read the ZIP file as a byte array
        //    //byte[] zipBytes = File.ReadAllBytes(zipFilePath);

        //    // File name to extract (relative path inside the ZIP)
        //    string targetFileName = relativePathTarget;

        //    // Unzip the byte array
        //    using (var memoryStream = new MemoryStream(zipBytes))
        //    using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read))
        //    {
        //        // Find the entry by its name
        //        var entry = zipArchive.GetEntry(targetFileName);

        //        if (entry != null)
        //        {
        //            Console.WriteLine($"Extracting: {entry.FullName}");

        //            // Extract the file content as binary
        //            using (var entryStream = entry.Open())
        //            using (var memoryStreamOutput = new MemoryStream())
        //            {
        //                entryStream.CopyTo(memoryStreamOutput);
        //                return memoryStreamOutput.ToArray(); // Return the binary content as a byte array
        //            }
        //        }
        //        else
        //        {
        //            Console.WriteLine($"File '{targetFileName}' not found in the ZIP archive.");
        //            return null; // Return null if the file is not found
        //        }
        //    }
        //}

        public class oneCheckData
        {
            public string urlFullFront { get; set; } = "";
            public string urlFullBack { get; set; } = "";
            public Erd oneErd { get; set; } = new Erd();
        }

        public class oneCheckDataDTO
        {
            public string urlFullFront { get; set; } = "";
            public string urlFullBack { get; set; } = "";
            public ErdDTO oneErdDTO { get; set; } = new ErdDTO();
        }

        #endregion dispatch
    }

    public partial class ErdCreateDTO
    {
       
        //public int Id { get; set; }

        [Required]
        //[Column("erd_dn")]
        // check distinguished name
        [StringLength(256)]
        public string ErdDn { get; set; }

        //[Column("erd_file")]
        // pointer to a file in Loid in PgLargeobjects
        public int ErdFile { get; set; }

        //[Column("erd_time")]
        // 20250306024259Z  time the check is processed
        [StringLength(15)]
        public string ErdTime { get; set; }

        //[Column("erd_user")]
        [StringLength(50)]
        [Display(Name = "最後資料異動⼈員")]
        public string ErdUser { get; set; }

        //[Column("erd_version")]
        [StringLength(8)]
        public string ErdVersion { get; set; }

        //[Column("erd_refcount")]
        [StringLength(3)]
        public string ErdRefcount { get; set; }

        //[Column("erd_nistatus")]
        [StringLength(8)]
        public string ErdNistatus { get; set; }

        //[Column("erd_beginstatus")]
        [StringLength(256)]
        public string ErdBeginstatus { get; set; }

        //[Column("erd_filetrue")]
        [StringLength(50)]
        public string ErdFiletrue { get; set; }

        //[Column("erd_filefalse")]
        [StringLength(50)]
        public string ErdFilefalse { get; set; }

        //[Column("erd_a1")]
        [StringLength(256)]
        [Display(Name = "票號"), MaxLength(7)]
        public string ErdA1 { get; set; }

        //[Column("erd_a2")]
        [StringLength(256)]
        [Display(Name = "帳號")]
        public string ErdA2 { get; set; }

        //[Column("erd_a3")]
        [StringLength(256)]
        [Display(Name = "分行別")]
        public string ErdA3 { get; set; }

        //[Column("erd_a4")]
        [StringLength(256)]
        [Display(Name = "要項檢核結果")]
        public string ErdA4 { get; set; }

        //[Column("erd_a5")]
        //[Display(Name = "紮計序號")]
        // 201511111430015
        [Display(Name = "提回日期")]
        [StringLength(256)]
        public string ErdA5 { get; set; }

        //[Column("erd_a6")]
        [StringLength(256)]
        public string ErdA6 { get; set; }

        //[Column("erd_a7")]
        [StringLength(256)]
        public string ErdA7 { get; set; }

        //[Column("erd_a8")]
        [StringLength(256)]
        [Display(Name = "票據補正理由")]
        public string ErdA8 { get; set; }

        //[Column("erd_a9")]
        // 0A0A0007 for dispatch to determine next node, the qualifier
        [StringLength(256)]
        [Display(Name = "票據處理狀態")]
        public string ErdA9 { get; set; }

        //[Column("erd_a10")]
        [StringLength(256)]
        [Display(Name = "退票理由單號")]
        public string ErdA10 { get; set; }

        //[Column("erd_n1", TypeName = "decimal(15, 0)")]
        [Display(Name = "金額")]
        public decimal? ErdN1 { get; set; }

        //[Column("erd_n2", TypeName = "decimal(15, 0)")]
        public decimal? ErdN2 { get; set; }
        //[Column("erd_n3", TypeName = "decimal(15, 0)")]
        [Display(Name = "票據種類")]
        public decimal? ErdN3 { get; set; }

        //[Column("erd_n4", TypeName = "decimal(15, 0)")]
        public decimal? ErdN4 { get; set; }

        //[Column("erd_n5", TypeName = "decimal(15, 0)")]
        //0:已兌付票據 1:分行待處理 2:已退票票據 3:場外退票票據 4:強制退票 5:補場外退票票據 6: 已撤票票據

        public decimal? ErdN5 { get; set; }

        //[Column("erd_n6", TypeName = "decimal(15, 0)")]
        public decimal? ErdN6 { get; set; }

        //[Column("erd_n7", TypeName = "decimal(15, 0)")]
        // 1 (a.ErdN7 / 10000 == 1)  :重提付訖票據 or
        public decimal? ErdN7 { get; set; }

        //[Column("erd_n8", TypeName = "decimal(15, 0)")]
        [Display(Name = "退票理由代號")]
        public decimal? ErdN8 { get; set; }

        //[Column("erd_n9", TypeName = "decimal(15, 0)")]
        public decimal? ErdN9 { get; set; }

        //[Column("erd_n10", TypeName = "decimal(15, 0)")]
        // 11:自動核印通過 !=11 ErdA11!=null ""   ErdA12!=null ""  印鑑要項異常
        [Display(Name = "核印結果")]
        public decimal? ErdN10 { get; set; }

        //[Column("erd_a11")]
        // 核印 contains UserID
        [StringLength(256)]
        [Display(Name = "核印人員")]
        public string ErdA11 { get; set; }

        //[Column("erd_a12")]
        //要項審查 contains UserID
        [StringLength(256)]
        [Display(Name = "要項審核人員")]
        public string ErdA12 { get; set; }

        //[Column("erd_a13")]
        [StringLength(256)]
        [Display(Name = "核可人員")]
        public string ErdA13 { get; set; }

        //[Column("erd_a14")]
        [StringLength(256)]
        public string ErdA14 { get; set; }

        //[Column("erd_a15")]
        [StringLength(256)]
        public string ErdA15 { get; set; }

        //[Column("erd_a16")]
        [StringLength(256)]
        public string ErdA16 { get; set; }

        //[Column("erd_a17")]
        [StringLength(256)]
        public string ErdA17 { get; set; }

        //[Column("erd_a18")]
        [StringLength(256)]
        [Display(Name = "票據註記")]
        public string ErdA18 { get; set; }

        //[Column("erd_a19")]
        [StringLength(256)]
        public string ErdA19 { get; set; }

        //[Column("erd_a20")]
        [StringLength(256)]
        public string ErdA20 { get; set; }

        //[Column("erd_n11", TypeName = "decimal(15, 0)")]
        public decimal? ErdN11 { get; set; }

        //[Column("erd_n12", TypeName = "decimal(15, 0)")]
        public decimal? ErdN12 { get; set; }

        //[Column("erd_n13", TypeName = "decimal(15, 0)")]
        public decimal? ErdN13 { get; set; }

        //[Column("erd_n14", TypeName = "decimal(15, 0)")]
        public decimal? ErdN14 { get; set; }

        //[Column("erd_n15", TypeName = "decimal(15, 0)")]
        public decimal? ErdN15 { get; set; }

        //[Column("erd_n16", TypeName = "decimal(15, 0)")]
        public decimal? ErdN16 { get; set; }

        //[Column("erd_n17", TypeName = "decimal(15, 0)")]
        public decimal? ErdN17 { get; set; }

        //[Column("erd_n18", TypeName = "decimal(15, 0)")]
        public decimal? ErdN18 { get; set; }

        //[Column("erd_n19", TypeName = "decimal(15, 0)")]
        public decimal? ErdN19 { get; set; }

        //[Column("erd_n20", TypeName = "decimal(15, 0)")]
        public decimal? ErdN20 { get; set; }

        //[Column("erd_urlFront")]
        [StringLength(256)]
        public string? UrlFront { get; set; }

        //[Column("erd_urlBack")]
        [StringLength(256)]
        public string? UrlBack { get; set; }
    }

    public class ErdUpdateDTO : ErdCreateDTO
    {
        public int Id { get; set; }
    }

    public class ErdDTO : ErdUpdateDTO
    {
        // Add additional properties here if you want to expose audit fields in the response in the future
    }

    public class ErdDTOSummary
    {
        [StringLength(256)]
        [Display(Name = "分行別")]
        public string ErdA3 { get; set; }

        [StringLength(256)]
        [Display(Name = "帳號")]
        public string ErdA2 { get; set; }

        [StringLength(256)]
        [Display(Name = "票號"), MaxLength(7)]
        public string ErdA1 { get; set; }

        [Display(Name = "金額")]
        public decimal? ErdN1 { get; set; }

        // 201511111430015
        [Display(Name = "提回日期")]
        [StringLength(256)]
        public string ErdA5 { get; set; }

        [StringLength(256)]
        [Display(Name = "核印人員")]
        public string ErdA11 { get; set; }

        [StringLength(256)]
        [Display(Name = "要項審核人員")]
        public string ErdA12 { get; set; }

        [StringLength(256)]
        [Display(Name = "核可人員")]
        public string ErdA13 { get; set; }

        [Display(Name = "退票理由代號")]
        public decimal? ErdN8 { get; set; }

        [Display(Name = "票據種類")]
        public decimal? ErdN3 { get; set; }

        [StringLength(50)]
        [Display(Name = "最後資料異動⼈員")]
        public string ErdUser { get; set; }

        [StringLength(256)]
        [Display(Name = "票據註記")]
        public string ErdA18 { get; set; }
        [Display(Name = "票據種類")]
        public decimal? ErdN5 { get; set; }

        [Display(Name = "票據正面URL")]
        [StringLength(256)]
        public string? UrlFront { get; set; }

        //[Column("erd_urlBack")]
        [Display(Name = "票據反面URL")]
        [StringLength(256)]
        public string? UrlBack { get; set; }

    }
}
