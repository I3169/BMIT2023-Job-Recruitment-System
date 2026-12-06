using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

// View Models (Module 6 & 8) -------------------------------------------------

public class JobSearchVM
{
    public int ID { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string CompanyName { get; set; }
    public string Industry { get; set; }
    public string Category { get; set; }
    public string Location { get; set; }
    public string JobType { get; set; }
    public decimal SalaryMin { get; set; }
    public decimal SalaryMax { get; set; }
    public DateTime PostedDate { get; set; }
    public int Vacancies { get; set; }
    public int ViewCount { get; set; }
    public int ApplyCount { get; set; }     // number of JobApplication rows (Trending: Most Applied)
}

