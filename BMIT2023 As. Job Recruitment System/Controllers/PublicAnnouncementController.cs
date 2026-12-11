using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class PublicAnnouncementController(DB db) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult List()
    {
        var announcements = db.Announcements
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.AnnouncementID)
            .ToList();

        // The acknowledgement is performed by an authenticated POST from the page.
        // Hide the unread indicator on the list itself while that POST is sent.
        ViewData["AnnouncementListOpened"] = true;
        return View("~/Views/Announcement/List.cshtml", announcements);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkSeen()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var user = db.Users.Find(userId);
        if (user == null)
            return NotFound();

        user.LastSeenAnnouncementAt = DateTime.UtcNow;
        db.SaveChanges();
        return Ok();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Detail(int id)
    {
        var announcement = db.Announcements.FirstOrDefault(a =>
            a.AnnouncementID == id && !a.IsDeleted);
        if (announcement == null)
            return NotFound();

        return View("~/Views/Announcement/Detail.cshtml", announcement);
    }
}
