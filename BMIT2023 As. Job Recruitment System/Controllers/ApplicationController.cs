using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Mail;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class ApplicationController(DB db, IWebHostEnvironment en, IConfiguration cf) : Controller
{
    private string userId => db.Users
        .Where(u => User.Identity.Name == u.Email)
        .Select(u => u.Id)
        .FirstOrDefault() ?? "SEED-JS-001";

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
                (filter.JobTitle.IsNullOrEmpty() || ja.Job.Title.Contains(filter.JobTitle)) &&
                (filter.CompanyName.IsNullOrEmpty() || ja.Job.Company.CompanyName.Contains(filter.CompanyName)) &&
                (filter.Status.IsNullOrEmpty() || ja.Status == filter.Status) &&
                (!filter.Before.HasValue || DateOnly.FromDateTime(ja.Date) >= filter.Before) &&
                (!filter.After.HasValue || DateOnly.FromDateTime(ja.Date) <= filter.After)
            );
        var sorted = (filter.Dir == "asc") ? filtered.OrderBy(fn) : filtered.OrderByDescending(fn);

        // Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        var historyInfo = new HistoryInfo
        {
            Applications = paged
        };

        if (Request.IsAjax())
        {
            return PartialView("_HistoryCards", historyInfo);
        }
        return View(historyInfo);
    }

    public IActionResult ApplicationAdd(string jobId)
    {
        var user = db.JobSeekers
            .Include(js => js.Address)
            .FirstOrDefault(js => js.Id == userId);

        var job = db.Jobs
            .Include(j => j.Company)
            .FirstOrDefault(j => j.Id == jobId);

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
                PhoneNumber = user.Phone.Substring(4),
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,

                Address = user.Address.Address1,
                City = user.Address.City,
                PostalCode = user.Address.PostalCode,
                State = user.Address.FirstLevelDivision,
                Country = user.Address.Country
            }
        };

        return View(prefill);
    }

    [HttpPost]
    public IActionResult ApplicationAdd(ApplicationInfo info, string jobId)
    {
        var applicantInfo = info.ApplicantInfo;

        var user = db.JobSeekers
            .Where(js => userId == js.Id)
            .FirstOrDefault();

        var job = db.Jobs
            .Include(j => j.Company)
            .FirstOrDefault(j => j.Id == jobId);

        info.Job = new Job
        {
            Title = job.Title,
            Description = job.Description,
            SalaryMin = job.SalaryMin,
            SalaryMax = job.SalaryMax,
            Location = job.Location,
            Company = job.Company
        };

        if (!ModelState.IsValid) return View(info);

        var path = Path.Combine(en.WebRootPath, "uploads", Guid.NewGuid().ToString() + "-" + applicantInfo.Resume.FileName);
        using var stream = System.IO.File.Create(path);
        applicantInfo.Resume.CopyTo(stream);

        db.JobApplications.Add(new()
        {
            Id = $"JA-{Guid.NewGuid()}",
            Date = DateTime.Now,
            Status = "Submitted",
            YearsOfExperience = applicantInfo.YearOfExperience,
            HighestEducation = applicantInfo.HighestEducation,
            ExpectedSalary = (decimal)applicantInfo.Salary,
            Remarks = "",
            UserId = userId,
            JobId = jobId,
        });
        db.SaveChanges();

        TempData["ApplicationSuccess"] = "You have successfully applied for the job.";
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(user!.Email));
        mail.Subject = "Application Success";
        mail.Body = $@"
            Dear {user!.LastName},
            
            You have successfully apply for {job.Title} posted by {job.Company.CompanyName}!
        ";

        SendEmail(mail);
        return RedirectToAction("Index", "JobSearch");
    }
    public void SendEmail(MailMessage mail)
    {
        string user = cf["Smtp:User"] ?? "";
        string pass = cf["Smtp:Pass"] ?? "";
        string name = cf["Smtp:Name"] ?? "";
        string host = cf["Smtp:Host"] ?? "";
        int port = cf.GetValue<int>("Smtp:Port");

        mail.From = new MailAddress(user, name);

        using var smtp = new SmtpClient
        {
            Host = host,
            Port = port,
            EnableSsl = true,
            Credentials = new NetworkCredential(user, pass)
        };
        smtp.Send(mail);
    }
    public IActionResult CheckDate(DateTime? before, DateTime? after)
    {
        if (!before.HasValue || !after.HasValue) return Json(true);

        return Json(before.Value <= after.Value);
    }
    public IActionResult CheckYoE(int YoE, DateTime DoB) => Json((DateTime.Today.Year - DoB.Year) > YoE);
}
