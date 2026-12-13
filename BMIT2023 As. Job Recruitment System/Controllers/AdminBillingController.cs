using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using BMIT2023_As._Job_Recruitment_System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminBillingController(DB db, PaymentService payments) : Controller
{
    // Plans
    // Only Normal and Premium are available for new subscriptions.
    public IActionResult Plans()
    {
        var plans = db.SubscriptionPlans.AsNoTracking()
            .Where(p => p.Id == "Normal" || p.Id == "Premium")
            .OrderBy(p => p.Id)
            .ToList();

        return View(plans);
    }

    // Display price editing form
    [HttpGet]
    public IActionResult EditPlan(string? id)
    {
        if (id is not ("Normal" or "Premium"))
            return NotFound();

        var plan = db.SubscriptionPlans.Find(id);

        if (plan == null)
            return NotFound();

        ViewBag.Plan = plan;

        return View(new SubscriptionPlanVM
        {
            Price = plan.Price
        });
    }

    // Update plan price
    [HttpPost]
    public IActionResult EditPlan(string? id, SubscriptionPlanVM vm)
    {
        if (id is not ("Normal" or "Premium"))
            return NotFound();

        var plan = db.SubscriptionPlans.Find(id);

        if (plan == null)
            return NotFound();

        if (vm.Price.HasValue &&
            decimal.Round(vm.Price.Value, 2) != vm.Price.Value)
        {
            ModelState.AddModelError(
                nameof(vm.Price),
                "Price must have at most two decimal places.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Plan = plan;
            return View(vm);
        }

        plan.Price = vm.Price!.Value;
        db.SaveChanges();

        TempData["Info"] = "Subscription price updated.";

        return RedirectToAction(nameof(Plans));
    }

    // Payments
    // Add payment search, filter, sort and paging.
    [HttpGet]
    public IActionResult Payments(string? search, string? plan, string? status,
        string? sort, int page = 1)
    {
        const int pageSize = 10;
        search = search?.Trim() ?? "";
        plan = plan is "Normal" or "Premium" ? plan : "all";
        status = status is "pending" or "paid" or "expired" or "review" ? status : "all";
        sort = sort == "oldest" ? sort : "newest";
        var now = DateTime.UtcNow;
        var cutoff = now.AddHours(-20);
        var query = db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Company).Include(p => p.Plan)
            .Include(p => p.Subscription)
            .Where(p => p.Company.CompanyName.Contains(search) ||
                p.CompanyID.Contains(search) || p.PaymentID.ToString().Contains(search));

        if (plan != "all")
            query = query.Where(p => p.PlanID == plan);
        if (status == "pending")
            query = query.Where(p => p.Status == "Pending" &&
                (p.StripeSessionID != null || p.CreatedAtUtc > cutoff));
        else if (status == "paid")
            query = query.Where(p => p.Status == "Paid" && p.FulfilledAtUtc != null);
        else if (status == "expired")
            query = query.Where(p => p.Status == "Expired");
        else if (status == "review")
            query = query.Where(p => (p.Status == "Paid" && p.FulfilledAtUtc == null) ||
                (p.Status == "Pending" && p.StripeSessionID == null && p.CreatedAtUtc <= cutoff));

        var sorted = sort == "oldest"
            ? query.OrderBy(p => p.CreatedAtUtc).ThenBy(p => p.PaymentID)
            : query.OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.PaymentID);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        var rows = sorted.ToPagedList(page, pageSize);
        if (page > Math.Max(1, rows.PageCount))
            return RedirectToAction(nameof(Payments), new
            {
                search,
                plan,
                status,
                sort,
                page = Math.Max(1, rows.PageCount)
            });

        ViewBag.Search = search;
        ViewBag.Plan = plan;
        ViewBag.Status = status;
        ViewBag.Sort = sort;
        ViewBag.NowUtc = now;
        if (Request.IsAjax())
            return PartialView("_PaymentList", rows);
        return View(rows);
    }

    [HttpGet]
    public IActionResult PaymentDetail(Guid id)
    {
        var row = db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Company).Include(p => p.Plan)
            .Include(p => p.Subscription)
            .FirstOrDefault(p => p.PaymentID == id);
        if (row == null) return NotFound();

        return View(row);
    }

    [HttpGet]
    public IActionResult Receipt(Guid id)
    {
        var payment = db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Company).Include(p => p.Plan).Include(p => p.Subscription)
            .FirstOrDefault(p => p.PaymentID == id && p.Status == "Paid");
        if (payment == null) return NotFound();
        return View("~/Views/Payment/Receipt.cshtml", payment);
    }

    [HttpPost]
    public async Task<IActionResult> Recheck(Guid id)
    {
        if (!await db.PaymentTransactions.AnyAsync(p => p.PaymentID == id))
            return NotFound();
        TempData["Info"] = await payments.VerifyAsync(id);
        return RedirectToAction(nameof(PaymentDetail), new { id });
    }

    // Subscriptions
    // Add subscription search, filter, sort and paging.
    [HttpGet]
    public IActionResult Subscriptions(string? search, string? plan, string? status,
        string? sort, int page = 1)
    {
        const int pageSize = 10;
        search = search?.Trim() ?? "";
        plan = plan is "Normal" or "Premium" ? plan : "all";
        status = status is "active" or "scheduled" or "expired" or "unavailable" ? status : "all";
        sort = sort == "oldest" ? sort : "newest";
        var now = DateTime.UtcNow;

        var query = db.Subscriptions.AsNoTracking()
            .Include(s => s.Payment).ThenInclude(p => p.Company)
            .Include(s => s.Payment).ThenInclude(p => p.Plan)
            .Where(s => s.Payment.Company.CompanyName.Contains(search) ||
                s.Payment.CompanyID.Contains(search) || s.Id.Contains(search));

        if (plan != "all")
            query = query.Where(s => s.Payment.PlanID == plan);
        if (status == "active")
            query = query.ValidTerms().Where(s => s.StartAtUtc <= now && s.EndAtUtc > now);
        else if (status == "scheduled")
            query = query.ValidTerms().Where(s => s.StartAtUtc > now);
        else if (status == "expired")
            query = query.Where(s => s.EndAtUtc <= now);
        else if (status == "unavailable")
            query = query.Where(s => s.EndAtUtc > now &&
                (s.Payment.Company.IsBlocked || s.Payment.Status != "Paid" ||
                 s.Payment.FulfilledAtUtc == null || s.Payment.Plan.JobPostingLimit <= 0 ||
                 (s.Payment.PlanID != "Normal" && s.Payment.PlanID != "Premium")));

        var sorted = sort == "oldest"
            ? query.OrderBy(s => s.StartAtUtc).ThenBy(s => s.Id)
            : query.OrderByDescending(s => s.StartAtUtc).ThenBy(s => s.Id);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        var rows = sorted.ToPagedList(page, pageSize);
        if (page > Math.Max(1, rows.PageCount))
            return RedirectToAction(nameof(Subscriptions), new
            {
                search,
                plan,
                status,
                sort,
                page = Math.Max(1, rows.PageCount)
            });

        ViewBag.Search = search;
        ViewBag.Plan = plan;
        ViewBag.Status = status;
        ViewBag.Sort = sort;
        ViewBag.NowUtc = now;
        if (Request.IsAjax())
            return PartialView("_SubscriptionList", rows);
        return View(rows);
    }

    [HttpGet]
    public IActionResult SubscriptionDetail(string id)
    {
        var row = db.Subscriptions.AsNoTracking()
            .Include(s => s.Payment).ThenInclude(p => p.Company)
            .Include(s => s.Payment).ThenInclude(p => p.Plan)
            .FirstOrDefault(s => s.Id == id);
        if (row == null) return NotFound();
        ViewBag.ActivePostings = db.ActivePostingCount(row.Payment.CompanyID, DateTime.Now);
        return View(row);
    }
}
