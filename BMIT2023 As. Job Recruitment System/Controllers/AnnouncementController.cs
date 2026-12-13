using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// TODO [Module 1]: Verify that the team's login issues the Admin role claim.
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AnnouncementController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var announcements = db.Announcements.AsNoTracking()
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .ToList();

        return View(announcements);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new AnnouncementVM());
    }

    [HttpPost]
    public IActionResult Create(AnnouncementVM vm)
    {
        if (!ModelState.IsValid)
            return View("Form", vm);

        db.Announcements.Add(new Announcement
        {
            // A 20-character random string fits Announcement.Id.
            Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(10)),
            Title = vm.Title.Trim(),
            Content = vm.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        db.SaveChanges();
        TempData["Info"] = "Announcement created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var announcement = db.Announcements.Find(id);

        if (announcement == null || announcement.IsDeleted)
            return NotFound();

        return View("Form", new AnnouncementVM
        {
            Title = announcement.Title,
            Content = announcement.Content
        });
    }

    [HttpPost]
    public IActionResult Edit(string id, AnnouncementVM vm)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var announcement = db.Announcements.Find(id);

        if (announcement == null || announcement.IsDeleted)
            return NotFound();

        if (!ModelState.IsValid)
            return View("Form", vm);

        announcement.Title = vm.Title.Trim();
        announcement.Content = vm.Content.Trim();

        db.SaveChanges();
        TempData["Info"] = "Announcement updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var announcement = db.Announcements.Find(id);

        if (announcement == null || announcement.IsDeleted)
            return NotFound();

        announcement.IsDeleted = true;

        db.SaveChanges();
        TempData["Info"] = "Announcement removed from the list.";
        return RedirectToAction(nameof(Index));
    }
}