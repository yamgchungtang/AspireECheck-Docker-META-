using NIECheck.Models;
using System.ComponentModel.DataAnnotations;

namespace NIECheck.Models
{
    /// <summary>
    /// 押標金返還資料
    /// txType="01"或"11" 時，如為退回押標金之交易則為必要
    /// </summary>
    public class RefundInfo
    {
        /// <summary>
        /// 是否返還票面金額
        /// true: 返還票面金額
        /// false: 不返還票面金額
        /// </summary>
        [Required(ErrorMessage = "返還票面金額欄位為必要")]
        [Display(Name = "是否返還票面金額")]
        public bool ReFund { get; set; } = false;

        /// <summary>
        /// 投標廠商統一編號 (8-10碼)
        /// </summary>
        [Display(Name = "投標廠商統一編號")]
        [Required(ErrorMessage = "投標廠商統一編號為必要")]
        [StringLength(10, MinimumLength = 8, ErrorMessage = "投標廠商統一編號長度必須為8-10碼")]
        [RegularExpression(@"^\d{8,10}$", ErrorMessage = "投標廠商統一編號必須為8-10位數字")]
        public string Bidders { get; set; } = "REDACTED_CONFIGURE_LOCALLY";//string.Empty;

        /// <summary>
        /// 投標廠商入帳帳號，右靠左補0，需填滿16位
        /// </summary>
        [Required(ErrorMessage = "投標廠商入帳帳號為必要")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "投標廠商入帳帳號必須為16碼")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "投標廠商入帳帳號必須為16位數字")]
        [Display(Name = "投標廠商入帳帳號")]
        public string BiddersAccount { get; set; } = "0000000000000000";//string.Empty;
    }

    /// <summary>
    /// 包含押標金返還資料的電子支票交易請求
    /// </summary>
    public class RefundTransactionRequest
    {
        /// <summary>
        /// 交易類型
        /// "01": 簽發支票
        /// "11": 退回押標金
        /// </summary>
        [Required]
        [StringLength(2, MinimumLength = 2)]
        [Display(Name = "交易類型")]
        public string TxType { get; set; } = string.Empty;

        /// <summary>
        /// 押標金返還資料
        /// 當 txType="01" 或 "11" 且為退回押標金交易時為必要
        /// </summary>
        [Display(Name = "押標金返還資料")]
        public RefundInfo? RefundInfo { get; set; }

        /// <summary>
        /// 電子支票交易中無需簽章與加密欄位
        /// </summary>
        [Required]
        [Display(Name = "電子支票交易中無需簽章與加密欄位")]
        public object UserUnsignedData { get; set; } = new();
    }
}


//// 建立押標金返還資料
//var refundInfo = new RefundInfo
//{
//    ReFund = true,  // 返還票面金額
//    Bidders = "12345678",  // 8碼統編
//    BiddersAccount = "0001234567890123"  // 16碼帳號（右靠左補0）
//};

//// 驗證
//var validationContext = new ValidationContext(refundInfo);
//var validationResults = new List<ValidationResult>();
//bool isValid = Validator.TryValidateObject(
//    refundInfo,
//    validationContext,
//    validationResults,
//    validateAllProperties: true);

//if (!isValid)
//{
//    foreach (var error in validationResults)
//    {
//        Console.WriteLine(error.ErrorMessage);
//    }
//}

//// 在交易請求中使用
//var request = new RefundTransactionRequest
//{
//    TxType = "11",  // 退回押標金
//    RefundInfo = refundInfo,  // 必要（因為 txType 是 "11"）
//    UserUnsignedData = new { /* ... */ }
//};