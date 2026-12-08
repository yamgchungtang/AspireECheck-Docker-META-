#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.InputModels
{
    public class InputMessageDt
    {
        public List<string> CSources { get; set; } = new();
        public string Branch { get; set; } = "";
    }
}
