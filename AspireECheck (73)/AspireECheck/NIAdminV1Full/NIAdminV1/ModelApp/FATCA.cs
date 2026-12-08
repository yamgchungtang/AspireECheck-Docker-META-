using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.ModelApp
{
    public class FATCA
    {
        /// <summary>
        /// 戶名
        /// </summary>
        [Required]
        [Display(Name = "戶名 Name of Individual who is the beneficial owner")]
        public string Name { get; set; } = "";

        /// <summary>
        /// 國籍
        /// </summary>
        [Required]
        [Display(Name = "國籍 Country of citizenship")]
        public string Country { get; set; } = "";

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
    }
}
