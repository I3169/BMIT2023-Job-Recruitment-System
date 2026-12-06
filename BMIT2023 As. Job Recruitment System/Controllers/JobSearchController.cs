using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// Module 6: Job Search, Filter and Recommendation
public class JobSearchController : Controller   // TODO DB: JobSearchController(DB db)
{
    // ONLY PLACE TO CHANGE for job data (teammates' entities): replace this whole property with a
    // db query projecting Job + Company + Industry + category into JobSearchVM (ApplyCount = count of
    // JobApplication rows). Sample rows below are temporary.
    private static IQueryable<JobSearchVM> Jobs => new List<JobSearchVM>
    {
        new() { ID = 1, Title = "Software Developer", Description = "Build web systems.", CompanyName = "Company A", Industry = "Technology", Category = "IT", Location = "Kuala Lumpur", JobType = "Full-time", SalaryMin = 3000, SalaryMax = 5000, PostedDate = DateTime.Today.AddDays(-1), Vacancies = 2, ViewCount = 40, ApplyCount = 9 },
        new() { ID = 2, Title = "Accountant", Description = "Handle accounts.", CompanyName = "Company B", Industry = "Banking", Category = "Finance", Location = "Penang", JobType = "Full-time", SalaryMin = 2500, SalaryMax = 4000, PostedDate = DateTime.Today.AddDays(-3), Vacancies = 1, ViewCount = 15, ApplyCount = 12 },
        new() { ID = 3, Title = "Marketing Intern", Description = "Support campaigns.", CompanyName = "Company C", Industry = "Retail", Category = "Marketing", Location = "Johor Bahru", JobType = "Internship", SalaryMin = 800, SalaryMax = 1200, PostedDate = DateTime.Today.AddDays(-5), Vacancies = 3, ViewCount = 70, ApplyCount = 4 },
        new() { ID = 4, Title = "Network Engineer", Description = "Maintain networks.", CompanyName = "Company D", Industry = "Telecom", Category = "IT", Location = "Kuala Lumpur", JobType = "Contract", SalaryMin = 3500, SalaryMax = 5500, PostedDate = DateTime.Today.AddDays(-2), Vacancies = 1, ViewCount = 25, ApplyCount = 6 },
    }.AsQueryable();

    // TODO DB: read from the logged-in user's JobSeekerProfile (Location, PreferredSalary) + JobSeekerTag names
    private static (string? Location, decimal? Salary, string[] Keywords) UserProfile() => (null, null, []);

    private static bool IsAjax(HttpRequest r) => r.Headers.XRequestedWith == "XMLHttpRequest";
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // GET: JobSearch/Index
    public IActionResult Index(string? keyword, string? category, string? industry,
                               string? location, string? jobType,
                               decimal? minSalary, decimal? maxSalary,
                               string? sort, int page = 1)
    {
        // (1) Searching + Filtering ------------
        ViewBag.Keyword   = keyword  = keyword?.Trim().ToLower() ?? "";
        ViewBag.Category  = category = Clean(category);
        ViewBag.Industry  = industry = Clean(industry);
        ViewBag.Location  = location = Clean(location);
        ViewBag.JobType   = jobType  = Clean(jobType);
        ViewBag.MinSalary = minSalary;
        ViewBag.MaxSalary = maxSalary;

        var all = Jobs;

        var searched = all.Where(j => (j.Title.ToLower().Contains(keyword) ||
                                       j.Description.ToLower().Contains(keyword)) &&
                                      (category == null || j.Category == category) &&
                                      (industry == null || j.Industry == industry) &&
                                      (location == null || j.Location == location) &&
                                      (jobType  == null || j.JobType == jobType) &&
                                      (minSalary == null || j.SalaryMax >= minSalary) &&
                                      (maxSalary == null || j.SalaryMin <= maxSalary));

        // (2) Sorting --------------------------
        ViewBag.Sort = sort;

        var sorted = sort switch
        {
            "newest"  => searched.OrderByDescending(j => j.PostedDate),
            "popular" => searched.OrderByDescending(j => j.ViewCount),
            _         => searched.OrderByDescending(j => j.Title.ToLower().Contains(keyword))
                                 .ThenByDescending(j => j.ViewCount),   // relevance
        };

        // (3) Paging ---------------------------
        if (page < 1)
        {
            return RedirectToAction(null, new { keyword, category, industry, location, jobType, minSalary, maxSalary, sort, page = 1 });
        }

        var m = sorted.ToPagedList(page, 8);

        if (page > m.PageCount && m.PageCount > 0)
        {
            return RedirectToAction(null, new { keyword, category, industry, location, jobType, minSalary, maxSalary, sort, page = m.PageCount });
        }

        if (IsAjax(Request))
        {
            return PartialView("_JobList", m);
        }

        ViewBag.CategoryList = new SelectList(all.Select(j => j.Category).Distinct().OrderBy(x => x));
        ViewBag.IndustryList = new SelectList(all.Select(j => j.Industry).Distinct().OrderBy(x => x));
        ViewBag.LocationList = new SelectList(all.Select(j => j.Location).Distinct().OrderBy(x => x));
        ViewBag.JobTypeList  = new SelectList(all.Select(j => j.JobType).Distinct().OrderBy(x => x));
        ViewBag.SortList = new SelectList(new[]
        {
            new { Value = "relevance", Text = "Relevance" },
            new { Value = "newest",    Text = "Newest" },
            new { Value = "popular",   Text = "Popularity" },
        }, "Value", "Text", sort);

        return View(m);
    }

    // GET: JobSearch/Details
    public IActionResult Details(int id)
    {
        var j = Jobs.FirstOrDefault(j => j.ID == id);

        if (j == null)
        {
            return RedirectToAction("Index");
        }

        // TODO DB: increase the real Job.ViewCount -> db.Jobs.Find(id).ViewCount++; db.SaveChanges();

        RecentJobsCookie.Add(HttpContext, id);   // recently viewed (cookie)

        ViewBag.IsSaved = false;    // TODO DB: db.SavedJobs.Any(s => s.UserID == uid && s.JobID == id)
        return View(j);
    }

    // POST: JobSearch/Bookmark (add / remove)
    [HttpPost]
    public IActionResult Bookmark(int id, string? from)
    {
        // TODO DB + login (uid = logged-in User.UserID). Uncomment when DB.cs has DbSet<SavedJob>:
        // var s = db.SavedJobs.Find(uid, id);
        // if (s == null)
        // {
        //     db.SavedJobs.Add(new() { UserID = uid, JobID = id });
        //     TempData["Info"] = "Job saved.";
        // }
        // else
        // {
        //     db.SavedJobs.Remove(s);
        //     TempData["Info"] = "Job removed from saved list.";
        // }
        // db.SaveChanges();
        TempData["Info"] = "Bookmark: waiting for database.";

        return from == "saved" ? RedirectToAction("Saved") : RedirectToAction("Details", new { id });
    }

    // GET: JobSearch/Saved
    public IActionResult Saved()
    {
        ViewBag.Title = "JobSearch | Saved Jobs";
        ViewBag.From = "saved";
        // TODO DB: jobs whose JobID is in db.SavedJobs of the logged-in user
        var m = new List<JobSearchVM>();
        return View("List", m);
    }

    // GET: JobSearch/Trending (by = viewed | applied)
    public IActionResult Trending(string? by)
    {
        ViewBag.Title = by == "applied" ? "JobSearch | Trending (Most Applied)" : "JobSearch | Trending (Most Viewed)";

        var m = by == "applied" ?
                Jobs.OrderByDescending(j => j.ApplyCount).Take(10) :
                Jobs.OrderByDescending(j => j.ViewCount).Take(10);

        return View("List", m);
    }

    // GET: JobSearch/Recent (from cookie)
    public IActionResult Recent()
    {
        ViewBag.Title = "JobSearch | Recently Viewed";
        var ids = RecentJobsCookie.Get(Request);
        var m = Jobs.Where(j => ids.Contains(j.ID))
                    .AsEnumerable()
                    .OrderBy(j => ids.IndexOf(j.ID));
        return View("List", m);
    }

    // GET: JobSearch/Recommended (personalized: profile + recently viewed jobs)
    public IActionResult Recommended()
    {
        ViewBag.Title = "JobSearch | Recommended For You";

        var ids = RecentJobsCookie.Get(Request);
        var viewed = Jobs.Where(j => ids.Contains(j.ID)).ToList();
        var p = UserProfile();

        var m = JobRecommender.Recommend(Jobs, p.Location, p.Salary, p.Keywords, viewed);
        return View("List", m);
    }

    // GET: JobSearch/Map (Google Maps embed of the job location)
    public IActionResult Map(string? location)
    {
        ViewBag.Location = location = Clean(location);
        ViewBag.LocationList = new SelectList(Jobs.Select(j => j.Location).Distinct().OrderBy(x => x));

        var m = Jobs.Where(j => location == null || j.Location == location);
        return View(m);
    }
}
