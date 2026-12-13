using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BMIT2023_As._Job_Recruitment_System;
using X.PagedList.Extensions;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminController(DB db) : Controller
{
    // Dashboard
    [HttpGet]
    public IActionResult Index()
    {
        var now = DateTime.UtcNow;

        // Group payments by Malaysian calendar month.
        var localNow = now.AddHours(8);
        var firstMonth = new DateTime(localNow.Year, localNow.Month, 1).AddMonths(-5);

        var nextMonth = firstMonth.AddMonths(6);
        var firstUtc = firstMonth.AddHours(-8);
        var nextUtc = nextMonth.AddHours(-8);

        // Paid development records (including optional local fixtures).
        var paid = db.PaymentTransactions
            .Where(p => p.Status == "Paid");

        // Monthly payment statistics
        var monthlyTotals = paid
            .Where(p => p.PaidAtUtc >= firstUtc &&
                        p.PaidAtUtc < nextUtc)
            .GroupBy(p => new
            {
                Year = p.PaidAtUtc!.Value.AddHours(8).Year,
                Month = p.PaidAtUtc!.Value.AddHours(8).Month
            })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Amount = g.Sum(p => p.Amount)
            })
            .ToList();

        // Active subscription statistics
        var activeCounts = db.Subscriptions
            .EntitledSubscriptions(now)
            .GroupBy(s => s.Payment.PlanID)
            .Select(g => new
            {
                PlanID = g.Key,
                Count = g.Count()
            })
            .ToList();

        var vm = new AdminDashboardVM
        {
            UserCount = db.Users.Count(),

            CompanyCount = db.Companies.Count(),
            JobSeekerCount = db.JobSeekers.Count(),
            AdminCount = db.Admins.Count(),
            BlockedUserCount = db.Users.Count(u => u.IsBlocked),

            // Count the same vacancies available to job seekers.
            ActiveVacancyCount = db.AvailableJobs(DateTime.Now, now).Count(),

            TestPaymentTotal =
                paid.Sum(p => (decimal?)p.Amount) ?? 0m,

            ActiveNormalCount = activeCounts
                .FirstOrDefault(s => s.PlanID == "Normal")
                ?.Count ?? 0,

            ActivePremiumCount = activeCounts
                .FirstOrDefault(s => s.PlanID == "Premium")
                ?.Count ?? 0
        };

        for (var month = firstMonth;
             month < nextMonth;
             month = month.AddMonths(1))
        {
            var total = monthlyTotals.FirstOrDefault(m =>
                m.Year == month.Year &&
                m.Month == month.Month);

            vm.MonthlyPayments.Add(new MonthlyPaymentVM
            {
                Month = month,
                Amount = total?.Amount ?? 0m
            });
        }

        // Add application statistics and recent activity.
        var applicationCounts = db.JobApplications
            .GroupBy(a => a.Status == "Submitted" ? "Pending" : a.Status)
            .Select(g => new ApplicationCountVM
            {
                Status = g.Key,
                Count = g.Count()
            }).ToList();

        var statuses = new[] { "Pending", "Shortlisted", "Hired", "Rejected" };
        foreach (var status in statuses)
        {
            vm.ApplicationCounts.Add(applicationCounts.FirstOrDefault(a => a.Status == status)
                ?? new ApplicationCountVM { Status = status });
        }
        vm.ApplicationCounts.AddRange(applicationCounts.Where(a => !statuses.Contains(a.Status)));
        vm.ApplicationCount = vm.ApplicationCounts.Sum(a => a.Count);

        // User and payment dates are UTC; job and application dates use local time.
        var users = db.Users.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id)
            .Take(10).Select(u => new RecentActivityVM
            {
                Activity = "User registered",
                Description = u.Username,
                Date = u.CreatedAt.AddHours(8)
            }).ToList();

        var payments = paid.Where(p => p.PaidAtUtc != null)
            .OrderByDescending(p => p.PaidAtUtc).ThenBy(p => p.PaymentID)
            .Take(10).Select(p => new RecentActivityVM
            {
                Activity = "Payment recorded",
                Description = p.Company.CompanyName + " - " + p.Plan.Name,
                Date = p.PaidAtUtc!.Value.AddHours(8)
            }).ToList();

        var jobs = db.Jobs.Where(j => j.Status != "Draft")
            .OrderByDescending(j => j.PostedDate).ThenBy(j => j.Id)
            .Take(10).Select(j => new RecentActivityVM
            {
                Activity = "Job posting",
                Description = j.Title + " - " + j.Company.CompanyName,
                Date = j.PostedDate
            }).ToList();

        var applications = db.JobApplications.OrderByDescending(a => a.Date).ThenBy(a => a.Id)
            .Take(10).Select(a => new RecentActivityVM
            {
                Activity = "Application submitted",
                Description = a.JobSeeker.Username + " - " + a.Job.Title,
                Date = a.Date
            }).ToList();

        vm.RecentActivities = users.Concat(payments).Concat(jobs).Concat(applications)
            .OrderByDescending(a => a.Date).Take(10).ToList();

        return View(vm);
    }

    // User management
    [HttpGet]
    public IActionResult Users(string? search, string? status,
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
            return RedirectToAction(nameof(Users), new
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

        var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Id == id);
        if (user == null)
            return NotFound();

        var vm = new AdminUserVM
        {
            UserID = user.Id,
            Name = user.Username,
            Email = user.Email,
            Role = user.Role,
            IsBlocked = user.IsBlocked,
            Phone = user.Phone,
            CreatedAt = user.CreatedAt,
            EmailVerified = user.EmailVerified,
            FailedLoginAttempts = user.FailedLoginAttempts,
            LockoutEnd = user.LockoutEnd
        };

        // Add company subscription and job seeker application count.
        if (user is Company company)
        {
            vm.CompanyName = company.CompanyName;
            vm.CurrentPlan = db.Subscriptions.EntitledSubscriptions(DateTime.UtcNow)
                .Where(s => s.Payment.CompanyID == company.Id)
                .OrderBy(s => s.StartAtUtc).ThenBy(s => s.Id)
                .Select(s => s.Payment.Plan.Name)
                .FirstOrDefault();
        }
        else if (user is JobSeeker)
        {
            vm.ApplicationCount = db.JobApplications.Count(a => a.UserId == user.Id);
        }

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
