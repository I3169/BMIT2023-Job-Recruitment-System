namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 6 (additional feature): last 5 search keywords stored in a cookie. Standalone.
public static class SearchHistoryCookie
{
    const string Name = "SearchHistory";

    public static List<string> Get(HttpRequest request)
    {
        return (request.Cookies[Name] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    // Adds the keyword (latest first, no duplicates, max 5) and returns the new list
    public static List<string> Add(HttpContext context, string keyword)
    {
        keyword = keyword.Replace("|", " ").Trim();
        var list = Get(context.Request);
        list.RemoveAll(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, keyword);
        list = list.Take(5).ToList();

        context.Response.Cookies.Append(Name, string.Join('|', list), new CookieOptions
        {
            Expires = DateTimeOffset.Now.AddDays(30),
            HttpOnly = true,
        });

        return list;
    }
}
