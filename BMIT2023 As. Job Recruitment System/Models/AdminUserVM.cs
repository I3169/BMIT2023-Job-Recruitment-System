
namespace BMIT2023_As._Job_Recruitment_System.Models;

public class AdminUserVM
{
    public string UserID { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    public bool IsAdmin { get; set; }
    public bool IsBlocked { get; set; }
}
