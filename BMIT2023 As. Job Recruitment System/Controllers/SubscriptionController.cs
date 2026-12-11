using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class SubscriptionController(DB db) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Plans()
    {
        var plans = db.SubscriptionPlans.AsNoTracking()
            .Where(p => p.PlanID == "P01" || p.PlanID == "P02")
            .OrderBy(p => p.PlanID)
            .ToList();
        return View(plans);
    }

    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult Checkout(string? id)
    {
        if (id is not ("P01" or "P02"))
            return NotFound();

        var plan = db.SubscriptionPlans.Find(id);
        if (plan == null || plan.Price <= 0 || plan.DurationMonths != 1)
            return NotFound();

        var company = GetCompany();
        if (company == null)
            return View("CompanyRequired", plan.PlanID);

        // A new purchase is allowed only after the previous term expires.
        // This also respects any paid, scheduled terms created before Step 2.
        var hasSubscription = db.EmployerSubscriptions.AsNoTracking()
            .Any(s => s.CompanyID == company.CompanyID &&
                      s.EndAtUtc > DateTime.UtcNow);
        if (hasSubscription)
        {
            TempData["Info"] = "You already have a subscription. You can purchase another plan after it expires.";
            return RedirectToAction(nameof(MySubscription));
        }

        return View("Checkout", new SubscriptionCheckoutVM
        {
            PlanID = plan.PlanID,
            PlanName = plan.PlanName,
            Price = plan.Price,
            DurationMonths = plan.DurationMonths,
            JobPostingLimit = plan.JobPostingLimit,
            CompanyName = company.CompanyName
        });
    }

    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult MySubscription()
    {
        var company = GetCompany();
        if (company == null)
            return Forbid();

        var now = DateTime.UtcNow;
        var terms = db.EmployerSubscriptions.AsNoTracking()
            .Include(s => s.Payment)
            .Where(s => s.CompanyID == company.CompanyID && s.EndAtUtc > now)
            .OrderBy(s => s.StartAtUtc)
            .ToList();

        var current = terms.LastOrDefault(s => s.StartAtUtc <= now);
        var scheduled = terms.FirstOrDefault(s => s.StartAtUtc > now);

        var vm = new SubscriptionStatusVM
        {
            Current = current,
            Scheduled = scheduled
        };

        if (current != null)
        {
            var remaining = current.EndAtUtc - now;
            if (remaining > TimeSpan.Zero && remaining <= TimeSpan.FromDays(7))
                vm.DaysUntilExpiry = (int)Math.Ceiling(remaining.TotalDays);
        }
        else
        {
            // An expired term is different from an employer who never subscribed.
            vm.LastExpiredAtUtc = db.EmployerSubscriptions.AsNoTracking()
                .Where(s => s.CompanyID == company.CompanyID && s.EndAtUtc <= now)
                .OrderByDescending(s => s.EndAtUtc)
                .Select(s => (DateTime?)s.EndAtUtc)
                .FirstOrDefault();
        }

        return View(vm);
    }

    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult SubscriptionHistory()
    {
        var company = GetCompany();
        if (company == null)
            return Forbid();

        var terms = db.EmployerSubscriptions.AsNoTracking()
            .Include(s => s.Payment)
            .Where(s => s.CompanyID == company.CompanyID)
            .OrderByDescending(s => s.StartAtUtc)
            .ToList();

        ViewBag.NowUtc = DateTime.UtcNow;
        return View(terms);
    }

    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult PaymentHistory()
    {
        var company = GetCompany();
        if (company == null)
            return Forbid();

        var payments = db.PaymentTransactions.AsNoTracking()
            .Where(p => p.CompanyID == company.CompanyID)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToList();
        return View(payments);
    }

    // A company lookup is needed in one place, not repeated in every action.
    private Company? GetCompany()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        return db.Companies.AsNoTracking()
            .FirstOrDefault(c => c.OwnerUserID == userId);
    }
}
