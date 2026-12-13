using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BMIT2023_As._Job_Recruitment_System.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

// Restrict label maintenance to admins.
[Authorize(Roles = "Admin")]

public class LabelController(DB db) : Controller
{
    // Tag Management
    public IActionResult navi()
    {
        return View();
    }

    [Route("Label/TagManagement")]
    public IActionResult TagManagement(string? name, string? sort, string? dir, int page = 1)
    {
        // Searching
        name = name?.Trim() ?? "";

        var tags = db.Tags
        .Where(t => t.Name.Contains(name))
        .Select(t => new TagRecords
        {
            Id = t.Id,
            Name = t.Name,
            AppearanceCount = t.Job.Count()
        });

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;

        Func<TagRecords, object> fn = sort switch
        {
            "Id" => t => t.Id,
            "Name" => t => t.Name,
            "Appearance in job" => t => t.AppearanceCount,
            _ => t => t.Id,
        };

        var sorted = dir == "des" ? tags.OrderByDescending(fn) : tags.OrderBy(fn);

        //Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        if (Request.IsAjax())
        {
            return PartialView("_TagTable", paged);
        }

        return View(paged);
    }

    public IActionResult TagDetails(string Id, string? name, string? sort, string? dir, int page = 1)
    {
        // Searching
        name = name?.Trim() ?? "";

        var tag = db.Tags
            .Where(t => t.Id == Id)
            .FirstOrDefault();

        if (tag == null) return NotFound();

        var jobs = db.Jobs
            .Include(j => j.Company)
            .Where(j => j.Tag.Any(t => t.Id == Id) && j.Title.Contains(name));

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;
        ViewBag.Id = Id;
        Func<Job, object> fn = sort switch
        {
            "Id" => j => j.Id,
            "Name" => j => j.Title,
            "Description" => j => j.Description ?? "",
            "Company" => j => j.Company.CompanyName,
            _ => j => j.Id,
        };
        var sorted = dir == "des" ? jobs.OrderByDescending(fn) : jobs.OrderBy(fn);

        //Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        var tagDetails = new TagUsage
        {
            Id = tag.Id,
            Name = tag.Name,
            Description = tag.Description,

            Jobs = paged
        };

        if (Request.IsAjax())
        {
            return PartialView("_JobTagTable", tagDetails);
        }

        return View(tagDetails);
    }

    [HttpPost]
    public IActionResult TagUpdate(string Id, string name, string description)
    {
        var t = db.Tags.Find(Id);

        // if (t != null) t.Name = name;
        // Validate the name and save the description.
        if (t != null && !string.IsNullOrWhiteSpace(name))
        {
            t.Name = name.Trim();
            t.Description = description ?? "";
        }
        db.SaveChanges();

        return RedirectToAction("TagDetails", "Label", new { Id = Id });
    }

    [HttpPost]
    public IActionResult JobTagRemove(List<string> selectedIds, string Id)
    {
        var selectedJobs = db.Jobs
            .Include(j => j.Tag)
            .Where(j => selectedIds.Contains(j.Id))
            .ToList();

        foreach (var job in selectedJobs)
        {
            var selectedTag = job.Tag
            .FirstOrDefault(t => t.Id == Id);

            if (selectedTag != null)
            {
                job.Tag.Remove(selectedTag);
            }
        }
        db.SaveChanges();

        return RedirectToAction("TagDetails", "Label", new { Id = Id });
    }

    [HttpPost]
    public IActionResult TagDelete(List<String> selectedIds)
    {
        db.Tags
            // .Where(t => selectedIds.Contains(t.Id) && t.Job.Count() <= 0)
            // Prevent deletion of tags used by jobs or job seekers.
            .Where(t => selectedIds.Contains(t.Id) && !t.Job.Any() && !t.JobSeeker.Any())
            .ExecuteDelete();

        var undeletedTags = db.Tags
            .Where(t => selectedIds.Contains(t.Id))
            .Select(t => t.Name)
            .ToList();
        TempData["undeletedTags"] = string.Join(", ", undeletedTags);

        string referer = Request.Headers["Referer"].ToString();
        // if (!string.IsNullOrEmpty(referer))
        // Allow only local redirects.
        if (Url.IsLocalUrl(referer))
        {
            return LocalRedirect(referer);
        }
        return RedirectToAction("TagManagement", "Label");
    }

    // Provide a GET action for the add form.
    [HttpGet]
    public IActionResult TagAdd() => View();

    [HttpPost]
    public IActionResult TagAdd(string name)
    {
        name = name?.Trim() ?? "";

        if (!name.IsNullOrEmpty())
        {
            db.Tags.Add(new()
            {
                // Generate the required string key.
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Description = ""
            });
            db.SaveChanges();
        }
        return View();
    }

    // Industry Management
    public IActionResult IndustryManagement(string? name, string? sort, string? dir, int page = 1)
    {
        // Searching
        name = name?.Trim() ?? "";

        var industries = db.Industries
        .Where(i => i.Name.Contains(name))
        .Select(i => new IndustryRecords
        {
            Id = i.Id,
            Name = i.Name,
            Description = i.Description,
            AppearanceCount = i.Company.Count()
        });

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;

        Func<IndustryRecords, object> fn = sort switch
        {
            "Id" => t => t.Id,
            "Name" => t => t.Name,
            "Appearance in company" => t => t.AppearanceCount,
            _ => t => t.Id,
        };

        var sorted = dir == "des" ? industries.OrderByDescending(fn) : industries.OrderBy(fn);

        //Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        if (Request.IsAjax())
        {
            return PartialView("_IndustryTable", paged);
        }

        return View(paged);
    }

    public IActionResult IndustryDetails(string Id, string? name, string? sort, string? dir, int page = 1)
    {
        // Searching
        name = name?.Trim() ?? "";

        var industry = db.Industries
            .Where(t => t.Id == Id)
            .FirstOrDefault();

        if (industry == null) return NotFound();

        var companies = db.Companies
            .Where(c => c.IndustryId == Id && c.CompanyName.Contains(name));

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;
        ViewBag.Id = Id;
        Func<Company, object> fn = sort switch
        {
            "Id" => c => c.Id,
            "Name" => c => c.CompanyName,
            "Email" => c => c.Email,
            "Description" => j => j.Description ?? "",
            _ => c => c.Id,
        };
        var sorted = dir == "des" ? companies.OrderByDescending(fn) : companies.OrderBy(fn);

        //Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        var industryDetails = new IndustryUsage
        {
            Id = industry.Id,
            Name = industry.Name,
            Description = ViewBag.Description = industry.Description,

            companies = paged
        };

        if (Request.IsAjax())
        {
            return PartialView("_IndustryCompanyTable", industryDetails);
        }

        return View(industryDetails);
    }

    [HttpPost]
    public IActionResult IndustryUpdate(string Id, string name, string description)
    {
        var i = db.Industries.Find(Id);

        // Reject blank industry names.
        if (i != null && !string.IsNullOrWhiteSpace(name))
        {
            i.Name = name.Trim();
            i.Description = description;
        }
        db.SaveChanges();

        return RedirectToAction("IndustryDetails", "Label", new { Id = Id });
    }

    [HttpPost]
    public IActionResult CompanyIndustryRemove(List<string> selectedIds, string Id)
    {
        var selectedCompanies = db.Companies
            .Include(c => c.Industry)
            .Where(c => selectedIds.Contains(c.Id))
            .ToList();

        foreach (var company in selectedCompanies) company.Industry = null;
        db.SaveChanges();

        return RedirectToAction("IndustryDetails", "Label", new { Id = Id });
    }

    [HttpPost]
    public IActionResult IndustryDelete(List<string> selectedIds)
    {
        db.Industries
            // .Where(i => selectedIds.Contains(i.Id) && i.Company.Count() <= 0)
            // Keep industries used by companies or categories.
            .Where(i => selectedIds.Contains(i.Id) && !i.Company.Any() && !i.Category.Any())
            .ExecuteDelete();

        var undeletedIndustries = db.Industries
            .Where(i => selectedIds.Contains(i.Id))
            .Select(i => i.Name)
            .ToList();
        TempData["undeletedIndustries"] = string.Join(", ", undeletedIndustries);

        return RedirectToAction("IndustryManagement", "Label");
    }

    // Provide a GET action for the add form.
    [HttpGet]
    public IActionResult IndustryAdd() => View();

    [HttpPost]
    public IActionResult IndustryAdd(string name, string desc)
    {
        name = name?.Trim() ?? "";
        desc = desc?.Trim() ?? "";

        if (!name.IsNullOrEmpty() && !desc.IsNullOrEmpty())
        {
            db.Industries.Add(new()
            {
                // Generate the required string key.
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Description = desc
            });
            db.SaveChanges();
        }
        return View();
    }

    // Category Management
    public IActionResult CategoryManagement(string? name, int page = 1)
    {
        name = name?.Trim() ?? "";
        ViewBag.Name = name;
        var categories = db.Categories.Include(c => c.Industry)
            .Where(c => c.Name.Contains(name))
            .OrderBy(c => c.Industry.Name).ThenBy(c => c.Name);
        var model = categories.ToPagedList(Math.Max(1, page), 10);
        return View(model);
    }

    private void LoadIndustries() => ViewBag.IndustryList =
        new SelectList(db.Industries.OrderBy(i => i.Name), "Id", "Name");

    [HttpGet]
    public IActionResult CategoryAdd()
    {
        LoadIndustries();
        return View("CategoryForm", new CategoryVM());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CategoryAdd(CategoryVM vm)
    {
        vm.Id = null;
        ValidateCategory(vm);
        if (ModelState.IsValid)
        {
            db.Categories.Add(new Category
            {
                Id = Guid.NewGuid().ToString(),
                Name = vm.Name.Trim(),
                IndustryId = vm.IndustryId
            });
            db.SaveChanges();
            TempData["Info"] = "Category added.";
            return RedirectToAction(nameof(CategoryManagement));
        }
        LoadIndustries();
        return View("CategoryForm", vm);
    }

    [HttpGet]
    public IActionResult CategoryEdit(string id)
    {
        var category = db.Categories.Find(id);
        if (category == null) return NotFound();
        LoadIndustries();
        return View("CategoryForm", new CategoryVM
        { Id = category.Id, Name = category.Name, IndustryId = category.IndustryId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CategoryEdit(string id, CategoryVM vm)
    {
        var category = db.Categories.Find(id);
        if (category == null) return NotFound();
        vm.Id = id;
        ValidateCategory(vm);
        if (category.IndustryId != vm.IndustryId && db.Jobs.Any(j => j.CategoryId == id))
            ModelState.AddModelError(nameof(vm.IndustryId), "A category used by jobs cannot be moved to another industry.");
        if (ModelState.IsValid)
        {
            category.Name = vm.Name.Trim();
            category.IndustryId = vm.IndustryId;
            db.SaveChanges();
            TempData["Info"] = "Category updated.";
            return RedirectToAction(nameof(CategoryManagement));
        }
        LoadIndustries();
        return View("CategoryForm", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CategoryDelete(string id)
    {
        var count = db.Categories.Where(c => c.Id == id && !c.Job.Any()).ExecuteDelete();
        TempData["Info"] = count == 0 ? "Category not found or still used by jobs." : "Category deleted.";
        return RedirectToAction(nameof(CategoryManagement));
    }

    private void ValidateCategory(CategoryVM vm)
    {
        if (!db.Industries.Any(i => i.Id == vm.IndustryId))
            ModelState.AddModelError(nameof(vm.IndustryId), "Select a valid industry.");
        if (!string.IsNullOrWhiteSpace(vm.Name) && db.Categories.Any(c => c.Id != vm.Id &&
            c.IndustryId == vm.IndustryId && c.Name == vm.Name.Trim()))
            ModelState.AddModelError(nameof(vm.Name), "This category already exists in the industry.");
    }
}
