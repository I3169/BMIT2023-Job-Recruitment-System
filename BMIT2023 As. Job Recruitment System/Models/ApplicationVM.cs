using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using X.PagedList;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class HistoryInfo
{
    public IPagedList<JobApplication>? Applications { get; set; }
    public HistoryFilter FilterInfo { get; set; } = new();
}

public class HistoryFilter
{
    [StringLength(100)]
    public string? JobTitle { get; set; }
    [StringLength(100)]
    public string? CompanyName { get; set; }
    [Remote(action: "CheckDate", controller: "Application", AdditionalFields = "After", ErrorMessage = "Before date can't be after After date.")]
    public DateOnly? Before { get; set; }
    public DateOnly? After { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public string? Dir { get; set; }
}

public class ApplicationInfo
{
    public Job? Job { get; set; }
    public ApplicantInfo ApplicantInfo { get; set; } = new();
}
public class ApplicantInfo
{
    // Personal
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }

    // Address
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }

    // Career
    [Remote("CheckYoE", "Application", AdditionalFields = "DateOfBirth", ErrorMessage = "YoE can't be more than your age.")]
    public int YearOfExperience { get; set; }
    public string HighestEducation { get; set; } = "";
    public double Salary { get; set; }
    public IFormFile? Resume { get; set; }
    public bool UseProfileResume { get; set; }
}