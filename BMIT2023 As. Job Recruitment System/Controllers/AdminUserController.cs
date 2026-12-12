using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BMIT2023_As._Job_Recruitment_System;
using X.PagedList.Extensions;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminUserController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index(string? search, string? status,
        string? role, string? sort, int page = 1)
    {
        const int pageSize = 10;

        search = search?.Trim() ?? "";
        status = status is "active" or "blocked" ? status : "all";
        role = role is "Admin" or "Employer" or "JobSeeker" ? role : "all";
        sort = sort is "id-desc" or "name-asc" or "name-desc"
            ? sort : "id-asc";

        var query = db.Users.Where(u =>
            u.Id.Contains(search) ||
            u.Username.Contains(search) ||
            u.Email.Contains(search));

        if (status == "active")
            query = query.Where(u => !u.IsBlocked);
        else if (status == "blocked")
            query = query.Where(u => u.IsBlocked);

        if (role == "Admin")
            query = query.Where(u => u is Admin);
        else if (role == "Employer")
            query = query.Where(u => u is Company);
        else if (role == "JobSeeker")
            query = query.Where(u => u is JobSeeker);

        var sorted = sort switch
        {
            "id-desc" => query.OrderByDescending(u => u.Id),
            "name-asc" => query.OrderBy(u => u.Username).ThenBy(u => u.Id),
            "name-desc" => query.OrderByDescending(u => u.Username).ThenBy(u => u.Id),
            _ => query.OrderBy(u => u.Id)
        };

        // Keep page within a safe range for the pagination offset.
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);

        var users = sorted.Select(u => new AdminUserVM
        {
            UserID = u.Id,
            Name = u.Username,
            Email = u.Email,
            Role = u is Admin ? "Admin" :
                   u is Company ? "Employer" :
                   u is JobSeeker ? "JobSeeker" : "User",
            IsBlocked = u.IsBlocked
        }).ToPagedList(page, pageSize);

        if (page > Math.Max(1, users.PageCount))
            return RedirectToAction(nameof(Index), new
            {
                search,
                status,
                role,
                sort,
                page = Math.Max(1, users.PageCount)
            });

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Role = role;
        ViewBag.Sort = sort;

        if (Request.IsAjax())
            return PartialView("_UserList", users);

        return View(users);
    }

    [HttpGet]
    public IActionResult Detail(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = db.Users.Find(id);
        if (user == null)
            return NotFound();

        var vm = new AdminUserVM
        {
            UserID = user.Id,
            Name = user.Username,
            Email = user.Email,
            Role = user.Role,
            IsBlocked = user.IsBlocked
        };

        return View(vm);
    }

    [HttpPost]
    public IActionResult SetBlocked(string? id, bool? isBlocked)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        if (!ModelState.IsValid || !isBlocked.HasValue)
            return BadRequest();

        var user = db.Users.Find(id);
        if (user == null)
            return NotFound();

        var currentUserID = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (user is Admin || user.Id == currentUserID)
            return BadRequest("This account cannot be blocked or unblocked.");

        user.IsBlocked = isBlocked.Value;
        db.SaveChanges();

        TempData["Info"] = user.IsBlocked ? "User blocked." : "User unblocked.";

        return RedirectToAction(nameof(Detail), new { id = user.Id });
    }
}
