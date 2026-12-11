namespace BMIT2023_As._Job_Recruitment_System.Models;

public class AdminDashboardVM
{
    public int UserCount { get; set; }
    public int CompanyCount { get; set; }

    // The Job Posting module has not supplied a real persisted job entity yet.
    public int? ActiveVacancyCount { get; set; }

    // Stripe TEST payments are not real earned revenue.
    public decimal TestPaymentTotal { get; set; }
    public int ActiveNormalCount { get; set; }
    public int ActivePremiumCount { get; set; }
    public List<MonthlyPaymentVM> MonthlyPayments { get; set; } = new();
}

// Ordinary ViewModel class, using the same style as other practical models.
public class MonthlyPaymentVM
{
    public DateTime Month { get; set; }
    public decimal Amount { get; set; }
}
