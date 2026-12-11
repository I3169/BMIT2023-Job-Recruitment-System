using BMIT2023_As._Job_Recruitment_System.Models;
using MailKit;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Stripe;
using Stripe.Checkout;
using System.Data;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize]
public class PaymentController(DB db, IConfiguration configuration,
    ILogger<PaymentController> logger) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCheckoutSession(
        string? id, Guid paymentId, long totalSen)
    {
        if (paymentId == Guid.Empty || id is not ("P01" or "P02"))
            return BadRequest();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Forbid();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserID == userId);
        if (user == null || user.IsBlocked || user.Role != "Employer")
            return Forbid();

        var company = await db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.OwnerUserID == userId);
        if (company == null)
            return BadRequest("Register a company before purchasing.");

        var product = await db.SubscriptionPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlanID == id);
        if (product == null || product.Price <= 0 || product.DurationMonths != 1)
            return NotFound();

        // The posted payment ID is a retry identifier, not proof of payment.
        var previous = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == paymentId);
        if (previous != null)
        {
            if (previous.OwnerUserID != userId || previous.PlanID != id)
                return NotFound();
            return RedirectToAction(nameof(Result), new { id = paymentId });
        }

        var now = DateTime.UtcNow;
        var terms = await db.EmployerSubscriptions.AsNoTracking()
            .Where(s => s.CompanyID == company.CompanyID && s.EndAtUtc > now)
            .ToListAsync();

        // Do not allow a new purchase while a current or scheduled term exists.
        if (terms.Any())
            return BadRequest("You can purchase another plan after your current subscription expires.");

        var expectedSen = product.Price * 100m;
        if (expectedSen != decimal.Truncate(expectedSen) ||
            expectedSen < 200m || expectedSen > 99_999_999m ||
            expectedSen != totalSen)
            return BadRequest("The price changed. Refresh checkout.");

        var secret = configuration["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret) || !secret.StartsWith("sk_test_"))
            return StatusCode(500, "Stripe test credentials are missing.");

        var payment = new PaymentTransaction
        {
            PaymentID = paymentId,
            OwnerUserID = userId,
            CompanyID = company.CompanyID,
            CompanyName = company.CompanyName,
            PlanID = product.PlanID,
            PlanName = product.PlanName,
            Amount = expectedSen / 100m,
            CreatedAtUtc = now
        };
        db.PaymentTransactions.Add(payment);
        await db.SaveChangesAsync();

        var options = new SessionCreateOptions
        {
            Mode = "payment", // One-time prepaid checkout, not auto-renewing billing.
            AllowedPaymentMethodTypes = new List<string> { "card" },
            CustomerEmail = user.Email,
            ClientReferenceId = payment.PaymentID.ToString(),
            Metadata = new Dictionary<string, string>
            {
                ["PaymentID"] = payment.PaymentID.ToString()
            },
            SuccessUrl = Url.Action(nameof(Result), "Payment",
                new { id = payment.PaymentID }, Request.Scheme)!,
            CancelUrl = Url.Action(nameof(Result), "Payment",
                new { id = payment.PaymentID, cancelled = true }, Request.Scheme)!,
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "myr",
                        UnitAmount = (long)expectedSen,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = product.PlanName
                        }
                    }
                }
            }
        };

        try
        {
            var service = new SessionService(new StripeClient(secret));
            var session = await service.CreateAsync(options,
                new RequestOptions { IdempotencyKey = paymentId.ToString("N") });

            payment.StripeSessionID = session.Id;
            await db.SaveChangesAsync();

            if (string.IsNullOrWhiteSpace(session.Url))
                return StatusCode(502, "Stripe did not return a checkout URL.");

            return Redirect(session.Url);
        }
        catch (StripeException ex)
        {
            logger.LogError(ex, "Checkout Session creation failed for {PaymentID}", paymentId);
            TempData["Info"] = "Could not open Stripe Checkout. Please try again.";
            return RedirectToAction(nameof(Result), new { id = paymentId });
        }
    }

    // Called only by the logged-in employer after returning from Stripe.
    // Never trust a browser-supplied payment status: retrieve it from Stripe.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var payment = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == id && p.OwnerUserID == userId);

        if (payment == null)
            return NotFound();

        if (payment.Status != "Pending")
            return RedirectToAction(nameof(Result), new { id });

        if (string.IsNullOrWhiteSpace(payment.StripeSessionID))
        {
            TempData["Info"] = "Stripe Checkout did not start. Please select a plan again.";
            return RedirectToAction(nameof(Result), new { id });
        }

        var secret = configuration["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret) || !secret.StartsWith("sk_test_"))
            return StatusCode(500, "Stripe TEST key is not configured.");

        Session session;
        try
        {
            // The Session ID comes from our database, not from the form.
            var service = new SessionService(new StripeClient(secret));
            session = await service.GetAsync(payment.StripeSessionID);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Could not verify Stripe payment {PaymentID}", id);
            TempData["Info"] = "Could not contact Stripe. Please verify again later.";
            return RedirectToAction(nameof(Result), new { id });
        }

        if (session.Livemode)
            return BadRequest("Live payments are not accepted.");

        if (session.PaymentStatus == "paid")
        {
            // Existing method validates ID, amount, MYR and metadata,
            // and creates the subscription once in a database transaction.
            var response = await FulfillPaidSession(session);
            if (response is not OkResult)
                return response;
        }
        else if (session.Status == "expired")
        {
            var savedPayment = await db.PaymentTransactions
                .FirstOrDefaultAsync(p => p.PaymentID == id && p.OwnerUserID == userId);
            if (savedPayment?.Status == "Pending")
            {
                savedPayment.Status = "Expired";
                await db.SaveChangesAsync();
            }
        }
        else
        {
            TempData["Info"] = "Stripe has not confirmed payment. You can try again later.";
        }

        return RedirectToAction(nameof(Result), new { id });
    }

    private async Task<IActionResult> FulfillPaidSession(Session session)
    {
        if (!Guid.TryParse(session.ClientReferenceId, out var paymentId))
            return Ok(); // Ignore checkouts that do not belong to this application.

        // Keep the payment status and entitlement update in ONE SQL transaction.
        // Serializable isolation protects the read-check-write flow on SQL Server.
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);

        var payment = await db.PaymentTransactions
            .FirstOrDefaultAsync(p => p.PaymentID == paymentId);
        if (payment == null)
            return Ok(); // The session belongs to another application.
        if (payment.StripeSessionID == null)
            return BadRequest("No Checkout Session was saved for this payment.");

        if (payment.StripeSessionID != session.Id ||
            session.Mode != "payment" ||
            !string.Equals(session.Currency, "myr", StringComparison.OrdinalIgnoreCase) ||
            session.AmountTotal != (long)(payment.Amount * 100m) ||
            session.Metadata == null ||
            !session.Metadata.TryGetValue("PaymentID", out var metadataId) ||
            metadataId != payment.PaymentID.ToString())
        {
            logger.LogError("Stripe checkout mismatch for payment {PaymentID}", paymentId);
            return BadRequest("Checkout Session does not match the payment.");
        }

        if (payment.Status == "Paid")
            return Ok(); // Already processed; Paid without fulfillment needs Admin review.

        var now = DateTime.UtcNow;
        string? issue = null;

        // Historical safety: accept Stripe callbacks for P03 Checkout Sessions
        // created before P03 was discontinued. New P03 purchases are blocked above.
        // Remove this legacy branch only after all old P03 sessions are settled.
        if (payment.PlanID == "P03")
        {
            var term = payment.SlotSubscriptionID.HasValue
                ? await db.EmployerSubscriptions.FirstOrDefaultAsync(s =>
                    s.SubscriptionID == payment.SlotSubscriptionID.Value &&
                    s.CompanyID == payment.CompanyID &&
                    s.StartAtUtc <= now && now < s.EndAtUtc)
                : null;

            if (term == null || payment.SlotQuantity is < 1 or > 1000 ||
                (long)term.JobPostingLimit + payment.SlotQuantity > int.MaxValue)
                issue = "Extra-slot term expired or is no longer eligible.";
            else
                term.JobPostingLimit += payment.SlotQuantity;
        }
        else if (payment.PlanID is "P01" or "P02")
        {
            var plan = await db.SubscriptionPlans.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PlanID == payment.PlanID);

            if (plan == null || plan.DurationMonths != 1)
            {
                issue = "The purchased subscription plan is unavailable.";
            }
            else
            {
                var terms = await db.EmployerSubscriptions
                    .Where(s => s.CompanyID == payment.CompanyID && s.EndAtUtc > now)
                    .ToListAsync();
                DateTime? startUtc = null;

                // Legacy only: settle Stripe renewal sessions opened before
                // scheduled renewal was removed. New checkout cannot create these.
                if (payment.RenewalOfSubscriptionID.HasValue)
                {
                    var current = terms.FirstOrDefault(s =>
                        s.SubscriptionID == payment.RenewalOfSubscriptionID.Value &&
                        s.StartAtUtc <= now);

                    if (current == null || terms.Any(s => s.StartAtUtc > now))
                        issue = "The renewal period is no longer eligible.";
                    else
                        startUtc = current.EndAtUtc;
                }
                else if (terms.Count > 0)
                    issue = "Another active or scheduled subscription already exists.";
                else
                    startUtc = now;

                if (startUtc.HasValue)
                {
                    db.EmployerSubscriptions.Add(new EmployerSubscription
                    {
                        PaymentID = payment.PaymentID,
                        CompanyID = payment.CompanyID,
                        StartAtUtc = startUtc.Value,
                        EndAtUtc = startUtc.Value.AddMonths(plan.DurationMonths),
                        JobPostingLimit = plan.JobPostingLimit
                    });
                }
            }
        }
        else
            issue = "Unknown subscription product.";

        // Stripe has confirmed the card payment even if entitlement is now ineligible.
        // In that exceptional situation record Paid but leave FulfilledAtUtc null;
        // an administrator must refund or resolve the purchase manually.
        payment.Status = "Paid";
        payment.PaidAtUtc ??= now;
        payment.StripePaymentIntentID = session.PaymentIntentId;

        if (issue == null)
            payment.FulfilledAtUtc = now;
        else
            logger.LogError("Paid transaction {PaymentID} requires manual review: {Issue}",
                payment.PaymentID, issue);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        // Never send email inside the SQL transaction. Sending is best-effort:
        // an SMTP outage must not undo a verified and fulfilled Stripe payment.
        await TrySendReceiptEmailAsync(payment.PaymentID);
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> Result(Guid id, bool cancelled = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var payment = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == id && p.OwnerUserID == userId);

        if (payment == null)
            return NotFound();

        ViewBag.Cancelled = cancelled;
        return View(payment);
    }

    // Paid receipts are private to the person who purchased the product.
    [HttpGet]
    public async Task<IActionResult> Receipt(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var payment = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == id &&
                                      p.OwnerUserID == userId &&
                                      p.Status == "Paid");

        if (payment == null)
            return NotFound();

        return View(payment);
    }

    // Optional manual retry if SMTP was unavailable after payment verification.
    // The email always goes to the owner's database email, never a posted address.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailReceipt(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var payment = await db.PaymentTransactions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PaymentID == id &&
                                      p.OwnerUserID == userId &&
                                      p.Status == "Paid");

        if (payment == null)
            return NotFound();

        if (payment.ReceiptEmailSentAtUtc.HasValue)
        {
            TempData["Info"] = "The receipt email has already been sent.";
        }
        else
        {
            var sent = await TrySendReceiptEmailAsync(id);
            TempData["Info"] = sent
                ? "Receipt email sent."
                : "Email could not be sent. Your receipt is still available here.";
        }

        return RedirectToAction(nameof(Receipt), new { id });
    }

    // Email is best-effort; a failed email never reverses a Stripe payment.
    private async Task<bool> TrySendReceiptEmailAsync(Guid paymentId)
    {
        var payment = await db.PaymentTransactions
            .FirstOrDefaultAsync(p => p.PaymentID == paymentId);

        if (payment == null || payment.Status != "Paid")
            return false;
        if (payment.ReceiptEmailSentAtUtc.HasValue)
            return true;

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserID == payment.OwnerUserID);
        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return false;

        var host = configuration["Email:SmtpHost"];
        var username = configuration["Email:Username"];
        var password = configuration["Email:Password"];
        var from = configuration["Email:FromAddress"];
        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(from) ||
            !int.TryParse(configuration["Email:SmtpPort"], out var port) ||
            port is < 1 or > 65535)
        {
            logger.LogWarning("SMTP is not configured for receipt {PaymentID}", paymentId);
            return false;
        }

        var description = payment.PlanID == "P03"
            ? $"{payment.SlotQuantity} extra job slot(s) (historical purchase)"
            : "Monthly subscription";
        var result = payment.FulfilledAtUtc.HasValue
            ? "Subscription activated."
            : "Payment received; contact Admin about activation or refund.";

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress("Job Recruitment System TEST", from));
        email.To.Add(new MailboxAddress(user.Name, user.Email));
        email.Subject = "[TEST] Subscription payment receipt";
        email.Body = new TextPart("plain")
        {
            Text = $"""
                TEST PAYMENT RECEIPT
                Receipt: {payment.PaymentID}
                Company: {payment.CompanyName}
                Product: {payment.PlanName} ({payment.PlanID})
                Description: {description}
                Payment date (UTC): {payment.PaidAtUtc:dd MMM yyyy HH:mm}
                Amount: RM {payment.Amount:N2}
                {result}
                This is a Stripe TEST payment. No real money was charged.
                """
        };

        try
        {
            using var smtp = new MailKit.Net.Smtp.SmtpClient();
            var security = port == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await smtp.ConnectAsync(host, port, security);
            await smtp.AuthenticateAsync(username, password);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);

            payment.ReceiptEmailSentAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Receipt email failed for {PaymentID}", paymentId);
            return false;
        }
    }

}
