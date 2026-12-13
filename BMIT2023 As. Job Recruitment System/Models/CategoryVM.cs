using System.ComponentModel.DataAnnotations;

namespace BMIT2023_As._Job_Recruitment_System.Models;

public class CategoryVM
{
    public string? Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [Required]
    public string IndustryId { get; set; } = "";
}
