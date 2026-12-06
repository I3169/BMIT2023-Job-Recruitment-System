using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// Module 8: Applicant Dashboard (Employer)
public class ApplicantDashboardController(IWebHostEnvironment en) : Controller   // TODO DB: add DB db
{
    static readonly string[] Statuses = ["Pending", "Shortlisted", "Interview", "Approved", "Rejected"];

    // ONLY PLACE TO CHANGE for applicant data (teammates' entities): replace this whole property with a db
    // query projecting JobApplication + User + JobSeekerProfile + Job + ApplicationDocument (only the
    // logged-in employer's company jobs) into DashboardApplicantVM. Sample rows below are temporary.
    private static IQueryable<DashboardApplicantVM> Applicants => new List<DashboardApplicantVM>
    {
        new() { ApplicationID = 1, JobID = 1, JobTitle = "Software Developer", Name = "Ali Ahmad", Email = "ali@mail.com", Education = "Degree", YearOfExperience = 3, Location = "Kuala Lumpur", PreferredSalary = 4000, Skills = "C#, SQL", ApplicationDate = DateTime.Today.AddDays(-2), Status = "Pending", ResumeFile = "ali.pdf", Phone = "0123456789" },
        new() { ApplicationID = 2, JobID = 1, JobTitle = "Software Developer", Name = "Tan Mei Ling", Email = "mei@mail.com", Education = "Diploma", YearOfExperience = 1, Location = "Penang", PreferredSalary = 3000, Skills = "HTML, CSS", ApplicationDate = DateTime.Today.AddDays(-4), Status = "Shortlisted" },
        new() { ApplicationID = 3, JobID = 2, JobTitle = "Accountant", Name = "Raj Kumar", Email = "raj@mail.com", Education = "Degree", YearOfExperience = 5, Location = "Johor Bahru", PreferredSalary = 4500, Skills = "Excel", ApplicationDate = DateTime.Today.AddDays(-1), Status = "Rejected", Remarks = "Not enough fit." },
    }.AsQueryable();

    // ONLY PLACE TO CHANGE for vacancy data: replace with db.Jobs of this employer (Title, Vacancies)
    private static IQueryable<DashboardVacancyVM> JobVacancies => new List<DashboardVacancyVM>
    {
        new() { JobID = 1, Title = "Software Developer", Vacancies = 2 },
        new() { JobID = 2, Title = "Accountant", Vacancies = 1 },
    }.AsQueryable();

    private readonly ApplicantSmsNotifier sms = new();

    private void Notify(DashboardApplicantVM a, string status)
    {
        sms.Send(a.Phone, sms.BuildMessage(a.Name, a.JobTitle, status));
    }

    private static bool IsAjax(HttpRequest r) => r.Headers.XRequestedWith == "XMLHttpRequest";

    // GET: ApplicantDashboard/Vacancies (vacancy tracking)
    public IActionResult Vacancies()
    {
        var m = JobVacancies.ToList().Select(v =>
        {
            var a = Applicants.Where(a => a.JobID == v.JobID).ToList();
            v.Total = a.Count;
            v.Shortlisted = a.Count(x => x.Status == "Shortlisted");
            v.Approved = a.Count(x => x.Status == "Approved");
            v.Rejected = a.Count(x => x.Status == "Rejected");
            return v;
        });

        return View(m);
    }

    // GET: ApplicantDashboard/Index
    public IActionResult Index(int? jobId, string? status, string? name,
                               string? sort, string? dir, int page = 1)
    {
        // (1) Searching + Filtering ------------
        ViewBag.JobID  = jobId;
        ViewBag.Status = status = string.IsNullOrWhiteSpace(status) ? null : status;
        ViewBag.Name   = name = name?.Trim().ToLower() ?? "";

        var searched = Applicants
                       .Where(a => a.Name.ToLower().Contains(name) &&
                                   (jobId == null || a.JobID == jobId) &&
                                   (status == null || a.Status == status));

        // (2) Sorting --------------------------
        ViewBag.Sort = sort;
        ViewBag.Dir  = dir;

        Func<DashboardApplicantVM, object> fn = sort switch
        {
            "Name"       => a => a.Name,
            "Job"        => a => a.JobTitle,
            "Experience" => a => a.YearOfExperience,
            "Status"     => a => a.Status,
            _            => a => a.ApplicationDate,
        };

        var sorted = dir == "asc" ?
                     searched.OrderBy(fn) :
                     searched.OrderByDescending(fn);

        // (3) Paging ---------------------------
        if (page < 1)
        {
            return RedirectToAction(null, new { jobId, status, name, sort, dir, page = 1 });
        }

        var m = sorted.ToPagedList(page, 8);

        if (page > m.PageCount && m.PageCount > 0)
        {
            return RedirectToAction(null, new { jobId, status, name, sort, dir, page = m.PageCount });
        }

        if (IsAjax(Request))
        {
            return PartialView("_ApplicantList", m);
        }

        ViewBag.JobList = new SelectList(JobVacancies, "JobID", "Title", jobId);
        ViewBag.StatusList = new SelectList(Statuses, status);
        return View(m);
    }

    // GET: ApplicantDashboard/Details (applicant profile + evaluation)
    public IActionResult Details(int id)
    {
        var a = Applicants.FirstOrDefault(a => a.ApplicationID == id);

        if (a == null)
        {
            return RedirectToAction("Index");
        }

        ViewBag.Applicant = a;
        ViewBag.StatusList = new SelectList(Statuses);
        return View(new ApplicantEvaluateVM { ApplicationID = a.ApplicationID, Status = a.Status, Remarks = a.Remarks });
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
            // TODO DB (JobApplication = Module 7's entity), uncomment when DB.cs is ready:
            // var ja = db.JobApplications.Find(vm.ApplicationID);
            // ja.Status = vm.Status;
            // ja.Remarks = vm.Remarks?.Trim();
            // db.SaveChanges();
            Notify(a, vm.Status);

            TempData["Info"] = $"Application {a.ApplicationID} updated (waiting for database).";
            return RedirectToAction("Index");
        }

        ViewBag.Applicant = a;
        ViewBag.StatusList = new SelectList(Statuses);
        return View(vm);
    }

    // POST: ApplicantDashboard/UpdateStatus (Application Overview: Approve / Reject / Shortlist)
    [HttpPost]
    public IActionResult UpdateStatus(int id, string status)
    {
        var a = Applicants.FirstOrDefault(a => a.ApplicationID == id);

        if (a != null && Statuses.Contains(status))
        {
            // TODO DB: same update as in Details (find JobApplication, set Status, db.SaveChanges())
            // TODO DB: for "Approved", block when approved count >= Job.Vacancies
            Notify(a, status);
            TempData["Info"] = $"Application {id} marked {status} (waiting for database).";
        }

        return Redirect(Request.Headers.Referer.ToString());
    }

    // GET: ApplicantDashboard/ExportCsv
    public IActionResult ExportCsv(int? jobId)
    {
        var list = Applicants.Where(a => jobId == null || a.JobID == jobId);

        var bytes = ApplicantCsvExporter.Build(
            ["ApplicationID", "Job", "Name", "Email", "Experience", "Date", "Status"],
            list.Select(a => new[] { a.ApplicationID.ToString(), a.JobTitle, a.Name, a.Email,
                                     a.YearOfExperience.ToString(), a.ApplicationDate.ToString("yyyy-MM-dd"), a.Status }));

        return File(bytes, "text/csv", "applicants.csv");
    }

    // GET: ApplicantDashboard/ExportPdf
    public IActionResult ExportPdf(int? jobId)
    {
        var list = Applicants.Where(a => jobId == null || a.JobID == jobId);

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

        return download ?
               PhysicalFile(path, "application/pdf", Path.GetFileName(path)) :
               PhysicalFile(path, "application/pdf");
    }

    // Resumes are stored in wwwroot/resumes (TODO Module 7: upload saves here, ApplicationDocument.FilePath)
    private string? ResumePath(string? file)
    {
        if (string.IsNullOrWhiteSpace(file)) return null;

        var path = Path.Combine(en.WebRootPath, "resumes", Path.GetFileName(file));
        return System.IO.File.Exists(path) ? path : null;
    }
}
