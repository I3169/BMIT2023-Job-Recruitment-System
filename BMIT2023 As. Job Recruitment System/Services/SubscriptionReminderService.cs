using BMIT2023_As._Job_Recruitment_System.Models;
using MailKit;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace BMIT2023_As._Job_Recruitment_System.Services;

public class SubscriptionReminderService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SubscriptionReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckSubscriptions(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Subscription reminder check failed.");
                }

                // Check on startup, then every 12 hours while the website runs.
                await Task.Delay(TimeSpan.FromHours(12), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
    }

    private async Task CheckSubscriptions(CancellationToken cancellationToken)
    {
        // P8: Read email settings from IConfiguration.
        var host = configuration["Email:SmtpHost"];
        var username = configuration["Email:Username"];
        var password = configuration["Email:Password"];
        var from = configuration["Email:FromAddress"];
        var port = configuration.GetValue<int>("Email:SmtpPort");

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(from) ||
            port < 1 || port > 65535)
            return;

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DB>();
        var now = DateTime.UtcNow;

        // P8: Compare DateTime values. Select only emails not yet sent.
        var subscriptions = await db.EmployerSubscriptions
            .Include(s => s.Payment)
            .Where(s => s.StartAtUtc <= now &&
                ((s.EndAtUtc > now && s.EndAtUtc <= now.AddDays(7) &&
                  s.ExpiryReminderSentAtUtc == null) ||
                 (s.EndAtUtc <= now && s.EndAtUtc >= now.AddDays(-7) &&
                  s.ExpiryNoticeSentAtUtc == null)))
            .ToListAsync(cancellationToken);

        foreach (var subscription in subscriptions)
        {
            // Do not remind an employer who already purchased a succeeding term.
            bool hasNext = await db.EmployerSubscriptions.AnyAsync(s =>
                s.CompanyID == subscription.CompanyID &&
                s.SubscriptionID != subscription.SubscriptionID &&
                s.StartAtUtc >= subscription.EndAtUtc,
                cancellationToken);
            if (hasNext) continue;

            var company = await db.Companies.FirstOrDefaultAsync(
                c => c.CompanyID == subscription.CompanyID, cancellationToken);
            if (company == null) continue;

            var user = await db.Users.FirstOrDefaultAsync(
                u => u.UserID == company.OwnerUserID, cancellationToken);
            if (user == null || string.IsNullOrWhiteSpace(user.Email)) continue;

            bool expired = subscription.EndAtUtc <= now;

            // P8: Construct the email with a recipient, subject and body.
            var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress("Job Recruitment System TEST", from));
            mail.To.Add(new MailboxAddress(user.Name, user.Email));
            mail.Subject = expired
                ? "[TEST] Your subscription has expired"
                : "[TEST] Your subscription expires soon";
            mail.Body = new TextPart("plain")
            {
                Text = $"Hello {user.Name},\n\n" +
                    $"Your {subscription.Payment.PlanName} subscription for " +
                    $"{company.CompanyName} {(expired ? "expired" : "expires")} on " +
                    $"{subscription.EndAtUtc:dd MMM yyyy HH:mm} UTC.\n\n" +
                    "Visit My Subscription to view your status and " +
                    "choose a new plan after expiry.\n\n" +
                    "Job Recruitment System (TEST)"
            };

            try
            {
                // P8 uses SmtpClient. We keep MailKit because it is
                // already used by this project's Stripe receipt emails.
                using var smtp = new MailKit.Net.Smtp.SmtpClient();
                var security = port == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;

                await smtp.ConnectAsync(host, port, security, cancellationToken);
                await smtp.AuthenticateAsync(username, password, cancellationToken);
                await smtp.SendAsync(mail, cancellationToken);
                await smtp.DisconnectAsync(true, cancellationToken);

                // P4: Update the saved record after successfully sending.
                if (expired)
                    subscription.ExpiryNoticeSentAtUtc = DateTime.UtcNow;
                else
                    subscription.ExpiryReminderSentAtUtc = DateTime.UtcNow;

                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Keep the timestamp null so a later check can retry.
                logger.LogWarning(ex,
                    "Reminder email failed for subscription {SubscriptionID}",
                    subscription.SubscriptionID);
            }
        }
    }
}
