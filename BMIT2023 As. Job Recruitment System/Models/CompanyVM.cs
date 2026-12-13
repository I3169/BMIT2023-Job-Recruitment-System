using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class CompanyVM
{
    [Required, MaxLength(100)]
    public string CompanyName { get; set; } = "";
    [Phone, MaxLength(30)]
    public string? Phone { get; set; }
    [MaxLength(4000)]
    public string? Description { get; set; }
    [MaxLength(500)]
    public string? Website { get; set; }
    public string? IndustryId { get; set; }
}

public class CompanyDetailsVM
{
    public string Id { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string? Description { get; set; }
    public string? Website { get; set; }
    public string? Industry { get; set; }
    public bool IsPremium { get; set; }
    public List<CompanyJobVM> Jobs { get; set; } = [];
}

public class CompanyJobVM
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Location { get; set; } = "";
}
