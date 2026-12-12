using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Stripe.Checkout;
using System.Data;
using System.Net.Mail;
using System.Security.Claims;
using BMIT2023_As._Job_Recruitment_System;
using Subscription = BMIT2023_As._Job_Recruitment_System.Models.Subscription;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Employer")]
public class PaymentController(DB db, IConfiguration configuration,
    ILogger<PaymentController> logger, Helper hp) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCheckoutSession(
        string? id, Guid paymentId, long totalSen)
    {
        if (!ModelState.IsValid || paymentId == Guid.Empty || id is not ("Normal" or "Premium"))
            return BadRequest();

        if (TestKey() == null)
            return StatusCode(500, "Stripe TEST key is not configured.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Forbid();

        try
        {
            // Reserve one pending checkout per company before contacting Stripe.
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

            var company = await db.Companies.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == userId);

            if (company == null)
                return Forbid();
            if (company.IsBlocked || company.Role != "Employer")
                return Forbid();

            var previous = await db.PaymentTransactions.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PaymentID == paymentId);
            if (previous != null)
            {
                if (previous.CompanyID != company.Id || previous.PlanID != id)
                    return NotFound();
                return RedirectToAction(nameof(Result), new { id = paymentId });
            }

            var unresolved = await db.PaymentTransactions.AsNoTracking()
                .Where(p => p.CompanyID == company.Id &&
                    (p.Status == "Pending" ||
                     (p.Status == "Paid" && p.FulfilledAtUtc == null)))
                .OrderBy(p => p.CreatedAtUtc)
                .FirstOrDefaultAsync();

            if (unresolved != null)
            {
                TempData["Info"] = "Please resolve your existing payment first.";
                return RedirectToAction(nameof(Result), new { id = unresolved.PaymentID });
            }

            var now = DateTime.UtcNow;
            if (await db.Subscriptions.AnyAsync(s =>
                s.Payment.CompanyID == company.Id && s.StartAtUtc > now))
            {
                TempData["Info"] = "You have already purchased your next subscription.";
                return RedirectToAction("MySubscription", "Subscription");
            }

            var plan = await db.SubscriptionPlans.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
            if (plan == null || plan.DurationMonths != 1 || plan.JobPostingLimit <= 0)
                return NotFound();

            decimal expectedSen = plan.Price * 100m;
            if (plan.Price < 2m || plan.Price > 99999.99m ||
                decimal.Round(plan.Price, 2) != plan.Price || expectedSen != totalSen)
                return BadRequest("Invalid price or price changed. Refresh checkout.");

            db.PaymentTransactions.Add(new PaymentTransaction
            {
                PaymentID = paymentId,
                CompanyID = company.Id,
                PlanID = plan.Id,
                Amount = plan.Price,
                Status = "Pending",
                CreatedAtUtc = now
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            logger.LogWarning(ex, "Could not reserve payment {PaymentID}", paymentId);
            TempData["Info"] = "Checkout could not be saved. Please try again.";
            return RedirectToAction("Checkout", "Subscription", new { id });
        }

        // The SQL reservation is committed. Stripe is contacted outside it.
        db.ChangeTracker.Clear();
        return await ProcessCheckout(paymentId, resume: true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ConfirmPayment(Guid id)
    {
        return ProcessCheckout(id, resume: false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ResumeCheckout(Guid id)
    {
        return ProcessCheckout(id, resume: true);
    }

    // Verify or resume the SAME payment; do not create a second payment record.
    private async Task<IActionResult> ProcessCheckout(Guid id, bool resume)
    {
        var payment = await OwnedPayments().FirstOrDefaultAsync(p => p.PaymentID == id);
        if (payment == null)
            return NotFound();
        if (payment.Status != "Pending")
            return RedirectToAction(nameof(Result), new { id });

        var secret = TestKey();
        if (secret == null)
            return StatusCode(500, "Stripe TEST key is not configured.");

        var service = new SessionService(new StripeClient(secret));
        try
        {
            string? sessionId = payment.StripeSessionID;
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                if (!resume)
                {
                    TempData["Info"] = "Use Resume Checkout to recover this payment.";
                    return RedirectToAction(nameof(Result), new { id });
                }

                if (payment.Company.IsBlocked || payment.Company.Role != "Employer")
                    return Forbid();

                // Stripe may discard an idempotency key after 24 hours.
                // If a session ID is missing, do not blindly recreate old sessions.
                if (DateTime.UtcNow >= payment.CreatedAtUtc.AddHours(20))
                {
                    TempData["Info"] = "This checkout requires Admin review. Do not pay again.";
                    return RedirectToAction(nameof(Result), new { id });
                }

                if (payment.PlanID is not ("Normal" or "Premium"))
                    return BadRequest("This plan is not available for checkout.");

                var options = new SessionCreateOptions
                {
                    Mode = "payment",
                    AllowedPaymentMethodTypes = new List<string> { "card" },
                    CustomerEmail = payment.Company.Email,
                    ClientReferenceId = payment.PaymentID.ToString(),
                    Metadata = new Dictionary<string, string>
                    {
                        ["PaymentID"] = payment.PaymentID.ToString()
                    },
                    SuccessUrl = Url.Action(nameof(Result), "Payment",
                        new { id }, Request.Scheme)!,
                    CancelUrl = Url.Action(nameof(Result), "Payment",
                        new { id, cancelled = true }, Request.Scheme)!,
                    LineItems = new List<SessionLineItemOptions>
                    {
                        new()
                        {
                            Quantity = 1,
                            PriceData = new SessionLineItemPriceDataOptions
                            {
                                Currency = "myr",
                                UnitAmount = (long)(payment.Amount * 100m),
                                ProductData = new SessionLineItemPriceDataProductDataOptions
                                {
                                    Name = payment.Plan.Name
                                }
                            }
                        }
                    }
                };

                // Keep the original amount and idempotency key when retrying.
                var created = await service.CreateAsync(options, new RequestOptions
                {
                    IdempotencyKey = payment.PaymentID.ToString("N")
                });

                if (string.IsNullOrWhiteSpace(created.Id) || !MatchesPayment(created, payment))
                    return BadRequest("Checkout Session does not match this payment.");

                // Atomic update: never overwrite an already linked Session ID.
                await db.PaymentTransactions
                    .Where(p => p.PaymentID == id && p.Status == "Pending" &&
                                p.StripeSessionID == null)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.StripeSessionID, created.Id));

                payment = await OwnedPayments().FirstOrDefaultAsync(p => p.PaymentID == id);
                if (payment == null)
                    return NotFound();
                if (payment.Status != "Pending")
                    return RedirectToAction(nameof(Result), new { id });
                if (payment.StripeSessionID != created.Id)
                {
                    logger.LogError("Conflicting Stripe session for {PaymentID}", id);
                    return BadRequest("Checkout requires Admin review.");
                }
                sessionId = payment.StripeSessionID;
            }

            // Retrieve the latest server-side state, even after an idempotent retry.
            var session = await service.GetAsync(sessionId);
            if (!MatchesPayment(session, payment))
            {
                logger.LogWarning("Stripe checkout mismatch for {PaymentID}", id);
                return BadRequest("Checkout Session does not match this payment.");
            }

            if (session.PaymentStatus == "paid" && session.Status == "complete")
                return await FulfillPaidSession(id, session);

            if (session.Status == "expired" && session.PaymentStatus == "unpaid")
            {
                // Do not overwrite a payment that another request already processed.
                await db.PaymentTransactions
                    .Where(p => p.PaymentID == id && p.Status == "Pending")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.Status, "Expired"));
                TempData["Info"] = "This checkout expired. You may select a plan again.";
            }
            else if (resume && session.Status == "open" &&
                     session.PaymentStatus == "unpaid" && !string.IsNullOrWhiteSpace(session.Url))
            {
                if (payment.Company.IsBlocked || payment.Company.Role != "Employer")
                    return Forbid();
                return Redirect(session.Url);
            }
            else
            {
                TempData["Info"] = "Stripe has not confirmed payment. Please verify again later.";
            }
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Stripe request failed for {PaymentID}", id);
            TempData["Info"] = "Could not contact Stripe. Resume or verify this same payment later.";
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            logger.LogWarning(ex, "Payment database update failed for {PaymentID}", id);
            TempData["Info"] = "Could not update payment. Please verify this same payment again.";
        }

        return RedirectToAction(nameof(Result), new { id });
    }

    // Match trusted Stripe data against the local payment, not the browser form.
    private static bool MatchesPayment(Session session, PaymentTransaction payment)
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

    private async Task<IActionResult> FulfillPaidSession(Guid id, Session session)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await using (var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable))
        {
            var payment = await db.PaymentTransactions
                .Include(p => p.Plan)
                .Include(p => p.Subscription)
                .FirstOrDefaultAsync(p => p.PaymentID == id && p.CompanyID == userId);

            if (payment == null)
                return NotFound();
            if (string.IsNullOrWhiteSpace(payment.StripeSessionID) ||
                !MatchesPayment(session, payment) || session.PaymentStatus != "paid" ||
                session.Status != "complete")
                return BadRequest("Checkout Session does not match this payment.");

            // Repeated verification cannot grant another subscription.
            if (payment.Status == "Paid")
                return RedirectToAction(nameof(Result), new { id });
            if (payment.Subscription != null || payment.FulfilledAtUtc.HasValue)
                return BadRequest("This payment requires Admin review.");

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
                // An active term can be renewed once. If it expired, start now.
                var current = terms.FirstOrDefault();
                var start = current?.EndAtUtc ?? now;

                db.Subscriptions.Add(new Subscription
                {
                    Id = "SUB-" + payment.PaymentID.ToString("N"),
                    PaymentID = payment.PaymentID,
                    StartAtUtc = start,
                    EndAtUtc = start.AddMonths(payment.Plan.DurationMonths)
                });
                payment.FulfilledAtUtc = now;
            }

            // A verified payment is Paid even when entitlement requires review.
            payment.Status = "Paid";
            payment.PaidAtUtc ??= now;
            payment.StripePaymentIntentID = session.PaymentIntentId;

            if (issue != null)
                logger.LogError("Paid transaction {PaymentID} requires review: {Issue}", id, issue);

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        // SMTP is outside the SQL transaction; failure cannot reverse payment.
        await TrySendReceiptEmailAsync(id);
        return RedirectToAction(nameof(Result), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Result(Guid id, bool cancelled = false)
    {
        var payment = await OwnedPayments().FirstOrDefaultAsync(p => p.PaymentID == id);
        if (payment == null)
            return NotFound();

        ViewBag.Cancelled = cancelled;
        return View(payment);
    }

    [HttpGet]
    public async Task<IActionResult> Receipt(Guid id)
    {
        var payment = await OwnedPayments()
            .FirstOrDefaultAsync(p => p.PaymentID == id && p.Status == "Paid");
        if (payment == null)
            return NotFound();

        return View(payment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailReceipt(Guid id)
    {
        var payment = await OwnedPayments()
            .FirstOrDefaultAsync(p => p.PaymentID == id && p.Status == "Paid");
        if (payment == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(payment.StripeSessionID))
            TempData["Info"] = "Local sample receipts are not emailed.";
        else if (payment.ReceiptEmailSentAtUtc.HasValue)
            TempData["Info"] = "The receipt email has already been sent.";
        else
            TempData["Info"] = await TrySendReceiptEmailAsync(id)
                ? "Receipt email sent."
                : "Email could not be sent. Your receipt is still available here.";

        return RedirectToAction(nameof(Receipt), new { id });
    }

    // Shared ownership query for the status, receipt and verification actions.
    private IQueryable<PaymentTransaction> OwnedPayments()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Company)
            .Include(p => p.Plan)
            .Include(p => p.Subscription)
            .Where(p => p.CompanyID == userId);
    }

    private string? TestKey()
    {
        var key = configuration["Stripe:SecretKey"];
        return key != null && key.StartsWith("sk_test_", StringComparison.Ordinal) ? key : null;
    }

    private async Task<bool> TrySendReceiptEmailAsync(Guid id)
    {
        try
        {
            var payment = await db.PaymentTransactions
                .Include(p => p.Company)
                .Include(p => p.Plan)
                .Include(p => p.Subscription)
                .FirstOrDefaultAsync(p => p.PaymentID == id && p.Status == "Paid");
            if (payment == null)
                return false;
            if (payment.ReceiptEmailSentAtUtc.HasValue)
                return true;

            var company = payment.Company;
            if (string.IsNullOrWhiteSpace(payment.StripeSessionID) ||
                string.IsNullOrWhiteSpace(company.Email) ||
                company.Email.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
                return false;

            var result = payment.Subscription is { } term
                ? $"Subscription period (UTC): {term.StartAtUtc:dd MMM yyyy HH:mm} – {term.EndAtUtc:dd MMM yyyy HH:mm}"
                : "Payment received; contact Admin about activation or refund.";

            using var mail = new MailMessage();
            mail.To.Add(new MailAddress(company.Email, company.CompanyName));
            mail.Subject = "[TEST] Subscription payment receipt";
            mail.Body = $"""
                TEST PAYMENT RECEIPT
                Receipt: {payment.PaymentID}
                Company: {payment.Company.CompanyName}
                Product: {payment.Plan.Name} ({payment.PlanID})
                Payment verified (UTC): {payment.PaidAtUtc:dd MMM yyyy HH:mm}
                Amount: RM {payment.Amount:N2}
                {result}
                This is a Stripe TEST payment. No real money was charged.
                """;

            await hp.SendEmailAsync(mail);
            payment.ReceiptEmailSentAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Receipt email failed for {PaymentID}", id);
            return false;
        }
    }
}
