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
    // Manually generate next ID, ignoring existing GUID-based IDs.
    private string NextId(List<string> ids, string prefix, string format)
    {
        int max = 0;

        foreach (var id in ids)
        {
            if (id.StartsWith(prefix) &&
                int.TryParse(id[prefix.Length..], out int n))
            {
                max = Math.Max(max, n);
            }
        }

        return prefix + (max + 1).ToString(format);
    }

    // Tag Management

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
            AppearanceCount = t.Job.Count(),
            JobSeekerAppearanceCount = t.JobSeeker.Count()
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
            "Appearance in job seeker" => t => t.JobSeekerAppearanceCount,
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

    public IActionResult TagDetails(string Id, string? name, string? sort, string? dir, int page = 1, string type = "job")
    {
        // Searching
        name = name?.Trim() ?? "";

        var tag = db.Tags
            .Where(t => t.Id == Id)
            .FirstOrDefault();

        if (tag == null) return NotFound();
        if (type is not ("job" or "jobseeker")) return BadRequest();

        IQueryable<TagUser> result;
        if (type == "job")
        {
            result = db.Jobs
                .Where(j => j.Tag.Any(t => t.Id == Id) && j.Title.Contains(name))
                .Select(j => new TagUser
                {
                    Id = j.Id,
                    Name = j.Title
                });
        }
        else
        {
            result = db.JobSeekers
                .Where(js => js.Tag.Any(t => t.Id == Id) && (js.FirstName + " " + js.LastName).Contains(name))
                .Select(js => new TagUser
                {
                    Id = js.Id,
                    Name = js.FirstName + " " + js.LastName
                });
        }

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;
        ViewBag.Id = Id;
        ViewBag.Type = type;
        Func<TagUser, object> fn = sort switch
        {
            "Id" => u => u.Id,
            "Name" => u => u.Name,
            _ => u => u.Id,
        };
        var sorted = dir == "des" ? result.OrderByDescending(fn).ToList() : result.OrderBy(fn).ToList();

        //Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        var tagDetails = new TagUsage
        {
            Id = tag.Id,
            Name = tag.Name,
            Description = tag.Description,

            TagUsers = paged
        };

        if (Request.IsAjax())
        {
            return PartialView("_UserTagTable", tagDetails);
        }

        return View(tagDetails);
    }

    [HttpPost]
    public IActionResult TagUpdate(string Id, string name, string description)
    {
        var t = db.Tags.Find(Id);

        if (t == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(name))
        {
            t.Name = name.Trim();
            t.Description = description ?? "";

            db.SaveChanges();

            TempData["Info"] = "Tag updated.";
            return RedirectToAction(nameof(TagManagement));
        }

        TempData["Info"] = "Tag name is required.";
        return RedirectToAction(nameof(TagDetails), new { Id });
    }

    [HttpPost]
    public IActionResult TagRemove(List<string> selectedIds, string Id, string type)
    {
        if (type is not ("job" or "jobseeker")) return BadRequest();

        if (type == "job")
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
        }
        else
        {
            var selectedJobSeekers = db.JobSeekers
                .Include(js => js.Tag)
                .Where(js => selectedIds.Contains(js.Id))
                .ToList();

            foreach (var seeker in selectedJobSeekers)
            {
                var selectedTag = seeker.Tag
                .FirstOrDefault(t => t.Id == Id);

                if (selectedTag != null)
                {
                    seeker.Tag.Remove(selectedTag);
                }
            }
        }
        db.SaveChanges();

        return RedirectToAction("TagDetails", "Label", new { Id = Id, type = type });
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
        TempData["Info"] = !(undeletedTags.Count() == 0) ? "These tag(s) are not deleted as they are still used by some jobs or jobseeker: " +
            string.Join(", ", undeletedTags) : "Tag(s) deleated";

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
    public IActionResult TagAdd(string name, string? desc)
    {
        name = name?.Trim() ?? "";

        if (!name.IsNullOrEmpty())
        {
            db.Tags.Add(new()
            {
                // Generate the required string key.
                Id = NextId(db.Tags.Select(t => t.Id).ToList(), "T", "000"),
                Name = name,
                Description = desc ?? "",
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
            AppearanceCount = i.Company.Count(),
            CategoryAppearanceCount = i.Category.Count()
        });

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;

        Func<IndustryRecords, object> fn = sort switch
        {
            "Id" => t => t.Id,
            "Name" => t => t.Name,
            "Description" => t => t.Description,
            "Appearance in company" => t => t.AppearanceCount,
            "Appearance in category" => t => t.CategoryAppearanceCount,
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
    public IActionResult IndustryUpdate(string Id, string name, string? description)
    {
        var i = db.Industries.Find(Id);

        // Reject blank industry names.
        if (i != null && !string.IsNullOrWhiteSpace(name))
        {
            i.Name = name.Trim();
            i.Description = description ?? "";
        }
        db.SaveChanges();

        return RedirectToAction("IndustryDetails", "Label", new { Id = Id });
    }

    [HttpPost]
    public IActionResult CompanyIndustryRemove(List<string> selectedIds, string Id)
    {
        var selectedCompanies = db.Companies
            .Include(c => c.Industry)
            .Where(c => selectedIds.Contains(c.Id) && c.IndustryId == Id)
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
        TempData["Info"] = !(undeletedIndustries.Count() == 0) ? "These industry(ies) are not deleted as they are still used by some companies or categories: " +
            string.Join(", ", undeletedIndustries) : "Industry(ies) deleated.";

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
                Id = NextId(db.Industries.Select(i => i.Id).ToList(), "IND", "00"),
                Name = name,
                Description = desc
            });
            db.SaveChanges();

            TempData["Info"] = "Industry added.";
            return RedirectToAction(nameof(IndustryManagement));
        }
        return View();
    }

    // Category Management
    public IActionResult CategoryManagement(string? name, string? sort, string? dir, int page = 1)
    {
        // Searching
        name = name?.Trim() ?? "";

        var categories = db.Categories
            .Include(c => c.Industry)
            .Where(c => c.Name.Contains(name));

        // Sorting
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        ViewBag.Name = name;

        Func<Category, object> fn = sort switch
        {
            "Id" => c => c.Id,
            "Name" => c => c.Name,
            "Industry" => c => c.Industry.Name,
            _ => c => c.Name,
        };

        var sorted = dir == "des" ? categories.OrderByDescending(fn) : categories.OrderBy(fn);

        // Pagination
        page = Math.Max(1, page);

        var paged = sorted.ToPagedList(page, 10);

        if (Request.IsAjax())
        {
            return PartialView("_CategoryTable", paged);
        }

        return View(paged);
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
                Id = NextId(db.Categories.Select(c => c.Id).ToList(), "CAT", "00"),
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
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CategoryDeleteSelected(List<string> selectedIds)
    {
        int count = db.Categories
            .Where(c => selectedIds.Contains(c.Id) && !c.Job.Any())
            .ExecuteDelete();

        var undeletedategories = db.Categories
            .Where(c => selectedIds.Contains(c.Id))
            .Select(c => c.Name)
            .ToList();

        TempData["Info"] = !(undeletedategories.Count() == 0) ? "These category(ies) are not deleted as they are still used by some jobs: " +
            string.Join(", ", undeletedategories) : "Category(ies) deleated";

        return RedirectToAction("CategoryManagement", "Label");
    }

    public IActionResult CategoryEdit(string id)
    {
        var category = db.Categories.Find(id);
        if (category == null) return NotFound();
        LoadIndustries();
        return View("CategoryForm", new CategoryVM
        { Id = category.Id, Name = category.Name, IndustryId = category.IndustryId });
    }

    [HttpPost]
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

    [HttpPost]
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
