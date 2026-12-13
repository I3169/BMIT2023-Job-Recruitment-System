
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "Admin")]
public class SubscriptionPlanController(DB db) : Controller
{
    // Only Normal and Premium are available for new subscriptions.
    public IActionResult Index()
    {
        var plans = db.SubscriptionPlans.AsNoTracking()
            .Where(p => p.Id == "Normal" || p.Id == "Premium")
            .OrderBy(p => p.Id)
            .ToList();

        return View(plans);
    }

    // Display price editing form
    [HttpGet]
    public IActionResult Edit(string? id)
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

    // Update product price
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(string? id, SubscriptionPlanVM vm)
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

        return RedirectToAction(nameof(Index));
    }
}

