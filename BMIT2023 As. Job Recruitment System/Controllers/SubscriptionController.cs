
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class SubscriptionController(DB db) : Controller
{
    // GET: Subscription/Plans
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Plans()
    {
        var plans = db.SubscriptionPlans.AsNoTracking()
            .Where(p => p.Id == "Normal" || p.Id == "Premium")
            .OrderBy(p => p.Id)
            .ToList();

        return View(plans);
    }

    // GET: Subscription/Checkout
    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult Checkout(string? id)
    {
        if (id is not ("Normal" or "Premium"))
            return NotFound();

        var plan = db.SubscriptionPlans.Find(id);

        if (plan == null || plan.Price < 2m || plan.Price > 99999.99m ||
            decimal.Round(plan.Price, 2) != plan.Price ||
            plan.DurationMonths != 1 || plan.JobPostingLimit <= 0)
            return NotFound();

        var company = GetCompany();

        if (company == null)
            return Forbid();

        // Resolve existing payment before purchasing again.
        var unresolved = db.PaymentTransactions.AsNoTracking()
            .Where(p => p.CompanyID == company.Id &&
                (p.Status == "Pending" ||
                (p.Status == "Paid" &&
                 p.FulfilledAtUtc == null)))
            .OrderBy(p => p.CreatedAtUtc)
            .FirstOrDefault();

        if (unresolved != null)
        {
            TempData["Info"] =
                "Please resolve your existing payment before purchasing another plan.";

            return RedirectToAction("Result", "Payment",
                new { id = unresolved.PaymentID });
        }

        var now = DateTime.UtcNow;

        // Allow only one scheduled subscription.
        bool hasScheduled = db.Subscriptions.Any(s =>
            s.Payment.CompanyID == company.Id &&
            s.StartAtUtc > now);

        if (hasScheduled)
        {
            TempData["Info"] =
                "You have already purchased your next subscription.";

            return RedirectToAction(nameof(MySubscription));
        }

        var vm = new SubscriptionCheckoutVM
        {
            PlanID = plan.Id,
            PlanName = plan.Name,
            Price = plan.Price,
            DurationMonths = plan.DurationMonths,
            JobPostingLimit = plan.JobPostingLimit,
            CompanyName = company.CompanyName
        };

        return View(vm);
    }

    // GET: Subscription/MySubscription
    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult MySubscription()
    {
        var company = GetCompany();

        if (company == null)
            return Forbid();

        var now = DateTime.UtcNow;

        var terms = db.Subscriptions.AsNoTracking()
            .Include(s => s.Payment)
            .ThenInclude(p => p.Plan)
            .ValidTerms()
            .Where(s => s.Payment.CompanyID == company.Id && s.EndAtUtc > now)
            .OrderBy(s => s.StartAtUtc)
            .ToList();

        var current = terms.FirstOrDefault(s =>
            s.StartAtUtc <= now);

        var scheduled = terms.FirstOrDefault(s =>
            s.StartAtUtc > now);

        var vm = new SubscriptionStatusVM
        {
            Current = current,
            Scheduled = scheduled,
            ActivePostings = db.ActivePostingCount(company.Id, DateTime.Now)
        };

        if (current != null)
        {
            var remaining = current.EndAtUtc - now;

            // Add remaining days for the whole subscription term.
            vm.DaysUntilExpiry = (int)Math.Ceiling(remaining.TotalDays);
        }
        else
        {
            vm.LastExpiredAtUtc = db.Subscriptions
                .Where(s =>
                    s.Payment.CompanyID == company.Id &&
                    s.EndAtUtc <= now)
                .OrderByDescending(s => s.EndAtUtc)
                .Select(s => (DateTime?)s.EndAtUtc)
                .FirstOrDefault();
        }

        return View(vm);
    }

    // GET: Subscription/SubscriptionHistory
    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult SubscriptionHistory()
    {
        var company = GetCompany();

        if (company == null)
            return Forbid();

        var terms = db.Subscriptions.AsNoTracking()
            .Include(s => s.Payment)
            .ThenInclude(p => p.Plan)
            .Where(s =>
                s.Payment.CompanyID == company.Id)
            .OrderByDescending(s => s.StartAtUtc)
            .ToList();

        ViewBag.NowUtc = DateTime.UtcNow;

        return View(terms);
    }

    // GET: Subscription/PaymentHistory
    [Authorize(Roles = "Employer")]
    [HttpGet]
    public IActionResult PaymentHistory()
    {
        var company = GetCompany();

        if (company == null)
            return Forbid();

        var payments = db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Plan)
            .Where(p => p.CompanyID == company.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToList();

        return View(payments);
    }

    // The Company is the authenticated Employer account.
    private Company? GetCompany()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return null;

        return db.Companies.AsNoTracking()
            .FirstOrDefault(c => c.Id == userId && !c.IsBlocked);
    }
}
