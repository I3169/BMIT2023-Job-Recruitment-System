using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Models;

[Index(nameof(PaymentID), IsUnique = true)]
[Index(nameof(CompanyID))]
public class EmployerSubscription
{
    [Key]
    public Guid SubscriptionID { get; set; } = Guid.NewGuid();

    [Required, MaxLength(20)]
    public string CompanyID { get; set; } = "";

    public Guid PaymentID { get; set; }
    public PaymentTransaction Payment { get; set; } = null!;

    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }

    // Total simultaneous active-job allowance (historical P03 purchases remain valid).
    public int JobPostingLimit { get; set; }

    // One email reminder during the final seven days of this term.
    public DateTime? ExpiryReminderSentAtUtc { get; set; }

    // One notice after expiry, if no replacement subscription exists.
    public DateTime? ExpiryNoticeSentAtUtc { get; set; }
}
