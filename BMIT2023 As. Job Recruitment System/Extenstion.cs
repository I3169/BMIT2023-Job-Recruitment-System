using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using BMIT2023_As._Job_Recruitment_System.Services;

namespace BMIT2023_As._Job_Recruitment_System;

public static class Extensions
{
    public static bool IsAjax(this HttpRequest request)
    {
        return request.Headers.XRequestedWith
            == "XMLHttpRequest";
    }

    // Recognize old vacancy statuses until existing records are reviewed.
    public static IQueryable<Job> PublishedJobs(this IQueryable<Job> jobs)
    {
        return jobs.Where(j => j.Status == "Active" ||
            j.Status == "Published" || j.Status == "Open");
    }

    public static IQueryable<Job> ActiveJobs(this IQueryable<Job> jobs, DateTime now)
    {
        return jobs.PublishedJobs().Where(j => j.ExpiryDate > now && !j.Company.IsBlocked);
    }

    // Display expiry even while the background service is inactive.
    public static string EffectiveJobStatus(this Job job, DateTime now)
    {
        if (job.Status is "Active" or "Published" or "Open")
            return job.ExpiryDate > now ? "Active" : "Expired";

        return job.Status;
    }

    public static IQueryable<Subscription> Active(
        this IQueryable<Subscription> subscriptions,
        DateTime now)
    {
        return subscriptions.Where(s =>
            s.StartAtUtc <= now &&
            now < s.EndAtUtc);
    }

    // Only fulfilled, paid terms grant recruitment privileges.
    public static IQueryable<Subscription> ValidTerms(this IQueryable<Subscription> subscriptions)
    {
        return subscriptions.Where(s =>
            s.Payment.Status == "Paid" && s.Payment.FulfilledAtUtc != null &&
            (s.Payment.PlanID == "Normal" || s.Payment.PlanID == "Premium") &&
            s.Payment.Plan.JobPostingLimit > 0 && !s.Payment.Company.IsBlocked);
    }

    public static IQueryable<Subscription> EntitledSubscriptions(
        this IQueryable<Subscription> subscriptions, DateTime now)
    {
        return subscriptions.ValidTerms().Active(now);
    }

    public static IQueryable<Job> AvailableJobs(this DB db, DateTime jobNow, DateTime utcNow)
    {
        var companyIds = db.Subscriptions.EntitledSubscriptions(utcNow)
            .Select(s => s.Payment.CompanyID);
        return db.Jobs.ActiveJobs(jobNow).Where(j => companyIds.Contains(j.CompanyId));
    }

    public static int PostingLimit(this DB db, string companyId, DateTime utcNow)
    {
        return db.Subscriptions.EntitledSubscriptions(utcNow)
            .Where(s => s.Payment.CompanyID == companyId)
            .OrderBy(s => s.StartAtUtc).ThenBy(s => s.Id)
            .Select(s => s.Payment.Plan.JobPostingLimit).FirstOrDefault();
    }

    public static int ActivePostingCount(this DB db, string companyId, DateTime jobNow)
    {
        // Count unexpired publications even if the subscription has lapsed.
        return db.Jobs.PublishedJobs().Count(j => j.CompanyId == companyId && j.ExpiryDate > jobNow);
    }

    public static IQueryable<string> PremiumCompanyIds(
        this IQueryable<Subscription> subscriptions,
        DateTime now)
    {
        // return subscriptions.Active(now)
        //     .Where(s => s.Payment.PlanID == "Premium" && !s.Payment.Company.IsBlocked)
        // Premium must also be paid and fulfilled.
        return subscriptions.EntitledSubscriptions(now)
            .Where(s => s.Payment.PlanID == "Premium")
            .Select(s => s.Payment.CompanyID);
    }

    public static async Task ValidateUser(
        CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices
            .GetRequiredService<DB>();

        var id = context.Principal?
            .FindFirstValue(ClaimTypes.NameIdentifier);

        var user = string.IsNullOrWhiteSpace(id)
            ? null
            : await db.Users.FindAsync(id);

        // Keep the local test login separate from verified accounts.
        var testLogin = false;
#if DEBUG
        testLogin = context.Principal?.HasClaim("JobPlsTestLogin", "true") == true &&
            context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() &&
            context.HttpContext.Connection.RemoteIpAddress is { } remote &&
            System.Net.IPAddress.IsLoopback(remote);
#endif

        if (user == null ||
            user.IsBlocked ||
            user.Role == "User" ||
            context.Principal?.IsInRole(user.Role) != true ||
            (!testLogin && (!user.EmailVerified || string.IsNullOrWhiteSpace(user.PasswordHash) ||
                !SecurityHelper.HashMatches(user.PasswordHash, context.Principal?.FindFirstValue("PasswordVersion")))))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }
}