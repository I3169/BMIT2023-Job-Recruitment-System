using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

[Index(nameof(StripeSessionID), IsUnique = true)]
public class PaymentTransaction
{
    [Key]
    public Guid PaymentID { get; set; } = Guid.NewGuid();

    // Foreign Keys
    [MaxLength(20)]
    public string CompanyID { get; set; } = "";

    [MaxLength(3)]
    public string PlanID { get; set; } = "";

    // Payment Information
    [Precision(12, 2)]
    public decimal Amount { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    // Stripe Information
    [MaxLength(255)]
    public string? StripeSessionID { get; set; }

    [MaxLength(255)]
    public string? StripePaymentIntentID { get; set; }

    // Payment Timestamps
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAtUtc { get; set; }

    public DateTime? FulfilledAtUtc { get; set; }

    public DateTime? ReceiptEmailSentAtUtc { get; set; }

    public Company Company { get; set; } = null!;

    public SubscriptionPlan Plan { get; set; } = null!;

    public Subscription? Subscription { get; set; }
}