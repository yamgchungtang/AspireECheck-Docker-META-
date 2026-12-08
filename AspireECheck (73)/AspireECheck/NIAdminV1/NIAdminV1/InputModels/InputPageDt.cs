using NIAdminV1.Common;
using System.Configuration;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIAdminV1.InputModels
{
    public class InputPageDt
    {
        [ValidationNoHtml]
        public string nilobid { get; set; } = "";

        [LongValidator]
        public long pageNum { get; set; }

        [ValidationIsBase64]
        public string nilob { get; set; } = "";

        [ValidationIsBase64]
        public string niThumbnail { get; set; } = "";
    }
}
