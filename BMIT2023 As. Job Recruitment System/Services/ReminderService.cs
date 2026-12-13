using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace BMIT2023_As._Job_Recruitment_System.Services
{
    public class ReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<ReminderService> logger;

        // How often to check, and how far ahead to remind
        private static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(1);   // change to FromHours(1) after testing
        private static readonly TimeSpan RemindBefore = TimeSpan.FromHours(24);

        public ReminderService(IServiceScopeFactory scopeFactory, ILogger<ReminderService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SendDueRemindersAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Reminder check failed");
                }

                await Task.Delay(CheckEvery, stoppingToken);
            }
        }

        private async Task SendDueRemindersAsync()
        {
            // A background service lives for the whole app, but DB is per-request,
            // so we create our own scope each time we check.
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DB>();
            var email = scope.ServiceProvider.GetRequiredService<EmailService>();

            var now = DateTime.Now;
            var limit = now + RemindBefore;

            var due = await db.Interviews
                .Include(i => i.Slot)
                .Include(i => i.JobApplication).ThenInclude(a => a.JobSeeker)
                .Where(i => i.Status == "Scheduled" &&
                            i.JobApplication.Status == "Shortlisted" &&
                            !i.JobApplication.JobSeeker.IsBlocked && !i.Slot.Company.IsBlocked &&
                            i.Slot.CompanyId == i.JobApplication.Job.CompanyId &&
                            !i.ReminderSent &&
                            i.Slot.StartDateTime > now &&
                            i.Slot.StartDateTime <= limit)
                .ToListAsync();

            foreach (var iv in due)
            {
                // Recheck eligibility in case the interview was cancelled during the scan.
                if (!await db.Interviews.AnyAsync(i => i.InterviewId == iv.InterviewId &&
                    i.Status == "Scheduled" && !i.ReminderSent && i.JobApplication.Status == "Shortlisted" &&
                    !i.JobApplication.JobSeeker.IsBlocked && !i.Slot.Company.IsBlocked &&
                    i.Slot.CompanyId == i.JobApplication.Job.CompanyId && i.Slot.StartDateTime > DateTime.Now))
                    continue;

                var slot = iv.Slot;

                // string to = "your-test-email@gmail.com";   // TEMP: same address you use in Book
                // Send reminders to the actual applicant.
                string to = iv.JobApplication.JobSeeker.Email;
                if (string.IsNullOrWhiteSpace(to) || iv.JobApplication.JobSeeker.IsBlocked) continue;

                string where = slot.InterviewType == "Online"
                    // ? $"Meeting link: {slot.MeetingLink}"
                    // : $"Location: {slot.Location}";
                    // Encode meeting details for HTML email.
                    ? $"Meeting link: {WebUtility.HtmlEncode(slot.MeetingLink)}"
                    : $"Location: {WebUtility.HtmlEncode(slot.Location)}";

                string body =
                    "<p>This is a reminder about your upcoming interview.</p>" +
                    $"<p>Date: {slot.StartDateTime:dddd, dd MMM yyyy}<br/>" +
                    $"Time: {slot.StartDateTime:HH:mm} - {slot.EndDateTime:HH:mm}<br/>" +
                    $"Type: {slot.InterviewType}<br/>{where}</p>";

                try
                {
                    await email.SendAsync(to, "Interview Reminder", body);

                    // Mark as sent only after the email succeeded
                    iv.ReminderSent = true;
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    // Not marked as sent, so it will be tried again at the next check
                    logger.LogError(ex, "Could not send reminder for interview {Id}", iv.InterviewId);
                }
            }
        }
    }
}