using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class Consent
    {
        /// <summary>
        /// 身分類別選擇
        /// </summary>
        [Required]
        [EnumDataType(typeof(IdentityType))]
        [Display(Name = "身分類別選擇")]
        public IdentityType IdentityType { get; set; }

        /// <summary>
        /// 類別細項選擇-本國成年人
        /// </summary>
        [Required]
        [EnumDataType(typeof(IdentityTypeSubAdult))]
        [Display(Name = "類別細項選擇")]
        public IdentityTypeSubAdult IdentityTypeSubAdult { get; set; }

        /// <summary>
        /// 類別細項選擇-本國未成年人
        /// </summary>
        [Required]
        [EnumDataType(typeof(IdentityTypeSubMinor))]
        [Display(Name = "類別細項選擇")]
        public IdentityTypeSubMinor IdentityTypeSubMinor { get; set; }
    }
}
