#if DEBUG
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// TESTING ONLY.
// Test host: https://localhost:7164/TestLogin

[AllowAnonymous]
[AutoValidateAntiforgeryToken]
public class TestLoginController(DB db, IWebHostEnvironment environment) : Controller
{
    private bool CanUseTestLogin() =>
        environment.IsDevelopment() &&
        HttpContext.Connection.RemoteIpAddress is { } remote &&
        IPAddress.IsLoopback(remote);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!CanUseTestLogin()) return NotFound();

        var users = await db.Users.AsNoTracking()
            .Where(u => u.Role == "Admin" || u.Role == "Employer" ||
                        u.Role == "JobSeeker")
            .OrderBy(u => u.Role).ThenBy(u => u.UserID)
            .ToListAsync();

        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? userId)
    {
        if (!CanUseTestLogin()) return NotFound();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserID == userId);

        if (user == null)
        {
            TempData["Info"] = "Test user not found. Add the sample Users first.";
            return RedirectToAction(nameof(Index));
        }
        if (user.IsBlocked)
        {
            TempData["Info"] = "This user is blocked and cannot sign in.";
            return RedirectToAction(nameof(Index));
        }
        if (user.Role is not ("Admin" or "Employer" or "JobSeeker"))
        {
            TempData["Info"] = "This role is not supported by the test login.";
            return RedirectToAction(nameof(Index));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserID),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        var identity = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });

        TempData["Info"] = $"LOCAL TEST login: {user.UserID} ({user.Role}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (!CanUseTestLogin()) return NotFound();

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Info"] = "Test account signed out.";
        return RedirectToAction(nameof(Index));
    }
}
#endif
