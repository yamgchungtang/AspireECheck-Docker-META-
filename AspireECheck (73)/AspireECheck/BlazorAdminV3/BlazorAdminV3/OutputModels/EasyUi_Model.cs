using System.Text;
using System.Text.Json.Nodes;
//using Swashbuckle.AspNetCore.Filters;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIGateV3._1.OutputModels
{
    public class EasyUi_Model /*: IExamplesProvider<EasyUi_Model>*/
    {
        public string errorCode { get; set; } = "0";
        public string message { get; set; } = "成功";
        public int total { get; set; }

        public EasyUi_Model GetExamples()
        {
            return new EasyUi_Model()
            {
                errorCode = "1",
                message = "錯誤訊息",
                total = 0,
            };
        }
    }
}
