using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Controllers
{
    // Restrict vacancy management to employers.
    [Authorize(Roles = "Employer")]
    public class JobPostingController : Controller
    {
        private readonly DB db;

        public JobPostingController(DB db)
        {
            this.db = db;
        }

        private void LoadLists()
        {
            ViewBag.IndustryList = new SelectList(db.Industries.OrderBy(i => i.Name), "Id", "Name");
            // Categories are filtered by the selected industry.
            ViewBag.CategoryList = db.Categories.OrderBy(c => c.Name).ToList();
            ViewBag.TagList = db.Tags.OrderBy(t => t.Name).ToList();
        }

        // Shared validation used by both Create and Edit
        private void ValidateJob(JobPostingVM job)
        {
            if (!db.Categories.Any(c => c.Id == job.CategoryId && c.IndustryId == job.IndustryId))
                ModelState.AddModelError(nameof(job.CategoryId), "Select a category in the chosen industry.");

            // Coordinates are optional, but must be supplied as a valid pair.
            if (job.Latitude.HasValue != job.Longitude.HasValue ||
                (job.Latitude.HasValue && (!double.IsFinite(job.Latitude.Value) ||
                    !double.IsFinite(job.Longitude!.Value) || job.Latitude.Value is < -90 or > 90 ||
                    job.Longitude.Value is < -180 or > 180 ||
                    (job.Latitude.Value == 0 && job.Longitude.Value == 0))))
                ModelState.AddModelError(nameof(job.Latitude), "Enter valid latitude and longitude, or leave both blank.");

            if (job.SalaryMin < 0)
            {
                ModelState.AddModelError("SalaryMin",
                    "Minimum salary cannot be negative.");
            }

            if (job.SalaryMax < job.SalaryMin)
            {
                ModelState.AddModelError("SalaryMax",
                    "Maximum salary must be greater than or equal to minimum salary.");
            }

            if (job.SalaryMax > 1_000_000)
            {
                ModelState.AddModelError("SalaryMax",
                    "Maximum salary is too large.");
            }

            if (job.Vacancies <= 0)
            {
                ModelState.AddModelError("Vacancies",
                    "At least one vacancy is required.");
            }

            if (job.Vacancies > 1000)
            {
                ModelState.AddModelError("Vacancies",
                    "Vacancies cannot exceed 1000.");
            }
        }

        private bool CanActivate(string companyId, DateTime now, DateTime utcNow)
        {
            int limit = db.PostingLimit(companyId, utcNow);
            if (limit <= 0)
            {
                TempData["Info"] = "An active subscription is required to publish a vacancy.";
                return false;
            }

            if (db.ActivePostingCount(companyId, now) >= limit)
            {
                TempData["Info"] = "Your active job posting limit has been reached. Close a job or wait for a slot.";
                return false;
            }
            return true;
        }

        // GET: JobPosting/Index  (employer's own vacancy listing)
        public IActionResult Index()
        {
            // int companyId = 1; // TEMP
            // Use the signed-in employer, not a test company.
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var model = db.Jobs
                .Include(j => j.JobApplication)
                .Where(j => j.CompanyId == companyId)
                .OrderByDescending(j => j.PostedDate)
                .ToList();

            ViewBag.PostingLimit = db.PostingLimit(companyId, DateTime.UtcNow);
            ViewBag.ActivePostings = db.ActivePostingCount(companyId, DateTime.Now);
            ViewBag.IsPremium = db.Subscriptions.PremiumCompanyIds(DateTime.UtcNow).Contains(companyId);
            return View(model);
        }

        // GET: JobPosting/Create
        [HttpGet]
        public IActionResult Create()
        {
            LoadLists();
            return View(new JobPostingVM());
        }

        // POST: JobPosting/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(JobPostingVM vm, string[]? selectedTagIds)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            selectedTagIds ??= Array.Empty<string>();

            ValidateJob(vm);

            if (ModelState.IsValid)
            {
                // Bind only editable fields; system values are assigned here.
                var job = new Job
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = vm.Title.Trim(),
                    Description = vm.Description.Trim(),
                    Requirements = vm.Requirements.Trim(),
                    SalaryMin = vm.SalaryMin,
                    SalaryMax = vm.SalaryMax,
                    Location = vm.Location.Trim(),
                    Latitude = vm.Latitude,
                    Longitude = vm.Longitude,
                    Vacancies = vm.Vacancies,
                    JobType = vm.JobType.Trim(),
                    CategoryId = vm.CategoryId
                };
                // System-controlled values
                job.CompanyId = companyId;
                job.PostedDate = DateTime.Now;
                job.ExpiryDate = DateTime.Now.AddDays(30);
                job.Status = "Draft";
                job.ViewCount = 0;
                job.Tag = db.Tags.Where(t => selectedTagIds.Contains(t.Id)).ToList();

                db.Jobs.Add(job);
                db.SaveChanges();

                TempData["Info"] = "Job posting created successfully.";
                return RedirectToAction("Index");
            }

            LoadLists();
            ViewBag.SelectedTagIds = selectedTagIds;
            return View(vm);
        }

        // GET: JobPosting/Edit/5
        [HttpGet]
        public IActionResult Edit(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var job = db.Jobs.Include(j => j.Tag).Include(j => j.Category)
                .FirstOrDefault(j => j.Id == id && j.CompanyId == companyId);

            if (job == null) return NotFound();

            LoadLists();
            ViewBag.SelectedTagIds = job.Tag.Select(t => t.Id).ToArray();
            return View(new JobPostingVM
            {
                Id = job.Id,
                Title = job.Title,
                Description = job.Description,
                Requirements = job.Requirements,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Location = job.Location,
                Vacancies = job.Vacancies,
                // Treat legacy (0, 0) as unset for the local job map.
                Latitude = job.Latitude == 0 && job.Longitude == 0 ? null : job.Latitude,
                Longitude = job.Latitude == 0 && job.Longitude == 0 ? null : job.Longitude,
                JobType = job.JobType,
                IndustryId = job.Category?.IndustryId ?? "",
                CategoryId = job.CategoryId ?? ""
            });
        }

        // POST: JobPosting/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, JobPostingVM input, string[]? selectedTagIds)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            selectedTagIds ??= Array.Empty<string>();

            var job = db.Jobs
                .Include(j => j.Tag)
                .FirstOrDefault(j => j.Id == id && j.CompanyId == companyId);

            if (job == null)
            {
                return NotFound();
            }

            ValidateJob(input);

            if (ModelState.IsValid)
            {
                job.Title = input.Title;
                job.Description = input.Description;
                job.Requirements = input.Requirements;
                job.SalaryMin = input.SalaryMin;
                job.SalaryMax = input.SalaryMax;
                job.Location = input.Location;
                job.Latitude = input.Latitude;
                job.Longitude = input.Longitude;
                job.Vacancies = input.Vacancies;

                // job.IndustryId = input.IndustryId;
                // Industry comes from Category; no duplicate FK.
                job.CategoryId = input.CategoryId;
                job.JobType = input.JobType.Trim();
                job.Tag.Clear();
                job.Tag.AddRange(db.Tags.Where(t => selectedTagIds.Contains(t.Id)));

                db.SaveChanges();

                TempData["Info"] = "Job posting updated successfully.";
                return RedirectToAction("Index");
            }

            input.Id = id;
            LoadLists();
            ViewBag.SelectedTagIds = selectedTagIds;
            return View(input);
        }

        // POST: JobPosting/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var job = db.Jobs.FirstOrDefault(j =>
                j.Id == id && j.CompanyId == companyId);

            if (job == null)
            {
                TempData["Info"] = "Job posting not found.";
                return RedirectToAction("Index");
            }

            if (db.JobApplications.Any(a => a.JobId == id))
            {
                TempData["Info"] = "This job has applications and cannot be deleted. Close it instead.";
                return RedirectToAction("Index");
            }

            db.Jobs.Remove(job);
            db.SaveChanges();

            TempData["Info"] = "Job posting deleted successfully.";
            return RedirectToAction("Index");
        }

        // POST: JobPosting/Publish/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Publish(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            // Keep the slot check and publication in one transaction.
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            var job = db.Jobs.FirstOrDefault(j =>
                j.Id == id && j.CompanyId == companyId);

            if (job == null)
                return NotFound();

            if (job.Status == "Draft")
            {
                if (job.CategoryId == null)
                {
                    TempData["Info"] = "Select a category before publishing.";
                    return RedirectToAction("Edit", new { id });
                }
                // job.Status = "Published";
                // Use Active across job posting, search and admin.
                if (!CanActivate(companyId, now, utcNow))
                    return RedirectToAction("Index");
                job.Status = "Active";
                job.PostedDate = now;
                job.ExpiryDate = now.AddDays(30);
                db.SaveChanges();
                transaction.Commit();

                TempData["Info"] = "Job published successfully.";
            }

            return RedirectToAction("Index");
        }

        // POST: JobPosting/Close/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Close(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var job = db.Jobs.FirstOrDefault(j =>
                j.Id == id && j.CompanyId == companyId);

            if (job == null)
                return NotFound();

            // if (job.Status == "Published")
            // Use the shared vacancy status.
            if (job.EffectiveJobStatus(DateTime.Now) == "Active")
            {
                job.Status = "Closed";
                db.SaveChanges();

                TempData["Info"] = "Job closed successfully.";
            }

            return RedirectToAction("Index");
        }

        // POST: JobPosting/Reopen/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reopen(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            // Keep the slot check and publication in one transaction.
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            var job = db.Jobs.FirstOrDefault(j =>
                j.Id == id && j.CompanyId == companyId);

            if (job == null)
                return NotFound();

            if (job.Status == "Closed")
            {
                if (job.ExpiryDate > now)
                {
                    if (job.CategoryId == null)
                    {
                        TempData["Info"] = "Select a category before reopening.";
                        return RedirectToAction("Edit", new { id });
                    }
                    if (!CanActivate(companyId, now, utcNow))
                        return RedirectToAction("Index");
                    job.Status = "Active";
                    TempData["Info"] = "Job reopened successfully.";
                }
                else
                {
                    job.Status = "Expired";
                    TempData["Info"] = "This job has already expired. You can renew it instead.";
                }

                db.SaveChanges();
                transaction.Commit();
            }

            return RedirectToAction("Index");
        }

        // POST: JobPosting/Renew/5  (expired job -> published for another 30 days)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Renew(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            // Keep the slot check and publication in one transaction.
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            var job = db.Jobs.FirstOrDefault(j =>
                j.Id == id && j.CompanyId == companyId);

            if (job == null)
                return NotFound();

            if (job.EffectiveJobStatus(now) == "Expired" ||
                (job.Status == "Closed" && job.ExpiryDate <= now))
            {
                if (job.CategoryId == null)
                {
                    TempData["Info"] = "Select a category before renewing.";
                    return RedirectToAction("Edit", new { id });
                }
                // job.Status = "Published";
                // Use Active across job posting, search and admin.
                if (!CanActivate(companyId, now, utcNow))
                    return RedirectToAction("Index");
                job.Status = "Active";
                job.ExpiryDate = now.AddDays(30);
                db.SaveChanges();
                transaction.Commit();

                TempData["Info"] = "Job renewed for another 30 days.";
            }

            return RedirectToAction("Index");
        }

        // GET: JobPosting/Details/5  (employer view, no view counting)
        public IActionResult Details(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var job = db.Jobs
                // .Include(j => j.Industry)
                // Industry is obtained through Category.
                .Include(j => j.Category).ThenInclude(c => c!.Industry)
                .Include(j => j.Tag)
                .Include(j => j.JobApplication)
                .FirstOrDefault(j => j.Id == id && j.CompanyId == companyId);

            if (job == null)
            {
                return NotFound();
            }

            return View(job);
        }

        // GET: JobPosting/ViewJob/5  (public view, only active jobs, counts views)
        // Allow public vacancy details.
        [AllowAnonymous]
        public IActionResult ViewJob(string id)
        {
            // var job = db.Jobs.Include(j => j.Category).ThenInclude(c => c!.Industry)
            //     .Include(j => j.Tag).FirstOrDefault(j => j.Id == id && j.Status == "Published" && j.ExpiryDate > DateTime.Now && !j.Company.IsBlocked);
            // Reuse the shared active vacancy query.
            var job = db.AvailableJobs(DateTime.Now, DateTime.UtcNow)
                .Include(j => j.Category).ThenInclude(c => c!.Industry)
                .Include(j => j.Tag)
                .FirstOrDefault(j => j.Id == id);

            if (job == null)
            {
                return NotFound();
            }

            ViewBag.IsPremium = db.Subscriptions.PremiumCompanyIds(DateTime.UtcNow).Contains(job.CompanyId);
            job.ViewCount++;
            db.SaveChanges();

            return View(job);
        }
    }
}