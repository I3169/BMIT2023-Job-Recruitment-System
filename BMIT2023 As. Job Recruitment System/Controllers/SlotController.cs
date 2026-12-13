using System.Security.Claims;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BMIT2023_As._Job_Recruitment_System.Controllers
{
    // Restrict slot management to employers.
    [Authorize(Roles = "Employer")]
    public class SlotController : Controller
    {
        private readonly DB db;

        public SlotController(DB db)
        {
            this.db = db;
        }

        // GET: Slot/Index  (the employer's own slots)
        public IActionResult Index()
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            var model = db.InterviewSlots
                .Where(s => s.CompanyId == companyId)
                .OrderBy(s => s.StartDateTime)
                .ToList();

            return View(model);
        }

        // GET: Slot/Create
        [HttpGet]
        public IActionResult Create()
        {
            var vm = new SlotVM
            {
                StartDateTime = DateTime.Today.AddDays(1).AddHours(9),                 // tomorrow 09:00
                EndDateTime = DateTime.Today.AddDays(1).AddHours(9).AddMinutes(30),  // 09:30
                InterviewType = "Online"
            };

            ViewBag.ModeList = new SelectList(new[] { "Online", "On-site" });
            return View(vm);
        }

        // POST: Slot/Create

        // POST: Slot/Create
        [HttpPost]
        public IActionResult Create(SlotVM vm)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var today = DateTime.Today;

            // 1. Validate interview type
            if (vm.InterviewType != "Online" &&
                vm.InterviewType != "On-site")
            {
                ModelState.AddModelError("InterviewType",
                    "Please select a valid interview type.");
            }

            // 2. Validate start date
            if (vm.StartDateTime < today.AddDays(1) ||
                vm.StartDateTime >= today.AddDays(31))
            {
                ModelState.AddModelError("StartDateTime",
                    "Start must be within the next 30 days.");
            }

            // 3. Validate interview duration
            if (vm.EndDateTime - vm.StartDateTime < TimeSpan.FromMinutes(15) ||
                vm.EndDateTime - vm.StartDateTime > TimeSpan.FromHours(2))
            {
                ModelState.AddModelError("EndDateTime",
                    "End must be 15 minutes to 2 hours after start.");
            }

            // 4. Validate required information
            if (vm.InterviewType == "Online" &&
                string.IsNullOrWhiteSpace(vm.MeetingLink))
            {
                ModelState.AddModelError("MeetingLink",
                    "Meeting link is required for online interviews.");
            }

            if (vm.InterviewType == "Online" && !string.IsNullOrWhiteSpace(vm.MeetingLink) &&
                (!Uri.TryCreate(vm.MeetingLink, UriKind.Absolute, out var link) ||
                 link.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(link.Host)))
            {
                ModelState.AddModelError("MeetingLink", "Enter a valid HTTPS meeting link.");
            }

            if (vm.InterviewType == "On-site" &&
                string.IsNullOrWhiteSpace(vm.Location))
            {
                ModelState.AddModelError("Location",
                    "Location is required for on-site interviews.");
            }

            // 5. Save only if all validation passes
            if (ModelState.IsValid)
            {
                // Prevent simultaneous requests from creating overlapping slots.
                using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
                // Check whether the new slot overlaps with existing slots
                bool clash = db.InterviewSlots.Any(s =>
                    s.CompanyId == companyId &&
                    vm.StartDateTime < s.EndDateTime &&
                    s.StartDateTime < vm.EndDateTime);

                if (clash)
                {
                    ModelState.AddModelError("StartDateTime",
                        "This overlaps with another slot you created.");
                }
                else
                {
                    db.InterviewSlots.Add(new InterviewSlot
                    {
                        SlotId = Guid.NewGuid().ToString(),
                        CompanyId = companyId,
                        StartDateTime = vm.StartDateTime,
                        EndDateTime = vm.EndDateTime,
                        InterviewType = vm.InterviewType,
                        // Location = vm.Location,
                        // MeetingLink = vm.MeetingLink,
                        // Store only the details for the selected interview type.
                        Location = vm.InterviewType == "On-site" ? vm.Location?.Trim() : null,
                        MeetingLink = vm.InterviewType == "Online" ? vm.MeetingLink?.Trim() : null,
                        Status = "Available"
                    });

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["Info"] = "Slot created.";
                    return RedirectToAction("Index");
                }
            }

            // 6. Return the form with validation errors
            ViewBag.ModeList = new SelectList(
                new[] { "Online", "On-site" });

            return View(vm);
        }


        // POST: Slot/Delete/5
        [HttpPost]
        public IActionResult Delete(string id)
        {
            string companyId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            // Only the owner can delete their own slot
            var slot = db.InterviewSlots.FirstOrDefault(s => s.SlotId == id && s.CompanyId == companyId);

            if (slot == null)
            {
                TempData["Info"] = "Slot not found.";
            }
            else if (slot.Status == "Booked")
            {
                TempData["Info"] = "A booked slot cannot be deleted. Cancel the interview first.";
            }
            else if (db.Interviews.Any(i => i.SlotId == id))
            {
                TempData["Info"] = "This slot has interview history and cannot be deleted.";
            }
            else
            {
                db.InterviewSlots.Remove(slot);
                db.SaveChanges();
                transaction.Commit();
                TempData["Info"] = "Slot deleted.";
            }

            return RedirectToAction("Index");
        }
    }
}