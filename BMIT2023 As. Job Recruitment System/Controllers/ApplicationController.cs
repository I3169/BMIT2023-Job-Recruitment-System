using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net.Mail;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// public class ApplicationController(DB db, IWebHostEnvironment en, IConfiguration cf) : Controller
// Require a job seeker and reuse Helper for email.
[Authorize(Roles = "JobSeeker")]

public class ApplicationController(DB db, IWebHostEnvironment en, Helper hp) : Controller
{
    // private string userId => db.Users
    //     .Where(u => User.Identity.Name == u.Email)
    //     .Select(u => u.Id)
    //     .FirstOrDefault() ?? "SEED-JS-001";
    // Use the signed-in user, not a seed account.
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
                // Treat older Submitted records as Pending without updating them.
                (filter.Status.IsNullOrEmpty() || ja.Status == filter.Status ||
                    (filter.Status == "Pending" && ja.Status == "Submitted")) &&
                (!filter.Before.HasValue || DateOnly.FromDateTime(ja.Date) >= filter.Before) &&
                (!filter.After.HasValue || DateOnly.FromDateTime(ja.Date) <= filter.After)
            );
        var sorted = (filter.Dir == "asc") ? filtered.OrderBy(fn) : filtered.OrderByDescending(fn);

        // Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        // Load interviews for the displayed applications only.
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

        // if (user == null || job == null || job.Status == "Draft") return NotFound();
        // Accept applications only for active vacancies.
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
                // PhoneNumber = user.Phone.Substring(4),
                // Handle missing phone numbers and optional country prefix.
                PhoneNumber = user.Phone?.StartsWith("+60") == true ? user.Phone[3..].Trim() : user.Phone,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,

                // Address = user.Address.Address1,
                // City = user.Address.City,
                // PostalCode = user.Address.PostalCode,
                // State = user.Address.FirstLevelDivision,
                // Country = user.Address.Country
                // Allow an incomplete address.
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

        // Prevent duplicate applications and validate uploads.
        if (db.JobApplications.Any(a => a.UserId == userId && a.JobId == jobId))
            ModelState.AddModelError(string.Empty, "You have already applied for this job.");
        // if (job.ExpiryDate <= DateTime.Now || job.Status is "Closed" or "Expired" || job.Company.IsBlocked)
        // Recheck availability and subscription on submission.
        if (!db.AvailableJobs(DateTime.Now, DateTime.UtcNow).Any(j => j.Id == jobId))
            ModelState.AddModelError(string.Empty, "This job is no longer accepting applications.");
        // A saved profile resume is an alternative to a new upload.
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
        // var extension = Path.GetExtension(resume?.FileName ?? "").ToLowerInvariant();
        // if (resume == null || resume.Length == 0 || resume.Length > 10 * 1024 * 1024 ||
        //     extension is not (".pdf" or ".doc" or ".docx"))
        //     ModelState.AddModelError("ApplicantInfo.Resume", "Upload a PDF or Word document up to 10 MB.");
        // else
        // {
        //     using var input = resume.OpenReadStream();
        //     var header = new byte[8];
        //     int count = input.ReadAtLeast(header, header.Length, throwIfEndOfStream: false);
        //     bool matches = extension switch
        //     {
        //         ".pdf" => count >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
        //         ".doc" => count >= 8 && header.AsSpan().SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }),
        //         ".docx" => count >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
        //         _ => false
        //     };
        //     if (!matches) ModelState.AddModelError("ApplicantInfo.Resume", "The document format does not match its extension.");
        // }
        var extension = Path.GetExtension(resume?.FileName ?? "").ToLowerInvariant();
        // Reuse the document checks for profile and application resumes.
        var resumeError = hp.ValidateResume(resume);
        if (resumeError != "") ModelState.AddModelError("ApplicantInfo.Resume", resumeError);
        if (!double.IsFinite(applicantInfo.Salary) || applicantInfo.Salary < 0 || applicantInfo.Salary > 99999999.99)
            ModelState.AddModelError("ApplicantInfo.Salary", "Enter a valid expected salary.");
        if (applicantInfo.YearOfExperience < 0)
            ModelState.AddModelError("ApplicantInfo.YearOfExperience", "Experience cannot be negative.");
        if (!ModelState.IsValid) return View(info);

        // var path = Path.Combine(en.WebRootPath, "uploads", Guid.NewGuid().ToString() + "-" + applicantInfo.Resume.FileName);
        // using var stream = System.IO.File.Create(path);
        // applicantInfo.Resume.CopyTo(stream);
        //
        // db.JobApplications.Add(new()
        // {
        //     Id = $"JA-{Guid.NewGuid()}",
        //     Date = DateTime.Now,
        //     Status = "Submitted",
        //     YearsOfExperience = applicantInfo.YearOfExperience,
        //     HighestEducation = applicantInfo.HighestEducation,
        //     ExpectedSalary = (decimal)applicantInfo.Salary,
        //     Remarks = "",
        //     UserId = userId,
        //     JobId = jobId,
        // });
        // db.SaveChanges();
        // Link the resume to the application and store it privately.
        // Store new uploads outside wwwroot; employer access is checked by ApplicationDocument.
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
                // Status = "Submitted",
                // Match the employer dashboard.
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
        // Keep the saved application even if email fails.
        try
        {
            using var mail = new MailMessage();
            mail.To.Add(new MailAddress(user!.Email));
            mail.Subject = "Application Success";
            mail.Body = $@"
            Dear {user!.LastName},
            
            You have successfully apply for {job.Title} posted by {job.Company.CompanyName}!
        ";

            // SendEmail(mail);
            // Redundant email code; refer to Helper.SendEmailAsync.
            await hp.SendEmailAsync(mail);
        }
        catch (Exception) { TempData["Info"] = "Application saved, but confirmation email could not be sent."; }
        return RedirectToAction("Index", "JobSearch");
    }
    // public void SendEmail(MailMessage mail)
    // {
    //     string user = cf["Smtp:User"] ?? "";
    //     string pass = cf["Smtp:Pass"] ?? "";
    //     string name = cf["Smtp:Name"] ?? "";
    //     string host = cf["Smtp:Host"] ?? "";
    //     int port = cf.GetValue<int>("Smtp:Port");
    //
    //     mail.From = new MailAddress(user, name);
    //
    //     using var smtp = new SmtpClient
    //     {
    //         Host = host,
    //         Port = port,
    //         EnableSsl = true,
    //         Credentials = new NetworkCredential(user, pass)
    //     };
    //     smtp.Send(mail);
    // }
    // Redundant SMTP method; refer to Helper.SendEmailAsync.
    public IActionResult CheckDate(DateTime? before, DateTime? after)
    {
        if (!before.HasValue || !after.HasValue) return Json(true);

        return Json(before.Value <= after.Value);
    }
    public IActionResult CheckYoE(int YoE, DateTime DoB) => Json((DateTime.Today.Year - DoB.Year) > YoE);
}
