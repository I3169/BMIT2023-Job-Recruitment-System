
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BMIT2023_As._Job_Recruitment_System;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
public class AdminDashboardController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var now = DateTime.UtcNow;

        var firstMonth = new DateTime(
            now.Year, now.Month, 1, 0, 0, 0,
            DateTimeKind.Utc).AddMonths(-5);

        var nextMonth = firstMonth.AddMonths(6);

        // Paid development records (including optional local fixtures).
        var paid = db.PaymentTransactions
            .Where(p => p.Status == "Paid");

        // Monthly payment statistics
        var monthlyTotals = paid
            .Where(p => p.PaidAtUtc >= firstMonth &&
                        p.PaidAtUtc < nextMonth)
            .GroupBy(p => new
            {
                p.PaidAtUtc!.Value.Year,
                p.PaidAtUtc!.Value.Month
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
            .Active(now)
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

            ActiveVacancyCount = db.Jobs.Count(j =>
                j.Status == "Active" && j.ExpiryDate > now && !j.Company.IsBlocked &&
                db.Subscriptions.Any(s => s.Payment.CompanyID == j.CompanyId &&
                    s.StartAtUtc <= now && now < s.EndAtUtc)),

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

        return View(vm);
    }
}
