using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using twService.SignModels;
//using Microsoft.EntityFrameworkCore;
//using NIGateV3._1.Common;
//using NIGateV3._1.OutputModels;
//using NIGateV3._1.SignModels;
//using Swashbuckle.AspNetCore.Filters;


#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace twService.SignModels
{
    #region signature related
    /// <summary>
    /// 來自notes的基本數據
    /// </summary>
    public class SignatureDataBase
    {
        /// <summary>
        /// 簽字的軌跡的SVG, 代表在平板上看到的簽字影像
        /// </summary>
        [Display(Name = "簽字")]
        public string? SignSVG { get; set; }

        /// <summary>
        /// 簽字的相片, 代表在平板上看到的簽字影像
        /// </summary>
        [Display(Name = "簽字相片")]
        public string? SignImage { get; set; }

        /// <summary>
        /// 簽字的錄影, 代表在平板上看到的簽字過程的錄影
        /// </summary>
        [Display(Name = "簽字錄影")]
        public string? SignVideoDataURL { get; set; }
        /// <summary>
        /// 簽字的筆跡, 代表平板的簽字筆的移動的每一個點
        /// </summary>
        [Display(Name = "簽字筆跡")]
        public string? SignDataJson { get; set; }
        /// <summary>
        /// 用了攝像頭拍攝到簽字者簽字過程的錄影
        /// </summary>
        [Display(Name = "簽字者錄影")]
        public string? VideoDataURL { get; set; }
        /// <summary>
        /// 用了攝像頭拍攝到簽字者相片
        /// </summary>
        [Display(Name = "簽字者相片")]
        public string? GrabImageDataURL { get; set; }

    }
    /// <summary>
    /// 簽字數據, 包含數據來自notes的基本數據
    /// : 包含單一簽字的範圍位置 ,和許多簽字的屬性
    /// </summary>
    //[Index("Signatory", Name = "IX_SignatureData_Signatory")]
    public class SignatureData : SignatureDataBase/*, IExamplesProvider<SignatureData>*/
    {
        public Int64 Id { get; set; }

        [Required(ErrorMessage = "簽字者必填")]
        [Display(Name = "簽字者")]
        public string? Signatory { get; set; }
        [Required]
        [Display(Name = "建檔時間")]
        [DataType(DataType.DateTime)]
        public DateTimeOffset CreateDate { get; set; }

        [Display(Name = "變更時間")]
        public DateTimeOffset ModifiedDate { get; set; }

        [Display(Name = "建檔者")]
        public string? Creator { get; set; }

        [Display(Name = "變更者")]
        public string? Modifier { get; set; }

        /// <summary>
        /// image/pdf
        /// </summary>
        public float ScaleX { get; set; } = 1;
        /// <summary>
        /// image/pdf
        /// </summary>
        public float ScaleY { get; set; } = 1;
        /// <summary>
        /// 簽字位置
        /// </summary>
        public RectPlacement? SigPlacement { get; set; }   // in pdf unit
        /// <summary>
        /// 簽字屬性
        /// </summary>
        public List<SignatureProperty> SignaturePropertis;

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        public SignatureData GetExamples()
        {
            return new SignatureData()
            {
                Signatory = "丁菱娟",
                CreateDate = DateTimeOffset.Now,
                ModifiedDate = DateTimeOffset.Now,
                Creator = "習平",
                Modifier = "習平",
            };
        }
    }
    /// <summary>
    /// 單一簽字的範圍位置
    /// </summary>
    //[Index("Label", Name = "IX_RectPlacement_Label")]
    public class RectPlacement /*: IExamplesProvider<RectPlacement>*/
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// 位置標籤 例如申請者簽字, 審核人簽字
        /// </summary>
        public string? Label { get; set; } = null!;
        /// <summary>
        /// 額外說明文字
        /// </summary>
        public string? Description { get; set; } = null!;
        /// <summary>
        /// The value of this field
        /// </summary>
        public string? Value { get; set; } = null!;

        public string? JSScript { get; set; } = null!;
        /// <summary>
        /// 模式
        /// </summary>
        public int Mode { get; set; } = 0;
        /// <summary>
        /// 是否為必須
        /// </summary>
        public bool Optional { get; set; } = true;

        #region Rect Position
        /// <summary>
        /// 卷名
        /// </summary>
        public string? VolumnName { get; set; } = null!;
        /// <summary>
        /// 章節名
        /// </summary>

        public int? Chapter { get; set; } = null!;
        /// <summary>
        /// 頁
        /// </summary>
        public int? Page { get; set; } = null!;
        /// <summary>
        /// 相對或是絕對座標
        /// </summary>
        public bool Relative { get; set; } = false;

        /// <summary>
        /// 長方形左邊座標
        /// </summary>
        public double? Left { get; set; } = 0;
        /// <summary>
        /// 長方形頂部座標
        /// </summary>
        public double? Top { get; set; } = 0;
        /// <summary>
        /// 長方形寬度
        /// </summary>
        public double? Width { get; set; } = 0;
        /// <summary>
        /// 長方形高度
        /// </summary>
        public double? Height { get; set; } = 0;

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>

        [Timestamp]
        public byte[]? RowRevision { get; set; }

        #endregion Rect Position


        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>


        public RectPlacement GetExamples()
        {
            return new RectPlacement()
            {
                Label = "客戶簽名",
                Description = "文件上客戶簽名的位置",
                Mode = 0,
                Optional = false,
                VolumnName = "ReqPathRoles",
                Chapter = null,
                Page = 123,
                Relative = false,
                Left = 100,
                Top = 360,
                Width = 200,
                Height = 60
            };
        }

    }
    /// <summary>
    /// 簽字的屬性
    /// </summary>
    //[Index("Tag", Name = "IX_SignaturePropert_Tag")]
    public class SignatureProperty /*: IExamplesProvider<SignatureProperty>*/
    {
        /// <summary>
        /// 屬性標籤
        /// </summary>
        public Int64 Id { get; set; }
        public string? Tag { get; set; }
        /// <summary>
        /// 屬性的值
        /// </summary>
        public string? Value { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        public SignatureProperty GetExamples()
        {
            return new SignatureProperty()
            {
                Tag = "SlPersonID",
                Value = "A123456789",
            };
        }
    }
    /// <summary>
    /// suggest SignatureProperty tags
    /// </summary>
    public enum SignaturePropertyTag
    {
        SlPersonID,
        Opdate,
        Optime,
        Opuser,
        Opname,
        Opuser2,
        Opname2,
        PassUser,
        PassName,
        BranchId,
        ExpStatus,
        Transtype,
        Subtype
    }

    #endregion signature related

    #region one case related

    public class OneCaseBase//SignedDocBase : IExamplesProvider<SignedDocBase>
    {
        /// <summary>
        /// 文件簽字動作的代碼
        /// </summary>
        [Column("TransSeq")]
        [StringLength(20)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? TransSeq { get; set; } = null!;
        /// <summary>
        /// 案件編號
        /// </summary>
        [Column("TxNumber")]
        [StringLength(50)]
        //[RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? TxNumber { get; set; } = null!;


        public string? SharedID { get; set; } = null!;
        /// <summary>
        /// 文件格式
        /// </summary>
        [StringLength(25)]
        public string? FileFormat { get; set; } = "pdf";
        /// <summary>
        /// 需要簽字
        /// </summary>
        //[ValidationNoHtml]
        public string? NeedSign { get; set; } = "yes";
        /// <summary>
        /// 經辦代碼
        /// </summary>
        [RegularExpression("^[a-zA-Z0-9]+$", ErrorMessage = "請輸入有效號碼")]

        //^[a-zA-Z0-9]+$
        public string? AgentCode { get; set; }
        /// <summary>
        /// 經辦名稱
        /// </summary>
        //[ValidationNoHtml]
        public string? AgentName { get; set; }
        /// <summary>
        /// 經辦IP
        /// </summary>
        [RegularExpression(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$")]
        public string? AgentIP { get; set; }
        /// <summary>
        /// 經辦分行
        /// </summary>
        //[StringValidator(MinLength = 4, MaxLength = 4)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? AgentBranch { get; set; }


        /// <summary>
        /// 主管代碼
        /// </summary>
        [RegularExpression("^[a-zA-Z0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? SupervisorCode { get; set; }
        /// <summary>
        /// 主管姓名
        /// </summary>
        // [ValidationNoHtml]
        public string? SupervisorName { get; set; }
        /// <summary>
        /// 主管IP
        /// </summary>
        [RegularExpression(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$")]
        public string? SupervisorIP { get; set; }
        /// <summary>
        /// 主管分行
        /// </summary>
        /// 
        //[StringValidator(MinLength = 4, MaxLength = 4)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? SupervisorBranch { get; set; }

        public string? CustomerName { get; set; }

        public string? ID_NO { get; set; }

    }

    public class OneCaseDTO : OneCaseBase//SignedDocBase : IExamplesProvider<SignedDocBase>
    {
        public List<SignedDocBase> listSignedDocBase { get; set; }
    }

    public class OneCaseDTOEx : OneCaseDTO
    {
        public List<byte[]?> listDataURL { get; set; } = new();
    }


    public class OneCase : OneCaseBase//SignedDocBase : IExamplesProvider<SignedDocBase>
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// Create time
        /// </summary>
        public DateTimeOffset CreateDateTime { get; set; } = DateTimeOffset.Now;

        /// <summary>
        /// Approve time
        /// </summary>
        public DateTimeOffset? ApproveDateTime { get; set; } = DateTimeOffset.MinValue;


        public string Status { get; set; } = "Normal";// Pending, Normal, Reject
        public List<SignedDoc> listSignedDoc { get; set; }
    }

    #endregion one case related

    #region signed doc related


    /// <summary>
    /// 
    /// </summary>
    public class SignedDocBase /*: IExamplesProvider<SignedDocBase>*/
    {
        /// <summary>
        /// 簽字文件的文件類別名稱
        /// </summary>
        [Column("DoctypeName")]
        [StringLength(125)]
        //[ValidationNoHtml]
        public string? DoctypeName { get; set; } = null!;

        /// <summary>
        /// 文件簽字動作的代碼
        /// </summary>
        [Column("TransSeq")]
        [StringLength(30)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? TransSeq { get; set; } = null!;
        /// <summary>
        /// 文件格式
        /// </summary>
        [StringLength(25)]
        public string? FileFormat { get; set; } = "pdf";
        /// <summary>
        /// 需要簽字
        /// </summary>
        //[ValidationNoHtml]
        public string? NeedSign { get; set; } = "yes";
        /// <summary>
        /// 經辦代碼
        /// </summary>
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? AgentCode { get; set; }
        /// <summary>
        /// 經辦名稱
        /// </summary>
        //[ValidationNoHtml]
        public string? AgentName { get; set; }
        /// <summary>
        /// 經辦IP
        /// </summary>
        [RegularExpression(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$")]
        public string? AgentIP { get; set; }
        /// <summary>
        /// 經辦分行
        /// </summary>
        //[StringValidator(MinLength = 4, MaxLength = 4)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? AgentBranch { get; set; }


        public List<SignedDocProperty> SignedDocProperties { get; set; } = new();

        public SignedDocBase GetExamples()
        {
            return new SignedDocBase()
            {
                DoctypeName = "退票紀錄申請書",
                TransSeq = "20230621125523000001",
            };
        }


        public List<string> GetProperty(string tag)
        {
            List<string> listResult = new();
            var list = SignedDocProperties.Where(e => e.Tag == tag);
            foreach (var item in list)
            {
                listResult.Add(item.Value);
            }
            return listResult;
        }
        public void AddProperty(string tag, string value)
        {
            // Previously used First(), which throws InvalidOperationException whenever no matching
            // property exists yet - i.e. on every normal "add a new tag/value" call - and the condition
            // was inverted besides (only added when a duplicate was found). FirstOrDefault + adding only
            // when nothing matches yet is what "add this property" actually needs.
            var existing = SignedDocProperties.FirstOrDefault(e => e.Tag == tag && e.Value == value);
            if (existing == null)
            {
                SignedDocProperties.Add(new SignedDocProperty
                {
                    Tag = tag,
                    Value = value
                });
            }
        }

        public void DeleteProperty(string tag, string? value)
        {
            if (tag == "") return;
            if (value != null)
            {
                // Same First()-throws-when-absent bug as AddProperty: deleting a tag/value that isn't
                // there should be a no-op, not an exception.
                var one = SignedDocProperties.FirstOrDefault(e => e.Tag == tag && e.Value == value);
                if (one != null) SignedDocProperties.Remove(one);
            }
            else
            {
                var list = SignedDocProperties.Where(e => e.Tag == tag);
                foreach (var item in list)
                {
                    SignedDocProperties.Remove(item);
                }
            }
        }
    }

    // 
    // AgentCode, AgentName, AgentIP, AgentBranch
    // ManagerCode, ManagerName, ManagerIP, ManagerBranch

    /// <summary>
    /// 代表一簽字文件, 包含單一簽字文件類別的模板, 包含許多簽字數據, 包含許多簽字數據, 包含許多簽字文件屬性
    /// </summary>
    ///

    [Table("SignedDoc")]
    //[Index("TransSeq", Name = "IX_SignedDoc_TransSeq")]
    public class SignedDoc : SignedDocBase/*, IExamplesProvider<SignedDoc>*/
    {
        public Int64 Id { get; set; }
        #region 用以簽字的文件
        //public Doc? OneDoc { get; set; }
        //public OldDoc? OneOldDoc { get; set; }

        /// <summary>
        /// 用以簽字的文件 全帳號
        /// </summary>
        [Column("nilobid")]
        [StringLength(30)]
        //[Unicode(false)]
        public string? Nilobid { get; set; } = null!;

        /// <summary>
        /// 用以簽字的文件版本號 , "" 1 2 3 
        /// </summary>
        /// 
        [Column("niver")]
        [StringLength(3)]

        public string? Niver { get; set; } = null!;

        /// <summary>
        /// 用以簽字的文件 
        /// </summary>
        [Column("oneimage")]
        public byte[]? OneImage { get; set; }
        #endregion 用以簽字的文件

        #region 已經簽字的文件
        //public Doc? OneDocSigned { get; set; }
        //public OldDoc? OneOldDocSigned { get; set; }

        [Column("nilobidsigned")]
        [StringLength(30)]

        public string? NilobidSigned { get; set; } = null!;

        /// <summary>
        /// 用以簽字的文件版本號 , "" 1 2 3 
        /// </summary>
        /// 
        [Column("niversigned")]
        [StringLength(3)]

        public string? NiverSigned { get; set; } = null!;

        /// <summary>
        /// 用以簽字的文件 
        /// </summary>
        [Column("oneimagesigned")]
        public byte[]? OneImageSigned { get; set; }



        #endregion 已經簽字的文件
        /// <summary>
        /// 使用的文件的類型
        /// DocSourceMode = 0:  none
        /// </summary>
        public int DocSourceMode { get; set; } = 0;

        /// <summary>
        /// 簽字文件的文件類別
        /// </summary>
        public OneDocType? OneDocType { get; set; }

        /// <summary>
        /// 建檔時間
        /// </summary>
        [Display(Name = "建檔時間")]
        [DataType(DataType.DateTime)]
        public DateTimeOffset CreateDateTime { get; set; }
        /// <summary>
        /// 變更時間
        /// </summary>
        [Display(Name = "變更時間")]
        [DataType(DataType.DateTime)]
        public DateTimeOffset? ModifiedDateTime { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string Status { get; set; } = "Normal";// Pending, Normal, Reject

        [NotMapped]
        public List<string>? imageTDO { get; set; }

        //[Column("DOCType")]
        //[StringLength(15)]
        //[Unicode(false)]

        //public string Doctype { get; set; } = null!;
        //#region properties
        //[Column("SlPersonID")]
        //[StringLength(11)]
        //[Unicode(false)]
        //public string? SlPersonId { get; set; }
        //[StringLength(16)]
        //[Unicode(false)]
        //public string? Account { get; set; }
        //[Column("OPDate")]
        //[StringLength(8)]
        //[Unicode(false)]
        //public string? Opdate { get; set; }
        //[Column("OPTime")]
        //[StringLength(6)]
        //[Unicode(false)]
        //public string? Optime { get; set; }
        //[Column("OPUser")]
        //[StringLength(15)]
        //[Unicode(false)]
        //public string? Opuser { get; set; }
        //[Column("OPName")]
        //[StringLength(15)]
        //public string? Opname { get; set; }
        //[Column("OPUser2")]
        //[StringLength(15)]
        //[Unicode(false)]
        //public string? Opuser2 { get; set; }
        //[Column("OPName2")]
        //[StringLength(15)]
        //public string? Opname2 { get; set; }
        //[StringLength(15)]
        //[Unicode(false)]
        //public string? PassUser { get; set; }
        //[StringLength(15)]
        //public string? PassName { get; set; }
        //[Column("BranchID")]
        //[StringLength(4)]
        //[Unicode(false)]
        //public string? BranchId { get; set; }
        ////[Column("SourPIC")]
        ////public byte[]? SourPic { get; set; }
        ////[Column("UpdPIC")]
        ////public byte[]? UpdPic { get; set; }
        //[StringLength(2)]
        //[Unicode(false)]
        //public string? ExpStatus { get; set; }
        //[Column("transtype")]
        //[StringLength(15)]
        //[Unicode(false)]
        //public string? Transtype { get; set; }
        //[Column("subtype")]
        //[StringLength(10)]
        //[Unicode(false)]
        //public string? Subtype { get; set; }

        //#endregion properties
        /// <summary>
        /// 簽好的簽字
        /// </summary>
        public List<SignatureData> Signatures { get; set; } = new();

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

        public SignedDoc GetExamples()
        {
            return new SignedDoc()
            {
                FileFormat = "pdf",
                NeedSign = "yes",
                DoctypeName = "退票紀錄申請書",
                TransSeq = "20230730124567000000",
                Nilobid = "AXH6696",
                Niver = "1",
                OneImage = Encoding.UTF8.GetBytes("DataURL "),
                NilobidSigned = "AXH6696",
                NiverSigned = "1",
                OneImageSigned = Encoding.UTF8.GetBytes("DataURL "),
                DocSourceMode = 0,
                CreateDateTime = DateTimeOffset.Now,
                ModifiedDateTime = DateTimeOffset.Now,
            };
        }
    }

    public enum SignedDocPropertyTag
    {
        SlPersonI,
        OpID,    //經辦代碼
        Opdate,
        Optime,
        Opuser,
        Opname,  //經辦姓名(BASE64)
        Opuser2,
        Opname2,
        PassUser,
        PassName,
        BranchId,
        ExpStatus,
        Transtype,
        Subtype
    }
    /// <summary>
    /// 簽字文件屬性
    /// </summary>
    [Table("SignedDocProperty")]
    public partial class SignedDocProperty
    {
        public Int64 Id { get; set; }

        /// <summary>
        /// 屬性標籤
        /// </summary>
        //[StringLength(15)]

        public string? Tag { get; set; }
        /// <summary>
        /// 屬性的值
        /// </summary>
        //[StringLength(50)]
        public string? Value { get; set; }
        //[Column("CDATE")]
        //[StringLength(8)]
        //[Unicode(false)]
        //public string? Cdate { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }

    #endregion signed doc related


    #region OneDocType related



    /// <summary>
    /// 文件類別的模板,標定簽字的位置等等
    /// OneDocType --- Many RectPlacement
    /// </summary>
    //[Index("DoctypeName", Name = "IX_OneDocType_DoctypeName")]
    [Table("OneDocType")]
    public partial class OneDocType
    {
        public Int64 Id { get; set; }

        //[Key]
        /// <summary>
        /// 文件類別名稱 例如開戶申請書
        /// [0001]  個人開戶申請書
        /// [0002]  電子簽章同意書
        /// [0003]  轉帳帳號約定書
        /// </summary>
        [Column("DoctypeName")]
        [StringLength(35)]
        //[Unicode(false)]
        public string DoctypeName { get; set; } = null!;

        /// <summary>
        /// 文件類別編碼 例如 0001
        /// 0001  個人開戶申請書
        /// 0002  電子簽章同意書
        /// 0003  轉帳帳號約定書
        /// </summary>
        public string? DocTypeCode { get; set; }

        /// <summary>
        /// 文件類別說明
        /// </summary>
        [Column("TypeDescription")]
        [StringLength(250)]
        public string? TypeDescription { get; set; } = null!;

        /// <summary>
        /// 創建日期時間
        /// </summary>
        [Column("CreateDatetime")]
        public DateTimeOffset? CreateDatetime { get; set; }
        /// <summary>
        /// 修改日期時間
        /// </summary>
        [Column("ModifyDatetime")]
        public DateTimeOffset? ModifyDatetime { get; set; }

        //public byte[]? SignStyle { get; set; }
        //public byte[]? PrtStyle { get; set; }

        //[StringLength(50)]
        //public string? BusinessType { get; set; }
        //[Column("NICross")]
        //[StringLength(3)]
        //[Unicode(false)]
        //public string? Nicross { get; set; }
        //[Column("EM_Seq")]
        //[StringLength(8)]
        //[Unicode(false)]
        //public string? EmSeq { get; set; }

        /// <summary>
        /// 每個簽名的位置
        /// </summary>
        public List<RectPlacement>? SigPlacements { get; set; }
        /// <summary>
        /// 模板相關屬性
        /// </summary>
        public List<OneDocTypProperty>? OneDocTypProperties { get; set; }

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }


    public enum OneDocTypPropertyTag
    {
        BusinessType,
        Nicross,
        EmSeq
    }
    [Table("OneDocTypPropertyTag")]
    //[Index("Tag", Name = "IX_OneDocTypProperty_Tag")]
    public partial class OneDocTypProperty
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// 屬性標籤
        /// </summary>
        //[StringLength(15)]

        public string? Tag { get; set; }
        /// <summary>
        /// 屬性的值
        /// </summary>
        //[StringLength(50)]

        public string? Value { get; set; }
        //[Column("CDATE")]
        //[StringLength(8)]
        //[Unicode(false)]
        //public string? Cdate { get; set; }
    }

    public partial class ApproveDocTDO
    {
        /// <summary>
        /// 文件簽字動作的代碼
        /// </summary>
        //[StringLength(20)]
        ////[ValidationNoHtml]
        //[RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]

        public string? TransSeq { get; set; } = null!;

        /// <summary>
        /// Pending, Normal, Reject
        /// </summary>
        public string Status { get; set; } = "Normal";// Pending, Normal, Reject

        public string? filingNo { get; set; }
        /// <summary>
        /// 主管代碼
        /// </summary>
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? SupervisorCode { get; set; }
        /// <summary>
        /// 主管姓名
        /// </summary>
        //[ValidationNoHtml]
        public string? SupervisorName { get; set; }
        /// <summary>
        /// 主管IP
        /// </summary>
        [RegularExpression(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$")]
        public string? SupervisorIP { get; set; }
        /// <summary>
        /// 主管分行
        /// </summary>
        /// 
        //[StringValidator(MinLength = 4, MaxLength = 4)]
        [RegularExpression("^[0-9]+$", ErrorMessage = "請輸入有效號碼")]
        public string? SupervisorBranch { get; set; }
    }

    #endregion OneDocType related


    public partial class QueryPendingTDO
    {
        public DateTimeOffset? begin { get; set; }
        public DateTimeOffset? end { get; set; }

        public string? AgentName { get; set; }

        public string? AgentCode { get; set; }

        public string? AgentBranch { get; set; }

        public string? AgentIP { get; set; }
    }

    public partial class DataForSign
    {
        public string TransSeq { get; set; } = "";
        public string /*ManagerID*/ShareID { get; set; } = "";
        public float Magnification { get; set; } = 1;

        public bool IsLoad { get; set; } = false;

        public string FieldNameStartWith { get; set; } = "";

        public string FileName { get; set; } = "";

        //public int width { get; set; } = 0;
        //public int height ccccccccccccc = 0;

        public List<PageForSign> listPageForSign { get; set; }

        public List<string> listAttachments { get; set; }
    }

    public partial class PageForSign
    {
        public int page { get; set; } = 0;

        public int pageInChapter { get; set; } = 0;
        public int chapter { get; set; } = 0;

        public string? ImageURL { get; set; } = "";   // url to get the page image in DataUrl format
        public byte[]? imageData { get; set; } // DataUrl
        public byte[]? imageThumb { get; set; } // DataUrl

        public string? hint { get; set; }

        public int ImageWidth { get; set; } = 0;
        public int ImageHeight { get; set; } = 0;

        public float ImageDPIX { get; set; } = 0;
        public float ImageDPIY { get; set; } = 0;

        public float PDFPageWidth { get; set; } = 0;
        public float PDFPageHeight { get; set; } = 0;
        public List<SignZone> signZones { get; set; } = new();
    }
}

public partial class SignZone
{
    public string ItemID { get; set; } = "";

    public string FieldName { get; set; } = "";// fieldname

    public string fieldTypeName { get; set; } = "";
    public string Type { get; set; } = "sign"; // "sign"

    public string? JSScript { get; set; } = "";
    public int Width { get; set; } = 0;
    public int Height { get; set; } = 0;
    public int Left { get; set; } = 0;
    public int Top { get; set; } = 0;

    public string? hint { get; set; }

    public string? Value { get; set; }
    /// <summary>
    /// image/pdf
    /// </summary>
    public float ScaleX { get; set; } = 1;
    /// <summary>
    /// image/pdf
    /// </summary>
    public float ScaleY { get; set; } = 1;

}

public partial class OneSignatureDTO
{
    /// <summary>
    ///  TransSeq for OneCase
    /// </summary>
    public string? TransSeq { get; set; }
    public SignatureDataBase? sigbase { get; set; }
    public SignZone? signZone { get; set; }
}

public partial class OneSignatureDTOEx
{
    /// <summary>
    ///  TransSeq for OneCase
    /// </summary>
    public string? TransSeq { get; set; }
    public SignatureDataBase? sigbase { get; set; }

    public string? hint { get; set; }

}



//public partial class BranchDictionary
//{
//    public Int64 Id { get; set; }

//    [StringLength(20)]
//    public string Code { get; set; }

//    [StringLength(128)]
//    public string Description { get; set; }
//}

//public partial class ReqPathRoles
//{
//    public Int64 Id { get; set; }

//    [StringLength(256)]
//    public string Action { get; set; }

//    [StringLength(256)]
//    public string Description { get; set; }

//    public List<NIRole> Roles { get; set; }
//}






///// <summary>
///// 通用的數位字典
///// </summary>
//[Table("NIDictionary")]
//[Index("Key", Name = "IX_NIDictionary_Key")]
//[Index("Volumn", Name = "IX_NIDictionary_Volumn")]
//public partial class NIDictionary
//{
//    public Int64 Id { get; set; }
//    /// <summary>
//    /// 卷
//    /// </summary>
//    [StringLength(50)]

//    public string? Volumn { get; set; }
//    /// <summary>
//    /// 鍵
//    /// </summary>
//    [StringLength(50)]

//    public string? Key { get; set; }
//    /// <summary>
//    /// 值
//    /// </summary>
//    [StringLength(50)]
//    public string? Value { get; set; }

//    /// <summary>
//    /// 用於樂觀鎖(For optimistic locking)
//    /// </summary>
//    [Timestamp]
//    public byte[]? RowRevision { get; set; }

//}





