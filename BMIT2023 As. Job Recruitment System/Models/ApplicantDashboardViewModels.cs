using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

// View Models (Module 6 & 8) -------------------------------------------------

public class DashboardApplicantVM
{
    public int ApplicationID { get; set; }
    public int JobID { get; set; }
    public string JobTitle { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Education { get; set; }
    public int YearOfExperience { get; set; }
    public DateTime ApplicationDate { get; set; }
    public string Status { get; set; }
    public string? Remarks { get; set; }
    public string? ResumeFile { get; set; }     // file name only (ApplicationDocument.FilePath)
    public string? Location { get; set; }       // JobSeekerProfile.Location
    public decimal? PreferredSalary { get; set; } // JobSeekerProfile.PreferredSalary
    public string? Skills { get; set; }         // JobSeekerTag names, comma separated
    public string? Phone { get; set; }          // User.Phone (for SMS)
}


public class ApplicantEvaluateVM
{
    public int ApplicationID { get; set; }

    [Required]
    public string Status { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }
}


public class DashboardVacancyVM
{
    public int JobID { get; set; }
    public string Title { get; set; }
    public int Vacancies { get; set; }
    public int Total { get; set; }
    public int Shortlisted { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
}
