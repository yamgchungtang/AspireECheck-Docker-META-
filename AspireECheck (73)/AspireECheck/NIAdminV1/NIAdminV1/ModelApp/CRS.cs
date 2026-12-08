using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class CRS
    {
        /// <summary>
        /// CRS確認
        /// </summary>
        [Required]
        [EnumDataType(typeof(HasIt2))]
        [Display(Name = "客戶確認")]
        public HasIt2 HasIt2 { get; set; }

        /// <summary>
        /// 姓名
        /// </summary>
        [Required]
        [Display(Name = "姓名 Name")]
        public string Name { get; set; } = "";

        /// <summary>
        /// 國籍
        /// </summary>
        [Required]
        [Display(Name = "國籍 Nationality")]
        public string Nationality { get; set; } = "";

        /// <summary>
        /// 身分證字號
        /// </summary>
        [Required]
        [Display(Name = "身分證字號 ID Number")]
        public string IDNumber { get; set; } = "";

        /// <summary>
        /// 出生日期
        /// </summary>
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "出生日期 Date of Birth")]
        public DateTimeOffset Birthday { get; set; }

        /// <summary>
        /// 稅務居住者之國家/地區
        /// </summary>
        [Required]
        [Display(Name = "稅務居住者之國家/地區 Country/Jurisdiction of tax residence")]
        public string Country { get; set; } = "";

        /// <summary>
        /// 稅籍編號
        /// </summary>
        [Required]
        [Display(Name = "稅籍編號 TIN")]
        public string TaxNumber { get; set; } = "";
    }
}
