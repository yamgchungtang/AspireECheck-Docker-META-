using Microsoft.AspNetCore.Mvc;
using NIAdminV1.Common.Spire.pdf;
using NIAdminV1.Identity;
using NIAdminV1.OutputModels;
using NIAdminV1.SignModels;
using System.Text;
using System.Text.RegularExpressions;

namespace NIAdminV1.Common
{
    public interface INIPDFHelper
    {
        public Result_Model PDFFormStoreAddByteArray(byte[] binaryBytes, string? formID);
        public Result_Model PDFFormStoreAddDataURLStr(string dataUrl, string? formID);

        public Result_Model PDFFormStoreAddDataURL(byte[] byteDataURL, string? formID);

        public ByteArray_Result_Model PDFFormStoreGetDataURL(string? formID);

        public Result_Model PDFFormStoreGetDataURLStr(string? formID);

        public ByteArray_Result_Model PDFFormStoreGetByteArray(string? formID);

        public Result_Model PDFFormStoreDelete(string? formID);

        public Result_Model PDFAddCacheByteArray(byte[] binaryBytes);

        public Result_Model PDFAddCacheDataURLStr(string dataUrl);

        public Result_Model PDFAddCacheDataURLStr(string dataUrl, string strKey);

        public Result_Model PDFAddCacheDataRadix64Str(string dataUrl, string strKey);

        public Result_Model PDFAddCacheDataURL(byte[] byteDataURL);

        public Task<string> PDFGetCache(string strTxNo);

        public Task<Result_Model> PDFCommitCache(string strTxNo);

        public Task<Result_Model> PDFDeleteCache(string strTxNo);

        public Task<DataForSign> PDFGetViewModel(ViewModelDTOSingle viewModelDTO);

        public Task<DataForSign> PDFGetViewModelMultiple(ViewModelDTOMultiple viewModelDTO, bool bInclusive = true, string signZoneType = "sign");

        public Task<DataForSign> PDFGetViewModelMultipleEx(ViewModelDTOMultiple viewModelDTO);

    }

    public class NIPDFHelper : INIPDFHelper
    {
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _niDictionary;
        private readonly ISpireService _SpireService;
        public NIPDFHelper(Identity_DbContext context, IRedisHelper redis, INIDictionaryService niDictionary, ISpireService SpireService)
        {
            _context = context;
            _Redis = redis;
            _niDictionary = niDictionary;
            _SpireService = SpireService;

        }

        #region PDF form store
        public Result_Model PDFFormStoreAddByteArray(byte[] binaryBytes, string? formID)
        {
            var result = new Result_Model();

            string base64String = Convert.ToBase64String(binaryBytes);
            var str = "data:application/pdf;base64," + base64String;
            result.errorCode = "0";
            if (formID == null)
                result.message = (Guid.NewGuid()).ToString();
            else result.message = formID;

            //_niDictionary.HSET("PDFFormStore", result.message, str);
            //_Redis.HashSet("PDFTemp", result.message, str);

            var re = (_niDictionary.HSET("PDFFormStore", result.message, str)).Result;

            if (re.errorCode != "0") return re;

            return result;
        }


        public Result_Model PDFFormStoreAddDataURLStr(string dataUrl, string? formID)
        {
            var result = new Result_Model();
            result.errorCode = "0";
            if (formID == null)
                result.message = (Guid.NewGuid()).ToString();
            else result.message = formID;
            //result.message = (Guid.NewGuid()).ToString(); // f56ed30e-d78a-4b07-80bc-811bb3a8e303
            var re = (_niDictionary.HSET("PDFFormStore", result.message, dataUrl)).Result;

            if (re.errorCode != "0") return re;

            // _Redis.HashSet("PDFTemp", result.message, dataUrl);

            return result;
        }

        public Result_Model PDFFormStoreAddDataURL(byte[] byteDataURL, string? formID)
        {
            var result = new Result_Model();

            string strDataURL = System.Text.Encoding.UTF8.GetString(byteDataURL, 0, byteDataURL.Length);

            if (formID == null)
                result.message = (Guid.NewGuid()).ToString();
            else result.message = formID;
            //_niDictionary.HSET("PDFFormStore", result.message, strDataURL);
            //_Redis.HashSet("PDFTemp", result.message, strDataURL);

            var re = (_niDictionary.HSET("PDFFormStore", result.message, strDataURL)).Result;

            if (re.errorCode != "0") return re;

            return result;
        }

        public ByteArray_Result_Model PDFFormStoreGetDataURL(string? formID)
        {
            var result = new ByteArray_Result_Model();
            if (formID == null || formID == "")
            {
                result.errorCode = "1";
                result.message = "error";
                return result;
            }
            var str = _niDictionary.HGET("PDFFormStore", formID).Result;
            result.Bytes = Encoding.ASCII.GetBytes(str);
            return result;
        }

        public Result_Model PDFFormStoreGetDataURLStr(string? formID)
        {
            var result = new Result_Model();
            if (formID == null || formID == "")
            {
                result.errorCode = "1";
                result.message = "error";
                return result;
            }
            var str = _niDictionary.HGET("PDFFormStore", formID).Result;
            result.message = str;
            return result;
        }

        public ByteArray_Result_Model PDFFormStoreGetByteArray(string? formID)
        {
            var result = new ByteArray_Result_Model();
            if (formID == null || formID == "")
            {
                result.errorCode = "1";
                result.message = "error";
                return result;
            }
            var str = _niDictionary.HGET("PDFFormStore", formID).Result;

            var matchGroups = Regex.Match(str, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
            var base64Data = matchGroups["data"].Value;
            var binData = Convert.FromBase64String(base64Data);
            result.Bytes = binData;
            return result;
        }

        public Result_Model PDFFormStoreDelete(string? formID)
        {
            var result = new Result_Model();
            if (formID == null || formID == "")
            {
                result.errorCode = "0";
                result.message = "error";
                return result;
            }
            result = _niDictionary.HDEL("PDFFormStore", formID).Result;
            return result;
        }

        #endregion PDF form store



        #region PDF cache
        /// <summary>
        /// 
        /// </summary>
        /// <param name="binaryBytes"></param>
        /// <returns></returns>
        /// <remarks>Save a ByteArray in Redis and return a key to it in the result.messagr</remarks>
        public Result_Model PDFAddCacheByteArray(byte[] binaryBytes)
        {
            var result = new Result_Model();

            string base64String = Convert.ToBase64String(binaryBytes);

            var str = "data:application/pdf;base64," + base64String;

            result.errorCode = "0";
            result.message = (Guid.NewGuid()).ToString();

            //_niDictionary.HSET("PDFTemp", result.message, str);

            _Redis.HashSet("PDFTemp", result.message, str);

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataUrl"></param>
        /// <returns></returns>
        /// <remarks>Save a DataURL String in Redis and return a key to it in the result.messagr</remarks>

        public Result_Model PDFAddCacheDataURLStr(string dataUrl)
        {
            var result = new Result_Model();
            result.errorCode = "0";
            result.message = (Guid.NewGuid()).ToString(); // f56ed30e-d78a-4b07-80bc-811bb3a8e303
                                                          //_niDictionary.HSET("PDFTemp", result.message, dataUrl);

            _Redis.HashSet("PDFTemp", result.message, dataUrl);

            return result;
        }

        public Result_Model PDFAddCacheDataURLStr(string dataUrl, string strKey)
        {
            var result = new Result_Model();
            result.errorCode = "0";
            result.message = strKey;
            _Redis.HashSet("PDFTemp", result.message, dataUrl);

            return result;
        }

        public Result_Model PDFAddCacheDataRadix64Str(string dataUrl, string strKey)
        {
            var result = new Result_Model();
            result.errorCode = "0";
            result.message = strKey;
            _Redis.HashSet("PDFTemp", result.message, dataUrl);

            return result;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="byteDataURL"></param>
        /// <returns></returns>
        /// <remarks>Save a DataURL byte[] in Redis and return a key to it in the result.messagr</remarks>

        public Result_Model PDFAddCacheDataURL(byte[] byteDataURL)
        {
            var result = new Result_Model();

            string strDataURL = System.Text.Encoding.UTF8.GetString(byteDataURL, 0, byteDataURL.Length);

            result.errorCode = "";
            result.message = (Guid.NewGuid()).ToString();
            //_niDictionary.HSET("PDFTemp", result.message, strDataURL);

            _Redis.HashSet("PDFTemp", result.message, strDataURL);

            return result;
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="strTxNo"></param>
        /// <returns></returns>
        /// <remarks> copy the data in Redis to NIDictionaryˉ</remarks>
        public async Task<Result_Model> PDFCommitCache(string strTxNo)
        {
            var result = new Result_Model();
            var vTemp = _Redis.HashGet("PDFTemp", strTxNo);
            result = await _niDictionary.HSET("PDFTemp", strTxNo, vTemp);
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="strTxNo"></param>
        /// <returns></returns>
        public async Task<string?> PDFGetCache(string strTxNo)
        {
            var vTemp = _Redis.HashGet("PDFTemp", strTxNo);
            return vTemp;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="strTxNo"></param>
        /// <returns></returns>
        /// <remarks> copy delete the data in Redis and in  NIDictionaryˉ</remarks>
        public async Task<Result_Model> PDFDeleteCache(string strTxNo)
        {
            var result = new Result_Model();

            result = await _niDictionary.HDEL("PDFTemp", strTxNo);
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="viewModelDTO"></param>
        /// <returns></returns>
        /// <remarks>extract the page and field info from the PDF form in cache</remarks>

        /// //public async Task<DataForSign> PDFGetViewModel(string strTxNo, string fieldNameStartWith)
        public async Task<DataForSign> PDFGetViewModel(ViewModelDTOSingle viewModelDTO)
        {
            var result = new Result_Model();

            var dataUrl = _Redis.HashGet("PDFTemp", viewModelDTO.strTxNo);  // dataurl

            var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
            var base64Data = matchGroups["data"].Value;
            var binData = Convert.FromBase64String(base64Data);

            List<byte[]> pdfFiles = new();
            pdfFiles.Add(binData);
            DataForSign dd = _SpireService.GetPDFFormToSign(pdfFiles, viewModelDTO.fieldNameStartWith ?? "", viewModelDTO.fieldType ?? "", viewModelDTO.vName ?? "Vol1", viewModelDTO.nChapter ?? 0,
            viewModelDTO.ShareID ?? "shareID", viewModelDTO.dpix ?? 200, viewModelDTO.dpiy ?? 200, viewModelDTO.thumbX ?? 64, viewModelDTO.thumbY ?? 48);

            return dd;
        }
        public async Task<DataForSign> PDFGetViewModelMultiple(ViewModelDTOMultiple viewModelDTO, bool bInclusive = true, string signZoneType = "sign")
        {
            var result = new Result_Model();

            List<byte[]> pdfFiles = new();
            foreach (var one in viewModelDTO.strTxNos)
            {
                var dataUrl = _Redis.HashGet("PDFTemp", one);
                if (dataUrl != null)
                {
                    var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
                    var base64Data = matchGroups["data"].Value;
                    var binData = Convert.FromBase64String(base64Data);
                    pdfFiles.Add(binData);
                }
            }

            DataForSign dd = _SpireService.GetPDFFormToSign(pdfFiles, viewModelDTO.fieldNameStartWith ?? "", viewModelDTO.fieldType ?? "", viewModelDTO.vName ?? "Vol1", viewModelDTO.nChapter ?? 0,
            viewModelDTO.ShareID ?? "shareID", viewModelDTO.dpix ?? 200, viewModelDTO.dpiy ?? 200, viewModelDTO.thumbX ?? 64, viewModelDTO.thumbY ?? 48, bInclusive, signZoneType);

            return dd;
        }
        public async Task<DataForSign> PDFGetViewModelMultipleEx(ViewModelDTOMultiple viewModelDTO)
        {
            var result = new Result_Model();

            List<byte[]> pdfFiles = new();
            List<byte[]> pdfFilesSigned = new();
            foreach (var one in viewModelDTO.strTxNos)
            {
                var dataUrl = _Redis.HashGet("PDFTemp", one);
                if (dataUrl != null)
                {
                    var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
                    var base64Data = matchGroups["data"].Value;
                    var binData = Convert.FromBase64String(base64Data);
                    pdfFiles.Add(binData);
                }

                var dataUrlSigned = _Redis.HashGet("PDFTempSigned", one);
                if (dataUrlSigned != null)
                {
                    var matchGroups = Regex.Match(dataUrlSigned, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
                    var base64DataSigned = matchGroups["data"].Value;
                    var binDataSigned = Convert.FromBase64String(base64DataSigned);
                    pdfFilesSigned.Add(binDataSigned);
                }
            }

            DataForSign dd = _SpireService.GetPDFFormToSignEx(pdfFiles, pdfFilesSigned, viewModelDTO.fieldNameStartWith ?? "", viewModelDTO.fieldType ?? "", viewModelDTO.vName ?? "Vol1", viewModelDTO.nChapter ?? 0,
            viewModelDTO.ShareID ?? "shareID", viewModelDTO.dpix ?? 200, viewModelDTO.dpiy ?? 200, viewModelDTO.thumbX ?? 64, viewModelDTO.thumbY ?? 48);

            return dd;
        }

        #endregion PDF cache

    }

    public class ViewModelDTOSingle : ViewModelDTOBase
    {
        /// <summary>Redis
        /// </summary>
        public string strTxNo { get; set; }

    }

    public class ViewModelDTOMultiple : ViewModelDTOBase
    {
        public List<string> strTxNos { get; set; }

    }
    /// <summary>
    /// field info extrac from a pdf form
    /// </summary>
    public class ViewModelDTOBase
    {
        /// <summary>
        /// Search conditions for the field names in the pdf form
        /// </summary>
        public string? fieldNameStartWith { get; set; }
        public string? fieldType { get; set; } = "";
        public string? vName { get; set; } = "One";
        public int? nChapter { get; set; } = 0;
        public string? ShareID { get; set; } = "";
        public int? dpix { get; set; } = 200;
        public int? dpiy { get; set; } = 200;

        public int? thumbX { get; set; } = 64;
        public int? thumbY { get; set; } = 48;
    }

}

