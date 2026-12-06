namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 6 (additional feature): recently viewed job ids stored in a cookie. Standalone.
public static class RecentJobsCookie
{
    const string Name = "RecentJobs";

    public static List<int> Get(HttpRequest request)
    {
        return (request.Cookies[Name] ?? "")
               .Split(',', StringSplitOptions.RemoveEmptyEntries)
               .Select(s => int.TryParse(s, out var n) ? n : 0)
               .Where(n => n > 0)
               .ToList();
    }

    // Call when a job is viewed (latest first, max 5)
    public static void Add(HttpContext context, int jobId)
    {
        var ids = Get(context.Request);
        ids.Remove(jobId);
        ids.Insert(0, jobId);

        context.Response.Cookies.Append(Name, string.Join(',', ids.Take(5)), new CookieOptions
        {
            Expires = DateTimeOffset.Now.AddDays(30),
            HttpOnly = true,
        });
    }
}
