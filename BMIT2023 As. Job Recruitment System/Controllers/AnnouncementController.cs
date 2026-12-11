using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// TODO [Module 1]: Verify that the team's login issues the Admin role claim.
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AnnouncementController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var announcements = db.Announcements
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.AnnouncementID)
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
        // [Required] also needs to reject input containing only spaces.
        if (string.IsNullOrWhiteSpace(vm.Title))
            ModelState.AddModelError(nameof(vm.Title), "Title is required.");

        if (string.IsNullOrWhiteSpace(vm.Content))
            ModelState.AddModelError(nameof(vm.Content), "Content is required.");

        if (!ModelState.IsValid)
            return View("Form", vm);

        db.Announcements.Add(new Announcement
        {
            Title = vm.Title.Trim(),
            Content = vm.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        db.SaveChanges();
        TempData["Info"] = "Announcement created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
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
    public IActionResult Edit(int id, AnnouncementVM vm)
    {
        var announcement = db.Announcements.Find(id);

        if (announcement == null || announcement.IsDeleted)
            return NotFound();

        // [Required] also needs to reject input containing only spaces.
        if (string.IsNullOrWhiteSpace(vm.Title))
            ModelState.AddModelError(nameof(vm.Title), "Title is required.");

        if (string.IsNullOrWhiteSpace(vm.Content))
            ModelState.AddModelError(nameof(vm.Content), "Content is required.");

        if (!ModelState.IsValid)
            return View("Form", vm);

        announcement.Title = vm.Title.Trim();
        announcement.Content = vm.Content.Trim();

        db.SaveChanges();
        TempData["Info"] = "Announcement updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var announcement = db.Announcements.Find(id);

        if (announcement == null || announcement.IsDeleted)
            return NotFound();

        announcement.IsDeleted = true;

        db.SaveChanges();
        TempData["Info"] = "Announcement removed from the list.";
        return RedirectToAction(nameof(Index));
    }
}