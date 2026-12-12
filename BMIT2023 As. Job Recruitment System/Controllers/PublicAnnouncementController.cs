
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[ResponseCache(Duration = 0,
    Location = ResponseCacheLocation.None, NoStore = true)]
public class PublicAnnouncementController(DB db) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult List()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var announcements = db.Announcements
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Select(a => new AnnouncementListVM
            {
                Announcement = a,

                IsRead = a.AnnouncementRead.Any(r =>
                    r.UserID == userId)
            })
            .AsNoTracking()
            .ToList();

        return View("~/Views/Announcement/List.cshtml",
            announcements);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Detail(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var announcement = db.Announcements
            .AsNoTracking()
            .FirstOrDefault(a =>
                a.Id == id &&
                !a.IsDeleted);

        if (announcement == null)
            return NotFound();

        return View("~/Views/Announcement/Detail.cshtml",
            announcement);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkRead(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest();

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var user = db.Users.Find(userId);

        if (user == null || user.IsBlocked)
            return Forbid();

        var announcement = db.Announcements
            .FirstOrDefault(a =>
                a.Id == id &&
                !a.IsDeleted);

        if (announcement == null)
            return NotFound();

        var read = db.AnnouncementRead.Find(userId, id);

        if (read == null)
        {
            var record = new AnnouncementRead
            {
                UserID = userId,
                AnnouncementID = id,
                ReadAtUtc = DateTime.UtcNow
            };

            db.AnnouncementRead.Add(record);

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      sql.Number is 2601 or 2627)
            {
                db.Entry(record).State = EntityState.Detached;

                // Another request may have saved the same record.
                if (!db.AnnouncementRead.Any(r =>
                    r.UserID == userId &&
                    r.AnnouncementID == id))
                    throw;
            }
        }

        bool hasUnread = db.Announcements.Any(a =>
            !a.IsDeleted &&
            !a.AnnouncementRead.Any(r =>
                r.UserID == userId));

        return Json(new { hasUnread });
    }
}
