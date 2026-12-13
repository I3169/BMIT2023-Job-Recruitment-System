using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using X.PagedList.Extensions;
using BMIT2023_As._Job_Recruitment_System;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// TODO [Module 1]: Verify that the team's login issues the Admin role claim.
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AnnouncementController(DB db) : Controller
{
    // Add search, sorting, paging and reader count.
    [HttpGet]
    public IActionResult Index(string? search, string? status, string? sort, int page = 1)
    {
        const int pageSize = 10;
        search = search?.Trim() ?? "";
        status = status is "all" or "deleted" ? status : "published";
        sort = sort is "oldest" or "title-asc" or "title-desc" ? sort : "newest";

        var query = db.Announcements.AsNoTracking()
            .Where(a => a.Title.Contains(search) || a.Content.Contains(search));

        if (status == "published")
            query = query.Where(a => !a.IsDeleted);
        else if (status == "deleted")
            query = query.Where(a => a.IsDeleted);

        var sorted = sort switch
        {
            "oldest" => query.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id),
            "title-asc" => query.OrderBy(a => a.Title).ThenBy(a => a.Id),
            "title-desc" => query.OrderByDescending(a => a.Title).ThenBy(a => a.Id),
            _ => query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
        };

        page = Math.Clamp(page, 1, int.MaxValue / pageSize);

        var announcements = sorted.Select(a => new AnnouncementAdminVM
        {
            Id = a.Id,
            Title = a.Title,
            CreatedAt = a.CreatedAt,
            IsDeleted = a.IsDeleted,
            ReadCount = a.AnnouncementRead.Count()
        }).ToPagedList(page, pageSize);

        if (page > Math.Max(1, announcements.PageCount))
            return RedirectToAction(nameof(Index), new
            {
                search,
                status,
                sort,
                page = Math.Max(1, announcements.PageCount)
            });

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Sort = sort;

        if (Request.IsAjax())
            return PartialView("_AnnouncementList", announcements);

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

    // Restore a deleted announcement without changing its read records.
    [HttpPost]
    public IActionResult Restore(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var announcement = db.Announcements.Find(id);
        if (announcement == null || !announcement.IsDeleted)
            return NotFound();

        announcement.IsDeleted = false;
        db.SaveChanges();

        TempData["Info"] = "Announcement restored.";
        return RedirectToAction(nameof(Index), new { status = "all" });
    }
}
