using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class ShootIDCard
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

        /// <summary>
        /// 拍攝證件類型-本國成年人
        /// </summary>
        [Required]
        [EnumDataType(typeof(CustomerDocumentTypeAdult))]
        [Display(Name = "拍攝證件類型")]
        public CustomerDocumentTypeAdult CustomerDocumentTypeAdult { get; set; }

        /// <summary>
        /// 拍攝證件類型-本國未成年人
        /// </summary>
        [Required]
        [EnumDataType(typeof(CustomerDocumentTypeMinor))]
        [Display(Name = "拍攝證件類型")]
        public CustomerDocumentTypeMinor CustomerDocumentTypeMinor { get; set; }

        /// <summary>
        /// 身分證正面
        /// </summary>
        [Required]
        [Display(Name = "本人-第一證件正面")]
        public string IDCardFront { get; set; } = "";

        /// <summary>
        /// 身分證背面
        /// </summary>
        [Display(Name = "本人-第一證件背面")]
        public string IDCardBack { get; set; } = "";

        /// <summary>
        /// 確認事項
        /// </summary>
        [Required]
        [Display(Name = "請確認客戶身分證明文件與本人相符")]
        public bool IsConfirmation { get; set; }
    }
}
