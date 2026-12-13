using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

#nullable disable warnings

// View Models (Module 6 & 8) -------------------------------------------------

public class JobSearchVM
{
    public string ID { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string CompanyName { get; set; }
    public string CompanyId { get; set; }
    public bool IsPremium { get; set; }
    public string? Industry { get; set; }
    public string Location { get; set; }
    public string JobType { get; set; }
    public decimal SalaryMin { get; set; }
    public decimal SalaryMax { get; set; }
    public DateTime PostedDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int Vacancies { get; set; }
    public int ViewCount { get; set; }
    public int ApplyCount { get; set; }         // number of JobApplication rows (Trending: Most Applied)
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Ignore unset legacy coordinates and invalid pairs.
    public bool HasCoordinates => Latitude is >= -90 and <= 90 &&
        Longitude is >= -180 and <= 180 && (Latitude != 0 || Longitude != 0);

    public List<string> Tags { get; set; } = [];
    public double? DistanceKm { get; set; }         // Nearest jobs
    public DateTime? ActionTime { get; set; }       // viewed / saved date and time

    // Read-only helpers (not stored)
    // public string Category => string.Join(", ", Tags);
    // Categories and tags are separate.
    public string Category { get; set; } = "";
    public int PostedDaysAgo => Math.Max(0, (DateTime.Today - PostedDate.Date).Days);
    public int ClosingInDays => (ExpiryDate.Date - DateTime.Today).Days;
    public bool IsNew => PostedDaysAgo <= 3;
}
