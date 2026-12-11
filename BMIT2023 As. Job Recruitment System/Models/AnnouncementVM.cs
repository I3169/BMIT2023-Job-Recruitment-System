using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class AnnouncementVM
{
    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Required, StringLength(4000)]
    public string Content { get; set; } = "";
}