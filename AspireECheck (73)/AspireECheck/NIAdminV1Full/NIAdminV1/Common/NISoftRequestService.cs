using NIAdminV1.Common.Spire.pdf;
using NIAdminV1.Identity;
using NIAdminV1.InputModels;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using NIAdminV1.SignModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using StackExchange.Redis;
using System.Drawing;
using System.Security.Cryptography;

namespace NIAdminV1.Common
{
    public interface INISoftRequestService
    {
        public Task<ActionResult<IEnumerable<NISoftRequest>>> GetNISoftRequest();
        public Task<ActionResult<NISoftRequest?>> GetNISoftRequest(long id);

        public Task<ActionResult<IEnumerable<NISoftRequest>>> GetPendingNISoftRequest(string username);
		
        public Task<ActionResult<NISoftRequest>> GetNISoftRequestByApplicantCode(string applicantCode);
        //-----
        public Task<bool> PutNISoftRequest(long id, [FromBody] NISoftRequest bNISoftRequest);
        public Task<bool> PostNISoftRequest([FromBody] NISoftRequest bNISoftRequest);
        public Task<bool> DeleteNISoftRequest(long id);
        //----------
        public FileContentResult CheckoutNISoftRequestPDFFile(long id);
        public FileContentResult CheckoutNISoftRequestPDFSubmit([FromBody] SubmitButtonDTO submitButtonDTO);
        //----------
        public Task<DataForSign?> DataForSignNISoftRequest(long id);
    }

    public class NISoftRequestService: INISoftRequestService
    {
        #region initial
        private readonly Identity_DbContext _context;
        //private readonly IConfiguration _config;
        private readonly IYTBConfig _config; //20231228_博士
        //----------
        //private readonly IRedisHelper _Redis;
        //----------
        private readonly IAccountService _accountService;
        private readonly ISpireService _SpireService;
        //----------
        //public NISoftRequestController(Identity_DbContext context, IConfiguration config)
        //public NISoftRequestService(Identity_DbContext context, IYTBConfig config, IAccountService accountService, IRedisHelper redis, ISpireService SpireService) //20241012_博士
        public NISoftRequestService(Identity_DbContext context, IYTBConfig config, IAccountService accountService, ISpireService SpireService) //20241129_David
        {
            _context = context;
            _config = config;
            //----------
            //_Redis = redis; //20241129_David
            //----------
            _accountService = accountService;
            _SpireService = SpireService;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        // GET: api/NISoftRequest
        public async Task<ActionResult<IEnumerable<NISoftRequest>>> GetNISoftRequest()
        {
			//var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).AsNoTracking().OrderBy(e => e.Id).ToListAsync();
			//var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20250103_David
			var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).AsNoTracking().OrderBy(e => e.Id).ToListAsync(); //20250121_David


            /*
            foreach (var one in list)
            {
                var strOne = JsonConvert.SerializeObject(one);


                _Redis.HashSet("NISoftRequest", one.Id.ToString(), strOne);
            }
             */


            return list;
        }
        public async Task<ActionResult<NISoftRequest?>> GetNISoftRequest(long id)
        {
            //var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).AsNoTracking().FirstAsync(m => m.Id == id);
            //var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).AsNoTracking().FirstAsync(m => m.Id == id); //20250103_David
            var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).AsNoTracking().FirstAsync(m => m.Id == id); //20250121_David


            return list;
        }

        public async Task<ActionResult<IEnumerable<NISoftRequest>>> GetPendingNISoftRequest(string username)
        {
            string str = await _accountService.GetUserClaim(username, "NIApprove");


            if (str == "")
            {
                List<NISoftRequest> none = new();


                return none;
            }
            else
            {
                List<NISoftRequest> re = new();


                try
                {
                    //re = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Where(e => ((!e.Status.StartsWith("Normal")) && (!e.Status.StartsWith("Reject")))).AsNoTracking().ToListAsync();
                    //re = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).Where(e => ((!e.Status.StartsWith("Normal")) && (!e.Status.StartsWith("Reject")))).AsNoTracking().ToListAsync(); //20250103_David
                    re = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).Where(e => ((!e.Status.StartsWith("Normal")) && (!e.Status.StartsWith("Reject")))).AsNoTracking().ToListAsync(); //20250121_David
                }
                catch (Exception e)
                {
                    //Code Enter Here
                }


                return re;
            }
        }
		
        public async Task<ActionResult<NISoftRequest>> GetNISoftRequestByApplicantCode(string applicantCode)
        {
            //var one = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).FirstAsync(e => e.ApplicantCode == applicantCode);
            //var one = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).FirstAsync(e => e.ApplicantCode == applicantCode); //20250103_David
            var one = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).FirstAsync(e => e.ApplicantCode == applicantCode); //20250121_David


            return one;
        }
        //----------//----------//----------//
        public async Task<bool> PutNISoftRequest(long id, [FromBody] NISoftRequest bNISoftRequest)
        {
            if (id != bNISoftRequest.Id)
               return false;
            else
            {
                try
                {
                    //var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).First(e => e.Id == id);
                    //var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).First(e => e.Id == id); //20250103_David
                    var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).First(e => e.Id == id); //20250121_David


                    if (bNISoftRequestDB != null) //20240925_David
                    {
                        var flagDB = false; //20240925_David


                        //- Detail -
                        if ((bNISoftRequestDB.NISoftRequestProperties != null) && (bNISoftRequestDB.NISoftRequestProperties.Count > 0))
                        {
                            if ((bNISoftRequest.NISoftRequestProperties == null) || (bNISoftRequest.NISoftRequestProperties.Count == 0))
                            {
                                foreach (var itemDB in bNISoftRequestDB.NISoftRequestProperties)
                                    _context.NISoftRequestProperties.Remove(itemDB);
                                //----------//----------//----------//----------//----------//
                                if (!flagDB)
                                    flagDB = true;
                            }
                            else
                            {
                                foreach (var itemDB in bNISoftRequestDB.NISoftRequestProperties)
                                {
                                    var flag = false;


                                    foreach (var item in bNISoftRequest.NISoftRequestProperties)
                                    {
                                        if (item.Id != 0)
                                        {
                                            if (itemDB.Id == item.Id)
                                            {
                                                flag = true;

                                                break;
                                            }
                                        }
                                    }

                                    if (!flag)
                                    {
                                        _context.NISoftRequestProperties.Remove(itemDB);
                                        //----------//----------//----------//----------//----------//
                                        if (!flagDB)
                                            flagDB = true;
                                    }
                                }
                            }
                        }
                        if ((bNISoftRequestDB.NISoftRequestExLogs != null) && (bNISoftRequestDB.NISoftRequestExLogs.Count > 0)) //20250121_David
                        {
                            if ((bNISoftRequest.NISoftRequestExLogs == null) || (bNISoftRequest.NISoftRequestExLogs.Count == 0))
                            {
                                foreach (var itemDB2 in bNISoftRequestDB.NISoftRequestExLogs)
                                    _context.NISoftRequestExLogs.Remove(itemDB2);
                                //----------//----------//----------//----------//----------//
                                if (!flagDB)
                                    flagDB = true;
                            }
                            else
                            {
                                foreach (var itemDB2 in bNISoftRequestDB.NISoftRequestExLogs)
                                {
                                    var flag = false;


                                    foreach (var item2 in bNISoftRequest.NISoftRequestExLogs)
                                    {
                                        if (item2.Id != 0)
                                        {
                                            if (itemDB2.Id == item2.Id)
                                            {
                                                flag = true;

                                                break;
                                            }
                                        }
                                    }

                                    if (!flag)
                                    {
                                        _context.NISoftRequestExLogs.Remove(itemDB2);
                                        //----------//----------//----------//----------//----------//
                                        if (!flagDB)
                                            flagDB = true;
                                    }
                                }
                            }
                        }

                        if ((bNISoftRequest.NISoftRequestProperties != null) && (bNISoftRequest.NISoftRequestProperties.Count > 0))
                        {
                            foreach (var item in bNISoftRequest.NISoftRequestProperties)
                            {
                                if (item.Id == 0)
                                {
                                    bNISoftRequestDB.NISoftRequestProperties.Add(new NISoftRequestProperty()
                                        {
											Tag = item.Tag,
											Value = item.Value,
											//----------
											CreateDateTime = item.CreateDateTime,
											CreateUserID = item.CreateUserID, //20240925_David
											//ModifyDateTime = DateTimeOffset.Now,
											ModifyDateTime = item.ModifyDateTime, //20240925_David
											ModifyUserID = item.ModifyUserID //20240925_David
                                        }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        if ((bNISoftRequest.NISoftRequestExLogs != null) && (bNISoftRequest.NISoftRequestExLogs.Count > 0)) //20250121_David
                        {
                            foreach (var item2 in bNISoftRequest.NISoftRequestExLogs)
                            {
                                if (item2.Id == 0)
                                {
                                    bNISoftRequestDB.NISoftRequestExLogs.Add(new NISoftRequestExLog()
                                        {
                                            ExStep = item2.ExStep,
                                            ExerCode = item2.ExerCode,
                                            ExerName = item2.ExerName,
                                            Status = item2.Status,
                                            ExContent = item2.ExContent,
                                            ExRemark = item2.ExRemark,
                                            ExDateTime = item2.ExDateTime
                                    }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        if ((bNISoftRequest.NISoftRequestApproveLogs != null) && (bNISoftRequest.NISoftRequestApproveLogs.Count > 0)) //20250103_David
                        {
                            foreach (var item3 in bNISoftRequest.NISoftRequestApproveLogs)
                            {
                                if (item3.Id == 0)
                                {
                                    bNISoftRequestDB.NISoftRequestApproveLogs.Add(new NISoftRequestApproveLog()
                                        {
                                            ApproveStep = item3.ApproveStep,
                                            ApproverCode = item3.ApproverCode,
                                            ApproverName = item3.ApproverName,
                                            Status = item3.Status,
                                            ApproveContent = item3.ApproveContent,
                                            ApproveDateTime = item3.ApproveDateTime
                                        }
                                    );
                                    //----------//----------//----------//----------//----------//
                                    if (!flagDB)
                                        flagDB = true;
                                }
                            }
                        }
                        //- Master -
                        if (bNISoftRequestDB.CreateDateTime != bNISoftRequest.CreateDateTime)
                        {
                            bNISoftRequestDB.CreateDateTime = bNISoftRequest.CreateDateTime;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bNISoftRequestDB.TargetSoftware != bNISoftRequest.TargetSoftware)
                        {
                            bNISoftRequestDB.TargetSoftware = bNISoftRequest.TargetSoftware;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.TargetDescription != bNISoftRequest.TargetDescription)
                        {
                            bNISoftRequestDB.TargetDescription = bNISoftRequest.TargetDescription;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.ToDo != bNISoftRequest.ToDo)
                        {
                            bNISoftRequestDB.ToDo = bNISoftRequest.ToDo;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        if (bNISoftRequestDB.Status != bNISoftRequest.Status)
                        {
                            bNISoftRequestDB.Status = bNISoftRequest.Status;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.AgentCode != bNISoftRequest.AgentCode)
                        {
                            bNISoftRequestDB.AgentCode = bNISoftRequest.AgentCode;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.AssognedTo != bNISoftRequest.AssognedTo)
                        {
                            bNISoftRequestDB.AssognedTo = bNISoftRequest.AssognedTo;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.ApprovalDateTime != bNISoftRequest.ApprovalDateTime)
                        {
                            bNISoftRequestDB.ApprovalDateTime = bNISoftRequest.ApprovalDateTime;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.FinishDateTime != bNISoftRequest.FinishDateTime)
                        {
                            bNISoftRequestDB.FinishDateTime = bNISoftRequest.FinishDateTime;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        //----------
                        bNISoftRequestDB.MDateTime = bNISoftRequest.MDateTime; //20240925_David
                        bNISoftRequestDB.MUserID = bNISoftRequest.MUserID; //20240925_David
                        if (bNISoftRequestDB.FormFileName != bNISoftRequest.FormFileName)
                        {
                            bNISoftRequestDB.FormFileName = bNISoftRequest.FormFileName;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }
                        if (bNISoftRequestDB.FormFileContent != bNISoftRequest.FormFileContent)
                        {
                            bNISoftRequestDB.FormFileContent = bNISoftRequest.FormFileContent;
                            //----------//----------//----------//----------//----------//
                            if (!flagDB)
                                flagDB = true;
                        }

                        if (flagDB)
                        {
                            _context.Entry(bNISoftRequestDB).State = EntityState.Modified;

                            //_context.NISoftRequests.Update(bNISoftRequestDB);
                            //----------//----------//----------//----------//
                            await _context.SaveChangesAsync();
                        }
					}
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NISoftRequestExists(id))
                        return false;
                    else
                        throw;
                }
				
				
                return true;
            }
        }
        // POST: api/NISoftRequest
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        public async Task<bool> PostNISoftRequest([FromBody] NISoftRequest bNISoftRequest)
        {
            if (_context.NISoftRequests == null)
               return false;
            else
            {
                try
                {
                    _context.NISoftRequests.Add(bNISoftRequest);

                    await _context.SaveChangesAsync();


                    return true;
                }
                catch (DbUpdateConcurrencyException)
                {
                    //Code Enter Here
                }
                catch (Exception ex)
                {
                    //Code Enter Here
                }


                return true;
            }
        }
        // DELETE: api/NISoftRequest/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        public async Task<bool> DeleteNISoftRequest(long id)
        {
            if (_context.NISoftRequests == null)
                return false;
            else
            {
                //var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).First(e => e.Id == id);
                //var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).First(e => e.Id == id); //20250103_David
                var bNISoftRequestDB = _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).First(e => e.Id == id); //20250121_David


                if (bNISoftRequestDB == null)
                    return false;
                else
                {
                    //- Detail -
                    //Code Enter ere
                    //----------
                    //- Master -
                    _context.NISoftRequests.Remove(bNISoftRequestDB);
                    
                    await _context.SaveChangesAsync();

                  
                    return true;
                }
            }
        }
        //----------//----------//----------//----------//
        public FileContentResult CheckoutNISoftRequestPDFFile(long id)
        {
            if (id <= 0)
            {
                var one = _context.NISoftRequests.MaxAsync(x => x.Id).Result;


                id = one;
            }
            //----------//----------//----------//----------//----------//
            var bNISoftRequest = _context.NISoftRequests.Find(id); //20231228_博士
            //-----
            byte[] bytesPDF = bNISoftRequest.FormFileContent;
            //----------
            var mimeType = "application/pdf";


            return new FileContentResult(bytesPDF, mimeType)
            {
                FileDownloadName = bNISoftRequest.FormFileName
            };
        }
        public FileContentResult CheckoutNISoftRequestPDFSubmit([FromBody]SubmitButtonDTO submitButtonDTO)
        {
            BCPLogbyte blog = new BCPLogbyte();
            //-----
            var outLog = blog.SerizeOut();


            if (submitButtonDTO.id == 0)
            {
                var one = _context.NISoftRequests.MaxAsync(x => x.Id).Result;


                submitButtonDTO.id = one;
            }
            else if (submitButtonDTO.id == -1)
            {
                var one = _context.NISoftRequests.MaxAsync(x => x.Id).Result;


                submitButtonDTO.id = one;
                submitButtonDTO.PageIndex = 0;
                submitButtonDTO.rectangle = new RectangleF()
                {
                    Y = -1.0F,
                };
            }
            else if (submitButtonDTO.id == -2)
            {
                var one = _context.NISoftRequests.MaxAsync(x => x.Id).Result;


                submitButtonDTO.id = one;
                submitButtonDTO.PageIndex = -1;
                //submitButtonDTO.rectangle = new RectangleF();
                submitButtonDTO.rectangle = new RectangleF()
                {
                    Y = -2.0F,
                };
            }
            //----------//----------//----------//----------//----------//
            var bNISoftRequest = _context.NISoftRequests.Find(submitButtonDTO.id);
            //-----
            byte[] bytesPDF = bNISoftRequest.FormFileContent;


            bytesPDF = SpirePDFHelper.AddSubmitButton(bytesPDF, submitButtonDTO.PageIndex, submitButtonDTO.rectangle, submitButtonDTO.strURL);
            //----------//----------//----------//----------//
            RectangleF rectangle = new RectangleF();


            rectangle.Y = 200;
            rectangle.Height = 300;
            rectangle.Width = 300;
            rectangle.X = 0;

            bytesPDF = SpirePDFHelper.CollapseRect(bytesPDF, 0, rectangle);
            //----------//----------//----------//----------//
            var mimeType = "application/pdf";


            return new FileContentResult(bytesPDF, mimeType)
            {
                FileDownloadName = bNISoftRequest.FormFileName //20231117_國棟
            };
        }
        //----------//----------//----------//----------//
        public async Task<DataForSign?> DataForSignNISoftRequest(long id)
        {
			//var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Where(e => e.Id == id).ToListAsync();
			//var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestApproveLogs).Where(e => e.Id == id).ToListAsync(); //20250103_David
			var list = await _context.NISoftRequests.Include(e => e.NISoftRequestProperties).Include(e => e.NISoftRequestExLogs).Include(e => e.NISoftRequestApproveLogs).Where(e => e.Id == id).ToListAsync(); //20250121_David
			//----------
			List<byte[]> pdfFiles = new List<byte[]>();


			foreach (var one in list)
				pdfFiles.Add(one.FormFileContent);
			//----------//----------//----------//----------//----------//
			DataForSign? dd = _SpireService.GetPDFFormToSign(pdfFiles, "", "", "Vol1", 0, "shareID", 200, 200, 64, 48, true, "entry");
			
			
			return dd;
        }
        //----------//----------//----------//----------//
        private bool NISoftRequestExists(long id)
        {
            return (_context.NISoftRequests?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}
