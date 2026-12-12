using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class User
{
    [Key, MaxLength(20)]
    public string UserID { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    [Required, MaxLength(20)]
    public string Role { get; set; } = "Member";

    public bool IsBlocked { get; set; }

    public Company? Company { get; set; }

    public List<AnnouncementRead> AnnouncementReads { get; set; } = [];
}