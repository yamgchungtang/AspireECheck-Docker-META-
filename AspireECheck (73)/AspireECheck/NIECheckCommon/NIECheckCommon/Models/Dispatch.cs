#nullable disable
using FeelSharp;
using FeelSharp.Core;
using Fido2NetLib;
using FParsec;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.VisualBasic;
using NIECheckCommon.Services;

//using Swashbuckle.AspNetCore.Examples;
//using Swashbuckle.Examples;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json; // 新增
using System.Text.RegularExpressions;


namespace NIECheckCommon.Models
{
    public partial class GenericAccountGroup
    {
        public Int64 Id { get; set; }
        [Required]
        [Column("object")]
        [Display(Name = "物件類型"), StringLength(20)]
        public string Object { get; set; } = string.Empty;
        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string payingBkCod { get; set; }

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(16, MinimumLength = 9)]
        [Required]
        public string drwrAcctNo { get; set; }
    }


    [Table("dispatch")]
    public partial class Dispatch
    {
        [Key]
        public Int64 Id { get; set; }

        [Required]
        [Column("object")]
        [Display(Name = "物件類型"), StringLength(20)]
        public string Object { get; set; }

        [Required]
        [Column("node")]
        [Display(Name = "流程節點碼"), StringLength(20)]
        public string Node { get; set; }

        [Column("cn")]
        [Display(Name = "流程節點專有名稱"), StringLength(20)]
        public string Cn { get; set; }

        [Column("ou")]
        [Display(Name = "流程節點友善名稱"), StringLength(40)]
        public string Ou { get; set; }

        [Column("description")]
        [Display(Name = "下一個流程節點定義(XML)")]
        public string Description { get; set; }

        //[Column("genericDecision")]
        //[Display(Name = "一般決策")]
        //public GenericDecision genericDecision { get; set; } = new GenericDecision();

        //這是** 多對一（Many-to-One）**關係 多個 Dispatch 對應同一筆 genericDecision。
        // 外鍵欄位
        [Column("genericDecisionId")]
        public long? GenericDecisionId { get; set; } = null;

        // 導覽屬性
        [Display(Name = "一般決策")]
        public GenericDecision? genericDecision { get; set; } = null;
    }


    public class DispatchDto
    {
        public Int64 Id { get; set; }

        [Display(Name = "物件類型"), StringLength(20)]
        public string Object { get; set; }

        [Display(Name = "流程節點碼"), StringLength(20)]
        public string Node { get; set; }

        [Display(Name = "流程節點專有名稱"), StringLength(20)]
        public string Cn { get; set; }

        [Display(Name = "流程節點友善名稱"), StringLength(40)]
        public string Ou { get; set; }

        [Display(Name = "下一個流程節點定義(XML)"), StringLength(20)]
        public string Description { get; set; }

        // ✅ 加入這個，對應 Dispatch.GenericDecisionId
        [Column("genericDecisionId")]
        public long? GenericDecisionId { get; set; }

        [Display(Name = "一般決策")]
        public GenericDecision genericDecision { get; set; } = new GenericDecision();

        /// <summary>
        /// Maps from Dispatch entity to DispatchDto.
        /// </summary>
        public static DispatchDto FromEntity(Dispatch dispatch)
        {
            return new DispatchDto
            {
                Id = dispatch.Id,
                Object = dispatch.Object,
                Node = dispatch.Node,
                Cn = dispatch.Cn,
                Ou = dispatch.Ou,
                Description = dispatch.Description,
                GenericDecisionId = dispatch.GenericDecisionId,  // ✅
                genericDecision = dispatch.genericDecision
            };
        }

        /// <summary>
        /// Maps from DispatchDto back to Dispatch entity.
        /// </summary>
        public Dispatch ToEntity()
        {
            return new Dispatch
            {
                Id = this.Id,
                Object = this.Object,
                Node = this.Node,
                Cn = this.Cn,
                Ou = this.Ou,
                Description = this.Description,
                GenericDecisionId = this.GenericDecisionId,  // ✅
                genericDecision = this.genericDecision
            };
        }
    }

    public class DispatchDtoQuery
    {
        public Int64? Id { get; set; }

        [Display(Name = "物件類型"), StringLength(20)]
        public string? Object { get; set; }

        [Display(Name = "流程節點碼開始"), StringLength(20)]
        public string? StartStrNode { get; set; }

        [Display(Name = "流程節點碼結尾"), StringLength(20)]
        public string? EndStrNode { get; set; }

        [Display(Name = "流程節點專有名稱"), StringLength(20)]
        public string? ContainsStrCn { get; set; }

        [Display(Name = "流程節點友善名稱"), StringLength(40)]
        public string? Ou { get; set; }

        [Display(Name = "下一個流程節點定義(XML)")]
        public string? Description { get; set; }
    }

    public record  TaskRecord
    {
        public string Action { get; init; }  // like "create", "submit", "approve", "reject", "notify", etc.
        public string ObjectName { get; init; }
        public string OperatorName { get; init; }
        public string CurrentNode { get; init; }
        public string Target { get; init; }
        public DateTimeOffset? DateTime { get; init; } = DateTimeOffset.Now;
        //public string strURL { get; init; } = "";
        public string strDispatchJson { get; init; } = "";
        public string Remark { get; init; } = "";
        public string Base64 { get; set; } = null;
        public string pkcs7Base64 { get; set; } = null;
        [Timestamp] public byte[] RowRevision {  get; set; }
    }
    public partial class TaskFlowMessage
    {
        public string TaskFlowName { get; set; } = "";
        public string ObjectName { get; set; } = "";
        public string CurrentNode { get; set; } = "";
        public DateTimeOffset? NotifyDateTime { get; set; } = null;
        public string? CheckInfoDBJson { get; set; }
    }

    [Table("taskflow")]
    public partial class TaskFlow
    {
        public Int64? Id { get; set; }
        public string ObjectName { get; set; } = "";
        public string TaskFlowName { get; set; } = "";
        public string StartNode { get; set; } = "";
        public string CurrentNode { get; set; } = "";
        public string Base64 { get; set; } = "";
        public string pkcs7Base64 { get; set; } = "";
        public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;
        public DateTimeOffset? NotifyDateTime { get; set; } = null;
        public DateTimeOffset? CheckOutDateTime { get; set; } = null;
        public DateTimeOffset? CheckInDateTime { get; set; } = null;
        public bool IsCompleted { get; set; } = false;
        public bool IsLocked { get; set; } = false;

        // wrapper for API endpoint
        public string jsonStringBody { get; set; } = "";
        public string jsonStringResponse { get; set; } = "";
        public string baseURL { get; set; } = "";
        public string apiURL { get; set; } = ""; // like "/api/flow/execute" or "/api/flow/notify", etc.
        public string accessToken { get; set; } = "";
        public string httpMethod { get; set; } = "POST"; // GET, POST, PUT, DELETE
        // wrapper for API endpoint

        [Column(TypeName = "nvarchar(max)")]
        public string? DispatchesJson { get; set; }
        [NotMapped]
        public List<Dispatch> listDispatches
        {
            get
            {
                if (_cachedDispatches == null)
                    _cachedDispatches = string.IsNullOrWhiteSpace(DispatchesJson)
                        ? new List<Dispatch>()
                        : JsonSerializer.Deserialize<List<Dispatch>>(DispatchesJson) ?? new List<Dispatch>();
                return _cachedDispatches;
            }
            set
            {
                _cachedDispatches = value;
                DispatchesJson = value is null ? null : JsonSerializer.Serialize(value);
            }
        }
        private List<Dispatch>? _cachedDispatches;

        [Column(TypeName = "nvarchar(max)")]
        public string? SignaturesJson { get; set; }
        [NotMapped]
        public List<string> listSignatures
        {
            get => string.IsNullOrWhiteSpace(SignaturesJson)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(SignaturesJson) ?? new List<string>();
            set => SignaturesJson = value is null ? null : JsonSerializer.Serialize(value);
        }

        public void AppendTaskRecord(TaskRecord taskRecord)
        {
            var list = listTaskRecords;
            list.Add(taskRecord);
            listTaskRecords = list;
        }

        public void AppendSignature(string signature)
        {
            var list = listSignatures;
            list.Add(signature);
            listSignatures = list;
        }
        public TaskFlowMessage ToTaskFlowMessage()
        {
            return new TaskFlowMessage
            {
                TaskFlowName = this.TaskFlowName,
                ObjectName = this.ObjectName,
                CurrentNode = this.CurrentNode,
                NotifyDateTime = this.NotifyDateTime,
                CheckInfoDBJson = this.CheckInfoDBJson
            };
        }

        public string ToBeSigned()
        {
            string toBeSigned = Base64+SignaturesJson??"";
            return toBeSigned; 
        }
        // 回傳碼說明：
        // 0 = 成功移動到下一節點
        // 1 = 失敗（找不到節點或決策失敗）
        // 2 = 葉節點（流程終點，無後續節點）
        // reurn 0: success, 1 failed, 2: leaf 
        public int MoveToNextNode0()
        {
            var engine = FeelEngine.Create();

            var flowNodes = this.listDispatches.Where(d => d.Node == this.CurrentNode).ToList();

            if (flowNodes == null || !flowNodes.Any() || flowNodes.Count > 1) return 1;

            var dispatch = flowNodes.First();
            GenericDecision? decision = dispatch.genericDecision;
            if( decision == null) return 2;
            if (checkInfoDB == null)
                return 1; // 無法評估決策
            var result = engine.EvaluateExpression(decision.FEELExp, checkInfoDB);

          
            if (result.IsSuccess)
            {
                string taeget = DispatchRuleParser.GetTargetByA9(decision.FEELExp, result.Value.ToString());
                string node = DispatchRuleParser.GetDcValueAt(taeget, /*int index =*/ 0);
                this.CurrentNode = node;
                return 0;
            } 
            else return 1;
        }

        // 回傳碼說明：
        // 0 = 成功移動到下一節點
        // 1 = 失敗（找不到節點或決策失敗）
        // 2 = 葉節點（流程終點，無後續節點）
        // reurn 0: success, 1 failed, 2: leaf 
        public int MoveToNextNode()
        {
            // 1. 檢查鎖定與完成狀態
            if (this.IsCompleted || this.IsLocked) return 1;

            // 2. 找出當前節點的派遣規則
            var dispatch = this.listDispatches.FirstOrDefault(d => d.Node == this.CurrentNode);
            if (dispatch == null) return 1; // 找不到規則，異常
            if (dispatch.genericDecision == null) return 2; // 無下一棒，代表這是最後一個葉子節點

            try
            {
                // 3. 初始化 FeelSharp
                //var evaluator = new FeelEvaluator();
                var engine = FeelEngine.Create();
                // 4. 將 JsonElement 轉為 FeelSharp 可識別的 Dictionary 上下文
                var context = JsonSerializer.Deserialize<Dictionary<string, object>>(this.CheckInfoDBJson);

                // 5. 執行 Feel 引擎運算
                // 您的 FEELExp 可以直接設計回傳目標節點字串，例如：if amount > 100000 then "VP_Node" else "Mgr_Node"
                //var result = engine.EvaluateExpression(dispatch.genericDecision.FEELExp, context);

                GenericDecision? decision = dispatch.genericDecision;
                if (decision == null) 
                {
                    return 2; //葉節點（流程終點，無後續節點）
                }
                if (checkInfoDB == null)
                    return 1; // 無法評估決策

                var result = engine.EvaluateExpression(decision.FEELExp, checkInfoDB);

                if (result != null)
                {
                    string targetNode = result.ToString();

                    // 紀錄軌跡
                    //this.AppendTaskRecord(new TaskRecord
                    //{
                    //    Action = "Transition",
                    //    FromNode = this.CurrentNode,
                    //    ToNode = targetNode,
                    //    ExecuteDateTime = DateTimeOffset.Now
                    //});

                    TaskRecord taskRecord = new TaskRecord
                    {
                        Action = "Transition",
                        ObjectName = this.ObjectName,
                        OperatorName = "",
                        CurrentNode = this.CurrentNode,
                        Target = "",
                        DateTime = DateTimeOffset.Now,
                        Remark = "",
                        strDispatchJson = "",
                        pkcs7Base64 = "",
                        Base64 = this.Base64,
                    };
                    this.AppendTaskRecord(taskRecord);

                    // 6. 更新當前節點
                    this.CurrentNode = targetNode;

                    // 如果到了最後一棒，標記完成
                    if (string.IsNullOrEmpty(targetNode) || targetNode == "EndNode")
                    {
                        this.IsCompleted = true;
                    }

                    return 0; // 成功移至下一節點
                }

                return 1; // 引擎未返回有效結果
            }
            catch (Exception ex)
            {
                // 銀行系統必須詳細記錄錯誤軌跡
                this.AppendTaskRecord(new TaskRecord
                {
                    Action = "EngineError",
                    Remark = ex.Message
                });
                return 1;
            }
        }

        [Column(TypeName = "nvarchar(max)")]
        public string? TaskRecordJson { get; set; }

        [NotMapped]
        public List<TaskRecord> listTaskRecords
        {
            get => string.IsNullOrWhiteSpace(TaskRecordJson)
                ? new List<TaskRecord>()
                : JsonSerializer.Deserialize<List<TaskRecord>>(TaskRecordJson) ?? new List<TaskRecord>();
            set => TaskRecordJson = value is null ? null : JsonSerializer.Serialize(value);
        }

        [Column(TypeName = "nvarchar(max)")]
        public string? CheckInfoDBJson { get; set; }

        /// <summary>
        /// 序列化為 JsonElement，可直接傳入 FeelEngine.EvaluateExpression()
        /// </summary>
        [NotMapped]
        public System.Text.Json.JsonElement? checkInfoDB   // ✅ 明確型別，避免名稱衝突
        {
            get => string.IsNullOrWhiteSpace(CheckInfoDBJson)
                ? null
                : JsonSerializer.Deserialize<System.Text.Json.JsonElement>(CheckInfoDBJson);
            set => CheckInfoDBJson = value is null
                ? null
                : JsonSerializer.Serialize(value.Value);   // ✅ value 是 Nullable，需 .Value
        }

        /// <summary>
        /// 強型別取得 CheckInfoDB，例如 GetCheckInfoDB&lt;CheckInfoDB&gt;()
        /// </summary>
        public T? GetCheckInfoDB<T>() where T : class
            => string.IsNullOrWhiteSpace(CheckInfoDBJson)
                ? null
                : JsonSerializer.Deserialize<T>(CheckInfoDBJson);

        //[Column(TypeName = "nvarchar(max)")]
        //public string? CheckInfoDBJson { get; set; }
        ///// <summary>
        ///// 反序列化後為 JsonElement，可直接傳入 FeelEngine.EvaluateExpression()
        ///// 如需強型別請呼叫 GetCheckInfoDB&lt;T&gt;()
        ///// </summary>
        //[NotMapped]
        //public JsonElement? JsonElement
        //{
        //    get => string.IsNullOrWhiteSpace(CheckInfoDBJson)
        //        ? null
        //        : JsonSerializer.Deserialize<JsonElement>(CheckInfoDBJson);
        //    set => CheckInfoDBJson = value is null ? null : JsonSerializer.Serialize(value);
        //}
        ///// <summary>
        ///// 以強型別取得 CheckInfoDB 內容
        ///// </summary>
        //public T? GetJsonElement<T>() where T : class
        //    => string.IsNullOrWhiteSpace(CheckInfoDBJson)
        //        ? null
        //        : JsonSerializer.Deserialize<T>(CheckInfoDBJson);

        //[NotMapped]
        //public /*CheckInfoDB*/Object? checkInfoDB
        //{
        //    get => string.IsNullOrWhiteSpace(CheckInfoDBJson)
        //        ? null
        //        : JsonSerializer.Deserialize</*CheckInfoDB*/Object>(CheckInfoDBJson);
        //    set => CheckInfoDBJson = value is null ? null : JsonSerializer.Serialize(value);
        //}
    }

    /*
     // ✅ 寫入（從強型別物件）
flow.checkInfoDB = JsonSerializer.SerializeToElement(new CheckInfoDB 
{ 
    checkD = "20250101", 
    amt = 10000 
});

// ✅ 傳入 FeelEngine（接受 JsonElement）
var result = engine.EvaluateExpression(decision.FEELExp, flow.checkInfoDB);

// ✅ 讀出強型別
var info = flow.GetCheckInfoDB<CheckInfoDB>();
Console.WriteLine(info?.checkD); // "20250101"
     
     
     */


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
    public class GenericDecision : /*IExamplesProvider<GenericDecision>,*/ IValidatableObject //角色設定 - 角色群組維護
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
                ActionURL = "./Mycontroller/GetAllUser",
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
}
/* users 
 
 UserName: Agent001  Companycode: VNBank Role: Agent   Claim:  CheckInfoDB :amt>0, amt<10000
 UserName: Agent002  Companycode: VNBank Role: Agent   Claim:  CheckInfoDB :amt>10000
 UserName: Super001  Companycode: VNBank Role: Supervisor   Claim:  CheckInfoDB : amt>0

 */
/* decisions
 ActionURL common/agent
 ActionAcceptRoles Agent
 Format ECheck
 Params CheckInfoDB
 FEELExp  if checkstatus =1 then "0A0A0001" else "0A0A0000"

 ActionURL common/supervisor
 ActionAcceptRoles Supervisor
 Format ECheck
 Params CheckInfoDB
 FEELExp  if checkstatus =1 then "0A0A0001" else "0A0A0000"
 */

/*  flow,  set of dispatches
Dispatch 1:
Object VNBank
Node Agent
Description
 <domain>
    <suffix>dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</suffix>
    <RDN>dc=Agent</RDN>
    <FDN>經辦</FDN>
   </domain>
   <rule>
  <branch01>
     <Qualifier>ERD_a9='0A0A0001'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Supervisor,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch01>
   </rule>
  <branch02>
     <Qualifier>ERD_a9='0A0A0000'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=fail,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch02>
   </rule>
genericDecision  common/agent

 Dispatch 2:
 Object VNBank
 Node Supervisor
 Description
 <domain>
    <suffix>dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</suffix>
    <RDN>dc=Supervisor</RDN>
    <FDN>主管</FDN>
   </domain>
   <rule>
  <branch01>
     <Qualifier>ERD_a9='0A0A0001'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=complete,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch01>
  <branch02>
     <Qualifier>ERD_a9='0A0A0000'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=fail,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch02>
   </rule>
genericDecision  common/supervisor

 Dispatch 3:
 Object VNBank
 Node Supervisor
 Description
 <domain>
    <suffix>dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</suffix>
    <RDN>dc=fail</RDN>
    <FDN>失敗</FDN>
   </domain>
  
 Dispatch 4:
 Object VNBank
 Node Supervisor
 Description
  <domain>
    <suffix>dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</suffix>
    <RDN>dc=complete</RDN>
    <FDN>結束</FDN>
   </domain>
 */



