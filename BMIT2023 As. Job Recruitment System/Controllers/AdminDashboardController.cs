using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
public class AdminDashboardController(DB db) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var now = DateTime.UtcNow;
        var firstMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0,
            DateTimeKind.Utc).AddMonths(-5);
        var nextMonth = firstMonth.AddMonths(6);

        // Stripe TEST transactions only; never label these amounts real revenue.
        var paid = db.PaymentTransactions.AsNoTracking()
            .Where(p => p.Status == "Paid");

        var monthlyTotals = paid
            .Where(p => p.PaidAtUtc >= firstMonth && p.PaidAtUtc < nextMonth)
            .GroupBy(p => new { p.PaidAtUtc!.Value.Year, p.PaidAtUtc!.Value.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Amount = g.Sum(p => p.Amount)
            })
            .ToList();

        var activeTerms = db.EmployerSubscriptions.AsNoTracking()
            .Where(s => s.StartAtUtc <= now && now < s.EndAtUtc);

        var vm = new AdminDashboardVM
        {
            UserCount = db.Users.Count(),
            CompanyCount = db.Companies.Count(),
            TestPaymentTotal = paid.Sum(p => (decimal?)p.Amount) ?? 0m,
            ActiveNormalCount = activeTerms.Count(s => s.Payment.PlanID == "P01"),
            ActivePremiumCount = activeTerms.Count(s => s.Payment.PlanID == "P02")
        };

        for (var month = firstMonth; month < nextMonth; month = month.AddMonths(1))
        {
            var total = monthlyTotals.FirstOrDefault(m =>
                m.Year == month.Year && m.Month == month.Month);
            vm.MonthlyPayments.Add(new MonthlyPaymentVM
            {
                Month = month,
                Amount = total?.Amount ?? 0m
            });
        }

        // TODO [Job Posting]: Fill ActiveVacancyCount from real active jobs.
        return View(vm);
    }
}
