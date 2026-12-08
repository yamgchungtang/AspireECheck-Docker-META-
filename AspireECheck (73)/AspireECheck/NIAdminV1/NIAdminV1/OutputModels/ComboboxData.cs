#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIAdminV1.OutputModels
{
    public class ComboboxData
    {
        public string value { get; set; } = "";
        public string text { get; set; } = "";
        public bool selected { get; set; }
    }
}
