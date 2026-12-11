namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionStatusVM
{
    public EmployerSubscription? Current { get; set; }
    public EmployerSubscription? Scheduled { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public DateTime? LastExpiredAtUtc { get; set; }
}
