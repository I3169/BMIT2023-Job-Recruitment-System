using System.Globalization;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 6 (additional feature): recently viewed jobs (id + viewed date/time) stored in a cookie. Standalone.
public static class RecentJobsCookie
{
    const string Name = "RecentJobs";
    const string Format = "yyyyMMddHHmmss";

    // Latest first: (job id, viewed at)
    public static List<(string Id, DateTime At)> Get(HttpRequest request)
    {
        var list = new List<(string, DateTime)>();

        foreach (var s in (request.Cookies[Name] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = s.Split('_');
            if (p.Length == 2 && p[0].Length > 0 &&
                DateTime.TryParseExact(p[1], Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            {
                list.Add((p[0], at));
            }
        }

        return list;
    }

    // Call when a job is viewed (latest first, max 5)
    public static void Add(HttpContext context, string jobId)
    {
        var items = Get(context.Request);
        items.RemoveAll(x => x.Id == jobId);
        items.Insert(0, (jobId, DateTime.Now));

        context.Response.Cookies.Append(Name,
            string.Join(',', items.Take(5).Select(x => $"{x.Id}_{x.At.ToString(Format)}")),
            new CookieOptions { Expires = DateTimeOffset.Now.AddDays(30), HttpOnly = true });
    }
}
