using System.ComponentModel.DataAnnotations.Schema;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIAdminV1.Identity.Models
{
    [Table("URLParam")]

    public class URLParam
    {
        public long URLParamId { get; set; }

        public string? tag { get; set; }
        public string? value { get; set; }
    }
}
