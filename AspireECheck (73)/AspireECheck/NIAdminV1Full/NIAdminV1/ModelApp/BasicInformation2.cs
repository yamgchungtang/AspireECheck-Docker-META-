using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;

namespace NIAdminV1.ModelApp
{
    public class BasicInformation2
    {
        /// <summary>
        /// 第二證件類別-本國成年人
        /// </summary>
        [Required]
        [EnumDataType(typeof(Customer2ndDocumentTypeAdult))]
        [Display(Name = "證件類別")]
        public Customer2ndDocumentTypeAdult Customer2ndDocumentTypeAdult { get; set; }

        /// <summary>
        /// 其他第二證件
        /// </summary>
        [Display(Name = "其他請填")]
        public string Customer2ndDocumentOther { get; set; }

        /// <summary>
        /// 第二證件卡號/日期
        /// </summary>
        [Required]
        [Display(Name = "證件卡號/日期")]
        public string Customer2ndNumber { get; set; }
    }
}
