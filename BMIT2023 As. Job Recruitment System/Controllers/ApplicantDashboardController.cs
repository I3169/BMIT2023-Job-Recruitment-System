using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// Module 8: Applicant Dashboard (Employer)
// Restrict applicant management to employers.
[Authorize(Roles = "Employer")]
public class ApplicantDashboardController(DB db, IWebHostEnvironment en, Helper hp) : Controller
{
    static readonly string[] Statuses = ["Pending", "Shortlisted", "Hired", "Rejected"];

    // // TODO Login module: replace with the logged-in company's id. Test company (Id C101) until then.
    // private string Cid => User.FindFirst("Id")?.Value ?? "C101";
    // Use the signed-in employer, not a test account.
    private string Cid => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    // Applications of this employer's jobs only
    private IQueryable<DashboardApplicantVM> Applicants => db.JobApplications
        .Where(a => a.Job.CompanyId == Cid)
        .Select(a => new DashboardApplicantVM
        {
            ApplicationID = a.Id,
            JobID = a.JobId,
            // Show an existing scheduled interview before offering a new booking.
            ScheduledInterviewId = db.Interviews.Where(i => i.ApplicationId == a.Id && i.Status == "Scheduled")
                .OrderByDescending(i => i.BookedAt).Select(i => i.InterviewId).FirstOrDefault(),
            JobTitle = a.Job.Title,
            // Fall back to the registered name for incomplete profiles.
            Name = a.JobSeeker.FirstName == null && a.JobSeeker.LastName == null
                ? a.JobSeeker.Username : (a.JobSeeker.FirstName ?? "") + " " + (a.JobSeeker.LastName ?? ""),
            Email = a.JobSeeker.Email,
            // Education = a.JobSeeker.Education.OrderByDescending(e => e.StartDate).Select(e => e.Qualification).FirstOrDefault(),
            // YearOfExperience = a.JobSeeker.Experience.Sum(e => EF.Functions.DateDiffDay(e.StartDate, e.EndDate ?? DateTime.Now)) / 365,
            // Use the information submitted with this application.
            Education = a.HighestEducation,
            YearOfExperience = a.YearsOfExperience,
            ApplicationDate = a.Date,
            // Status = a.Status,
            // Display legacy Submitted records as Pending.
            Status = a.Status == "Submitted" ? "Pending" : a.Status,
            Remarks = a.Remarks,
            Location = a.JobSeeker.Location,
            // PreferredSalary = a.JobSeeker.PreferredSalary,
            // Use the salary requested in this application.
            PreferredSalary = a.ExpectedSalary,
            SkillList = a.JobSeeker.Tag.Select(t => t.Name).ToList(),
            // Load the resume linked to this application.
            ResumeFile = db.ApplicationDocuments.Where(d => d.ApplicationId == a.Id && d.DocumentType == "Resume").Select(d => d.FilePath).FirstOrDefault(),
        });

    // Email the applicant when the status changes (uses the shared Helper.SendEmailAsync)
    private readonly ApplicantEmailNotifier mail = new(hp);

    // private static bool IsAjax(HttpRequest r) => r.Headers.XRequestedWith == "XMLHttpRequest";
    // Redundant code; refer to Extensions.IsAjax.

    // Update one application. Returns an error message, or null when done.
    private string? SetStatus(string id, string status, string? remarks = null)
    {
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var a = db.JobApplications.Include(a => a.Job).ThenInclude(j => j.Company).Include(a => a.JobSeeker)
                  .FirstOrDefault(a => a.Id == id && a.Job.CompanyId == Cid);

        if (a == null)
        {
            return "Application not found.";
        }

        // Complete or cancel the interview before changing recruitment status.
        if (status != a.Status && status != "Shortlisted" &&
            db.Interviews.Any(i => i.ApplicationId == id && i.Status == "Scheduled"))
            return "Complete or cancel the scheduled interview before changing this application status.";

        if (status == "Hired" && a.Status != "Hired")
        {
            int hired = db.JobApplications.Count(x => x.JobId == a.JobId && x.Status == "Hired");
            if (hired >= a.Job.Vacancies)
            {
                return $"No vacancies left for {a.Job.Title}.";
            }
        }

        bool changed = a.Status != status;
        a.Status = status;
        if (remarks != null) a.Remarks = remarks;
        db.SaveChanges();
        transaction.Commit();

        // Email only when the status really changed
        if (changed)
        {
            string name = (a.JobSeeker.FirstName + " " + a.JobSeeker.LastName).Trim();
            string message = mail.BuildMessage(name, a.Job.Title, a.Job.Company.CompanyName, a.Job.Location, status);
            mail.Send(a.JobSeeker.Email, $"Application update: {a.Job.Title}", message);
        }

        return null;
    }

    private static IQueryable<DashboardApplicantVM> Order(IQueryable<DashboardApplicantVM> q, string? sort, string? dir)
    {
        bool asc = dir == "asc";

        return sort switch
        {
            "Name" => asc ? q.OrderBy(a => a.Name) : q.OrderByDescending(a => a.Name),
            "Job" => asc ? q.OrderBy(a => a.JobTitle) : q.OrderByDescending(a => a.JobTitle),
            "Experience" => asc ? q.OrderBy(a => a.YearOfExperience) : q.OrderByDescending(a => a.YearOfExperience),
            "Status" => asc ? q.OrderBy(a => a.Status) : q.OrderByDescending(a => a.Status),
            _ => asc ? q.OrderBy(a => a.ApplicationDate) : q.OrderByDescending(a => a.ApplicationDate),
        };
    }

    private bool IsPremium => db.Subscriptions.PremiumCompanyIds(DateTime.UtcNow).Contains(Cid);

    // GET: ApplicantDashboard/Vacancies (vacancy tracking)
    public IActionResult Vacancies()
    {
        bool premium = IsPremium;
        ViewBag.IsPremium = premium;
        var m = db.Jobs.Where(j => j.CompanyId == Cid)
                       .Select(j => new DashboardVacancyVM
                       {
                           JobID = j.Id,
                           Title = j.Title,
                           Vacancies = j.Vacancies,
                           Total = j.JobApplication.Count,
                           ViewCount = premium ? j.ViewCount : 0,
                           Shortlisted = j.JobApplication.Count(a => a.Status == "Shortlisted"),
                           Hired = j.JobApplication.Count(a => a.Status == "Hired"),
                           Rejected = j.JobApplication.Count(a => a.Status == "Rejected"),
                       })
                       .ToList();

        return View(m);
    }

    // GET: ApplicantDashboard/Index
    public IActionResult Index(string? jobId, string? status, string? name,
                               string? sort, string? dir, int page = 1, int? minExperience = null, decimal? maxPreferredSalary = null)
    {
        // Advanced filters are available only during an active Premium term.
        bool premium = IsPremium;
        ViewBag.IsPremium = premium;
        if (!premium || minExperience is < 0) minExperience = null;
        if (!premium || maxPreferredSalary is < 0) maxPreferredSalary = null;
        ViewBag.MinExperience = minExperience;
        ViewBag.MaxPreferredSalary = maxPreferredSalary;

        // (1) Searching + Filtering ------------
        ViewBag.JobID = jobId;
        ViewBag.Status = status = string.IsNullOrWhiteSpace(status) ? null : status;
        ViewBag.Name = name = name?.Trim() ?? "";

        var searched = Applicants
                       .Where(a => a.Name.Contains(name) &&
                                   (string.IsNullOrEmpty(jobId) || a.JobID == jobId) &&
                                   (status == null || a.Status == status));
        if (minExperience is >= 0)
            searched = searched.Where(a => a.YearOfExperience >= minExperience.Value);
        if (maxPreferredSalary is >= 0)
            searched = searched.Where(a => a.PreferredSalary != null && a.PreferredSalary <= maxPreferredSalary.Value);

        // (2) Sorting --------------------------
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;

        var sorted = Order(searched, sort, dir);

        // (3) Paging ---------------------------
        if (page < 1)
        {
            return RedirectToAction(null, new { jobId, status, name, sort, dir, minExperience, maxPreferredSalary, page = 1 });
        }

        var m = sorted.ToPagedList(page, 8);

        if (page > m.PageCount && m.PageCount > 0)
        {
            return RedirectToAction(null, new { jobId, status, name, sort, dir, minExperience, maxPreferredSalary, page = m.PageCount });
        }

        if (Request.IsAjax())
        {
            return PartialView("_ApplicantList", m);
        }

        var jobs = db.Jobs.Where(j => j.CompanyId == Cid).Select(j => new { j.Id, j.Title }).ToList();
        ViewBag.JobList = new SelectList(jobs, "Id", "Title", jobId);
        // Keep older workflow states filterable, but do not assign them to new records.
        ViewBag.StatusList = new SelectList(Statuses.Concat(new[] { "Under Review", "Interview" }), status);
        return View(m);
    }

    // GET: ApplicantDashboard/Details (applicant profile + evaluation)
    [HttpGet]
    public IActionResult Details(string id)
    {
        var a = Applicants.FirstOrDefault(a => a.ApplicationID == id);

        if (a == null)
        {
            return RedirectToAction("Index");
        }

        ViewBag.Applicant = a;
        ViewBag.StatusList = new SelectList(Statuses);
        return View(new ApplicantEvaluateVM
        {
            ApplicationID = a.ApplicationID,
            Status = Statuses.Contains(a.Status) ? a.Status : "",
            Remarks = a.Remarks
        });
    }

    // POST: ApplicantDashboard/Details
    [HttpPost]
    public IActionResult Details(ApplicantEvaluateVM vm)
    {
        var a = Applicants.FirstOrDefault(a => a.ApplicationID == vm.ApplicationID);

        if (a == null)
        {
            return RedirectToAction("Index");
        }

        if (!Statuses.Contains(vm.Status))
        {
            ModelState.AddModelError("Status", "Invalid Status.");
        }
        if (vm.Status == "Rejected" && string.IsNullOrWhiteSpace(vm.Remarks))
        {
            ModelState.AddModelError("Remarks", "Remarks required when rejecting.");
        }

        if (ModelState.IsValid)
        {
            var error = SetStatus(vm.ApplicationID, vm.Status, vm.Remarks?.Trim() ?? "");

            if (error == null)
            {
                TempData["Info"] = $"Application {a.ApplicationID} updated.";
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("Status", error);
        }

        ViewBag.Applicant = a;
        ViewBag.StatusList = new SelectList(Statuses);
        return View(vm);
    }

    // POST: ApplicantDashboard/UpdateStatus (Hire / Reject / Shortlist one applicant)
    [HttpPost]
    public IActionResult UpdateStatus(string id, string status)
    {
        if (!Statuses.Contains(status))
        {
            return RedirectToAction("Index");
        }

        var error = SetStatus(id, status, status == "Rejected" ? "Rejected." : null);
        TempData["Info"] = error ?? $"Application {id} marked {status}.";

        var back = Request.Headers.Referer.ToString();
        // return back == "" ? RedirectToAction("Index") : Redirect(back);
        // Prevent redirects to external URLs.
        return Url.IsLocalUrl(back) ? LocalRedirect(back) : RedirectToAction("Index");
    }

    // POST: ApplicantDashboard/UpdateMany (bulk Hire / Reject)
    [HttpPost]
    public IActionResult UpdateMany(string[] ids, string status)
    {
        if (!Statuses.Contains(status) || ids.Length == 0)
        {
            TempData["Info"] = "Please check at least one applicant.";
            return RedirectToAction("Index");
        }

        int n = 0;
        var errors = new List<string>();

        foreach (var id in ids)
        {
            var error = SetStatus(id, status, status == "Rejected" ? "Rejected (bulk action)." : null);
            if (error == null) n++; else errors.Add(error);
        }

        TempData["Info"] = $"{n} application(s) marked {status}." +
                           (errors.Count > 0 ? " Skipped: " + string.Join(" ", errors.Distinct()) : "");

        return RedirectToAction("Index");
    }

    // GET: ApplicantDashboard/ExportCsv
    public IActionResult ExportCsv(string? jobId)
    {
        var list = Applicants.Where(a => string.IsNullOrEmpty(jobId) || a.JobID == jobId)
                             .OrderBy(a => a.ApplicationDate)
                             .ToList();

        var bytes = ApplicantCsvExporter.Build(
            ["ApplicationID", "Job", "Name", "Email", "Experience", "Date", "Status"],
            list.Select(a => new[] { a.ApplicationID.ToString(), a.JobTitle, a.Name, a.Email,
                                     a.YearOfExperience.ToString(), a.ApplicationDate.ToString("yyyy-MM-dd"), a.Status }));

        return File(bytes, "text/csv", "applicants.csv");
    }

    // GET: ApplicantDashboard/ExportPdf
    public IActionResult ExportPdf(string? jobId)
    {
        var list = Applicants.Where(a => string.IsNullOrEmpty(jobId) || a.JobID == jobId)
                             .OrderBy(a => a.ApplicationDate)
                             .ToList();

        var bytes = ApplicantPdfExporter.Build("Applicant List",
            ["Name", "Job", "Experience", "Status", "Applied"],
            list.Select(a => new[] { a.Name, a.JobTitle, a.YearOfExperience + " yr(s)", a.Status, a.ApplicationDate.ToString("dd/MM/yyyy") }));

        return File(bytes, "application/pdf", "applicants.pdf");
    }

    // GET: ApplicantDashboard/Resume (preview page)
    public IActionResult Resume(string? file)
    {
        if (ResumePath(file) == null)
        {
            TempData["Info"] = "Resume not found.";
            return RedirectToAction("Index");
        }

        ViewBag.File = file;
        return View();
    }

    // GET: ApplicantDashboard/ResumeFile (inline preview / download)
    public IActionResult ResumeFile(string? file, bool download = false)
    {
        var path = ResumePath(file);

        if (path == null)
        {
            return NotFound();
        }

        // return download ?
        //        PhysicalFile(path, "application/pdf", Path.GetFileName(path)) :
        //        PhysicalFile(path, "application/pdf");
        // Preview PDFs; download other document types.
        var extension = Path.GetExtension(path).ToLowerInvariant();
        var contentType = extension == ".pdf" ? "application/pdf" : "application/octet-stream";
        return download || extension != ".pdf" ?
               PhysicalFile(path, contentType, Path.GetFileName(path)) :
               PhysicalFile(path, contentType);
    }

    // Private application documents; verify the employer owns the application.
    private string? ResumePath(string? file)
    {
        // if (string.IsNullOrWhiteSpace(file)) return null;
        //
        // var path = Path.Combine(en.WebRootPath, "resumes", Path.GetFileName(file));
        // Check document ownership and use private storage.
        if (string.IsNullOrWhiteSpace(file) || file != Path.GetFileName(file)) return null;
        if (!db.ApplicationDocuments.Any(d => d.FilePath == file &&
            d.DocumentType == "Resume" && d.JobApplication.Job.CompanyId == Cid)) return null;

        var path = Path.Combine(en.ContentRootPath, "App_Data", "application-documents", file);
        return System.IO.File.Exists(path) ? path : null;
    }
}
