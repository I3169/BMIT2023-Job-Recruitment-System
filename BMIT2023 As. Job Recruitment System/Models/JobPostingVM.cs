using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class JobPostingVM
{
    public string? Id { get; set; }
    [Required]
    public string Title { get; set; } = "";
    [Required]
    public string Description { get; set; } = "";
    [Required]
    public string Requirements { get; set; } = "";
    [Range(0, 1000000)]
    public decimal SalaryMin { get; set; }
    [Range(0, 1000000)]
    public decimal SalaryMax { get; set; }
    [Required]
    public string Location { get; set; } = "";
    [Range(-90.0, 90.0)]
    public double? Latitude { get; set; }
    [Range(-180.0, 180.0)]
    public double? Longitude { get; set; }
    [Range(1, 1000)]
    public int Vacancies { get; set; }
    [Required]
    public string JobType { get; set; } = "";
    [Required]
    public string IndustryId { get; set; } = "";
    [Required]
    public string CategoryId { get; set; } = "";
}
