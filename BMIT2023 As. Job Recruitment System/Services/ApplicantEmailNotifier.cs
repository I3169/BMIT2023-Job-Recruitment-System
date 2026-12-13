using System.Diagnostics;
using System.Net.Mail;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 8 (additional feature): email notification on applicant status change.
// Uses the shared Helper.SendEmailAsync (Smtp settings), same as ApplicationController / WMS-08.
public class ApplicantEmailNotifier(Helper hp)
{
    public string BuildMessage(string name, string jobTitle, string company, string location, string status)
    {
        return status switch
        {
            "Shortlisted" => $"Hi {name}, you have been shortlisted for {jobTitle}.",
            "Hired" => $"Congratulations! You were hired for the role {jobTitle} at {company} located in {location}. Please contact the employer for the next steps.",
            "Rejected" => $"We regret to inform you that you have been rejected from {company} for the role of {jobTitle}. Thank you for your interest.",
            _ => $"Hi {name}, your application for {jobTitle} is now {status}.",
        };
    }

    public void Send(string? email, string subject, string message)
    {
        if (string.IsNullOrWhiteSpace(email)) return;

        try
        {
            using var mail = new MailMessage();
            mail.To.Add(new MailAddress(email));
            mail.Subject = subject;
            mail.Body = message;

            hp.SendEmailAsync(mail).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            // The status is already saved, so an email problem must not break the page
            Debug.WriteLine($"[Email to {email}] failed: {ex.Message}");
        }
    }
}
