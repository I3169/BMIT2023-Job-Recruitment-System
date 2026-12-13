using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionPlanVM
{
    [Required]
    [Display(Name = "Price (RM)")]
    [Range(typeof(decimal), "2.00", "99999.99",
        ErrorMessage = "Enter a price from RM2.00 to RM99,999.99.")]
    public decimal? Price { get; set; }
}

public class SubscriptionCheckoutVM
{
    public string PlanID { get; set; } = "";

    public string PlanName { get; set; } = "";

    public decimal Price { get; set; }

    public int DurationMonths { get; set; }

    public int JobPostingLimit { get; set; }

    public string CompanyName { get; set; } = "";
}

public class SubscriptionStatusVM
{
    public int ActivePostings { get; set; }
    public Subscription? Current { get; set; }
    public Subscription? Scheduled { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public DateTime? LastExpiredAtUtc { get; set; }
}
