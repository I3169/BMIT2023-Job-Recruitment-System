using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net.Mail;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "JobSeeker")]

public class ApplicationController(DB db, IWebHostEnvironment en, Helper hp) : Controller
{
    private string userId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    [HttpGet]
    public IActionResult History(HistoryInfo info, int page = 1)
    {
        var filter = info.FilterInfo;

        // Filtering & Sorting
        Func<JobApplication, object> fn = filter.Sort switch
        {
            "Date" => ja => ja.Date,
            "Job Title" => ja => ja.Job.Title,
            "Company Name" => ja => ja.Job.Company.CompanyName,
            _ => ja => ja.Date
        };

        var filtered = db.JobApplications
            .Include(ja => ja.Job)
            .Include(ja => ja.Job.Company)
            .Where(ja => ja.JobSeeker.Id == userId &&
                (string.IsNullOrEmpty(filter.JobTitle) || ja.Job.Title.Contains(filter.JobTitle)) &&
                (string.IsNullOrEmpty(filter.CompanyName) || ja.Job.Company.CompanyName.Contains(filter.CompanyName)) &&
                (filter.Status.IsNullOrEmpty() || ja.Status == filter.Status ||
                    (filter.Status == "Pending" && ja.Status == "Submitted")) &&
                (!filter.Before.HasValue || DateOnly.FromDateTime(ja.Date) >= filter.Before) &&
                (!filter.After.HasValue || DateOnly.FromDateTime(ja.Date) <= filter.After)
            );
        var sorted = (filter.Dir == "asc") ? filtered.OrderBy(fn) : filtered.OrderByDescending(fn);

        // Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        var applicationIds = paged.Select(a => a.Id).ToList();
        ViewBag.Interviews = db.Interviews.Where(i => applicationIds.Contains(i.ApplicationId))
            .OrderByDescending(i => i.Status == "Scheduled").ThenByDescending(i => i.BookedAt)
            .ToList().GroupBy(i => i.ApplicationId).ToDictionary(g => g.Key, g => g.First());

        var historyInfo = new HistoryInfo
        {
            // Keep filters when paging.
            FilterInfo = filter,
            Applications = paged
        };

        if (Request.IsAjax())
        {
            return PartialView("_HistoryCards", historyInfo);
        }
        return View(historyInfo);
    }

    [HttpGet]
    public IActionResult ApplicationAdd(string jobId)
    {
        var user = db.JobSeekers
            .Include(js => js.Address)
            .FirstOrDefault(js => js.Id == userId);

        var job = db.Jobs
            .Include(j => j.Company)
            .FirstOrDefault(j => j.Id == jobId);

        if (user == null || job == null || !db.AvailableJobs(DateTime.Now, DateTime.UtcNow).Any(j => j.Id == jobId))
            return NotFound();

        var prefill = new ApplicationInfo
        {
            Job = new Job
            {
                Id = job.Id,
                Title = job.Title,
                Description = job.Description,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Location = job.Location,
                Company = job.Company
            },

            ApplicantInfo = new ApplicantInfo
            {
                FirstName = user!.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.Phone?.StartsWith("+60") == true ? user.Phone[3..].Trim() : user.Phone,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                Address = user.Address?.Address1,
                City = user.Address?.City,
                PostalCode = user.Address?.PostalCode,
                State = user.Address?.FirstLevelDivision,
                Country = user.Address?.Country
            }
        };

        ViewBag.HasProfileResume = hp.ProfileResumePath(en, user.ResumeFile) != null;
        return View(prefill);
    }

    [HttpPost]
    public async Task<IActionResult> ApplicationAdd(ApplicationInfo info, string jobId)
    {
        var applicantInfo = info.ApplicantInfo;
        if (applicantInfo == null) return BadRequest();

        var user = db.JobSeekers
            .Where(js => userId == js.Id)
            .FirstOrDefault();

        var job = db.Jobs
            .Include(j => j.Company)
            .FirstOrDefault(j => j.Id == jobId);

        if (user == null || job == null || job.Status == "Draft") return NotFound();

        info.Job = new Job
        {
            Id = job.Id,
            Title = job.Title,
            Description = job.Description,
            SalaryMin = job.SalaryMin,
            SalaryMax = job.SalaryMax,
            Location = job.Location,
            Company = job.Company
        };

        if (db.JobApplications.Any(a => a.UserId == userId && a.JobId == jobId))
            ModelState.AddModelError(string.Empty, "You have already applied for this job.");

        if (!db.AvailableJobs(DateTime.Now, DateTime.UtcNow).Any(j => j.Id == jobId))
            ModelState.AddModelError(string.Empty, "This job is no longer accepting applications.");

        var profilePath = hp.ProfileResumePath(en, user.ResumeFile);
        ViewBag.HasProfileResume = profilePath != null;
        var resume = applicantInfo.Resume;
        FileStream? profileStream = null;

        if (applicantInfo.UseProfileResume)
        {
            if (resume != null)
                ModelState.AddModelError("ApplicantInfo.Resume", "Choose either a new upload or your saved resume.");

            else if (profilePath != null)
            {
                try
                {
                    profileStream = System.IO.File.OpenRead(profilePath);
                    resume = new FormFile(profileStream, 0, profileStream.Length,
                        nameof(applicantInfo.Resume), "Resume" + Path.GetExtension(profilePath));
                }
                catch (IOException)
                {
                    profileStream?.Dispose();
                    profileStream = null;
                    ModelState.AddModelError("ApplicantInfo.Resume", "Saved resume is unavailable. Upload a new file.");
                }
                catch (UnauthorizedAccessException)
                {
                    profileStream?.Dispose();
                    profileStream = null;
                    ModelState.AddModelError("ApplicantInfo.Resume", "Saved resume is unavailable. Upload a new file.");
                }
            }
            else ModelState.AddModelError("ApplicantInfo.Resume", "Saved resume is unavailable. Upload a new file.");
        }
        using var savedResumeStream = profileStream;
        var extension = Path.GetExtension(resume?.FileName ?? "").ToLowerInvariant();
        // Reuse the document checks for profile and application resumes.
        var resumeError = hp.ValidateResume(resume);

        if (resumeError != "") ModelState.AddModelError("ApplicantInfo.Resume", resumeError);

        if (!double.IsFinite(applicantInfo.Salary) || applicantInfo.Salary < 0 || applicantInfo.Salary > 99999999.99)
            ModelState.AddModelError("ApplicantInfo.Salary", "Enter a valid expected salary.");

        if (applicantInfo.YearOfExperience < 0)
            ModelState.AddModelError("ApplicantInfo.YearOfExperience", "Experience cannot be negative.");
        // Validate against the saved date of birth, not the posted read-only field.
        else if (!ValidExperience(applicantInfo.YearOfExperience, user.DateOfBirth))
            ModelState.AddModelError("ApplicantInfo.YearOfExperience", "Experience cannot exceed your age.");

        if (!ModelState.IsValid) return View(info);

        var folder = Path.Combine(en.ContentRootPath, "App_Data", "application-documents");
        Directory.CreateDirectory(folder);
        var file = Guid.NewGuid().ToString() + extension;
        var path = Path.Combine(folder, file);
        var applicationId = $"JA-{Guid.NewGuid()}";
        try
        {
            using (var stream = System.IO.File.Create(path))
                await resume!.CopyToAsync(stream);

            db.JobApplications.Add(new()
            {
                Id = applicationId,
                Date = DateTime.Now,
                Status = "Pending",
                YearsOfExperience = applicantInfo.YearOfExperience,
                HighestEducation = applicantInfo.HighestEducation,
                ExpectedSalary = (decimal)applicantInfo.Salary,
                Remarks = "",
                UserId = userId,
                JobId = jobId,
            });
            db.ApplicationDocuments.Add(new()
            {
                Id = Guid.NewGuid().ToString(),
                ApplicationId = applicationId,
                DocumentName = Path.GetFileName(resume.FileName),
                DocumentType = "Resume",
                FilePath = file,
                UploadedDate = DateTime.Now
            });
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            System.IO.File.Delete(path);
            ModelState.AddModelError(string.Empty, "Application could not be saved. Please check your application history and try again.");
            return View(info);
        }
        catch (IOException)
        {
            System.IO.File.Delete(path);
            ModelState.AddModelError(string.Empty, "The document could not be saved. Please try again.");
            return View(info);
        }

        TempData["ApplicationSuccess"] = "You have successfully applied for the job.";
        try
        {
            using var mail = new MailMessage();
            mail.To.Add(new MailAddress(user!.Email));
            mail.Subject = "Application Success";
            mail.Body = $@"
            Dear {user!.LastName},
            
            You have successfully apply for {job.Title} posted by {job.Company.CompanyName}!
            ";
            await hp.SendEmailAsync(mail);
        }
        catch (Exception) { TempData["Info"] = "Application saved, but confirmation email could not be sent."; }
        return RedirectToAction("Index", "JobSearch");
    }
    // Keep the remote validation actions referenced by ApplicationVM.
    [HttpGet]
    public IActionResult CheckDate([FromQuery(Name = "FilterInfo.Before")] DateOnly? before,
        [FromQuery(Name = "FilterInfo.After")] DateOnly? after)
        => Json(!before.HasValue || !after.HasValue || before.Value <= after.Value);

    [HttpGet]
    public IActionResult CheckYoE([FromQuery(Name = "ApplicantInfo.YearOfExperience")] int experience)
    {
        var user = db.JobSeekers.Find(userId);
        if (user == null) return NotFound();
        return Json(ValidExperience(experience, user.DateOfBirth));
    }

    private static bool ValidExperience(int experience, DateTime? birthDate)
    {
        if (experience < 0) return false;
        if (!birthDate.HasValue) return true;
        var today = DateTime.Today;
        var age = today.Year - birthDate.Value.Year;
        if (birthDate.Value.Date > today.AddYears(-age)) age--;
        return experience <= age;
    }
}
