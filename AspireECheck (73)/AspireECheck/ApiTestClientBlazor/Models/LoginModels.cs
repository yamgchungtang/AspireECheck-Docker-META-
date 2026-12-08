using System.ComponentModel.DataAnnotations;

namespace ApiTestClientBlazor.Models
{
    /// <summary>
    /// Login form viewmodel. Mirrors BlazorAdminV3.Models.ViewingModels.InputLoginDtViewing.
    /// </summary>
    public class InputLoginDtViewing
    {
        [StringLength(2048)]
        [Editable(false)]
        [Display(AutoGenerateField = false, Name = "UId")]
        public string? Uid { get; set; }

        [StringLength(25)]
        [MaxLength(25, ErrorMessage = "[使用者識別號]最多只能輸入 25 字元...")]
        [Required(ErrorMessage = "[使用者識別號]不得 輸入空字串/為空白...")]
        [Display(Name = "使用者識別號")]
        public string UserName { get; set; } = "";

        [Required(ErrorMessage = "[使用者密碼]不得 輸入空字串/為空白...")]
        [Display(Name = "使用者密碼")]
        public string Password { get; set; } = "";
    }
}
