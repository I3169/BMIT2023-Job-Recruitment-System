using System.Diagnostics;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 8 (additional feature): SMS notification on applicant status change.
// Standalone - needs only a phone number, name, job title and status.
public class ApplicantSmsNotifier
{
    public string BuildMessage(string name, string jobTitle, string status)
    {
        return status switch
        {
            "Shortlisted" => $"Hi {name}, you have been shortlisted for {jobTitle}.",
            "Interview"   => $"Hi {name}, you are invited to an interview for {jobTitle}.",
            "Hired"       => $"Congratulations {name}! You are hired for {jobTitle}.",
            "Rejected"    => $"Hi {name}, thank you for applying for {jobTitle}. You were not selected.",
            _             => $"Hi {name}, your application for {jobTitle} is now {status}.",
        };
    }

    public void Send(string? phone, string message)
    {
        if (string.IsNullOrWhiteSpace(phone)) return;

        // Placeholder: only logs. TODO: call the SMS gateway API (e.g. Twilio / local provider) here.
        Debug.WriteLine($"[SMS to {phone}] {message}");
    }
}
