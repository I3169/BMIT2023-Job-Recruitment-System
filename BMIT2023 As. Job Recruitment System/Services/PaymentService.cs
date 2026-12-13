using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Stripe;
using Stripe.Checkout;
using System.Data;
using System.Net;
using System.Net.Mail;
using Subscription = BMIT2023_As._Job_Recruitment_System.Models.Subscription;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Shared verification, fulfilment and receipt email from PaymentController.
public class PaymentService(DB db, IConfiguration cf, Helper hp,
    ILogger<PaymentService> logger)
{
    private static readonly SemaphoreSlim emailLock = new(1, 1);

    public async Task<string> VerifyAsync(Guid id)
    {
        var payment = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == id);
        if (payment == null)
            return "Payment not found.";
        if (payment.Status == "Paid" && payment.FulfilledAtUtc.HasValue)
            return "Payment already confirmed.";
        if (payment.Status != "Pending" && payment.Status != "Paid")
            return "This payment is no longer pending.";
        if (string.IsNullOrWhiteSpace(payment.StripeSessionID))
            return "No linked checkout. Review or resume the original payment.";

        var key = cf["Stripe:SecretKey"];
        if (key == null || !key.StartsWith("sk_test_", StringComparison.Ordinal))
            return "Payment service is not configured.";

        try
        {
            var service = new SessionService(new StripeClient(key));
            var session = await service.GetAsync(payment.StripeSessionID);
            return await ApplySessionAsync(id, session);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Verification failed for {PaymentID}", id);
            return "Could not contact Stripe. Please check again later.";
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            db.ChangeTracker.Clear();
            logger.LogWarning(ex, "Payment update failed for {PaymentID}", id);
            return "Could not update payment. Please check again later.";
        }
    }

    // Match trusted Stripe data against the local payment, not the browser form.
    public static bool MatchesPayment(Session session, PaymentTransaction payment)
    {
        return !session.Livemode &&
               (payment.StripeSessionID == null || session.Id == payment.StripeSessionID) &&
               session.Mode == "payment" &&
               string.Equals(session.Currency, "myr", StringComparison.OrdinalIgnoreCase) &&
               session.AmountTotal == payment.Amount * 100m &&
               Guid.TryParse(session.ClientReferenceId, out var referenceId) &&
               referenceId == payment.PaymentID &&
               session.Metadata != null &&
               session.Metadata.TryGetValue("PaymentID", out var metadataId) &&
               metadataId == payment.PaymentID.ToString();
    }

    public async Task<string> ApplySessionAsync(Guid id, Session session)
    {
        // Keep the verification and subscription update in one transaction.
        db.ChangeTracker.Clear();
        string message;
        await using (var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable))
        {
            var payment = await db.PaymentTransactions
                .Include(p => p.Plan)
                .Include(p => p.Subscription)
                .FirstOrDefaultAsync(p => p.PaymentID == id);

            if (payment == null || string.IsNullOrWhiteSpace(payment.StripeSessionID) ||
                !MatchesPayment(session, payment))
            {
                logger.LogWarning("Stripe checkout mismatch for {PaymentID}", id);
                return "Checkout does not match this payment. Admin review required.";
            }

            if (payment.Status == "Paid" && payment.FulfilledAtUtc.HasValue)
                return "Payment already confirmed.";
            if (payment.Status is not ("Pending" or "Paid"))
                return "This payment is no longer pending.";

            if (session.Status == "expired" && session.PaymentStatus == "unpaid" &&
                payment.Status == "Pending")
            {
                payment.Status = "Expired";
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return "Checkout expired. You may select a plan again.";
            }

            if (session.PaymentStatus != "paid" || session.Status != "complete")
                return "Payment is not confirmed yet.";
            if (payment.Subscription != null || payment.FulfilledAtUtc.HasValue)
                return "Payment requires Admin review.";

            var now = DateTime.UtcNow;
            var terms = await db.Subscriptions.AsNoTracking()
                .Where(s => s.Payment.CompanyID == payment.CompanyID && s.EndAtUtc > now)
                .ToListAsync();

            string? issue = null;
            if (payment.PlanID is not ("Normal" or "Premium") ||
                payment.Plan.DurationMonths != 1 || payment.Plan.JobPostingLimit <= 0)
                issue = "Purchased plan is unavailable.";
            else if (terms.Count > 1 || terms.Any(s => s.StartAtUtc > now))
                issue = "A scheduled subscription already exists or terms are inconsistent.";
            else
            {
                var start = terms.FirstOrDefault()?.EndAtUtc ?? now;
                db.Subscriptions.Add(new Subscription
                {
                    Id = "SUB-" + payment.PaymentID.ToString("N"),
                    PaymentID = payment.PaymentID,
                    StartAtUtc = start,
                    EndAtUtc = start.AddMonths(payment.Plan.DurationMonths)
                });
                payment.FulfilledAtUtc = now;
            }

            // Record confirmed money even if the term needs review.
            payment.Status = "Paid";
            payment.PaidAtUtc ??= now;
            payment.StripePaymentIntentID = session.PaymentIntentId;
            if (issue != null)
                logger.LogWarning("Payment {PaymentID}: {Issue}", id, issue);

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            message = issue ?? "Payment confirmed and subscription purchased.";
        }

        // Email failure must not reverse a confirmed payment.
        db.ChangeTracker.Clear();
        await SendReceiptAsync(id);
        return message;
    }

    public async Task<string> SendReceiptAsync(Guid id)
    {
        // Avoid simultaneous email submissions in this local application.
        await emailLock.WaitAsync();
        try
        {
            var payment = await db.PaymentTransactions.AsNoTracking()
                .Include(p => p.Company).Include(p => p.Plan)
                .Include(p => p.Subscription)
                .FirstOrDefaultAsync(p => p.PaymentID == id && p.Status == "Paid");
            if (payment == null)
                return "Receipt is not available yet.";
            if (payment.ReceiptEmailSentAtUtc.HasValue)
                return "Receipt email has already been sent.";
            if (string.IsNullOrWhiteSpace(payment.StripeSessionID))
                return "Sample receipts are not emailed.";
            if (string.IsNullOrWhiteSpace(payment.Company.Email) ||
                payment.Company.Email.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
                return "Email is unavailable for this account.";

            var company = WebUtility.HtmlEncode(payment.Company.CompanyName);
            var plan = WebUtility.HtmlEncode(payment.Plan.Name);
            var period = payment.Subscription is { } term
                ? $"{term.StartAtUtc.AddHours(8):dd MMM yyyy, hh:mm tt} – {term.EndAtUtc.AddHours(8):dd MMM yyyy, hh:mm tt} (MYT)"
                : "Subscription awaiting administrator review.";
            using var mail = new MailMessage();
            mail.To.Add(new MailAddress(payment.Company.Email, payment.Company.CompanyName));
            mail.Subject = "JobPls Payment Receipt";
            mail.IsBodyHtml = true;
            mail.Body = $"""
                <h2>JobPls Payment Receipt</h2>
                <p>Hello {company}, your payment has been confirmed.</p>
                <p>Reference: {payment.PaymentID}<br>
                Plan: {plan}<br>
                Amount: RM {payment.Amount:N2}<br>
                Payment date: {payment.PaidAtUtc?.AddHours(8):dd MMM yyyy, hh:mm tt} (MYT)<br>
                Subscription: {period}</p>
                <p>Your receipt is available under Payment History.</p>
                <p>Sandbox transaction. No actual money was charged.</p>
                """;
            await hp.SendEmailAsync(mail);
            await db.PaymentTransactions.Where(p => p.PaymentID == id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.ReceiptEmailSentAtUtc, DateTime.UtcNow));
            return "Receipt email sent.";
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Receipt email failed for {PaymentID}", id);
            return "Email could not be sent. Your receipt is still available.";
        }
        finally
        {
            emailLock.Release();
        }
    }
}
