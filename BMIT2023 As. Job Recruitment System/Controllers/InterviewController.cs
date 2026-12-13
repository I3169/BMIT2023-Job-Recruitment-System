using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Net;
using System.Data;
using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BMIT2023_As._Job_Recruitment_System.Controllers
{
    // Restrict interviews to employers and job seekers.
    [Authorize(Roles = "Employer,JobSeeker")]
    public class InterviewController : Controller
    {
        private readonly DB db;
        private readonly EmailService email;

        public InterviewController(DB db, EmailService email)
        {
            this.db = db;
            this.email = email;
        }

        public IActionResult Index()
        {
            return RedirectToAction("List");
        }

        // GET: Interview/SelectSlot?applicationId=...&employerId=...
        public IActionResult SelectSlot(string applicationId, string employerId)
        {
            // var available = db.Slots
            // Verify application ownership before listing slots.
            var application = db.JobApplications.Include(a => a.Job).ThenInclude(j => j.Company)
                .Include(a => a.JobSeeker).FirstOrDefault(a => a.Id == applicationId);
            if (application == null) return NotFound();
            if (!CanAccessApplication(application) || application.Job.CompanyId != employerId) return Forbid();
            if (!CanBook(application))
            {
                TempData["Info"] = "Only shortlisted, unblocked applicants can book an interview.";
                return RedirectToAction("List");
            }
            var existing = db.Interviews.FirstOrDefault(i => i.ApplicationId == applicationId && i.Status == "Scheduled");
            if (existing != null) return RedirectToAction("Detail", new { id = existing.InterviewId });

            var available = db.InterviewSlots
                .Where(s => s.CompanyId == employerId &&
                            s.Status == "Available" &&
                            s.StartDateTime > DateTime.Now)
                .OrderBy(s => s.StartDateTime)
                .ToList();

            ViewBag.ApplicationId = applicationId;
            return View(available);
        }

        [HttpPost]
        public async Task<IActionResult> Book(string applicationId, string slotId)
        {
            // using var transaction = await db.Database.BeginTransactionAsync();
            // Check application and slot in the same transaction to prevent duplicate bookings.
            JobApplication application;
            InterviewSlot slot;
            Interview iv;
            string? employerId = null;
            try
            {
                using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var selected = await db.JobApplications.Include(a => a.Job).ThenInclude(j => j.Company)
                    .Include(a => a.JobSeeker).FirstOrDefaultAsync(a => a.Id == applicationId);
                if (selected == null) return NotFound();
                application = selected;
                if (!CanAccessApplication(application)) return Forbid();
                employerId = application.Job.CompanyId;
                if (!CanBook(application))
                {
                    TempData["Info"] = "Only shortlisted, unblocked applicants can book an interview.";
                    return RedirectToAction("List");
                }
                var existing = await db.Interviews.FirstOrDefaultAsync(i =>
                    i.ApplicationId == applicationId && i.Status == "Scheduled");
                if (existing != null) return RedirectToAction("Detail", new { id = existing.InterviewId });

                // Find the selected slot
                var selectedSlot = await db.InterviewSlots.FindAsync(slotId);
                if (selectedSlot == null) return NotFound();
                slot = selectedSlot;
                if (slot.CompanyId != employerId) return Forbid();
                if (slot.StartDateTime <= DateTime.Now || slot.Status != "Available")
                {
                    TempData["Info"] = "This interview slot is no longer available.";
                    return RedirectToAction("SelectSlot", new { applicationId, employerId });
                }

                // Atomically reserve the slot
                int updated = await db.InterviewSlots
                    .Where(s => s.SlotId == slotId && s.CompanyId == employerId &&
                                s.Status == "Available" && s.StartDateTime > DateTime.Now)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Booked"));

                if (updated == 0)
                {
                    TempData["Info"] = "Sorry, this slot was just taken. Please choose another.";
                    return RedirectToAction("SelectSlot", new { applicationId, employerId });
                }

                // Create interview record
                iv = new Interview
                {
                    InterviewId = Guid.NewGuid().ToString(),
                    BookedAt = DateTime.Now,
                    ApplicationId = applicationId,
                    SlotId = slotId,
                    Status = "Scheduled"
                };
                db.Interviews.Add(iv);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                TempData["Info"] = "Unable to complete booking. Please try again.";
                return employerId == null ? RedirectToAction("List") :
                    RedirectToAction("SelectSlot", new { applicationId, employerId });
            }

            // Send confirmation only after the booking transaction finishes.
            string where = slot.InterviewType == "Online"
                // ? $"Meeting link: {slot.MeetingLink}"
                // : $"Location: {slot.Location}";
                // Encode meeting details before inserting them into HTML.
                ? $"Meeting link: {WebUtility.HtmlEncode(slot.MeetingLink)}"
                : $"Location: {WebUtility.HtmlEncode(slot.Location)}";

            string body =
                "<p>Your interview has been scheduled.</p>" +
                $"<p>Date: {slot.StartDateTime:dddd, dd MMM yyyy}<br/>" +
                $"Time: {slot.StartDateTime:HH:mm} - {slot.EndDateTime:HH:mm}<br/>" +
                $"Type: {slot.InterviewType}<br/>{where}</p>";

            string? error = null;

            try
            {
                await email.SendAsync(
                    // // Send confirmation email AFTER successful booking
                    // string to = "joeyy6769@gmail.com"; // TEMP
                    // Send confirmation to the actual applicant.
                    application.JobSeeker.Email, "Interview Confirmation", body);
            }
            catch (Exception)
            {
                // error = ex.GetBaseException().Message;
                // Do not expose SMTP exception details.
                error = "Email delivery failed.";
            }

            TempData["Info"] = error == null
                ? "Interview booked. A confirmation email has been sent."
                : "Interview booked, but the confirmation email could not be sent: " + error;

            return RedirectToAction("Detail",
                new { id = iv.InterviewId });
        }

        public IActionResult List()
        {
            // int companyId = 1;   // TEMP
            // Use the signed-in account, not a test company.
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            bool employer = User.IsInRole("Employer");
            var model = db.Interviews
                .Include(i => i.Slot)
                // .Where(i => i.Slot.CompanyId == companyId)
                // Show only interviews owned by the signed-in user.
                .Where(i => i.Slot.CompanyId == i.JobApplication.Job.CompanyId &&
                    (employer ? i.Slot.CompanyId == companyId : i.JobApplication.UserId == companyId))
                .OrderBy(i => i.Slot.StartDateTime)
                .ToList();
            return View(model);
        }

        public IActionResult Detail(string id)
        {
            var iv = db.Interviews.Include(i => i.Slot).Include(i => i.JobApplication).ThenInclude(a => a.Job)
                       .FirstOrDefault(i => i.InterviewId == id);
            if (iv == null) return RedirectToAction("List");
            // Check ownership before showing interview details.
            if (!CanAccessApplication(iv.JobApplication) || iv.Slot.CompanyId != iv.JobApplication.Job.CompanyId) return Forbid();
            return View(iv);
        }


        [HttpPost]
        // Only employers can complete their interviews.
        [Authorize(Roles = "Employer")]
        public IActionResult Complete(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var iv = db.Interviews.Include(i => i.Slot).FirstOrDefault(i =>
                // i.InterviewId == id);
                // Check company ownership.
                i.InterviewId == id && i.Slot.CompanyId == companyId &&
                i.JobApplication.Job.CompanyId == companyId);

            if (iv == null)
            {
                TempData["Info"] = "Interview not found.";
            }
            else if (iv.Status != "Scheduled")
            {
                TempData["Info"] =
                    "Only scheduled interviews can be completed.";
            }
            else if (iv.Slot.EndDateTime > DateTime.Now)
            {
                TempData["Info"] = "The interview has not ended yet.";
            }
            else
            {
                iv.Status = "Completed";
                db.SaveChanges();
                transaction.Commit();

                TempData["Info"] = "Interview marked as completed.";
            }

            return RedirectToAction("Detail", new { id });
        }



        [HttpPost]
        // Only employers can cancel their interviews.
        [Authorize(Roles = "Employer")]
        public IActionResult Cancel(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var iv = db.Interviews
                .Include(i => i.Slot)
                // .FirstOrDefault(i => i.InterviewId == id);
                // Check company ownership.
                .FirstOrDefault(i => i.InterviewId == id && i.Slot.CompanyId == companyId &&
                i.JobApplication.Job.CompanyId == companyId);

            if (iv == null)
            {
                TempData["Info"] = "Interview not found.";
            }
            else if (iv.Status != "Scheduled")
            {
                TempData["Info"] =
                    "Only scheduled interviews can be cancelled.";
            }
            else
            {
                iv.Status = "Cancelled";

                // Release the interview slot
                iv.Slot.Status = "Available";

                db.SaveChanges();
                transaction.Commit();

                TempData["Info"] = "Interview cancelled successfully.";
            }

            return RedirectToAction("Detail", new { id });
        }


        // GET: Interview/Calendar?month=2026-12
        [Authorize(Roles = "Employer")]
        public IActionResult Calendar(string? month)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var date = DateOnly.TryParse(month + "-01", out var parsed)
                     ? parsed : DateOnly.FromDateTime(DateTime.Today);

            if (date.Year < 2 || date.Year > 9998) date = DateOnly.FromDateTime(DateTime.Today);
            var min = new DateOnly(date.Year, date.Month, 1);
            var max = min.AddMonths(1);
            ViewBag.Min = min;

            var dict = new Dictionary<DateOnly, List<Interview>>();
            for (var d = min; d < max; d = d.AddDays(1))
                dict[d] = new List<Interview>();

            var minDt = min.ToDateTime(TimeOnly.MinValue);
            var maxDt = max.ToDateTime(TimeOnly.MinValue);

            var interviews = db.Interviews.Include(i => i.Slot)
                .Where(i => i.Slot.CompanyId == companyId && i.JobApplication.Job.CompanyId == companyId &&
                            i.Status != "Cancelled" &&
                            i.Slot.StartDateTime >= minDt && i.Slot.StartDateTime < maxDt)
                .ToList();

            foreach (var iv in interviews)
                dict[DateOnly.FromDateTime(iv.Slot.StartDateTime)].Add(iv);

            return View(dict);
        }
        // Existing applicants may still be interviewed after subscription expiry.
        private bool CanBook(JobApplication application) => application.Status == "Shortlisted" &&
            !application.Job.Company.IsBlocked && !application.JobSeeker.IsBlocked;

        // Reuse the application ownership check.
        private bool CanAccessApplication(JobApplication application)
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return id != null && (User.IsInRole("Employer") && application.Job.CompanyId == id ||
                User.IsInRole("JobSeeker") && application.UserId == id);
        }

    }
}