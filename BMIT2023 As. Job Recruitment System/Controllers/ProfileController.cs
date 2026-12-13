using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[Authorize(Roles = "JobSeeker")]
public class ProfileController(DB db, Helper hp, IWebHostEnvironment en) : Controller
{
    private string? Uid => User.FindFirstValue(ClaimTypes.NameIdentifier);

    public IActionResult Index()
    {
        var user = db.JobSeekers.AsNoTracking().Include(u => u.Address)
            .Include(u => u.Education).Include(u => u.Experience).Include(u => u.Tag)
            .AsSplitQuery().FirstOrDefault(u => u.Id == Uid);
        return user == null ? NotFound() : View(user);
    }

    private void LoadTags() => ViewBag.Tags = db.Tags.AsNoTracking().OrderBy(t => t.Name).ToList();

    [HttpGet]
    public IActionResult Edit()
    {
        var user = db.JobSeekers.Include(u => u.Address).Include(u => u.Tag)
            .FirstOrDefault(u => u.Id == Uid);
        if (user == null) return NotFound();
        LoadTags();
        return View(new ProfileVM
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.Phone,
            DateOfBirth = user.DateOfBirth,
            Gender = user.Gender,
            Location = user.Location,
            PreferredSalary = user.PreferredSalary,
            TagIds = user.Tag.Select(t => t.Id).ToArray(),
            Address1 = user.Address?.Address1,
            City = user.Address?.City,
            Locality = user.Address?.Locality,
            State = user.Address?.FirstLevelDivision,
            PostalCode = user.Address?.PostalCode,
            Country = user.Address?.Country
        });
    }

    [HttpPost]
    public IActionResult Edit(ProfileVM vm)
    {
        var user = db.JobSeekers.Include(u => u.Address).Include(u => u.Tag)
            .FirstOrDefault(u => u.Id == Uid);
        if (user == null) return NotFound();
        var ids = (vm.TagIds ?? []).Distinct().ToArray();
        var tags = db.Tags.Where(t => ids.Contains(t.Id)).ToList();
        if (tags.Count != ids.Length) ModelState.AddModelError(nameof(vm.TagIds), "Select existing skills.");
        if (vm.DateOfBirth > DateTime.Today)
            ModelState.AddModelError(nameof(vm.DateOfBirth), "Date of birth cannot be in the future.");

        var addressFields = new[] { vm.Address1, vm.City, vm.Locality, vm.State, vm.PostalCode, vm.Country };
        bool hasAddress = addressFields.Any(s => !string.IsNullOrWhiteSpace(s));
        if (hasAddress && new[] { vm.Address1, vm.City, vm.State, vm.PostalCode, vm.Country }.Any(string.IsNullOrWhiteSpace))
            ModelState.AddModelError(nameof(vm.Address1), "Enter street, city, state, postal code and country together.");
        if (!ModelState.IsValid) { LoadTags(); return View(vm); }

        user.FirstName = vm.FirstName?.Trim(); user.LastName = vm.LastName?.Trim();
        user.Phone = vm.Phone?.Trim(); user.DateOfBirth = vm.DateOfBirth;
        user.Gender = vm.Gender?.Trim(); user.Location = vm.Location?.Trim();
        user.PreferredSalary = vm.PreferredSalary;
        user.Tag.Clear(); user.Tag.AddRange(tags);

        // Do not edit a shared or company branch address through a personal profile.
        if (hasAddress)
        {
            var address = user.Address;
            if (address == null || address.CompanyId != null ||
                db.BranchContacts.Any(a => a.AddressId == address.Id) ||
                db.JobSeekers.Any(u => u.Id != user.Id && u.AddressId == address.Id))
            {
                address = new Address { Id = Guid.NewGuid().ToString() };
                db.Addresses.Add(address);
                user.Address = address;
            }
            address.Address1 = vm.Address1!.Trim(); address.City = vm.City!.Trim();
            address.Locality = vm.Locality?.Trim() ?? ""; address.FirstLevelDivision = vm.State!.Trim();
            address.PostalCode = vm.PostalCode!.Trim(); address.Country = vm.Country!.Trim();
        }
        else user.Address = null; // Preserve the previous address record.

        db.SaveChanges();
        TempData["Info"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult EducationForm(string? id)
    {
        if (id == null) return View(new EducationVM());
        var e = db.Educations.FirstOrDefault(e => e.Id == id && e.JobSeekerId == Uid);
        if (e == null) return NotFound();
        ViewBag.Id = id;
        return View(new EducationVM
        {
            Institution = e.Institution,
            Qualification = e.Qualification,
            FieldOfStudy = e.FieldOfStudy,
            StartDate = e.StartDate,
            EndDate = e.EndDate
        });
    }

    [HttpPost]
    public IActionResult EducationForm(string? id, EducationVM vm)
    {
        var user = db.JobSeekers.Find(Uid);
        if (user == null) return NotFound();
        var e = id == null ? new Education { Id = Guid.NewGuid().ToString(), JobSeekerId = user.Id }
            : db.Educations.FirstOrDefault(e => e.Id == id && e.JobSeekerId == user.Id);
        if (e == null) return NotFound();
        if (vm.StartDate > DateTime.Today || vm.EndDate < vm.StartDate)
            ModelState.AddModelError(nameof(vm.EndDate), "Enter a valid education date range.");
        if (!ModelState.IsValid) { ViewBag.Id = id; return View(vm); }
        e.Institution = vm.Institution.Trim(); e.Qualification = vm.Qualification.Trim();
        e.FieldOfStudy = vm.FieldOfStudy.Trim(); e.StartDate = vm.StartDate!.Value; e.EndDate = vm.EndDate!.Value;
        if (id == null) db.Educations.Add(e);
        db.SaveChanges();
        TempData["Info"] = "Education saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult DeleteEducation(string id)
    {
        var e = db.Educations.FirstOrDefault(e => e.Id == id && e.JobSeekerId == Uid);
        if (e == null) return NotFound();
        db.Educations.Remove(e); db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult EmploymentForm(string? id)
    {
        if (id == null) return View(new EmploymentVM());
        var e = db.Employments.FirstOrDefault(e => e.Id == id && e.JobSeekerId == Uid);
        if (e == null) return NotFound();
        ViewBag.Id = id;
        return View(new EmploymentVM
        {
            CompanyName = e.CompanyName,
            Position = e.Position,
            Description = e.Description,
            StartDate = e.StartDate,
            EndDate = e.EndDate
        });
    }

    [HttpPost]
    public IActionResult EmploymentForm(string? id, EmploymentVM vm)
    {
        var user = db.JobSeekers.Find(Uid);
        if (user == null) return NotFound();
        var e = id == null ? new Employment { Id = Guid.NewGuid().ToString(), JobSeekerId = user.Id }
            : db.Employments.FirstOrDefault(e => e.Id == id && e.JobSeekerId == user.Id);
        if (e == null) return NotFound();
        if (vm.StartDate > DateTime.Today || vm.EndDate < vm.StartDate || vm.EndDate > DateTime.Today)
            ModelState.AddModelError(nameof(vm.EndDate), "Enter a valid employment date range.");
        if (!ModelState.IsValid) { ViewBag.Id = id; return View(vm); }
        e.CompanyName = vm.CompanyName.Trim(); e.Position = vm.Position.Trim();
        e.Description = vm.Description?.Trim() ?? ""; e.StartDate = vm.StartDate!.Value; e.EndDate = vm.EndDate;
        if (id == null) db.Employments.Add(e);
        db.SaveChanges();
        TempData["Info"] = "Employment saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult DeleteEmployment(string id)
    {
        var e = db.Employments.FirstOrDefault(e => e.Id == id && e.JobSeekerId == Uid);
        if (e == null) return NotFound();
        db.Employments.Remove(e); db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private string ResumeFolder => Path.Combine(en.ContentRootPath, "App_Data", "profile-resumes");

    [HttpPost]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> UploadResume(IFormFile? resume)
    {
        var user = db.JobSeekers.Find(Uid);
        if (user == null) return NotFound();
        var error = hp.ValidateResume(resume);
        if (error != "") { TempData["Info"] = error; return RedirectToAction(nameof(Index)); }
        var previous = user.ResumeFile;
        var file = Guid.NewGuid().ToString() + Path.GetExtension(resume!.FileName).ToLowerInvariant();
        var path = Path.Combine(ResumeFolder, file);
        try
        {
            Directory.CreateDirectory(ResumeFolder);
            using (var stream = System.IO.File.Create(path)) await resume.CopyToAsync(stream);
            user.ResumeFile = file;
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbUpdateException)
        {
            if (System.IO.File.Exists(path))
                try { System.IO.File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            TempData["Info"] = "Resume could not be saved. Please try again.";
            return RedirectToAction(nameof(Index));
        }
        // Remove only an unreferenced profile file after the new reference is saved.
        DeleteOldResume(previous);
        TempData["Info"] = "Resume updated.";
        return RedirectToAction(nameof(Index));
    }

    private void DeleteOldResume(string? file)
    {
        var path = hp.ProfileResumePath(en, file);
        if (path == null || db.JobSeekers.Any(u => u.ResumeFile == file)) return;
        try { System.IO.File.Delete(path); }
        catch (IOException) { /* In-use files can be cleaned up later. */ }
        catch (UnauthorizedAccessException) { /* Preserve files if deletion is unavailable. */ }
    }

    [HttpGet]
    public IActionResult Resume(bool download = false)
    {
        var file = db.JobSeekers.Where(u => u.Id == Uid).Select(u => u.ResumeFile).FirstOrDefault();
        var path = hp.ProfileResumePath(en, file);
        if (path == null) return NotFound();
        var extension = Path.GetExtension(path).ToLowerInvariant();
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (extension == ".pdf" && !download)
            return PhysicalFile(path, "application/pdf", enableRangeProcessing: true);
        return PhysicalFile(path, "application/octet-stream", "Resume" + extension);
    }

    [HttpPost]
    public IActionResult RemoveResume()
    {
        var user = db.JobSeekers.Find(Uid);
        if (user == null) return NotFound();
        var previous = user.ResumeFile;
        user.ResumeFile = null; db.SaveChanges();
        DeleteOldResume(previous);
        TempData["Info"] = "Resume removed from your profile.";
        return RedirectToAction(nameof(Index));
    }
}
