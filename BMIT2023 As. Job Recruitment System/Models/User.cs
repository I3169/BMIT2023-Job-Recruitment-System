using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;
public class User
{
    //test only
    [Key, MaxLength(20)]
    public string UserID { get; set; } = "";

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    [MaxLength(100)]
    public string? CompanyName { get; set; }

    [Required, MaxLength(20)]
    public string Role { get; set; } = "Member";

    //admin block acc
    public bool IsBlocked { get; set; }

    //latest announcement 
    public DateTime? LastSeenAnnouncementAt { get; set; }
}