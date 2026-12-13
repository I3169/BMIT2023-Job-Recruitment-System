using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

// View Models (Module 6 & 8) -------------------------------------------------

public class DashboardApplicantVM
{
    public string ApplicationID { get; set; }
    public string JobID { get; set; }
    public string? ScheduledInterviewId { get; set; }
    public string JobTitle { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string? Education { get; set; }
    public int YearOfExperience { get; set; }
    public DateTime ApplicationDate { get; set; }
    public string Status { get; set; }
    public string? Remarks { get; set; }
    public string? ResumeFile { get; set; }     // file name only (ApplicationDocument.FilePath)
    public string? Location { get; set; }       // JobSeeker.Location
    public decimal? PreferredSalary { get; set; } // JobApplication.ExpectedSalary
    public string? Phone { get; set; }          // User.Phone (for SMS)
    public List<string> SkillList { get; set; } = [];   // Tag names of the job seeker

    // Read-only helpers (not stored)
    public string Skills => string.Join(", ", SkillList);
    public int WaitingDays => Status == "Pending" ? Math.Max(0, (DateTime.Today - ApplicationDate.Date).Days) : 0;
    public bool IsWaiting => WaitingDays >= 5;
}


public class ApplicantEvaluateVM
{
    public string ApplicationID { get; set; }

    [Required]
    public string Status { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }
}


public class DashboardVacancyVM
{
    public string JobID { get; set; }
    public string Title { get; set; }
    public int Vacancies { get; set; }
    public int Total { get; set; }
    public int ViewCount { get; set; }
    public int Shortlisted { get; set; }
    public int Hired { get; set; }
    public int Rejected { get; set; }
}
