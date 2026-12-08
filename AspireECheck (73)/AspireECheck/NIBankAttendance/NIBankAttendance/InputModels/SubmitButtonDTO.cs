using System.Drawing;
using NIGateV3._1.OutputModels;
//using Swashbuckle.AspNetCore.Filters;

namespace NIGateV3._1.InputModels
{
    /// <summary>
    /// transfer
    /// </summary>
    public class SubmitButtonDTO/* : IExamplesProvider<SubmitButtonDTO>*/
    {
        public long id { get; set; } = 0;
        /// <summary>
        /// 要放置提交按鈕的頁面索引。
        /// </summary>
        public int PageIndex { get; set; } = -1;
        /// <summary>
        /// 按鈕在頁面上的位置
        /// </summary>
        public RectangleF rectangle { get; set; }
        /// <summary>
        /// API 網址
        /// </summary>
        public string strURL { get; set; } = "";

        public SubmitButtonDTO GetExamples()
        {
            RectangleF rf = new RectangleF(10, 10, 25, 8);
            return new SubmitButtonDTO()
            {
                PageIndex = 2,
                rectangle = rf,
                strURL = "https://192.168.1.12:8080/api/Account/GetAllUsers"
            };
        }
    }
}
