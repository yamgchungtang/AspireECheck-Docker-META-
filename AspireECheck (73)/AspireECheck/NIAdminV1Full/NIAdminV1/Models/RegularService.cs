using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using Newtonsoft.Json;
using StackExchange.Redis;


namespace NIAdminV1.Models
{
    //public class DeviceNameClass
    public class DeviceNameClass : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "設備型號")] //20240823_David
        public string ModelNo { get; set; }
        [StringLength(450)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "設備名稱")] //20240823_David
        public string DeviceName { get; set; }
        //----------
		//20240925_David(START)
        [Display(Name = "建立 日期/時間")]
        public DateTimeOffset? CDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? CUserID { get; set; }
		//-----
        [Display(Name = "修改 日期/時間")]
        public DateTimeOffset? MDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "修改人員")]
        public string? MUserID { get; set; }
		//20240925_David(END)
		//----------//----------//----------//
        /// <summary>
        /// one(DeviceNameClass) to many(CustomerDevice)
        /// </summary>
		////public ICollection<CustomerDevice> CustomerDevices { get; set; } = new List<CustomerDevice>();
		public ICollection<CustomerDevice>? CustomerDevices { get; set; } = new List<CustomerDevice>();  //20240912_David
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
	}
	//----------//----------//----------//
	//----------//----------//----------//----------//----------//
    public class CustomerBank : IValidatableObject //20241025_David
    {
        public Int64 Id { get; set; }
		//----------
        /// <summary>
        /// 客戶銀行名稱
        /// </summary>
        [StringLength(40)]
        [Required]
        [Display(Name = "銀行名稱")]
        public string CNAME { get; set; }
        //----------
        [Display(Name = "建立 日期/時間")]
        public DateTimeOffset? CDATE { get; set; }
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? CUSERID { get; set; }
        //-----
        [Display(Name = "修改 日期/時間")]
        public DateTimeOffset? MDATE { get; set; }
        [StringLength(50)]
        [Display(Name = "修改人員")]
        public string? MUSERID { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }
    //public class Customer
    public class Customer : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
		//----------
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "客戶編號")]
        public string CID { get; set; }
		//----------
        /// <summary>
        /// 客戶銀行名稱
        /// </summary>
        [StringLength(40)]
        [Required] //20240823_David
        //[Display(Name = "客戶名稱")]
        [Display(Name = "銀行名稱")] //20241014_David
        public string CNAME { get; set; }
        //----------
        /// <summary>
        /// 客戶分行代號
        /// </summary>
        [StringLength(8)]
        //[Required] //20250114_David
        //[Display(Name = "分行代號")]
        [Display(Name = "分行/單位 代號")] //20241014_David
        //public string CRBRANCHNO { get; set; }
        public string? CRBRANCHNO { get; set; } //20250114_David
        [StringLength(3)]
        //[Required] //20240823_David
        //[Display(Name = "分行代號長度")]
        [Display(Name = "分行/單位 代號長度")] //20241014_David
        //public string CRBRANCHLEN { get; set; }
        public string? CRBRANCHLEN { get; set; } //20240823_David
        /// <summary>
        /// 客戶分行名稱
        /// </summary>
        [StringLength(20)]
        //[Required] //20250114_David
        //[Display(Name = "單位名稱")]
        [Display(Name = "分行/單位 名稱")] //20241014_David
        //public string CUNIT { get; set; }
        public string? CUNIT { get; set; } //20250114_David

        /// <summary>
        /// 客戶分行統編
        /// </summary>
        [StringLength(8)]
        //[Required] //20250114_David
        //[Display(Name = "客戶統編")]
        [Display(Name = "分行/單位 統編")] //20241014_David
        //public string CCID { get; set; }
        public string? CCID { get; set; } //20250114_David

        /// <summary>
        /// 客戶分行聯絡人
        /// </summary>
        [StringLength(14)]
        //[Required] //20250114_David
        [Display(Name = "聯絡人")]
        //public string CUSER { get; set; }
        public string? CUSER { get; set; } //20250114_David

        [StringLength(20)]
        //[Required] //20250114_David
        //[Display(Name = "電話一")]
        [Display(Name = "電話號碼一")] //20241014_David
        //public string CTEL1 { get; set; }
        public string? CTEL1 { get; set; } //20250114_David
        [StringLength(20)]
        //[Required] //20240823_David
        //[Display(Name = "電話二")]
        [Display(Name = "電話號碼二")] //20241014_David
        //public string CTEL2 { get; set; }
        public string? CTEL2 { get; set; } //20240823_David
        [StringLength(16)]
        //[Required] //20240823_David
        [Display(Name = "傳真號碼")]
        //public string CFAX { get; set; }
        public string? CFAX { get; set; } //20240823_David

        [StringLength(20)]
        //[Required] //20250114_David
        //[Display(Name = "城市名")]
        [Display(Name = "城市")] //20241014_David
        //public string CCITY { get; set; }
        public string? CCITY { get; set; } //20250114_David
        [StringLength(50)]
        //[Required] //20250114_David
        [Display(Name = "地址")]
        //public string CROAD { get; set; }
        public string? CROAD { get; set; } //20250114_David
        //----------
		//20241014_David
		/*
        //[StringLength(10)]
        [StringLength(100)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "產品別")]
        public string CTYPE { get; set; }
		 */
        //----------
        //[Display(Name = "建立日期")]
        [Display(Name = "建立 日期/時間")] //20240823_David
        //public DateTimeOffset CDATE { get; set; }
        public DateTimeOffset? CDATE { get; set; } //20240925_David
		//20240925_David(START)
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? CUSERID { get; set; }
		//20240925_David(END)
        //-----
		//20240925_David(START)
        [Display(Name = "修改 日期/時間")]
        public DateTimeOffset? MDATE { get; set; }
        [StringLength(50)]
        [Display(Name = "修改人員")]
        public string? MUSERID { get; set; }
		//20240925_David(END)

        [StringLength(60)]
        //[Required] //20240823_David
        [Display(Name = "備註")]
        //public string CREMARK { get; set; }
        public string? CREMARK { get; set; } //20240823_David
        //----------
        [StringLength(3)]
        //[Required] //20240823_David
        [Display(Name = "保留欄位")]
        //public string CCLASSLEN { get; set; }
        public string? CCLASSLEN { get; set; } //20240823_David

        [StringLength(3)]
        //[Required] //20240823_David
        [Display(Name = "保留欄位")]
        //public string CACCTNOLEN { get; set; }
        public string? CACCTNOLEN { get; set; } //20240823_David

        [StringLength(3)]
        //[Required] //20240823_David
        [Display(Name = "保留欄位")]
        //public string CCHECKLEN { get; set; }
        public string? CCHECKLEN { get; set; } //20240823_David

        [StringLength(3)]
        //[Required] //20240823_David
        [Display(Name = "保留欄位")]
        //public string CEXTLEN { get; set; }
        public string? CEXTLEN { get; set; } //20240823_David
		//----------//----------//----------//
        /// <summary>
        /// one(Customer) to many(CustomerDevice)
        /// </summary>
        //public ICollection<CustomerDevice> CustomerDevices { get; set; }
        public ICollection<CustomerDevice>? CustomerDevices { get; set; } //20240823_David
        //----------
        /// <summary>
        /// one(Customer) to many(RegMaintContractCustomer)
        /// the contracts service this custmoer
        /// </summary>
		public ICollection<RegMaintContract>? RegMaintContracts { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }
    //----------//----------//----------//
    //public class CustomerDevice
    public class CustomerDevice : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
		//20240925_David(START)
        [StringLength(50)]
        //[Required]
        [Display(Name = "合約編號")]
        public string? ContractNo1 { get; set; }
		//20240925_David(END)
        //----------
		//20240925_David(START)
        [StringLength(50)]
        [Required]
        [Display(Name = "訂單編號")]
        public string ContractNo2 { get; set; }
		//20240925_David(END)
        //----------
        //[ForeignKey("CustomerId")]
        [Required]
        public Int64 CustomerId { get; set; }
        //-----
        [StringLength(10)]
        [Required]
        [Display(Name = "客戶編號")]
        public string CID { get; set; }
		
        /// <summary>
        /// 客戶銀行名稱
        /// </summary>
        [StringLength(40)]
        [Required]
        [Display(Name = "銀行名稱")]
        public string CNAME { get; set; }
		
		//20241014_David(START)
        /// <summary>
        /// 客戶分行代號
        /// </summary>
        [StringLength(8)]
        //[Required] //20250114_David
        [Display(Name = "分行/單位 代號")]
        //public string CRBRANCHNO { get; set; }
        public string? CRBRANCHNO { get; set; } //20250114_David
        /// <summary>
        /// 客戶分行名稱
        /// </summary>
        [StringLength(20)]
        //[Required] //20250114_David
        [Display(Name = "分行/單位 名稱")]
        //public string CUNIT { get; set; }
        public string? CUNIT { get; set; } //20250114_David
		//20241014_David(END)
		//20240925_David(END)
        //----------
        //[ForeignKey("DeviceNameClassId")]
        [Required] //20240823_David
        public Int64 DeviceNameClassId { get; set; }
        //-----
        [StringLength(450)] //20240925_David
        [Required] //20240912_David
        [Display(Name = "設備型號")] //20240823_David
        public string ModelNo { get; set; } //20240912_David
        [StringLength(450)] //20240925_David
        [Required] //20240912_David
        [Display(Name = "設備名稱")] //20240823_David
        public string DeviceName { get; set; } //20240912_David
        
        [StringLength(25)] //20241014_David
        //[Required] //20241106_David
        [Display(Name = "設備序號")] //20240823_David
        //public string SerialNumber { get; set; }
        public string? SerialNumber { get; set; } //20241106_David
        
		//20240912_David(START)
        [StringLength(10)]
        //[Required] //20241106_David
        [Display(Name = "設備狀態")]
        //public string Status { get; set; }
        public string? Status { get; set; } //20241106_David
		//20240912_David(END)
        //----------
        //[Required] //20241106_David
        [Display(Name = "安裝日期")] //20240823_David
        //public DateTimeOffset InstallDate { get; set; }
        public DateTimeOffset? InstallDate { get; set; } //20241106_David
        //----------
		//20240925_David(START)
        [Display(Name = "建立 日期/時間")]
        public DateTimeOffset? CDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? CUserID { get; set; }
		//-----
        [Display(Name = "修改 日期/時間")]
        public DateTimeOffset? MDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "修改人員")]
        public string? MUserID { get; set; }
		//20240925_David(END)
        //----------//----------//----------//
        /// <summary>
        /// many(CustomerDevice) to one(DeviceNameClass)
        /// </summary>
        //[ForeignKey("DeviceNameClassId")]
        //[InverseProperty("CustomerDevices")]
        //[JsonIgnore]
        //public DeviceNameClass? DeviceNameClasses { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }
    //----------
	//----------//----------//----------//----------//----------//
    //public class ContractType
    public class ContractType : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
        [Required] //20240925_David
        [Display(Name = "類型編號")] //20240925_David
        public int code { get; set; }
		//20241106_David(START)
        [StringLength(450)]
        [Required]
        [Display(Name = "類型名稱")]
        public string Value { get; set; }
		//20241106_David(END)
        [StringLength(450)] //20240925_David
        //[Required] //20241106_David
        [Display(Name = "類型描述")] //20240925_David
        //public string description { get; set; }
        public string? description { get; set; } //20241106_David
        //----------
		//20240925_David(START)
        [Display(Name = "建立 日期/時間")]
        public DateTimeOffset? CDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? CUserID { get; set; }
		//-----
        [Display(Name = "修改 日期/時間")]
        public DateTimeOffset? MDateTime { get; set; }
        [StringLength(50)]
        [Display(Name = "修改人員")]
        public string? MUserID { get; set; }
		//20240925_David(END)
        //----------//----------//----------//
        //public ICollection<RegMaintContract> RegMaintContracts { get; set; }
        public ICollection<RegMaintContract>? RegMaintContracts { get; set; } //20240925_David
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }
	//----------//----------//----------//----------//
    //public class RegMaintContract
    public class RegMaintContract : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
        /// <summary>
        /// 客戶銀行名稱
        /// </summary>
        [StringLength(40)]
        [Required] //20240823_David
        //[Display(Name = "客戶名稱")]
        [Display(Name = "銀行名稱")] //20241014_David
        public string CNAME { get; set; }
		//----------
        [StringLength(50)]
        [Required] //20240823_David
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [StringLength(100)]
        [Required] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David

        [Required] //20240823_David
        [Display(Name = "開始日期")]
        public DateTimeOffset StartDate { get; set; }
        [Required] //20240823_David
        [Display(Name = "結束日期")]
        public DateTimeOffset EndDate { get; set; }

        [Required] //20240823_David
        //[Display(Name = "合約可否與其他合約合併執行")]
        [Display(Name = "是否與其他合約合併執行")] //20240823_David
        public bool CanCombine { get; set; }
		
        /// <summary>
        /// 執行合同月份 例如:1,4,7,10
        /// </summary>
        //[Required] //20240823_David
        [Display(Name = "執行合同月份")]
        public int[]? MonthlyMaint { get; set; }
        //----------
        /// <summary>
        /// 以月為計數單位如:年維護紀錄12個月(0)，季維護紀錄3個月(1)，建立完成自動產生定維資料
        /// 0:每年一次, 1:每半年一次, 2:每四個月一次, 3:每季一次, 4:每月一次, 5:叫修, 6:不需定期
        /// </summary>
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "維護模式")]
        public string MaintMode { get; set; }
        /// <summary>
        /// 自動換算合約執行週期月份及期限
        /// </summary>
        [StringLength(10)]
        //[Required] //20240823_David
        //[Display(Name = "輸入開始月份")]
        [Display(Name = "維護開始月份")] //20240823_David
        //public string MaintMon { get; set; }
        public string? MaintMon { get; set; } //20240823_David
		//-----
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "續約模式")]
        public string RenewMode { get; set; }
		//-----
        /// <summary>
        /// 以月為計數單位如:年付紀錄12個月，季付3個月，建立完成自動產生定維付款資料
        /// 0:每年一次, 1:每半年一次, 2:每四個月一次, 3:每季一次, 4:每月一次, 5:叫修, 6:不需定期
        /// </summary>
        //[StringLength(5)]
        [StringLength(10)] //20241014_David
        [Required] //20240823_David
        [Display(Name = "付款方式")]
        public string PaymentMode { get; set; }
        /// <summary>
        /// 自動換算合約執行週期月份及期限
        /// </summary>
        [StringLength(10)]
        //[Required] //20240823_David
        [Display(Name = "付款開始月份")]
        //public string PaymentMon { get; set; }
        public string? PaymentMon { get; set; } //20240823_David

        /// <summary>
        /// 多筆自動加單位名稱?
        /// </summary>
        //[StringLength(10)]
        [StringLength(50)] //20250121_David
        [Required] //20240823_David 
        [Display(Name = "付款抬頭")]
        public string PaymentTitle { get; set; }
		
        [StringLength(10)]
        [Required] //20240823_David
        //[Display(Name = "總行／各單位")]
        [Display(Name = "發票方式")] //20240823_David
        public string PaymentList { get; set; }
        //----------
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "維護單模式")]
        public string RegRptMode { get; set; }

        [StringLength(10)]
        [Required] //20240823_David
        //[Display(Name = "套印表單編號")]
        [Display(Name = "套表編號")] //20240823_David
        public string FormNo { get; set; }
        [StringLength(10)]
        [Required] //20240823_David
        //[Display(Name = "特殊單位表單編號")]
        [Display(Name = "特殊單位套表編號")] //20240823_David
        public string SpecFormNo { get; set; }

        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "套表特殊單位")]
        public string SpecUnit { get; set; }
		
        [StringLength(200)]
        //[Required] //20240823_David
        [Display(Name = "維護單備註")]
        //public string MaintRptNote { get; set; }
        public string? MaintRptNote { get; set; } //20240823_David
        //----------
        [StringLength(20)]
        [Required] //20240823_David
        //[Display(Name = "維護費用")]
        [Display(Name = "合約費用")] //20240925_David
        //public string? CAMOUNT { get; set; }
        public string CAMOUNT { get; set; } //20240925_David
        //----------
        //[Display(Name = "建立日期")]
        [Display(Name = "建立 日期/時間")] //20240823_David
        //public DateTimeOffset CDate { get; set; }
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? KeyinID { get; set; }
		//-----
        //[Display(Name = "修改日期")]
        [Display(Name = "修改 日期/時間")] //20240823_David
        //public DateTimeOffset Mdate { get; set; }
        public DateTimeOffset? Mdate { get; set; } //20240925_David
        [StringLength(50)]
        [Display(Name = "修改人員")]
        //public string MaintID { get; set; }
        public string? MaintID { get; set; } //20240823_David

        [StringLength(200)]
        //[Required] //20240823_David
        //[Display(Name = "備忘錄")]
        [Display(Name = "備註")] //20240823_David
        //public string ContractMemo { get; set; }
        public string? ContractMemo { get; set; } //20240823_David
        //----------//----------//----------//
        /// <summary>
        /// one(RegMaintContract) to many(RegMaintContractCustomer)
        /// the contracts service this custmoer
        /// </summary>
		public ICollection<Customer>? Customers { get; set; }
		//----------
        /// <summary>
        /// one(RegMaintContract) to many(ContractType)
        /// </summary>
        //public ICollection<ContractType> ContractTypes { get; set; }
        public ICollection<ContractType>? ContractTypes { get; set; } //20240823_David
		//----------
        /// <summary>
        /// one(RegMaintContract) to many(RegMaintPayment)
        /// </summary>
        //public ICollection<RegMaintPayment> RegMaintPayments { get; set; }
        public ICollection<RegMaintPayment>? RegMaintPayments { get; set; } //20240823_David
        /// <summary>
        /// one(RegMaintContract) to many(RegMaintRpt)
        /// </summary>
        //public ICollection<RegMaintRpt> RegMaintRpts { get; set; }
        public ICollection<RegMaintRpt>? RegMaintRpts { get; set; } //20240823_David
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
        //----------//----------//----------//----------//
        public ICollection<RegMaintRpt> GenerateRegMaintRpt(DateTimeOffset dt, Customer customer)
        {
            int dt0y = dt.Year; //20241023_David
            int dty = dt.Year; //20241023_David
            int dt0m = dt.Month; //20241023_David
            int dtm = dt.Month; //20241023_David
            int dt0d = dt.Day; //20241023_David
            int dtd = dt.Day; //20241023_David


            if ((dtm == 2) || (dtm == 4) || (dtm == 6) || (dtm == 9) || (dtm == 11))
                dtm += 1;
            else if ((dtm == 1) || (dtm == 3) || (dtm == 5) || (dtm == 7) || (dtm == 8) || (dtm == 10) || (dtm == 12))
            {
                if (dtm == 1)
                {
                    dtm += 1;
                    if (((dty % 100 != 0) && (dty % 4 == 0)) || (dty % 400 == 0)) //是閏年
                    {
                        if (dtd > 29)
                            dtd = 29;
                    }
                    else //不是閏年
                    {
                        if (dtd > 28)
                            dtd = 28;
                    }
                }
                else if (dtm == 7)
                    dtm += 1;
                else if (dtm == 12)
                {
                    dty += 1;
                    dtm = 1;
                }
                else
                {
                    dtm += 1;
                    if (dtd > 30)
                        dtd = 30;
                }
            }
            //----------//----------//----------//----------//----------//
            ICollection<RegMaintRpt> rpts = new HashSet<RegMaintRpt>();


            switch (MaintMode)
            {
                case "0": //年維護
                case "1": //半年維護
                case "2": //四個月一次
                case "3": //季維護
                case "4": //月維護
                    {
						//if ((dt0 >= StartDate) && (dt0 < EndDate))
						//if (((dt0.Year*10000+dt0.Month*100+dt0.Day) >= (StartDate.Year*10000+StartDate.Month*100+StartDate.Day)) && ((dt0.Year*10000+dt0.Month*100+dt0.Day) < (EndDate.Year*10000+EndDate.Month*100+EndDate.Day))) //20241014_David
						//if (((dt0y*10000+dt0m*100+dt0d) >= (StartDate.Year*10000+StartDate.Month*100+StartDate.Day)) && ((dt0y*10000+dt0m*100+dt0d) < (EndDate.Year*10000+EndDate.Month*100+EndDate.Day))) //20241023_David
						if (((dty*100+dtm) >= (StartDate.Year*100+StartDate.Month)) && ((dty*100+dtm) < (EndDate.Year*100+EndDate.Month))) //20250218_David
                        {
							var startm = StartDate.Month;
							var starty = StartDate.Year;
							//----------
                            //var dif = (dt0y-starty)*12+(dt0m-startm);
                            var dif = (dty-starty)*12+(dtm-startm); //20250218_David
							//----------
                            //var vvv = this.MonthlyMaint.Contains<int>(dt0m);
                            var vvv = this.MonthlyMaint.Contains<int>(dtm); //20250218_David
							
							
                            if (vvv)
                            {
								RegMaintRpt rpt = new RegMaintRpt();
								
								
								rpt.SerialNo = "";
								
                                rpt.RegMaintContractId = this.Id; //20240919_David
								//-----
								rpt.ContractNo = this.ContractNo; //20240919_David
								rpt.ContrName = this.ContrName; //20240919_David
								rpt.RegRptMode = this.RegRptMode;
								rpt.FormNo = this.FormNo;
								rpt.MaintRptNote = this.MaintRptNote;
                                //----------
								rpt.CustomerId = customer.Id; //20240912_David
								//-----
								rpt.CID = customer.CID; //20240919_David
								rpt.CNAME = customer.CNAME; //20240919_David
                                if (string.IsNullOrEmpty(customer.CUNIT) == false) //20250114_David
                                    rpt.CUNIT = "" + customer.CUNIT;
                                else
                                    rpt.CUNIT = null;
                                if (string.IsNullOrEmpty(customer.CUSER) == false) //20250114_David
                                    rpt.CUSER = "" + customer.CUSER;
                                else
                                    rpt.CUSER = null;
                                if (string.IsNullOrEmpty(customer.CTEL1) == false) //20250114_David
                                {
                                    if (string.IsNullOrEmpty(customer.CTEL2) == false)
                                        rpt.CTEL = customer.CTEL1 + " " + customer.CTEL2;
                                    else
                                        rpt.CTEL = customer.CTEL1 + "";
                                }
                                else
                                {
                                    if (string.IsNullOrEmpty(customer.CTEL2) == false)
                                        rpt.CTEL = "" + customer.CTEL2;
                                    else
                                        rpt.CTEL = null;
                                }
                                if (string.IsNullOrEmpty(customer.CCITY) == false) //20250114_David
                                {
                                    if (string.IsNullOrEmpty(customer.CROAD) == false)
                                        rpt.CROAD = customer.CCITY + "" + customer.CROAD;
                                    else
                                        rpt.CROAD = customer.CCITY + "";
                                }
                                else
                                {
                                    if (string.IsNullOrEmpty(customer.CROAD) == false)
                                        rpt.CROAD = "" + customer.CROAD;
                                    else
                                        rpt.CROAD = null;
                                }
                                //----------
                                if (MaintMode == "0")
                                    rpt.SerialNo = (dif/12) + 1 + "";
                                else if (MaintMode == "1")
                                    rpt.SerialNo = (dif/6) + 1 + "";
                                else if (MaintMode == "2")
                                    rpt.SerialNo = (dif/4) + 1 + "";
                                else if (MaintMode == "3")
                                    rpt.SerialNo = (dif/3) + 1 + "";
                                else if (MaintMode == "4")
                                    rpt.SerialNo = (dif/1) + 1 + "";
								//rpt.strDate = DateTimeOffset.Now.ToString("yyyyMMdd"); //20241014_David
								rpt.strDate = DateTimeOffset.Now.ToString("yyyy/MM/dd"); //20241014_David
								//rpt.strTime = DateTimeOffset.Now.ToString("HH:mm"); //20241014_David
								rpt.strTime = DateTimeOffset.Now.ToString("HH:mm:ss"); //20241014_David
                                //rpt.MaintYear = dt0y.ToString(); //20241106_David;
                                rpt.MaintYear = dty.ToString(); //20250218_David;
                                //rpt.MaintMon = dt0m.ToString(); //this.MaintMon;
                                rpt.MaintMon = dtm.ToString(); //20250218_David
                                //----------
                                rpt.CDate = this.CDate; //20240925_David
                                rpt.KeyinID = this.KeyinID;
                                rpt.MDate = this.Mdate;
                                rpt.MaintID = this.MaintID;
                                //----------//----------//----------//
                                //rpt.who = customer; //20240925_David

                                rpts.Add(rpt);
                            }
                        }
						
                        break;
                    }
            }
			
			
            return rpts;
        }
    }
    //----------//----------//----------//
    //----------
    //----------
    //----------
    //public class RegMaintPayment
    public class RegMaintPayment : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("RegMaintContractId")] //20240912_David
        [Required] //20240823_David
        public Int64 RegMaintContractId { get; set; }
		//-----
		//20240912_David(START)
        [StringLength(50)]
        [Required]
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [StringLength(100)]
        [Required] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David
		//20240912_David(END)
        //----------
        [StringLength(20)]
        [Required] //20240823_David
        [Display(Name = "編號")]
        public string CNo { get; set; }
        //----------
        [StringLength(10)]
        [Required] //20240823_David
        //[Display(Name = "開立狀態")]
        [Display(Name = "發票開立狀態")] //20240823_David
        public string PaymentStatus { get; set; }
        
        //[StringLength(20)]
        [StringLength(50)] //20250121_David
        //[Required] //20240823_David
        [Display(Name = "發票抬頭")]
        public string? PaymentTitle { get; set; }
        [StringLength(10)]
        //[Required] //20240823_David
        [Display(Name = "發票號碼")]
        //public string PaymentNo { get; set; }
        public string? PaymentNo { get; set; } //20240823_David
        [StringLength(10)]
        //[Required] //20240823_David
        [Display(Name = "發票開立月份")]
        //public string PaymentMon { get; set; }
        public string? PaymentMon { get; set; } //20240823_David
        [StringLength(20)]
        [Required] //20240823_David
        [Display(Name = "(發票)金額")] //20240823_David
        public string TotalAmount { get; set; }
        //----------
        //[Display(Name = "建立日期")]
        [Display(Name = "建立 日期/時間")] //20240823_David
        //public DateTimeOffset CDate { get; set; }
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? KeyinID { get; set; }
		//-----
        //[Display(Name = "修改日期")]
        [Display(Name = "修改 日期/時間")] //20240823_David
        //public DateTimeOffset MDate { get; set; }
        public DateTimeOffset? MDate { get; set; } //20240823_David
        [StringLength(50)]
        [Display(Name = "登錄人員")]
        public string? MaintID { get; set; }

        [StringLength(200)]
        //[Required] //20240823_David
        //[Display(Name = "備忘錄")]
        [Display(Name = "備註")] //20240823_David
        public string? PaymentMemo { get; set; }
        //----------//----------//----------//
        /// <summary>
        /// many(RegMaintPayment) to one(RegMaintContract)
        /// </summary>
        //[ForeignKey("RegMaintContractId")] //20240925_David
        //[InverseProperty("RegMaintPayments")] //20240925_David
        //[JsonIgnore] //20240925_David
		//public RegMaintContract? RegMaintContract { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
    }
    /// <summary>
    /// 只有 更新/閱讀，沒有新增 ...
    /// </summary>
    //public class RegMaintRpt
    public class RegMaintRpt : IValidatableObject //20240823_David
    {
        public Int64 Id { get; set; }
        //----------
        //[ForeignKey("RegMaintContractId")] //20240912_David
        [Required] //20240823_David
        public Int64 RegMaintContractId { get; set; }
		//-----
		//20240912_David(START)
        [StringLength(50)]
        [Required]
        [Display(Name = "合約編號")]
        public string ContractNo { get; set; }
        [StringLength(100)]
        [Required] //20250218_David
        [Display(Name = "合約名稱")]
        //public string? ContrName { get; set; }
        public string ContrName { get; set; } //20250218_David
        //20240912_David(END)

        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "維護單模式")]
        public string RegRptMode { get; set; }

        //[StringLength(20)]
        [StringLength(10)] //30241106_David
        [Required] //20240823_David
        //[Display(Name = "套印表單編號")]
        [Display(Name = "套表編號")] //20240823_David
        public string FormNo { get; set; }
		
        [StringLength(200)]
        //[Required] //20240823_David
        [Display(Name = "維護單備註")]
        //public string MaintRptNote { get; set; }
        public string? MaintRptNote { get; set; } //20240823_David
        //----------
		//20240912_David(START)
        //[ForeignKey("CustomerId")]
        [Required]
        public Int64 CustomerId { get; set; }
		//20240912_David(END)
		//-----
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "客戶編號")]
        public string CID { get; set; }
        /// <summary>
        /// 客戶銀行名稱
        /// </summary>
        [StringLength(40)]
        [Required] //20240823_David
        [Display(Name = "銀行名稱")]
        public string CNAME { get; set; }
        /// <summary>
        /// 客戶分行名稱
        /// </summary>
		//20241014_David(START)
        [StringLength(20)]
        //[Required] //20250114_David
        [Display(Name = "使用單位")]
        //public string CUNIT { get; set; }
        public string? CUNIT { get; set; } //20250114_David
		//20241014_David(END)
		
		//20241014_David(START)
        [StringLength(14)]
        //[Required] //20240114_David
        [Display(Name = "聯絡人")]
        //public string CUSER { get; set; }
        public string? CUSER { get; set; } //20240114_David
        [StringLength(50)]
        //[Required] //20240114_David
        [Display(Name = "電話")]
        //public string CTEL { get; set; }
        public string? CTEL { get; set; } //20240114_David
        [StringLength(75)]
        //[Required] //20240114_David
        [Display(Name = "地址")]
        //public string CROAD { get; set; }
        public string? CROAD { get; set; } //20240114_David
		//20241014_David(END)
        //----------
        //[StringLength(200)]
        [StringLength(20)] //20241106_David
        [Required] //20240823_David
        [Display(Name = "序號")]
        public string SerialNo { get; set; }
		
		//20241014_David(START)
        [StringLength(10)]
        [Required]
        [Display(Name = "日期")]
        public string strDate { get; set; }
        [StringLength(10)]
        [Required]
        [Display(Name = "時間")]
        public string strTime { get; set; }
		//20241014_David(END)

		//20241106_David(START)
        [StringLength(5)]
        [Required]
        [Display(Name = "維護年份")]
        public string MaintYear { get; set; }
		//20241106_David(END)
        [StringLength(10)]
        [Required] //20240823_David
        [Display(Name = "維護月份")]
        public string MaintMon { get; set; }
        [StringLength(50)]
        //[Required] //20240823_David
        [Display(Name = "維護期限")]
        //public string MaintDLine { get; set; }
        public string? MaintDLine { get; set; } //20240823_David
        [StringLength(10)]
        //[Required] //20240823_David
        [Display(Name = "維護狀態")]
        //public string MaintStatus { get; set; }
        public string? MaintStatus { get; set; } //20240823_David
		
        //[Display(Name = "維護日期")]
        [Display(Name = "維護 日期/時間")] //20240823_David
        //public DateTimeOffset MaintDate { get; set; }
        public DateTimeOffset? MaintDate { get; set; } //20240823_David
        [StringLength(50)]
        [Display(Name = "維護人員")]
        //public string MaintEngerNo { get; set; }
        public string? MaintEngerNo { get; set; } //20240823_David
        //----------
        [Display(Name = "建立 日期/時間")] //20240925_David
        public DateTimeOffset? CDate { get; set; } //20240925_David
        [StringLength(50)]
        [Display(Name = "建立人員")]
        public string? KeyinID { get; set; }
		//-----
        //[Display(Name = "修改日期")]
        [Display(Name = "修改 日期/時間")] //20240823_David
        //public DateTimeOffset MDate { get; set; }
        public DateTimeOffset? MDate { get; set; } //20240823_David
        //[StringLength(50)]
        [Display(Name = "修改人員")] //20240823_David
        public string? MaintID { get; set; }

        [StringLength(200)]
        //[Required] //20240823_David
        //[Display(Name = "備忘錄")]
        [Display(Name = "備註")] //20240823_David
        //public string MaintRptMemo { get; set; }
        public string? MaintRptMemo { get; set; } //20240823_David
		//----------//----------//----------//
        /// <summary>
        /// many(RegMaintRpt) to one(Customer)
        /// </summary>
        //[ForeignKey("CustomerId")]
        //[InverseProperty("RegMaintRpts")]
        //[JsonIgnore]
        //[Required] //20240823_David
        ////public Customer who { get; set; }
        //public Customer? who { get; set; }//20240823_David
		//----------
        /// <summary>
        /// many(RegMaintRpt) to one(RegMaintContract)
        /// </summary>
        //[ForeignKey("RegMaintContractId")]
        //[InverseProperty("RegMaintRpts")]
        //[JsonIgnore]
        //[Required] //20240823_David
        //public RegMaintContract? RegMaintContract { get; set; }
        //----------//----------//----------//----------//----------//
        /*
         * 所有收進來的資料都可以在這裡比對(檢驗不過會 return 400)
         */
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) //20240823_David
        {
            var vr = new List<ValidationResult>();


            vr.Append<ValidationResult>(new ValidationResult(""));


            return vr;
        }
        //----------//----------//----------//----------//
        public RegMaintRptDTO toDTO(Customer customer, RegMaintContract regMaintContract)
        {
            RegMaintRptDTO dto = new();
			//----------
            var eq = customer.CustomerDevices;
            var f = regMaintContract.ContractTypes; //20240906_David
			//----------
			int counter = 0; //20241106_David
			
			
            dto.Mainttype = "";
			//----------
            dto.CREMARK = "";
			
			
			foreach (var one in eq) //20241106_David
				counter += 1;
			
            dto.CNo = customer.CID;
			//----------
            dto.SerialNo = this.SerialNo;
			//----------
            //dto.strDate = DateTimeOffset.Now.ToString("yyyyMMdd");
            dto.strDate = DateTimeOffset.Now.ToString("yyyy/MM/dd"); //20241023_David
            //dto.strTime = DateTimeOffset.Now.ToString("HH:mm");
            dto.strTime = DateTimeOffset.Now.ToString("HH:mm:ss"); //20241023_David
			//----------
            dto.CNAME = customer.CNAME;
            if (string.IsNullOrEmpty(customer.CUNIT) == false) //20250114_David
                dto.CUNIT = "" + customer.CUNIT;
            else
                dto.CUNIT = null;
            if (string.IsNullOrEmpty(customer.CUSER) == false) //20250114_David
                dto.CUSER = "" + customer.CUSER;
            else
                dto.CUSER = null;
            if (string.IsNullOrEmpty(customer.CTEL1) == false) //20250114_David
            {
                if (string.IsNullOrEmpty(customer.CTEL2) == false)
                    dto.CTEL = customer.CTEL1 + " " + customer.CTEL2;
                else
                    dto.CTEL = customer.CTEL1 + "";
            }
            else
            {
                if (string.IsNullOrEmpty(customer.CTEL2) == false)
                    dto.CTEL = "" + customer.CTEL2;
                else
                    dto.CTEL = null;
            }
            if (string.IsNullOrEmpty(customer.CCITY) == false) //20250114_David
            {
                if (string.IsNullOrEmpty(customer.CROAD) == false)
                    dto.CROAD = customer.CCITY + "" + customer.CROAD;
                else
                    dto.CROAD = customer.CCITY + "";
            }
            else
            {
                if (string.IsNullOrEmpty(customer.CROAD) == false)
                    dto.CROAD = "" + customer.CROAD;
                else
                    dto.CROAD = null;
            }
            foreach (var type in f) //20240906_David
            {
                if (string.IsNullOrEmpty(dto.Mainttype) == false) //20240823_David
                    dto.Mainttype += "\r\n" + "合約類型：" + type.code.ToString() + ":" + type.description;
                else
                    dto.Mainttype = "合約類型：" + type.code.ToString() + ":" + type.description;
            }
			//----------
            dto.CREMARK = this.MaintRptNote; //20240906_David
			if (counter > 0) //20241106_David
			{
				dto.CREMARK += "\r\n" + "\r\n" + "※ 此客戶有其他設備 -";
				foreach (var one in eq)
				{
					if (string.IsNullOrEmpty(dto.CREMARK) == false) //20240823_David
						dto.CREMARK += "\r\n" + "設備：" + one.ModelNo + ":" + one.DeviceName + "(訂單：" + one.ContractNo2 + ")";
					else
						dto.CREMARK = "設備：" + one.ModelNo + ":" + one.DeviceName + "(訂單：" + one.ContractNo2 + ")";
				}
			}

            return dto;
        }
    }
    /// <summary>
    /// 只有 更新/閱讀，沒有新增 ...
    /// </summary>
    public class RegMaintRptDTO
    {
        //[StringLength(20)]
        [StringLength(10)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "編號")]
        public string CNo { get; set; }
        [StringLength(40)]
        [Required] //20240823_David
        //[Display(Name = "客戶名稱")]
        [Display(Name = "銀行名稱")] //20241014_David
        public string? CNAME { get; set; }
		//----------
        [StringLength(20)]
        [Required] //20240823_David
        [Display(Name = "序號")]
        public string SerialNo { get; set; }
		//----------
        [StringLength(10)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "日期")]
        public string strDate { get; set; }
        [StringLength(10)] //20240925_David
        [Required] //20240823_David
        [Display(Name = "時間")]
        public string strTime { get; set; }
		//----------
        [StringLength(20)]
        [Display(Name = "使用單位")]
        //[Required] //20250114_David
        //public string CUNIT { get; set; }
        public string? CUNIT { get; set; } //20250114_David

        [StringLength(14)]
        //[Required] //20250114_David
        [Display(Name = "聯絡人")]
        //public string CUSER { get; set; }
        public string? CUSER { get; set; } //20250114_David
        //[StringLength(20)]
        [StringLength(50)] //20240925_David
        //[Required] //20250114_David
        [Display(Name = "電話")]
        //public string CTEL { get; set; }
        public string? CTEL { get; set; } //20250114_David
        //[StringLength(50)]
        [StringLength(75)] //20240925_David
        //[Required] //20250114_David
        [Display(Name = "地址")]
        //public string CROAD { get; set; }
        public string? CROAD { get; set; } //20250114_David

        [StringLength(200)]
        [Required] //20240823_David
        [Display(Name = "維修項目")]
        public string Mainttype { get; set; }
		//----------
        //[StringLength(60)] //20241106_David
        //[Required] //20240823_David
        [Display(Name = "備註")]
        //public string CREMARK { get; set; }
        public string? CREMARK { get; set; } //20240823_David
    }
}
