using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NIECheckCommon.Models
{
    /// <summary>
    /// 表示有關銀行的詳細信息，包括其代碼、名稱、網絡訪問信息和
    /// 相關別名。
    /// </summary>
    /// <remarks>This class is typically used to store and transfer bank metadata within the application, such
    /// as for configuration, lookup, or display purposes. It includes properties for identifying the bank, specifying
    /// its operational status, and listing alternative names or codes. All properties are intended for data
    /// representation; the class does not provide business logic or behavior.</remarks>
    public class BankInfoDB
    {
        public Int64 Id { get; set; }

        /// <summary>
        /// 銀行代號 like 0170089
        /// </summary>
        [Display(Name = "銀行代號")]
        [StringLength(7, MinimumLength = 7)]
        public string Code { get; set; } = null!;

        /// <summary>
        /// 銀行名稱 like 台灣銀行埔里分行
        /// </summary>
        [Display(Name = "銀行名稱")]
        [StringLength(80, MinimumLength = 1)]
        [Required]
        public string Name { get; set; } = null!;

        /// <summary>
        /// 取得或設定與行動裝置關聯的 IP 位址。
        /// </summary>
        [Display(Name = "行動裝置IP")]
        public string? MobileIP { get; set; } = null!;
        /// <summary>
        /// 取得或設定 Web 伺服器的公用 IP 位址。
        /// </summary>
        [Display(Name = "Web伺服器IP")]
        public string? WebIP { get; set; } = null!;
        /// <summary>
        /// 取得或設定與實體關聯的備用 IP 位址。
        /// </summary>
        [Display(Name = "備用IP")]
        public string? OtherIP { get; set; } = null!;

        /// <summary>
        /// 取得或設定結算週期的開始日期和時間（如果可用）。
        /// </summary>
        [Display(Name = "開始日期和時間")]
        public DateTimeOffset? CloseBegin { get; set; } = null;

        /// <summary>
        /// 取得或設定結算期間的結束日期和時間（如果已指定）。
        /// </summary>
        [Display(Name = "結束日期和時間")]
        public DateTimeOffset? CloseEnd { get; set; } = null;


        /// <summary>
        /// 銀行所在地： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        [StringLength(5, MinimumLength = 5)]
        [Display(Name = "銀行所在地")]
        public string? bankPlace { get; set; }



        [StringLength(15, MinimumLength = 2)]
        [Display(Name = "銀行電話")]
        public string? bankTel { get; set; }

        /// <summary>
        /// 取得或設定別名資料庫條目的集合。
        /// </summary>
        [Display(Name = "別名資料")]
        public List<AliasDB>? listAliasDB { get; set; }
    }

    public class AliasDB
    {
        public Int64 Id { get; set; }

        /// <summary>
        /// 取得或設定與物件關聯的名稱。
        /// </summary>
        [Display(Name = "別名資料")]
        public string Name { get; set; } = null!;


        /// <summary>
        /// 取得或設定資料庫中關聯銀行資訊記錄的唯一識別碼。
        /// </summary>
        public Int64 BankInfoDBId { get; set; } /*= null!;*/

        // Nullable (not "= null!;"): a non-nullable reference-type property with no [Required] override is
        // still implicitly treated as required by ASP.NET Core's [ApiController] model validation (based on
        // nullable-reference-type annotations, independent of [JsonIgnore] - see below). Since this
        // navigation property is never sent by any client (client-side AliasDB models only ever carry
        // Id/Name/BankInfoDBId) and EF Core populates it itself via Include()/the FK above regardless of
        // its C# nullability annotation, binding always leaves it null on an incoming request - which used
        // to fail PutBankInfoDB/PostBankInfoDB with "The bankInfoDB field is required." whenever
        // listAliasDB had any entries (add or edit alias). Making it nullable removes the implicit-required
        // inference so a request without it validates fine.
        //
        // [JsonIgnore] here is System.Text.Json.Serialization.JsonIgnore (per this file's using directive),
        // but NIECheck/NIBankECheck's Program.cs binds request bodies via AddNewtonsoftJson - so this
        // attribute has never actually applied to the real (de)serializer in that path; it was a no-op for
        // model binding either way, since no client ever populates this field in the first place.
        [JsonIgnore]
        public virtual BankInfoDB? bankInfoDB { get; set; }
    }

    public class BankInfoQuery
    {
        //public Int64 Id { get; set; }

        /// <summary>
        /// 銀行代號 like 0170089
        /// </summary>
        [Display(Name = "銀行代號")]
        //[StringLength(7, MinimumLength = 7)]
        public string? Code { get; set; } = null!;

        /// <summary>
        /// 銀行名稱 like 台灣銀行埔里分行
        /// </summary>
        [Display(Name = "銀行名稱")]
        //[StringLength(80, MinimumLength = 1)]
        //[Required]
        public string?Name { get; set; } = null!;

        /// <summary>
        /// 取得或設定與行動裝置關聯的 IP 位址。
        /// </summary>
        [Display(Name = "行動裝置IP")]
        public string? MobileIP { get; set; } = null!;
        /// <summary>
        /// 取得或設定 Web 伺服器的公用 IP 位址。
        /// </summary>
        [Display(Name = "Web伺服器IP")]
        public string? WebIP { get; set; } = null!;
        /// <summary>
        /// 取得或設定與實體關聯的備用 IP 位址。
        /// </summary>
        [Display(Name = "備用IP")]
        public string? OtherIP { get; set; } = null!;

        /// <summary>
        /// 取得或設定結算週期的開始日期和時間（如果可用）。
        /// </summary>
        [Display(Name = "開始日期和時間")]
        public DateTimeOffset? CloseBegin { get; set; } = null;

        /// <summary>
        /// 取得或設定結算期間的結束日期和時間（如果已指定）。
        /// </summary>
        [Display(Name = "結束日期和時間")]
        public DateTimeOffset? CloseEnd { get; set; } = null;


        /// <summary>
        /// 日期時間
        /// </summary>
        [Display(Name = "日期時間")]
        public DateTimeOffset? DateTimeCheck { get; set; } = null;


        /// <summary>
        /// 銀行所在地： 參照戶役政資訊系統縣市資料代碼 10002=宜蘭縣 10004=新竹縣 10005=苗栗縣 10007=彰化縣 10008=南投縣 10009=雲林縣 10010=嘉義縣 10013=屏東縣 10014=臺東縣 10015=花蓮縣 10016=澎湖縣 10017=基隆市 10018=新竹市 10020=嘉義市 09007=連江縣09020=金門縣 63000=臺北市 64000=高雄市 65000=新北市 66000=臺中市 67000=臺南市 68000=桃園市 
        /// </summary>
        //[StringLength(5, MinimumLength = 5)]
        [Display(Name = "銀行所在地")]
        public string? bankPlace { get; set; }


        //[StringLength(15, MinimumLength = 2)]
        [Display(Name = "銀行電話")]
        public string? bankTel { get; set; }

        ///// <summary>
        ///// 取得或設定別名資料庫條目的集合。
        ///// </summary>
        //[Display(Name = "別名資料")]
        //public List<AliasDB>? listAliasDB { get; set; }
    }

    /// <summary> <see cref="NIBankECheck.Controllers.BankInfoDBsController.QueryBankInfoThenFeel"/> 的過濾條件；繼承 <see cref="BankInfoQuery"/> 並加上分頁參數。 </summary>
    public class BankInfoQueryEx : BankInfoQuery
    {
        /// <summary> 第幾頁，從 1 開始。小於 1 時視為 1。 </summary>
        public int Page { get; set; } = 1;
        /// <summary> 每頁筆數。小於 1 時視為 50，上限 500。 </summary>
        public int PageSize { get; set; } = 50;
    }
}