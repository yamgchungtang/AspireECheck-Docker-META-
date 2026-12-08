using ECheck.Models.API07;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheck.Models;
using NIECheckCommon.Models.ECheckModels;
using NIECheckCommon.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Linq;
using JsonIgnoreAttribute = Newtonsoft.Json.JsonIgnoreAttribute;

namespace NIECheckCommon.Models
{
    public class CheckInfoDB : CheckInfo
    {
        public Int64 Id { get; set; }

        [Display(Name = "日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset IssueDate { get; set; }

        /// <summary>
        /// 欲提示日期， 如暫不提示則為”99999999”
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        [Required]
        public string prsnClrgD { get; set; } = "99999999";
        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
        /// <summary>
        /// 附言欄， 如:押標金用途，無資料時可空白
        /// </summary>
        [Display(Name = "附言欄")]
        //[StringLength(80, MinimumLength = 1)]
        [Required]
        public string comment { get; set; } = " ";

        /// <summary>
        /// 00: n/a 01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示)signedData Object 不限 必要 API 通訊 JWS 簽章
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txType3_1 { get; set; } = "00";

        /// <summary>
        /// 00: n/a 01:退回，02:作廢，03:撤銷付款委託通知，04:取消撤銷付款委託通知，05:退票假處份通知06:交易結果通知10:本所代為操作重行提示，11:本所代為操作退回，12:本所代為操作作廢        
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txType4_1 { get; set; } = "00";

        /// <summary>
        /// 融資銀行代號 txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資銀行代號")]
        [StringLength(7, MinimumLength = 7)]
        public string? discntBkCod { get; set; } = null;

        /// <summary>
        /// 融資備償專戶帳號，右靠左補0 txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資備償專戶帳號")]
        [StringLength(7, MinimumLength = 7)]
        public string? discntAcctNo { get; set; } = null;

        /// <summary>
        /// 融資申請人ID txType=”03”則為必要
        /// </summary>
        [Display(Name = "融資申請人ID")]
        [StringLength(16, MinimumLength = 16)]
        public string? discntID { get; set; } = null;

        /// <summary>
        /// 票據狀態 "01" send pending confirm  "02" endorse pending confirm "03"; // confirmed norma
        ///  "01" => "簽發待確認", "02" => "背書待確認", "03" => "正常確認",
        ///  "04" => "待支付",   "05" => "已支付", "06" => "變更待確認",
        /// </summary>
        /// 
        [StringLength(2, MinimumLength = 2)]
        public string? checkstatus3 { get; set; } = "00";


        /// <summary>
        /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
        /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉讓成功
        /// )、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。
        /// 1.2 簽發申請/背書轉讓API回應訊息內容 not required
        /// api 4.0 request required 
        /// </summary>
        //[Display(Name = "票據狀態")]
        //[StringLength(10, MinimumLength = 1)]
        //[Required]
        //public string checkstatus { get; set; } = "N/A";

        /// <summary>
        /// 兌付狀態 "01" not  presented  "02"  presented
        /// </summary>
        //[Display(Name = "兌付狀態")]
        //[StringLength(10, MinimumLength = 1)]
        //[Required]
        //public string paidstatus { get; set; } = "01";



        /// <summary>
        /// 兌付狀態 01: not paid 02: paid 03: part paid 04: refused 05: return 06: other paid status
        /// </summary>
        //[Display(Name = "兌付狀態")]
        //[StringLength(10, MinimumLength = 1)]
        //[Required]
        //public string paidstatus { get; set; } = "01";

        /// <summary>
        /// 00: n/a 01:簽發支票，02:背書轉讓，03:轉存
        /// </summary>
        [StringLength(2, MinimumLength = 2)]
        [Required]
        public string txType1_1 { get; set; } = "00";

        // [ValidateNever]：InCheckInfoDBsController/OutCheckInfoDBsController 的 PutCheckInfoDB 端點
        // 刻意不對這些巢狀集合做完整驗證（原本以執行時字串前綴比對 ModelState.Keys 來忽略這些欄位，
        // 見該兩個 Controller 的 ignorePrefixes）。改用 [ValidateNever] 讓 ASP.NET Core 的自動模型驗證
        // 從源頭就不檢查這些屬性，其語意與原本的執行時過濾邏輯相同，但同時也對新啟用的
        // ApiBehaviorOptions.InvalidModelStateResponseFactory 自動短路機制生效——否則這兩個 PUT 端點
        // 會因為這些集合中的巢狀驗證錯誤被自動攔截，即使呼叫端原本就不打算送出這些集合的完整資料。
        [ValidateNever]
        public List<EndorsementDB> listEndorsementDB { get; set; } = new List<EndorsementDB>();
        [ValidateNever]
        public List<EndorsementExtendedDB> listEndorsementExtendedDB { get; set; } = new List<EndorsementExtendedDB>();
        [ValidateNever]
        public List<ProofDB> listProofDB { get; set; } = new List<ProofDB>();
        [ValidateNever]
        public List<BondDB> listBondDB { get; set; } = new List<BondDB>();
        //public List<ProofAttachDB> listProofAttachDB { get; set; } = new List<ProofAttachDB>();

        //public RefundInfoDB refundInfoDB { get; set; } = new RefundInfoDB();
        [ValidateNever]
        public RefundInfoDB? refundInfoDB { get; set; } /*= new();*/
        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }

    public class CheckInfo6_1_In /*: CheckInfo6_1*/
    {
        /// <summary>
        /// 欲提示日期， 如暫不提示則為”99999999”
        /// </summary>
        //[StringLength(8, MinimumLength = 8)]
        public string? prsnClrgD { get; set; } = "99999999";

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) 
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        [StringLength(8)]
        public string? checkD { get; set; } = null;
        /// <summary>
        /// 提示行代號
        /// </summary>
        [Display(Name = "提示行代號")]
        //[StringLength(7, MinimumLength = 0)]
        public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// 00: n/a 01:退回，02:作廢，03:融資註記04:取消融資註記，05:撤銷付款委託06:取消撤銷付款委託，07:當日提示(含重行提示)signedData Object 不限 必要 API 通訊 JWS 簽章
        /// </summary>
        //[StringLength(2, MinimumLength = 0)]
        public string? txType3_1 { get; set; } = null;


        /// <summary>
        /// 00: n/a 01:退回，02:作廢，03:撤銷付款委託通知，04:取消撤銷付款委託通知，05:退票假處份通知06:交易結果通知10:本所代為操作重行提示，11:本所代為操作退回，12:本所代為操作作廢        
        /// </summary>
        //[StringLength(2, MinimumLength = 2)]
      
        public string? txType4_1 { get; set; } = null;


        /// <summary>
        /// 00: n/a 01:簽發支票，02:背書轉讓，03:轉存
        /// </summary>
        //[StringLength(2, MinimumLength = 0)]
        public string? txType1_1 { get; set; } = null;

        /// <summary>
        /// 執票人帳號，受款人之銀行往來帳號，右靠左補0，需填滿16 位
        /// </summary>
        [Display(Name = "執票人帳號")]
        //[StringLength(16, MinimumLength = 0)]
        public string? payeeAcctInfo { get; set; } = null;


        /// <summary>
        /// 票據狀態 "01": issue pending confirm  "02": endorse pending confirm "03": confirmed normal  04: to be paid 05: paid  06: alter pending confirm 03_01...
        /// </summary>
        [Display(Name = "票據狀態")]
        //[StringLength(10, MinimumLength = 0)]
        public string? checkstatus { get; set; } = null;


        /// <summary>
        /// 票據狀態註: 票據狀態:存入託收(退回)、失效(作廢)、無法提示交換(撤銷付款委託)、存入託收
        /// (取消撤銷付款委託)、提示交換(重行提示)、存入託收(簽發成功)、存入託收(背書轉
        /// 讓成功)、託收失敗(簽發失敗)、託收失敗(背書轉讓失敗)。
        /// </summary>
        [Display(Name = "票據狀態API4")]
        //[StringLength(10, MinimumLength = 1)]
        public string? checkstatus3 { get; set; } = null;

        /// <summary>
        /// 兌付狀態 
        /// </summary>
        [Display(Name = "兌付狀態")]
        //[StringLength(10, MinimumLength = 0)]
        public string? paidstatus { get; set; } = null;


        //[StringLength(2, MinimumLength = 0)]

        public string? checkType { get; set; } = "61";

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]

        public string? checkNo
        {
            get; set;
        } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        //[StringLength(16, MinimumLength = 0)]

        public string? drwrAcctNo { get; set; } = null;


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        //[StringLength(9, MinimumLength = 0)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 查詢日期起
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? inquBegD { get; set; } = null;

        /// <summary>
        /// 查詢日期迄
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? inquEndD { get; set; } = null;

    }

    public class BondDB : Bond
    {
        public Int64 Id { get; set; }

        [Display(Name = "單據日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset BondDate { get; set; }

        public Int64 CheckInfoDBId { get; set; } /*= null!;*/
        [JsonIgnore]
        public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

    }

    public class EndorsementDB : Endorsement
    {
        public Int64 Id { get; set; }

        [Display(Name = "轉讓日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset EndorseDate { get; set; }

        public Int64 CheckInfoDBId { get; set; } /*= null!;*/
        [JsonIgnore]
        public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

    }

    public class EndorsementExtendedDB : EndorsementExtended
    {
        public Int64 Id { get; set; }
        [Display(Name = "轉讓日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset EndorseExtendedDate { get; set; }

        public Int64 CheckInfoDBId { get; set; } /*= null!;*/
        [JsonIgnore]
        public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

    }

    public class ProofDB : Proof
    {
        public Int64 Id { get; set; }

        //[Display(Name = "轉讓日期")]
        //[DataType(DataType.Date)]
        //[DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        //public DateTimeOffset ProofDate { get; set; }

        public Int64 CheckInfoDBId { get; set; } /*= null!;*/
        [JsonIgnore]
        public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

        /// <summary>
        /// 附件檔案集合 (One-to-Many)
        /// </summary>
        public List<ProofAttachFileDB>? listAttachFiles { get; set; } = null;

        public ProofDTO toDTO()
        {
            ProofDTO prooDTO = new();
            prooDTO.ProofName = this.ProofName;
            prooDTO.ProofDate = this.ProofDate;
            prooDTO.ProofNumber = this.ProofNumber;
            prooDTO.AttachFiles = new();
            //int order = 0;
            foreach (var item in this.listAttachFiles)
            {
                ProofAttachFileDB proofAttachFileDB = new ProofAttachFileDB();
                var str = item.FileContent;
                prooDTO.AttachFiles.Add(str);
            }
            return prooDTO;
        }

    }


    //[Table("ProofAttachFiles")]
    //public class ProofAttachFileDB
    //{
    //    [Key]
    //    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    //    public long Id { get; set; }

    //    /// <summary>
    //    /// 所屬單據 ID (外鍵)
    //    /// </summary>
    //    [Required]
    //    [Display(Name = "所屬單據 ID (外鍵)")]
    //    public long ProofId { get; set; }

    //    /// <summary>
    //    /// 附件檔案內容 (Base64)
    //    /// </summary>
    //    [Required]
    //    [Column(TypeName = "nvarchar(max)")]
    //    [Display(Name = "附件檔案內容")]
    //    public string FileContent { get; set; } = string.Empty;

    //    /// <summary>
    //    /// 檔案順序
    //    /// </summary>
    //    [Display(Name = "檔案順序")]
    //    public int FileOrder { get; set; }

    //    /// <summary>
    //    /// 建立時間
    //    /// </summary>
    //    [Display(Name = "建立時間")]
    //    public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.UtcNow;

    //    // 導覽屬性
    //    [ForeignKey(nameof(ProofId))]
    //    [Display(Name = "導覽屬性")]
    //    public ProofDB Proof { get; set; } = null!;
    //}


    [Table("ProofAttachFiles")]
    public class ProofAttachFileDB
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [Display(Name = "所屬單據 ID (外鍵)")]
        public long ProofId { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(max)")]
        [Display(Name = "附件檔案內容")]
        public string FileContent { get; set; } = string.Empty;

        [Display(Name = "檔案順序")]
        public int FileOrder { get; set; }

        [Display(Name = "建立時間")]
        public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.UtcNow;

        [ForeignKey(nameof(ProofId))]
        [Display(Name = "導覽屬性")]
        [Newtonsoft.Json.JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public ProofDB Proof { get; set; } = null!;
    }

    public class PaidFTPRecordDB: PaidFTPRecord
    {
        public Int64 Id { get; set; }
        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset PaidFTPRecordDate { get; set; }
       
    }

 
    public class PaidFTPRecordDBQuery
    {
        [Display(Name = "處理日期開始")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? PaidFTPRecordDateBegin { get; set; } = null;

        [Display(Name = "處理日期結束")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? PaidFTPRecordDateEnd { get; set; } = null;

        /// <summary>
        /// 提示行代號 ==> "mrdf_send_bank" 05009830
        /// </summary>
        [Display(Name = "提示行代號")]
        [StringLength(8, MinimumLength = 8)]
        public string? payeeBkCod { get; set; } = null;


        [StringLength(3, MinimumLength = 3)]
        public string? blank1 { get; set; } = null;

        /// <summary>
        /// 支票號碼，前2 位為英文字軌，後7位為數字  mrdf_bill_no 0277679
        /// </summary>
        [Display(Name = "支票號碼")]
        [StringLength(9, MinimumLength = 9)]
        public string? checkNo { get; set; } = null;


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// 付款行代號為2碼交換所別”01”+銀行代號前6碼
        /// </summary>
        [StringLength(8, MinimumLength = 8)]
        public string? payingBkCod { get; set; } = null;


        [StringLength(5, MinimumLength = 5)]
        public string? blank2 { get; set; } = null;

        /// <summary>
        ///發票人帳號 mrdf_acc_id_no   05327002330
        /// </summary>
        [Display(Name = "發票人帳號")]
        [StringLength(9, MinimumLength = 9)]
        public string? drwrAcctNo { get; set; } = null;

        [StringLength(4, MinimumLength = 4)]
        public string? backup { get; set; } = null;


        /// <summary>
        /// 票據種類，如以下值： "61": 電子支票
        /// </summary>
        [Display(Name = "票據種類")]
        [StringLength(2, MinimumLength = 2)]

        public string? checkType { get; set; } = null;

        /// <summary>
        /// 金額，單位為元，必須為整數   mrdf_txn_amt  1754196
        [Display(Name = "金額(元)")]
        [Range(0, 9999999999)]  // 驗證數值範圍（10位數最大值）
        public int? amt { get; set; } = null;

        /// <summary>
        /// 發票日，格式為yyyyMMdd (西元年) mrdf_txn_date
        /// </summary>
        [Display(Name = "發票日")]
        [StringLength(8, MinimumLength = 8)]
        public string? exDate { get; set; } = null;


        [StringLength(2, MinimumLength = 2)]
        public string? machineCode { get; set; } = null;

        [StringLength(1, MinimumLength = 1)]
        public string? reserve { get; set; } = null;

    }


    //public class ProofDB
    //{
    //    public Int64 Id { get; set; }
    //    public int proofCount { get; set; }
    //    [JsonProperty("proof")]
    //    public List<ProofItemDB> proofItems { get; set; }

    //    [Display(Name = "單據日期")]
    //    [DataType(DataType.Date)]
    //    [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
    //    public DateTimeOffset ProofSubmitDate { get; set; }

    //    public Int64 CheckInfoDBId { get; set; } /*= null!;*/
    //    [JsonIgnore]
    //    public virtual CheckInfoDB checkInfoDB { get; set; } = null!;
    //}


    //public class ProofItemDB
    //{
    //    public Int64 Id { get; set; }

    //    [Display(Name = "單據日期")]
    //    [DataType(DataType.Date)]
    //    [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
    //    public DateTimeOffset ProofSubmitDate { get; set; }

    //    public Int64 ProofDBId { get; set; } /*= null!;*/
    //    [JsonIgnore]
    //    public virtual ProofDB proofDB { get; set; } = null!;

    //}
    //public class ProofAttachDB : ProofAttach
    //{
    //    public Int64 Id { get; set; }

    //    [Display(Name = "附件檔案日期")]
    //    [DataType(DataType.Date)]
    //    [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
    //    public DateTimeOffset ProofAttachDate { get; set; }

    //    public Int64 CheckInfoDBId { get; set; } /*= null!;*/
    //    [JsonIgnore]
    //    public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

    //}

    public class RefundInfoDB : RefundInfo
    {
        public Int64 Id { get; set; }

        [Display(Name = "單據日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset RefundInfoDate { get; set; }

        public Int64 CheckInfoDBId { get; set; } /*= null!;*/
        [JsonIgnore]
        public virtual CheckInfoDB checkInfoDB { get; set; } = null!;

    }

    public class UnsignedData8DB: /*UnsignedDataPayload8_1*/ECheck.Models.API09.UserUnsignedData
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;  // 

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [JsonProperty("ListUnsignedData8DBProcesseds")]
        [JsonPropertyName("ListUnsignedData8DBProcesseds")]
        public List<UnsignedData8DBProcessed>? ListUnsignedData8DBProcesseds { get; set; }  
    }

    public class UnsignedData8DBProcessed : ECheck.Models.API10.UserUnsignedData
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UnsignedData8DBId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UnsignedData8DB? unsignedData8DB { get; set; }
    }

    public class UnsignedData8DBQuery
    {
        /// <summary>
        /// 提示交換筆數
        /// </summary>
        [Display(Name = "提示交換筆數")]
        [StringLength(6, MinimumLength = 1)]
        public string? prsnClrgN { get; set; } = null;

        /// <summary>
        /// 提示交換總金額
        /// </summary>
        [StringLength(14, MinimumLength = 1)]
        [Display(Name = "交換總金額")]
        public string? prsnClrgTotal { get; set; } = null;

        /// <summary>
        /// 提示交換日
        /// </summary>
        [StringLength(8, MinimumLength = 0)]
        [Display(Name = "提示交換日")]
        public string? prsnClrgD { get; set; } = null;


        /// <summary>
        /// 提示行代號，其格式為 2 碼交換區碼+3 碼銀行代碼+3 碼分行代碼
        /// </summary>
        //[StringLength(7, MinimumLength = 0)]
        [Display(Name = "提示行代號")]
        public string? payeeBkCod { get; set; } = null;

        /// <summary>
        /// FTP 連結 IP
        /// </summary>
        [StringLength(10, MinimumLength = 0)]
        [Display(Name = "FTP連結IP")]
        public string? prsnClrgFTP { get; set; } = null;
        /// <summary>
        /// FTP 應提示交換明細檔      p+8 碼銀行代碼 EC_b+7碼銀行代碼_FILE002  FTP 應提示交換明細檔
        //        p+8 碼銀行代碼_FILE002
        /// </summary>
        [StringLength(17, MinimumLength = 0)]
        [Display(Name = "交換明細檔")]
        public string? prsnClrgFile { get; set; } = null;

        /// <summary>
        /// 應提示交換明細檔時間戳記 “2024-11-19T00:05:23+08:00”
        /// </summary>
        [StringLength(25, MinimumLength = 0)]
        [Display(Name = "明細檔時間戳記")]
        public string? prsnClrgFileTime { get; set; } = null;

        /// <summary>
        /// 註解
        /// </summary>
        [StringLength(80, MinimumLength = 0)]
        [Display(Name = "註解")]
        public string? comment { get; set; } = null;


        [Display(Name = "處理日期開始")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDateBegin { get; set; } = null;

        [Display(Name = "處理日期結束")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDateEnd { get; set; } = null;

        [Display(Name = "收件日期開始")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDateBegin { get; set; } = null;

        [Display(Name = "收件日期結束")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDateEnd { get; set; } = null;
    }


    public class UnsignedData10DB : UnsignedDataPayload10_1
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [JsonProperty("ListUnsignedData10DBProcesseds")]
        [JsonPropertyName("ListUnsignedData10DBProcesseds")]
        public List<UnsignedData10DBProcessed>? ListUnsignedData10DBProcesseds { get; set; }
    }

    public class UnsignedData11DBProcessed : UnsignedData10DBProcessed
    {
    }
    public class UnsignedData10DBProcessed : /*UnsignedDataPayload10_1*/RetrieveReturnedCheckControlHeaderRecord
    // BUG FIX (2026-10-27): base type had been changed to RetrieveReturnedCheckDetailRecord (the
    // 明細錄/detail-record type the separate "退票" feature's RetrieveReturnedCheckDetailRecordWindow
    // builds standalone instances of, held in UnsignedData10DBRow.ReturnedDetailRecords - see that
    // property's own doc comment), which has none of rhBof/rhCdata/rhTdate/rhTtime/rhSorg/rhRorg/
    // rhFiller - breaking UD10AddProcessedButton_Click (NIBankECheckPane.xaml.cs) and the
    // UD10ProcessedHistorySelector ComboBox's rh*-field bindings (NIBankECheckPane.xaml), both of
    // which are unrelated to "退票" and depend on this type staying the 控制首錄
    // (RetrieveReturnedCheckControlHeaderRecord, V4 規格書 P.206) it always was. Reverted.
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;


        [Display(Name = "內容")]
        public string? content { get; set; } = null;

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 UnsignedData10DBId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public UnsignedData10DB? unsignedData10DB { get; set; }
    }
    public class UnsignedData10DBQuery
    {
        /// <summary>
        /// 提回付款筆數
        /// </summary>
        //[StringLength(6, MinimumLength = 1)]
        public string? paidInfoN { get; set; } = null;


        /// <summary>
        /// 提回付款總金額
        /// </summary>
        //[StringLength(14, MinimumLength = 1)]
        public string? paidInfoTotal { get; set; } = null;

        /// <summary>
        /// 提回交換日
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? paidInfoD { get; set; } = null;
        /// <summary>
        /// 提回行代號，其格式為 2 碼交換區碼+3 碼銀行代碼+3 碼分行代碼
        /// </summary>
        //[StringLength(8, MinimumLength = 0)]
        public string? paidBkCod { get; set; } = null;

        /// <summary>
        /// FTP 連結 IP 
        /// </summary>
        //[StringLength(10, MinimumLength = 10)]
        public string? paidInfoFTP { get; set; } = null;
        /// <summary>
        /// FTP 提回付款明細檔名8 碼銀行代碼
        /// </summary>
        //[StringLength(9, MinimumLength = 9)]
        public string? paidInfoFile { get; set; } = null;

        /// <summary>
        /// 應提示交換明細檔時間戳記 “2024-11-19T00:05:23+08:00”
        /// </summary>
        //[StringLength(25, MinimumLength = 25)]
        public string? paidInfoFileTime { get; set; } = null;

        /// <summary>
        /// comment 
        /// </summary>
        public string comment { get; set; } = "";

        [Display(Name = "處理日期開始")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDateBegin { get; set; } = null;

        [Display(Name = "處理日期結束")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDateEnd { get; set; } = null;

        [Display(Name = "收件日期開始")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDateBegin { get; set; } = null;

        [Display(Name = "收件日期結束")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDateEnd { get; set; } = null;

    }

    public class SubmitReturnedDB 
    {
        public Int64 Id { get; set; }


        /// <summary>接收單位代號（PH-RORG），固定值 '019990250'。</summary>
        [Display(Name = "接收單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string phRorg { get; set; } = "019990250";

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;  // ascii serialize of list of SubmitReturnedCheckDetailRecord

        [Display(Name = "首錄")]
        public string? header { get; set; } = null;  // json of SubmitReturnedCheckControlHeaderRecord

        [Display(Name = "尾錄")]
        public string? trailer { get; set; } = null;  // json of SubmitReturnedCheckControlTrailerRecord

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [JsonProperty("ListSubmitReturnedDBProcesseds")]
        [JsonPropertyName("ListSubmitReturnedDBProcesseds")]
        public List<SubmitReturnedDBProcessed>? ListSubmitReturnedDBProcesseds { get; set; }
    }
    public class SubmitReturnedDBProcessed 
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;  // json of objects

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 SubmitReturnedDBId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public SubmitReturnedDB? submitReturnedDB { get; set; }
    }
    public class SubmitReturnedDBQuery
    {
        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;
    }

    public class SubmitReturnedDBQueryEx : SubmitReturnedDBQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }

    public class RetrieveReturnedCheckDetailRecordDB : RetrieveReturnedCheckDetailRecord
    {
        public Int64 Id { get; set; }
    }

    public class RetrieveReturnDB
    {
        public Int64 Id { get; set; }

        /// <summary>發送單位代號（PH-SORG），代表行代號。</summary>
        [Display(Name = "發送單位代號")]
        [StringLength(9, MinimumLength = 9)]
        [Required]
        public string phSorg { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;  // ascii serialize of list of SubmitReturnedCheckDetailRecord

        [Display(Name = "首錄")]
        public string? header { get; set; } = null;  // json of SubmitReturnedCheckControlHeaderRecord

        [Display(Name = "尾錄")]
        public string? trailer { get; set; } = null;  // json of SubmitReturnedCheckControlTrailerRecord

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [JsonProperty("ListRetrieveReturnDBProcesseds")]
        [JsonPropertyName("ListRetrieveReturnDBProcesseds")]
        public List<RetrieveReturnDBProcessed>? ListRetrieveReturnDBProcesseds { get; set; }
    }
    public class RetrieveReturnDBProcessed
    {
        public Int64 Id { get; set; }

        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "內容")]
        public string? content { get; set; } = null;  // json of objects

        /// <summary>
        /// 處理狀態 00:  01
        /// </summary>
        [StringLength(300)]
        [Display(Name = "處理狀態")]
        public string? ProcessStatus { get; set; } = "00";

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 RetrieveReturnDBId  { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public RetrieveReturnDB? retrieveReturnDB { get; set; }
    }
    public class RetrieveReturnDBQuery
    {
        [Display(Name = "處理日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ProcessDate { get; set; } = null;

        [Display(Name = "收件日期")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyyMMdd}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReceiveDate { get; set; } = null;
    }

    public class RetrieveReturnDBQueryEx : RetrieveReturnDBQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }

    public class SignedDataMsgDB
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// 發送此API 的銀行代號 
        /// </summary>
        [StringLength(7)]
        [Display(Name = "發送此API的銀行代號")]
        //[Required]
        public string sourceID { get; set; }
        /// <summary>
        /// 發送此API 的銀行代號  9990250
        /// </summary>
        [StringLength(7)]
        //[Required]
        [Display(Name = "收到此API的銀行代號")]
        public string destID { get; set; }
        /// <summary> 回應代碼 (例如 0000 表示成功) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(4, MinimumLength = 4)]
        [Display(Name = "回應代碼")]
        [JsonProperty("rCode")]
        [JsonPropertyName("rCode")]
        public string rCode { get; set; } // [cite: 263, 265, 267, 303]

        /// <summary> 回應代碼的中文訊息說明 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(300)]
        [Display(Name = "回應代碼說明")]
        [JsonProperty("rCodeDesc")]
        [JsonPropertyName("rCodeDesc")]
        public string rCodeDesc { get; set; } // [cite: 268, 270, 276]

        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10)]
        public string? seqNo { get; set; } = null;

        /// <summary>
        /// 訊息發送時間，採用yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm 格式(Taipei 時區)，例如：'2024-07-02T10:20:30+08:00' 
        /// </summary>
        //[StringLength(25)]
        //[Required]
        [Display(Name = "訊息發送時間")]
        public string time { get; set; }
        /// <summary>
        /// true:重送交易 false:非重送交易 預設值為false
        /// </summary>
        [Display(Name = "重送")]
        public bool flagType { get; set; } = false;
        /// <summary>
        /// Json string of the message, request
        /// </summary>
        [Display(Name = "傳送的交易")]
        public string? msgJsonRequest { get; set; }
        /// <summary>
        /// Json string of the message, request
        /// </summary>
        /// </summary>
        [Display(Name = "回覆的交易")]
        //[Column(TypeName = "nvarchar(max)")]  // ⬅️ 加上這行
        public string? msgJsonReply { get; set; }


        [Display(Name = "Request日期")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? RequestDateTime { get; set; } = null;


        [Display(Name = "Reply日期")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? ReplyDateTime { get; set; } = null;


        /// <summary>
        /// 訊息代碼
        /// </summary>
        [Display(Name = "訊息代碼")]
        public string msgCode { get; set; }


        public int? ResponseStatusCode { get; set; } = null;

        /// <summary> 原交易的交易日期時間，格式：yyyyMMddHHmmss </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(14, MinimumLength = 14, ErrorMessage = "{0}長度必須為 14 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])(0\d|1\d|2[0-3])[0-5]\d[0-5]\d$", ErrorMessage = "{0}格式必須為 yyyyMMddHHmmss")]
        [Display(Name = "原交易日期時間")]
        [JsonProperty("txDateTime")]
        [JsonPropertyName("txDateTime")]
        public string txDateTime { get; set; } //[cite: 6]
        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        /// <summary> 報表對帳營業日期，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8)]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "{0}格式必須為 yyyyMMdd")]
        [Display(Name = "對帳日期")]
        [JsonProperty("bizDate")]
        [JsonPropertyName("bizDate")]
        public string bizDate { get; set; } // [cite: 272, 274, 277]

        /// <summary> 交易成功後的支票狀態 (如：簽發、背書轉讓、改存) </summary>
        [StringLength(20)]
        [Display(Name = "支票狀態")]
        [JsonProperty("checkStatus")]
        [JsonPropertyName("checkStatus")]
        public string checkStatus { get; set; } // [cite: 279, 280, 283]

        [StringLength(256)]
        [Display(Name = "物件名稱")]
        [JsonProperty("objectName")]
        [JsonPropertyName("objectName")]
        public string objectName { get; set; } // [cite: 279, 280, 283]

        // BUG FIX (2026-10-27): new column - required by OutGoingController.UpdateSignedDataResponse8Async's
        // "signedDataMsgDB.payerTxID = response.txId;" (marked "JUST FOR TRACEABILITY - omit from JSON"),
        // which referenced this property even though it was never declared here. Nullable/no [Required]
        // so existing rows and existing INSERT paths that never set it keep working unchanged. Deliberately
        // not [JsonIgnore]'d here (unlike ECheckTransferResponseBase.txId in Request.cs) since this is the
        // DB-entity side, not the wire-format side - msgJsonReply already omits it because it serializes
        // `response`, not this entity. NEW EF-MAPPED COLUMN: needs Add-Migration + Update-Database in
        // Visual Studio before this will run against a real database (cannot be done from this environment).
        /// <summary> 外部交易識別碼，僅供追蹤用 </summary>
        [StringLength(50)]
        [Display(Name = "外部交易識別碼")]
        public string? payerTxID { get; set; }

        public TxListItem txListItem { get; set; } = null!;

    }



    public class TxListItem: CheckInfoTrace
    {
        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 Id { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public Int64 SignedDataMsgDBId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [Newtonsoft.Json.JsonIgnore]
        public SignedDataMsgDB? signedDataMsgDB { get; set; }

    }

    public class CheckInfoTrace: ECheck.Models.API07.TxListItem
    {
        /// <summary> 支票號碼 (前2位英文字軌 + 後7位數字) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "{0}固定為 9 碼")]
        [RegularExpression(@"^[A-Z]{2}\d{7}$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "支票號碼")]
        [JsonProperty("checkNo")]
        [JsonPropertyName("checkNo")]
        public string checkNo { get; set; } = "AA9999999"; // [cite: 154, 167, 186]

        /// <summary> 支票票載發票日，格式：yyyyMMdd </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "{0}必須為 8 碼")]
        [RegularExpression(@"^(19|20)\d{2}(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])$", ErrorMessage = "{0}格式不符")]
        [Display(Name = "發票日")]
        [JsonProperty("checkD")]
        [JsonPropertyName("checkD")]
        public string checkD { get; set; } = "99999999"; // [cite: 154, 167, 186]

        ///// <summary> 幣別代號，固定使用 "TWD" 台幣 </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[StringLength(3, MinimumLength = 3)]
        //[RegularExpression(@"^TWD$", ErrorMessage = "{0}固定使用 'TWD'")]
        //[Display(Name = "幣別代號")]
        //[JsonProperty("currCod")]
        //[JsonPropertyName("currCod")]
        //public string currCod { get; set; } = "TWD"; // [cite: 154, 167, 186]

        ///// <summary> 支票金額 (整數，單位：元) </summary>
        //[Required(ErrorMessage = "{0}為必要欄位")]
        //[Range(1, 9999999999, ErrorMessage = "{0}金額超出範圍")]
        //[Display(Name = "金額")]
        //[JsonProperty("amt")]
        //[JsonPropertyName("amt")]
        //public long amt { get; set; } // [cite: 154, 167, 186]

        /// <summary> 支票種類 (61:電子支票, 62:電子本行支票) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^(61|62)$", ErrorMessage = "{0}必須為 '61' 或 '62'")]
        [Display(Name = "支票種類")]
        [JsonProperty("checkType")]
        [JsonPropertyName("checkType")]
        public string checkType { get; set; } = "61"; // [cite: 154, 167, 186]

        /// <summary> 付款行代號 (2碼交換區碼 + 3碼銀行代碼 + 4碼分行代碼) </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "{0}必須為 9 碼數字")]
        [Display(Name = "付款行代號")]
        [JsonProperty("payingBkCod")]
        [JsonPropertyName("payingBkCod")]
        public string payingBkCod { get; set; } = "999999999"; // [cite: 154, 167, 186]

        /// <summary> 發票人於付款行開立之支票存款帳號 </summary>
        [Required(ErrorMessage = "{0}為必要欄位")]
        [StringLength(9, MinimumLength = 1)]
        [RegularExpression(@"^\d{1,9}$")]
        [Display(Name = "發票人帳號")]
        [JsonProperty("drwrAcctNo")]
        [JsonPropertyName("drwrAcctNo")]
        public string drwrAcctNo { get; set; } = "9"; // [cite: 154, 175, 197]

        // Moved up from TxListItem (the derived DB-entity class) - this is genuinely trace data, not
        // entity-only plumbing (unlike Id/SignedDataMsgDBId/signedDataMsgDB), and CheckDBEx already has
        // its own real prsnClrgD value (ToTxListItem in API4.cs now copies it across explicitly). Living
        // here lets it flow through CreateMap<MapEx.CheckDBEx, CheckInfoTrace>() and
        // CreateMap<TxListItem, CheckInfoTrace>().ReverseMap() like every other shared field, instead of
        // being dropped on every path that only builds as far as CheckInfoTrace. EF still maps this to
        // the same TxListItem table column as before - CheckInfoTrace isn't a separately-tracked entity,
        // so moving the declaration within the class hierarchy doesn't change the schema.
        /// <summary> 提示交換日 (txType="07" 且 rCode="0000" 時必要) </summary>
        [StringLength(8, MinimumLength = 8)]
        [Display(Name = "提示交換日")]
        [JsonProperty("prsnClrgD")]
        [JsonPropertyName("prsnClrgD")]
        public string prsnClrgD { get; set; } = "99999999";
    }


    /// <summary>
    /// 用於篩選簽署資料訊息 (SignedDataMsgDB) 的查詢參數模型。
    /// </summary>
    public class SignedDataMsgDBQuery
    {
        /// <summary>
        /// 查詢請求時間的起始點（大於或等於此時間）。
        /// </summary>
        [Display(Name = "請求時間的起始點")]
        public DateTime? RequestDateTimeBegin { get; set; } = null!;

        /// <summary>
        /// 查詢請求時間的結束點（小於或等於此時間）。
        /// </summary>
        [Display(Name = "請求時間的結束點")]
        public DateTime? RequestDateTimeEnd { get; set; } = null!;

        /// <summary>
        /// 查詢回覆時間的起始點（大於或等於此時間）。
        /// </summary>
        [Display(Name = "回覆時間的起始點")]
        public DateTime? ReplyDateTimeBegin { get; set; } = null!;

        /// <summary>
        /// 查詢回覆時間的結束點（小於或等於此時間）。
        /// </summary>
        [Display(Name = "回覆時間的結束點")]
        public DateTime? ReplyDateTimeEnd { get; set; } = null!;

        /// <summary>
        /// 來源端識別碼 (Source ID)，支援前綴匹配 (StartsWith)。
        /// </summary>
        [Display(Name = "來源端識別碼")]
        public string? sourceID { get; set; } = null!;

        /// <summary>
        /// 目的端識別碼 (Destination ID)，支援前綴匹配 (StartsWith)。
        /// </summary>
        [Display(Name = "目的端識別碼")]
        public string? destID { get; set; } = null!;


        /// <summary>
        /// 系統交易識別碼
        /// </summary>
        [StringLength(10)]
        public string? seqNo { get; set; } = null;

        /// <summary>
        /// 訊息代碼 (Message Code)，例如交易類型代碼，支援前綴匹配 (StartsWith)。
        /// </summary>
        [Display(Name = "訊息代碼")]
        public string? msgCode { get; set; } = null!;

        /// <summary>
        /// 交易序號 (Transaction Number)，採精確匹配。
        /// </summary>
        [Display(Name = "交易序號")]
        public string? txNo { get; set; } = null!;

        /// <summary>
        /// 時間戳記字串（若有特定格式需求時使用）。
        /// </summary>
        [Display(Name = "時間戳記字串")]
        public string?  time { get; set; } = null!;
        /// <summary>
        /// Json string of the message, request
        /// </summary>
        [Display(Name = "傳送的交易")]
        public string? msgJsonRequest { get; set; }
        /// <summary>
        /// Json string of the message, request
        /// </summary>
        /// </summary>
        [Display(Name = "回覆的交易")]
        public string? msgJsonReply { get; set; }
    }

    public class SignedDataMsgDBQueryEx : SignedDataMsgDBQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
   

    /// <summary>
    /// 支票戶的基本資料
    /// </summary>
    [Index("drwrAcctNo", Name = "IX_CheckAccountInfoDB_drwrAcctNo")]
    public class CheckAccountInfoDB : CheckAccountInfo
    {
        public Int64 Id { get; set; }

        /// <summary>
        /// 提示行代號
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        //[Required]
        public string payeeBkCod { get; set; } = "9990001";


        /// <summary>
        /// 付款行代號，其格式為2 碼交換區碼+3 碼銀行代碼+4 碼分行代碼 (01)台北市、新北市、基隆市、宜蘭縣 (07)桃園市 (08)新竹縣市 (03)台中市、彰化縣、南投縣、苗栗縣、雲林縣 (14)嘉義縣市 (04)台南市  (05)高雄市、屏東縣 (19)花蓮縣 (20)台東縣 (21)澎湖縣
        /// </summary>
        [StringLength(9)]
        public string? payingBkCod { get; set; } = null;

        /// <summary>
        /// 發票人帳號(支存帳號) 
        /// </summary>
        [StringLength(9, MinimumLength = 9)]
        [Required]
        [Display(Name = "發票人帳號")]
        public string drwrAcctNo { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        /// <summary>
        /// 支票號碼前綴
        /// </summary>
        [StringLength(7, MinimumLength = 0)]
        [Display(Name = "支票號碼前綴")]
        public string checkNoPrefix { get; set; } = "EK";
        /// <summary>
        /// 支票號碼
        /// </summary>
        [StringLength(7, MinimumLength = 7)]
        [Display(Name = "下一個支票號碼")]
        public string checkNoNow { get; set; } = string.Empty;
        /// <summary>
        /// 剩餘支票數
        /// </summary>
        [Display(Name = "剩餘支票數")]
        public int availCheckCount { get; set; } = 0;
        /// <summary>
        /// 決策規則
        /// </summary>
        [Display(Name = "決策規則")]
        public string decisionRule { get; set; } = string.Empty;
        /// <summary>
        /// 增加數量日期
        /// </summary>
        [Display(Name = "增加數量日期")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm:ss+UTChh:UTCmm}", ApplyFormatInEditMode = true)]
        public DateTimeOffset? AlterDateTime { get; set; } = null;
    }
}
