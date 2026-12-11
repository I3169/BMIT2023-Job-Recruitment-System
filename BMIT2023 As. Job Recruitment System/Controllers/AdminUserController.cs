using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminUserController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index(string? search, string? status, string? sort, int page = 1)
    {
        const int pageSize = 10;

        search = search?.Trim() ?? "";
        status = status is "active" or "blocked" ? status : "all";
        sort = sort is "id-desc" or "name-asc" or "name-desc"
            ? sort : "id-asc";

        var query = db.Users.AsNoTracking();

        if (search.Length > 0)
        {
            query = query.Where(u =>
                u.UserID.Contains(search) ||
                u.Name.Contains(search) ||
                u.Email.Contains(search));
        }

        if (status == "active")
            query = query.Where(u => !u.IsBlocked);
        else if (status == "blocked")
            query = query.Where(u => u.IsBlocked);

        var sorted = sort switch
        {
            "id-desc" => query.OrderByDescending(u => u.UserID),
            "name-asc" => query.OrderBy(u => u.Name).ThenBy(u => u.UserID),
            "name-desc" => query.OrderByDescending(u => u.Name).ThenBy(u => u.UserID),
            _ => query.OrderBy(u => u.UserID)
        };

        var total = query.Count();
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);

        var users = sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserVM
            {
                UserID = u.UserID,
                Name = u.Name,
                Email = u.Email,
                IsAdmin = u.Role == "Admin",
                IsBlocked = u.IsBlocked
            })
            .ToList();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Sort = sort;
        ViewBag.PageNumber = page;
        ViewBag.PageCount = pageCount;
        ViewBag.Total = total;

        if (string.Equals(Request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return PartialView("_UserList", users);
        }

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
            UserID = user.UserID,
            Name = user.Name,
            Email = user.Email,
            IsAdmin = user.Role == "Admin",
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

        if (user.Role == "Admin" || user.UserID == currentUserID)
            return BadRequest("This account cannot be blocked or unblocked.");

        user.IsBlocked = isBlocked.Value;
        db.SaveChanges();

        TempData["Info"] = user.IsBlocked ? "User blocked." : "User unblocked.";

        // TODO [Module 1]: Reject blocked users during login and cookie validation.
        return RedirectToAction(nameof(Detail), new { id = user.UserID });
    }
}
