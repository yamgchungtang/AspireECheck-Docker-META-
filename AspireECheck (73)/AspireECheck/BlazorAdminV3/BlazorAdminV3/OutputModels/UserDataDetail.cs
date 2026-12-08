#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIGateV3._1.OutputModels
{
    public class UserDataDetail : Result_Model
    {
        public string uid { get; set; } = "";
        public string UserName { get; set; } = "";
        public string roles { get; set; } = "";
        public string claims { get; set; } = "";
    }
}
