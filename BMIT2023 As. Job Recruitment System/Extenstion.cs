using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System;

public static class Extensions
{
    public static bool IsAjax(this HttpRequest request)
    {
        return request.Headers.XRequestedWith
            == "XMLHttpRequest";
    }

    public static IQueryable<Subscription> Active(
        this IQueryable<Subscription> subscriptions,
        DateTime now)
    {
        return subscriptions.Where(s =>
            s.StartAtUtc <= now &&
            now < s.EndAtUtc);
    }

    public static IQueryable<string> PremiumCompanyIds(
        this IQueryable<Subscription> subscriptions,
        DateTime now)
    {
        return subscriptions.Active(now)
            .Where(s => s.Payment.PlanID == "Premium" &&
                        !s.Payment.Company.IsBlocked)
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

        if (user == null ||
            user.IsBlocked ||
            user.Role == "User" ||
            context.Principal?.IsInRole(user.Role) != true)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }
}