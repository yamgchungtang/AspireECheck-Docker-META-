using System.ComponentModel.DataAnnotations;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.InputModels
{
    public class InputRegisterDt
    {
        [Required]
        public string Name { get; set; } = "";
        [Required]
        public string Uid { get; set; } = "";

        [StringLength(500)]
        public string? Companycode { get; set; }


        [Required]
        [StringLength(255, ErrorMessage = "Must be between 5 and 255 characters", MinimumLength = 5)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required]
        [StringLength(255, ErrorMessage = "Must be between 5 and 255 characters", MinimumLength = 5)]
        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; } = "";
    }
}
