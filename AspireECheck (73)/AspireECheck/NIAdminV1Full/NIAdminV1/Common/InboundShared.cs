using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.OutputModels;
using static NIAdminV1.Controllers.erdsController;
using System.Xml.Linq;
using NIAdminV1.Identity;
using System.IO.Compression;
using NIAdminV1.Identity.MegaModels;
using static System.Net.Mime.MediaTypeNames;
using System.Text;
using Humanizer;
namespace NIAdminV1.Common
{
    public interface IInboundShared
    {
        public Task<ActionResult<Erd>> CheckOut(string cn);
        public Task<ActionResult<oneCheckData>> CheckOutData(string cn);
        public Task<ActionResult<List<oneCheckData>>> CheckOutDataN(string cn, int nItems);
        public Task<ActionResult<List<Erd>>> CheckOutN(string cn, int nItems);
        public Task<IActionResult> CheckIn(Erd oneErd);
        public Task<ActionResult<Result_Model>> CheckInN(List<Erd> listErd);
        public Task<ActionResult<Erd?>> ReadErd(string ErdA1, string ErdA2);
    }

    public class InboundShared: IInboundShared
    {
        private readonly MegaContext _context;

        public InboundShared(MegaContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<ActionResult<Erd>> CheckOut(string cn)
        {
            if (string.IsNullOrWhiteSpace(cn))
            {
                return new BadRequestObjectResult("The 'cn' parameter cannot be null or empty.");
            }

            try
            {
                var ldapItem = await _context.Ldaps
                    .FirstOrDefaultAsync(e => e.Status == "00" && e.VmSdn.StartsWith(cn));

                if (ldapItem == null)
                {
                    return new NotFoundObjectResult($"No LDAP record found with status '00' and vm_sdn starting with '{cn}'.");
                }

                var erd = await _context.Erds
                    .FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                if (erd == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }

                ldapItem.Status = "10";
                _context.Entry(ldapItem).State = EntityState.Modified;

                await _context.SaveChangesAsync();

                return new OkObjectResult(erd);
            }
            catch (DbUpdateException dbEx)
            {
                return new ObjectResult($"Database update failed: {dbEx.InnerException?.Message ?? dbEx.Message}")
                {
                    StatusCode = 500
                };
            }
            catch (Exception ex)
            {
                return new ObjectResult($"An unexpected error occurred: {ex.Message}")
                {
                    StatusCode = 500
                };
            }
        }
        public async Task<ActionResult<oneCheckData>> CheckOutData(string cn)
        {
            if (string.IsNullOrWhiteSpace(cn))
            {
                return new BadRequestObjectResult("The 'cn' parameter cannot be null or empty.");
            }

            try
            {
                var ldapItem = await _context.Ldaps
                    .FirstOrDefaultAsync(e => e.Status == "00" && e.VmSdn.StartsWith(cn));

                if (ldapItem == null)
                {
                    return new NotFoundObjectResult($"No LDAP record found with status '00' and vm_sdn starting with '{cn}'.");
                }

                var erd = await _context.Erds
                    .FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                if (erd == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }

                ldapItem.Status = "10";
                _context.Entry(ldapItem).State = EntityState.Modified;

                await _context.SaveChangesAsync();

                if (await UpdateErdCheckUrl(erd.ErdDn))
                {
                    var one = new oneCheckData
                    {
                        oneErd = erd
                    };

                    var prop = await _context.Props
                        .FirstOrDefaultAsync(e => e.Nitypename == "checkImageAddr");

                    string prefix = prop?.Nitypevalue ?? string.Empty;

                    one.urlFullFront = $"{prefix}\\{erd.UrlFront}";
                    one.urlFullBack = $"{prefix}\\{erd.UrlBack}";

                    return new OkObjectResult(one);
                }

                return new NotFoundObjectResult("Failed to update ERD check URL.");
            }
            catch (DbUpdateException dbEx)
            {
                return new ObjectResult($"Database update failed: {dbEx.InnerException?.Message ?? dbEx.Message}")
                {
                    StatusCode = 500
                };
            }
            catch (Exception ex)
            {
                return new ObjectResult($"An unexpected error occurred: {ex.Message}")
                {
                    StatusCode = 500
                };
            }
        }
        public async Task<ActionResult<List<oneCheckData>>> CheckOutDataN(string cn, int nItems)
        {
            List<oneCheckData> lData = new List<oneCheckData>();
            try
            {
                var ldapItems = await _context.Ldaps.Where(e => e.Status == "00" && e.VmSdn.StartsWith(cn)).ToListAsync();

                if (ldapItems == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn."); ;
                }
                long nCount = 0;
                foreach (var ldapItem in ldapItems)
                {
                    if (nCount >= nItems) break;
                    var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                    if (erd == null)
                    {
                        continue;
                    }

                    ldapItem.Status = "10";
                    _context.Entry(ldapItem).State = EntityState.Modified;

                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        return null;
                    }

                    if (await UpdateErdCheckUrl(erd.ErdDn) == true)
                    {
                        oneCheckData one = new();
                        one.oneErd = erd;

                        var pp = await _context.Props.FirstOrDefaultAsync(e => e.Nitypename == "checkImageAddr");
                        string prefix = pp?.Nitypevalue;
                        one.urlFullFront = prefix + "\\" + erd.UrlFront;
                        one.urlFullBack = prefix + "\\" + erd.UrlBack;
                        lData.Add(one);
                    }
                    nCount++;
                }
            }
            catch (Exception ex)
            {
                return null;
            }
            return lData;
        }
        public async Task<ActionResult<List<Erd>>> CheckOutN(string cn, int nItems)
        {
            List<Erd> result = new();
            try
            {
                var ldapItems = await _context.Ldaps.Where(e => e.Status == "00" && e.VmSdn.StartsWith(cn)).ToListAsync();

                if (ldapItems == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn ");
                }
                long nCount = 0;
                foreach (var ldapItem in ldapItems)
                {
                    if (nCount >= nItems) break;
                    var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                    if (erd == null)
                    {
                        return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                    }

                    ldapItem.Status = "10";
                    _context.Entry(ldapItem).State = EntityState.Modified;

                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                    }

                    result.Add(erd);
                    nCount++;
                }
            }
            catch (Exception ex)
            {
                return result;
            }
            return result;
        }
        public async Task<IActionResult> CheckIn(Erd oneErd)
        {
            try
            {
                var ldapItem = await _context.Ldaps.FirstOrDefaultAsync(e => e.Status == "10" && e.ErdDn == oneErd.ErdDn);

                if (ldapItem == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }
                var ldapItem0 = ldapItem;
                var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                if (erd == null)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }

                ldapItem.Status = "00";
                _context.Entry(ldapItem).State = EntityState.Modified;
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }

                oneErd.Id = erd.Id;

                UseEBag.DuckCopyShallow(erd, oneErd);
                _context.Entry(oneErd).State = EntityState.Modified;
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _context.Entry(ldapItem0).State = EntityState.Modified;
                    await _context.SaveChangesAsync();
                    return new NotFoundObjectResult($"No ERD record found for erd_dn '{ldapItem.ErdDn}'.");
                }

                return new OkObjectResult("Check-in successful.");
            }
            catch (Exception ex)
            {
                return new NotFoundObjectResult($"No ERD record found for erd_dn ");
            }
        }
        public async Task<ActionResult<Result_Model>> CheckInN(List<Erd> listErd)
        {
            Result_Model result = new Result_Model();
            try
            {
                string strMissing = "";
                foreach (Erd oneErd in listErd)
                {
                    var ldapItem = await _context.Ldaps.FirstOrDefaultAsync(e => e.Status == "10" && e.ErdDn == oneErd.ErdDn);

                    if (ldapItem == null)
                    {
                        strMissing += oneErd.ErdDn += "; ";
                        continue;
                    }
                    var ldapItem0 = ldapItem;

                    var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                    if (erd == null)
                    {
                        strMissing += oneErd.ErdDn += "; ";
                        continue;
                    }

                    ldapItem.Status = "00";
                    _context.Entry(ldapItem).State = EntityState.Modified;
                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        strMissing += oneErd.ErdDn += "; ";
                        continue;
                    }

                    oneErd.Id = erd.Id;

                    UseEBag.DuckCopyShallow(erd, oneErd);
                    _context.Entry(oneErd).State = EntityState.Modified;
                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        _context.Entry(ldapItem0).State = EntityState.Modified;
                        await _context.SaveChangesAsync();
                        strMissing += oneErd.ErdDn += "; ";
                        continue;
                    }
                }

                if (strMissing == "") { result.errorCode = "0"; result.message = "ok"; }
                else
                {
                    var lll = strMissing.Split(";");
                    if (lll.Count() == listErd.Count)
                    {
                        result.errorCode = "1"; result.message = "all lost";
                    }
                    else
                    {
                        result.errorCode = "0";
                        result.message = $"{lll.Count()}/{listErd.Count} lost= " + strMissing;
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "system error";
                return result;
            }
        }
        public async Task<ActionResult<Erd?>> ReadErd(string ErdA1, string ErdA2)
        {
            try
            {
                var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdA1 == ErdA1 && e.ErdA2 == ErdA2);

                if (String.IsNullOrEmpty(erd.UrlFront) || String.IsNullOrEmpty(erd.UrlBack))
                {
                    string relativePathTarget = "META-INF\\folder_property.xml";
                    var lobj = await _context.PgLargeobjects.FirstOrDefaultAsync(e => e.Loid == erd.ErdFile);
                    if (lobj != null)
                    {
                        var zipBytes = lobj.Data;  // this is radix 64 data

                        // need to convert to binary data
                        //var zipBytes = Encoding.UTF8.GetBytes(lobj.Data);

                        // Step 1: Convert byte array to Base64 string
                        //string base64String = System.Text.Encoding.UTF8.GetString(zipBytes);
                        //// Step 2: Convert Base64 string to binary byte array
                        //byte[] bytes = Convert.FromBase64String(base64String);

                        string strXML = GetZipTarget(zipBytes, relativePathTarget);

                        if (String.IsNullOrEmpty(strXML)) return erd;

                        XDocument xmlDoc = new(); //= XDocument.Load(strXML);

                        if (string.IsNullOrWhiteSpace(strXML))
                        {
                            return erd;
                            Console.WriteLine("XML is empty or null.");
                        }
                        else
                        {
                            try
                            {
                                xmlDoc = XDocument.Parse(strXML);
                                Console.WriteLine("XML parsed successfully.");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Error parsing XML: " + ex.Message);
                            }
                        }


                        // Query to find all T_LinkObject elements
                        var linkObjects = xmlDoc.Descendants("T_LinkObject")
                                                .Select(x => x.Value);
                        if (linkObjects.Count() == 2)
                            foreach (var linkObject in linkObjects)
                            {
                                if (linkObject.Contains("F.")) erd.UrlFront = linkObject; else erd.UrlBack = linkObject;
                            }

                        _context.Entry(erd).State = EntityState.Modified;
                        try
                        {
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception ex)
                        {
                            return new ObjectResult($"An unexpected error occurred: {ex.Message}")
                            {
                                StatusCode = 500
                            };
                        }
                    }
                }


                var prop = await _context.Props
                       .FirstOrDefaultAsync(e => e.Nitypename == "checkImageAddr");

                string prefix = prop?.Nitypevalue ?? string.Empty;

                erd.UrlFront = erd.UrlFront.Replace("\\", "/");
                erd.UrlBack = erd.UrlBack.Replace("\\", "/");
                erd.UrlFront = prefix  + erd.UrlFront;
                erd.UrlBack = prefix  + erd.UrlBack;
                //erd.UrlFront = erd.UrlFront.Replace("\\", "/");
                //erd.UrlBack = erd.UrlBack.Replace("\\", "/");
                //erd.UrlFront = erd.UrlFront.Replace("//", "/");
                //erd.UrlBack = erd.UrlBack.Replace("//", "/");
                return erd;
            }
            catch (Exception ex)
            {
                return new ObjectResult($"An unexpected error occurred: {ex.Message}")
                {
                    StatusCode = 500
                };
            }
         
        }

        private async Task<bool> UpdateErdCheckUrl(string cn)
        {
            string relativePathTarget = "META-INF\\folder_property.xml";
            try
            {
                var ldapItem = await _context.Ldaps.FirstOrDefaultAsync(e => e.Status == "00" && e.VmDn.StartsWith(cn));

                if (ldapItem == null)
                {
                    return false;
                }

                var erd = await _context.Erds.FirstOrDefaultAsync(e => e.ErdDn == ldapItem.ErdDn);

                if (erd == null)
                {
                    return false;
                }
                var lobj = await _context.PgLargeobjects.FirstOrDefaultAsync(e => e.Loid == erd.ErdFile);
                if (lobj != null)
                {
                    var zipBytes = lobj.Data;
                    //var zipBytes = Encoding.UTF8.GetBytes(lobj.Data);
                    // Step 1: Convert byte array to Base64 string
                    //string base64String = System.Text.Encoding.UTF8.GetString(zipBytes);
                    //// Step 2: Convert Base64 string to binary byte array
                    //byte[] bytes = Convert.FromBase64String(base64String);
                    string strXML = GetZipTarget(zipBytes, relativePathTarget);

                    XDocument xmlDoc = XDocument.Parse(strXML);

                    // Query to find all T_LinkObject elements
                    var linkObjects = xmlDoc.Descendants("T_LinkObject")
                                            .Select(x => x.Value);
                    if (linkObjects.Count() == 2)
                        foreach (var linkObject in linkObjects)
                        {
                            if (linkObject.Contains("F.")) erd.UrlFront = linkObject; else erd.UrlBack = linkObject;
                        }

                    //erd.UrlFront = $"{prefix}/{erd.UrlFront}";
                    //erd.UrlBack = $"{prefix}/{erd.UrlBack}";

                    //erd.UrlFront = erd.UrlFront.Replace("\\", "/");
                    //erd.UrlBack = erd.UrlBack.Replace("\\", "/");
                    //erd.UrlFront = erd.UrlFront.Replace("//", "/");
                    //erd.UrlBack = erd.UrlBack.Replace("//", "/");

                    _context.Entry(erd).State = EntityState.Modified;
                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {

                        return false;
                    }
                }
            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }
        //private string GetZipTarget(byte[] zipBytes, string relativePathTarget)
        private string GetZipTarget(byte[] zipBytes, string relativePathTarget)
        {
            // Normalize the path: replace backslashes with forward slashes
            string normalizedTarget = relativePathTarget.Replace('\\', '/');

            using (var memoryStream = new MemoryStream(zipBytes))
            using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read))
            {
                List<string> listEntry = new List<string>();
                foreach (var oneEntry in zipArchive.Entries)
                {
                    listEntry.Add(oneEntry.FullName);
                    Console.WriteLine(oneEntry.FullName);  // Shows the full path inside ZIP
                }

                //META-INF / folder_property.xml

                // Try to find the entry case-insensitively and normalized
                var entry = zipArchive.Entries
                    .FirstOrDefault(e => string.Equals(e.FullName, normalizedTarget, StringComparison.OrdinalIgnoreCase));

                if (entry != null)
                {
                    using (var entryStream = entry.Open())
                    using (var streamReader = new StreamReader(entryStream))
                    {
                        return streamReader.ReadToEnd();
                    }
                }
                else
                {
                    // Optional: debug all file names in the zip
                    Console.WriteLine("Entries in ZIP:");
                    foreach (var e in zipArchive.Entries)
                    {
                        Console.WriteLine($"- {e.FullName}");
                    }

                    return null;
                }
            }
        }

        private byte[] GetZipTargetAsBinary(byte[] zipBytes, string relativePathTarget)
        {
            // Read the ZIP file as a byte array
            //byte[] zipBytes = File.ReadAllBytes(zipFilePath);

            // File name to extract (relative path inside the ZIP)
            string targetFileName = relativePathTarget;

            // Unzip the byte array
            using (var memoryStream = new MemoryStream(zipBytes))
            using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read))
            {
                // Find the entry by its name
                var entry = zipArchive.GetEntry(targetFileName);

                if (entry != null)
                {
                    Console.WriteLine($"Extracting: {entry.FullName}");

                    // Extract the file content as binary
                    using (var entryStream = entry.Open())
                    using (var memoryStreamOutput = new MemoryStream())
                    {
                        entryStream.CopyTo(memoryStreamOutput);
                        return memoryStreamOutput.ToArray(); // Return the binary content as a byte array
                    }
                }
                else
                {
                    Console.WriteLine($"File '{targetFileName}' not found in the ZIP archive.");
                    return null; // Return null if the file is not found
                }
            }
        }
    }



}
