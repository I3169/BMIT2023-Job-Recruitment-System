using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class Announcement
{
    [Key]
    public int AnnouncementID { get; set; }

    [MaxLength(150)]
    public string Title { get; set; } = "";

    [MaxLength(4000)]
    public string Content { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public bool IsDeleted { get; set; }

    public List<AnnouncementRead> AnnouncementReads { get; set; } = [];
}