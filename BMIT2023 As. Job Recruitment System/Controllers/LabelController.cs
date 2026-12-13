using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using X.PagedList.Extensions;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

public class LabelController(DB db) : Controller
{
    // Tag Management
    [Route("")]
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

    public IActionResult TagUpdate(string Id, string name, string description)
    {
        var t = db.Tags.Find(Id);

        if (t != null)
        {
            t.Name = name;
            t.Description = description;
        }
        db.SaveChanges();

        return RedirectToAction("TagDetails", "Label", new { Id = Id });
    }

    public IActionResult TagRemove(List<string> selectedIds, string Id, string type)
    {
        if(type == "job")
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

    public IActionResult TagDelete(List<String> selectedIds)
    {
        db.Tags
            .Where(t => selectedIds.Contains(t.Id) && t.Job.Count() <= 0)
            .ExecuteDelete();

        var undeletedTags = db.Tags
            .Where(t => selectedIds.Contains(t.Id))
            .Select(t => t.Name)
            .ToList();
        TempData["undeletedTags"] = string.Join(", ", undeletedTags);

        string referer = Request.Headers["Referer"].ToString();
        if (!string.IsNullOrEmpty(referer))
        {
            return Redirect(referer);
        }
        return RedirectToAction("TagManagement", "Label");
    }

    public IActionResult TagAdd(string name)
    {
        name = name?.Trim() ?? "";

        if (!name.IsNullOrEmpty())
        {
            db.Tags.Add(new()
            {
                Name = name,
                Description = "a"
            });
            db.SaveChanges();
        }
        return View();
    }

    // Category Management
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

        var companies = db.Companies
            .Where(c => c.Industry.Id == Id && c.CompanyName.Contains(name));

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
            "Description" => j => j.Description,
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

    public IActionResult IndustryUpdate(string Id, string name, string description)
    {
        var i = db.Industries.Find(Id);

        if (i != null)
        {
            i.Name = name;
            i.Description = description;
        }
        db.SaveChanges();

        return RedirectToAction("IndustryDetails", "Label", new { Id = Id });
    }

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

    public IActionResult IndustryDelete(List<string> selectedIds)
    {
        db.Industries
            .Where(i => selectedIds.Contains(i.Id) && i.Company.Count() <= 0)
            .ExecuteDelete();

        var undeletedIndustries = db.Industries
            .Where(i => selectedIds.Contains(i.Id))
            .Select(i => i.Name)
            .ToList();
        TempData["undeletedIndustries"] = string.Join(", ", undeletedIndustries);

        return RedirectToAction("IndustryManagement", "Label");
    }

    public IActionResult IndustryAdd(string name, string desc)
    {
        name = name?.Trim() ?? "";
        desc = desc?.Trim() ?? "";

        if (!name.IsNullOrEmpty() && !desc.IsNullOrEmpty())
        {
            db.Industries.Add(new()
            {
                Name = name,
                Description = desc
            });
            db.SaveChanges();
        }
        return View();
    }
}
