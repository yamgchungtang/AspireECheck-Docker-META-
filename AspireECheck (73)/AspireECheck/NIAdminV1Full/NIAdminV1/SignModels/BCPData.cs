using Humanizer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Newtonsoft.Json;
using NIAdminV1.Common;
using NIAdminV1.OutputModels;
using NIAdminV1.SignModels;
using Swashbuckle.AspNetCore.Filters;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace NIAdminV1.Models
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
    //----------//----------//----------//----------//----------//
    public class BCPFormCode : IValidatableObject //系統管理 - 表單編號維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(50)]
        [Required]
        [Display(Name = "表單編號")]
        public string FormCode { get; set; }

        [StringLength(256)]
        [Required]
        [Display(Name = "表單名稱")]
        public string FormName { get; set; }
        //----------
        [Required]
        [Display(Name = "表單檔案 PDF 名稱")]
        public string FormFileName { get; set; }

        [Required]
        [Display(Name = "表單檔案 PDF")]
        public byte[] FormFileContent { get; set; }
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

    public class GenericFormCode : IValidatableObject //系統管理 - 表單編號維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(50)]
        [Required]
        [Display(Name = "表單編號")]
        public string FormCode { get; set; }
        [StringLength(256)]
        [Required]
        [Display(Name = "表單名稱")]
        public string FormName { get; set; }
        //----------
        [Required]
        //[Display(Name = "表單檔案 PDF")]
        [Display(Name = "附件 PDF")] //20240823_David
        public byte[] FormFileContent { get; set; }
        //-----
        [Required]
        //[Display(Name = "表單檔案 PDF 名稱")]
        [Display(Name = "附件 PDF 名稱")] //20240823_David
        public string FormFileName { get; set; }
		//----------
        [StringLength(10)] //20240925_David
        [Required] //20240823_David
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
        [Required] //20240823_David
        [Display(Name = "修訂版號")]
        //public Int64? Revision { get; set; } = 0;
        public Int64 Revision { get; set; } //20240823_David
        //----------//----------//----------//
        //public List<GenericFormProperty> GenericFormProperties { get; set; } = new List<GenericFormProperty>();
        public List<GenericFormProperty>? GenericFormProperties { get; set; } = new List<GenericFormProperty>(); //20240823_David
        //----------
        //public List<GenericFormApproveLog> GenericFormProperties { get; set; } = new List<GenericFormApproveLog>();
        public List<GenericFormApproveLog>? GenericFormApproveLogs { get; set; } = new List<GenericFormApproveLog>(); //20250103_David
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
            
            
            foreach (var item in GenericFormProperties)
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
            
            
            foreach (var item in GenericFormProperties)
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
            var val = GenericFormProperties.FirstOrDefault(e => e.Tag == strName);
            
            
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
    //----------//----------//----------//
    [Index("Tag", Name = "IX_FormPropert_Tag")]
    public class GenericFormProperty : IExamplesProvider<GenericFormProperty>
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("GenericFormCodeId")] //20240925_David
        [Required] //20240925_David
        public Int64 GenericFormCodeId { get; set; } //20240925_David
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
        //----------//----------//----------//
        /// <summary>
        /// many(GenericFormProperty) to one(GenericFormCode)
        /// </summary>
        //[ForeignKey("GenericFormCodeId")] //20240925_David
        //[InverseProperty("GenericFormProperties")] //20240925_David
        //[JsonIgnore] //20240925_David
		//public NISoftRequest? GenericFormCode { get; set; } //20240925_David
        //----------//----------//----------//----------//----------//
        public GenericFormProperty GetExamples()
        {
            return new GenericFormProperty()
            {
                Id = 1, //20240925_David
                //----------
                Tag = "SlPersonID",
                Value = "A123456789",
                //----------
                CreateDateTime = DateTimeOffset.Now, //20240925_David
				CreateUserID = "admin", //20240925_David
                ModifyDateTime = DateTimeOffset.Now,
				ModifyUserID = "admin" //20240925_David //20240925_David
            };
        }
    }
    public class GenericFormApproveLog //20250103_David
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("GenericFormCodeId")]
        [Required]
        public Int64 GenericFormCodeId { get; set; }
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
    }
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
        //[Required]
        [Display(Name = "功能名稱")]
        public string? ActionName { get; set; } = "";

        [StringLength(500)]
        [Required]
        [Display(Name = "功能URL")]
        public string ActionURL { get; set; } = "";

        [StringLength(100)]
        //[Required]
        [Display(Name = "許可角色")]
        public string? ActionAcceptRoles { get; set; } = "";
        public string? Format { get; set; } = "";
        /// <summary>
        /// list of validations like @StringValidator(MinLength = 4, MaxLength = 4)@[StringLength(15)@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)
        /// </summary>
        public string? Validations { get; set; } = "";
        /// <summary>
        /// separate by ',', the params for the FEEL expression
        /// </summary>
        public string? Params { get; set; } = "";
        /// <summary>
        /// FEEL expression with variable n%amed: x0,x1,...,x10,x11,...,x99,x100,x101, .....
        /// </summary>
        public string? FEELExp { get; set; } = "";
        /// <summary>
        ///  wh*at to do after te value of the FEEL is obtained.
        /// </summary>
        public string? ToDo { get; set; } = "";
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

    public class ResolvedDecision
    {
        public ResolvedDecision() { }

        public string strM { set; get; } = "";
        public string expFEEL { set; get; } = "";
        public Dictionary<string, string> dicValidates { set; get; } = new();
        public Dictionary<string, object> dicFEELFields { set; get; } = new();
        public Dictionary<string, object> dicFEELTarget { set; get; } = new();

        public string strMethod { set; get; } = "";
        public string[]? paramArray { set; get; } = null;

        public List<ItemRefreashData>? ListRefreashData;


        private readonly IDecisionService _decision;

        public ResolvedDecision(IDecisionService decision)
        {
            _decision = decision;
        }  // constructor

        public bool Get(GenericDecision gd, HashSet<Tuple<string, string>> paramValue)
        {
            Dictionary<string, string> dicParams = new Dictionary<string, string>();
            foreach (var tuple in paramValue)
            {
                dicParams.Add(tuple.Item1, tuple.Item2);
            }
            return Get(gd, dicParams);
        }

        public bool Get(GenericDecision gd, Dictionary<string, string> paramValue)
        {
            bool ret = true;
            strM = gd.Format;
            expFEEL = gd.FEELExp;
            dicValidates = new();

            {
                //List<string> strValidates = new();
                //string patternValidate = @"^[12](\[[a-zA-Z0-9=,]+\])+$";

                //string patternValidate = @"^([0-9]+)(@[^@]*)+$";

                string patternValidate = @"^(@[^@]*)+$";
                //string input1 = "1[StringValidator(MinLength = 4, MaxLength = 4)][RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)][abcd]";
                // string input1 = "1@StringValidator(MinLength = 4, MaxLength = 4)@abcd@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)";
                string patternValidateArgs = "@([a-zA-z][a-zA-z0-9_$]*)(\\([^)]*\\))?$";

                Match match = Regex.Match(gd.Validations, patternValidate);
                if (match.Success)
                {
                    strM = match.Groups[1].Captures[0].Value;

                    foreach (var validate in match.Groups[2].Captures)
                    {
                        var strValidate = validate.ToString();
                        Match matchA = Regex.Match(strValidate, patternValidateArgs);
                        if (matchA.Success)
                        {
                            try
                            {
                                string patternArg = @"\(([^)]+)\)";//@"^\\(([^)]*)\\)$";
                                Match matchB = Regex.Match(matchA.Groups[2].Value, patternArg);
                                dicValidates.Add(matchA.Groups[1].Value, matchB.Groups[1].Value);
                            }
                            catch (Exception ex) { }
                        }
                    }
                }
            }

            {
                string[] strFieldList = gd.Params.Split(",");
                //string[] strList = src.Split(",");
                //Dictionary<string, object> dicFEELFields = new();
                //byte[] pdfFileWork = pdfFile;
                dicFEELFields = new();
                switch (strM)
                {
                    case "1":
                    case "JumpTo":
                    case "ToDo":
                        {
                            string FEELname = "x";
                            for (int item = 0; item < strFieldList.Count(); item++)
                            //foreach(var f in fields)	
                            {
                                try
                                {
                                    FEELname = "x" + (item + 1);
                                    string Value = paramValue[strFieldList[item]]; // GetFieldValue(doc, strFieldList[item]);
                                    object obj = Value;
                                    dicFEELFields.Add(FEELname, obj);
                                }
                                catch (Exception ex) { }
                            }
                            break;
                        }


                    default:
                        break;
                }
            }

            {
                string[] strTargetList = gd.ToDo.Split(";");
                dicFEELTarget = new();
                foreach (var oneTarget in strTargetList)
                {
                    try
                    {
                        string[] segments = oneTarget.Split(";");
                        dicFEELTarget.Add(segments[0], segments[1]);
                    }
                    catch (Exception ex) { }
                }
                object obj1 = _decision.evaluateExpression(expFEEL, dicFEELFields);

                string strAct = obj1?.ToString() ?? "Default value";
                string theTargetString = dicFEELTarget[strAct].ToString();

                switch (strM)
                {
                    case "1":
                        {
                            var args = theTargetString.Split("(");  // the order of the args is meaningful
                            var args1 = args[0].Split(")");
                            strMethod = args1[0];
                            List<string?> newList = args1.Skip(1).ToList();
                            string?[] newArray = newList.ToArray();
                            paramArray = newArray;
                            break;
                        }
                    case "JumpTo":
                        {
                            strMethod = theTargetString;
                            break;
                        }
                    case "ToDo":
                        {
                            //////////////////   
                            var actList = theTargetString.Split("&");
                            ListRefreashData = new();
                            foreach (var act in actList)  //ZOrder(div1,"0.5") or Disable(input1,"true).
                            {
                                var args = act.Split("(");  // the order of the args is meaningful
                                var args1 = args[1].Split(")");
                                var actName = args[0];
                                var paramStr = args1[0];
                                var paramList = paramStr.Split(","); ;
                                ItemRefreashData itemRefreashData = new ItemRefreashData();
                                switch (actName)
                                {
                                    case "ZOrder": //ZOrder(div1,"0.5")
                                        {
                                            itemRefreashData.SelectedActionName = "ZOrder";
                                            itemRefreashData.ComboID = paramList[0];
                                            itemRefreashData.ZOrder = int.Parse(paramList[1]);
                                            break;
                                        }
                                    case "Value":
                                        {
                                            itemRefreashData.SelectedActionName = "Value";
                                            itemRefreashData.ComboID = paramList[0];
                                            itemRefreashData.Value = paramList[1];
                                            break;
                                        }
                                    case "Disable":
                                        {
                                            itemRefreashData.SelectedActionName = "Disable";
                                            itemRefreashData.ComboID = paramList[0];
                                            itemRefreashData.Disable = paramList[1].ToLower() == "true" ? true : false;
                                            break;
                                        }
                                    case "Hidden":
                                        {
                                            itemRefreashData.SelectedActionName = "Hidden";
                                            itemRefreashData.ComboID = paramList[0];
                                            itemRefreashData.Hidden = paramList[1].ToLower() == "true" ? true : false;
                                            break;
                                        }
                                }
                                ListRefreashData.Add(itemRefreashData);
                            }
                            break;
                        }

                    default:
                        break;
                }
            }
            return ret;

        }

        public bool Get(string js, Dictionary<string, string> paramValue)
        {
            //string pattern = @"(?<=^|\\|\|\|)([^\\|\|\|]+)(?=\\|\|\||$)";  // match pattern for js, || is the separator
            //MatchCollection matches = Regex.Matches(js, pattern);
            //List<string> listMatches = new List<string>();
            //foreach (Match matchV in matches)
            //{
            //    listMatches.Add(matchV.Groups[1].Value);
            //    //Console.WriteLine(match.Groups[1].Value);
            //}
            //GenericDecision gd = new();
            //string str = listMatches[0];
            //gd.Format = str.Substring(0,1);
            //gd.Validations = str.Substring(1, str.Length-1);
            //gd.Params = listMatches[1];
            //gd.FEELExp = listMatches[2];
            //gd.ToDo = listMatches[3];
            var gd = ConvertTo(js);
            return Get(gd, paramValue);
        }
        public GenericDecision? ConvertTo(string js)
        {
            string pattern = @"(?<=^|\\|\|\|)([^\\|\|\|]+)(?=\\|\|\||$)";  // match pattern for js, || is the separator
            MatchCollection matches = Regex.Matches(js, pattern);
            if (matches.Count <= 0) return null;
            List<string> listMatches = new List<string>();
            foreach (Match matchV in matches)
            {
                listMatches.Add(matchV.Groups[1].Value);
                //Console.WriteLine(match.Groups[1].Value);
            }
            GenericDecision gd = new();
            if (listMatches.Count > 0)
            {
                string str = listMatches[0];
                gd.Format = str.Substring(0, 1);
                gd.Validations = str.Substring(1, str.Length - 1);
            }
            if (listMatches.Count > 1) gd.Params = listMatches[1];
            if (listMatches.Count > 2) gd.FEELExp = listMatches[2];
            if (listMatches.Count > 3) gd.ToDo = listMatches[3];

            return gd;
        }

    }

    public class NISoftRequest : IValidatableObject //系統管理 - 表單編號維護
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(50)]
        [Required]
        [Display(Name = "申請人編號")]
        public string ApplicantCode { get; set; }
        [StringLength(50)]
        //[Required]
        [Display(Name = "申請人姓名")]
        public string? ApplicantName { get; set; }
		
        [StringLength(50)]
        [Required]
        [Display(Name = "目標描述")]
        public string TargetDescription { get; set; }

        [StringLength(50)]
        //[Required]
        [Display(Name = "目標軟體")]
        public string? TargetSoftware { get; set; }

        [StringLength(50)]
        //[Required]
        //[Display(Name = "執行什麼")]
        [Display(Name = "ToDo")] //20240925_David
        public string? ToDo { get; set; }
        //----------
        //[Required]
        [Display(Name = "附件 PDF")]
        public byte[]? FormFileContent { get; set; }
        //-----
        //[Required]
        [Display(Name = "附件 PDF 名稱")]
        public string? FormFileName { get; set; }
		//----------
        //[Display(Name = "申請時間")]
        [Display(Name = "申請 日期/時間")] //20240823_David
        //public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? CreateDateTime { get; set; } //20240925_David
        //-----
        //[Display(Name = "批准時間")]
        [Display(Name = "批准 日期/時間")] //20240823_David
        //public DateTimeOffset ApprovalDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? ApprovalDateTime { get; set; } //20240925_David
        //-----
        //[Display(Name = "結束時間")]
        [Display(Name = "結束 日期/時間")] //20240823_David
        //public DateTimeOffset FinishDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? FinishDateTime { get; set; } //20240925_David
        
        [StringLength(10)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "狀態")]
        //public string? Status { get; set; } = "Normal";// Pending, ,a1 a2, Normal, Reject,a1 a2
        public string Status { get; set; } // Pending, ,a1 a2, Normal, Reject,a1 a2(20240925_David)
        
        [StringLength(100)] //20240925_David
        //[Required] //20240823_David
        [Display(Name = "分配給")]
        public string? AssognedTo { get; set; }

        [StringLength(50)] //20240925_David
        //[Required] //20240823_David
        [Display(Name = "審核主管代碼")]
        public string? AgentCode { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "建立人員")] //20240925_David
        public string? CUserID { get; set; } //20240925_David
		//-----
        [Display(Name = "修改 日期/時間")] //20240925_David
        public DateTimeOffset? MDateTime { get; set; } //20240925_David
        [StringLength(50)] //20240925_David
        [Display(Name = "修改人員")] //20240925_David
        public string? MUserID { get; set; } //20240925_David
        //----------//----------//----------//
        public List<NISoftRequestProperty>? NISoftRequestProperties{ get; set; } = new List<NISoftRequestProperty>();
        //----------
        public List<NISoftRequestExLog>? NISoftRequestExLogs { get; set; } = new List<NISoftRequestExLog>(); //20250121_David
        //----------
        public List<NISoftRequestApproveLog>? NISoftRequestApproveLogs{ get; set; } = new List<NISoftRequestApproveLog>(); //20250123_David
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
            
            
            foreach (var item in NISoftRequestProperties)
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

            foreach (var item in NISoftRequestProperties)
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
            var val = NISoftRequestProperties.FirstOrDefault(e => e.Tag == strName);
            
            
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
    //----------//----------//----------//
    [Index("Tag", Name = "IX_NISoftRequestProperty_Tag")]
    public class NISoftRequestProperty : IExamplesProvider<NISoftRequestProperty>
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required] //20240823_David
        public Int64 NISoftRequestId { get; set; }
        //----------
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "備註標籤")]
        //public string? Tag { get; set; } = "";
        public string Tag { get; set; } //20240823_David
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "備註值")]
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
        //----------//----------//----------//
        /// <summary>
        /// many(NISoftRequestProperty) to one(NISoftRequest)
        /// </summary>
        //[ForeignKey("NISoftRequestId")]
        //[InverseProperty("NISoftRequestProperties")]
        //[JsonIgnore]
		//public NISoftRequest? NISoftRequest { get; set; }
        //----------//----------//----------//----------//----------//
        public NISoftRequestProperty GetExamples()
        {
            return new NISoftRequestProperty()
            {
                Id = 1,
                //----------
                Tag = "SlPersonID",
                Value = "A123456789",
                //----------
                CreateDateTime = DateTimeOffset.Now,
				CreateUserID = "admin", //20240925_David
                ModifyDateTime = DateTimeOffset.Now,
				ModifyUserID = "admin" //20240925_David
            };
        }
    }
    public class NISoftRequestExLog //20250121_David
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required]
        public Int64 NISoftRequestId { get; set; }
        //----------
        [StringLength(20)]
        [Required]
        [Display(Name = "驗收步驟")]
        public string ExStep { get; set; }

        [StringLength(50)]
        [Required]
        [Display(Name = "驗收人編號")]
        public string ExerCode { get; set; }
        [StringLength(50)]
        //[Required]
        [Display(Name = "驗收人姓名")]
        public string? ExerName { get; set; }

        [StringLength(10)]
        [Required]
        [Display(Name = "驗收狀態")]
        public string Status { get; set; }

        [StringLength(450)]
        [Required]
        [Display(Name = "驗收內容")]
        public string ExContent { get; set; }

        [StringLength(450)]
        //[Required]
        [Display(Name = "驗收備註")]
        public string? ExRemark { get; set; }

        [Display(Name = "驗收 日期/時間")]
        [Required]
        public DateTimeOffset ExDateTime { get; set; }
    }
    public class NISoftRequestApproveLog //20250103_David
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("NISoftRequestId")]
        [Required]
        public Int64 NISoftRequestId { get; set; }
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
    }
}
