using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Humanizer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using NIGateV3._1.Common;
using NIGateV3._1.SignModels;
using Swashbuckle.AspNetCore.Filters;

namespace NIGateV3._1.Models
{
    //----------//----------//----------//----------//----------//
    public class BCPRoleGroup : IValidatableObject //角色設定 - 角色群組維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(45)]
        [Required]
        [Display(Name = "功能名稱")]
        public string ActionName { get; set; }

        [StringLength(100)]
        [Required]
        [Display(Name = "功能URL")]
        public string ActionURL { get; set; }

        [StringLength(100)]
        [Required]
        [Display(Name = "許可角色")]
        public string ActionAcceptRoles { get; set; }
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
    }
    //----------//----------//----------//----------//----------//
    public class BCPBankBranchCode : IValidatableObject //作業維護設定 - 分行別維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(10)]
        [Required]
        [Display(Name = "分行別代號")]
        public string BankBranchCode { get; set; }

        [StringLength(15)]
        [Required]
        [Display(Name = "分行別名稱")]
        public string BankBranchName { get; set; }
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
    }
    ////----------//----------//----------//----------//----------//
    //public class BCPFormCode : IValidatableObject //系統管理 - 表單編號維護
    //{
    //    public Int64 Id { get; set; }
    //    //----------
    //    [StringLength(50)]
    //    [Required]
    //    [Display(Name = "表單編號")]
    //    public string FormCode { get; set; }

    //    [StringLength(256)]
    //    [Required]
    //    [Display(Name = "表單名稱")]
    //    public string FormName { get; set; }
    //    //----------
    //    [Required]
    //    [Display(Name = "表單檔案 PDF 名稱")]
    //    public string FormFileName { get; set; }

    //    [Required]
    //    [Display(Name = "表單檔案 PDF")]
    //    public byte[] FormFileContent { get; set; }
    //    //----------//----------//----------//----------//----------//
    //    /*
    //     * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
    //     */
    //    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    //    {
    //        var vr = new List<ValidationResult>();


    //        vr.Append<ValidationResult>(new ValidationResult(""));


    //        return vr;
    //    }
    //}
    ////----------//----------//----------//----------//----------//

    //public class GenericFormCode : IValidatableObject //系統管理 - 表單編號維護
    //{
    //    public Int64 Id { get; set; }
    //    //----------
    //    [StringLength(50)]
    //    [Required]
    //    [Display(Name = "表單編號")]
    //    public string FormCode { get; set; }

    //    [StringLength(256)]
    //    [Required]
    //    [Display(Name = "表單名稱")]
    //    public string FormName { get; set; }
    //    //----------
    //    [Required]
    //    [Display(Name = "表單檔案 PDF 名稱")]
    //    public string FormFileName { get; set; }

    //    [Required]
    //    [Display(Name = "表單檔案 PDF")]
    //    public byte[] FormFileContent { get; set; }

    //    /// <summary>
    //    ///創造時間
    //    /// </summary>
    //    [Display(Name = "創造時間")]
    //    public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
    //    /// <summary>
    //    /// 狀態 Pending, Normal, Reject
    //    /// </summary>
    //    [Display(Name = "狀態")]
    //    public string Status { get; set; } = "Normal";// Pending, ,a1 a2, Normal, Reject,a1 a2
    //    /// <summary>
    //    /// like a1-a2-a3
    //    /// </summary>
    //    [Display(Name = "批准路徑")]
    //    public string ApprovePath { get; set; } = "";// Pending, Normal, Reject

    //    /// <summary>
    //    /// 經辦代碼
    //    /// </summary>
    //    [Display(Name = "經辦代碼")]
    //    public string? AgentCode { get; set; }
    //    /// <summary>
    //    /// 修訂 0,1,2,3,4,...
    //    /// </summary>
    //    [Display(Name = "修訂")]
    //    public Int64? Revision { get; set; } = 0;
    //    /// <summary>
    //    ///修訂時間
    //    /// </summary>
    //    [Display(Name = "修訂時間")]
    //    public DateTimeOffset RevisionDateTime { get; set; } = DateTimeOffset.Now;

    //    public List<GenericFormProperty> GenericFormProperties { get; set; } = new List<GenericFormProperty>();
    //    //----------//----------//----------//----------//----------//
    //    /*
    //     * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
    //     */
    //    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    //    {
    //        var vr = new List<ValidationResult>();
    //        vr.Append<ValidationResult>(new ValidationResult(""));
    //        return vr;
    //    }
    //    public Dictionary<string, string> AllProperties()
    //    {
    //        Dictionary<string, string> dic = new();

    //        foreach (var item in GenericFormProperties)
    //            dic.Add(item.Tag, item.Value);

    //        Type type = GetType();
    //        var pInfos = type.GetProperties();
    //        foreach (var pInfo in pInfos)
    //        {
    //            var pType = pInfo.GetType();

    //            if (pType.Name == typeof(DateTimeOffset).Name)
    //            {
    //                var val = (DateTimeOffset)pInfo.GetValue(this);
    //                //val.ToString("yyyyMMddHHmmss");
    //                dic.Add(pInfo.Name, val.ToString("yyyyMMddHHmmss"));
    //            }
    //            if (pType.Name == typeof(Int64).Name)
    //            {
    //                var val = (Int64)pInfo.GetValue(this);
    //                //val.ToString("yyyyMMddHHmmss");
    //                dic.Add(pInfo.Name, val.ToString("D10"));
    //            }
    //            if (pType.Name == typeof(byte[]).Name)
    //            {
    //                var val = (byte[])pInfo.GetValue(this);
    //                // convert to radix 64
    //                dic.Add(pInfo.Name, Convert.ToBase64String(val));
    //            }
    //            else dic.Add(pInfo.Name, pInfo.GetValue(this) as string);
    //        }
    //        return dic;
    //    }
    //    public Dictionary<string, string> AllPropertyTypes()
    //    {
    //        Dictionary<string, string> dic = new();

    //        foreach (var item in GenericFormProperties)
    //            dic.Add(item.Tag, "string");

    //        Type type = GetType();
    //        var pInfos = type.GetProperties();
    //        foreach (var pInfo in pInfos)
    //        {
    //            var pType = pInfo.GetType();
    //            dic.Add(pInfo.Name, pType.Name);
    //        }
    //        return dic;
    //    }

    //    public object GetProperty(string strName)
    //    {
    //        Dictionary<string, string> dic = new();

    //        var val = GenericFormProperties.FirstOrDefault(e => e.Tag == strName);
    //        if (val == null)
    //        {
    //            Type type = GetType();
    //            var pInfos = type.GetProperties();
    //            foreach (var pInfo in pInfos)
    //            {
    //                var pType = pInfo.GetType();
    //                if (pInfo.Name == strName)
    //                {
    //                    return pInfo.GetValue(this);
    //                }
    //            }
    //            return null;
    //        }
    //        else { return val.Value; }
    //    }

    //    public string GetPropertyString(string strName)
    //    {
    //        Dictionary<string, string> all = AllProperties();
    //        return all[strName];
    //    }
    //}
    ///// <summary>
    ///// 簽字的屬性
    ///// </summary>
    //[Index("Tag", Name = "IX_FormPropert_Tag")]
    //public class GenericFormProperty : IExamplesProvider<GenericFormProperty>
    //{
    //    /// <summary>
    //    /// 屬性標籤
    //    /// </summary>
    //    public Int64 Id { get; set; }
    //    public string? Tag { get; set; } = "";
    //    /// <summary>
    //    /// 屬性的值
    //    /// </summary>
    //    public string? Value { get; set; } = "";

    //    /// <summary>
    //    /// 用於樂觀鎖(For optimistic locking)
    //    /// </summary>
    //    [Timestamp]
    //    public byte[]? RowRevision { get; set; }

    //    public GenericFormProperty GetExamples()
    //    {
    //        return new GenericFormProperty()
    //        {
    //            Tag = "SlPersonID",
    //            Value = "A123456789",
    //        };
    //    }
    //}

    //----------//----------//----------//----------//----------//
    /// <summary>
    /// f(x0,x1,x2 ---)  = FEELexpsression of x0,x1,x2,...

    //    sample:
    //f(p.age, p.income) = x0<25 and x1>45000
    //f(p.age, t.minage) = x0<25 and x1>45000

    //f->evaluateUnaryTests, f->evaluateSimpleExpressions, etc


    //authorization: controller action or row filtering
    //	p.claim   p for principal
    //t, column table row filtering
    //sample:
    //f(p.age, p.income) = x0 < 25 and x1>45000 : action1
    //f(p.age, t.minage) = x0 < 25 and x1>45000 : action2
    //	action: permit, reject
    //	pdf form filling
    //sample:
    //f(f.age, f.income) = x0 < 25 and x1>45000 : action0 attached to the form field attribute
    //	f(p.age, t.minage) = x0 < 25 and x1>45000 : action1 attached to the form field attribute
    //	action: blank, collapse, hide
    //	pdf form data entry
    //	sample:
    //f(f.age, f.income) = x0 < 25 and x1>45000 : action0 attached to the form field attribute
    //	f(p.age, t.minage) = x0 < 25 and x1>45000 : action1 attached to the form field attribute
    //	action: blank, collapse, hide
    //	html form data entry
    //{
    //		string params;  // separate by ','  x0,x1,x1,x3
    //        string FEELExp; // expression  of x0,x1,...,x10,x11,...,x99,x100,x101, .....
    //        string action; /// hide, blank, collapse, 
    //    }
    /// </summary>
    public class GenericDecision : IExamplesProvider<GenericDecision>, IValidatableObject //角色設定 - 角色群組維護
    {
        public Int64 Id { get; set; }
        //----------
        /// <summary>
        /// the name of this autorization
        /// </summary>
        [StringLength(100)]
        [Required]
        [Display(Name = "功能名稱")]
        public string ActionName { get; set; } = "";

        [StringLength(500)]
        [Required]
        [Display(Name = "功能URL")]
        public string ActionURL { get; set; } = "";

        [StringLength(100)]
        [Required]
        [Display(Name = "許可角色")]
        public string ActionAcceptRoles { get; set; } = "";
        public string Format { get; set; } = "";
        /// <summary>
        /// list of validations like @StringValidator(MinLength = 4, MaxLength = 4)@[StringLength(15)@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)
        /// </summary>
        public string Validations { get; set; } = "";
        /// <summary>
        /// separate by ',', the params for the FEEL expression
        /// </summary>
        public string Params { get; set; } = "";
        /// <summary>
        /// FEEL expression with variable n%amed: x0,x1,...,x10,x11,...,x99,x100,x101, .....
        /// </summary>
        public string FEELExp { get; set; } = "";
        /// <summary>
        ///  wh*at to do after te value of the FEEL is obtained.
        /// </summary>
        public string ToDo { get; set; } = "";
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
        public GenericDecision GetExamples()
        {
            return new GenericDecision()
            {
                Id = 0,
                ActionName = "GetAllUser",
                ActionURL = "./My  controller/GetAllUser",
                ActionAcceptRoles = "Operator, Agent",
                Format = "1",
                Validations = "@StringValidator(MinLength = 4, MaxLength = 4)@[StringLength(15)@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼",
                Params = "field1, field2, FIELD3",
                FEELExp = "X1+X2>X3",
                ToDo = "0:blank(); 1:collapse()"
            };
        }
    }
    //----------//----------//----------//----------//----------//
}
