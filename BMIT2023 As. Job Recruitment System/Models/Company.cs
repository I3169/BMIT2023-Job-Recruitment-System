using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class Company
{
    [Key, MaxLength(20)]
    public string CompanyID { get; set; } = "";

    [Required, MaxLength(100)]
    public string CompanyName { get; set; } = "";

    // Foreign Key
    [MaxLength(20)]
    public string UserID { get; set; } = "";

    public User User { get; set; } = null!;

    public List<PaymentTransaction> PaymentTransactions { get; set; } = [];
}