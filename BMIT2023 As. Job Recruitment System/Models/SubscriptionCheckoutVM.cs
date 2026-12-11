namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionCheckoutVM
{
    public string PlanID { get; set; } = "";

    public string PlanName { get; set; } = "";

    public decimal Price { get; set; }

    public int DurationMonths { get; set; }

    public int JobPostingLimit { get; set; }

    public string CompanyName { get; set; } = "";
}