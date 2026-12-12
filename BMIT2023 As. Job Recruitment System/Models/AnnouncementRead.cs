using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

[PrimaryKey(nameof(UserID), nameof(AnnouncementID))]
public class AnnouncementRead
{
    // Primary Keys and Foreign Keys
    [MaxLength(20)]
    public string UserID { get; set; } = "";

    public int AnnouncementID { get; set; }

    public DateTime ReadAtUtc { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;

    public Announcement Announcement { get; set; } = null!;
}