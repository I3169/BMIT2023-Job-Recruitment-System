using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Employer")]
public class CompanyController(DB db) : Controller
{
    private string? Uid => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // public IActionResult Index() { return View(); }
    // Load the current company.
    public IActionResult Index()
    {
        var company = db.Companies.AsNoTracking().Include(c => c.Industry).FirstOrDefault(c => c.Id == Uid);
        if (company == null) return NotFound();
        ViewBag.IsPremium = db.Subscriptions.PremiumCompanyIds(DateTime.UtcNow).Contains(company.Id);
        return View(company);
    }

    private void LoadIndustries() => ViewBag.Industries = new SelectList(db.Industries.OrderBy(i => i.Name).ToList(), "Id", "Name");

    [HttpGet]
    public IActionResult Edit()
    {
        var c = db.Companies.Find(Uid);
        if (c == null) return NotFound();
        LoadIndustries();
        return View(new CompanyVM
        {
            CompanyName = c.CompanyName,
            Description = c.Description,
            Website = c.Website,
            IndustryId = c.IndustryId,
            Phone = c.Phone
        });
    }

    [HttpPost]
    public IActionResult Edit(CompanyVM vm)
    {
        var c = db.Companies.Find(Uid);
        if (c == null) return NotFound();
        if (!string.IsNullOrWhiteSpace(vm.IndustryId) && !db.Industries.Any(i => i.Id == vm.IndustryId))
            ModelState.AddModelError(nameof(vm.IndustryId), "Select an existing industry.");
        if (!string.IsNullOrWhiteSpace(vm.Website) && !IsWebUrl(vm.Website))
            ModelState.AddModelError(nameof(vm.Website), "Enter a valid HTTP or HTTPS website.");
        if (!ModelState.IsValid) { LoadIndustries(); return View(vm); }
        c.CompanyName = vm.CompanyName.Trim(); c.Phone = vm.Phone?.Trim();
        c.Description = vm.Description?.Trim(); c.Website = vm.Website?.Trim();
        c.IndustryId = string.IsNullOrWhiteSpace(vm.IndustryId) ? null : vm.IndustryId;
        db.SaveChanges();
        TempData["Info"] = "Company profile updated.";
        return RedirectToAction(nameof(Index));
    }

    private static bool IsWebUrl(string? value) => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host);

    [AllowAnonymous]
    public IActionResult Details(string id)
    {
        var c = db.Companies.AsNoTracking().Include(c => c.Industry).FirstOrDefault(c => c.Id == id && !c.IsBlocked);
        if (c == null) return NotFound();
        var now = DateTime.UtcNow;
        return View(new CompanyDetailsVM
        {
            Id = c.Id,
            CompanyName = c.CompanyName,
            Description = c.Description,
            Website = IsWebUrl(c.Website) ? c.Website : null,
            Industry = c.Industry?.Name,
            IsPremium = db.Subscriptions.PremiumCompanyIds(now).Contains(c.Id),
            Jobs = db.AvailableJobs(DateTime.Now, now).Where(j => j.CompanyId == c.Id)
                .OrderByDescending(j => j.PostedDate).Select(j => new CompanyJobVM
                { Id = j.Id, Title = j.Title, Location = j.Location }).ToList()
        });
    }
}
