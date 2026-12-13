using X.PagedList;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class TagRecords
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int AppearanceCount { get; set; }
    public int JobSeekerAppearanceCount { get; set; }
}
public class TagUser
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

public class TagUsage : TagRecords
{
    public required IPagedList<TagUser> TagUsers { get; set; }
}

public class IndustryRecords
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int AppearanceCount { get; set; }
    public int CategoryAppearanceCount { get; set; }
}

public class IndustryUsage : IndustryRecords
{
    public IPagedList<Company>? companies { get; set; }
}