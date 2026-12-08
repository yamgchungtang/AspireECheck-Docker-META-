using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class BasicInformation
    {
        [Required]
        [StringLength(11)]
        [Display(Name = "客戶身分證字號/統一編號")]
        public string IDNumber { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶中文姓名")]
        public string Name { get; set; } = "";

        [Required]
        [StringLength(10)]
        [Display(Name = "客戶英文姓")]
        public string LastName { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶英文名")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "出生日期")]
        public string Birthday { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "發證日期")]
        public string CertificationDay { get; set; } = "";

        [Required]
        [EnumDataType(typeof(CertificationStatus))]
        [Display(Name = "發證狀態")]
        public CertificationStatus CertificationStatus { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPlace))]
        [Display(Name = "發證地點")]
        public CertificationPlace CertificationPlace { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPhoto))]
        [Display(Name = "有無照片")]
        public CertificationPhoto CertificationPhoto { get; set; }

        [Required]
        [EnumDataType(typeof(CustomerCountry))]
        [Display(Name = "出生地")]
        public CustomerCountry Birthplace { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "里")]
        public string Li { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "鄰")]
        public string Lin { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address { get; set; } = "";

        [Required]
        [Display(Name = "通訊地址同戶籍地址")]
        public bool IsAddressIdentical { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District2 { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address2 { get; set; } = "";
    }
}
