namespace BMIT2023_As._Job_Recruitment_System.Models;

public class AdminDashboardVM
{
    public int UserCount { get; set; }
    public int CompanyCount { get; set; }
    public int JobSeekerCount { get; set; }
    public int AdminCount { get; set; }
    public int BlockedUserCount { get; set; }
    public int ApplicationCount { get; set; }

    public int ActiveVacancyCount { get; set; }

    // Sandbox payments are not actual revenue.
    public decimal TestPaymentTotal { get; set; }
    public int ActiveNormalCount { get; set; }
    public int ActivePremiumCount { get; set; }
    public List<MonthlyPaymentVM> MonthlyPayments { get; set; } = new();
    public List<ApplicationCountVM> ApplicationCounts { get; set; } = new();
    public List<RecentActivityVM> RecentActivities { get; set; } = new();
}

public class MonthlyPaymentVM
{
    public DateTime Month { get; set; }
    public decimal Amount { get; set; }
}

public class ApplicationCountVM
{
    public string Status { get; set; } = "";
    public int Count { get; set; }
}

public class RecentActivityVM
{
    public string Activity { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime Date { get; set; }
}

public class AdminUserVM
{
    public string UserID { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    public string Role { get; set; } = "";
    public bool IsBlocked { get; set; }

    // Add account details.
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool EmailVerified { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public string? CompanyName { get; set; }
    public string? CurrentPlan { get; set; }
    public int ApplicationCount { get; set; }
}
