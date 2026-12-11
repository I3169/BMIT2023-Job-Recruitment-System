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
            .ThenByDescending(a => a.AnnouncementID)
            .Take(3)
            .ToList();

        return View(latest);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
