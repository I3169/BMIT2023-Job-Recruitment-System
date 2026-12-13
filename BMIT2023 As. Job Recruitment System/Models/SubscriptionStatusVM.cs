namespace BMIT2023_As._Job_Recruitment_System.Models;

public class SubscriptionStatusVM
{
    public int ActivePostings { get; set; }
    public Subscription? Current { get; set; }
    public Subscription? Scheduled { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public DateTime? LastExpiredAtUtc { get; set; }
}