using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Linq;
using JsonIgnoreAttribute = Newtonsoft.Json.JsonIgnoreAttribute;

namespace NIECheckCommon.Models
{
    /// <summary>
    /// 表示通用表單實體，包括元資料、檔案附件、核准工作流程資訊以及
    /// 表單管理場景的驗證邏輯。
    /// </summary>
    /// <remarks>This class is typically used in systems that require dynamic form definition, file attachment
    /// handling, and approval tracking. It supports optimistic concurrency via a row version property and implements
    /// validation through the IValidatableObject interface. The class provides utility methods to retrieve property
    /// values and types as dictionaries, which can be useful for dynamic processing or serialization
    /// scenarios.</remarks>
    public class GenericFormCode : IValidatableObject //系統管理 - 表單編號維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(50)]
        //[Required]
        [Display(Name = "表單編號")]
        public string? FormCode { get; set; }
        //[StringLength(256)]
        //[Required]
        [Display(Name = "表單名稱")]
        public string FormName { get; set; }
        //----------
        //[Required]
        //[Display(Name = "表單檔案 PDF")]
        [Display(Name = "附件 PDF")] //20240823_David
        public byte[] FormFileContent { get; set; }
        //-----
        //[Required]
        //[Display(Name = "表單檔案 PDF 名稱")]
        [Display(Name = "附件 PDF 名稱")] //20240823_David
        public string? FormFileName { get; set; }
        //----------
        [StringLength(10)] //20240925_David
        /*[Required]*/ //20240823_David
        [Display(Name = "狀態")]
        //public string Status { get; set; } = "Normal";// Pending, ,a1 a2, Normal, Reject,a1 a2
        //public string Status { get; set; } = "Pending"; //Pending, ,a1 a2, Normal, Reject,a1 a2(20240823_David)
        public string Status { get; set; } //Pending, ,a1 a2, Normal, Reject,a1 a2(20240925_David)

        [StringLength(50)] //20240925_David
        //[Required] //20240823_David
        [Display(Name = "經辦代碼")]
        public string? AgentCode { get; set; }

        [StringLength(100)] //20240925_David
        //[Required] //20240823_David
        [Display(Name = "批准路徑")]
        //public string ApprovePath { get; set; } = ""; // Pending, Normal, Reject
        public string? ApprovePath { get; set; } = ""; // Pending, Normal, Reject
                                                       //----------
                                                       //[Display(Name = "創造時間")]
        [Display(Name = "建立 日期/時間")] //20240823_David
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CreateUserID { get; set; } //20240925_David
        //-----
        //[Display(Name = "修訂時間")]
        [Display(Name = "修改 日期/時間")] //20240823_David
        //public DateTimeOffset RevisionDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? RevisionDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? RevisionUserID { get; set; } //20240925_David
        //[Required] //20240823_David
        [Display(Name = "修訂版號")]

        //public Int64? Revision { get; set; } = 0;
        public Int64 Revision { get; set; } //20240823_David
        //----------//----------//----------//
        //public List<GenericFormProperty> GenericFormProperties { get; set; } = new List<GenericFormProperty>();
        /// <summary>
        /// 取得或設定與表單關聯的通用表單屬性集合。
        /// </summary>
        public List<GenericFormProperty>? listGenericFormProperties { get; set; } = new List<GenericFormProperty>(); //20240823_David
        //----------
        //public List<GenericFormApproveLog> GenericFormProperties { get; set; } = new List<GenericFormApproveLog>();
        /// <summary>
        /// 取得或設定與通用表單關聯的核准日誌集合。
        /// </summary>
        public List<GenericFormApproveLog>? listGenericFormApproveLogs { get; set; } = new List<GenericFormApproveLog>(); //20250103_David

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
        //----------//----------//----------//----------//
        public Dictionary<string, string> AllProperties()
        {
            Dictionary<string, string> dic = new();


            foreach (var item in listGenericFormProperties)
                dic.Add(item.Tag, item.Value);
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                if (pType.Name == typeof(DateTimeOffset).Name)
                {
                    var val = (DateTimeOffset)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("yyyyMMddHHmmss"));
                }
                else if (pType.Name == typeof(Int64).Name)
                {
                    var val = (Int64)pInfo.GetValue(this);


                    //val.ToString("yyyyMMddHHmmss");

                    dic.Add(pInfo.Name, val.ToString("D10"));
                }
                else if (pType.Name == typeof(byte[]).Name)
                {
                    var val = (byte[])pInfo.GetValue(this);


                    // convert to radix 64

                    dic.Add(pInfo.Name, Convert.ToBase64String(val));
                }
                else
                    dic.Add(pInfo.Name, pInfo.GetValue(this) as string);
            }


            return dic;
        }
        public Dictionary<string, string> AllPropertyTypes()
        {
            Dictionary<string, string> dic = new();


            foreach (var item in listGenericFormProperties)
                dic.Add(item.Tag, "string");
            //----------//----------//----------//----------//----------//
            Type type = GetType();
            //-----
            var pInfos = type.GetProperties();


            foreach (var pInfo in pInfos)
            {
                var pType = pInfo.GetType();


                dic.Add(pInfo.Name, pType.Name);
            }


            return dic;
        }
        //----------//----------//----------//
        public object GetProperty(string strName)
        {
            Dictionary<string, string> dic = new();
            //----------
            var val = listGenericFormProperties.FirstOrDefault(e => e.Tag == strName);


            if (val == null)
            {
                Type type = GetType();
                //-----
                var pInfos = type.GetProperties();


                foreach (var pInfo in pInfos)
                {
                    var pType = pInfo.GetType();


                    if (pInfo.Name == strName)
                        return pInfo.GetValue(this);
                }


                return null;
            }
            else
                return val.Value;
        }
        //----------//----------//----------//
        public string GetPropertyString(string strName)
        {
            Dictionary<string, string> all = AllProperties();


            return all[strName];
        }
    }


    /// <summary>
    /// 取得或設定與表單關聯的通用表單屬性集合。
    /// </summary>
    /// <remarks>This class is typically used to store custom or dynamic properties for forms, where each
    /// instance defines a property tag and its corresponding value. It includes auditing fields for tracking creation
    /// and modification details, as well as a timestamp for optimistic concurrency checks. The class is designed for
    /// use with Entity Framework and supports indexing on the property tag for efficient lookups.</remarks>
    [Index("Tag", Name = "IX_FormPropert_Tag")]
    public class GenericFormProperty
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("GenericFormCodeId")] //20240925_David

        //----------
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "屬性標籤")]
        //public string? Tag { get; set; } = "";
        public string Tag { get; set; } //20240823_David
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "屬性值")]
        //public string? Value { get; set; } = "";
        public string Value { get; set; } //20240823_David
                                          //----------
        [Display(Name = "建立 日期/時間")]
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CreateUserID { get; set; } //20240925_David
                                                  //-----
        [Display(Name = "修改 日期/時間")]
        //public DateTimeOffset ModifyDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? ModifyDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? ModifyUserID { get; set; } //20240925_David
                                                  //----------
        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        /* [Required]*/ //20240925_David
        public Int64 GenericFormCodeId { get; set; } //20240925_David
        [JsonIgnore]
        public virtual GenericFormCode genericFormCode { get; set; } = null!;
    }


    /// <summary>
    /// 表示通用表單的審批日誌條目，記錄每個審批步驟、審核者、狀態等詳細信息，
    /// 以及相關元資料。
    /// </summary>
    /// <remarks>This class is typically used to track the approval workflow of a generic form, including
    /// information about each approval action, the approver involved, and the status at each step. It supports
    /// optimistic concurrency via the RowRevision property. Instances are commonly persisted in a database as part of
    /// an approval process audit trail.</remarks>
    public class GenericFormApproveLog //20250103_David
    {
        public Int64 Id { get; set; }
        //----------

        //----------
        [StringLength(20)]
        [Required]
        [Display(Name = "簽核步驟")]
        public string ApproveStep { get; set; }

        [StringLength(50)]
        [Required]
        [Display(Name = "簽核人編號")]
        public string ApproverCode { get; set; }
        [StringLength(50)]
        //[Required]
        [Display(Name = "簽核人姓名")]
        public string? ApproverName { get; set; }

        [StringLength(10)]
        [Required]
        [Display(Name = "簽核狀態")]
        public string Status { get; set; }

        [StringLength(100)]
        //[Required]
        [Display(Name = "簽核意見")]
        public string? ApproveContent { get; set; }

        [Display(Name = "簽核 日期/時間")]
        [Required]
        public DateTimeOffset ApproveDateTime { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        //[Required]
        public Int64 GenericFormCodeId { get; set; }

        [JsonIgnore]
        public virtual GenericFormCode genericFormCode { get; set; } = null!;
    }

    
}
