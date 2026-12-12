using Microsoft.EntityFrameworkCore;
using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// Module 6: Job Search, Filter and Recommendation
public class JobSearchController(DB db) : Controller
{
    // TODO Login module: replace with the logged-in job seeker's id. Test job seeker (Id U101) until then.
    private string Uid => User.FindFirst("Id")?.Value ?? "U101";

    // Only Published jobs that have not expired are searchable
    private IQueryable<Job> OpenJobs => db.Jobs.Where(j => j.Status == "Published" && j.ExpiryDate >= DateTime.Now);

    private static IQueryable<JobSearchVM> Project(IQueryable<Job> q) => q.Select(j => new JobSearchVM
    {
        ID = j.Id,
        Title = j.Title,
        Description = j.Description,
        CompanyName = j.Company.DisplayName,
        Industry = j.Company.Industry.Name,
        Location = j.Location,
        JobType = j.JobType,
        SalaryMin = j.SalaryMin,
        SalaryMax = j.SalaryMax,
        PostedDate = j.PostedDate,
        ExpiryDate = j.ExpiryDate,
        Vacancies = j.Vacancies,
        ViewCount = j.ViewCount,
        ApplyCount = j.JobApplications.Count,
        Latitude = j.Latitude,
        Longitude = j.Longitude,
        Tags = j.Tags.Select(t => t.Name).ToList(),
    });

    private static bool IsAjax(HttpRequest r) => r.Headers.XRequestedWith == "XMLHttpRequest";
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // Jobs (id + date/time) -> JobSearchVM with ActionTime, latest first
    private List<JobSearchVM> WithTimes(IEnumerable<(string Id, DateTime At)> items)
    {
        var list = items.ToList();
        var ids = list.Select(x => x.Id).ToList();

        var jobs = Project(db.Jobs.Where(j => ids.Contains(j.Id))).ToList();
        foreach (var j in jobs)
        {
            j.ActionTime = list.First(x => x.Id == j.ID).At;
        }

        return jobs.OrderByDescending(j => j.ActionTime).ToList();
    }

    // Recently viewed jobs (cookie): id + viewed date/time, latest first
    private List<(string Id, DateTime At)> Viewed() => RecentJobsCookie.Get(Request);

    // Haversine distance (km)
    private static double Distance(double lat1, double lng1, double lat2, double lng2)
    {
        static double Rad(double d) => d * Math.PI / 180;
        double a = Math.Pow(Math.Sin(Rad(lat2 - lat1) / 2), 2) +
                   Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(Rad(lng2 - lng1) / 2), 2);
        return 6371 * 2 * Math.Asin(Math.Sqrt(a));
    }

    // GET: JobSearch/Index
    public IActionResult Index(string? keyword, string? category, string? industry,
                               string? location, string? jobType,
                               decimal? minSalary, decimal? maxSalary,
                               string? sort, string? save, int page = 1)
    {
        // (1) Searching + Filtering ------------
        ViewBag.Keyword   = keyword  = keyword?.Trim() ?? "";
        ViewBag.Category  = category = Clean(category);
        ViewBag.Industry  = industry = Clean(industry);
        ViewBag.Location  = location = Clean(location);
        ViewBag.JobType   = jobType  = Clean(jobType);
        ViewBag.MinSalary = minSalary;
        ViewBag.MaxSalary = maxSalary;

        // Search history (last 5 keywords, cookie): saved only when the Search button / Enter is used
        ViewBag.History = save == "1" && keyword != "" ?
                          SearchHistoryCookie.Add(HttpContext, keyword) :
                          SearchHistoryCookie.Get(Request);

        var searched = OpenJobs.Where(j => (j.Title.Contains(keyword) || j.Description.Contains(keyword)) &&
                                           (category == null || j.Tags.Any(t => t.Name == category)) &&
                                           (industry == null || j.Company.Industry.Name == industry) &&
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
            _         => searched.OrderByDescending(j => j.Title.Contains(keyword))
                                 .ThenByDescending(j => j.ViewCount),   // relevance
        };

        // (3) Paging ---------------------------
        if (page < 1)
        {
            return RedirectToAction(null, new { keyword, category, industry, location, jobType, minSalary, maxSalary, sort, page = 1 });
        }

        var m = Project(sorted).ToPagedList(page, 8);

        if (page > m.PageCount && m.PageCount > 0)
        {
            return RedirectToAction(null, new { keyword, category, industry, location, jobType, minSalary, maxSalary, sort, page = m.PageCount });
        }

        if (IsAjax(Request))
        {
            ViewBag.Searched = true;    // "Last searched at ..."
            return PartialView("_JobList", m);
        }

        ViewBag.CategoryList = new SelectList(db.Tags.Where(t => t.Jobs.Any()).Select(t => t.Name).Distinct().OrderBy(x => x).ToList());
        ViewBag.IndustryList = new SelectList(OpenJobs.Select(j => j.Company.Industry.Name).Where(x => x != null).Distinct().OrderBy(x => x).ToList());
        ViewBag.LocationList = new SelectList(OpenJobs.Select(j => j.Location).Distinct().OrderBy(x => x).ToList());
        ViewBag.JobTypeList  = new SelectList(OpenJobs.Select(j => j.JobType).Distinct().OrderBy(x => x).ToList());
        ViewBag.SortList = new SelectList(new[]
        {
            new { Value = "relevance", Text = "Relevance" },
            new { Value = "newest",    Text = "Newest" },
            new { Value = "popular",   Text = "Popularity" },
        }, "Value", "Text", sort);

        return View(m);
    }

    // GET: JobSearch/Details
    public IActionResult Details(string id)
    {
        var j = Project(db.Jobs.Where(j => j.Id == id && j.Status != "Draft")).FirstOrDefault();

        if (j == null)
        {
            return RedirectToAction("Index");
        }

        db.Jobs.Where(x => x.Id == id)
               .ExecuteUpdate(s => s.SetProperty(x => x.ViewCount, x => x.ViewCount + 1));
        j.ViewCount++;

        RecentJobsCookie.Add(HttpContext, id);   // recently viewed (cookie, with date/time)

        ViewBag.IsSaved = db.SavedJobs.Any(s => s.UserId == Uid && s.JobId == id);
        return View(j);
    }

    // POST: JobSearch/Bookmark (add / remove)
    [HttpPost]
    public IActionResult Bookmark(string id, string? from)
    {
        var s = db.SavedJobs.Find(Uid, id);

        if (s == null)
        {
            db.SavedJobs.Add(new() { UserId = Uid, JobId = id, SavedDate = DateTime.Now });
            TempData["Info"] = "Job saved.";
        }
        else
        {
            db.SavedJobs.Remove(s);
            TempData["Info"] = "Job removed from saved list.";
        }
        db.SaveChanges();

        return from == "saved" ? RedirectToAction("Saved") : RedirectToAction("Details", new { id });
    }

    // GET: JobSearch/Saved
    public IActionResult Saved()
    {
        ViewBag.PageTitle = "Bookmarked Jobs";
        ViewBag.From = "saved";
        ViewBag.TimeLabel = "Saved";

        var saved = db.SavedJobs.Where(s => s.UserId == Uid)
                                .Select(s => new { s.JobId, s.SavedDate })
                                .ToList();

        return View("List", WithTimes(saved.Select(s => (s.JobId, s.SavedDate))));
    }

    // GET: JobSearch/Trending (by = viewed | applied), auto-refreshes every 30 seconds
    public IActionResult Trending(string? by)
    {
        ViewBag.PageTitle = by == "applied" ? "JobSearch | Trending (Most Applied)" : "JobSearch | Trending (Most Viewed)";
        ViewBag.AutoRefresh = true;

        var m = by == "applied" ?
                Project(OpenJobs.OrderByDescending(j => j.JobApplications.Count).Take(10)) :
                Project(OpenJobs.OrderByDescending(j => j.ViewCount).Take(10));

        return View("List", m.ToList());
    }

    // GET: JobSearch/Recent
    public IActionResult Recent()
    {
        ViewBag.PageTitle = "JobSearch | Recently Viewed";
        ViewBag.TimeLabel = "Viewed";
        return View("List", WithTimes(Viewed()));
    }

    // GET: JobSearch/Recommended (personalized: profile + recently viewed jobs)
    public IActionResult Recommended()
    {
        ViewBag.PageTitle = "Recommended Jobs for You";

        var ids = Viewed().Select(x => x.Id).ToList();
        var viewed = Project(db.Jobs.Where(j => ids.Contains(j.Id))).ToList();
        var me = db.JobSeekers.Where(s => s.Id == Uid)
                              .Select(s => new { s.Location, s.PreferredSalary, Tags = s.Tags.Select(t => t.Name).ToList() })
                              .FirstOrDefault();

        var m = JobRecommender.Recommend(Project(OpenJobs).ToList(), me?.Location, me?.PreferredSalary,
                                         me?.Tags ?? [], viewed);
        return View("List", m);
    }

    // GET: JobSearch/Nearest (browser location -> jobs sorted by distance, uses Job.Latitude / Longitude)
    public IActionResult Nearest(double? lat, double? lng)
    {
        ViewBag.Title = "JobSearch | Nearest Jobs";

        if (lat == null || lng == null)
        {
            return View();      // page asks the browser for the location, then comes back with lat & lng
        }

        var m = Project(OpenJobs.Where(j => j.Latitude != null && j.Longitude != null)).ToList();
        foreach (var j in m)
        {
            j.DistanceKm = Distance(lat.Value, lng.Value, j.Latitude.Value, j.Longitude.Value);
        }

        return View("List", m.OrderBy(j => j.DistanceKm).Take(10).ToList());
    }

    // GET: JobSearch/Map (Google Maps embed of the job location)
    public IActionResult Map(string? location)
    {
        ViewBag.Location = location = Clean(location);
        ViewBag.LocationList = new SelectList(OpenJobs.Select(j => j.Location).Distinct().OrderBy(x => x).ToList());

        var m = Project(OpenJobs.Where(j => location == null || j.Location == location)).ToList();
        return View(m);
    }
}
