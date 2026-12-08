#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable IDE1006 // 命名樣式

using System.Drawing;
using System.Text;
//using Swashbuckle.AspNetCore.Filters;


namespace NIGateV3._1.OutputModels
{
    public class Result_Model : OLD_Result_Model/*, IExamplesProvider<Result_Model>*/
    {
        ///// <summary>
        ///// 0: 成功  其他: 失敗
        ///// </summary>
        //public string errorCode { get; set; } = "0";
        ///// <summary>
        ///// 錯誤訊息
        ///// </summary>
        //public string message { get; set; } = string.Empty;

        public Result_Model GetExamples()
        {
            return new Result_Model()
            {
                errorCode = "2",
                message = "錯誤訊息",
            };
        }
    }

    public class Json_Result_Model : OLD_Result_Model/*, IExamplesProvider<Json_Result_Model>*/
    {
        ///// <summary>
        ///// 0: 成功  其他: 失敗
        ///// </summary>
        //public string errorCode { get; set; } = "0";
        ///// <summary>
        ///// 錯誤訊息
        ///// </summary>
        //public string message { get; set; } = string.Empty;

        public string json { get; set; } = string.Empty;

        public Json_Result_Model GetExamples()
        {
            return new Json_Result_Model()
            {
                errorCode = "1",
                message = "錯誤訊息",
                json = "json string",
            };
        }
    }

    public class Pending_Result_Model : OLD_Result_Model/*, IExamplesProvider<Pending_Result_Model>*/
    {
        ///// <summary>
        ///// 0: 成功  其他: 失敗
        ///// </summary>
        //public string errorCode { get; set; } = "0";
        ///// <summary>
        ///// 錯誤訊息
        ///// </summary>
        //public string message { get; set; } = string.Empty;

        public string Action { get; set; } = "";
        public Guid PendingId { get; set; } = Guid.NewGuid();
        public DateTimeOffset CreateTime { get; set; } = DateTimeOffset.Now;
        public string json { get; set; } = string.Empty;

        public Pending_Result_Model GetExamples()
        {
            return new Pending_Result_Model()
            {
                json = "json string",
            };
        }
    }

    public class StringList_Result_Model : OLD_Result_Model/*, IExamplesProvider<StringList_Result_Model>*/
    {
        ///// <summary>
        ///// 0: 成功  其他: 失敗
        ///// </summary>
        //public string errorCode { get; set; } = "0";
        ///// <summary>
        ///// 錯誤訊息
        ///// </summary>
        //public string message { get; set; } = string.Empty;

        public List<string> strList { get; set; } = new List<string>();

        public StringList_Result_Model GetExamples()
        {
            return new StringList_Result_Model()
            {
                errorCode = "1",
                message = "錯誤訊息",
                strList = new List<string>() { "a string", "b string", "c string" },
            };
        }
    }

    public class ByteArray_Result_Model : OLD_Result_Model/*, IExamplesProvider<ByteArray_Result_Model>*/
    {
        ///// <summary>
        ///// 0: 成功  其他: 失敗
        ///// </summary>
        //public string errorCode { get; set; } = "0";
        ///// <summary>
        ///// 錯誤訊息
        ///// </summary>
        //public string message { get; set; } = string.Empty;

        public byte[]? Bytes { get; set; } = null;

        public ByteArray_Result_Model GetExamples()
        {
            return new ByteArray_Result_Model()
            {
                errorCode = "1",
                message = "錯誤訊息",
                Bytes = Encoding.UTF8.GetBytes("json string")
            };
        }
    }

    public class OLD_Result_Model
    {
        /// <summary>
        /// 0: 成功  其他: 失敗
        /// </summary>
        public string errorCode { get; set; } = "0";
        /// <summary>
        /// 錯誤訊息
        /// </summary>
        public string message { get; set; } = "成功";


    }

    public class EBag_Result_Model : OLD_Result_Model/*, IExamplesProvider<EBag_Result_Model>*/
    {
        //    /// <summary>
        //    /// 0: 成功  其他: 失敗
        //    /// </summary>
        //    public string errorCode { get; set; } = "0";
        //    /// <summary>
        //    /// 錯誤訊息
        //    /// </summary>
        //    public string message { get; set; } = string.Empty;
        ///<summary>
        ///eBag 帳號狀態:  0 未核可, 1 已核可, 2 不需核可, 3 新版本未核可, 4 核可駁回, 5 變更參考帳號
        ///</summary>
        ///<remarks>remarks</remarks>
        public string status { get; set; } = string.Empty;
        /// <summary>
        /// 傳送回來eBag
        /// </summary>
        public byte[]? eBag { get; set; }

        public EBag_Result_Model GetExamples()
        {
            return new EBag_Result_Model()
            {
                errorCode = "1",
                message = "錯誤訊息",
                status = "1",
                eBag = Encoding.UTF8.GetBytes("byte Array"),
            };
        }
    }

    public class RefreshResult_Model : Result_Model/*, IExamplesProvider<RefreshResult_Model>*/
    {
        public string token { get; set; } = string.Empty;
        public string refreshToken { get; set; } = string.Empty;

        public DateTimeOffset expiration { get; set; } = DateTimeOffset.MaxValue;

        public string expirationString { get; set; } = "";

        public RefreshResult_Model GetExamples()
        {
            var dt = DateTimeOffset.UtcNow + new TimeSpan(1, 0, 0, 0);
            return new RefreshResult_Model()
            {
                token = "REDACTED_CONFIGURE_LOCALLY",
                refreshToken = "REDACTED_CONFIGURE_LOCALLY",
                expiration = dt,
                expirationString = dt.ToString("yyyyMMddHHmmssfff")
            };
        }

    }


    public class YTBResult_Model : Result_Model/*, IExamplesProvider<YTBResult_Model>*/
    {
        public string Quid { get; set; } = string.Empty;
        public string TransSeq { get; set; } = string.Empty;
        public string SharedID { get; set; } = string.Empty;

        public string ID_NO { get; set; } = string.Empty;
        public YTBResult_Model GetExamples()
        {

            return new YTBResult_Model()
            {
                Quid = "e2ddfa02-610e-48e9-8382-4b23ac955632",
                TransSeq = "202312311010101234566",
                SharedID = "REDACTED_CONFIGURE_LOCALLY",
                ID_NO = "A123456789",
            };
        }

    }
    public class AttachmentResult_Model : Result_Model
    {
        public List<AttachmentAnnotation> annotations { get; set; } = new List<AttachmentAnnotation>();

    }
    public class ItemRefreashData
    {
        /// <summary>
        /// 通常這是網頁的 id 或標籤
        /// </summary>
        public string ActionName { get; set; } = "";
        /// <summary>
        /// 通常是Web應用程序的id
        /// </summary>
        public string? UserID { get; set; } = "";
        public string ComboID { get; set; } = "";
        public string? Value { get; set; } = "";
        public int? ZOrder { get; set; } = 0;
        public bool? Disable { get; set; } = false;
        public bool? Hidden { get; set; } = false;
        public string SelectedActionName { get; set; } = "";
    }

    public class AttachmentAnnotation
    {
        public string FileName { get; set; } = "";
        public string? DataURL { get; set; } = "";
        public string Text { get; set; } = "";

        public RectangleF Bounds { get; set; } = new();

        public PointF Location { get; set; } = new();

        public int PageIndex { get; set; } = -1;

    }
}
