using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace BMIT2023_As._Job_Recruitment_System.Services;

public class SubscriptionReminderService(
    IServiceScopeFactory scopeFactory,
    ILogger<SubscriptionReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckSubscriptions(stoppingToken);
            }
            catch (Exception ex)
                when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex,
                    "Subscription reminder check failed.");
            }

            await Task.Delay(
                TimeSpan.FromHours(12), stoppingToken);
        }
    }

    private async Task CheckSubscriptions(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<DB>();
        var hp = scope.ServiceProvider.GetRequiredService<Helper>();

        var now = DateTime.UtcNow;
        var nextWeek = now.AddDays(7);
        var lastWeek = now.AddDays(-7);

        // Only send reminders for valid terms without a renewal.
        var validTerms = db.Subscriptions.ValidTerms();
        var subscriptions = await validTerms
            .Include(s => s.Payment)
                .ThenInclude(p => p.Plan)
            .Include(s => s.Payment)
                .ThenInclude(p => p.Company)
            .Where(s =>
                s.StartAtUtc <= now &&
                (
                    (s.EndAtUtc > now &&
                     s.EndAtUtc <= nextWeek &&
                     s.ExpiryReminderSentAtUtc == null)
                    ||
                    (s.EndAtUtc <= now &&
                     s.EndAtUtc >= lastWeek &&
                     s.ExpiryNoticeSentAtUtc == null)
                ))
            .Where(s => !validTerms.Any(next =>
                next.Payment.CompanyID == s.Payment.CompanyID &&
                next.Id != s.Id &&
                (s.EndAtUtc > now
                    ? next.StartAtUtc <= s.EndAtUtc && next.EndAtUtc > s.EndAtUtc
                    : next.StartAtUtc >= s.EndAtUtc && next.StartAtUtc <= now && next.EndAtUtc > now)))
            .ToListAsync(cancellationToken);

        foreach (var subscription in subscriptions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var company = subscription.Payment.Company;
            var plan = subscription.Payment.Plan;

            if (company.IsBlocked || string.IsNullOrWhiteSpace(company.Email) ||
                company.Email.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
                continue;

            bool expired = subscription.EndAtUtc <= now;

            try
            {
                using var mail = new MailMessage();

                mail.To.Add(
                    new MailAddress(company.Email, company.CompanyName));

                mail.Subject = expired
                    ? "JobPls: Your subscription has expired"
                    : "JobPls: Your subscription expires soon";

                mail.Body =
                    $"Hello {company.CompanyName},\n\n" +
                    $"Your {plan.Name} subscription for " +
                    $"{company.CompanyName} " +
                    $"{(expired ? "expired" : "expires")} on " +
                    $"{subscription.EndAtUtc.AddHours(8):dd MMM yyyy, hh:mm tt} MYT.\n\n" +
                    "Visit My Subscription to view your status " +
                    "and purchase your next subscription.\n\n" +
                    "JobPls";

                await hp.SendEmailAsync(
                    mail, cancellationToken);
            }
            catch (Exception ex)
                when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex,
                    "Reminder email failed for subscription {SubscriptionID}",
                    subscription.Id);

                continue;
            }

            // Record successful email submission.
            if (expired)
                subscription.ExpiryNoticeSentAtUtc = DateTime.UtcNow;
            else
                subscription.ExpiryReminderSentAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
