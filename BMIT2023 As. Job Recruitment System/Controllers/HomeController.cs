using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class HomeController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        // Add no tracking for the read-only list.
        var latest = db.Announcements
            .AsNoTracking()
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(3)
            .ToList();

        return View(latest);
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
