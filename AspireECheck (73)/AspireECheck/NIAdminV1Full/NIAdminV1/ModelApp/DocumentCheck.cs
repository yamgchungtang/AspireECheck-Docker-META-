using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace NIAdminV1.ModelApp
{
    public class DocumentCheck
    {
        /// <summary>
        /// 申請人身分證明文件-確認
        /// </summary>
        public bool DocumentCheck_1 { get; set; }

        /// <summary>
        /// 申請人人像拍攝-確認
        /// </summary>
        public bool DocumentCheck_2 { get; set; }

        /// <summary>
        /// 戶口名簿或戶籍謄本-確認
        /// </summary>
        public bool DocumentCheck_3 { get; set; }

        /// <summary>
        /// 新申請人之新式戶口名簿或戶籍謄本或法院裁定書
        /// </summary>
        public int SelectFileMode_4 { get; set; }

        /// <summary>
        /// 新申請人之新式戶口名簿或戶籍謄本或法院裁定書-確認
        /// </summary>
        public bool DocumentCheck_4 { get; set; }

        /// <summary>
        /// 已婚證明文件
        /// </summary>
        public int SelectFileMode_5 { get; set; }

        /// <summary>
        /// 已婚證明文件-確認
        /// </summary>
        public bool DocumentCheck_5 { get; set; }

        /// <summary>
        /// 雇傭證明文件
        /// </summary>
        public int SelectFileMode_6 { get; set; }

        /// <summary>
        /// 雇傭證明文件-確認
        /// </summary>
        public bool DocumentCheck_6 { get; set; }

        [Display(Name = "請選擇建檔方式")]
        public List<SelectListItem> FileModeList { get; set; }

        public DocumentCheck()
        {
            FileModeList = new List<SelectListItem>
            {
                new SelectListItem { Value = "1", Text = "拍攝" , Selected = true },
                new SelectListItem { Value = "2", Text = "檔案" , Selected = false }
            };
        }
    }
}
