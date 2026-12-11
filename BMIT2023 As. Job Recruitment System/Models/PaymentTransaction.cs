using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

[Index(nameof(StripeSessionID), IsUnique = true)]
public class PaymentTransaction
{
    [Key]
    public Guid PaymentID { get; set; } = Guid.NewGuid();

    [Required, MaxLength(20)]
    public string OwnerUserID { get; set; } = "";

    [Required, MaxLength(20)]
    public string CompanyID { get; set; } = "";

    [Required, MaxLength(100)]
    public string CompanyName { get; set; } = "";

    [Required, MaxLength(3)]
    public string PlanID { get; set; } = "";

    [Required, MaxLength(100)]
    public string PlanName { get; set; } = "";

    [Precision(12, 2)]
    public decimal Amount { get; set; }

    // Historical P03 purchases only. Keep these fields for old payment records.
    // New Checkout Sessions are limited to P01 and P02.
    public int SlotQuantity { get; set; }
    public Guid? SlotSubscriptionID { get; set; }
    public Guid? RenewalOfSubscriptionID { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Pending";

    [MaxLength(255)]
    public string? StripeSessionID { get; set; }

    [MaxLength(255)]
    public string? StripePaymentIntentID { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }

    // Null until the confirmation email is successfully sent.
    public DateTime? ReceiptEmailSentAtUtc { get; set; }
}
