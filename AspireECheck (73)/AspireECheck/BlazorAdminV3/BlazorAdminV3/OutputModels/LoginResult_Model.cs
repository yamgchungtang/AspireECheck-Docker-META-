#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable IDE1006 // 命名樣式

namespace NIGateV3._1.OutputModels
{
    public class LoginResult_Model : Result_Model
    {
        public string token { get; set; } = string.Empty;
    }
    public class SignLoginResult_Model : LoginResult_Model
    {
        public string? strURL { get; set; } = string.Empty;
    }
}
