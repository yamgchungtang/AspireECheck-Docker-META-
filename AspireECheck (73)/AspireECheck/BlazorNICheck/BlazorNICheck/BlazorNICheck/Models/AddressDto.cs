using NIAdminV1.Common;
using System.ComponentModel.DataAnnotations;
namespace BlazorAdminV3.Models
{
    public class AddressDto
    {
        [Display(Name = "收件地址")]
        [TaiwanAddress]
        public string Address { get; set; } = string.Empty;
    }

    public class TaiwanCity
    {
        public string Name { get; set; } = "";
        public List<TaiwanDistrict> Districts { get; set; } = new();
    }

    public class TaiwanDistrict
    {
        public string Name { get; set; } = "";
        public List<string> Roads { get; set; } = new();
    }

}
