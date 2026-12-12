using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class Subscription
{
    [Key]
    public Guid SubscriptionID { get; set; } = Guid.NewGuid();

    // Foreign Keys
    [Required, MaxLength(20)]
    public string CompanyID { get; set; } = "";

    [Required, MaxLength(3)]
    public string PlanID { get; set; } = "";

    // Subscription Period
    public DateTime? StartAtUtc { get; set; }

    public DateTime? EndAtUtc { get; set; }

    // Email Notifications
    public DateTime? ExpiryReminderSentAtUtc { get; set; }

    public DateTime? ExpiryNoticeSentAtUtc { get; set; }

    public Company Company { get; set; } = null!;

    public SubscriptionPlan Plan { get; set; } = null!;

    public PaymentTransaction? Payment { get; set; }
}
