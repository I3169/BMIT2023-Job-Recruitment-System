namespace BMIT2023_As._Job_Recruitment_System.Models;

public class HomeVM
{
    public List<Announcement> Announcements { get; set; } = [];
    public List<Industry> Industries { get; set; } = [];
    public List<string> Locations { get; set; } = [];
    public List<HomeJobVM> Jobs { get; set; } = [];
}

public class HomeJobVM
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string Location { get; set; } = "";
    public string JobType { get; set; } = "";
    public decimal SalaryMin { get; set; }
    public decimal SalaryMax { get; set; }
    public bool IsPremium { get; set; }
}
