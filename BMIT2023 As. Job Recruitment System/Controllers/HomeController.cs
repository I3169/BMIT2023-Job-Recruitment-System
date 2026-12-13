using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class HomeController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var latest = db.Announcements
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .Take(3)
            .ToList();

        // Use the same availability rules as Find Jobs.
        var now = DateTime.Now;
        var utcNow = DateTime.UtcNow;
        var jobs = db.AvailableJobs(now, utcNow);
        var premiumIds = db.Subscriptions.PremiumCompanyIds(utcNow);

        var m = new HomeVM
        {
            Announcements = latest,
            Industries = db.Industries.OrderBy(i => i.Name).ToList(),
            Locations = jobs.Select(j => j.Location).Distinct().OrderBy(x => x).ToList(),
            Jobs = jobs.OrderByDescending(j => j.PostedDate).ThenBy(j => j.Id)
                .Take(6)
                .Select(j => new HomeJobVM
                {
                    Id = j.Id,
                    Title = j.Title,
                    CompanyName = j.Company.CompanyName,
                    Location = j.Location,
                    JobType = j.JobType,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    IsPremium = premiumIds.Contains(j.CompanyId),
                }).ToList(),
        };

        return View(m);
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return StatusCode(403, "You do not have access to this page.");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
