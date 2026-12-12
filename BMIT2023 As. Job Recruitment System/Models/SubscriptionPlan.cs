using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionPlan
{
    [Key, MaxLength(3)]
    public string PlanID { get; set; } = "";

    [MaxLength(100)]
    public string PlanName { get; set; } = "";

    [Precision(12, 2)]
    public decimal Price { get; set; }

    public int DurationMonths { get; set; }

    public int JobPostingLimit { get; set; }

    public List<PaymentTransaction> PaymentTransactions { get; set; } = [];
}