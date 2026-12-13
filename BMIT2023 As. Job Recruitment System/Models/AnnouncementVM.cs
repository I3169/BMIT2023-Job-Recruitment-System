using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class AnnouncementVM
{
    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Required, StringLength(4000)]
    public string Content { get; set; } = "";
}

public class AnnouncementAdminVM
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public int ReadCount { get; set; }
}

public class AnnouncementListVM
{
    public Announcement Announcement { get; set; } = null!;

    public bool IsRead { get; set; }
}
