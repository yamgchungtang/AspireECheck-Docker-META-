using System.ComponentModel.DataAnnotations;

namespace BlazorAdminV3.Models
{
    //public class BankIssueAccountDN
    //{
    //    // nine digits
    //    public string BankBranchId { get; set; } = string.Empty;
    //    // upto 16 digits, trim leading zeros
    //    public string BankAccountNumber { get; set; } = string.Empty;
    //}

    //public class BankPresentAccountDN
    //{
    //    // seven digits
    //    public string BankBranchId { get; set; } = string.Empty;
    //    // upto 16 digits, trim leading zeros
    //    public string BankAccountNumber { get; set; } = string.Empty;
    //}


    public interface IBankAccountDetails
    {
        string BankBranchId { get; set; }
        string BankAccountNumber { get; set; }
    }


    public class BankIssueAccountDN : IBankAccountDetails
    {
        [Display(Name = "發票行代號")]
        public string BankBranchId { get; set; }
        [Display(Name = "發票人帳號(支存帳號)")]
        public string BankAccountNumber { get; set; }
    }
    // Your class implements it
    public class BankPresentAccountDN : IBankAccountDetails
    {
        [Display(Name = "提示行代號")]
        public string BankBranchId { get; set; }
        [Display(Name = "提示人帳號(帳號)")]
        public string BankAccountNumber { get; set; }
    }
}
